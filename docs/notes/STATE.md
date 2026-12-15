# Where this project is, right now

**Rewritten at the end of every entry, never appended to. Under 120 lines, and a test holds it there.**

NOTES-FROM-PLANNING.md entries 160 and 180. Both sessions read this file first, instead of searching
`NOTES-FROM-PLANNING.md` and `PHASE1-RESULTS.md`. Alan does not read the Claude Code panel: what is in it for
him is mirrored in `docs/notes/panel.md` (local, not committed), and what needs him is in
`docs/notes/for-alan.md`, which starts with the count of open requests.

If something here disagrees with the logs, the logs are right and this file is out of date. Say so.

**Last rewritten:** 2026-12-15, after question 121's answer.

---

## In flight

- **Request 126, the App Store**: Apple approved iPhone and iPad 1.0.261 as a bug fix; on the App Store since 14 December. iPhone
  1.0.272 is waiting for review (build 273 waits behind it); Mac 1.0.263 is still waiting for review (in since 12 December). Never
  cancel or withdraw a submission. On 12 December Alan removed China mainland (174 countries or regions now) and answered the new age
  rating questions (`docs/store/LISTING.md`, RESTORE.md).
- **LLVM on for the iPhone and iPad** (question 120 (b), `GroupLabAppleLlvm`; RESTORE.md has the undo).
- **Google declined Play production on 2026-12-04** (applied 3 December): "more testing required", 14 more days of closed testing with
  real testers. Request 125: reapply no earlier than **2026-12-18** with 12 or more testers opted in throughout; answers drafted there;
  Alan posted request 118's Discord message on 5 December (118 closed). Add each Android-relevant fix to 125's last list as it ships.
  The opted-in count is only in Play Console. Site, README, ANDROID.md say Google asked for more testing; change them the day it approves.
- **Alan's queue of 2026-12-13** is in nightly 272 (grid scale `GridScale`, report 60's set sheets, `app.shown` and the iPhone
  launch check, the faster marker search); reply 60-6 posts after it.
- **Entry 528 and issue 84** (2026-12-14): the audit's six findings fixed; Fudd buster mode's two sentences (request 128, approved)
  built on both screens, in the next nightly. **87**: DESIGN NEEDED for the caliber question's backdrop. **85**: no photo.
- **Alan's queue of 2026-12-14**, every item done, in the next nightly: 1 reports 86 and 88 (`PlainPrint`, 147 phantoms gone over the
  bench, no hole lost); 2 the torn .338 holes measured and left (a looser rescue invents as many as it finds); 3 question 121's Mat
  reads by `MatMemory`; 4 an enlarged cut-out kept within 8,000 px (431 pictures identified identically, one photo 418 s to 105);
  5 `ios/same-compiled.sh`, and the launch check proven on 1.0.258's fault (ios-app 49421296858).
- **Question 121 (b), 2026-12-14**: iPhone and iPad builds from 275 compile GroupLab's own code ahead of time (`GroupLabCompileAll`)
  and `scripts/app-store.py` keeps them from App Review (`docs/store/apple/compile-all.json`) until Alan tries one (request 129) and
  says "build N is fine", which sets `tried`; until then 274 is the newest iPhone build that can reach App Review.

## The next three

**What is left of the plan** (entry 318 section 5, one line each, with what blocks it):
- **Detection, angled photos**: done (entry 324). **Holes on any target**: Experimental, measured; harder cases wait on request 58.
- **Detection on blank paper with no definition** (Phase 4): needs a photo of plain paper with real holes at a known scale (54, 58).
- **Chronograph files** (Phase 5): every one of Alan's Xero exports reads, and a timed string proposes its pairing (entry 342);
  checking a proposal needs a sheet shot with its string.
- **Velocity regression** (Phase 5): on both screens, with a session's own conditions (entry 416); the phone's picture waits on 50.
- **Synchronization** (Phase 7): built on every platform (entries 461 to 472), tested on a simulated cloud with three devices; a real
  cloud client over weeks needs Alan's two devices (PROOF-CHECKLIST.md, line 4 of entry 472's list).
