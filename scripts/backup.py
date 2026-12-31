#!/usr/bin/env python3
"""The nightly backup and the weekly restore test, NOTES-FROM-PLANNING.md entry 222 sections 2.3, 3 and 6. Run by the scheduled tasks
that scripts/Register-GroupLabTasks.ps1 sets up, as Alan, while he is logged on; nothing here needs a password.

    python scripts/backup.py                 the nightly run: copy the archive's submissions here, then back up and prune
    python scripts/backup.py --dry-run       build everything, upload and delete nothing, say what would happen
    python scripts/backup.py --restore-test  the weekly proof: download the newest backup, check it, restore the bundle
    python scripts/backup.py --join FOLDER   in a downloaded backup, rebuild and check the files that were kept in parts

**Parts** (17 November 2026, after the bundle passed 1.9 GB and two nights failed): a file over 1 GB is uploaded as `<name>.001`,
`<name>.002` and so on; the manifest lists the parts as assets and, under `joined`, the whole file's size and SHA-256.

**What is backed up** (entry 222 section 3.1): every branch and tag of this repository and of `grouplab-testdata` as git bundles; the
files git does not hold that matter (`docs/notes/panel.md`, the `.claude` settings); `C:\\Dev\\grouplab-local` and
`C:\\Dev\\grouplab-originals`; and the text of every issue in `grouplab-crash-reports`. **Never** `C:\\Dev\\keys`, the SSH key, any token or
secret, build output, or `%TEMP%`. `C:\\Dev\\grouplab-submissions` is covered by the private archive and the copy this run makes of it.

**Where**: one release a night in the private `oRAirwolf/grouplab-backups`, tag `backup-YYYY-MM-DD`, its files and a `manifest.json` of
every file with its SHA-256. Kept: 7 daily, 4 weekly (Sundays) and 6 monthly (the first backup of a month); the rest are deleted by the
same run. The newest is also kept in `C:\\Dev\\grouplab-local\\backups`, which the next one leaves out.

**A failure** is sent as an error report to grouplab.org, the path error reports already take, so it becomes an issue Code reads at the
start of every run; and it is written to `C:\\Dev\\grouplab-local\\automation.json`, which the weekly line in for-alan.md is made from.
Everything goes through the `gh` command line as whoever is signed in; nothing here reads or prints a token.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
import platform
import shutil
import subprocess
import sys
import tempfile
import threading
import time
import urllib.parse
import urllib.request
import uuid
import zipfile
from datetime import date, datetime, timedelta, timezone
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
DEV = REPO.parent
OWNER = "oRAirwolf"
BACKUPS = f"{OWNER}/grouplab-backups"
ARCHIVE = f"{OWNER}/grouplab-submissions-archive"
LOCAL = Path(os.environ.get("GROUPLAB_LOCAL", DEV / "grouplab-local"))
SUBMISSIONS = Path(os.environ.get("GROUPLAB_SUBMISSIONS", DEV / "grouplab-submissions"))
STATUS = LOCAL / "automation.json"
KEEP_COPY = LOCAL / "backups"
ERROR_RECEIVER = "https://grouplab.org/api/error-report.php"

# What goes into local.zip, as (the folder, the name it has in the zip). Only these; nothing else on the machine is read.
SOURCES = [
    (REPO / "docs" / "notes" / "panel.md", "repository/docs/notes/panel.md"),
    (REPO / ".claude", "repository/.claude"),
    (LOCAL, "grouplab-local"),
    (DEV / "grouplab-originals", "grouplab-originals"),
    # Entry 539 section 2: the range day the tests and the research refer to, which had no second copy anywhere until 30 December 2026.
    (DEV / "grouplab-range-2026-09-20", "grouplab-range-2026-09-20"),
]
NEVER = {"bin", "obj", "out", "backups", "node_modules", "__pycache__", ".git"}
NEVER_PATHS = [DEV / "keys"]
MOST_ASSET = 1900 * 1024 * 1024
PART_BYTES = int(os.environ.get("GROUPLAB_BACKUP_PART_BYTES", str(1024 * 1024 * 1024)))  # 1 GiB a part, well under MOST_ASSET
# Entry 489 section 1: on 3 and 10 November the backup left no line at all, because a step that hangs never ends and the automation log is
# written when a step ends. Every gh call now has a time limit and one retry, the whole run a ceiling well above its usual 8 to 14
# minutes, and every run ends with a "result:" line naming the part that failed.
GH_SECONDS = 180
UPLOAD_SECONDS = 2400
RETRY_AFTER = 30
CEILING_SECONDS = int(os.environ.get("GROUPLAB_BACKUP_CEILING_SECONDS", str(50 * 60)))
# A test hook for the dry run that proves the failure line: the named part's gh call stands in for one that never answers.
FORCE_TIMEOUT = os.environ.get("GROUPLAB_BACKUP_FORCE_TIMEOUT", "")
PART = {"now": "starting"}


class PartFailed(RuntimeError):
    """A part of the backup that failed after its retry: create, upload, local copy, pruning and the rest."""

    def __init__(self, part: str, detail: str):
        super().__init__(f"{part}: {detail}")
        self.part = part


def part(name: str) -> None:
    PART["now"] = name


def log(message: str) -> None:
    print(datetime.now(timezone.utc).strftime("%H:%M:%S ") + message, flush=True)


def gh(*args: str, check: bool = True, seconds: int = GH_SECONDS, binary: bool = False) -> subprocess.CompletedProcess:
    """gh with a time limit and one retry after a short wait; a second failure raises PartFailed naming the part it was in."""
    command = ["gh", *args]
    if FORCE_TIMEOUT and FORCE_TIMEOUT == PART["now"]:
        command, seconds = [sys.executable, "-c", "import time; time.sleep(600)"], 2
    wait = 1 if FORCE_TIMEOUT else RETRY_AFTER
    said = ""
    for attempt in (1, 2):
        try:
            if binary:
                run = subprocess.run(command, capture_output=True, timeout=seconds)
            else:
                run = subprocess.run(command, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=seconds)
        except subprocess.TimeoutExpired:
            said = f"gh {' '.join(args[:3])} did not answer within {seconds} s"
        else:
            if run.returncode == 0 or not check:
                return run
            err = run.stderr if isinstance(run.stderr, str) else run.stderr.decode("utf-8", "replace")
            said = f"gh {' '.join(args[:3])} failed: {err.strip()[:300]}"
        if attempt == 1:
            log(f"{said}; trying once more in {wait} s")
            time.sleep(wait)
    if not check:
        return subprocess.CompletedProcess(command, 1, b"" if binary else "", said)
    raise PartFailed(PART["now"], said)


def sha256(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def status(**fields) -> None:
    """Writes this run's outcome beside the others, for the weekly line."""
    LOCAL.mkdir(parents=True, exist_ok=True)
    now = json.loads(STATUS.read_text(encoding="utf-8")) if STATUS.is_file() else {}
    for key, value in fields.items():
        now[key] = value
    STATUS.write_text(json.dumps(now, indent=1) + "\n", encoding="utf-8", newline="\n")


