#!/usr/bin/env python3
"""The nightly backup's rules that decide what is deleted, NOTES-FROM-PLANNING.md entry 222 sections 3.1 and 3.2.

It checks the retention rule (7 daily, 4 weekly on Sundays, 6 monthly) over a year of nightly backups, and that nothing the backup must
never carry can be chosen: the keys folder, build output and its own earlier copies.

    python3 tests/python/backup-tests.py
"""

from __future__ import annotations

import importlib.util
import sys
from datetime import date, datetime, timedelta, timezone
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("backup", REPO / "scripts" / "backup.py")
backup = importlib.util.module_from_spec(spec)
spec.loader.exec_module(backup)

passed = 0
failed: list[str] = []


def check(what: str, ok: bool, detail: str = "") -> None:
    global passed
    if ok:
        passed += 1
        print("ok   " + what)
    else:
        failed.append(what + (": " + detail if detail else ""))
        print("FAIL " + what + (": " + detail if detail else ""))


today = date(2026, 9, 25)
nights = [today - timedelta(days=n) for n in range(365)]
tags = [f"backup-{d.isoformat()}" for d in nights]
kept = backup.keep(tags, today)
check("the newest seven nights are kept", all(f"backup-{(today - timedelta(days=n)).isoformat()}" in kept for n in range(7)))
sundays = [d for d in nights if d.weekday() == 6][:4]
check("the newest four Sundays are kept", all(f"backup-{d.isoformat()}" in kept for d in sundays))
firsts = [d for d in nights if d.day == 1][:6]
check("the first of each of the newest six months is kept", all(f"backup-{d.isoformat()}" in kept for d in firsts), str(sorted(kept)))
check("nothing else is kept", len(kept) <= 7 + 4 + 6, str(len(kept)))
check("a year-old backup goes", f"backup-{nights[-1].isoformat()}" not in kept)
check("a release that is not a backup is never counted", backup.keep(tags + ["archive-2026-09", "backup-notadate"], today) == kept)

check("the keys folder is never read", not backup.included(backup.DEV / "keys" / "anything.key"))
check("build output is never read", not backup.included(backup.DEV / "grouplab-local" / "x" / "bin" / "a.dll"))
check("the backup's own earlier copy is never read", not backup.included(backup.LOCAL / "backups" / "local.zip"))
check("an ordinary file is read", backup.included(backup.DEV / "grouplab-local" / "corpus.json"))

# Entry 489 section 1: a night whose backup never wrote its line is named in the weekly line, and a failed run says which part failed.
spec = importlib.util.spec_from_file_location("automation_report", REPO / "scripts" / "automation-report.py")
report = importlib.util.module_from_spec(spec)
spec.loader.exec_module(report)
nights = [f"2026-11-{d:02d} 09:30 Nightly, Discord attachments, exit 0" for d in range(4, 16)]
nights += [f"2026-11-{d:02d} 09:42 Nightly, backup, exit 0" for d in range(4, 16) if d != 10]
log_text = chr(10).join(nights) + chr(10)
check("a night with no backup line is found", report.silent_nights(log_text, date(2026, 11, 15)) == [date(2026, 11, 10)])
check("a full week has none", report.silent_nights(log_text.replace("2026-11-10 09:30 Nightly, Discord attachments, exit 0",
                                                                     "2026-11-10 09:43 Nightly, backup, exit 1"), date(2026, 11, 15)) == [])
check("the weekly line says it plainly", "no backup line on 10 November" in report.line({}, log_text, date(2026, 11, 15)))
check("a part that fails names itself", str(backup.PartFailed("upload", "gh release upload did not answer")).startswith("upload:"))

# 16 and 17 November 2026: the bundle passed 1.9 GB and two nights failed. A file over the part size is cut into parts that join back
# byte for byte; a part that is wrong is refused; and a backup from before the split needs no joining.
import json
import os
import tempfile

