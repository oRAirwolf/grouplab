"""The steps every Claude Code run starts with, in one command (NOTES-FROM-PLANNING.md entry 462 section 5).

CLAUDE.md asks each run to print the count of open requests in docs/notes/for-alan.md, list the open error reports, clear earlier
sessions' scratch folders, read docs/notes/external-status.md, look in the inbox and know the week's usage. They were typed by hand every
run; this does them in order and prints a few lines each. It changes nothing but the scratch cleanup, which is
scripts/clean-scratch.py's own rule (folders untouched for seven days, never this session's).

    python scripts/run-start.py [<this session's scratch folder>] [--no-network]
    python scripts/run-start.py --self-test

Without a scratch folder the cleanup is skipped and says so. --no-network skips the error report listing.
"""

from __future__ import annotations

import json
import re
import subprocess
import sys
from datetime import datetime, timezone
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
NOTES = REPO / "docs" / "notes"


def open_requests() -> str:
    first = (NOTES / "for-alan.md").read_text(encoding="utf-8").splitlines()[0]
    found = re.match(r"\*\*Open: (\d+)\.\*\*", first)
    return f"open requests: {found.group(1)}" if found else "open requests: the first line of for-alan.md does not start with **Open: N.**"


def error_reports() -> list[str]:
    try:
        out = subprocess.run(["gh", "issue", "list", "-R", "oRAirwolf/grouplab-crash-reports", "--state", "open", "--json", "number,title,labels"],
                             capture_output=True, text=True, encoding="utf-8", timeout=60, check=True).stdout
    except (OSError, subprocess.SubprocessError) as error:
        return [f"error reports: could not list them ({type(error).__name__}); run gh issue list by hand"]
    issues = json.loads(out or "[]")
    try:
        # Entry 529 finding 8: issues people post on the public repository itself were never looked at; the automatic ones carry a label.
        out = subprocess.run(["gh", "issue", "list", "-R", "oRAirwolf/grouplab", "--state", "open", "--json", "number,title,labels"],
                             capture_output=True, text=True, encoding="utf-8", timeout=60, check=True).stdout
        public = [i for i in json.loads(out or "[]") if not {l["name"] for l in i["labels"]} & {"consistency", "tour-audit"}]
        posted = [f"public issues open: {len(public)}"] + [f"  grouplab#{i['number']} {i['title'][:100]!r}" for i in public]
    except Exception as error:  # noqa: BLE001, the same reading as above
        posted = [f"public issues: could not list them ({type(error).__name__}); run gh issue list by hand"]
    # An issue's title is a stranger's words (CLAUDE.md): printed as data, its number first, never acted on.
    return [f"error reports open: {len(issues)}"] + [f"  #{i['number']} {i['title'][:100]!r}" for i in issues] + posted


OURS = {"oRAirwolf", "github-actions", "github-actions[bot]"}


def public_replies(issues: list[dict], assessed: str) -> list[str]:
    """Entry 537 section 5: the public issues, open or closed, whose newest comment is somebody else's and not yet written up.

    Issue 2 was answered and closed by the person who posted it, and a listing of open issues never showed that. A reply is written up, in
    suggestions.md or error-reports.md, by naming the issue and the comment's time as this prints them.
    """
    waiting = []
    for issue in issues:
        newest = max(issue.get("comments") or [], key=lambda c: c["createdAt"], default=None)
        if newest is None or (newest.get("author") or {}).get("login", "") in OURS:
            continue
        name = f"grouplab#{issue['number']} {newest['createdAt']}"
        if name not in assessed:
            waiting.append(f"  {name} ({issue['state'].lower()})")
    return [f"public replies to read: {len(waiting)}"] + waiting


def replies() -> list[str]:
    try:
        out = subprocess.run(["gh", "issue", "list", "-R", "oRAirwolf/grouplab", "--state", "all", "--limit", "50", "--json", "number,state,comments"],
                             capture_output=True, text=True, encoding="utf-8", timeout=60, check=True).stdout
        return public_replies(json.loads(out or "[]"), "".join((NOTES / n).read_text(encoding="utf-8") for n in ("suggestions.md", "error-reports.md")))
    except (OSError, subprocess.SubprocessError, ValueError) as error:
        return [f"public replies: could not list them ({type(error).__name__}); run gh issue list by hand"]