def report_failure(what: str, detail: str, steps: list[str]) -> None:
    """A failure, as an error report: it becomes an issue in grouplab-crash-reports, which Code reads at the start of every run."""
    commit = subprocess.run(["git", "-C", str(REPO), "rev-parse", "--short", "HEAD"], capture_output=True, text=True).stdout.strip()
    report = {
        "schema": "grouplab-error-report-1",
        "report_id": uuid.uuid4().hex,
        "kind": "survived",
        "made": "automatic",
        "count": 1,
        "app": {"version": "automation", "commit": commit, "channel": "automation"},
        "environment": {"os": platform.platform()[:120], "framework": "Python " + platform.python_version(), "renderer": "none", "display_scale": 1},
        "exceptions": [{"type": f"GroupLab.Automation.{what}", "message": detail[:1900], "stack": ""}],
        "last_actions": steps[-20:],
    }
    body = urllib.parse.urlencode({"report": json.dumps(report)}).encode()
    try:
        with urllib.request.urlopen(urllib.request.Request(ERROR_RECEIVER, data=body, headers={"User-Agent": "GroupLab automation"}), timeout=30) as r:
            log(f"reported the failure ({r.status})")
    except OSError as e:
        log(f"the failure could not be reported: {type(e).__name__}")


def failure_line(failed: bool) -> None:
    """A failure rewrites the automation lines in for-alan.md at once, so the failure is there the same day; the next good run clears it."""
    try:
        text = (REPO / "docs" / "notes" / "for-alan.md").read_text(encoding="utf-8")
        if failed or "**The nightly backup failed on" in text or "**The weekly restore test failed on" in text:
            run = subprocess.run([sys.executable, str(REPO / "scripts" / "automation-report.py")], capture_output=True, text=True, timeout=120)
            log("for-alan.md: " + ("the failure line written" if failed else "the failure line cleared") if run.returncode == 0
                else f"for-alan.md could not be written: exit {run.returncode}")
    except (OSError, subprocess.SubprocessError) as e:
        log(f"for-alan.md could not be written: {type(e).__name__}")


