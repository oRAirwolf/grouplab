#!/usr/bin/env python3
"""Whether GroupLab Dev's scenario really ran on each Test Lab phone (request 62).

Test Lab says "Passed" for a game loop that did not crash, also when it was cut off at the time limit or never read the scenario. So each
phone's own results.json is read: every phone asked for must have one, and every step in it must have passed.

    python scripts/testlab-results.py <folder of one run's results> <devices.txt>
    python scripts/testlab-results.py --self-test
"""

import json
import sys
import tempfile
from pathlib import Path


def phone_names(devices: str) -> list[str]:
    """Test Lab's folder for each line of devices.txt: model-version-locale-orientation."""
    return ["-".join(part.split("=", 1)[1] for part in line.split(",")) for line in devices.splitlines() if line.strip()]


def judge(folder: Path) -> tuple[bool, str]:
    """One phone's verdict, from the scenario's own results."""
    found = sorted(folder.rglob("results.json")) if folder.is_dir() else []
    if not found:
        return False, "no results came back, so the scenario did not finish"
    try:
        results = json.loads(found[0].read_text(encoding="utf-8"))
        steps = results.get("steps") or []
        bad = [f"step {i} ({s.get('do', '?')}): {s.get('detail', '')}" for i, s in enumerate(steps, 1) if s.get("ok") is not True]
    except (ValueError, AttributeError, OSError) as e:
        return False, f"results.json could not be read ({type(e).__name__})"
    if results.get("error"):
        return False, str(results["error"])
    if bad:
        return False, f"{len(bad)} of {len(steps)} steps failed; {'; '.join(bad)}"
    if not steps or results.get("ok") is not True:
        return False, "the scenario did not say it passed"
    return True, f"all {len(steps)} steps passed"


def report(root: Path, devices: str) -> bool:
    names = phone_names(devices)
    good = bool(names)
    print("### What GroupLab Dev did on each phone\n")
    for name in names:
        ok, why = judge(root / name)
        good &= ok
        print(f"- {name}: {'passed' if ok else 'FAILED'}, {why}")
    if not names:
        print("- no phone was asked for")
    return good


def self_test() -> int:
    line = "model=b0q,version=34,locale=en,orientation=portrait"
    step = {"do": "open", "ok": True}
    cases = [
        ("all passed", {"ok": True, "steps": [step]}, True),
        ("a step failed", {"ok": False, "steps": [step, {"do": "wait", "ok": False, "detail": "not shown"}]}, False),
        ("no steps", {"ok": True, "steps": []}, False),
        ("an error", {"ok": False, "error": "no scenario", "steps": []}, False),
        ("not finished", None, False),
    ]
    wrong = [] if phone_names(line + "\n") == ["b0q-34-en-portrait"] else ["the phone's folder name"]
    for name, results, want in cases:
        with tempfile.TemporaryDirectory() as t:
            if results is not None:
                folder = Path(t) / "b0q-34-en-portrait" / "artifacts" / "results"
                folder.mkdir(parents=True)
                (folder / "results.json").write_text(json.dumps(results), encoding="utf-8")
            if judge(Path(t) / "b0q-34-en-portrait")[0] is not want:
                wrong.append(name)
    print("testlab-results.py self-test: " + ("failed: " + ", ".join(wrong) if wrong else "passed"))
    return 1 if wrong else 0


if __name__ == "__main__":
    if sys.argv[1:] == ["--self-test"]:
        sys.exit(self_test())
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    sys.exit(0 if report(Path(sys.argv[1]), Path(sys.argv[2]).read_text(encoding="utf-8")) else 1)
