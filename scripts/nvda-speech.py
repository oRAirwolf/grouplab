#!/usr/bin/env python3
"""What NVDA, a real screen reader, says aloud on GroupLab's screens, written down in the order it says it.

NOTES-FROM-PLANNING.md entry 531 section 2, request 105. Run by .github/workflows/screen-reader-speech.yml on a Windows machine nobody sits
at: NVDA runs with its log on, GroupLab is opened and walked with the keyboard alone as a blind person walks it, and every utterance NVDA
logs is kept beside the key that caused it. A machine cannot say whether a sentence helps, so the transcript is for reading; what it judges
is only what is always wrong: a stop that says nothing, one that says only a kind ("button") with no name, and a walk that is stuck.

    python scripts/nvda-speech.py run --nvda <nvda.exe> --app <GroupLab.App.exe> --out <folder>
    python scripts/nvda-speech.py --self-test
"""
from __future__ import annotations

import argparse
import re
import subprocess
import sys
import time
from pathlib import Path

ROLES = {"button", "check box", "combo box", "edit", "list", "list item", "menu", "menu item", "radio button", "tab", "tab control", "slider",
         "toggle button", "pane", "window", "link", "graphic", "unknown", "custom", "data item", "tree view", "group", "grouping"}
STATES = re.compile(r"^(checked|not checked|selected|not selected|collapsed|expanded|unavailable|pressed|not pressed|read only|blank|has auto complete"
                    r"|multi line|editable|subMenu|\d+ of \d+|level \d+|alt\+.|ctrl\+.+)$", re.I)


def utterances(log: str) -> list[str]:
    """What NVDA said, from its log at the input and output level: one line a "Speaking [...]" entry, only its words."""
    said = []
    for body in re.findall(r"^Speaking (\[.*\])\s*$", log, re.M):
        words = [a or b for a, b in re.findall(r"""'((?:[^'\\]|\\.)*)'|"((?:[^"\\]|\\.)*)\"""", re.sub(r"\w+Command\([^)]*\)", "", body))]
        words = [w.encode().decode("unicode_escape", "replace") if "\\" in w else w for w in words]
        line = ", ".join(w.strip() for w in words if w.strip() and not re.fullmatch(r"[a-z]{2}(_[A-Z]{2})?", w.strip()))
        if line:
            said.append(line)
    return said


def unnamed(line: str) -> bool:
    """A stop that says what kind of thing it is and nothing about which."""
    parts = [p.strip() for p in line.split(",") if p.strip()]
    rest = [p for p in parts if p.lower() not in ROLES and not STATES.match(p)]
    return bool(parts) and not rest


def judge(stops: list[tuple[str, list[str]]]) -> list[str]:
    wrong = []
    for i, (key, said) in enumerate(stops):
        if key.startswith("screen "):
            continue
        if not said:
            wrong.append(f"stop {i + 1} ({key}) says nothing")
        elif unnamed(", ".join(said)):
            wrong.append(f"stop {i + 1} ({key}) says only \"{', '.join(said)}\"")
    return wrong


def self_test() -> int:
    log = ("IO - speech.speech.speak (10:00:00.1) - MainThread (1):\nSpeaking [LangChangeCommand ('en_US'), 'Open a picture', 'button', CancellableSpeech (still valid)]\n"
           "IO - speech.speech.speak (10:00:01.1) - MainThread (1):\nSpeaking ['button']\n"
           "IO - inputCore (10:00:02) - w:\nInput: kb(desktop):tab\n"
           "IO - speech.speech.speak (10:00:03.1) - MainThread (1):\nSpeaking [\"Fenix's sheet\", 'list item', '1 of 3']\n")
    held = [utterances(log) == ["Open a picture, button", "button", "Fenix's sheet, list item, 1 of 3"], unnamed("button"), unnamed("check box, not checked"),
            not unnamed("Fenix's sheet, list item, 1 of 3"), len(judge([("tab", []), ("tab", ["button"]), ("tab", ["Open, button"]), ("screen x", [])])) == 2]
    print(f"nvda-speech.py self-test: {'passed' if all(held) else 'failed ' + str(held)}")
    return 0 if all(held) else 1


