# Where this project is, right now

**Rewritten at the end of every entry, never appended to. Under 120 lines, and a test holds it there.**

NOTES-FROM-PLANNING.md entries 160 and 180. Both sessions read this file first, instead of searching
`NOTES-FROM-PLANNING.md` and `PHASE1-RESULTS.md`. Alan does not read the Claude Code panel: what is in it for
him is mirrored in `docs/notes/panel.md` (local, not committed), and what needs him is in
`docs/notes/for-alan.md`, which starts with the count of open requests.

If something here disagrees with the logs, the logs are right and this file is out of date. Say so.

**Last rewritten:** 2026-12-11, during Alan's queue of 2026-12-11 (items 1 to 3 pushed; 4 recorded).

---

## In flight

- **Apple turned down iPhone and iPad 1.0.258** (7 December, closes on launch; fixed, `Request126LaunchTests`) **and 1.0.259** (10
  December, Guideline 2.3.10 only: the description named Android and others; no crash). Its bug fix offer was lost when the step put
  261 into the same submission (1.0.261 waits for review; never cancel or withdraw it). app-store.py now sends no other platform and
  stops a platform on any rejection until Alan's `rejection_read`; its line lands in external-status.md for for-alan.md (request 126).
- **LLVM on for the iPhone and iPad** (question 120 (b), `GroupLabAppleLlvm`; RESTORE.md has the undo); see question 121.
- **Google declined Play production on 2026-12-04** (applied 3 December): "more testing required", 14 more days of closed testing with
  real testers. Request 125: reapply no earlier than **2026-12-18** with 12 or more testers opted in throughout; answers drafted there;
  Alan posted request 118's Discord message on 5 December (118 closed). Add each Android-relevant fix to 125's last list as it ships.
  The opted-in count is only in Play Console. Site, README, ANDROID.md say Google asked for more testing; change them the day it approves.
- **Error reports 75 to 78 shipped in nightlies 260 and 261**, replies posted. **Weekly tour audit** (`tour-audit.yml`, Mondays, a
  `tour-audit` issue): the emulator's and simulator's pictures unproven. Nightly 265: the demo's three answers and HEIC (request 127).
