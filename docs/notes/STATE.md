# Where this project is, right now

**Rewritten at the end of every entry, never appended to. Under 120 lines, and a test holds it there.**

NOTES-FROM-PLANNING.md entries 160 and 180. Both sessions read this file first, instead of searching
`NOTES-FROM-PLANNING.md` and `PHASE1-RESULTS.md`. Alan does not read the Claude Code panel: what is in it for
him is mirrored in `docs/notes/panel.md` (local, not committed), and what needs him is in
`docs/notes/for-alan.md`, which starts with the count of open requests.
If something here disagrees with the logs, the logs are right and this file is out of date. Say so.

**Last rewritten:** 2026-12-28, after entry 536.

---

## In flight

- **Both App Store copies are live**: iPhone and iPad 1.0.285; the Mac's 1.0.283 waits for review (`external-status.md`). Never cancel
  or withdraw a submission. 174 countries or regions, China mainland left out (`docs/store/LISTING.md`, RESTORE.md).
- **Question 121 (b)**: iPhone and iPad builds from 275 compile GroupLab's own code ahead of time (`GroupLabCompileAll`), and
  build 278 passed on Alan's iPad mini on 2026-12-24 (request 129 closed), so `tried` is 278 in `docs/store/apple/compile-all.json` and
  they go to App Review again. The cable tool needs Apple's old driver; Windows Update brings the wrong one back; Alan's standing yes (driver: A) is to take it off again (RESTORE.md).
- **LLVM on for the iPhone and iPad** (question 120 (b), `GroupLabAppleLlvm`; RESTORE.md has the undo).
- **GroupLab is public on Google Play since 2026-12-26**, nightly 281 (requests 125, 131 and 132), and the site, README and guides say so.
  Each nightly goes to production with the testing tracks in one submission (`scripts/play-upload.py`). `play-launch.yml`
  put the launch words in by itself on 2026-12-26 (entry 532).
- **Alan's weekend targets (2026-12-20)**, in nightly 276: a torn hole is found by its solid dark middle, a long mark on a photo is refused
  (`RenderDifferenceHoleDetector.SolidCore.cs`), and a long chain of moved shots is refused (`ShotAssignment.RefuseChain`, question 122).
- **Reports 92 and 98, closed** (the learning loop): the baseline that counts is the server's, last moved 2026-12-24; the next loop is the proof.
- **Built 2026-12-23, in nightly 277:** public issues 3, 4, 5 and 2 (points 4 and 5), Capture and Result as tabs (90, 91), and report 93 (across and
  up exchanged on a turned, hand-marked photo). The four public replies are posted; look there for answers (issue 2 asks which build).
  Question 123 (b), a rectangle's figures turn with the photo, and report 94, a zeroing grid's words counted as holes, are in nightly 278. **95 and 96**: two loads on one sheet, in 279. **85**: no photo, cause not found.
- **Entry 532**, in nightly 281: the picture check, first log lines, sighters and one bull by hand. **Entry 535** (Alan's picks): the card under Fix holes, and sighters gray and hand-marked bulls blue on every picture. **Entry 534**: a scan's marks judged sooner, an article, the audit. Both in nightly 285. **Owed:**
  the iPad's own `read.capture` time, and Test Lab's `read.holes` marks time on a build with entry 534, in PERFORMANCE.md.
- **Report 100** (2026-12-26): "Some bulls took two or more" went back by itself, phone and computer; fixed, in nightly 282,
  whose notes also carry entry 533's correction. Its Discord thread (101) led to **request 133, yes to both, built**: a tapped bull keeps every hole
  nearest it (question 124 (a)), and a line under Fix holes opens How you shot this sheet. In nightly 284; the reply is posted and 101 closed.
- **Report 99** (2026-12-25, open): Android 281 closed on the printer check, cause not known. Alan's yes to both, built: Android's own exit reason
  is read at the next start (`RunEnd`); entry 534 could not make it happen (`scripts/android-printer-check.sh`); look for `app.ended` in the next log.
- **Report 97** (2026-12-24): Export all my data failed on every trimmed Android build; fixed in nightly 280, with
  entry 531's screen reader fixes and the sample check. The emulator's walk now exports.

## The next three

**What is left of the plan** (entry 318 section 5, one line each, with what blocks it):
- **Detection, angled photos**: done (entry 324). **Holes on any target**: Experimental, measured; harder cases wait on request 58.
- **Detection on blank paper with no definition** (Phase 4): needs a photo of plain paper with real holes at a known scale (54, 58).
- **Chronograph files** (Phase 5): every one of Alan's Xero exports reads, and a timed string proposes its pairing (entry 342);
  checking a proposal needs a sheet shot with its string.
- **Velocity regression** (Phase 5): on both screens, with a session's own conditions (entry 416); the phone's picture waits on 50.
- **Synchronization** (Phase 7): built on every platform (entries 461 to 472), tested on a simulated cloud with three devices; a real
  cloud client over weeks needs Alan's two devices (PROOF-CHECKLIST.md, line 4 of entry 472's list).
- **iOS** (Phase 8): on the App Store (entry 513), one review at a time; device checks need a sitting (50), GroupLab Dev request 61 (yes).
- **Performance** (Phase 9): the photo's marker search once, cut-outs side by side (2026-12-13); cut-outs within 8,000 px (2026-12-14);
  each place's reads are OpenCV's fixed work (question 106 (b)); the hole stage on a photo (2026-12-23), to be read off a phone's log next.