def repository_exists(repo: str) -> bool:
    return gh("repo", "view", repo, "--json", "isPrivate", check=False).returncode == 0


README = """# GroupLab backups

Private. One release a night, `backup-YYYY-MM-DD`, written by `scripts/backup.py` in the grouplab repository: git bundles of every branch and
tag, the local-only files, and a manifest of every file's SHA-256. How to restore is in `docs/RESTORE.md` there. Never made public.
"""


def ensure_first_commit(repo: str) -> None:
    """GitHub makes no release in a repository with no commit (entry 224: the new backups repository was empty), so an empty one gets
    a README as its first commit. Nothing is written where anything already is."""
    if gh("api", f"repos/{repo}/commits?per_page=1", check=False).returncode == 0:
        return
    import base64
    gh("api", "-X", "PUT", f"repos/{repo}/contents/README.md", "-f", "message=What this repository is",
       "-f", "content=" + base64.b64encode(README.encode()).decode())
    log(f"{repo} was empty, so it now has a README as its first commit")


# ------------------------------------------------------------------------------------------------- the archive, copied here --

def sync_archive(dry: bool, steps: list[str]) -> dict:
    """Entry 222 section 2.3: every archived submission not yet in grouplab-submissions is downloaded and checked against the manifest."""
    got, checked, bad = [], 0, []
    part("copy archive")
    listed = json.loads(gh("release", "list", "-R", ARCHIVE, "--limit", "1000", "--json", "tagName").stdout or "[]")
    for tag in [r["tagName"] for r in listed if r["tagName"].startswith("archive-")]:
        with tempfile.TemporaryDirectory(prefix="gl-sync-") as tmp:
            if gh("release", "download", tag, "-R", ARCHIVE, "-p", "manifest.json", "-D", tmp, check=False).returncode != 0:
                bad.append(f"{tag}: no manifest")
                continue
            manifest = json.loads(Path(tmp, "manifest.json").read_text(encoding="utf-8-sig"))
            for entry in manifest.get("submissions", []):
                name = entry["name"]
                checked += 1
                if (SUBMISSIONS / name).is_dir():
                    continue
                if dry:
                    got.append(name)
                    continue
                if gh("release", "download", tag, "-R", ARCHIVE, "-p", f"{name}.zip", "-D", tmp, check=False, seconds=600).returncode != 0:
                    bad.append(f"{name}: could not be downloaded")
                    continue
                zipped = Path(tmp, f"{name}.zip")
                if sha256(zipped) != entry["sha256"].lower():
                    bad.append(f"{name}: does not match the manifest")
                    continue
                with zipfile.ZipFile(zipped) as z:
                    z.extractall(SUBMISSIONS / name)
                zipped.unlink()
                got.append(name)
    steps.append(f"sync: {len(got)} new of {checked}")
    log(f"archive copy: {checked} in the archive, {len(got)} {'would be ' if dry else ''}copied here, {len(bad)} problems")
    return {"checked": checked, "copied": got, "problems": bad}


