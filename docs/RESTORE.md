# Backups, and how to restore

NOTES-FROM-PLANNING.md entry 222. Alan: "The most important thing to me is that anything that you have access to delete or change, that
there are backups in place to minimize the damage if something bad happens." This file is the list of everything Code or the planning
session can delete or change, what backs each one up, how often and where, and how to get it back. **Anything with no backup is a gap,
listed as one, and Code does not act on it until the gap is closed.**

## If something is gone, first

1. **Stop.** Do not run the thing that deleted it again, and do not "tidy up" around it.
2. Find it in the table below, and follow its restore line.
3. Say what happened in the planning session, so the rule that let it happen is changed.

## What can be changed, and what backs it up

| What | Its backup | How often | Where | Restore |
|---|---|---|---|---|
| This repository, every branch and tag | GitHub itself, and a git bundle of every ref in the nightly backup (since 17 November 2026 in numbered parts of 1 GB, `grouplab.bundle.001` and on, because the whole passed the 1.9 GB a release asset may be) | every push; nightly | github.com/oRAirwolf/grouplab; `grouplab-backups` | "The repository" below |
| Its files git does not hold: `docs/notes/panel.md`, `.claude/` settings | the nightly backup zip | nightly | `grouplab-backups` | "Local files" below |
| `C:\Dev\grouplab-local` | the nightly backup zip | nightly | `grouplab-backups` | "Local files" below |
| `C:\Dev\grouplab-originals` | the nightly backup zip | nightly | `grouplab-backups` | "Local files" below |
| `C:\Dev\grouplab-range-2026-09-20`, the 20 September range day: its photographs, scans and plan (entry 539; it had no second copy before 30 December 2026) | the nightly backup zip | nightly | `grouplab-backups` | "Local files" below |
| `C:\Dev\grouplab-submissions` | the private archive, every submission zipped and proven by SHA-256 | as each one arrives | `grouplab-submissions-archive` releases | `scripts\Test-SubmissionsArchive.ps1` restores and checks them; the sync copies any missing back |
| `grouplab-submissions-archive` | this computer's `C:\Dev\grouplab-submissions`, checked against the manifest | nightly | this computer | nothing is deleted from the archive unless this copy verifies (entry 217) |
| `grouplab-submissions-archive`'s own files: `.github/workflows/learn.yml` and `learning/` (the real scoreboard's rows, its baseline, the nightly summary, the tuning record), entry 394 | the workflow's source in this repository (`scripts/learning/learn.yml`); the repository's git history; its tarball in the nightly backup | every run; nightly | GitHub; `grouplab-backups` | copy `scripts/learning/learn.yml` back as `.github/workflows/learn.yml`; unpack `submissions-archive-files.tar.gz` and push `learning/`; or rebuild the rows with `learn.py score` then `nightly`, which loses only the baseline's history |
| `grouplab-crash-reports` issues | their text and comments in the nightly backup | nightly | `grouplab-backups` | read them from the backup's `crash-reports.json` |
| `grouplab-crash-reports` files (TestFlight screenshots, entry 326; Discord attachments under `discord/`, entry 429) | the repository's tarball in the nightly backup; App Store Connect keeps the originals; the Discord ones are also in `C:\Dev\grouplab-discord` and on their posts | nightly | `grouplab-backups` | unpack `crash-reports-files.tar.gz` and push its `testflight/` or `discord/` folder back |
| `grouplab` releases (the builds) | rebuilt from the tagged commit by the nightly workflow | on demand | GitHub Actions | run the workflow at the tag |
| `grouplab-testdata` | its own git history, and the bundle of it in the nightly backup | nightly | `grouplab-backups` | as the repository |
| A person's own GroupLab records (`grouplab.db`, the phone's `sessions.db`), entry 468 section 2.1 | GroupLab's daily copies beside it, the newest 14, older ones 14 days in GroupLab's trash; Export all my data | daily, at the first open; when asked | `copies/` beside the database, on that device only | "A person's own records" below |
| `grouplab-backups` itself | the newest backups on this computer, until the next one succeeds | nightly | `C:\Dev\grouplab-local\backups` | copy back as a release asset |
| Posts to the Discord by `scripts/tester-notes.py` and issues labelled `backups` by `oracle-backups.yml` (entry 462 section 5; the Discord posts are off by Alan's decision, entry 466, and `oracle-backups.yml` is on since 2026-12-24, request 106) | a post is never edited or deleted by GroupLab; `.github/tester-notes-posted.txt` (in git) records each, so none goes twice | as each nightly publishes; Mondays | Discord; GitHub issues | a wrong post is deleted by hand in Discord; to stop either, delete its secret (`gh secret delete DISCORD_TESTERS_WEBHOOK`, or the five `OCI_*`) |
| `C:\Dev\grouplab-discord`, the Discord worker's kept attachments (entry 419), and its `private/discord` state on the server | the attachments stay on Discord with their posts, and since entry 429 are committed under `discord/` in `grouplab-crash-reports`; the state file only says which posts are filed | as each is pulled | Discord; the issues and `discord/` in `grouplab-crash-reports` | fetch an attachment again from its post's link in the issue; a lost state file would file every post again, so it is rebuilt from the issues before the worker runs |
| How the iPhone and iPad build is compiled: Mono's LLVM code generator, on since question 120 (b), 2026-11-25 | the repository's history; the line before it is in every commit before the change | every push | GitHub; `grouplab-backups` | **Undo:** in `ios/GroupLab.iOS/GroupLab.iOS.csproj`, change the `GroupLabAppleLlvm` line's `true` to `false` and push; the next nightly builds without LLVM and its `ios-llvm.txt` says `llvm: not seen`. One build without it: `-p:GroupLabAppleLlvm=false`. Builds already on the App Store stay until the next is released |
| How the iPhone and iPad build is compiled: GroupLab's own code ahead of time, everything but OpenCvSharp (`-all,OpenCvSharp`), on since question 121 (b), 2026-12-14, from nightly 275 | the repository's history; the line before it is in every commit before the change | every push | GitHub; `grouplab-backups` | **Undo:** in `ios/GroupLab.iOS/GroupLab.iOS.csproj`, change the `GroupLabCompileAll` line's `true` to `false` and push; the next nightly interprets every assembly again, as every build before 275 did. Then set `compiled_through` in `docs/store/apple/compile-all.json` to the last build that had it, so the builds after it may go to App Review. One build without it: `-p:GroupLabCompileAll=false`, or ios-app's `compile_all` unticked. Builds on TestFlight stay until they expire; none reaches App Review until `tried` is set on Alan's word |
| Google Play's production track: the nightly on it, sent by `play-upload.yml` since 2026-12-24, and where it is offered (177 countries or regions and the rest of the world, set by Alan on 2026-12-24) | every nightly's bundle is on its GitHub release; the countries are written here | every nightly; when Alan changes one | GitHub; `grouplab-backups` | A public release cannot be taken back, only followed by a newer one: **stop** with `STORE_SUBMISSIONS_PAUSED`, or Alan halts the release in Play Console; then the next good nightly replaces it. The countries: Alan, Play Console, Production, Countries / regions |
| App Store Connect settings Alan sets by hand: where GroupLab is offered (174 countries or regions since 2026-12-12, when he removed China mainland) and the age rating answers (on 2026-12-12 the new questions: Shared Location, No; Dating and Relationships, No) | written down in `docs/store/LISTING.md`, in the repository's history | when Alan changes one | GitHub; `grouplab-backups` | Code cannot change them: Alan sets them again in App Store Connect from LISTING.md (Pricing and Availability; App Information, Age Rating) |
| The nightly iPad check (entry 531): GroupLab and Settings opened on the iPad on the cable; its result in `C:\Dev\grouplab-local\ipad-check.json` | nothing on the iPad is changed or kept; the result is written again by the next run | each new build | none needed | **Undo:** delete the `iPad check` line in `scripts/Run-Automation.ps1` |
| What request 106's paste makes in Oracle (one user, group, policy and key) and request 62's in Google (one project and account), with their GitHub secrets, run by Alan on 24 December 2026 (entry 531) | the scripts in `scripts/setup/` make them again | when Alan ran each | the repository | **Undo:** the same paste with ` undo` at its end |
| Apple's 552 driver for the iPad's cable, taken off this computer on 2026-12-24 with Alan's yes; since the same day a standing yes (driver: A) to take that one driver off again, the same way, whenever Windows Update brings it back, exported to `C:\Dev\grouplab-trash\<date>` first | an export of its five files | once | `C:\Dev\grouplab-trash\2026-12-24\driver-oem23-552`, emptied after 14 days; Windows Update can fetch it again | **Undo:** in an elevated PowerShell, `pnputil /add-driver C:\Dev\grouplab-trash\2026-12-24\driver-oem23-552\*.inf /install`, then plug the iPad in again |
| Replies the Discord bot posts in a thread from `discord-replies/` in `grouplab-crash-reports` (entry 511 section 2) | each reply's file is moved to `discord-replies/posted/` with the message's link, or to `discord-replies/not-posted/` with why, and its words and link are a comment on its issue; the bot never edits or deletes a message; the repository is in the nightly backup's tarball | as each is posted | `grouplab-crash-reports`; the issues; `grouplab-backups` | a wrong post is deleted by hand in Discord from the link on its issue; to stop all posting, add an empty file `discord-replies/PAUSED` (for-alan.md has the steps); the worker's own undo is in the change list below |
| The server's GroupLab files: scripts, units, the nginx include, `.user.ini` | the repository (`website/server/`), and `install.py`'s dated copies | every change | the repository; `/home/ubuntu/grouplab-server/`, `/home/airwolf/backups/grouplab.org/config/` | `sudo python3 install.py --intake`, `--errors`, `--survey`, `--discord`, `--learning --backup <a fresh change backup>` |
| The server's private folders: `ready`, `incoming`, `sets` (a set's parts waiting for its last, entry 418, deleted with nothing kept after two hours), error reports, survey; and the upload index's `file_hashes` table (each stored file's SHA-256, forgotten after a day) | nothing waits there for long: each is archived, turned into an issue, or counted and deleted | as the workers run | as each row above | nothing to restore; a lost report is sent again by the application |
| GroupLab's own database on each device, `grouplab.db`: a new build that changes its schema changes it (entry 407 section 5, version 3, barrels under their rifle) | `grouplab.pre-vN.db` beside it, a whole copy GroupLab makes with SQLite's `VACUUM INTO` before any upgrade, never overwritten or deleted by GroupLab; and the person's own export file (Settings, Your data) | before each upgrade | the same folder as `grouplab.db` (the ··· menu, Open the session's folder) | "GroupLab's database" below |
| **The server as a whole, pissinhot.com included** | Oracle Cloud boot volume backups, policy `grouplab-daily`: one a day at 09:00 UTC, kept 4 days, so never more than the five Always Free covers (entry 398); restore tested 2026-10-09; and HestiaCP's own user backups, one a user, on the server | daily | Oracle Cloud, off the machine; `/backup` on the server | "The whole server" below |