def run(nvda: Path, app: Path, out: Path) -> int:
    import uiautomation as ui

    out = out.resolve()     # NVDA reads a relative path from its own folder
    out.mkdir(parents=True, exist_ok=True)
    log = out / "nvda.log"
    reader = subprocess.Popen([str(nvda), "--minimal", "--log-level=12", f"--log-file={log}", "--disable-addons"])
    time.sleep(12)
    at = 0
    stops: list[tuple[str, list[str]]] = []

    def heard(key: str, wait: float = 1.2) -> list[str]:
        nonlocal at
        time.sleep(wait)
        text = log.read_text(encoding="utf-8", errors="replace").replace("\r\n", "\n") if log.is_file() else ""
        said, at = utterances(text[at:]), len(text)
        stops.append((key, said))
        return said

    broke = False
    process = subprocess.Popen([str(app)])
    ui.SetGlobalSearchTimeout(3)
    window = ui.WindowControl(searchDepth=1, ProcessId=process.pid)
    try:
        if not window.Exists(60):
            print("::error::GroupLab's window never came")
            return 1
        time.sleep(15)
        # The machine's own console sits in front, and the first window found is the splash, so the one now up is looked for again.
        for other in ui.GetRootControl().GetChildren():
            if other.ProcessId != process.pid and other.ControlType == ui.ControlType.WindowControl:
                ui.ShowWindow(other.NativeWindowHandle, ui.SW.Minimize)
        window = ui.WindowControl(searchDepth=1, ProcessId=process.pid)
        ui.ShowWindow(window.NativeWindowHandle, ui.SW.Maximize)
        ui.SetForegroundWindow(window.NativeWindowHandle)

        def screen(name: str) -> None:
            heard("screen " + name, 2.5)
            ui.GetRootControl().CaptureToImage(str(out / f"{len(stops):03d}-{re.sub(r'[^a-z0-9]+', '-', name.lower())}.png"))

        def press(name: str) -> bool:
            for kind in (window.ButtonControl, window.RadioButtonControl, window.ListItemControl, window.TabItemControl):
                control = kind(searchDepth=40, RegexName="(?i)^" + re.escape(name))
                if control.Exists(2):
                    control.SetFocus()
                    ui.SendKeys("{Enter}")
                    return True
            there = [c.Name for c, _ in ui.WalkControl(window, maxDepth=40) if c.ControlTypeName in ("ButtonControl", "RadioButtonControl", "ListItemControl") and c.Name]
            stops.append((f"screen NOT FOUND: {name}; there are {', '.join(there[:40])}", []))
            return False

        def walk(most: int) -> None:
            first = None
            for _ in range(most):
                ui.SendKeys("{Tab}")
                said = heard("tab")
                if first is None:
                    first = said
                elif said == first and said:
                    break

        screen("first start")
        walk(30)
        for name, most in (("Skip for now", 0), ("Skip for now", 0), ("Walk me through", 0), ("Next", 6), ("Next", 6), ("Next", 6), ("Next", 6), ("End", 0), ("Settings", 40), ("Targets", 40)):
            if press(name):
                screen("after " + name)
                walk(most)
    except Exception as error:  # what was heard so far is still written down
        stops.append((f"screen STOPPED: {type(error).__name__} {error}", []))
        broke = True
    finally:
        process.terminate()
        subprocess.run([str(nvda), "-q"], check=False)
        reader.wait(20)
    lines = []
    for i, (key, said) in enumerate(stops):
        lines.append(f"\n== {key[7:]}" if key.startswith("screen ") else f"{i + 1:3d}. {key}:")
        lines[-1] += "".join(f"\n       {s}" for s in said)
    (out / "transcript.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")
    wrong = judge(stops)
    (out / "wrong.txt").write_text("\n".join(wrong) + "\n", encoding="utf-8")
    print("\n".join(lines))
    print(f"\n{len(stops)} stops, {len(wrong)} wrong")
    print("\n".join(wrong))
    return 1 if broke else 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("what", nargs="?")
    parser.add_argument("--nvda", type=Path)
    parser.add_argument("--app", type=Path)
    parser.add_argument("--out", type=Path)
    parser.add_argument("--self-test", action="store_true")
    a = parser.parse_args()
    sys.exit(self_test() if a.self_test else run(a.nvda, a.app, a.out))