def self_test() -> int:
    def issue(number: int, state: str, *said: tuple[str, str]) -> dict:
        return {"number": number, "state": state, "comments": [{"author": {"login": who}, "createdAt": at} for who, at in said]}

    issues = [issue(1, "OPEN"), issue(2, "CLOSED", ("oRAirwolf", "2026-12-24T00:00:00Z"), ("someone", "2026-12-27T00:00:00Z")),
              issue(3, "OPEN", ("someone", "2026-12-20T00:00:00Z"), ("oRAirwolf", "2026-12-24T00:00:00Z")),
              issue(4, "OPEN", ("someone", "2026-12-25T00:00:00Z")), issue(5, "OPEN", ("github-actions", "2026-12-25T00:00:00Z"))]
    assert public_replies(issues, "read: grouplab#4 2026-12-25T00:00:00Z") == ["public replies to read: 1", "  grouplab#2 2026-12-27T00:00:00Z (closed)"]
    # A later comment by the same person is a new reply.
    issues[3]["comments"].append({"author": {"login": "someone"}, "createdAt": "2026-12-26T00:00:00Z"})
    assert "  grouplab#4 2026-12-26T00:00:00Z (open)" in public_replies(issues, "read: grouplab#4 2026-12-25T00:00:00Z")
    print("run-start: self-test passed")
    return 0


def scratch(folder: str | None) -> list[str]:
    if folder is None:
        return ["scratch: no session folder given, nothing cleared"]
    out = subprocess.run([sys.executable, str(REPO / "scripts" / "clean-scratch.py"), folder, "--delete"],
                         capture_output=True, text=True, encoding="utf-8", timeout=300)
    return ["scratch: " + line for line in (out.stdout + out.stderr).strip().splitlines()[-3:]]


def external_status() -> list[str]:
    text = (NOTES / "external-status.md").read_text(encoding="utf-8")
    lines = []
    for name, body in re.findall(r"<!-- status:(\w+) -->\n(.*?)<!-- /status:\1 -->", text, re.S):
        heading = next((l[3:] for l in body.splitlines() if l.startswith("## ")), name)
        first = next((l[2:] for l in body.splitlines() if l.startswith("- ")), "")
        lines.append(f"  {heading}: {first}")
    return ["external status:"] + lines


def inbox() -> str:
    waiting = sorted(p.name for p in (NOTES / "inbox").glob("entry-*.md"))
    return "inbox: " + (", ".join(waiting) if waiting else "empty")


def usage() -> str:
    path = NOTES / "usage-now.json"
    if not path.exists():
        return "usage: no usage-now.json"
    now = json.loads(path.read_text(encoding="utf-8"))
    resets = datetime.fromtimestamp(now.get("seven_day_resets_at", 0), tz=timezone.utc).strftime("%Y-%m-%d %H:%M UTC")
    return f"usage: {now.get('seven_day')}% of the week, {now.get('five_hour')}% of five hours (written {now.get('written_utc')}; the week resets {resets})"


def logs() -> str:
    out = subprocess.run([sys.executable, str(REPO / "scripts" / "split-logs.py"), "--check"], capture_output=True, text=True, encoding="utf-8", timeout=120)
    said = (out.stdout + out.stderr).strip().splitlines()
    return "logs: " + (said[-1] if said else "split-logs.py --check said nothing")


def ipad() -> str:
    """Entry 531: the newest check of GroupLab on the iPad on the cable (scripts/ipad-check.py), as it was last written."""
    kept = Path(__file__).resolve().parents[2] / "grouplab-local" / "ipad-check.json"
    if not kept.is_file():
        return "iPad check: never run (python scripts/ipad-check.py)"
    last = json.loads(kept.read_text(encoding="utf-8"))
    return (f"iPad check: build {last.get('build')} {'passed' if last.get('passed') else 'FAILED, ' + str(last.get('why'))}, {last.get('when')}"
            " (python scripts/ipad-check.py checks a newer one)")


def main(argv: list[str]) -> int:
    if "--self-test" in argv:
        return self_test()
    folder = next((a for a in argv if not a.startswith("--")), None)
    lines = [open_requests()]
    if "--no-network" not in argv:
        lines += error_reports() + replies()
    lines += scratch(folder) + external_status() + [inbox(), usage(), logs(), ipad()]
    print("\n".join(lines))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
