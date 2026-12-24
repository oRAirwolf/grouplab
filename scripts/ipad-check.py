#!/usr/bin/env python3
"""GroupLab opened twice and a sample read on the iPad on the USB cable, with nobody touching it.

NOTES-FROM-PLANNING.md entry 531 section 2, request 129 made a standing check. For the build TestFlight has put on the iPad: it is opened
twice, the first time closed properly by leaving the screen, and each start has to draw its first screen with no error; then it is opened
with --check-sample (mobile/GroupLab.Mobile/SampleCheck.cs), which reads the guided demo's sample and keeps nothing: no session, no setting.
GroupLab's own log, copied over the cable, says how each went. A build that passed is not checked again, so a night with no new build does
nothing. Run by scripts/Run-Automation.ps1 -Job Nightly, and by Code at the start of a run, since a locked iPad opens nothing.

The result goes to C:\\Dev\\grouplab-local\\ipad-check.json, which scripts/run-start.py prints; --record also writes it into
docs/store/apple/compile-all.json. The device's serial number and UDID are never printed or written, and no file but GroupLab's log is read.

    python scripts/ipad-check.py [--again] [--record]     --again checks a build that already passed
    python scripts/ipad-check.py --self-test              the rules against made-up logs, with no cable
"""
from __future__ import annotations

import argparse
import datetime as dt
import importlib.util
import json
import re
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent
BUNDLE = "org.grouplab.app"
RESULT = REPO.parent / "grouplab-local" / "ipad-check.json"
COMPILE_ALL = REPO / "docs" / "store" / "apple" / "compile-all.json"
# pymobiledevice3 lives in a Python of its own on this computer (request 129).
PMD3 = Path("C:/Dev/pmd3/Scripts/python.exe")
# The first nightly whose GroupLab knows --check-sample; an older one is only opened.
SAMPLE_FROM = 279
LEAVE = 4          # seconds for GroupLab to leave the screen, which is how it closes properly
SETTLE = 20        # seconds a start is given; a second launch within a few seconds kills the first (2026-12-24)
SAMPLE_WAIT = 120


def ipad_logs():
    spec = importlib.util.spec_from_file_location("ipad_logs", HERE / "ipad-logs.py")
    module = importlib.util.module_from_spec(spec)
    sys.modules["ipad_logs"] = module
    spec.loader.exec_module(module)
    return module


def judge_start(log: str) -> str | None:
    """Why one start's log is not a good start, or None where it is."""
    if " app.start " not in log:
        return "the log never says it started"
    if " app.shown " not in log and not log.rstrip().endswith("app.shown"):
        return "it started and never drew its first screen"
    bad = [line for line in log.splitlines() if re.match(r"\S+\s+(ERROR|FATAL)\s", line)]
    return "it wrote an error: " + bad[0].split(None, 2)[2][:120] if bad else None


def judge_sample(log: str) -> tuple[bool, str] | None:
    """Whether the sample read right and the words for it, or None where the log does not say yet."""
    line = next((x for x in log.splitlines() if " check.sample " in x and "passed=" in x), None)
    if line is None:
        return None
    said = dict(re.findall(r"(\w+)=(\"[^\"]*\"|\S*)", line))
    words = f"{said.get('holes')} of {said.get('expected')} holes at {said.get('bulls')} bulls in {int(said.get('ms') or 0) / 1000:.1f} s"
    return said.get("passed", "").lower() == "true", words + (f", {said['failure']}" if said.get("failure", '""') not in ('""', "") else "")


def due(build: int, last: dict, again: bool) -> bool:
    return again or last.get("build") != build or last.get("passed") is not True