**The gaps, today:** none. **The schedule** (entry 398 section 6, Alan, 2026-10-09: "Cut to 5 days to stay free."): one backup a
day at 09:00 UTC, kept 4 days, with no weekly full schedule, so at most five exist even in the minutes when a new one lands before the
oldest expires; Oracle's Always Free tier covers five volume backups. Alan changes the policy in the console; Code sees only the list of backups, every Monday since 2026-12-24 (request 106).
**Why the old expiry did not match the old setting** (Alan, 2026-10-09): the daily schedule was set to keep its backups 2 days, but
Oracle kept them 13 days, so thirteen backups existed on 2026-10-09 rather than the two or three expected. On 2026-10-09 Alan set the
daily schedule to 4 days and removed the weekly schedule. The backups taken before the change keep their 13 day expiry and expire by
themselves by 2026-10-22; none is deleted by hand. Whether the new 4 days holds is seen in the console after 2026-10-13: a backup older
than four days still listed there means Oracle is again keeping them longer than set. Oracle keeps
the chain of incremental backups whole by itself, so the newest one restores the whole volume as it was then.

**What four days means for the standing rules.** A mistake on the server has to be noticed within about four days to be undone from the
whole-server backup; after that every backup carries it. Code's own dated copy of each file it changes (rule 5 below) is not affected:
those stay in `/home/ubuntu/grouplab-server/backups/` until removed by hand, so a change Code made can be undone however late it is found.