# ------------------------------------------------------------------------------------------------------------ the backup --

def included(path: Path) -> bool:
    if any(part in NEVER for part in path.parts):
        return False
    return not any(path == n or n in path.parents for n in NEVER_PATHS)


def build(work: Path, steps: list[str]) -> list[Path]:
    """The night's files: the bundles, local.zip, the crash reports, and the manifest of every file in them."""
    files: list[Path] = []
    entries: list[dict] = []
    for name, repo in [("grouplab.bundle", REPO), ("grouplab-testdata.bundle", DEV / "grouplab-testdata")]:
        if (repo / ".git").exists():
            out = work / name
            run = subprocess.run(["git", "-C", str(repo), "bundle", "create", str(out), "--all"], capture_output=True, text=True)
            if run.returncode != 0:
                raise RuntimeError(f"git bundle of {repo.name} failed: {run.stderr.strip()[:300]}")
            files.append(out)
    steps.append("bundles")

    local = work / "local.zip"
    with zipfile.ZipFile(local, "w", zipfile.ZIP_DEFLATED) as z:
        for source, inside in SOURCES:
            if source.is_file():
                z.write(source, inside)
                entries.append({"path": inside, "bytes": source.stat().st_size, "sha256": sha256(source)})
            elif source.is_dir():
                for f in sorted(p for p in source.rglob("*") if p.is_file()):
                    if not included(f):
                        continue
                    name = inside + "/" + f.relative_to(source).as_posix()
                    z.write(f, name)
                    entries.append({"path": name, "bytes": f.stat().st_size, "sha256": sha256(f)})
    files.append(local)
    steps.append(f"local.zip: {len(entries)} files")

    crash = work / "crash-reports.json"
    issues = gh("issue", "list", "-R", f"{OWNER}/grouplab-crash-reports", "--state", "all", "--limit", "1000",
                "--json", "number,title,state,labels,createdAt,updatedAt,body,comments", check=False)
    crash.write_text(issues.stdout if issues.returncode == 0 else "[]", encoding="utf-8", newline="\n")
    files.append(crash)
    steps.append("crash reports")

    # Entry 326: TestFlight feedback's screenshots are files in that repository, which the issue list above does not carry.
    shots = work / "crash-reports-files.tar.gz"
    part("the crash reports' files")
    tarball = gh("api", f"repos/{OWNER}/grouplab-crash-reports/tarball", check=False, seconds=600, binary=True)
    if tarball.returncode == 0 and tarball.stdout:
        shots.write_bytes(tarball.stdout)
        files.append(shots)
        steps.append("crash reports' files")

    # Entry 394: the learning loop's files live in the archive repository's tree (its workflow and learning/: the real scoreboard, its
    # baseline, the summary and the tuning record), which the archive's releases do not hold. Its git tree, not its release zips.
    learned = work / "submissions-archive-files.tar.gz"
    part("the archive repository's files")
    tarball = gh("api", f"repos/{ARCHIVE}/tarball", check=False, seconds=600, binary=True)
    if tarball.returncode == 0 and tarball.stdout:
        learned.write_bytes(tarball.stdout)
        files.append(learned)
        steps.append("the archive repository's files")

    # 16 and 17 November 2026: the repository's bundle grew past what a release asset may be, and two nights failed. A file over
    # PART_BYTES is now uploaded as numbered parts; the manifest names the whole file, its SHA-256 and its parts, and join() rebuilds it.
    part("splitting")
    uploaded: list[Path] = []
    joined: list[dict] = []
    for f in files:
        if f.stat().st_size > PART_BYTES:
            whole = {"name": f.name, "bytes": f.stat().st_size, "sha256": sha256(f)}
            pieces = split(f, PART_BYTES)
            whole["parts"] = [p.name for p in pieces]
            joined.append(whole)
            uploaded += pieces
        else:
            uploaded.append(f)
    if joined:
        steps.append("split: " + ", ".join(f"{j['name']} in {len(j['parts'])}" for j in joined))
    for f in uploaded:
        if f.stat().st_size > MOST_ASSET:
            raise RuntimeError(f"{f.name} is {f.stat().st_size >> 20} MB, over the 1.9 GB a release asset may be, even after splitting")
    manifest = work / "manifest.json"
    manifest.write_text(json.dumps({
        "format": "grouplab-backup-2",
        "written": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "assets": [{"name": f.name, "bytes": f.stat().st_size, "sha256": sha256(f)} for f in uploaded],
        "joined": joined,
        "local": entries,
    }, indent=1) + "\n", encoding="utf-8", newline="\n")
    return uploaded + [manifest]