class Ipad:
    def __init__(self):
        self.module = ipad_logs()
        self.usb = self.module.Usb()

    def describe(self) -> str:
        return self.usb.describe()

    def _pmd(self, *arguments: str) -> str:
        # What it prints is never passed on: a failure of pymobiledevice3's can name the device.
        done = subprocess.run([sys.executable, "-m", "pymobiledevice3", *arguments], capture_output=True, text=True, encoding="utf-8",
                              errors="replace", timeout=90)
        if done.returncode != 0:
            said = done.stdout + done.stderr
            raise RuntimeError("the iPad is locked" if re.search(r"locked|passcode", said, re.I) else "the iPad did not take the command")
        return done.stdout

    def build(self) -> int | None:
        found = re.search(r'"CFBundleVersion":\s*"(\d+)"', self._pmd("apps", "query", BUNDLE))
        return int(found.group(1)) if found else None

    def launch(self, what: str) -> None:
        for attempt in range(3):
            try:
                self._pmd("developer", "dvt", "launch", "--userspace", what)
                return
            except RuntimeError as error:
                if "locked" in str(error) or attempt == 2:
                    raise
                time.sleep(SETTLE)     # the connection drops now and then, and the launch may still have happened

    def logs(self) -> dict[str, str]:
        """GroupLab's log files, by name."""
        found = {}
        for path, _ in self.usb.documents(BUNDLE):
            relative = self.module.safe_relative(path)
            if relative and relative.parts[0] == "logs" and relative.suffix == ".log":
                found[relative.name] = self.usb.read(BUNDLE, path).decode("utf-8", "replace")
        return found


def check(ipad, build: int, sleep=time.sleep) -> dict:
    """Opened twice, then the sample; the words of whatever failed first."""
    result = {"build": build, "passed": False, "starts": 0, "sample": None}
    asks = ["", ""] + ([" --check-sample"] if build >= SAMPLE_FROM else [])
    for ask in asks:
        before = ipad.logs()
        ipad.launch("com.apple.Preferences")
        sleep(LEAVE)
        ipad.launch(BUNDLE + ask)
        sleep(SETTLE)
        waited = SETTLE
        while True:
            new = "".join(text for name, text in ipad.logs().items() if name not in before)
            read = judge_sample(new)
            if not ask or read is not None or waited >= SAMPLE_WAIT:
                break
            sleep(10)
            waited += 10
        if wrong := judge_start(new):
            return {**result, "why": wrong}
        result["starts"] += 1
        if ask:
            if read is None:
                return {**result, "why": f"the sample was not read within {SAMPLE_WAIT} s"}
            result["sample"] = read[1]
            if not read[0]:
                return {**result, "why": "the sample did not read right: " + read[1]}
    return {**result, "passed": True}


def words(result: dict) -> str:
    if "build" not in result:
        return "iPad check: " + result.get("why", "never run")
    sample = f", sample {result['sample']}" if result.get("sample") else ", sample not asked for (an older build)" if result["passed"] else ""
    return (f"iPad check: build {result['build']} {'passed' if result['passed'] else 'FAILED, ' + result.get('why', '')}, "
            f"{result['starts']} starts{sample}, {result.get('device', '')}, {result.get('when', '')}")


