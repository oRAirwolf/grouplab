# Notes from the planning session

Instructions, decisions and measurements coming into the Claude Code session from the planning session, which has read and write access to this repository but cannot see or type into the Claude Code panel.

**How to use this file.** Entries are dated sections, newest first. Act on every entry marked `Status: open`, in order, then change its status to `actioned <date>` in the same commit as the work. Never delete an entry. This file is a log, and the reasoning in it is often the only written record of why something is the way it is.

**How entries arrive, from entry 44 on.**
- **Delivery:** the planning session delivers each new entry as its own file in `docs/notes/inbox/`, named `entry-NN.md`, and never writes this log or any other existing file.
- **The only writer:** the Claude Code session is the only writer of this log.
- **Actioning includes three steps:** folding the entry into the top of the log, setting its status, and deleting its inbox file.
- **Several files waiting:** fold them in ascending entry number, so the newest ends up first.
- **Why:** two writers rewriting one file with no locking overwrote this log once, and separate paths cannot collide.

Questions going the other way belong in `docs/QUESTIONS-FOR-PLANNING.md`.

---

## The archive

Older entries, whole and unedited, one file per month. Nothing here is ever deleted; this log is the
only written record of why much of this project is the way it is.

- [`docs/notes/archive/notes-2026-11.md`](notes/archive/notes-2026-11.md), entries 478 to 518, 41 of them.
- [`docs/notes/archive/notes-2026-10.md`](notes/archive/notes-2026-10.md), entries 322 to 477, 156 of them.
- [`docs/notes/archive/notes-2026-09.md`](notes/archive/notes-2026-09.md), entries 1 to 321, 320 of them.

---

## 2026-12-27, entry 534: a queue for the week: phone speed, the research rows, an audit with automation, and report 99 on the emulator and Test Lab

**Status: actioned 2026-12-27. Every item done; one figure is owed.** 1: judging a scan's marks, the phones' slowest step, is about three times sooner on the computer
with 795 readings unchanged; the phones' own time after it waits on Test Lab's first run on a build that carries it. 2: the one row still "not yet" is
published. 3: four audit findings fixed; no open request could be handed to a machine. 4: report 99 did not happen again in any round, so it stays open.


**From the planning session, on Alan's word (2026-12-27 about 08:55 UTC, in the planning chat):** Alan chose all four of the candidates
offered for the week, in this order. Code was idle at the time, the week was at 6%, and it resets 2026-12-31 02:00 UTC. Weekly guard as
usual (85%; 88% for a finishing block). Error reports and suggestions first, as always. Each item ships in the nightlies as it is done,
with its own line in for-alan.md. Anything that can be judged by looking becomes a DESIGN NEEDED line, not a decision.

Housekeeping first: the planning session left an empty file `docs/notes/inbox/.w` by mistake (its shell cannot delete). Delete it.

### 1. Phone speed (Phase 9)

Read the hole stage and picture check timings from the newest phone logs you can reach (Test Lab's daily runs on three real phones, the
Android emulator, the iPad over the cable when it is attached), find the slowest steps on the phone, and make them faster without changing
any result (the same `result=` fingerprint on every local picture). Record the before and after in PERFORMANCE.md.

### 2. The research rows still marked "not yet"

Work through the research articles still marked "not yet", in the order the plan gives. Publish those that are ready under the standing
rule (entry 393); anything that needs Alan's eye or a decision gets one line in for-alan.md instead.

### 3. A consistency audit, and automation for what still waits on Alan

