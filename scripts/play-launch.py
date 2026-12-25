#!/usr/bin/env python3
"""The day GroupLab's public Google Play listing opens, prepared ahead and held behind one switch (entry 532 section 5).

Every public sentence that changes that day is written in docs/play-launch.json already: the file, the words now and the words then. The
switch is .github/workflows/play-launch.yml. Every six hours it asks Google's public store page, as a visitor who is not signed in; the day
the page answers, it puts the words in, checks them, pushes them, publishes the site and tells Alan at the top of for-alan.md.

    python scripts/play-launch.py --check           every sentence that will change is still in its file, once
    python scripts/play-launch.py --public          "public" or "not public yet", from the store page; exit 0 either way, 2 if it did not answer
    python scripts/play-launch.py --apply [--date]  puts the words in; refuses a second time
    python scripts/play-launch.py --tell            only the line for Alan, when a check stopped the words
    python scripts/play-launch.py --self-test
"""
from __future__ import annotations

import argparse
import datetime
import json
import re
import sys
import tempfile
import time
import urllib.error
import urllib.request
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
LISTING = "https://play.google.com/store/apps/details?id=org.grouplab.app"
PLAN = "docs/play-launch.json"
TELL = "docs/notes/for-alan.md"


def newest_nightly(root: Path) -> str:
    found = re.search(r"1\.0\.0-nightly\.\d+", (root / "docs" / "RELEASE-NOTES.md").read_text(encoding="utf-8"))
    return found.group(0) if found else ""


def problems(root: Path, plan: dict) -> list[str]:
    """What would stop the words going in: a sentence that is not in its file exactly once, or a dash the documents do not carry."""
    found, held = [], {}
    for i, change in enumerate(plan["changes"], 1):
        file = change["file"]
        if file not in held:
            held[file] = (root / file).read_text(encoding="utf-8")
        count = held[file].count(change["old"])
        if count != 1:
            found.append(f"change {i}, {file}: its words are there {count} times, not once: {change['old'][:70]}...")
        held[file] = held[file].replace(change["old"], change["new"], 1)
        if chr(0x2014) in change["new"]:
            found.append(f"change {i}, {file}: the new words carry an em dash")
    return found


def apply(root: Path, plan: dict, date: datetime.date) -> list[str]:
    """Puts every change in, or none. Returns what stopped it."""
    if plan.get("applied"):
        return [f"the words went in on {plan['applied']} already"]
    stopped = problems(root, plan)
    if stopped:
        return stopped
    said = f"{date.day} {date:%B %Y}"
    nightly = newest_nightly(root)
    fill = lambda words: words.replace("{DATE}", said).replace("{NIGHTLY}", nightly)
    for change in plan["changes"]:
        path = root / change["file"]
        with path.open(encoding="utf-8", newline="") as f:
            text = f.read()
        crlf = "\r\n" in text
        text = text.replace("\r\n", "\n").replace(change["old"], fill(change["new"]), 1)
        path.write_bytes((text.replace("\n", "\r\n") if crlf else text).encode("utf-8"))
    book_path = root / "docs" / "claims-backing.json"
    raw = book_path.read_bytes()
    book = json.loads(raw)
    for sentence in plan["claims"]:
        book["backed"][fill(sentence)] = {"kind": "decided", "where": fill(plan["backing"])}
    indent = len(re.search(rb"\n( +)\"", raw).group(1))
    book_path.write_bytes((json.dumps(book, ensure_ascii=False, indent=indent) + "\n").encode("utf-8"))
    plan["applied"] = date.isoformat()
    (root / PLAN).write_bytes((json.dumps(plan, ensure_ascii=False, indent=2) + "\n").encode("utf-8"))
    return []


def tell(root: Path, date: datetime.date, words_in: bool = True) -> None:
    """The line for Alan, above the first section of for-alan.md, once."""
    path = root / TELL
    text = path.read_text(encoding="utf-8").replace("\r\n", "\n")
    mark = "**GroupLab is public on Google Play**"
    pages = "The site, the README and the guides say so from today."
    waiting = "A check stopped the site's words, which Code puts right."
    if mark in text:
        if words_in and waiting in text:
            path.write_bytes(text.replace(waiting, pages, 1).encode("utf-8"))
        return
    line = (f"{mark} since {date.isoformat()}: {LISTING} opens for anybody, signed in or not. {pages if words_in else waiting} "
            "Your own Discord announcement can go out now.\n\n")
    at = text.index("\n## ") + 1
    path.write_bytes((text[:at] + line + text[at:]).encode("utf-8"))