def split(f: Path, size: int) -> list[Path]:
    """Cuts f into f.001, f.002 and so on, each at most size bytes, and deletes f. Joined in order they are f again, byte for byte."""
    pieces: list[Path] = []
    with f.open("rb") as source:
        while True:
            piece = f.with_name(f"{f.name}.{len(pieces) + 1:03d}")
            written = 0
            with piece.open("wb") as out:
                while written < size:
                    block = source.read(min(1 << 22, size - written))
                    if not block:
                        break
                    out.write(block)
                    written += len(block)
            if written == 0:
                piece.unlink()
                break
            pieces.append(piece)
            if written < size:
                break
    f.unlink()
    return pieces


def join(folder: Path, manifest: dict) -> list[str]:
    """Rebuilds every split file in folder from its parts, checks it against the manifest and deletes the parts. Returns the names
    rebuilt. A backup written before the split (format 1) has no "joined" list and needs nothing."""
    rebuilt = []
    for whole in manifest.get("joined", []):
        out = folder / whole["name"]
        with out.open("wb") as o:
            for name in whole["parts"]:
                with (folder / name).open("rb") as i:
                    shutil.copyfileobj(i, o, 1 << 22)
        if sha256(out) != whole["sha256"]:
            raise RuntimeError(f"{whole['name']}, joined from {len(whole['parts'])} parts, does not match its manifest")
        for name in whole["parts"]:
            (folder / name).unlink()
        rebuilt.append(whole["name"])
    return rebuilt


def keep(tags: list[str], today: date) -> set[str]:
    """Entry 222 section 3.2: 7 daily, 4 weekly on Sundays, 6 monthly on the first backup of each month."""
    dated = sorted(((date.fromisoformat(t[7:]), t) for t in tags if t.startswith("backup-") and len(t) == 17), reverse=True)
    kept = {t for _, t in dated[:7]}
    kept |= {t for d, t in [x for x in dated if x[0].weekday() == 6][:4]}
    firsts: dict[tuple[int, int], tuple[date, str]] = {}
    for d, t in dated:
        firsts[(d.year, d.month)] = (d, t)
    kept |= {t for _, t in sorted(firsts.values(), reverse=True)[:6]}
    return kept