def self_test() -> int:
    wrong = []

    def expect(what, held):
        if not held:
            wrong.append(what)

    start = "2026-12-24T10:00:00.000Z  INFO   app.start      version=1\n2026-12-24T10:00:00.200Z  INFO   app.shown      ms=200\n"
    sample = "2026-12-24T10:00:15.000Z  INFO   check.sample   passed=True holes=25 bulls=25 expected=25 failure=\"\" ms=11300\n"
    expect("a good start", judge_start(start) is None)
    expect("no start", judge_start("") is not None)
    expect("nothing drawn", "never drew" in (judge_start(start.splitlines()[0]) or ""))
    expect("an error", "an error" in (judge_start(start + "2026-12-24T10:00:01.000Z  ERROR  read.stage     x=1\n") or ""))
    expect("a warning is not an error", judge_start(start + "2026-12-24T10:00:01.000Z  WARN   app.unclean    pid=1\n") is None)
    expect("the sample read", judge_sample(sample) == (True, "25 of 25 holes at 25 bulls in 11.3 s"))
    expect("the sample wrong", judge_sample(sample.replace("True", "False").replace("holes=25", "holes=24"))[0] is False)
    expect("no sample yet", judge_sample(start) is None)
    expect("a passed build is left", not due(279, {"build": 279, "passed": True}, False))
    expect("a failed build again", due(279, {"build": 279, "passed": False}, False) and due(280, {"build": 279, "passed": True}, False))

    class MadeUp:
        def __init__(self, texts):
            self.texts, self.files, self.asked = list(texts), {"old.log": start}, []

        def logs(self):
            return dict(self.files)

        def launch(self, what):
            self.asked.append(what)
            if what.startswith(BUNDLE):
                self.files[f"{len(self.asked)}.log"] = self.texts.pop(0)

    good = MadeUp([start, start, start + sample])
    expect("three starts pass", check(good, SAMPLE_FROM, lambda s: None)["passed"])
    expect("the sample asked for last", good.asked[-1] == BUNDLE + " --check-sample" and good.asked[0] == "com.apple.Preferences")
    older = MadeUp([start, start])
    expect("an older build is only opened", check(older, SAMPLE_FROM - 1, lambda s: None)["passed"] and len(older.asked) == 4)
    second = check(MadeUp([start, "", start]), SAMPLE_FROM, lambda s: None)
    expect("the second start is judged by its own log", not second["passed"] and second["starts"] == 1)
    expect("no result fails", "not read" in check(MadeUp([start] * 3), SAMPLE_FROM, lambda s: None)["why"])
    for what in wrong:
        print("FAILED:", what)
    print(f"ipad-check.py self-test: {'failed' if wrong else 'passed'}")
    return 1 if wrong else 0


def main() -> int:
    parser = argparse.ArgumentParser(description="GroupLab opened twice and a sample read on the iPad on the cable.")
    parser.add_argument("--again", action="store_true")
    parser.add_argument("--record", action="store_true")
    parser.add_argument("--self-test", action="store_true")
    args = parser.parse_args()
    if args.self_test:
        return self_test()
    if importlib.util.find_spec("pymobiledevice3") is None:
        if PMD3.is_file() and Path(sys.executable).resolve() != PMD3.resolve():
            return subprocess.run([str(PMD3), "-X", "utf8", str(Path(__file__).resolve()), *sys.argv[1:]]).returncode
        print("iPad check: pymobiledevice3 is not on this computer")
        return 0

    last = json.loads(RESULT.read_text(encoding="utf-8")) if RESULT.is_file() else {}
    ipad = None
    try:
        if not ipad_logs().devices():
            print("iPad check: no iPad on the cable")
            return 0
        ipad = Ipad()
        build = ipad.build()
        if build is None:
            print("iPad check: GroupLab is not on the iPad")
            return 0
        if due(build, last, args.again):
            last = {**check(ipad, build), "device": ipad.describe(), "when": dt.datetime.now(dt.timezone.utc).strftime("%Y-%m-%d %H:%M UTC")}
            RESULT.parent.mkdir(parents=True, exist_ok=True)
            RESULT.write_text(json.dumps(last, indent=2) + "\n", encoding="utf-8", newline="\n")
    except Exception as error:  # the cable, the lock or Apple's service: said by kind, never by its own words, which can name the device
        print(f"iPad check: not done, {error if isinstance(error, RuntimeError) else type(error).__name__}")
        return 0
    finally:
        if ipad is not None:
            ipad.usb.close()
    print(words(last))
    if args.record:
        kept = json.loads(COMPILE_ALL.read_text(encoding="utf-8"))
        kept["device_check"] = last
        COMPILE_ALL.write_text(json.dumps(kept, indent=2) + "\n", encoding="utf-8", newline="\n")
    return 0 if last.get("passed") else 1


if __name__ == "__main__":
    sys.exit(main())