**Restore tests of the whole server** (newest first):

- **2026-10-09, passed** (request 91, entry 398, done by Alan in the console): the backup "Auto-backup for instance-20260324-2036 (Boot
  Volume) via policy: grouplab-daily on 2026-10-09 09:00:00", created 2026-10-09 09:02:44 UTC, incremental, 2 GB of the 47 GB volume,
  Available, was restored with **Restore boot volume** as `restore-test`, same availability domain, default size, no backup policy. It
  came up **Available at 47 GB** (created 11:12:01 UTC) and was then terminated; the console shows it Terminated. The server's own boot
  volume stayed Available and was not touched. Thirteen backups existed, every one Available.

Before it: the first Oracle boot volume backup was 2026-09-26 (entry 230), the first Full 2026-09-27 (entry 235); no restore of either
was tried.

**Sudo on the server** (entry 230 section 1.3): with an off-machine copy of the whole server, Code's sudo is no longer limited to
GroupLab's own files. Everything else holds: nothing of pissinhot.com is touched apart from the approved `/targets` redirect, `nginx -t`
passes before any reload and both sites are checked after, nothing is written into HestiaCP's `conf/web/<domain>/` folders, and **before
any sudo change outside GroupLab's own files, what will change and how to undo it are written here or in the commit first.**