def backup(dry: bool, steps: list[str]) -> dict:
    tag = "backup-" + date.today().isoformat()
    with tempfile.TemporaryDirectory(prefix="gl-backup-") as tmp:
        part("build")
        files = build(Path(tmp), steps)
        total = sum(f.stat().st_size for f in files)
        log(f"built {len(files)} files, {total / 1e6:.1f} MB")
        if dry:
            if FORCE_TIMEOUT:
                part(FORCE_TIMEOUT)
                gh("release", "view", tag, "-R", BACKUPS)
            log(f"dry run: would upload {tag} to {BACKUPS}")
            return {"tag": tag, "bytes": total, "uploaded": False}
        if not repository_exists(BACKUPS):
            log(f"{BACKUPS} does not exist yet (request 35 step 1), so the backup is kept here only")
            KEEP_COPY.mkdir(parents=True, exist_ok=True)
            for old in KEEP_COPY.iterdir():
                old.unlink()
            for f in files:
                shutil.copy2(f, KEEP_COPY / f.name)
            return {"tag": tag, "bytes": total, "uploaded": False, "waiting": "the backups repository"}
        ensure_first_commit(BACKUPS)
        part("create")
        if gh("release", "view", tag, "-R", BACKUPS, check=False).returncode != 0:
            gh("release", "create", tag, "-R", BACKUPS, "--title", f"Backup {tag[7:]}",
               "--notes", "Private. A nightly backup: see docs/RESTORE.md in the grouplab repository.")
        part("upload")
        gh("release", "upload", tag, *[str(f) for f in files], "-R", BACKUPS, "--clobber", seconds=UPLOAD_SECONDS)
        steps.append("uploaded")
        part("local copy")
        KEEP_COPY.mkdir(parents=True, exist_ok=True)
        for old in KEEP_COPY.iterdir():
            old.unlink()
        for f in files:
            shutil.copy2(f, KEEP_COPY / f.name)

    part("pruning")
    listed = json.loads(gh("release", "list", "-R", BACKUPS, "--limit", "1000", "--json", "tagName").stdout or "[]")
    tags = [r["tagName"] for r in listed]
    kept = keep(tags, date.today())
    gone = [t for t in tags if t.startswith("backup-") and t not in kept]
    for t in gone:
        gh("release", "delete", t, "-R", BACKUPS, "--yes", "--cleanup-tag")
    steps.append(f"pruned {len(gone)}")
    log(f"uploaded {tag}; {len(kept)} kept, {len(gone)} older deleted")
    return {"tag": tag, "bytes": total, "uploaded": True, "deleted": gone}


# --------------------------------------------------------------------------------------------------------- the restore test --

def restore_test(steps: list[str]) -> dict:
    """Entry 222 section 3.4: the newest backup downloaded, every file checked against its manifest, and the bundle cloned and checked."""
    with tempfile.TemporaryDirectory(prefix="gl-restore-") as tmp:
        work = Path(tmp)
        if repository_exists(BACKUPS):
            part("restore download")
            listed = json.loads(gh("release", "list", "-R", BACKUPS, "--limit", "1", "--json", "tagName").stdout or "[]")
            if not listed:
                raise RuntimeError("the backups repository has no backup in it")
            tag = listed[0]["tagName"]
            gh("release", "download", tag, "-R", BACKUPS, "-D", str(work), seconds=UPLOAD_SECONDS)
        elif KEEP_COPY.is_dir() and any(KEEP_COPY.iterdir()):
            tag = "the copy on this computer"
            for f in KEEP_COPY.iterdir():
                shutil.copy2(f, work / f.name)
        else:
            raise RuntimeError("there is no backup to test")
        manifest = json.loads((work / "manifest.json").read_text(encoding="utf-8"))
        for asset in manifest["assets"]:
            if sha256(work / asset["name"]) != asset["sha256"]:
                raise RuntimeError(f"{asset['name']} in {tag} does not match its manifest")
        steps.append("assets match")
        rebuilt = join(work, manifest)
        if rebuilt:
            steps.append("joined: " + ", ".join(rebuilt))
        with zipfile.ZipFile(work / "local.zip") as z:
            listed_files = {e["path"]: e["sha256"] for e in manifest["local"]}
            for name, digest in listed_files.items():
                if hashlib.sha256(z.read(name)).hexdigest() != digest:
                    raise RuntimeError(f"{name} in local.zip does not match its manifest")
        steps.append(f"local files match: {len(listed_files)}")
        clone = work / "clone"
        run = subprocess.run(["git", "clone", "-q", str(work / "grouplab.bundle"), str(clone)], capture_output=True, text=True)
        if run.returncode != 0:
            raise RuntimeError("the repository bundle does not clone: " + run.stderr.strip()[:300])
        head = subprocess.run(["git", "-C", str(clone), "rev-parse", "HEAD"], capture_output=True, text=True).stdout.strip()
        if gh("api", f"repos/{OWNER}/grouplab/commits/{head}", "--jq", ".sha", check=False).returncode != 0:
            raise RuntimeError(f"the bundle's head {head[:7]} is not on GitHub")
        steps.append("bundle clones")
        joined_words = f", {len(rebuilt)} joined from parts" if rebuilt else ""
        log(f"restore test passed on {tag}: {len(manifest['assets'])} files{joined_words} and {len(listed_files)} local files match, the bundle clones")
        return {"tag": tag, "files": len(listed_files), "head": head[:7]}