- **Proof of the 31 "built, not proven" features**: docs/PROOF-CHECKLIST.md, one checklist of material; question 79 on five met.
- **Stores**: Microsoft follows the nightlies (entry 369); Play's closed test is open (entry 490); Test Lab checks each day's build on three real phones and one virtual (62, closed).
- **Deferred on purpose**: the designer's canvas and automatic detection on a bought target; nine are recognized by fingerprint.
- **A numbered release** (made by release.yml from a tag): only when Alan asks, after the eight checks in `docs/RELEASE-PLAN.md`.

1. **Issue 11: on the Android emulator the "Sighter" tag has no word and two of three are missing** (`LookInk.Tags`; right headless). Prove it there, then fix; that commit also carries entry 536's Correction line for nightly 284.
2. Request 61, GroupLab Dev on the iPad (yes, 2026-12-24), when the iPad is on the cable. Report 60's pale .338 holes need more such photos.
3. Request 83, the M834 printing from the computer; request 50's sitting, when Alan has it.

## Blocked, and on what

- **The iPhone Duo's inner screen** waits on Xcode 27.2; **the M220 labels** (entry 380) on request 77's photos.
- **The phones**: not reachable over adb since 2026-09-30; one pairing each (request 33).

Open requests in `docs/notes/for-alan.md`: **18**, sorted by what each needs under "Entry 531: which requests no longer need you".
**Before any device or platform request, Code does it itself** (entry 531; CLAUDE.md has the tools); a request is only for a secret, a
physical object, a decision or another person, and Windows settings, the cloud account and the server are asked first with the undo.

## Open questions

Two, in `docs/QUESTIONS-FOR-PLANNING.md` (124 answered (a), 2026-12-26; 123 answered (b) and 122 answered by Alan, 2026-12-23; 121 answered (b), 2026-12-14; 120 answered (b); 118 answered (a); 119 withdrawn):
- **67** the printer check page as grid style 4 (with Alan); **51** which hole center to report, waits on request 9

## Builds and the site

- **Last nightly:** 1.0.0-nightly.285 (2026-12-27), entries 534 and 535; none since: only notes and pictures. The stores follow by their workflows. GitHub had few
  Mac runners: a Mac job cancelled with no steps is that, and is rerun (the gate on 71338837 stays red for it; a7ed7146, the same code, passed).
- **The site** follows main by itself (website.yml), and after the Store's version, a changed App Store or Mac App Store line (entry 530) and
  either screenshot job (entry 476).

## The inbox

`docs/notes/inbox/` holds the entries below. A test reads this line and the directory and fails when
they differ.

**Holds:** none

Inbox files are never committed, so CI sees an empty inbox and this line says none. Waiting locally: none. Schema version 8.

## Things that would surprise somebody who was not here yesterday

- **Android is compiled with LLVM** (`EnableLLVM` in GroupLab.Android.csproj, Release only); `android-emulator.yml`'s `no_llvm` builds
  without, for comparing. The phone's log has `read.holes` (the hole finder's nine steps, cores, `jit`) and a `result=` fingerprint on
  `phone.detect` (`ReadFingerprint`); the same fingerprint on the same picture means the same result to the bit.
- **A session's name is its sheet label** (entry 511): the stored sheet name keeps "target, name" for older builds; lists show
  `SessionNames.Titled` ("name, target") and `SessionSummary.Label` comes from the marking by `json_extract`. No schema change.
- **Code's Discord replies are files** (entry 511): `discord-replies/<issue>-<n>.md` in the crash-reports repo, header `issue:`,
  `thread:`, `written:`, optional `post-after: nightly N`, then the words, plain, ending "This is an AI generated response." (entry 515; nothing else names Alan);
  `reply_problems` in the worker refuses anything else. `discord-replies/PAUSED` stops posting. Drafts no longer go in for-alan.md.
  Entry 512: every new message labels its issue `new-reply` (Alan's `alan-replied`); Code removes both once it has answered.
- **The iPhone's launch screen is generated** (entry 508): edit `scripts/ios-launch.py`, never the storyboard; ibtool refuses runtime
  attributes in a launch screen, so rounded corners there are stretchable images. It follows the system's light or dark appearance.
- **GroupLab installs on iOS 18 to 25 without support** (entry 505): a new screen comes before the first run's questions there, and a
  scripted run accepts it (`Scenario.AnswerFirstRun`). Reports from below 26 are headed "unsupported iOS" in error-reports.md.
- **A pooled set changed on two devices waits like a session** (entries 498, 504): the banner counts it, its row is tagged, and it opens
  concept A, each sheet tagged; a sheet not here yet is never counted. A pool reaching a device before its sheets asks nothing.
- **A phone page's way back is `Screens.BackButton`** (entry 470), never guessed from words, or `Screens.LeavesPage` for a Done,
  Cancel, Skip or "Another target" that is the page's way out (entry 472); `Entry472BackTests` fails on a new page Back was never pressed on.
- **A Features sentence changed since the newest nightly fails the site build** (entry 421) unless one of its note phrases is still to
  come, or it carries `"reworded"` naming that nightly; a widened feature reads "Since nightly.N, changed in nightly.M".
- **`docs/notes/external-status.md`** holds TestFlight's, the App Store version's and the Store's state, written by their workflows when it
  changes; read it at the start of a run (entries 335, 336 and 491).
- **Any push to main cancels the running build and nightly**, and a push headed `[notes] ` then builds nothing, so the last commit of a
  push that should make a nightly must not be one.
- **A failing site check holds back only its pages** (entry 387): whole-site checks still stop it; held pages keep grouplab.org's copy and
  are listed in website.yml's summary and the weekly consistency issue; each gets one line in for-alan.md when it appears.