**How it runs**: two scheduled tasks on this computer, registered by `scripts\Register-GroupLabTasks.ps1` as Alan, only while he is logged
on, with no password stored: `\GroupLab\Nightly backup` at 03:30 (`scripts\backup.py`: the archive copied here, then the backup) and
`\GroupLab\Weekly check` on Sundays at 04:30 (the restore test, `scripts\cleanup.py`, and the week's line in `docs/notes/for-alan.md`).
Each writes to `C:\Dev\grouplab-local\automation.log`; a failure is also sent as an error report, so it reaches Code, and (since 17
November 2026, after two failed nights went unseen on a closed issue) puts its own line in `docs/notes/for-alan.md` at once, above the
week's line, which the next good run removes. A backup that started over an hour ago and wrote no exit line says so there too (`stopped_run` in `scripts/automation-report.py`, 4 December 2026). **Both tasks run through `conhost.exe --headless`** (4 December 2026): on 3 December the plain `powershell.exe -WindowStyle Hidden` action opened in a Windows Terminal window, which ignores Hidden, and closing it stopped the backup 90 seconds in. To undo, in PowerShell as Alan, for each task: `Set-ScheduledTask -TaskPath '\GroupLab\' -TaskName 'Nightly backup' -Action (New-ScheduledTaskAction -Execute 'powershell.exe' -Argument '-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "C:\Dev\grouplab\scripts\Run-Automation.ps1" -Job Nightly')`, and the same with `Weekly check` and `-Job Weekly`. Until the whole-server gap is closed, Code's use of sudo on the
server is limited to GroupLab's own files and its installer.

## The standing rules

1. **Before anything destructive**, Code checks that the newest backup covering it is less than a day old and passed its last restore test.
   If not, it makes one first: a fresh backup run, or for a server file a dated copy outside the HestiaCP `conf/web/` folders, as the
   installer does.
2. **Nothing is force pushed to `main`, ever.**
3. **Deletions on this computer go through the trash first**: `C:\Dev\grouplab-trash\<date>\`, emptied after 14 days and never before a
   nightly backup has succeeded since. Build output and test leftovers, which rebuild themselves, are deleted directly.
4. **Proof, not assumption**: a weekly restore test downloads the newest backup, checks every file against its manifest, and restores the
   bundle into a clone to compare with GitHub, joining a bundle kept in parts first and checking the joined file against the manifest. The weekly line in `docs/notes/for-alan.md` says whether it passed.

5. **Every change on the server is backed up before it is made** (entry 397, Alan, 2026-10-09: "make a backup of anything it changes on
   the web server").
   1. Before the first change of a session, the newest Oracle boot volume backup (policy `grouplab-daily`) is less than a day old and its
      last restore test is recorded as passed, here. If not, the server changes stop and a request in `docs/notes/for-alan.md` says so.
   2. Before each change, `website/server/grouplab-change-backup.py` (run with sudo on the server) copies exactly what it will touch into
      `/home/ubuntu/grouplab-server/backups/<date>-<label>/`, never under HestiaCP's `conf/web/`: every file edited, replaced or created
      (with mode and owner; one that does not exist yet is listed as absent), `dpkg --get-selections` and `apt-mark showmanual` before a
      package changes, `systemctl list-unit-files` and `list-timers --all` before a unit changes, and any crontab that will change.
   3. Each change has an undo beside its backup that puts the files back, removes what it added and restarts nothing of pissinhot.com.
      It is run once with `--dry-run` and the output goes in `docs/notes/panel.md`.
   4. One entry below per change: what changed, where its backup is, the undo's path, and how to check the undo worked. Never the
      server's address or the key's path.
   5. After each change both sites are checked, and `nginx -t` passes if nginx was touched at all.

**Changes made under rule 5** (newest first). The restore test passed on 2026-10-09 (above), and the newest Oracle backup was from
09:02 UTC that day when these were made.

- **2026-11-23 22:28 UTC, the bot's nine earlier Discord replies end with the new line** (request 117, answered yes by Alan that day,
  run by Code over ssh on his standing word of 2026-11-23, announced in panel.md). Fetched `grouplab-discord-old-line.py` and the worker
  at 79b4f6f5 into `/home/ubuntu/grouplab-server-117/`, both `OK`, the worker the same as the one installed; the dry run found 9 of 9
  the bot's own and ending "(Posted by the GroupLab bot for Alan.)". Changed: those nine Discord messages, the last line only, and
  nothing on the server but the backup. Backup, written before the first edit:
  `/home/ubuntu/grouplab-server/backups/2026-11-23T222816Z-discord-replies-old-line/messages.json`, every message's words and link. A
  second dry run found nothing left to change; grouplab.org and pissinhot.com answered 200. **Undo:** `sudo systemd-run --quiet --wait
  --pipe --collect -p LoadCredential=discord-token:/etc/grouplab/discord-token /usr/bin/python3
  /home/ubuntu/grouplab-server-117/grouplab-discord-old-line.py --restore <that folder>/messages.json`; **check:** its `--dry-run` with
  the nine links then says 9 of 9 would be edited.
- **2026-11-23 12:15 UTC, the bot's replies end "This is an AI generated response."** (entry 515, run by Code over ssh on Alan's
  standing word of 2026-11-23, announced in panel.md). Fetched at 5eeeed2b, six files `OK` against the repository; the dry run filed
  and posted nothing. Changed: `/usr/local/sbin/grouplab-discord-worker.py` only (the reply's required last line, and a reply naming
  Alan refused). Backup: `/home/ubuntu/grouplab-server/backups/2026-11-23T121526Z-discord-worker-ai-line/`, holding the previous
  worker; `install.py --discord` also kept it as `grouplab-discord-worker.py.20261123-051526.bak`. Its first run found nothing new, the
  timer's next run was within five minutes, and grouplab.org and pissinhot.com answered 200. **Undo:** `sudo install -m 755 -o root
  -g root` the backup folder's copy over that path; **check:** `sudo sha256sum` of it matches the backup's.
- **2026-11-23 11:02 UTC, the Discord worker reads help (and support once it exists), and a missing forum is a warning** (request 115,
  entry 512 section 1, run by Code over ssh on Alan's word that day, announced in panel.md). Fetched at d893e027, six files `OK`; the
  dry run found bug-reports, feature-requests and help, warned that there is no support forum, and found the bot may post in all
  three. Changed: `/usr/local/sbin/grouplab-discord-worker.py` only. Backup:
  `/home/ubuntu/grouplab-server/backups/2026-11-23T110227Z-discord-worker-forums/`; `install.py --discord` also kept it as
  `grouplab-discord-worker.py.20261123-040227.bak`. Its first run filed the help forum's two threads as issues 58 and 59; both sites
  200. **Undo and check:** as above, from that folder.
- **2026-11-23 08:03 UTC, the Discord worker posts the replies Code writes** (entry 511 section 2, request 113, run by Alan;
  recorded by entry 512). Alan checked the Oracle boot volume backup from that day first. Fetched at 9cf53235, six files `OK`
  against the repository. Changed: `/usr/local/sbin/grouplab-discord-worker.py` only (each run reads `discord-replies/` in
  `grouplab-crash-reports` and posts at most five waiting replies, each once, with mentions off, moving each file to `posted/` or
  `not-posted/`); the installed worker's sha256 is bddba5d8..., the repository's, checked by Code over ssh. Backup:
  `/home/ubuntu/grouplab-server/backups/2026-11-23T080353Z-discord-worker-replies/`, holding the previous worker; `install.py
  --discord` also kept it beside the worker as `grouplab-discord-worker.py.20261123-010353.bak`. The dry run before it found
  bug-reports (14 posts) and feature-requests (3), all filed, and the bot allowed to post in both; the log shows 53-1, 55-1, 56-2
  and 57-1 posted at 08:04 UTC, the timer is active, and grouplab.org and pissinhot.com both answered 200. Undo: `sudo install -m
  755 -o root -g root` the backup folder's copy over the worker, then `sudo systemctl start grouplab-discord-worker.service`; check
  with `sha256sum` against the backup. Messages already posted stay in Discord and are deleted by hand there if wanted.
- **2026-11-23 04:30 UTC, the Discord worker reopens a closed issue on a new reply** (entry 510 section 2, request 112, run by Alan;
  recorded 2026-11-23). Alan checked the Oracle boot volume backup from that day first. Fetched at 3034cd23, six files `OK` against
  the repository. Changed: `/usr/local/sbin/grouplab-discord-worker.py` only (a later message by anybody but the server's owner on a
  closed issue reopens it and labels it `new-reply`; the owner's id is read once from Discord and kept in the worker's state file);
  the installed worker's sha256 is b6821c3e..., the repository's. Backup:
  `/home/ubuntu/grouplab-server/backups/2026-11-23T043024Z-discord-worker-new-reply/`, holding the previous worker. The dry run before
  it found both forums with nothing to file, the run at 04:30:25 UTC and the timer's runs after it finished with no Traceback and no
  STOP, the timer is active, and grouplab.org and pissinhot.com both answered 200. Undo: `sudo install -m 755 -o root -g root` the
  backup folder's copy over the worker, then `sudo systemctl start grouplab-discord-worker.service`; check with `sha256sum` against
  the backup. Issues it reopened stay open until Code closes them; the `owner` key it adds to the state file is ignored by the older
  worker. `scripts/closed-replies.py` stays in Code's routine until the worker has reopened an issue by itself.
- **2026-11-16 11:49 UTC, the Discord worker reads the feature-requests forum too** (entry 492 section 1, request 109, run by Alan;
  recorded by entry 494). Alan checked the Oracle boot volume backup from that day first. Fetched at 05b289ab, six files `OK` against
  the repository. Changed: `/usr/local/sbin/grouplab-discord-worker.py` only (it files a feature-requests post as an issue labelled
  `suggestion`); `install.py --discord` found the token, the units and the private folders already as they should be and restarted the
  timer. Backup: `/home/ubuntu/grouplab-server/backups/2026-11-16T114908Z-discord-worker-suggestions/`, holding the previous worker
  (21,088 bytes, 0755 root:root). `install.py` also kept it beside the worker as
  `/usr/local/sbin/grouplab-discord-worker.py.20261116-044908.bak`, which stays. The dry run before it found both forums (bug-reports
  0 to file, feature-requests 2), and the run filed them as issues 48 and 49 with no Traceback and no STOP; grouplab.org and
  pissinhot.com both answered 200. Undo: `sudo install -m 755 -o root -g root` the backup folder's copy over the worker, then
  `sudo systemctl start grouplab-discord-worker.service`; check with `sha256sum` against the backup. Issues already filed stay filed.
- **2026-10-16 07:45 UTC, the Discord worker puts attachments on their issues** (entry 429, request 102, run by Alan; recorded
  2026-10-16). Fetched at 5baf3bbf, six files `OK` against the repository. Changed: `/usr/local/sbin/grouplab-discord-worker.py` only
  (it commits each kept attachment under `discord/` in `grouplab-crash-reports` and shows it on its issue); a3ea5ecf to 5baf3bbf
  changes nothing else under `website/server/`. Backup: `/home/ubuntu/grouplab-server/backups/2026-10-16T074457Z-discord-worker-attachments/`,
  holding the previous worker. `install.py --discord` also kept it beside the worker as
  `/usr/local/sbin/grouplab-discord-worker.py.20261016-014457.bak`. The token check printed
  `OK: the token can put attachments on issues`, and its file `discord/check/entry-429.txt` is in `grouplab-crash-reports` (commit
  26e83e9f, 07:44:59 UTC); the worker's log after its run has no Traceback and no STOP. Undo: `sudo install -m 755 -o root -g root` the
  backup's copy over the worker, then `sudo systemctl start grouplab-discord-worker.service`; check with `sha256sum` against the backup.
  The check file may stay: it is one line of text and nothing reads it.
- **2026-10-15 08:56 UTC, the Discord worker's fix installed** (entry 427, request 100, run by Alan; recorded by entry 428). Fetched
  at a3ea5ecf. Changed: `/usr/local/sbin/grouplab-discord-worker.py` only (an attachment is fetched with GroupLab's own User-Agent);
  the units and `grouplab-set-discord-token` were already current and untouched, the token "already set, not read or printed". Six
  `OK`; the timer started and its log has no Traceback. Backup: `/home/ubuntu/grouplab-server/backups/2026-10-15T085633Z-discord-worker-fix/`,
  holding the old worker (0o755 root:root, 16,038 bytes). `install.py --discord` also kept it beside the worker as
  `/usr/local/sbin/grouplab-discord-worker.py.20261015-025633.bak`. Those dated `.bak` copies are tidied: `keep_newest_backup` in
  `install.py` removes the older ones of the same file at each install, so one is ever kept per file, and never in a HestiaCP folder
  (`backup_path`). Undo: `sudo install -m 755 -o root -g root` the backup's copy over the worker, then `sudo systemctl start
  grouplab-discord-worker.service`; check with `sha256sum` against the backup.
- **2026-10-15 04:16 UTC, the Discord bug-reports worker installed** (entry 419, request 98, run by Alan; recorded by entry 427).
  Fetched at 77b3db39, six files checked against the repository. Added: `/usr/local/sbin/grouplab-discord-worker.py`,
  `/usr/local/sbin/grouplab-set-discord-token`, `/etc/systemd/system/grouplab-discord-worker.service` and `.timer` (all four absent
  before), the folders `private/discord` and `private/discord/attachments` under grouplab.org, and the bot token in
  `/etc/grouplab/discord-token` (root, 600); the timer is enabled. Backup:
  `/home/ubuntu/grouplab-server/backups/2026-10-15T041559Z-discord-worker/`, 40,264 bytes, recording the four paths as absent. Undo:
  `sudo systemctl disable --now grouplab-discord-worker.timer`, then `sudo rm` the four files and `sudo systemctl daemon-reload`; the
  issues it filed stay filed. Request 100 replaces the worker script alone, with its own change backup first.
- **2026-10-12 03:59 UTC, the upload intake worker brought up to the repository's** (entry 404, request 97, run by Alan). Changed:
  `/usr/local/sbin/grouplab-intake-worker.py` only, now the repository's copy at c95280d0 (one log line, entry 357); `install.py
  --intake` kept the old one beside it as `/usr/local/sbin/grouplab-intake-worker.py.20261011-215904.bak`. Already current and
  untouched: `grouplab-set-turnstile-secret`, both `grouplab-intake-worker` units, the site's `.user.ini` and the nginx include, so
  nginx was not reloaded. `systemctl daemon-reload` and `enable --now` ran and the timer is active. Backup:
  `/home/ubuntu/grouplab-server/backups/2026-10-12T035824Z-intake-worker/`, 80,941 bytes, holding the six paths under `files/` and the
  unit lists. Undo: `sudo install -m 755 -o root -g root <backup>/files/usr/local/sbin/grouplab-intake-worker.py
  /usr/local/sbin/grouplab-intake-worker.py`, then `sudo systemctl daemon-reload`. Check: the worker's SHA-256 is `013a72a4...`, the
  manifest's; both sites answered 200 afterwards (Code, 2026-10-12).
- **2026-10-11 00:48 UTC, the nightly's own token check** (question 95 (b), request 93, run by Alan, entry 406). Changed:
  `/usr/local/sbin/grouplab-learn-worker.py` only, now the repository's copy (SHA-256 `cdf083f7...`), 755 root:root; the nightly asks
  GitHub with the learning token for one issue and one pull request and writes the answer into its log and `summary.md`. Backup:
  `/home/ubuntu/grouplab-server/backups/2026-10-11T004851Z-learning-token-check/`, holding the old worker under `files/`. Undo:
  `sudo install -m 755 -o root -g root <backup>/files/usr/local/sbin/grouplab-learn-worker.py /usr/local/sbin/grouplab-learn-worker.py`.
  Check: the token reached both repositories when it ran ("yes" for both).
- **2026-10-09 11:47 UTC, the synthetic board's time limit** (entry 395). Changed: `/usr/local/sbin/grouplab-learn-worker.py` only (a
  synthetic board past its hour no longer stops the night's run). Backup:
  `/home/ubuntu/grouplab-server/backups/2026-10-09T114707Z-learning-worker-synthetic/`, 117,551 bytes. Undo and check: as below.
- **2026-10-09 11:33 UTC, the learning worker's memory fix** (entry 395 section 6). Changed: `/usr/local/sbin/grouplab-learn-worker.py`
  (the nightly reads each submission in a process of its own and skips one it cannot read) and the three `grouplab-learn-*.service`
  units (`OOMPolicy=continue`, so a command line killed for memory fails only its own submission). Backup:
  `/home/ubuntu/grouplab-server/backups/2026-10-09T113248Z-learning-worker-oom/`, 116,322 bytes, the same ten paths, packages and units.
  Undo: `sudo python3 install.py --learning-undo --backup <that folder>` puts back the worker as first installed; the undo of the whole
  worker is the entry below. Check: the worker's SHA-256 is the backup's, and both sites answer.
- **2026-10-09 11:22 UTC, the learning worker** (entry 395). Changed: six packages and 75 they pulled in (libraries only, no service),
  `/usr/local/sbin/grouplab-learn-worker.py` and `grouplab-set-learning-token` (new), `/usr/local/sbin/grouplab-archive-worker.py`
  (replaced by the one that waits for a score, at most six hours; the installer also kept the old one beside it), six units in
  `/etc/systemd/system/` (new) and three timers enabled, an empty `/etc/grouplab/learning-token` (new), the folders
  `/home/airwolf/web/grouplab.org/private/learning` and `/home/airwolf/grouplab-learning` (new). Before it, the staging folder was copied
  whole to `/home/ubuntu/grouplab-server-before-learning-20261009.tgz`. Backup:
  `/home/ubuntu/grouplab-server/backups/2026-10-09T112228Z-learning-worker/`, 78,544 bytes (the archive worker with its mode and owner,
  the other nine paths recorded as absent, `packages.txt`, `manual.txt`, `unit-files.txt`, `timers.txt`). Undo:
  `sudo python3 install.py --learning-undo --backup <that folder>`; its dry run listed the three timers, nine files to remove, the archive
  worker to put back, the 81 packages to purge and the two folders (`docs/notes/panel.md`, 2026-10-09). Check: no `grouplab-learn` timer
  in `systemctl list-timers --all`, the archive worker's SHA-256 is the backup's, `dpkg --get-selections` matches `packages.txt`, and
  both sites answer. Both answered 200 after the install.

## Restoring

**The repository.** From GitHub: `git clone https://github.com/oRAirwolf/grouplab`. If GitHub's copy is the damaged one, from the newest
backup: download `grouplab.bundle` from the newest release of `grouplab-backups`, or, from 17 November 2026, its parts with the manifest
(`gh release download <tag> -R oRAirwolf/grouplab-backups -p "grouplab.bundle.*" -p manifest.json -D C:\Dev\restore`) and join them
with `python scripts/backup.py --join C:\Dev\restore`, which checks the whole against the manifest's SHA-256 (in Git Bash
`cat grouplab.bundle.0* > grouplab.bundle` does the same without the check); then
`git clone grouplab.bundle grouplab-restored` and `git -C grouplab-restored remote set-url origin https://github.com/oRAirwolf/grouplab`.
Every branch and tag is in the bundle.