with tempfile.TemporaryDirectory(dir=os.environ.get("TMP")) as tmp:
    folder = Path(tmp)
    data = bytes(range(256)) * 41 + b"tail"
    whole = folder / "grouplab.bundle"
    whole.write_bytes(data)
    digest = backup.sha256(whole)
    pieces = backup.split(whole, 4096)
    check("a file over the part size is cut into numbered parts", [p.name for p in pieces] == [f"grouplab.bundle.{n:03d}" for n in (1, 2, 3)],
          str([p.name for p in pieces]))
    check("no part is over the part size, and the whole is gone", all(p.stat().st_size <= 4096 for p in pieces) and not whole.exists())
    manifest = {"joined": [{"name": "grouplab.bundle", "bytes": len(data), "sha256": digest, "parts": [p.name for p in pieces]}]}
    check("the parts join back to the same file", backup.join(folder, manifest) == ["grouplab.bundle"] and whole.read_bytes() == data)
    check("the parts are deleted once joined", not any(p.exists() for p in pieces))
    exact = folder / "exact.bin"
    exact.write_bytes(b"x" * 8192)
    check("a file of exactly two parts makes two parts, not an empty third", len(backup.split(exact, 4096)) == 2)
    pieces = backup.split(whole, 4096)
    pieces[1].write_bytes(b"0" * 4096)
    try:
        backup.join(folder, manifest)
        check("a damaged part is refused", False)
    except RuntimeError as e:
        check("a damaged part is refused", "does not match" in str(e))
    check("a backup from before the split joins nothing", backup.join(folder, {"assets": []}) == [])
    check("the part size is well under what a release asset may be", backup.PART_BYTES <= backup.MOST_ASSET // 1.5)

check("a failed backup puts its own line in for-alan.md", (report.failure({"backup": {"at": "2026-11-17T09:30:00Z", "ok": False, "error": "x"}})
                                                         or "").startswith("**The nightly backup failed on 17 November**"))
check("a failed restore test does too", "restore test failed" in (report.failure({"backup": {"ok": True}, "restoreTest": {"ok": False}}) or ""))
check("a good night has no such line", report.failure({"backup": {"ok": True}, "restoreTest": {"ok": True}}) is None)
# Entry 499 section 0: a night that never started writes nothing, so a backup more than 26 hours old says so the same day.
now = datetime(2026, 11, 18, 16, 0, tzinfo=timezone.utc)
check("a backup 30 hours old is a night that never started", "No nightly backup since 17 November" in (report.failure(
    {"backup": {"at": "2026-11-17T09:30:00Z", "ok": True}, "restoreTest": {"ok": True}}, now) or ""))
check("a backup 7 hours old is not", report.failure({"backup": {"at": "2026-11-18T09:30:00Z", "ok": True}, "restoreTest": {"ok": True}}, now) is None)
# 3 December 2026: the backup's window was closed part way, so the log stops at "started" while automation.json holds a good night.
good = {"backup": {"at": "2026-12-02T09:41:52Z", "ok": True}, "restoreTest": {"ok": True}}
cut = ("2026-12-02 09:30 Nightly, backup, started\n2026-12-02 09:41 Nightly, backup, exit 0\n09:41:52 result: backup ok\n"
       "2026-12-03 09:30 Nightly, Discord attachments, started\n2026-12-03 09:30 Nightly, Discord attachments, exit 0\n"
       "2026-12-03 09:30 Nightly, backup, started\n")
later = datetime(2026, 12, 3, 11, 0, tzinfo=timezone.utc)
check("a backup that started and never ended says so the same day", (report.failure(good, later, cut) or "").startswith(
    "**The nightly backup failed on 3 December**") and "09:30 UTC" in report.failure(good, later, cut))
check("one still inside its hour is left running", report.failure(good, datetime(2026, 12, 3, 10, 0, tzinfo=timezone.utc), cut) is None)
check("one that wrote its exit line is not stopped", report.failure(good, later, cut + "2026-12-03 09:42 Nightly, backup, exit 0\n") is None)
check("a log ending on a finished night is not stopped", report.stopped_run(cut.rsplit("2026-12-03", 1)[0], later) is None)

# Entry 539: the 20 September range day is in the backup; an old Git lock is said, a fresh one is not; and the scratch folder is cleared by age.
check("the 20 September range day is backed up", any(inside == "grouplab-range-2026-09-20" for _, inside in backup.SOURCES)
      and backup.included(backup.DEV / "grouplab-range-2026-09-20" / "photos" / "a.jpg"))
spec = importlib.util.spec_from_file_location("cleanup", REPO / "scripts" / "cleanup.py")
cleanup = importlib.util.module_from_spec(spec)
spec.loader.exec_module(cleanup)
with tempfile.TemporaryDirectory() as folder:
    git = Path(folder) / ".git"
    (git / "objects").mkdir(parents=True)
    check("no lock, no line", report.stale_locks(git) is None)
    lock = git / "objects" / "maintenance.lock"
    lock.touch()
    check("a lock from this minute is a Git at work", report.stale_locks(git) is None)
    os.utime(lock, (datetime(2026, 10, 4, 12, 25, tzinfo=timezone.utc).timestamp(),) * 2)
    check("a lock over a day old is said, with its day", "`.git/objects/maintenance.lock` since 4 October" in (report.stale_locks(git) or ""))

    cleanup.REPO = Path(folder)
    alt = Path(folder) / "bin" / "alt"
    long_ago = datetime.now(timezone.utc).timestamp() - 8 * 86400
    for name in ("old.log", "tour/a.png", "t/old/x.log", "t/new/x.log", "busy/old.txt", "busy/new.txt"):
        f = alt / name
        f.parent.mkdir(parents=True, exist_ok=True)
        f.write_text("x", encoding="utf-8")
        if "new" not in name:
            os.utime(f, (long_ago, long_ago))
    for d in (alt / "tour", alt / "busy", alt / "t", alt / "t" / "old"):
        os.utime(d, (long_ago, long_ago))
    went = {p.relative_to(alt).as_posix() for p in cleanup.to_trash()}
    check("scratch nothing has touched for a week goes, and what is in use stays", went == {"old.log", "tour", "t/old"}, str(went))

print(f"backup tests: {passed} passed, {len(failed)} failed")
for f in failed:
    print("  FAILED  " + f)
sys.exit(0 if not failed else 1)