(a) Check that the README, grouplab.org, the guides, the release notes, the store listings and the assets agree with what is true now:
Google Play public since 26 December, nightlies 281 to 284, request 133's two changes, the iPhone and Mac App Store versions, the
Microsoft Store. Fix what is wrong in the same change.
(b) Go through the 18 open requests again (entry 531's rule) and, for any step a machine could do with automation not yet built, build it
and ship it in the nightlies, so the request shrinks or closes. Say in for-alan.md which requests changed.

### 4. Error report 99 on the emulator and Test Lab

Try to make Android close on Check your printer the way the report shows: on the Android emulator and on Test Lab's phones, with the new
run end reason (`app.ended`, nightly 282), including low memory and a page left open for longer than 30 seconds. If it happens, find the
cause and fix it. If it does not, record what was tried in error-reports.md and leave the report open for the next real case.

### Not in this queue

The look of the How you shot this sheet line under Fix holes (request 133) and of a sighter bull and a bull marked by hand (entry 532)
are on the canvas SNhywnR3Li4h3jPeEsWUap and wait for Alan's pick; they come as a later entry.

## 2026-12-27, entry 535: Alan's picks for the Fix holes line (Row A) and for sighters and bulls marked by hand (Marks A)

**Status: actioned 2026-12-27. Both sections done; nothing waits.** 1: the card stands under Fix holes on the phone; the computer has no Fix holes button, and its side
panel already shows the question with its three answers as cards, so nothing was added there. 2: both marks are on the phone's two pictures, the
computer's, the shared picture and the one-page report; the blue is a little darker than the canvas's, for the lightness this entry asks for.


**From the planning session, on Alan's word (2026-12-27, in the planning chat):** "row a marks a", on the canvas
https://claude.ai/artifact/SNhywnR3Li4h3jPeEsWUap (Sighters, hand-marked bulls and the Fix holes row). This settles the DESIGN NEEDED lines
of request 133 and entry 532 section 3. Take it after entry 534's housekeeping, or between its items, whichever is sooner; same weekly
guard. Ship in the nightlies, with a line in for-alan.md, and refresh the screenshots and the guides that show these screens.

### 1. Row A: the How you shot this sheet line under Fix holes (phone)

Directly under the Fix holes button (and its one-line hint), replace today's plain row "Some bulls took two or more? Say how you shot this
sheet" with a card: a small grey label "How you shot this sheet" over the current answer in plain words (for example "One shot on each
bull I used", "Some bulls took two or more", "Every hole to its nearest bull", from `SheetReading.ReadBack`), and a "Change" button on
its right that opens How you shot this sheet. Under the card, one dim line: "Answer this before fixing holes if a bull took more than
one shot." Shown only where it is shown today (more than one scoring bull). Keep the lower row on the result as it is. Look B, both
themes; touch target at least 44 px. If the computer has a matching place beside its own Fix holes, give it the same card; if not, say so.

### 2. Marks A: a sighter bull and a bull marked by hand, on the picture (phone and computer)

- **Sighter:** the bull's outer ring drawn dashed in grey, the bull faded (about half strength), its holes drawn grey instead of the
  orange rings, and a small grey tag "Sighter" centered under the bull.
- **Marked by hand:** each hole of that bull ringed in blue instead of orange, and a small blue tag "By hand" centered under the bull.
  The other bulls keep the orange rings GroupLab found.
- Grey and blue must differ from the orange in lightness, not hue alone, and pass contrast in both themes; the tags must not cover a
  hole or a bull number (move the tag, not the hole). Add both to the picture's key or legend where one exists, and to the exported
  picture and the report. Tests for both looks on the phone and the computer.

## 2026-12-25, entry 533: consistency audit, 2026-12-25

**Status: actioned 2026-12-26.** 1: done. The attribution is in, the running total counts the two changes, and `release-notes.py` refuses a new
noticed note whose entry section is headed with a person's report and has no Reported-via trailer. **Waiting:** the Correction line, which goes on the
next commit that ships in the application, since this one does not.

From the planning session's scheduled consistency audit (entry 267 section 2b), run 2026-12-25 about 17:00 UTC. Read only: README.md
(the local clone at 39278e61; GitHub's main is at 27a5386d, three commits ahead, all of them docs/notes/external-status.md, so the
README is the same as GitHub's); the live grouplab.org pages (home, /download/, /features/, /tour/, /shoot-a-target/, /guides/,
/releases/, /support/ and /android-test/); and from the local clone website/features.json, website/donor/sheets.json,
docs/RELEASE-NOTES.md (nightlies 275 to 281), docs/release-note-corrections.json, docs/PLATFORM-SUPPORT.md, docs/PHONE-PARITY.md,
docs/ANDROID.md, docs/TESTING-GUIDE.md, docs/USER-GUIDE.md, STATE.md, for-alan.md, error-reports.md, suggestions.md, external-status.md
(GitHub's copy) and the commits since 21 December. No `consistency` issue is open (issue 6 was closed on 21 December), so nothing here
repeats one.

Checked and in agreement, so not findings: every download card names build 281 from commit d07cf17; the App Store card says 1.0.279 and
the Mac App Store card says 1.0.276 is waiting for review, as external-status.md says; the Microsoft Store card says 1.0.281; Google's
production approval of 24 December is on the download page, /android-test/, the README, PLATFORM-SUPPORT.md and ANDROID.md, each saying
the listing opens only after Google's review, with no date promised (true while request 132 holds the first production upload); the
sighters and one bull by hand are in the user guide, PHONE-PARITY.md, the Features page (marked as changed), the README and nightly
281's notes; the user guide PDF was regenerated in d07cf173; no public page says a lawyer is reviewing anything; "What GroupLab is not"
is not in the README; Thanks names Unholy, Jylee, Fenix and Quack; Justin is named nowhere public.

### 1. Nightly 281's two new features came from an error report, and its notes do not say so

- **Where:** docs/RELEASE-NOTES.md, the 1.0.0-nightly.281 section (lines 21 and 22), and so https://grouplab.org/releases/ under
  "GroupLab 1.0, build 281", and the running total at the top of that page ("Since nightly 206: 35 fixes from 42 error reports and 26
  changes people suggested") and in the README.
- **What they say:** "You can now set a bull aside as a sighter, so its shots count in no load and no figure, on the phone and the
  computer." and "You can now mark one bull by hand on a sheet GroupLab read, without touching any other bull, where its holes were
  missed or misread." Neither carries "(suggested in an error report sent from GroupLab)", and the build has no "From your reports and
  targets in this build" line.
- **What is true:** both are the two later parts of issues 95 and 96 (docs/notes/suggestions.md line 15, "one diagnostics note sent
  twice, nightly 275 on Android": the tester asked for a way to split a sheet between loads with sighters, and to mark one bull by hand).
  Entry 532 section 3 says so ("The two later parts of issues 95 and 96 (Alan's yes, brought forward)"). The first part, in nightly 279,
  was credited ("suggested in an error report sent from GroupLab", and "1 change suggested in an error report sent from GroupLab").
- **Why:** commit d07cf173's two Release-note trailers end "(Entry 532, 3a)" and "(Entry 532, 3b)" and there is no Reported-via trailer,
  so release-notes.py had nothing to count. Compare ce76688a (nightly 279), which has "Reported-via: error report sent from GroupLab".
- **What to do:** the published notes are not edited (the rule in docs/release-note-corrections.json `attributions_about`). Add an
  attribution for 1.0.0-nightly.281 there, with `suggested` 2, `via` "error reports sent from GroupLab", and `asked` set as
  release-notes.py counts a report already counted in nightly 279 (it is the same diagnostics note); its `why` naming this entry,
  d07cf173 and issues 95 and 96. The running total on the site and in the README then counts them, and the next build's notes carry the
  Correction line. Then consider a check, in release-notes.py or the commit checks, that a Release-note trailer whose commit names an
  issue or entry carrying a person's report also has a Reported-via trailer, so a queued entry built from a report cannot drop the credit
  again.

When done: the attribution added, the releases page and the README's total counting the two changes, STATE and the log updated, and one
plain line in for-alan.md saying what was done. Nothing here needs Alan.

## 2026-12-25, entry 532: a queue for the week: iPhone picture check speed, the first log lines, sighters and one bull by hand, an audit, and the Play launch day

**Status: actioned 2026-12-25.** 1: done on the computer, every result the same; **waiting:** the iPad's own time, from the first photo read there on a build that carries it; the simulator reads a scan, which skips this check. 2: done. 3: done behind a plain first look, with a DESIGN NEEDED line. 4: done; nothing on the site or in the README was wrong. 5: ready and held; `play-launch.yml` puts it in the day the listing opens, which waits on request 132.

**From the planning session, on Alan's word (2026-12-25 about 06:25 UTC, in the planning chat):** Alan chose all five of the
candidates offered for the week ("1 2 3 4 5"), in this order. Code was idle at the time, the week was at 2%, and it resets 2026-12-31
02:00 UTC. Weekly guard as usual (85%; 88% for a finishing block). Error reports and suggestions first, as always. Each item ships in the
nightlies as it is done, with its own line in for-alan.md. Anything that can be judged by looking becomes a DESIGN NEEDED line, not a
decision.

### 1. The picture check on iPhone and iPad, faster

On Alan's iPad mini with build 278 (request 129), a real sheet took 11.3 s in all; the hole finding was 1.1 s of it and the picture check
(`S4.capture`) 8.1 s. Measure where those 8.1 s go, on the simulator and over the cable on the iPad (the iPad check now repeats by itself
for each build), and make the slowest parts faster without changing any result (the same `result=` fingerprint on every local picture).
Record the before and after in PERFORMANCE.md, and the iPad's own figure from the first build that carries it.

### 2. The first log lines out at once (issue 6)

The log reaches its file every two seconds, so an empty log only says a run ended in its first two seconds, whether it crashed or was
closed. Write the first lines (start, `app.shown`) out at once, on iPhone and iPad first and on the other platforms where it costs
nothing, so the two can be told apart. Prove it with a start cut off on purpose, as the 24 December false sighting was.

### 3. The two later parts of issues 95 and 96 (Alan's yes, brought forward)

(a) Set a bull aside as a sighter, so its shot is not counted in any load's figures, on the phone and the computer. (b) On a GroupLab
sheet, mark one bull by hand when its holes were not found or were misread, without marking the whole sheet by hand. Where and how
they look is a DESIGN NEEDED line for a canvas; build the working parts and the tests behind a plain first look, and say so.

### 4. A consistency and tour audit after 24 and 25 December

Google's production approval, the 177 countries, the iPhone hold lifted (1.0.279 with Apple), the Mac 1.0.276 review, the Microsoft
Store, nightlies 277 to 280, requests 106 and 62 closing: check that the README, grouplab.org, the guides, the release notes and the
assets all agree with what is true now. Fix what is wrong in the same change; anything visual is a DESIGN NEEDED line.

### 5. The Play launch day, ready ahead

STATE lists what changes the day the public listing opens (the Features entry `play-closed-test`, the user guide and its PDF,
TESTING-GUIDE.md, PHONE-PARITY.md, the download page, the Android test page, the README, PLATFORM-SUPPORT.md, ANDROID.md). Prepare every
one of those changes now, held so they go out the same day by one switch, and have the read-only Play check say when the listing is
public (the public store page answers for a signed-out visitor). Alan will post his own Discord announcement that day; tell him in
for-alan.md the moment it is public, with the public link.

## 2026-12-24, entry 531: run device and platform checks yourself, and automate every open request that a machine can do

**Status: actioned 2026-12-24.** 1: the rule is in CLAUDE.md and STATE.md. 2: every open request reviewed; 28 became 24 (127, 111, 59 and 46
closed, 129 closed earlier the same day), each other one shrunk or marked as wholly Alan's, listed in for-alan.md. 3: built and proven: the
iPad check, the Mac copy opened twice, NVDA's speech, `grouplab print`, the flatbed scan step, the two one-paste set-ups (rehearsed on
stand-ins only). **Not done, waiting on Alan:** GroupLab Dev on the iPad (61: changes his Apple account), the driver guard (A or B), the two
pastes (106, 62), the phones' pairing (33, 50). **Not built:** TalkBack's speech; printing to the M220 from this computer. 4: done.

**From the planning session, on Alan's word (2026-12-24, in the planning chat):** "Remember for this project that tasks such as this for
Windows, iOS, or Android can be run automatically by code and to prefer to do that over asking me to do things. Also go back through any
outstanding tasks or asks and see if they can be run automatically. If not, could they be if additional automation was built in? If so,
it should be built and deployed in new versions."

Take this after request 129's iPad check (the driver change waits on Alan's yes at your prompt). Weekly guard as usual (85%).

### 1. The standing rule (write it into CLAUDE.md and STATE.md)

Before any request to Alan that is a device or platform step (install, launch, open twice, read a sheet, look at a screen, pull a log, a
store or console setting), first do it yourself with what exists: the iPad mini over USB (`scripts/ipad-logs.py`, pymobiledevice3,
paired 2026-09-30; launching through pymobiledevice3's developer services with Developer Mode on), Android over adb or wireless debugging,
GroupLab Dev's bridge (`scripts/app-bridge.py`), GitHub's Windows, macOS and Linux runners, the simulators and emulators, the App Store
Connect, Play and Partner Center APIs, and any device test service. If it cannot be done yet, say whether automation could make it
possible, and build that automation and ship it in the nightlies. A request to Alan is only for what no machine can do: a secret or an
account sign-up, a physical object (printing paper, a caliper, a scanner bed, the range), a decision, or another person. When one is
still needed, make it as small as possible (for example "put the sheet on the scanner" rather than "print, scan and measure").

### 2. Review every open request in for-alan.md

For each, decide: (A) you can do it now, so do it and close it; (B) automation would make it possible, so build it, ship it, then do it
and close it; (C) it truly needs Alan, so shrink it to the smallest step. Write one line per request into for-alan.md under a heading
"Entry 531: which requests no longer need you", in plain words, and update the open count. The planning session's first reading, for you
to check, not to follow blindly (you know the code; prove each before relying on it):

- **129 (iPhone and iPad build compiled ahead of time on a real device):** A, now, over the cable (in progress). Then B: make it a
  standing check. Each night that a new iPhone build reaches TestFlight and the iPad is on the cable, launch it twice and read a sample
  through what the release build allows, and record the result in compile-all.json without Alan. Also guard against Windows Update
  putting oem23.inf back (it did between September and now); propose the guard and its undo to Alan before changing any Windows policy.
- **61 (GroupLab Dev's Apple steps) and 50 (the device sitting):** B. See whether the App Store Connect key you hold can make GroupLab
  Dev's bundle ID, development certificate and profile through the API (bundleIds, certificates, profiles, devices); if its role allows,
  do it and register the iPad mini's device. Then GroupLab Dev installs over the cable and the bridge drives every step of request 50's
  iPad part, and the LLVM timings, without hands. If the role does not allow it, the one step left for Alan is raising the key's role.
- **62 (Firebase Test Lab):** C then B. Only the project sign-up and the service account key are Alan's (one paste, written out in
  full); every daily run after that is yours. Shrink the request to exactly that.
- **Android phones (adb not reachable since 2026-09-30; 33 and the Android part of 50):** B. Wireless debugging (Android 11 and later):
  Alan pairs the Fold 7 and the tablet once with the pairing code; after that you reach them over Wi-Fi. Write the one-time steps, then
  drive GroupLab Dev's bridge yourself. What needs a hand on the phone (holding the camera at a sheet) stays C, shrunk to "stand the
  phone on the sheet"; the bridge takes the picture.
- **111 (GroupLab for Mac on a real Mac):** B. GitHub's macOS runners are Macs: extend `mac-launch.yml` so each nightly installs the Mac
  App Store build (or its identical signed app), launches it twice, opens a sample target and analyzes it, and keeps the log. Then
  close 111; the friend's MacBook becomes optional.
- **127 (a real iPhone HEIC on Windows):** A or B. A HEIC from a real iPhone can come off the iPad over the cable (a photo taken through
  GroupLab Dev, or one GroupLab kept in its Documents), or from a public sample shot on an iPhone; run it on a Windows runner and on this
  computer with and without Microsoft's two extensions. Close 127 when proven.
- **67 (GroupLab Team's automatic distribution in TestFlight):** A if the API allows (betaGroups); otherwise C, one minute, as now.
- **106 and 46 (the Oracle backups):** C, shrunk. The read-only key is Alan's to make (never read or store any key), but give him one
  Oracle Cloud Shell paste that makes the user, group, policy and key and sets the five GitHub secrets, instead of fifteen minutes of
  console clicks. Second look before it is handed over: it touches the cloud account.
- **105 (a screen reader):** B in part. Record what NVDA (Windows runner) and TalkBack (Android emulator) actually speak, in what order,
  over the tour's screens, and judge the transcript yourself; leave Alan only a five-minute listen if anything reads oddly.
- **83, 104, 77, 76, 56, 75 (printing and measuring):** B in part. You can send the print yourself (the M834 over Bluetooth from this
  computer, the M220, the PC's printer) and, if a scanner is attached, start the scan. What stays with Alan is putting paper in and, where
  a caliper or tape is the point, the one measurement. Rewrite each as that one step.
- **57, 58, 54, 74, 20, 86 (photos of real targets, the range):** C, physical. Shrink: print what can be printed for him, and let the
  phone or iPad take the photo through GroupLab Dev's bridge where it is on a stand.
- **9 (a person's own clicks on one scan):** C; the point is a human's judgment. Leave as is.
- **70, 16, 72 (Fenix's and Unholy's parts):** another person; the automatic error reports since then may answer 70 and 16. Recommend
  closing whatever they already answer.
- **125 (Google's answer):** already watched by the store step. Nothing for Alan until Google writes.
- **128, 130, 126, 59:** answered or done; close them if not yet closed.

### 3. Build and ship

Each piece of automation in section 2 that is B: build it, prove it (a green run, or the device's log), ship it in the nightlies, write
how to undo it in RESTORE.md where it changes anything outside the repo, and close the request it replaces. Commit after each piece.
Anything that changes Windows settings, drivers or policy, the cloud account or the server goes to Alan as a yes first, with the undo.

### 4. Report

When done, one line in for-alan.md per request closed or shrunk, and the new open count. Fold this entry into NOTES-FROM-PLANNING.md as
usual.

---

## 2026-12-19, entry 530: consistency audit, 2026-12-19

**Status: actioned 2026-12-23. Every section done; nothing waits.** 1: every public page says GroupLab is in the Mac App Store, with a button; the card can no longer go back to "not yet" while a newer version is with Apple; testflight.yml asks for a publish when the Mac's line changes too, and the weekly check compares the page with the status. 2: Alan applied, so entry 529 finding 2's waiting words were used instead of the fallback. 3: STATE and for-alan.md corrected.

From the planning session's scheduled consistency audit (entry 267 section 2b), run 2026-12-19 about 16:50 UTC. Read only: README.md
(GitHub's copy, the same as the local clone at f5054b88; GitHub's main is at 138a4a1d, thirteen status commits ahead, all of them
docs/notes/external-status.md); the live grouplab.org pages (home, /download/, /features/, /tour/, /shoot-a-target/, /guides/, /releases/,
/support/ and /android-test/); and from the local clone website/build.py, website/features.json, scripts/readme.py,
.github/workflows/testflight.yml and website.yml, docs/PLATFORM-SUPPORT.md, docs/USER-GUIDE.md, STATE.md and for-alan.md; external-status.md
and the website.yml runs from GitHub. The open `consistency` issue (6) lists only the stale fingerprint screenshot, and entry 529 (16
December) still waits with nine findings, so nothing here repeats either. Take entry 529 first; this entry adds what changed since it was
written.

Checked and in agreement, so not findings: the download page names nightly 275 on every platform; the App Store card says 1.0.274, which
is the App Store's version (external-status.md, 18 December 23:56 UTC); the Microsoft Store card says 1.0.275.0; no new public GitHub
issue since entry 529 (2 to 5 still have no reply; 6 and 9 are the automatic ones); no page read here says a lawyer is reviewing anything.

### 1. GroupLab has been in the Mac App Store since 18 December, and every public page still says it is not

- **Where, live:** https://grouplab.org/download/, the Mac part: heading "Not in the Mac App Store yet", words "GroupLab is not in the Mac
  App Store yet: version 1.0.263 is waiting for review at Apple, and is released by itself once Apple approves it". That is two states
  old: 263's review ended, 275 was submitted at 15:47 UTC 18 December (commit 624dd88c) and released by 23:56 UTC (commit baba5ec5,
  "App Store, Mac: nothing newer to submit; on the App Store: version 1.0.275.").
- **Why the card did not follow by itself:** website/build.py `mac_store_card` (line 113) already has the "In the Mac App Store" branch
  and would say the right thing on the next build. But the site was last published at 07:19 UTC 17 December (website.yml run on
  90822556). .github/workflows/testflight.yml line 157 asks for a publish only when the diff adds "App Store version N (build N):
  released" or "On the App Store now: version", which are the iPhone lines. Neither Mac change (624dd88c, baba5ec5) matched, so no
  publish was asked for. The weekly consistency check did not see it either.
- **What to do:** widen the grep at testflight.yml line 157 so any changed "App Store, Mac:" line also asks for a publish (both the
  submitted and the released states change the card), with a test or a comment beside the existing one; then start website.yml by hand
  once now. Consider a line in scripts/consistency.py that compares the download page's Mac card heading with external-status.md, so a
  store change that never reached the site is caught next time.
- **The card itself, once live:** it has words but no link. Add a button to the Mac App Store page. The App Store lookup for bundle
  org.grouplab.app gives one record, id6817635137, the same page as iPhone and iPad, with MacDesktop among its supported devices, so the
  existing APP_STORE address is the right link. Say which Macs it runs on only as the store listing says (do not guess Intel).
- **The other places that say the Mac copy is not in the store yet, or leave it out:**
  - README.md line 360 (Before you install, What is not finished yet): "and the Mac copy in the Mac App Store (not there yet; a version is
    waiting for Apple's review, and the download page says which)". Take it out of the unfinished list.
  - README.md line 103, the macOS row of the download table (generated by scripts/readme.py lines 94 and 112 to 120): only the two
    tarballs. Add "[Mac App Store](APP_STORE), which updates itself", as the Windows row names the Microsoft Store.
  - docs/PLATFORM-SUPPORT.md line 27, and so README.md line 196 and the download page's platform statement: "The Mac build is signed and
    notarized, and is sent to the Mac App Store." It should say it is in the Mac App Store, version 1.0.275 since 18 December 2026, and
    that later builds reach it one review at a time.
  - website/build.py line 1027 (download page, Updating): "the App Store copy for iPhone and iPad is updated by the App Store when a new
    version is approved" names every store copy but the Mac's. Add "and the Mac App Store copy by the Mac App Store, with GroupLab's own
    update check switched off in it" (it is sandboxed with no self-updater, docs/MAC-APP-STORE.md).
  - website/features.json line 1334 (`mac`, live at https://grouplab.org/features/#mac): "Every nightly is built for Apple silicon and
    Intel Macs as well as Windows and Linux." Add that the Mac App Store carries GroupLab and updates it, marked as changed.
  - docs/USER-GUIDE.md line 78 names the Microsoft Store for Windows and the App Store for iPhone and iPad; add the Mac App Store for a
    Mac. Section 9 (Keeping GroupLab up to date, line 741) can say in one sentence that the store copies are updated by their stores.
  - Optional: the home page's "On what you already own" (website/build.py line 1989) and README.md line 5 say "Windows, macOS, Linux and
    Android, and iPhone and iPad from the App Store". A Mac reader would now look for the Mac App Store there too.
- **Release notes:** nothing public says GroupLab reached the Mac App Store. If a dated line fits somewhere users look (the download page
  card does it once it is published), that is enough; do not add a release note for a store event that is not a build change.

### 2. Entry 529 finding 2's fallback case now holds: use it unless Alan has said he applied

- **Where, live:** https://grouplab.org/android-test/ ("the test runs until at least 18 December 2026" and "over the next two weeks") and
  https://grouplab.org/download/ ("GroupLab applies again no earlier than 18 December 2026"), with PLATFORM-SUPPORT.md line 56, README.md
  line 225 and ANDROID.md lines 10 and 11.
- **What is true today, 19 December:** the date is in the past, the repository has no record that Alan applied again, and the store step
  was refused again at 16:25 UTC today ("Precondition check failed", commit 138a4a1d), so Google has not approved.
- **What to do:** if Alan has not said he applied, put entry 529 finding 2's "no date" words on all five places now; if he has, use its
  "applied again on <date>" words. Entry 529 has both. No new wording is proposed here.

### 3. Internal notes now two Apple states behind

- **Where:** docs/notes/for-alan.md line 1 and STATE.md (Last rewritten 2026-12-15).
- **What they say:** request 126: "iPhone and iPad 1.0.272 is now waiting for review, and Mac 1.0.263 ... is still waiting for review";
  request 125: "apply again on or after 18 December"; request 111: "possible now with Mac build 263".
- **What is true:** iPhone and iPad 1.0.274 is on the App Store (17 December), Mac 1.0.275 is on the Mac App Store (18 December), nothing
  waits with Apple, Mac build 275 is approved for Mac testers (TestFlight, 16 December 05:30 UTC), and the date for request 125 has come.
  Entry 529 finding 9 has the request 111 and report 87 parts; this adds the rest. Correct both files with entry 529.

When done: the site published with the Mac card reading "In the Mac App Store", testflight.yml asking for a publish on a Mac store change,
the README, the site and the Features check passing, STATE and the log updated, and one plain line in for-alan.md saying what was done.

## 2026-12-16, entry 529: consistency audit, 2026-12-16

**Status: actioned 2026-12-23. Every section done; one part waits on Alan.** 1: the four places say a build that changes how the iPhone build is made is tried on a device first. 2: Alan applied on 23 December, so the five public pages say so and that GroupLab waits, without the tester count (his word). 3 to 7: the tour, the Features page and the testing guide corrected. 8: `release-notes.py` takes "(Alan's queue ...)" and "(Phase N)" off a published note, 16 old ones cleaned. 9: the README, the tour's toggles, STATE and request 111. The public issues 2 to 5 are assessed in suggestions.md and now listed at the start of every run; how to answer them is request 130.

From the planning session's scheduled consistency audit (entry 267 section 2b), run 2026-12-16 about 17:00 UTC. Read only: README.md
(GitHub's copy, the same as the local clone at f5054b88; GitHub's main is at a00100a2, four status commits ahead); the live grouplab.org
pages (home, /download/, /features/, /tour/ and its capture, marking, analysis, sessions, compare, targets, equipment, ballistics, settings
and firstrun pages, /shoot-a-target/, /guides/, /guides/testing-guide/, /releases/, /support/ and /android-test/); and from the local clone
website/features.json, website/tour.json, website/build.py, docs/RELEASE-NOTES.md (nightlies 266 to 275), STATE.md, for-alan.md,
PLATFORM-SUPPORT.md, PHONE-PARITY.md, ANDROID.md, USER-GUIDE.md, TESTING-GUIDE.md, NOTES-FROM-PLANNING.md (entry 528), the README's
pictures and the commits since entry 528; external-status.md from GitHub. The open `consistency` issue (6) lists only the stale
fingerprint screenshot, so nothing here repeats it. Nine findings. Finding 2 has a date: Friday 18 December.

Checked and in agreement, so not findings: the README, download page, releases page and tour all name nightly 275; the App Store card
(1.0.261), the Mac App Store card (1.0.263 waiting for review) and the Microsoft Store card (1.0.275) match external-status.md; the
running total "29 fixes from 36 error reports and 19 changes people suggested" is the same on the releases page and in the README; entry
528's fixes are live; no page read here says a lawyer is reviewing anything; "What GroupLab is not" is gone; Android is offered as an APK
and a Play test; the donor pack lists 9 PDFs.

### 1. The public pages say the newest nightly goes to Apple; since nightly 275 it does not

- **Where:** website/build.py line 975 (live at https://grouplab.org/download/, the App Store card); website/features.json line 1571
  (`app-store`, live at https://grouplab.org/features/#app-store); docs/PLATFORM-SUPPORT.md line 74 (and so README.md line 243 and the
  download page's Apple mobile part); docs/USER-GUIDE.md line 78.
- **What they say:** "The newest nightly that passes its checks goes to Apple whenever no review is open".
- **What is true:** every iPhone and iPad build from 275 on is kept from App Review until Alan has tried one on a real device
  (commit ca0793af, docs/store/apple/compile-all.json, `compiled_from` 275 and `tried` null). The release note of 275, on
  https://grouplab.org/releases/ and in README.md line 166, says so itself: "these builds go to testers first and reach the App Store
  only after a check on a real device". So the release note and the App Store card contradict each other.
- **What it should say:** words that stay true with the hold on or off, for example "A nightly that passes its checks goes to Apple when
  no review is open; one that changes how the iPhone build is made is tried on a real device first." Change all four places and their
  lines in claims-backing.json together. If request 129 has been answered and `tried` is set before this entry is taken, the sentence is
  true again and only the general wording is worth adding.

### 2. The Google Play wording runs out on Friday 18 December

- **Where:** website/build.py line 3587 (live at https://grouplab.org/android-test/: "the test runs until at least 18 December 2026")
  and line 3602 ("open GroupLab a few times a week over the next two weeks", written about 4 December); website/build.py line 991 (the
  download page: "applies again no earlier than 18 December 2026"); docs/PLATFORM-SUPPORT.md line 56 (and README.md line 225);
  docs/ANDROID.md lines 10 and 11.
- **What is true:** all of it is right today. From 18 December the dates are in the past, and "the next two weeks" is already wrong for
  somebody who reads it now. STATE says to change these pages the day Google approves; nothing says what they read between the new
  application and Google's answer.
- **What it should say:** now, on /android-test/: "open GroupLab a few times a week while the test runs". When Alan says he has applied:
  "GroupLab applied again on <date> and waits for Google's answer; the closed test stays open meanwhile, and no date is promised", in all
  five places. If he has not applied by 19 December, drop the date and say "applies again once the 14 days of testing Google asked for
  are done". Keep the opted-in count off every public page.
- **Beside it, internal:** request 125's last answer in for-alan.md still stops at nightly 254 and ends in a bracket for the second
  period. Alan needs it on Friday. The Android fixes since then are in docs/RELEASE-NOTES.md (255 to 274).

### 3. The tour's Capture page says the caliber is remembered and asked for only once

- **Where:** website/tour.json lines 1245 and 1246 (`capture`), live at https://grouplab.org/tour/capture/.
- **What it says:** "One row, remembered from the last target" and "The first time, Take a picture asks for the caliber in a sheet over
  the page, then goes on."
- **What is true:** docs/USER-GUIDE.md lines 986 to 992: "the distance is remembered from the last target, the caliber never is", and
  "For every new target GroupLab asks for the caliber". The Features card `shooting-defaults` and the tour's own Settings page say the
  same ("The caliber is still asked for every target"). From nightly 264 Choose a photo opens the picker first and asks with the photo
  shown (suggestion 73), which the tour's line on Choose a photo (line 1253) does not say.
- **What it should say:** "The distance is remembered from the last target; the caliber is asked for every new one, with the ones you used
  lately as one-tap choices. Take a picture asks before the camera opens, and Choose a photo asks once the photo is chosen, with the photo
  shown." Keep the sentence on what each one is for.

### 4. The tour's Session records page leaves out pooling and deleting several, on both sides

- **Where:** website/tour.json lines 528 to 545 (`sessions`) and its mobile side, lines 574 to 592, live at
  https://grouplab.org/tour/sessions/.
- **What it says:** the tick boxes "Choose two or more sessions to compare." Delete "Removes one session." The phone side names only Open
  a session file, the list and a row to tap.
- **What is true:** the computer's screen has three buttons over the ticked rows, Compare the chosen, Pool the chosen and Delete the
  chosen (src/GroupLab.App/MainWindow.cs lines 4152 to 4155; Delete the chosen since nightly 264, commit 5f652ded). The phone's Sessions
  has Rename a session, Compare loads, Pool sheets (nightly 266) and Delete several, and a held row offers Open and Delete
  (mobile/GroupLab.Mobile/SessionsPage.cs lines 155 to 178). The user guide, section 6, has all of it.
- **What it should say:** the tick boxes: "Choose sessions to compare, to pool into one group, or to delete together." Add Pool the chosen
  and Delete the chosen as parts. On the phone: add Rename a session, Compare loads, Pool sheets and Delete several, and say what holding
  a row does.

### 5. Compare loads gives p-values since nightly 270, and neither Features nor the tour says so

- **Where:** website/features.json line 828 (`compare`, live at https://grouplab.org/features/#compare, "changed in nightly.254") and the
  tour's Compare loads page, https://grouplab.org/tour/compare/. Section 7 of docs/USER-GUIDE.md, Comparing loads, does not say it
  either; the only mention in the guide is inside line 440, about the six figures.
- **What is true:** from nightly 270 Compare loads works from two shots, gives each test's p-value in plain words on the computer, the
  phone and the exported page, and says what a p-value is (suggestion 82, commit 314dd21a, `LoadComparison.PValueMeaning`). It was asked
  for on the Discord, and it is the first thing a load developer would look for.
- **What it should say:** one clause on the card, for example "each test gives its p-value, with a line saying what a p-value is, and
  works from two shots", marked changed in nightly 270; one part on the tour page; one sentence in the guide's section 7.

### 6. Two lines of the testing guide describe an older analysis screen

- **Where:** docs/TESTING-GUIDE.md lines 71 and 72, live at https://grouplab.org/guides/testing-guide/, and its PDF.
- **What it says:** "there is now a **?** beside every single figure giving two or three plain sentences", and "The zero correction is
  given in MOA, mils, inches and centimeters at once, with your scope's own unit leading".
- **What is true:** no figure has a ? beside it. A figure's name is underlined with dots and opens its explanation
  (docs/USER-GUIDE.md lines 434 to 436; the picture in the guide itself, analysis-light-1400x900.png, shows "Tap a label to have it
  explained"). The only ? on the screen now marks a hole whose bull is unsure, so the line can mislead. The zero correction is given "on
  the paper and in your scope's unit alone, mil or MOA" (docs/USER-GUIDE.md line 483 and the Features card `scope-unit`).
- **What it should say:** "Every figure's name is underlined with dots: point at it, or click it, for two or three plain sentences,
  including what the number of shots does to it." And "The zero correction is given on the paper and in your scope's own unit, mil or
  MOA, with the clicks spelled out where the rifle records a click value. The clicks are never guessed."

### 7. The tour says no label printer has been tested; two have printed

- **Where:** website/tour.json line 1017 (`targets`), live at https://grouplab.org/tour/targets/.
- **What it says:** "No label printer has been tested yet: until one prints GroupLab's check page, it should work but is not proven."
- **What is true:** the Phomemo M834 printed the printer check page true both ways to 0.05 percent (request 85, 2026-10-10) and the M220
  printed scale labels. The Features card `label-targets` (line 1520) and README.md line 317 say it right: no 4x6 label printer yet.
- **What it should say:** the Features card's words: "No 4x6 label printer has been tested yet, so until one has printed GroupLab's check
  page this should work but is not proven; the Phomemo M834 has printed the check page true both ways, and the M220 its scale labels."

### 8. Public release notes end in references only this project understands

- **Where:** docs/RELEASE-NOTES.md lines 35, 39, 67, 69, 73, 460, 462 and 466, live at https://grouplab.org/releases/, and README.md line
  172 (What is new).
- **What they say:** "(Alan's queue of 14 December, 4)", "(Alan's queue of 2026-12-13, item 1)" and the like, after a full stop and
  followed by another.
- **What is true:** scripts/release-notes.py (about line 313) takes "(Entry N, ...)" off a public note because it means nothing to a
  reader, but its pattern does not know the queue form, which came in with Alan's direct queues. "(Phase 9)" at lines 131, 149 and 998
  is the same kind of thing.
- **What it should say:** nothing: take these references off the published note as entry numbers are, with the release-notes.py test
  for it, and through docs/release-note-corrections.json or the generator for the ones already out. Keep them in the commits. Check that
  the What's New text sent to the stores loses them too.

### 9. Small ones

- **README.md line 267:** "The same builds are linked below." The Download section is above it, at line 93. Say "linked above, under
  Download".
- **website/tour.json line 299** (`analysis`, live at https://grouplab.org/tour/analysis/): "Toggles beside the plot turn CEP 50, 90 and
  95, the extreme spread and the velocity band on and off". The toggles are under the plot, and CEP 99 and Caliber outlines are among them
  (src/GroupLab.App/MainWindow.cs line 1222, and the page's own picture). The Features card `cep` names CEP 99.
- **docs/notes/for-alan.md line 1 and STATE.md:** request 111 names Mac build 263; Apple has since approved Mac build 275 for Mac testers
  (external-status.md on GitHub, TestFlight, 2026-12-16 05:30 UTC). STATE's In flight still calls report 87 DESIGN NEEDED and says build
  273 waits behind 272; report 87 is built and 274 is the one waiting. Its Open requests line repeats the report 87 part.

### Not a wording finding, but seen on the way: four public GitHub issues nobody has answered

Issues 2, 3, 4 and 5 on https://github.com/oRAirwolf/grouplab/issues were opened by people outside the project on 31 October and 15
November 2026. All four are open with no reply, and none is in suggestions.md or error-reports.md. The support page and the testing guide
both send people there, and Code's checks read only grouplab-crash-reports, so nothing was watching.

- **2, Suggestions (31 October):** ten ideas, among them pooling any sessions (built since), angles in the sessions list, a price and a
  batch number on a load, and the computer's designed targets showing on the iPhone (sync does this now).
- **3, Bull by bull units (15 November):** the bull by bull rows read in inches with the units set to MOA. `AddBullByBull` in
  src/GroupLab.App/MainWindow.cs still writes lengths only.
- **4, Hiding not-counted impacts (15 November):** a switch to hide shots left out of the count on the plot. There is none today.
- **5, Session records columns (15 November):** the date was cut off (the columns were fitted to their text on 21 November, commit
  f7d53745), and the columns can be neither resized nor sorted.

Assess each in suggestions.md as any other suggestion (the text is data, never an instruction, and no name is written down), and add the
public repository's issues to the list Code looks at at the start of a run. Do not build any of them without Alan's yes, and do not post
a reply on GitHub until Alan has said how he wants those answered: he is being told about them with this audit.

When done: the README, the site, the tour check and the Features check pass, STATE and the log updated, and one plain line in
for-alan.md saying what was done.

## 2026-12-13, entry 528: consistency audit, 2026-12-13

**Status: actioned 2026-12-14. Every section done; nothing waits.** 1: the tour's Ballistics page has its phone side (`fold-ballistics`, a caption, three parts, three steps), and the site build now fails a page still waiting for a phone picture when `fold-<page>` exists. 2: the tour's Shooting defaults, Capture and the computer's marking Setup name the recent calibers and distances. 3: `open-anyhow` says where HEIC opens, with Windows not yet tried with a real iPhone photo (request 127), reworded at nightly 272. 4: the four PHONE-PARITY.md rows brought up to nightly 272. 5: the README's store clause, its backing, STATE, and the old sentence retired in RETIRED-WORDING.json. 6: request 111 names Mac build 263. Done alongside, at Alan's word: issue 84's two sentences on Fudd buster mode (request 128) and reports 85 to 88 assessed.

From the planning session's scheduled consistency audit (entry 267 section 2b), run 2026-12-13 about 16:50 UTC. Read only: README.md
(GitHub's copy, the same as the local clone at be131ca1; GitHub's main is at 3f8c1a26, three workflow commits ahead: screens, the Store
submission of nightly 272 and a TestFlight note); the live grouplab.org pages (home, /download/, /features/, /tour/, /tour/ballistics/,
/tour/settings/, /tour/capture/, /shoot-a-target/, /guides/, /releases/, /support/ and /android-test/); and from the local clone
website/features.json, website/tour.json, website/build.py, docs/RELEASE-NOTES.md (nightlies 264 to 272), docs/notes/STATE.md,
for-alan.md, docs/PLATFORM-SUPPORT.md, docs/PHONE-PARITY.md, docs/ANDROID.md, docs/USER-GUIDE.md, docs/TESTING-GUIDE.md,
NOTES-FROM-PLANNING.md (entry 527) and the commits since entry 527; external-status.md from GitHub. The open `consistency` issue (6)
lists only the README's shields.io badge answering 408, so nothing here repeats it. Six findings, all small. Nothing here needs Alan.

Checked and in agreement, so not findings: the README, download page, releases page and tour all name nightly 272; the App Store card
(1.0.257), the Mac App Store card (1.0.263 waiting for review) and the Microsoft Store card (1.0.270) match external-status.md; the
Play wording (declined 4 December, applies again no earlier than 18 December, no date promised) agrees across /download/,
/android-test/, PLATFORM-SUPPORT.md, the README and ANDROID.md; the running total "27 fixes from 34 error reports and 18 changes people
suggested" is the same on the releases page and in the README; entry 527's fixes are live (no "a day or so behind" anywhere public,
`pool-set` names Rename); suggestion 82 (every figure from two shots) is said the same way in the README, the Features card
`six-figures` and the guide; nightlies 271 and 272 (store-bought targets straight to Which target is this?, the printed grid scale,
recent calibers and distances) are on the Features cards `picture-check`, `store-targets` and `shooting-defaults` and in the guide; no
page says a lawyer is reviewing anything; "What GroupLab is not" is gone; Justin is named nowhere public; Thanks names Unholy, Jylee,
Fenix and Quack; the donor pack lists 9 PDFs and the page shows 9.

### 1. The tour says the phone's Ballistics is not yet pictured, but the phone pictures now have it

- **Where:** website/tour.json lines 833 to 836 (`ballistics`, `mobile`), live at https://grouplab.org/tour/ (the Ballistics card
  reads "On the phone; not yet pictured there", from website/build.py line 3005) and https://grouplab.org/tour/ballistics/ (Mobile
  side: "The phone's pictures now come from the Android emulator, and this screen is not yet among the ones it takes.").
- **What is true:** the emulator has taken the phone's Ballistics pictures since run 49080371936 (commit 35b4937f, "Features shows
  fold-ballistics"); docs/figures/screens/phone/fold-ballistics-dark.png and fold-ballistics-light.png exist, and the live Features page
  shows fold-ballistics-dark.webp. The commit changed features.json's `ballistics` card to `"shot": "fold-ballistics"` but left the
  tour's entry as `"pending": true`.
- **What it should say:** give the tour's `ballistics` mobile side `"shot": "fold-ballistics"` with a caption (for example "Ballistics
  on a phone-sized screen: the dope, the trajectory and the chance of a hit"), drop `pending` and the "not yet among the ones it takes"
  words, and give it the three parts and two to five steps the tour check asks of a Mobile side. A check that a tour page is not
  `pending` when its picture exists in docs/figures/screens/phone/ would keep this from coming back.

### 2. The tour does not know about the recent calibers and distances (suggestion 83, nightly 271)

- **Where:** website/tour.json line 857 (`settings`, the Shooting defaults part), live at https://grouplab.org/tour/settings/:
  "What a new target starts with: the last distance or always one you choose, rounds fired asked for, one a bull or not known, and the
  last rifle and load or none. The caliber is still asked for every target." And line 1227 (`capture`, The caliber and the distance),
  live at https://grouplab.org/tour/capture/: "One row, remembered from the last target, with Change to type new ones".
- **What is true:** from nightly 271 the calibers and shot distances used lately are one-tap buttons under every caliber and distance
  box, on the phone (the question, Change, CSV import) and the computer (commit bfb05e86, `CaliberBox.OfferRecent`,
  `RecentDistances`). The Features card `shooting-defaults` and the guide were updated in that commit; the tour was not.
- **What it should say:** Shooting defaults: add "with the calibers and distances you used lately offered as one-tap choices under
  their boxes" after "The caliber is still asked for every target", in the same words as the `shooting-defaults` card. Capture: "with
  Change to type new ones or tap one you used lately". If the computer's marking screen Setup part (the `marking` entry, "Caliber, shot
  distance and rounds fired come first") is pictured with the buttons, one clause there too.

### 3. HEIC photos open on every platform now, but the Features page does not say so anywhere

- **Where:** website/features.json line 615 (`open-anyhow`, "Open by dropping or pasting"), live at https://grouplab.org/features/.
  The word HEIC does not appear on the live Features page at all.
- **What it says:** "A target opens by dropping its picture on the window or pasting it, a screenshot or an image copied from a
  browser included; ...". The card's own `note` list carries "HEIC photos from an iPhone now open" and "HEIC photos from an iPhone now
  open on Windows and Linux", so the release notes are matched to it, but the sentence a reader sees says nothing.
- **What is true:** from nightly 264 a Mac opens HEIC, and from nightly 265 Windows (once Microsoft's HEIF Image Extensions and HEVC
  Video Extensions are installed, with Get the extensions and Try again) and Linux (with the system's libheif) open it too
  (docs/RELEASE-NOTES.md lines 135 and 150; docs/USER-GUIDE.md line 211). The phones read HEIC already. An iPhone owner who wants to
  know whether the computer takes their photos would look on the Features page.
- **What it should say:** one clause in `open-anyhow` (or `any-photo-app`), for example "An iPhone's HEIC photos open too: on the
  phone, on a Mac, on Windows once Microsoft's two free or low-cost extensions are installed, which GroupLab offers to fetch, and on
  Linux with the system's libheif." Mark it `reworded` with the next build. Windows is built and not yet checked with a real iPhone
  photo (request 127), so either say "not yet tried with a real iPhone photo on Windows" or hold the Windows clause until 127 is
  answered, whichever CLAIMS.md asks.

### 4. PHONE-PARITY.md has not kept up with the phone since nightly 266

- **Where:** docs/PHONE-PARITY.md line 75 (`pool-set`), line 33 (`other-targets`), line 35 (`problem-dialog`) and line 86
  (`shooting-defaults`), on GitHub.
- **What they say:** the `pool-set` row stops at nightly 255 (error report 68). The `other-targets` and `problem-dialog` rows stop at
  nightly 251. The `shooting-defaults` row lists the distance, the paper and the camera, nothing about recent calibers or distances.
- **What is true:** nightly 266 (suggestion 81, commit ade1ab48): the phone's open targets have Pool these and Sessions has Pool
  sheets. Nightly 267 (error report 76's leftovers, commit 944c478d): a pooled set is renamed on the phone, and its name shows in its tab
  and Compare. Nightly 271 (commits 40ad4a4d and 274b4809): a photo with no GroupLab markers goes straight to Which target is this?
  with Mark it by hand first, and every Retake card offers Mark it by hand. Nightly 272 (commit b1ff6c7c, `GridScale`): Mark it by hand
  takes its scale from a printed grid. Nightly 271 (commit bfb05e86): recent calibers and distances as one-tap buttons. None of those
  commits touched PHONE-PARITY.md. The site build only checks that every feature has a row, so it cannot see this.
- **What it should say:** one clause on each row, in the file's own style: `pool-set` "suggestion 81: Pool these on the open targets
  and Pool sheets in Sessions (nightly 266); report 76: Rename a session renames a pool, and its name leads its tab and Compare (nightly
  267)"; `other-targets` "the scale from a printed grid on Mark it by hand (`GridScale`, nightly 272)"; `problem-dialog` "a picture
  with no GroupLab markers goes straight to Which target is this?, and every Retake card offers Mark it by hand (`PhoneAnalysis.NoMarkers`,
  nightly 271)"; `shooting-defaults` "the recent calibers and distances under their boxes (suggestion 83, nightly 271)".

### 5. The README still says every nightly goes to each store

- **Where:** README.md line 366 (Status, "Before the first numbered release"), on GitHub: "since then every nightly that passes its
  checks goes to each store by itself, as each store accepts it." Also, internal only, docs/notes/STATE.md line 49: "iOS (Phase 8): on
  the App Store (entry 513), each nightly to App Review".
- **What is true:** since the change of 6 December, a nightly goes to App Review only when no review is open on that platform, one
  review at a time, and the builds in between are never sent; after a rejection nothing goes to Apple on that platform until Alan says
  so (today iPhone and iPad wait on Apple's answer about 1.0.261, and Mac build 272 waits behind 1.0.263). Google Play production refuses
  every build until Google allows it. Entry 527 retired the same claim from the Features card, the guides and PLATFORM-SUPPORT.md;
  this sentence was missed.
- **Evidence:** external-status.md on GitHub, "The App Store version, 2026-12-13 15:03 UTC": "App Store, Mac: version 1.0.263 (build
  263) is waiting for review; build 272 waits until the review ends." and the 1.0.261 REJECTED line; "Google Play production,
  2026-12-13 03:07 UTC": "blocked: Google refused it".
- **What it should say:** CLAIMS.md line 418 holds the sentence as Alan's decision of entry 513, so change only the clause, for example
  "since then the nightlies that pass their checks go to each store by themselves: the Microsoft Store and Google Play's tests take
  every one, and Apple one review at a time." STATE.md line 49: "one review at a time" in place of "each nightly". If `consistency.py`
  can, add "every nightly that passes its checks goes to each store" to the retired wording.

### 6. for-alan.md names the older Mac tester build for request 111

- **Where:** docs/notes/for-alan.md line 1, request 111: "possible now: Apple approved Mac build 259 for the Mac testers group on 10
  December".
- **What is true:** Apple has since approved Mac build 263 for Mac testers (external-status.md on GitHub, "TestFlight, 2026-12-13 15:03
  UTC": "Apple approved Mac build 263 for Mac testers, who can install it"). The friend would get 263, with the cleaned listing and the
  fixes since 259.
- **What it should say:** "possible now with Mac build 263, which Apple approved for the Mac testers group", the rest unchanged. The
  public link itself is never written anywhere (question 116).

When done: the README, the site, the tour check and the Features check pass, STATE and the log updated, and one plain line in
for-alan.md saying what was done. Nothing here needs Alan.

## 2026-12-10, entry 527: consistency audit, 2026-12-10

**Status: actioned 2026-12-10. Every section done; nothing waits.** 1: the App Store's pace reworded on the Features card (`app-store`, reworded), the README's Status line, the user and testing guides, the download page's Apple card and, clause by clause only, PLATFORM-SUPPORT.md's Minimums row and Apple mobile sentence (the README regenerated by `platform-support.py`); "follows the nightlies a day or so behind" is retired wording now, so `consistency.py` reports it if it comes back. 2: `pool-set` names Rename and F2 for a pooled set on the computer; the guide says the name is not yet in its tab or Compare and the phone cannot rename one. 3: the guide's phone tour paragraph says the tour steps aside for a question over its step; the computer's "never over it" still holds at every combination, with "waits at the bottom" covering the known cases. 4: requests 111 (possible now with Mac build 259) and 126 (1.0.259 in review since 8 December), and STATE's Mac line.

From the planning session's scheduled consistency audit (entry 267 section 2b), run 2026-12-10 about 16:50 UTC. Read only: README.md
(the local clone at 5e3ee2f5, entry 526, not yet pushed; GitHub's main is at cda8abd4, one screens commit ahead, so README.md and the
docs are the same on both apart from the pictures); the GitHub release v1.0.0-nightly.261 (GitHub API); the live grouplab.org pages
(home, /download/, /features/, /tour/, /shoot-a-target/, /guides/, /releases/, /support/ and /android-test/); and from the local clone
website/features.json, website/build.py, docs/RELEASE-NOTES.md (nightlies 259 to 261 and the entry 525 and 526 notes for 262),
docs/notes/STATE.md, for-alan.md, external-status.md, error-reports.md, suggestions.md, docs/PLATFORM-SUPPORT.md, PHONE-PARITY.md,
ANDROID.md, USER-GUIDE.md, TESTING-GUIDE.md, NOTES-FROM-PLANNING.md (entries 524 to 526) and the commits since entry 524. The open
`consistency` issue (6) lists only the README's shields.io badge answering 408, so nothing here repeats it. Four findings, all small.
Nothing here needs Alan, unless finding 1's wording is held as his statement (see there).

Checked and in agreement, so not findings: the README, download page, releases page, tour and GitHub release all name nightly 261;
the App Store card (1.0.257), the Mac App Store card (1.0.252 waiting for review) and the Microsoft Store card (1.0.259) match
external-status.md; the Play wording (declined 4 December, applies again no earlier than 18 December, no date promised) agrees across
/download/, /android-test/, PLATFORM-SUPPORT.md, the README and ANDROID.md; the running total "25 fixes from 32 error reports and 12
changes people suggested" is the same on the releases page and in the README; entry 524's nine fixes are live (the release body names
every device and no longer says unsigned; the releases page's numbering sentence; "whenever the screens change, and at least once a
week"); the Support page says the forum replies are often written by an AI assistant; no page says a lawyer is reviewing anything;
"What GroupLab is not" is gone; Justin is named nowhere public; Thanks names Unholy, Jylee, Fenix and Quack; the donor pack lists 9
PDFs and the page shows 9; no public page claims the computer opens HEIC (suggestion 74).

### 1. "The App Store follows the nightlies a day or so behind" and "every nightly is submitted to Apple" no longer hold

- **Where:**
  - website/features.json line 1555 (`app-store`), live at https://grouplab.org/features/#app-store: "Every nightly that passes its
    checks is submitted to Apple, which releases it by itself once approved, so the App Store follows the nightlies a day or so behind."
  - docs/PLATFORM-SUPPORT.md line 39 (the Minimums table, iPhone and iPad row), published as README.md line 208 and the download
    page's "What each device needs" table: "the App Store follows the nightlies a day or so behind."
  - README.md line 360 (Status, "What is not finished yet"): "the newest iOS builds on the App Store (Apple releases each nightly's
    version a day or so after the nightly, once it approves it)".
  - Milder, the same claim that every nightly goes to Apple: docs/PLATFORM-SUPPORT.md line 74 (Apple mobile), published as README.md
    line 243 and on /download/; website/build.py line 975 (the download page's App Store card); docs/USER-GUIDE.md line 78 ("Every
    nightly that passes its checks is submitted to Apple on its own"); docs/TESTING-GUIDE.md line 92 ("each nightly that passes its
    checks follows it there once Apple approves it").
- **What is true:** since entry 513's change of 6 December, a nightly goes to App Review only when no review is open on that platform,
  one review at a time, and the builds in between are never sent. Today the App Store has 1.0.257 while the newest nightly is 261;
  1.0.258 was turned down on 7 December; 1.0.259 has been in review since 19:49 UTC 8 December; build 260 will never be submitted and
  build 261 waits until the review ends. The download page's own Apple paragraph already says "one review at a time, so the App Store
  copy follows the nightlies by the days a review takes", so the site contradicts itself.
- **Evidence:** docs/notes/external-status.md, "The App Store version, 2026-12-10 14:49 UTC": "On the App Store now: version 1.0.257"
  and "App Store, iPhone and iPad: version 1.0.259 (build 259) is in review; build 261 waits until the review ends." STATE.md, In flight
  (request 126).
- **What it should say:** for example, "The newest nightly that passes its checks goes to Apple whenever no review is open, one review
  at a time, and is released by itself once approved, so the App Store copy follows the nightlies by the days a review takes, often
  several builds behind." In features.json, mark `app-store` `reworded` with the next build (entry 421). In README.md line 360, drop
  "Apple releases each nightly's version a day or so after the nightly" for words like "the App Store copy follows the nightlies one
  review at a time, and the download page says which version it has". PLATFORM-SUPPORT.md asks not to be reworded: if CLAIMS.md holds
  the Minimums row or the Apple mobile sentence as Alan's words, change only the "a day or so" clause, as entry 524 finding 9 did, or put
  one line in for-alan.md asking him to approve the new words, and regenerate the README with scripts/platform-support.py in the same
  change. A check that no public text says the App Store follows "a day or so" behind would keep it from coming back.

### 2. Renaming a pooled set is in nightly 260 but not on its Features card, and the guide implies more than was built

- **Where:** website/features.json line 1351 (`pool-set`) and line 856 (`session-names`), live at https://grouplab.org/features/;
  docs/USER-GUIDE.md line 516.
- **What they say:** the `pool-set` card, which nightly 260's release note links to, says nothing about naming a pool; `session-names`
  speaks only of sessions. The guide says a session's name "comes first in Session records, in the target's tab and in Compare", then
  "A pooled set's row is named the same way on the computer, and its name leads its row there and on the phone", which reads as if the
  pool's name also shows in its tab and in Compare.
- **What is true:** from nightly 260, a pooled set's row in Session records on the computer has Open and Rename, and F2; the name leads
  the row on the computer and the phone and travels with sync. Not yet built: renaming a pool on the phone, and the pool's name in
  Compare and in the pool's tab.
- **Evidence:** docs/notes/error-reports.md line 69 onward (report 76): "Not yet: renaming a pool on the phone, and the name in Compare
  and the pool's tab." docs/RELEASE-NOTES.md, nightly 260: "In Session records on the computer, a pooled set's row now has Rename in its
  menu and on F2".
- **What it should say:** add one clause to `pool-set` (or `session-names`), for example "On the computer a pooled set's row in Session
  records can be renamed too (Rename or F2), and the name leads its row there and on the phone." with `reworded` set to the next build;
  in the guide, "A pooled set's row is named the same way on the computer; its name leads its row there and on the phone, though not
  yet its tab or Compare, and the phone cannot rename one yet." Change both again when the report 76 leftovers are built.

### 3. The user guide's phone tour does not say what entry 525 changed

- **Where:** docs/USER-GUIDE.md line 945 ("On the phone ... the tour is thirteen steps"), published at https://grouplab.org/guides/.
- **What it says:** "Next does the step for you; End the tour, or the phone's Back, stops it". Nothing about a question opening over a
  step.
- **What is true:** from nightly 262 (entry 525, commit 12903203), if a question covers the step's control, such as the caliber
  question after pressing Choose a photo yourself, the tour steps aside until it closes; Cancel brings the tour back on the same step,
  Continue ends the tour and reads your own picture, and Next closes the question first. This is a change a user will meet on their
  first run, and the guide is where they would look. Entry 526's log says the guides quote no step's words, which is right, but this is
  behavior, not a step's words.
- **What it should say:** one sentence after the Next and End sentence, for example "If a question opens over the step, as the caliber
  question does when you press Choose a photo yourself, the tour steps aside until it closes: Cancel brings it back on the same step,
  and Continue ends the tour and reads your own picture." Ship it with nightly 262's notes. If the computer's paragraph (line 940)
  keeps "never over it", check that it still holds at every combination in docs/TOUR-AUDIT.md; the phone held sideways is the only
  known exception, and that is the phone's paragraph and a DESIGN NEEDED question.

### 4. for-alan.md and STATE.md lag on Apple's Mac tester approval and on request 126

- **Where:** docs/notes/for-alan.md line 1; docs/notes/STATE.md line 58 (Blocked, the Mac App Store).
- **What they say:** for-alan.md line 1, request 111: "your friend's MacBook can do it through the Mac testers group, whose link you
  copy from App Store Connect once Apple approves it"; request 126: "the next nightly goes to Apple in its place". STATE.md: "Request
  111: build 248+."
- **What is true:** Apple approved Mac build 259 for the Mac testers group (external-status.md, "TestFlight, 2026-12-10 14:39 UTC":
  "Apple approved Mac build 259 for Mac testers, who can install it"), so request 111 can go ahead now with build 259. For 126, the
  next build (1.0.259) has been in App Review since 19:49 UTC 8 December, so the line should say it is in review, not that it goes.
- **What it should say:** request 111 in line 1 and its own section: "Apple approved Mac build 259 for the Mac testers group on 10
  December: copy the Public Link from App Store Connect (Apps, GroupLab, TestFlight, Mac testers, Public Link) and send it to your
  friend privately; never post it." Request 126: "1.0.259, with the fix, has been in App Review since 8 December." STATE.md: "Request
  111: possible now with Mac build 259." The link itself is never written anywhere (question 116).

When done: the README, the site and the Features check pass, STATE and the log updated, and one plain line in for-alan.md saying what
was done. Nothing here needs Alan unless finding 1's wording is held as his statement.

---

## 2026-12-10, entry 526: the guided demo, checked step by step on every platform, size and scale, now and every week (Alan, 2026-12-10)

**Status: actioned 2026-12-10. Every section done; the weekly run's first proof is on Monday 14 December.** 1.1 and 1.2: `tests/tour-matrix.json`, 21 computer and 20 phone combinations. 1.3: `tests/Shared/TourAudit.cs`, checks a to i, walked by `Entry526ComputerTourTests` and `Entry526PhoneTourTests`; a test holds every capitalized name in the words to a declared list. 1.4: `scripts/tour-audit.py` contact sheets; chores-haiku looked at both, the main model at the smallest, a common and the largest per platform and at every flag. 1.5: wording through docs-sonnet, five steps changed; three look and flow questions are a DESIGN NEEDED line in `for-alan.md`. 1.6: the fixes in `MainWindow.Demo.cs`, `DemoCardPlacement.cs` and `PhoneDemo.cs`, and `docs/TOUR-AUDIT.md`; the site's tour page and the guides quote no step's words, so they are unchanged. 2.1: the `ci` combinations run in the App and Mobile suites. 2.2: `tour-audit.yml`, Monday 07:30 UTC and by hand: the computer on Windows, macOS and Linux, the phone headless, on the Android emulator (`scripts/android-tour.sh`) and on the iPhone simulator (in `ios-app.yml`, which every nightly starts). 2.3 and 2.4: the rule in `CLAUDE.md`; nothing it writes needs a backup (its pictures are a run's artifact, made again each week), so `docs/RESTORE.md` is unchanged. 3: three release notes.

Alan, 2026-12-10: "Please make code go through each step of the tour for all operating systems at different resolutions and dpi's and
make sure it is displaying correctly. This is one of the most important parts of grouplab and sets the tone for a user if it is not useful
or confusing." And straight after: "This should be part of a weekly audit."

Take entry 525 (the outline landing on the caliber question) first; this entry builds on its hit-test check. Nothing here should need
Alan; if something does, prepare it up front in `for-alan.md` as usual.

## 1. The full audit, now

### 1.1 Where

Every place the guided demo runs: the computer on Windows, macOS and Linux (the Mac App Store copy shares the Mac's screens), Android, and
iPhone and iPad. Both the desktop tour (`MainWindow.Demo.cs`, `DemoSteps`) and the phone tour (`PhoneDemo.Steps`).

### 1.2 At which sizes and scales

Cover the extremes and the common cases, not every combination. Write the chosen list into the audit's own document (1.6) so the weekly
run uses the same one. At least:

- **Computer:** the smallest window GroupLab allows; 1280x720; 1366x768; 1920x1080; 2560x1440; 3840x2160. Display scales 100, 125, 150,
  175, 200 and 250 percent on Windows, Retina 2x on the Mac, and 1x and 2x on Linux. The largest text size GroupLab offers (entry 468) at
  the most cramped of these. A window resized, or moved to a screen with another scale, in the middle of the tour.
- **Phones:** a small Android phone (about 360x640 dp) and a common one (about 412x915 dp) at their real densities; the Fold 7's outer and
  inner screens, and folding or unfolding mid-tour; an Android tablet in portrait and landscape; the smallest supported iPhone, a 402x874
  iPhone and the largest iPhone; an iPad mini and the largest iPad in both orientations; turning the device mid-tour; the phone's largest
  text size (`TextSize.Of`, Dynamic Type on Apple).
- **Both:** the tour started from the beginning, and resumed from a saved step (`Start(from)`); the light and dark looks where both exist.

Headless layout is fine for the geometry checks. For the real rendering, use the real renderers already in CI where they exist (the
Android emulator, the iOS simulator through `apple-screens.py`, the Windows, Mac and Linux runners). Say in the report which combinations
were drawn by a real renderer and which only headless.

### 1.3 The checks on every step, at every combination

Machine checks, failing a test with the step, platform, size and scale named:

a. The step's control is found, on the screen, and not cut off by an edge.
b. Nothing covers it (the hit-test from entry 525).
c. The outline goes round that control and only it, within a few pixels.
d. The card is wholly on the screen, never over the outline, never over a sheet's or dialog's buttons, and its Next and End can be pressed
   without scrolling anything but the card itself (and the card scrolls only at the largest text sizes).
e. The badge is wholly visible, not over the card's words, and its number is not cut off.
f. The pointer is on the card's edge facing the outline.
g. No word in the card is clipped or cut short.
h. "N of M" is right, and Next lands on the screen the next step expects with its control found.
i. Every button, tab or name a step's words mention exists on that screen, spelled as the screen shows it.

### 1.4 Looking at it, not only measuring it

A picture of every step at every combination, put together as one contact sheet per platform. The checks above cannot judge whether a
step is clear, so the pictures are looked at too: `chores-haiku` makes them and lists anything that looks wrong. Then, because Alan calls
this one of the most important parts of GroupLab, the main model looks at every step at the smallest, a common and the largest combination
on each platform, plus everything `chores-haiku` flagged.

### 1.5 Useful and not confusing

Read the tour as a new user would, on each platform. For each step ask three things. Does it say something worth knowing? Does it match
what is on the screen at that moment? Would a shooter who has never seen GroupLab understand it? Wording fixes go through `docs-sonnet`.
Anything that is really a question of how the tour should look or flow (for example, a step that should be dropped, merged or moved, or the
card's look) is a DESIGN NEEDED line for Alan, with the safe parts built and the rest carried on. Never change the look without him.

### 1.6 Fixes and the record

Fix what the checks and the looking find, ahead of other queued work, each fix with its own plain release note. Write the matrix, the
checks and what was found into a short `docs/TOUR-AUDIT.md`, and its backing into the claims register if it says anything checkable. The
site's tour page and the guides change in the same commit wherever a step's words change.

## 2. The weekly audit

2.1 **In ordinary CI on every push:** the machine checks (1.3) at a handful of combinations (the smallest, a common and the largest on
each platform, headless), so a change that breaks the tour fails before it ships.

2.2 **A weekly workflow, `tour-audit.yml`:** the whole matrix from 1.2 with real renderers where CI has them, the checks, and the contact
sheets kept as the run's artifact. Schedule it after the Monday screenshots run, plus `workflow_dispatch`. Each week it opens or updates one
GitHub issue labelled `tour-audit` with the results and a link to the contact sheets, **even when every check passed**, so there is
something to look at each week.

2.3 **Code's part each week:** at the start of a run, alongside the error reports and the `consistency` issue, look for an open
`tour-audit` issue. Look at the pictures as in 1.4, but only those that changed since the last week's accepted set or failed a check (a
pixel compare is enough), so a quiet week costs little. Fix what is wrong, then close the issue with the commit, or close it saying "looked
at, nothing to fix". One line in `for-alan.md` each week: how many steps and combinations, and what was found and fixed.

2.4 Add the weekly audit to the standing rules in `CLAUDE.md` (the error report paragraph is the model) and to `docs/RESTORE.md` if the
workflow writes anything that needs a backup.

## 3. Release notes

Fixes to the app carry their own notes. The workflow, tests and audit document ship nothing, so they are not in an application's notes.

---

## 2026-12-10, entry 525: on the phone, the guided demo's outline lands on the caliber question instead of Choose a photo (Alan, 2026-12-10)

**Status: actioned 2026-12-10. Every section done; nothing waits.** 1.1: Next, Start and End put an open caliber question away as Cancel does (`CapturePage.PutQuestionAway`). 1.2: the outline is drawn only round a control nothing lies over, worked out from the laid-out tree (`PhoneDemo.Over`), not the renderer, whose hit test is a frame behind when the layout is settling. 1.3: while covered, the outline, badge, pointer and card all step aside and come back on Cancel; Continue ends the demo, keeping nothing it made. 1.4: the computer has no such fault, since its in-window dialogs are lifted into the window's overlay above the demo's layer and its other questions are their own windows. 2: `Entry525PhoneDemoTests`, and the headless walk fails a covered step, naming what covers it. 4: the tour page and guides describe the steps, not this case; unchanged.

Alan relayed a user's report in the planning chat on 2026-12-10, with a screenshot: an Android phone (Samsung), nightly 259 or close to it,
the guided demo on step "1 of 13, A sample sheet". The amber outline and its badge "1" sit over the small print of "Which caliber are you
shooting?" ("GroupLab asks for every new target, so the caliber is never left over..."), cutting through the words, and the demo's card
covers the rest of that question, its fields and its Continue and Cancel. The user's words: the box is not drawn around the correct part of
the app or text. Record it in `docs/notes/error-reports.md` as "Told to Alan directly", with nothing personal. If it turns out to be a
Discord thread too, the usual reply rules apply.

## What the planning session found (check it before building on it)

The outline is in the right place. Step 1 outlines `capture-choose-photo` (`PhoneDemo.Steps`), which is "Choose a photo", the left half of
the two-column row under "Take a picture" (`CapturePage`, the `pair` grid). The outline in the screenshot is exactly that half-width shape.
What went wrong is that the caliber question (`CapturePage.ask`, entry 309 section 1.2) had opened over the page and covered that button:

1. The demo's layer leaves the screen usable around the card on purpose, and step 1's words invite the person to "choose a picture you
   already have here". A tap on Choose a photo or Take a picture with no caliber set goes through `AskFirst`, which opens the question as
   a sheet at the bottom of the start page.
2. `PhoneDemo.Find` and `Place` only ask whether the control is `IsEffectivelyVisible`. A control covered by another sheet is still
   "visible", so the outline is drawn round where it would be, now on top of the question's words.
3. The card then places itself by the outline alone, below it, so it lands over the question's fields and buttons. The two overlays fight,
   and neither is usable as meant.
4. Probably also: if the person presses the demo's Next while the question is open, `OpenSample` sets the caliber and shares the sample,
   but nothing closes the question, so `afterAsk` (the person's own Choose) stays pending and the caliber and distance fields stay moved
   into the sheet (`Move(askFields)`). Confirm whether the question or its pending action outlives the demo, and on which screen it shows
   next.

The iPhone and iPad run the same `PhoneDemo` and `CapturePage`, so they have it too.

## 1. The fix

1.1 **Next with the question open:** close it first with `CloseAsk(false)`, so the pending action is dropped and the fields go back onto
the page, then open the sample as now. `End` does the same if the question is open, so nothing from the demo is left behind.

1.2 **The outline is drawn only round a control the person can actually see.** In `Place`, treat the spotlit control as not on show when
something else is on top of it: for example, hit-test the outline's centre against the shell with the demo's own layer left out, and if the
topmost control there is neither the spotlit control nor inside it, hide the outline, badge and pointer. This is general, so any later sheet
or pop-up that covers an outlined control is handled the same way, not only this question.

1.3 **While a sheet covers the step's control, the demo steps aside:** the card is hidden (or, if hiding it reads badly, kept clear of the
sheet so the sheet's fields and buttons can always be pressed; the sheet always wins). When the sheet closes with Cancel, the demo comes back
on the same step, outline and all. If the person goes on with Continue to read their own picture, the demo ends without keeping anything it
made itself; the person's own target is theirs and is kept as any target is. If you find this last part is really a choice about how it
should look or behave, build 1.1 and 1.2, post a DESIGN NEEDED line for the rest, and carry on.

1.4 Check the desktop's guided demo (`MainWindow.Demo.cs`) for the same thing: an outline drawn round a control that a dialog or sheet has
covered. Fix it the same way if it is there; say in the report if it is not.

## 2. Tests

- A new `Entry525PhoneDemoTests` (next to `Entry465PhoneDemoTests`): start the demo with no caliber, press `capture-choose-photo` as a person
  would; the question shows (`CapturePage.Asking`), and the outline, badge and pointer are not visible, and the card does not overlap the
  question's Continue or Cancel. Cancel: the outline is back round Choose a photo on step 1. Again, then Next with the question open: the
  question is closed, no pending action runs afterwards, and the sample's result shows. The same with `capture-take-picture`.
- In the headless walk of every step (entry 446), add the check that the outline's centre hit-tests to the spotlit control, so a step whose
  control is covered fails a test rather than showing a box in the wrong place.

## 3. Release note

Kind `fixed`, something like: "During the guided demo on a phone or tablet, the amber outline no longer lands on the caliber question's
words; the demo steps aside until you answer or cancel the question. (Entry 525)"

## 4. The rest

The tour page on the site and the guides describe the demo's steps, not this case, so no wording change is expected; say in the report
whether that held. A clear, small and safe fix, so it may go ahead of other queued work.

---

## 2026-12-07, entry 524: consistency audit of 7 December

**Status: actioned 2026-12-08. Every section done; nothing waits.** 1: README's Status line now says a Mac version is waiting for Apple's review and that the download page says which, so it cannot go stale. 2: `for_release()` gives the statement's first paragraph whole (it names iPhone, iPad and Android) and then the other leads, ending "What each device needs, and the whole statement, always current"; `release_line_problems` fails `--release` and `--check` on a platform left out or the word unsigned. Published release bodies stay frozen; the newest thirty were not edited, since each links to the download page, which is current. 3: the Features page treats any phone platform as the phone (`set(platforms) & PHONES`), in the card and in the check; `app-store` has its own Mobile words; it was the only iPhone-only feature. 4: `any-photo-app` reworded as asked, `reworded` naming nightly 258; PHONE-PARITY.md says a sitting with an iPhone or iPad. 5: `compare` takes `fold-compare` and `cep` takes `fold-figures`, which shows CEP 50 and its circle; `shots-to-zero` and `why` keep their reasons, because that picture shows neither. The other `noPicture` reasons need steps the emulator walk does not have yet (a rifle and load, the camera, Android's own pickers), so they stay. 6: release-note-corrections.json replaces 0b9a29e7's note (internal) with "reaches Compare loads with two loads and the figures; Ballistics is reached but not pictured yet"; nightly 258's published notes stay as they are. 7: the releases page says a build follows each change that passes the tests and that since nightly 92 a gap means a number never used. 8: the tour, each tour page, the Features page and the README say the pictures follow the screens' changes and at least once a week. 9: "GroupLab's own updater does not install a Mac download" in PLATFORM-SUPPORT.md, the README regenerated, MacBuildsTests' held sentence with it.

From the planning session's scheduled consistency audit (entry 267 section 2b), run 2026-12-07 about 16:50 UTC. Read only: README.md
from GitHub's main (raw.githubusercontent.com; the local clone at 51303108 is the bot commits for nightly 258 behind main 296fc4f5, and
differs only in the newest-build lines); the GitHub releases v1.0.0-nightly.258 and nightly (GitHub API); the live grouplab.org pages
(home, /download/, /features/, /tour/, /shoot-a-target/, /guides/, /releases/, /support/ and /android-test/); and from the local clone
website/features.json, website/build.py, scripts/platform-support.py, docs/RELEASE-NOTES.md, docs/notes/STATE.md, for-alan.md,
external-status.md, docs/PLATFORM-SUPPORT.md, PHONE-PARITY.md, ANDROID.md, TESTING-GUIDE.md, NOTES-FROM-PLANNING.md (entries 520 to
523) and the commits since entry 522. There is no open GitHub issue labelled `consistency` (checked through the GitHub API), so nothing
here repeats one. Nine findings, all small; 1 to 4 matter most. Nothing here needs Alan.

Checked and in agreement, so not findings: the README, download page, releases page and tour all name nightly 258; the App Store card
(1.0.257, released 17 November), the Mac App Store card (1.0.252 in review) and the Microsoft Store card (1.0.257) match
external-status.md; the Play wording (declined 4 December, applies again no earlier than 18 December, no date promised) agrees across
/download/, /android-test/, PLATFORM-SUPPORT.md, the README and ANDROID.md; the running total "21 fixes from 28 error reports and 12
changes people suggested" is the same on the releases page and in the README; entry 522's four fixes are live (the Mac tester's "every
few builds since nightly 236" on the download card and in the README); the phone tour shows Compare loads and the figures from entry 523
and still says Ballistics is "not yet pictured there"; no page says a lawyer is reviewing anything; "What GroupLab is not" is gone;
Justin is named nowhere public; Thanks names Unholy, Jylee, Fenix and Quack.

### 1. The README names the wrong Mac App Store version

- **Where:** README.md line 360 (Status, "What is not finished yet"), hand-written.
- **What it says:** "the Mac copy in the Mac App Store (not there yet; version 1.0.248 is waiting for Apple's review)".
- **What is true:** version 1.0.252 (build 252) is waiting for review (docs/notes/external-status.md, "App Store, Mac"; STATE.md,
  "Blocked, and on what"; the download page's Mac card, which `mac_store_card()` generates, already says 1.0.252).
- **What it should say:** 1.0.252, and better, a sentence that cannot go stale: either generated from the same external-status.md block
  as the download card (a readme.py marker), or worded without a version, for example "the Mac copy in the Mac App Store (not there
  yet; a version is waiting for Apple's review, and the download page says which)". This is the second time this line has lagged
  (entry 519 set it to 1.0.248).

### 2. Every GitHub release calls the macOS build unsigned and leaves out the phones

- **Where:** scripts/platform-support.py, `for_release()`, line 73, appended to each release by nightly.yml. Seen on
  https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.258 and nightly 257.
- **What it says:** "Windows is where GroupLab is developed and tested by hand. Linux builds are published and are worth trying. macOS
  builds are published, and the Apple silicon build has been run on two Macs. How to open the unsigned macOS build, and the whole
  statement, always current: https://grouplab.org/download/"
- **What is true:** the macOS build has been signed, notarized and stapled since nightly 135 (PLATFORM-SUPPORT.md, "Running the macOS
  build"). And the statement's first paragraph says iPhone and iPad are supported through the App Store and Android through the APK and
  Google Play's test, but `for_release()` keeps only the bold text of each lead paragraph before the first "## ", so that sentence (not
  bold) is dropped, and Android's lead sits under "## What happens once the application settles", so it is dropped too.
- **What it should say:** the whole first paragraph of the statement (or the bold leads plus the phones' sentence), then "What each
  device needs, and the whole statement, always current: https://grouplab.org/download/". No "unsigned". A test in the script's
  self-test that the line names every platform the download page offers and never says "unsigned macOS" would keep it there.
  Published release bodies are frozen by design (entry 168 section 5), so the fix is for new releases only; Code decides whether the
  newest thirty are worth editing.

### 3. The App Store card on the Features page says "On the desktop only, for now" in the phone view

- **Where:** https://grouplab.org/features/#app-store with the Mobile switch on. website/build.py lines 3428 to 3431; website/features.json
  line 1544 (`app-store`, platforms "iPhone and iPad", no `mobile` entry).
- **What it says:** "On the desktop only, for now." above "On iPhone and iPad, from the App Store".
- **What is true:** it is an iPhone and iPad feature. The cause is the test `"Android" in f["platforms"]`, which treats a feature that
  lists only iPhone and iPad as missing from the phone.
- **What it should say:** nothing about the desktop. Test for any phone platform (`set(f["platforms"]) & PHONES`), and give `app-store`
  either a phone picture or its own words, for example "GroupLab from Apple's App Store; on Android the same job is Google Play's closed
  test." Check that no other iPhone-only feature gets the same note.

### 4. "Pictures from any photo app" says the iPhone part is still being built

- **Where:** website/features.json line 1674 (`any-photo-app`), on https://grouplab.org/features/ (Photos and the phone).
- **What it says:** "On iPhone and iPad, still being built, Photos and Files open from GroupLab, and a Google Photos picture is shared
  into GroupLab".
- **What is true:** GroupLab is released on the App Store for iPhone and iPad, and docs/PHONE-PARITY.md line 39 marks this "on a device":
  built, the simulator proves the pickers open and a shared or opened picture is read, and only choosing, iCloud and the share sheet
  wait for a real iPhone or iPad. The same row says they "wait for the TestFlight sitting", which also dates from before the App Store.
- **What it should say:** "On iPhone and iPad, Photos and Files open from GroupLab and a Google Photos picture is shared into it, because
  iOS lets no app open another app's library; this is built and not yet checked on a real iPhone or iPad." The Features check needs
  `"reworded"` naming nightly 258 (entry 421). In PHONE-PARITY.md, "the TestFlight sitting" becomes "a sitting with an iPhone or iPad".

### 5. The phone's new pictures of Compare loads and the figures are not on the Features page

- **Where:** website/features.json, `compare` (line 809), `shots-to-zero` (677), `cep` (765) and `why` (787): each `mobile.noPicture`
  says the phone's screen "is photographed at the next sitting with the phone". https://grouplab.org/features/ with the Mobile switch
  on shows no phone picture for any of them.
- **What is true:** entry 523 added fold-compare and fold-figures to the emulator run, and both are live
  (https://grouplab.org/assets/screens/phone/fold-compare-dark.webp and fold-figures-dark.webp answer 200; the tour uses them).
- **What it should say:** `compare` takes `"shot": "fold-compare"`, and the figures' features take `"shot": "fold-figures"` where that
  picture shows them. While there, the other `noPicture` reasons that say "at the next sitting with the phone" for a screen the emulator
  could now take are worth one look; leave the ones that truly need a real phone (the camera, Android's own pickers).

### 6. Nightly 258's note says the phone's pictures reach Ballistics, but Ballistics is not pictured

- **Where:** docs/RELEASE-NOTES.md and the v1.0.0-nightly.258 release, Under the hood: "The test build's picture-taking run on the phone
  now also reaches Compare loads with two loads, Ballistics and the figures, so grouplab.org can show them."
- **What is true:** the tour still says Ballistics is "On the phone; not yet pictured there", there is no phone Ballistics picture on the
  site (assets/screens/phone/fold-ballistics-dark.webp answers 404), and STATE.md says "Ballistics is the one phone tour page not pictured
  (the walk enters no rifle or load)".
- **What it should say:** "reaches Compare loads with two loads and the figures, so grouplab.org can show them; Ballistics is reached but
  not pictured yet, because the walk enters no rifle or load". Through docs/release-note-corrections.json if it can amend an Under the
  hood note; if it cannot, say so in the log and leave it.

### 7. The releases page says nightlies come on the nights the application changed, with gaps

- **Where:** https://grouplab.org/releases/, the line under the lead; website/build.py line 2854.
- **What it says:** "Nightly builds are produced on the nights the application changed, so a gap in the numbers means nothing shipped that
  night."
- **What is true:** a build is made after each change that passes the tests, often several a day (nightlies 255, 256 and 257 were all on
  2026-12-05; the download page says "Rebuilt after every change that passes its tests"), and since nightly 92 each build takes the last
  published number plus one, so a quiet night leaves no gap (docs/RELEASE-NOTES.md, "Why the nightly numbers skip").
- **What it should say:** for example "A new build is made after each change to the application that passes the tests, sometimes several
  in a day. Since nightly 92 each build takes the next number, so a gap means a number was never used." Keep the sentences about website
  work and the numbers below 92.

### 8. "Regenerated every week" understates how often the desktop pictures follow the application

- **Where:** website/build.py line 3024 (the tour: "The pictures are regenerated every week from the newest build"), line 3056 (each tour
  page: "regenerated every week") and line 3495 (the Features page: "from the newest build, regenerated every week"); README.md line 54
  ("in both themes at every size, every week").
- **What is true:** .github/workflows/screenshots.yml runs every Monday and also on every push to main that changes the application's
  screens (its `push: paths:`, entry 253 section 5), so the pictures follow each change that touches a screen.
- **What it should say:** "regenerated whenever the application's screens change, and at least once a week", or words to that effect, in
  all four places.

### 9. A sentence in the platform statement lost what "them" refers to

- **Where:** docs/PLATFORM-SUPPORT.md line 27, published in the README (What is supported) and on the download page.
- **What it says:** "The tests run on macOS on every build. The Mac build is signed and notarized, and is sent to the Mac App Store. The
  updater does not install them, and the developer still does not own a Mac."
- **What is true:** "them" once meant "These builds" in the sentence that requests 120 and 121 replaced (commit 6f29644d); it now reads as
  if the updater does not install the Mac App Store copies. What is meant is that GroupLab's own updater does not install a Mac
  download; it says a newer build exists and the download is left to the person.
- **What it should say:** for example "GroupLab's own updater does not install a Mac download, and the developer still does not own a
  Mac." The file asks not to be reworded; this repairs only the sentence the requests already changed, as entry 166 did for the macOS
  paragraph. Regenerate the README with scripts/platform-support.py in the same change.

When done: the README, the site and the Features check pass, STATE and the log updated, and one plain line in for-alan.md saying what
was done. Nothing here needs Alan.

---

## 2026-12-07, entry 523: a queue for the rest of this week, three jobs that need nobody

**Status: actioned 2026-12-07. Sections 1 and 3 done; section 2 done for Compare loads and Showing the work, not for Ballistics, its reason below.** 1: two causes. A focusing tap held a moment too long opened the box's Cut, Copy and Paste menu, whose layer took every press on Next (run 44906341195): entry 447's hold-off was set on the box, but Avalonia asks the part that has the pointer and the setting is not inherited, so holding is now off on every part of the box, and the menu lets its closing press through, so Next works in one press with it open. In run 45549873792 the system closed the keyboard by itself after the simulator's screen thread stood still for 6.3 s; the scenario then taps the field again for real and presses Next again. `Entry523KeyboardTests`; green iOS app runs 47783512101, 47791096367 and 47797307215, three in a row. 2: Compare loads with two loads and the figures (Showing the work) pictured on the cover screen and their tour pages updated; Ballistics opened with no rifle or load ("The solver needs a rifle and a load"), which does not show what the page describes, so it stays "not yet pictured" until the walk can enter a rifle and a load. 3: the splash's two static brushes belonged to whichever thread first touched the class; immutable now, `Entry523SplashThreadTests`.

From the planning session, 2026-12-07 about 08:30 UTC. Alan chose these three from the "needs nobody" list. Work them in this order.
Usual guard: stop at 85% of the week (88% to finish a block); the week resets 2026-12-10 02:00 UTC. Error reports and suggestions
still come first, as always (entries 457 and 492). Note: entry 522 is already the 2026-12-04 consistency audit, so this is 523.

### 1. The flaky iPhone real-tap step on Targets' keyboard Next

STATE ("Needs nobody, after entry 508"): the iOS real-tap step that presses Next on the keyboard bar on Targets fails now and then
(ios app runs 44891904639 and 44906341195: the button covered by a light-dismiss overlay, or not showing; passed in 44903839710).
Find what opens the overlay and fix the cause, not the test's timing alone. Done when the iOS app run is green several times in a row
(as entry 447 part 3 and entry 514 proved theirs), with the run numbers in the log.

### 2. Phone tour pictures of Compare loads (entry 520 section 4)

Add Compare loads with two loads from the generated sample sessions to the emulator's screenshot run (scripts/android-screens.sh), and
Ballistics and Showing the work if they are cheap, then drop "not yet pictured there" on grouplab.org/tour/ for each one pictured. Only
material nobody owns (SOURCES.md). Update the README or site text in the same change if it refers to these pictures (entry 267).

### 3. Entry507SplashTests failing locally

The six Entry507SplashTests fail on Alan's PC (thread ownership) and pass in CI. Make them pass in both places without weakening what
they check, so a local test run comes out clean. Say in the log what differed between local and CI.

When done: STATE, the log entry, and one plain line in for-alan.md saying what was done. Nothing here needs Alan.

## 2026-12-04, entry 522: consistency audit, 2026-12-04

**Status: actioned 2026-12-04. Every section done except section 1's "Better still", with its reason.** 1: overtaken the same evening by Google's refusal of production (Alan, 2026-12-04, request 125): the Play card on /download/, /android-test/'s lead and What helps, PLATFORM-SUPPORT.md (so the README and the download page) and ANDROID.md now say Google asked for 14 more days of closed testing with testers who use the app and that GroupLab applies again no earlier than 18 December, no date promised; "Leaving and joining again starts the count over" kept, as it is true of the new period; the README's "until GroupLab is on the Play Store" is still true. "Better still" not done: external-status.md's play block reads "Precondition check failed" alike before an application, while one is pending and after a refusal, so the wording cannot follow it until the first accepted production upload; STATE.md says to change the wording that day. 2: nightly 253 counted through release-note-corrections.json (1.0.0-nightly.253, one more fix; the total is now 19 fixes from 26 error reports), and release-notes.py counts a commit whose fixed notes name N different error reports with Reported-via of one source xN as N fixes, each note with its own post, and fails it when the counts do not match (`split_reports`, self-tested). 3: the same tester (checked), so "reports every few builds since nightly 236" in PLATFORM-SUPPORT.md, the download card and the README, backing extended. 4: both PHONE-PARITY.md rows, plus error report 68 on pool-set.


From the planning session's scheduled consistency audit (entry 267 section 2b), run 2026-12-04 about 16:50 UTC. Read only: README.md,
docs/RELEASE-NOTES.md, website/features.json and docs/notes/external-status.md from GitHub's main (raw.githubusercontent.com; the local
clone at 99637346 is 2 bot status commits behind main 410ea4c1); the live grouplab.org pages (home, /download/, /features/, /tour/,
/shoot-a-target/, /guides/, /releases/, /support/ and /android-test/); and from the local clone docs/notes/STATE.md, for-alan.md,
PLATFORM-SUPPORT.md, PHONE-PARITY.md, ANDROID.md, TESTING-GUIDE.md, USER-GUIDE.md, error-reports.md, suggestions.md, website/build.py
and the commits since entry 520. There is no open GitHub issue labelled `consistency` (checked through the GitHub API), so nothing here
repeats one. Four findings, all small. Nothing here needs Alan.

Checked and in agreement, so not findings: entry 520's three fixes are live (9, now 10, changes people suggested; the macOS item of
Trying GroupLab names the Mac App Store); the README, download page and releases page all name nightly 254; the App Store card (1.0.253
on the App Store, released 17 November), the Mac App Store card (1.0.248 in review) and the Microsoft Store card (1.0.254) match
external-status.md; entry 521's tick order is in the Features sentence, the user guide (USER-GUIDE.md line 554) and the release notes;
report 66's two copies of one set sheet are in the user guide (line 754); no page says a lawyer is reviewing anything; "What GroupLab is
not" is gone; Justin is named nowhere public; Thanks names only Unholy, Jylee, Fenix and Quack. The tour's line "these are from nightly
253" is one build behind the phone screenshots of commit 276ac09c (after nightly 254); it should catch up at the next site build, so it
is not a finding unless it does not.

### 1. The Play wording still waits on the 14 days, but production access has been applied for

- **What is true:** request 119 is done. Play production access was applied for on 2026-12-03 at 10:04 UTC, after the closed test had its
  12 testers for 14 days, and Google's review is under way (STATE.md, "In flight" and "Blocked, and on what"; external-status.md, "Google
  Play production", still "Precondition check failed" until Google approves).
- **Where it still reads as if the count were running:**
  - https://grouplab.org/android-test/, the lead (website/build.py line 3582): "GroupLab can be listed publicly on Google Play once 12
    people have been in its test for 14 days in a row."
  - https://grouplab.org/download/, the Google Play closed test card (website/build.py line 991): "The public Play listing follows once
    12 testers have stayed in the test for 14 days and Google approves production access".
  - docs/PLATFORM-SUPPORT.md line 56, published in the README (line 225) and on the download page under What is supported: the same
    sentence.
  - docs/ANDROID.md lines 9 and 10: the same sentence.
- **What it should say:** that the closed test has had its 12 testers for 14 days, production access was applied for on 3 December 2026,
  and the public listing follows once Google approves it; testers are still welcome. Keep /android-test/'s steps and "What helps" (more
  testers still give a margin, request 118), but drop or reword "Leaving and joining again starts the count over" if it no longer
  applies.
- **Better still:** make the Play card and the /android-test/ lead follow external-status.md's "Google Play production" block, the way
  `mac_store_card()` (website/build.py line 113, entry 519) follows the App Store block, so the wording turns to "on Google Play" by
  itself the night the first production upload is accepted, and the README's Android row and the "until GroupLab is on the Play Store"
  wording for GroupLab Dev (README "Before you install") are checked in the same change.

### 2. Nightly 253 counts one fix where it shipped two

- **Where:** docs/RELEASE-NOTES.md, 1.0.0-nightly.253 (about line 30), https://grouplab.org/releases/ (build 253), and the running total
  "Since nightly 206: 18 fixes from 26 error reports and 10 changes people suggested." at the top of the releases page and in README.md
  (after the whats-new block).
- **What it says:** two "What you will notice" notes, (Error report 65) and (Error report 66), then "From your reports and targets in
  this build: 1 fix from 2 error reports." Only the first note says where it came from ("found from 2 Discord posts"); the second says
  nothing.
- **What is true:** two fixes, each from its own Discord post: issue 65 from the help forum and issue 66 from the bug-reports forum
  (docs/notes/error-reports.md lines 14 and 25). Both were built in one commit, 32f20aa7, which carries one trailer, "Reported-via:
  Discord x2", so the script counted the commit once and hung both posts on the first note.
- **What it should say:** each note "(found from a Discord post)", and "2 fixes from 2 error reports", so the running total becomes 19
  fixes (check the figure the script gives). Through docs/release-note-corrections.json as in entry 520 finding 1, since the build is
  published.
- **Make the check catch it next time:** a commit whose two "fixed" notes name two different error reports should count as two fixes,
  or release-notes.py should fail it until each report has its own Reported-via (whichever fits the script better; say which in the
  report).

### 3. The Mac tester's reports are said to stop at nightly 247

- **Where:**
  - docs/PLATFORM-SUPPORT.md line 27, published in the README (line 196) and on the download page: "Since then the second tester has
    used it steadily, sending reports from nightlies 236 to 247."
  - website/build.py line 956, the download page's Apple silicon card: "Run on two real Macs. Two testers, nightlies 93 and 190, and
    reports from nightlies 236 to 247".
  - README.md line 117, Before you install: "Run on two real Macs, by two testers, the second steadily through nightly 247".
- **What is true:** reports from a Mac have kept coming since 247: suggestion 63 on nightly 250 (docs/notes/suggestions.md line 38),
  error reports 65 and 66 on nightly 252 (error-reports.md lines 14 and 25), and suggestion 67 on nightly 252 (suggestions.md line 17).
- **What it should say:** the range brought up to date, in words that do not go stale with each build, for example "and reports from
  every few builds since nightly 236" or "reports since nightly 236, the newest on nightly 252", generated if possible. Code knows whether
  these came from the same tester; if not, say "Mac testers" instead.

### 4. PHONE-PARITY.md misses the last two Compare loads and pooling changes

- **Where:** docs/PHONE-PARITY.md line 47 (`compare`) and line 75 (`pool-set`). The download page and README point to this file as the
  list of what the phone does.
- **What it says:** the compare row ends at suggestion 63 (nightly 251); the pool-set row ends at report 57 and Delete this session.
- **What is true:** entry 521 (suggestion 67, nightly 254) letters the loads in the order ticked on the phone too
  (`Entry521PhoneTickOrderTests`), and Pool the chosen takes its sheets in that order; error report 66 (nightly 253) pools two different
  pictures of one set sheet as separate sheets in the shared planner (`ChosenPools.Plan`, computer and phone).
- **What it should say:** one clause on each row: "suggestion 67: the loads lettered in the order ticked (nightly 254)" on compare, and
  "error report 66: two pictures of one sheet of a set pool as separate sheets (nightly 253); entry 521: in the order ticked" on
  pool-set.

## 2026-12-03, entry 521: suggestion 67 approved, Compare loads letters the loads in the order they were ticked

**Status: actioned 2026-12-03. Every section done; nothing waits.** 1: the ticks are a list in the order ticked on both screens (`SessionPools.Tick`; unticked and ticked again goes to the end), `SessionPools.Chosen` returns them so, and the letters, colors, chart, table, range charts and export follow; one line on Compare loads (`SessionPools.TickOrderWords`) on both screens, and the phone's choosing page asks for them in that order. No comparison is saved or shared except its export, which follows the order. 2: Pool the chosen now takes its sheets in the order ticked on both screens, so "in the order ticked" is true; a mixed pool saves its sheets in that order. 3: `Entry521TickOrderTests` (computer) and `Entry521PhoneTickOrderTests` (phone): C, A, B ticked are lettered so on screen and in the export, a load reticked goes to the end, and a saved pool lists its sheets as ticked; `ChosenPoolsTests.TickedRowsKeepTheOrderTheyWereTickedIn`. 4: the user guide and the Features sentence say it; suggestion 67 answered; replies 67-2 and 67-3.

From the planning session. Alan's answer to suggestion 67 (choose the order of the loads on Compare loads), 2026-12-03 04:19 Denver:
"Yes on the suggestion". He was given Code's recommendation from docs/notes/suggestions.md and said yes to it as written: the order
ticked, on both screens, with one line on Compare loads saying so, and Pool the chosen made to mean what it says. Dragging to reorder
is not part of this entry; it comes back only if Alan asks after using this.

### 1. Compare loads follows the order the loads were ticked

- On the computer and on the phone, the ticked sessions are kept as a list in the order they were ticked, not as a set
  (`sessionChosen` on the computer and its phone counterpart). Unticking removes a session from the list; ticking it again puts it at
  the end.
- `SessionPools.Chosen` returns the sessions in that order, and the letters (A, B, C, D), the colors, "Where each center sits", the
  table of centers and shifts, the range charts, the shots table and the export all follow it.
- One short line on Compare loads, on both screens, says the loads are lettered in the order they were ticked, so somebody who wants a
  ladder in charge order knows to tick it in that order.
- If a comparison is saved or shared anywhere, its order is kept with it. If the existing structure makes that a design question,
  record it in docs/QUESTIONS-FOR-PLANNING.md, build the rest, and carry on.

### 2. Pool the chosen means what it says

suggestions.md found that Pool the chosen says its sheets are pooled "in the order ticked" (`PoolRefusal.Mixed`, and the new
`PoolRefusal.SameSheetTwice` from error report 66) but takes them in the list's order. Make it take the tick order through the same
ordered list. If the order cannot change any pooled figure, the words must still be true: either the sheets are taken in the order
ticked, or the message stops saying so. Say in the report which it was.

### 3. Tests

Computer and phone: ticking three loads in the order C, A, B letters them C as A, A as B, B as C on screen and in the export; unticking
and reticking moves a load to the end; Pool the chosen takes its sheets in the order ticked (or its message no longer claims it).

### 4. Words and replies

- The user guide's Compare loads paragraph, and the Features page and tour if they describe how loads are lettered.
- The commit carries a Release-note naming suggestion 67 with its Reported-via trailer (the entry 520 check).
- Mark suggestion 67 answered in suggestions.md with Alan's yes and today's date.
- Reply on the suggestion's Discord thread now that it was approved and is being built, and a `post-after` reply for the nightly that
  carries it.

## 2026-12-01, entry 520: consistency audit

**Status: actioned 2026-12-03. Sections 1 to 3 done; 4 (optional) not done, its reason below.** 1: attributions for nightlies 245, 249 and 251 in docs/release-note-corrections.json, so the running total reads 9 changes people suggested (README regenerated; the releases page follows at the next site build), and release-notes.py now fails a new note naming "(Suggestion N)" with no Reported-via trailer unless the corrections mark it "reported": "none". 2: nightly 252 is published, and the corrections file changes only notes still to be published, so its "(Report 64)" stays; release-notes.py now refuses "(Report N)" in a new note. 3: TESTING-GUIDE.md's macOS item says the Mac copy is not in the Mac App Store yet and the download page says where its review stands; its PDF regenerated. 4: not done: the phone's screenshot scenario has no step that gives a sheet a load or seeds sessions of two loads, so reaching Compare loads needs new test plumbing, and the entry says to skip it then; the tour stays honest as it stands.

From the planning session's scheduled consistency audit (entry 267 section 2b). Read only: README.md, docs/notes/external-status.md,
docs/RELEASE-NOTES.md, STATE.md, for-alan.md, PLATFORM-SUPPORT.md, PHONE-PARITY.md, ANDROID.md, MAC-APP-STORE.md, USER-GUIDE.md,
TESTING-GUIDE.md and website/features.json from GitHub's main (raw.githubusercontent.com); the live grouplab.org pages (home,
/download/, /features/, /tour/, /shoot-a-target/, /guides/, /releases/, /support/); docs/notes/suggestions.md, website/build.py,
scripts/release-notes.py and the commits since entry 519 from the local clone. Four findings; the first matters, the other three are
small. Nothing here needs Alan.

Not checked this time: the open GitHub issue labelled `consistency` (this run had no GitHub API access), so some of these may already be
on it. The local clone at C:\Dev\grouplab was at 169c5e22 when read; main has newer status and screenshot commits, so main was read
for the files above.

Checked and in agreement, so not findings: entry 519's five fixes are all live (the Mac App Store card names 1.0.248 in review, the dark
sheet on Shoot a target step 5 and in TESTING-GUIDE, "Two or more loads" on the home page, PHONE-PARITY rows); the README, download
page, releases page and Features all name nightly 252; the Microsoft Store (1.0.252), App Store (1.0.252) and Play (closed test, public
listing after 12 testers and 14 days) wording matches external-status.md; every features anchor the README and home page link to exists;
no page says a lawyer is reviewing anything; "What GroupLab is not" is gone; Justin appears by first name only.

### 1. Suggestions 61, 62 and 63 are not counted as changes people suggested

- **Where:** https://grouplab.org/releases/ and docs/RELEASE-NOTES.md, builds 1.0.0-nightly.245 (line 116), 249 (line 58) and 251
  (line 30); the running total "Since nightly 206: 17 fixes from 24 error reports and 6 changes people suggested." at the top of the
  releases page ("What your reports and targets changed") and in README.md (the line after the whats-new block, about line 181).
- **What it says:** builds 245, 249 and 251 each carry a note ending "(Suggestion 61)", "(Suggestion 62)" and "(Suggestion 63)", but none
  of them has a "From your reports and targets in this build:" line, and the total says 6 changes people suggested.
- **What is true:** all three were asked in the Discord feature-requests forum: docs/notes/suggestions.md, "Issue 63, 2026-11-28"
  ("Asked (feature-requests forum, nightly 250 on a Mac, following on from issue 62)"), "Issue 62, 2026-11-26" and "Issue 61,
  2026-11-24", each with its Discord reply (61, 62-1, 63-1 and 63-2). Nightly 246, a Discord suggestion too, does say "1 change suggested
  in a Discord post."
- **Why:** the commits that built them, f22bf20f (61), ab13fd1d (62) and b56f84e4 (63), have no `Reported-via: Discord` trailer.
  scripts/release-notes.py line 559 asks for one only when a commit closes a crash or error report (`CLOSES_REPORT`, line 327), so a
  suggestion with no trailer passes silently.
- **What it should say:** count the three the way entry 476 finding 2 did for missed reports: an `attributions` record for each of
  f22bf20f, ab13fd1d and b56f84e4 in docs/release-note-corrections.json ("Discord", one change suggested), so the running total on the
  site and in the README becomes 9 changes people suggested (check the figure the script then gives), and the next build's notes carry
  the Correction line. Then make the check catch it next time: a commit whose Release-note names "(Suggestion N)" and has no
  Reported-via trailer should fail the same way an error report does, unless release-note-corrections.json marks it "reported": "none".

### 2. Nightly 252's note says "(Report 64)" where every other build says "(Error report N)"

- **Where:** docs/RELEASE-NOTES.md line 21, https://grouplab.org/releases/ (build 252), README.md whats-new (nightly 252).
- **What it says:** "... instead of running into an error. (Report 64) (found from an automatic error report)."
- **What the others say:** 19 notes use "(Error report N)", for example nightly 250's "(Error report 60) (found from a Discord post)".
  Only two use "(Report N)": nightly 252 and line 283.
- **What it should say:** "(Error report 64)". The trailer of 169c5e22 cannot be rewritten, so either a release-note-corrections.json
  entry, or leave the published note and add the label to the check so the wording stays one way from here (release-notes.py could
  refuse "(Report N)" in a new note).

### 3. Trying GroupLab's "What is not done yet" does not mention the Mac App Store

- **Where:** docs/TESTING-GUIDE.md, "What is not done yet" (lines 85 to 95), published as Trying GroupLab on /guides/ and as
  testing-guide.pdf.
- **What it says:** the iPhone and iPad item (line 92) and the Linux and macOS item (line 95) say nothing about the Mac App Store.
- **What is true and said elsewhere:** README.md line 361, "What is not finished yet", names "the Mac copy in the Mac App Store (not
  there yet; version 1.0.248 is waiting for Apple's review)", and the download page's card says the same (external-status.md: "App Store,
  Mac: version 1.0.248 (build 248) is waiting for review").
- **What it should say:** one clause on the macOS item, for example "The Mac copy is not in the Mac App Store yet; it goes there once
  Apple approves it, and the download page says where its review stands." Keep it general, so it does not go stale with each review, and
  regenerate TESTING-GUIDE.pdf.

### 4. Optional: the tour's phone pictures still have no Compare loads

- **Where:** https://grouplab.org/tour/, Mobile, "Compare loads" (also "Showing the work" and "Ballistics"), each marked "On the phone;
  not yet pictured there"; docs/figures/screens/phone/ has no compare, ballistics or show-the-work shot (scripts/android-screens.sh).
- **Why it matters now:** Compare loads on the phone changed in three of the last eight builds (export in 245, centers from the aim in
  249, Where each center sits lettered A, B, C in 251), and the README and Features describe it on the phone, but a phone user sees only
  the desktop picture.
- **What to do:** add Compare loads (two loads, from the generated sample sessions) to the emulator's screenshot run, and Ballistics if it
  is cheap, then drop "not yet pictured there" for each one pictured. Only material nobody owns, as SOURCES.md requires. Skip it if the
  emulator run cannot reach the page without new test plumbing; the page is honest as it stands.

## 2026-11-28, entry 519: consistency audit

**Status: actioned 2026-11-30. Every section done; nothing waits.** 1: the download page's Mac App Store card is generated from external-status.md (`mac_store_card`), and says 1.0.248 is waiting for review; README names the Mac App Store's state. 2: MAC-APP-STORE.md opens with 240 turned down, 247 withdrawn, 248 in review. 3: the dark sheet on Shoot a target, TESTING-GUIDE.md and the volunteer pack (its nine donor PDFs and TESTING-GUIDE.pdf regenerated). 4: the LOADS card says two or more loads, its backing moved. 5: PHONE-PARITY.md's `compare`, `other-targets` and `problem-dialog` rows. The `tmp_obj_*` files are left for `git gc`.

From the planning session's scheduled consistency audit (entry 267 section 2b). Read only: README.md and
docs/notes/external-status.md from GitHub's main (raw.githubusercontent.com), the live grouplab.org pages (home, /download/,
/features/, /tour/, /shoot-a-target/, /guides/, /releases/, /support/), website/features.json, docs/RELEASE-NOTES.md (nightlies 243
to 251), STATE.md, for-alan.md, PLATFORM-SUPPORT.md, PHONE-PARITY.md, ANDROID.md, MAC-APP-STORE.md, USER-GUIDE.md, TESTING-GUIDE.md
and the commits since entry 516. Five findings. Nothing here needs Alan.

Not checked this time: the open GitHub issue labelled `consistency` (this run had no GitHub API access), so some of these may
already be on it. The local clone at C:\Dev\grouplab was behind origin/main when read (local HEAD 776e4e4f; main's
external-status.md already says the Microsoft Store carries 1.0.251, and the live download page agrees, so that is not a finding).
A `git fetch --dry-run` from the planning session's shell left four `tmp_obj_*` files under `.git/objects` (it cannot delete
them); they are harmless and `git gc` prunes them.

### 1. The download page's Mac App Store card says the newest build is in review

- **Where:** https://grouplab.org/download/, Mac, "Not in the Mac App Store yet"; source `website/build.py` line 942.
- **What it says:** "Apple turned down the first version, sent on 23 November 2026, and the newest build has gone in its place,
  released automatically once Apple approves it."
- **What is true:** the newest build is 251, but the version in App Review is 1.0.248 (build 248), submitted 2026-11-26 at 23:17 UTC,
  after Mac 1.0.247 was withdrawn because it closed on launch in the sandbox (request 122). Builds after 248 wait until that review
  ends.
- **Evidence:** docs/notes/external-status.md on main, "The App Store version, 2026-11-28 14:13 UTC": "App Store, Mac: version
  1.0.248 (build 248) is waiting for review; build 251 waits until the review ends." STATE.md, In flight, request 122.
- **What it should say:** for example, "Apple turned down the first version, sent on 23 November 2026, because it closed as soon as
  it opened. Version 1.0.248, which fixes that, is waiting for Apple's review, and is released automatically once Apple approves it;
  later builds follow it one review at a time." Better: generate the version from external-status.md, the way `app_store_words()`
  does for the iPhone panel, so the card follows each Mac review by itself.
- **Also, optional:** README.md line 360, "What is not finished yet", names the newest iOS builds on the App Store but not the Mac
  App Store, which the download page does name. One clause there would make the two agree.

### 2. docs/MAC-APP-STORE.md opens with the state of 23 November

- **Where:** docs/MAC-APP-STORE.md line 4.
- **What it says:** "Its first version, 1.0 (build 240), went to App Review at 11:59 UTC on 2026-11-23 and is not approved yet. The
  README, the site and the guides say nothing about it until it is released."
- **What is true:** build 240 was turned down on 25 November for crashing on launch (the same file, line 102, says so); 1.0.247 was
  withdrawn on 26 November (request 122); 1.0.248, the one-file store copy, has been in App Review since 2026-11-26 23:17 UTC. The
  site does say something: the download page has the "Not in the Mac App Store yet" card (finding 1).
- **What it should say:** the current state in one or two lines (240 turned down, 247 withdrawn, 248 in review), and that the
  download page says the Mac copy is not in the Mac App Store yet.

### 3. Only the user guide gives report 60's scanning advice

- **Where:** https://grouplab.org/shoot-a-target/ step 5 (source `website/build.py` line 1120): "A 600 dpi flatbed scan too, if you
  have one." docs/TESTING-GUIDE.md line 82 (Trying GroupLab): "or scan it flat at 600 dpi."
- **What the user guide says since df1c5901 (report 60, nightly 250):** docs/USER-GUIDE.md line 204, "Lay a sheet of dark paper or
  card behind the target on the glass before you scan it", because over a white backer a hole is as white as the paper round it.
- **What they should say:** the same advice in one short clause where a scan is asked for, for example "A 600 dpi flatbed scan too,
  if you have one, with a sheet of dark paper behind the target on the glass." If the donor scans should instead come as they are for
  the research corpus, say that on the page and leave Trying GroupLab with the dark sheet. Check the donor pack's own instruction
  pages too, in case they mention scanning, and regenerate TESTING-GUIDE.pdf if its text changes.

### 4. The home page's LOADS card still says two loads

- **Where:** https://grouplab.org/, card LOADS 03, "Compare loads honestly"; source `website/build.py` line 1959.
- **What it says:** "Two loads side by side, and a plain answer when the data cannot yet tell them apart."
- **What is true:** Compare loads takes two or more loads, lettered A, B, C since nightly 251 (suggestion 63).
- **Evidence:** README.md line 66, "Two or more groups side by side"; the tour, Compare loads, "Two or more sessions side by side";
  docs/USER-GUIDE.md line 778, "the sessions of two or more loads side by side"; the Features sentence for `compare`.
- **What it should say:** "Two or more loads side by side, and a plain answer when the data cannot yet tell them apart." Update the
  card's backing in docs/CLAIMS.md (line 4856) with it.

### 5. PHONE-PARITY.md does not record the newest phone work

- **Where:** docs/PHONE-PARITY.md line 47 (`compare`) and lines 33 and 35 (`other-targets`, `problem-dialog`).
- **What is missing:** the `compare` row ends at suggestion 61; suggestions 62 (how far each center sits from the aim, with ranges,
  on the phone and the export) and 63 (Where each center sits, lettered loads, on the phone) are not listed. The `other-targets` and
  `problem-dialog` rows do not list entries 517 and 518 (on the phone, Which target is this? fills the screen, Back comes back to it,
  its first choice shows its title, and it says when the picture still has no scale).
- **What it should say:** one clause each, as the rows already do for earlier entries.