def main() -> int:
    parser = argparse.ArgumentParser(description="The nightly backup and the weekly restore test (entry 222).")
    parser.add_argument("--dry-run", action="store_true", help="build everything, upload and delete nothing")
    parser.add_argument("--restore-test", action="store_true", help="download the newest backup, check it and restore the bundle")
    parser.add_argument("--join", metavar="FOLDER", help="in a downloaded backup's folder, rebuild the files that were split into parts")
    args = parser.parse_args()
    if args.join:
        folder = Path(args.join)
        rebuilt = join(folder, json.loads((folder / "manifest.json").read_text(encoding="utf-8")))
        print("joined and checked: " + (", ".join(rebuilt) if rebuilt else "nothing was split in this backup"))
        return 0
    steps: list[str] = []
    now = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    what_run = "restore test" if args.restore_test else "backup"
    key = "restoreTest" if args.restore_test else "backup"

    def ceiling() -> None:
        # Entry 489 section 1: a run that passes its ceiling says so and ends, rather than leaving the log with no line.
        limit = f"{CEILING_SECONDS // 60} minutes" if CEILING_SECONDS >= 60 else f"{CEILING_SECONDS} seconds"
        why = f"it passed its ceiling of {limit} during {PART['now']}"
        log(f"result: {what_run} failed at {PART['now']}: {why}")
        try:
            if not args.dry_run:
                status(**{key: {"at": now, "ok": False, "error": why, "part": PART["now"]}})
                report_failure("RestoreTestFailed" if args.restore_test else "BackupFailed", why, steps)
                failure_line(True)
        finally:
            os._exit(3)

    watchdog = threading.Timer(CEILING_SECONDS, ceiling)
    watchdog.daemon = True
    watchdog.start()
    try:
        if args.restore_test:
            result = restore_test(steps)
            status(restoreTest={"at": now, "ok": True, **result})
            failure_line(False)
            return 0
        synced = sync_archive(args.dry_run, steps)
        done = backup(args.dry_run, steps)
        if not args.dry_run:
            status(archiveCopy={"at": now, "ok": not synced["problems"], "copied": len(synced["copied"]), "problems": synced["problems"]},
                   backup={"at": now, "ok": True, **done})
            failure_line(False)
        if synced["problems"]:
            report_failure("ArchiveCopyFailed", "; ".join(synced["problems"]), steps)
        log(f"result: {what_run} ok" + (", a dry run" if args.dry_run else ""))
        return 0
    except Exception as e:  # noqa: BLE001 - every failure is reported, whatever it is
        what = "RestoreTestFailed" if args.restore_test else "BackupFailed"
        failed_part = e.part if isinstance(e, PartFailed) else PART["now"]
        log(f"{what}: {e}")
        log(f"result: {what_run} failed at {failed_part}")
        if not args.dry_run:
            status(**{key: {"at": now, "ok": False, "error": str(e)[:500], "part": failed_part}})
            report_failure(what, str(e), steps)
            failure_line(True)
        return 1
    finally:
        watchdog.cancel()


if __name__ == "__main__":
    sys.exit(main())