- **Suggestion 81 built** (Alan's yes): the phone's open targets have Pool these, Sessions Pool sheets; nightly 266, issue closed.
- **Alan's queue of 2026-12-11** (in order, ahead of nothing but error reports): (1) **done**: the simulator app is built as a device
  builds it (`GroupLabDeviceLike`), and the nightly starts it twice before building for a device (`ios/launch-like-device.sh`,
  `IosLaunchCheckTests`); GroupLab Dev's simulator job flakes about one run in two, either build (a real tap or a sweep step);
  ios-app 48815762841 is the clean run on main; (2) **done**: report 76's leftovers, reply 76-3 after nightly 267; (3) **two changes**: a scan's
  align a sixth sooner and its blobs without a copy, byte-identical (PERFORMANCE.md); more is open; (4) research rows: two added, one waits on question 121.
- **Question 121**: every iPhone assembly runs in Mono's interpreter (`MtouchInterpreter` starts with an implicit "all"); compiling
  the rest (`compile_all`) crashed at OpenCvSharp's `Mat.At<int>` (25 calls in 8 files to replace first); the branch is deleted.
- **ios-app.yml was red from 10 December** (.NET SDK 10.0.405's hot reload library failed codesign); fixed by unsigning it first.

## The next three

**What is left of the plan** (entry 318 section 5, one line each, with what blocks it):
- **Detection, angled photos**: done (entry 324). **Holes on any target**: Experimental, measured; harder cases wait on request 58.
- **Detection on blank paper with no definition** (Phase 4): needs a photo of plain paper with real holes at a known scale (54, 58).
- **Chronograph files** (Phase 5): every one of Alan's Xero exports reads, and a timed string proposes its pairing (entry 342);
  checking a proposal needs a sheet shot with its string.
- **Velocity regression** (Phase 5): on both screens, with a session's own conditions (entry 416); the phone's picture waits on 50.
- **Synchronization** (Phase 7): built on every platform (entries 461 to 472), tested on a simulated cloud with three devices; a real
  cloud client over weeks needs Alan's two devices (PROOF-CHECKLIST.md, line 4 of entry 472's list).
- **iOS** (Phase 8): on the App Store (entry 513), each nightly to App Review; device checks need a sitting (50), GroupLab Dev request 61.
- **Performance** (Phase 9): a scan's align 143 to 118 ms (2026-12-11); a photograph's codes left (question 106 (b)); the scan's load already halved.
- **Proof of the 31 "built, not proven" features**: docs/PROOF-CHECKLIST.md, one checklist of material; question 79 on five met.
- **Stores**: Microsoft follows the nightlies (entry 369); Play's closed test is open (entry 490); Test Lab waits on request 62.
- **Deferred on purpose**: the designer's canvas and automatic detection on a bought target; nine are recognized by fingerprint.
- **A numbered release** (made by release.yml from a tag): only when Alan asks, after the eight checks in `docs/RELEASE-PLAN.md`.

1. Apple's answer on 1.0.261 (request 126), Play production on or after 18 December (125), and Mac 1.0.252.
2. Report 60's .338 fix is in nightly 250 (reply 60-5 follows it); what it still misses is in error-reports.md.
3. Request 83, the M834 printing from the computer; request 50's sitting, when Alan has it.

## Blocked, and on what

- **The Mac App Store**: 1.0.252 in App Review since 5 December; request 111 is possible now with Mac build 259.
- **Google Play production**: declined 2026-12-04; 14 more days of engaged testers, then Alan reapplies, no earlier than 2026-12-18 (125).
- **The iPhone Duo's inner screen** waits on Xcode 27.2; **the M220 labels** (entry 380) on request 77's photos.
- **The iOS GroupLab Dev upload**: request 61 (its App ID, profiles and record).
- **The phones**: not reachable over adb since 2026-09-30 (requests 9 and 16).

Open requests in `docs/notes/for-alan.md`: **29**; waiting on him: 127 (a HEIC photo on Windows), 126 (optional: build 258 and the next on his iPad), 125 (Play: keep 12+ testers, reapply on or after 18 December), 111 (the Mac TestFlight build on a real Mac), 105 (a screen reader sitting, later), 83, 70, 72, 74 to 77, 104 (104 the point blank card on the M220; 86 aim points through the other optics, for later; 83 the M834 from the computer; 77 M220 labels; 76 scale markers on real paper; 75 two reference files and a tape measure; 74 a kitchen table photo; 70 Fenix's report package; 67 TestFlight team distribution off; 59 TestFlight groups; 62 Firebase Test Lab; 56 printer scale; 50 the device sitting,
now with a look at the velocity card; 54, 57, 58 at the range; 46 backups on 4 October; 61 GroupLab Dev's Apple
steps; then 33, 9, 16 and 20).

## Open questions

Three, in `docs/QUESTIONS-FOR-PLANNING.md` (120 answered (b), 2026-11-25; 118 answered (a); 119 withdrawn):
- **121** compile GroupLab's code ahead of time on iPhone (the experiment's figures go there); **67** the printer check page as grid style 4 (with
  Alan); **51** which hole center to report, waits on request 9

## Builds and the site

- **Last nightly:** 1.0.0-nightly.267 (2026-12-11, report 76's leftovers, the iPhone launch check's first night: passed); stores follow.
- **The site** follows main by itself (website.yml), and now also after the Store's version and either screenshot job (entry 476).

## The inbox

`docs/notes/inbox/` holds the entries below. A test reads this line and the directory and fails when
they differ.

**Holds:** none

Inbox files are never committed, so CI sees an empty inbox and this line says none. Waiting locally: none.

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
- **The database is schema version 7** (entry 495 added `pools`, listed by negated id): each upgrade's first open copies the database first.
- **`docs/notes/external-status.md`** holds TestFlight's, the App Store version's and the Store's state, written by their workflows when it
  changes; read it at the start of a run (entries 335, 336 and 491).
- **ssh to the server is allowed, standing** (2026-10-26, announced in panel.md); inbox files go to `C:\Dev\grouplab-trash\<date>\`.
- **Any push to main cancels the running build and nightly**, and a push headed `[notes] ` then builds nothing, so the last commit of a
  push that should make a nightly must not be one.
- **A failing site check holds back only its pages** (entry 387): whole-site checks still stop it; held pages keep grouplab.org's copy and
  are listed in website.yml's summary and the weekly consistency issue; each gets one line in for-alan.md when it appears.