- **iOS** (Phase 8): on the App Store (entry 513), one review at a time; device checks need a sitting (50), GroupLab Dev request 61.
- **Performance** (Phase 9): the photo's marker search once, cut-outs side by side (2026-12-13); cut-outs within 8,000 px (2026-12-14);
  each place's reads are OpenCV's fixed work (question 106 (b)).
- **Proof of the 31 "built, not proven" features**: docs/PROOF-CHECKLIST.md, one checklist of material; question 79 on five met.
- **Stores**: Microsoft follows the nightlies (entry 369); Play's closed test is open (entry 490); Test Lab waits on request 62.
- **Deferred on purpose**: the designer's canvas and automatic detection on a bought target; nine are recognized by fingerprint.
- **A numbered release** (made by release.yml from a tag): only when Alan asks, after the eight checks in `docs/RELEASE-PLAN.md`.

1. The torn .338 holes over a white backer (report 60): a sign of the backer showing through, measured on the 39 ragged marks listed.
2. Apple's reviews of iPhone 1.0.272 and Mac 1.0.263 (126), then Play production on or after 18 December (125).
3. Request 83, the M834 printing from the computer; request 50's sitting, when Alan has it.

## Blocked, and on what

- **The App Store**: iPhone 1.0.261 is live; 1.0.272 and Mac 1.0.263 are in review, one at a time on each platform. Mac
  TestFlight build 263 is approved for Mac testers, so request 111 is possible now.
- **Google Play production**: declined 2026-12-04; 14 more days of engaged testers, then Alan reapplies, no earlier than 2026-12-18 (125).
- **The iPhone Duo's inner screen** waits on Xcode 27.2; **the M220 labels** (entry 380) on request 77's photos.
- **The iOS GroupLab Dev upload**: request 61 (its App ID, profiles and record).
- **The phones**: not reachable over adb since 2026-09-30 (requests 9 and 16).

Open requests in `docs/notes/for-alan.md`: **30**, and a DESIGN NEEDED line for report 87; waiting on him: 129 (iPhone build 275 or later from TestFlight on a device), 127 (a HEIC photo on Windows), 126 (only if Apple writes again), 125 (Play: keep 12+ testers, reapply on or after 18 December), 111 (the Mac TestFlight build on a real Mac), 105 (a screen reader sitting, later), 83, 70, 72, 74 to 77, 104 (104 the point blank card on the M220; 86 aim points through the other optics, for later; 83 the M834 from the computer; 77 M220 labels; 76 scale markers on real paper; 75 two reference files and a tape measure; 74 a kitchen table photo; 70 Fenix's report package; 67 TestFlight team distribution off; 59 TestFlight groups; 62 Firebase Test Lab; 56 printer scale; 50 the device sitting,
now with a look at the velocity card; 54, 57, 58 at the range; 46 backups on 4 October; 61 GroupLab Dev's Apple
steps; then 33, 9, 16 and 20).

## Open questions

Two, in `docs/QUESTIONS-FOR-PLANNING.md` (121 answered (b), 2026-12-14; 120 answered (b); 118 answered (a); 119 withdrawn):
- **67** the printer check page as grid style 4 (with Alan); **51** which hole center to report, waits on request 9

## Builds and the site

- **Last nightly:** 1.0.0-nightly.275 (2026-12-15, the first iPhone build compiled ahead of time, on TestFlight and held from App
  Review, question 121); 273 and 274 carried the 14 December queue; reply 60-6 posts after 272; the stores follow by their workflows.
- **The site** follows main by itself (website.yml), and now also after the Store's version and either screenshot job (entry 476).

## The inbox

`docs/notes/inbox/` holds the entries below. A test reads this line and the directory and fails when
they differ.

**Holds:** none

Inbox files are never committed, so CI sees an empty inbox and this line says none. Waiting locally: none. Schema version 7.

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