**Local files.** Download `local.zip` and `manifest.json` from the newest release of `grouplab-backups`
(`gh release download <tag> -R oRAirwolf/grouplab-backups -D C:\Dev\restore`), unzip, and copy back only the folder that was lost. The
manifest lists every file with its SHA-256, so a copy can be checked before it is trusted.

**A submission.** `scripts\Test-SubmissionsArchive.ps1` downloads and checks every one; the zip for one is
`gh release download archive-YYYY-MM -R oRAirwolf/grouplab-submissions-archive -p <name>.zip`.

**The server's GroupLab files.** `install.py` as in the table.

**GroupLab's database** (entry 407 section 5). Close GroupLab. In the folder that holds `grouplab.db` (on the desktop, the ··· menu's
Open the session's folder), rename `grouplab.db` to `grouplab.after-upgrade.db`, and copy `grouplab.pre-v2.db` to `grouplab.db`. Open the
older GroupLab that wrote it: a newer GroupLab opens it too, but upgrades it again, making a fresh copy first. Nothing in the copy is newer
than the moment before the upgrade, so sessions saved after it are in `grouplab.after-upgrade.db`, which GroupLab can export from.

**A person's own records, from GroupLab's daily copies** (entry 468 section 2.1). GroupLab keeps a copy of its database once a day, at
the first open, on every platform, unless "Keep a daily copy of your records" is turned off in Settings, Sync and your data. The copies
are `copies/grouplab-YYYY-MM-DD-HHmmss.db` beside the database (on the desktop, "Open the folder" on that page shows them; on a phone they
are in the application's own storage, and Export all my data is the way off the device). The newest 14 are kept; older ones move to
`trash/copies/`, their names starting with the day they were moved, and are removed 14 days after. Each is made by SQLite's own
`VACUUM INTO` while GroupLab is open, so it is whole, never half written: a copy that cannot be finished, a full disk among them, leaves
nothing behind and changes nothing. **To restore:** Settings, Sync and your data, "Restore a copy...", choose the day (each says how many
sessions it holds), and answer the one question. GroupLab first copies the records as they are now, so the restore is itself undone the
same way, then puts the chosen copy in place and opens it. By hand, with GroupLab closed: copy the chosen file over `grouplab.db` (the
phone's is `sessions.db`). Tests: `RecordsCopiesTests` (a copy made while sessions are being written, the restore round trip, the 14 kept,
a full disk) and `Entry468Tests`.

**The whole server** (entries 224 and 225), pissinhot.com included. In the Oracle Cloud console, region US West (San Jose), compartment
spetsnaz (root):

1. **Storage**, **Block Storage**, **Boot Volume Backups**: choose the newest backup from before the problem, then **Restore boot volume**
   from it, in the same availability domain as the instance.
2. **Compute**, **Instances**, the server, its **Storage** tab, **Replace boot volume**, and choose the volume made in step 1. The console
   stops the instance, swaps the volume and starts it again; the old volume is kept, detached, until it is deleted by hand.
3. **What is lost:** everything written after the backup was taken: submissions, error reports and survey reports received since, and
   anything on pissinhot.com changed since. Submissions archived before the backup are safe in the archive and on this computer.
4. **What to check after:** both sites answer (`curl -sS -o /dev/null -w '%{http_code}' https://grouplab.org/` and the same for
   pissinhot.com, `200` each); `systemctl list-timers 'grouplab-*' --no-pager` lists the site sync and the intake, error, survey and archive
   workers and the learning loop's score, nightly and tune with next runs; and `sudo cat /home/airwolf/web/grouplab.org/private/archive-worker/status.json` says `"token": "ok"`.

**These backups are crash consistent**: the volume as it was at one instant, like pulling the power. That is fine for the web sites and
HestiaCP, and MySQL recovers on start as it would after a power cut.

**Proof, for the whole server:** the weekly check in the automation report reads the server's own HestiaCP backup file and its date, but it
cannot see the Oracle console. Since 24 December 2026 `oracle-backups.yml` checks the list of Oracle backups every Monday (request 106), and
Alan can see them in the console under Boot Volume Backups. A restore test is the same as step 1 above to a volume named `restore-test`, waiting
for it to say Available, then **Terminate** on it under Boot Volumes, never Replace boot volume; the last one is listed above.