def is_public(status: int, page: str) -> bool:
    """The store page of an app nobody may see yet is Google's 404; a public one is 200 and names the package."""
    return status == 200 and "org.grouplab.app" in page and "GroupLab" in page


def ask() -> bool | None:
    """Whether the public page answers a visitor who is not signed in; None when Google did not say, which is never read as an answer."""
    for attempt in range(3):
        try:
            request = urllib.request.Request(LISTING + "&hl=en&gl=US", headers={"User-Agent": "Mozilla/5.0"})
            with urllib.request.urlopen(request, timeout=30) as answer:
                return is_public(answer.status, answer.read().decode("utf-8", "replace"))
        except urllib.error.HTTPError as e:
            if e.code == 404:
                return False
        except (urllib.error.URLError, TimeoutError, ConnectionError):
            pass
        if attempt < 2:
            time.sleep(10)
    return None


def self_test() -> int:
    wrong = []
    with tempfile.TemporaryDirectory() as t:
        root = Path(t)
        (root / "docs" / "notes").mkdir(parents=True)
        (root / "docs" / "RELEASE-NOTES.md").write_text("## 1.0.0-nightly.290\n", encoding="utf-8")
        (root / "docs" / "claims-backing.json").write_text('{\n  "backed": {},\n  "rules": []\n}\n', encoding="utf-8")
        (root / TELL).write_text("Open: 1\n\n## 1. A request\n", encoding="utf-8")
        (root / "a.md").write_bytes(b"One.\r\nNot yet.\r\n")
        plan = {"applied": None, "backing": "seen {DATE}", "claims": ["Open since {DATE}, {NIGHTLY}."],
                "changes": [{"file": "a.md", "old": "Not yet.", "new": "Open since {DATE}, {NIGHTLY}."}]}
        day = datetime.date(2026, 12, 30)
        if problems(root, plan):
            wrong.append("a plan that fits")
        if not problems(root, {**plan, "changes": [{"file": "a.md", "old": "Gone.", "new": "x"}]}):
            wrong.append("a sentence that is gone")
        if apply(root, plan, day) or (root / "a.md").read_bytes() != b"One.\r\nOpen since 30 December 2026, 1.0.0-nightly.290.\r\n":
            wrong.append("the words going in")
        if "Open since 30 December 2026, 1.0.0-nightly.290." not in json.loads((root / "docs" / "claims-backing.json").read_text(encoding="utf-8"))["backed"]:
            wrong.append("the backing going in")
        if not apply(root, plan, day):
            wrong.append("a second time")
        tell(root, day, words_in=False)
        tell(root, day)
        tell(root, day)
        told = (root / TELL).read_text(encoding="utf-8")
        if told.count(LISTING) != 1 or "A check stopped" in told or told.index(LISTING) > told.index("## 1."):
            wrong.append("telling Alan once")
    if is_public(404, "") or is_public(200, "Sign in") or not is_public(200, "GroupLab org.grouplab.app"):
        wrong.append("reading the store page")
    print("play-launch.py self-test: " + ("failed: " + ", ".join(wrong) if wrong else "passed"))
    return 1 if wrong else 0


def main() -> int:
    parser = argparse.ArgumentParser()
    for name in ("--check", "--public", "--apply", "--tell", "--self-test"):
        parser.add_argument(name, action="store_true")
    parser.add_argument("--date", type=datetime.date.fromisoformat, default=datetime.datetime.now(datetime.timezone.utc).date())
    args = parser.parse_args()
    if args.self_test:
        return self_test()
    if args.public:
        said = ask()
        print("Google did not say" if said is None else "public" if said else "not public yet")
        return 2 if said is None else 0
    if args.tell:
        tell(REPO, args.date, words_in=False)
        return 0
    plan = json.loads((REPO / PLAN).read_text(encoding="utf-8"))
    if args.check:
        found = [] if plan.get("applied") else problems(REPO, plan)
        print("\n".join(found) if found else f"the launch words went in on {plan['applied']}" if plan.get("applied")
              else f"{len(plan['changes'])} changes are ready for the day the Google Play listing opens")
        return 1 if found else 0
    if args.apply:
        found = apply(REPO, plan, args.date)
        if found:
            print("\n".join(found), file=sys.stderr)
            return 1
        tell(REPO, args.date)
        print(f"{len(plan['changes'])} changes are in")
        return 0
    parser.print_help()
    return 2


if __name__ == "__main__":
    sys.exit(main())
