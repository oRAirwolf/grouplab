# Phase 1 results

**Brief** `docs/PHASE1-BRIEF.md`
**Branch** `phase-1`
**Reproduce** each table with the command named above it

---

## Where the Phase 1 gates stand

Stated plainly, `docs/NOTES-FROM-PLANNING.md` entry 33 section 5, so that "not yet measured" is never read as "passed". The gates are `docs/PHASE1-BRIEF.md` section 2's.

| Gate | Threshold | Status |
|---|---|---|
| Conformance test 43 | 0.001 in worst bull on a synthetic raster | **Met**, and checked on every test run. Must not regress |
| Paper gate | 0.005 in worst bull on the ten printed sheets | **Met.** Ten of ten through the selected model, worst bull 0.00319 in (M1.5) |
| Photograph gate, flat | 0.005 in worst bull on `main_flat1-3` | **Not met.** The flat frames nearly pass: the frame that decoded every marker is inside on every scoring bull, and the failures are named (M1.11) |
| Photograph gate, mounted | 0.005 in worst bull on the seven usable pinned frames | **Not met: 0 of 7**, and an open requirement (M1.11). It cannot be settled until mounted GroupLab sheets are photographed, which is this weekend's paper session |
| Hole detection, point 1 | At least 25 of 27 on `300_nm_hand_load` with zero false positives | **Met,** as a reproduction of the verified survey result rather than a fresh position check (M2.1) |
| Hole detection, point 2 | 99 percent of holes with no false positives on synthetic sheets, matched at 0.15 in | **Not met,** under the amended tolerance too (M2.2) |
| Hole detection, point 3 | Centre accuracy against truth | Reported, not gated |
| Statistics | `docs/STATISTICS.md` section 15.5 | **Met on points 1 and 3 to 6**: 45,476 keys compared with nothing pending ("Entry 28"), coverage 94.73 percent, the Monte Carlo table within tolerance on all 490 cells. **Point 2 is met on the shots and not on the series**, because the two fixtures group shot 242 differently |

**Not a brief gate, and new:** the whole path from image to group now runs as one command and matches synthetic truth ("Entry 33" below).

**Not a brief gate, measured for the first time: the Phase 0 gate record on Linux and macOS**, entry 32 section 3.
- **Windows** reproduces it byte for byte.
- **Linux** reproduces every table, and its records differ only below the precision any table reports.
- **macOS** reproduces the paper and photograph gate tables, and differs in measurements 1 and 2.
- **Linux: explained,** on entry 48 section 2's three terms. **macOS: not yet explained,** and localised to S2 ("Entry 48" below).

---

## What is not done, and why

| section | what | why |
|---|---|---|
| 4.3, 4.4, 4.5 | the server purge, deletion as part of the intake run, and the backup question | all need SSH; the backup question is a read on Alan's list |
| 6.1, second half | deleting the six from the old server | SSH, after the install |
| 6.2 | the redirect | SSH, and only after the new page is live and tested |
| 8.2 | one real test submission through the live page, and one real crash report | the page is not live until the install has run |

## Entry 527: the consistency audit of 2026-12-10 (2026-12-10)

Four small findings from the planning session's audit, all fixed. The App Store was said to follow the nightlies "a day or so behind" in six places; since entry 513's change of 6 December a nightly goes to App Review only when no review is open, so the App Store copy (1.0.257 today, with nightly 261 out) is often several builds behind. The words now say one review at a time, and the old phrase is retired wording. A pooled set's Rename (nightly 260) is now on its Features card, and the guide no longer implies its name shows in its tab or Compare. The guide's phone tour now says what entry 525 changed. Requests 111 and 126 and STATE now say what external-status.md says.

## Request 126 corrected, and Alan's answers to suggestions 73, 74, 79 and 80 (2026-12-10 and 11)

Given directly by Alan on 2026-12-10, not as an inbox entry.

- **Apple and 1.0.259.** `app-store.py --inspect` (testflight run 48696605342) shows 1.0.261 waiting for review and no trace of 259's
  review, whose version now carries build 261. On a first guess that 259 too closed on launch, LLVM was set off (0944f4e2). Alan's
  correction: Apple reviewed 259 on an iPhone 17 Pro Max with no crash and turned it down only under Guideline 2.3.10 for Android and
  other platforms in the description, offering a bug fix approval on a reply, lost when the step put 261 into the same submission.
  LLVM is back on (7aa10bd6, before any nightly built it; 0944f4e2's note dropped in `docs/release-note-corrections.json`).
  `app-store.py` now sends no description, keyword, promotional text or What's New naming another platform (committed Apple-only
  descriptions in `docs/store/apple/`), and stops a platform on any rejection until Alan's word (`rejection_read`), since the API
  cannot see Apple's bug fix offer; 259 read as plain REJECTED. Its self-test holds both.
- **73:** on the phone, Choose a photo and From another app open the picker first; the caliber question follows with the chosen photo
  shown (`CapturePage.ChooseFirst`); Cancel deletes the copy; Take a picture unchanged. `Suggestion73PhoneChooseTests` (4).
- **74:** a HEIC, known by its bytes (`HeicPictures`), becomes a JPEG in memory through ImageIO on a Mac with the GPS block left out
  (`AppleImageIO`, called from `ImageLoader`); Open and the pickers offer HEIC only on a Mac; on Windows and Linux a HEIC says how to
  send a JPEG (Open, a drop, the printer check, the fingerprint picker). Windows through its HEIF extensions is not built yet.
  `Suggestion74HeicTests` (3; the Mac part runs on CI's Mac).
- **79:** `Screens.Pinned` keeps Undo and Done at the foot of Fix holes, Undo and Next on marking by hand, and Done on How you shot
  this sheet; pages with typing are left, since a pinned bar would sit on the keyboard; the switch is unchanged.
  `Suggestion79PinnedTests` (3, at a short phone and the Fold's sizes).
- **80:** a Sessions row held opens Open and Delete (asks first); Sessions has Delete several; Session records has Delete the chosen;
  one question (`SessionPools.DeleteChosenQuestion`) counts sessions and pooled sets and names a pool left behind.
  `Suggestion80PhoneDeleteTests` (2), `Suggestion80DeleteChosenTests` (2).

## The guided demo's three answers, and HEIC on Windows and Linux (2026-12-11)

Given directly by Alan on 2026-12-10, not as an inbox entry.

- **The demo (entry 526's DESIGN NEEDED: B, B, C).** On a phone held sideways the card is slim: the step's words beside its count,
  End the tour and Next as an arrow, no title (a screen reader still hears it), and beside a whole page it keeps two touch heights of
  the page in view rather than three (`PhoneDemo.Slim`). Next and End the tour sit side by side wherever both fit (`SideBySide`), one
  above the other at the largest text. The phone's tour takes the computer's order where the screens offer the same thing: Fix a hole
  before the figures, Shots and Each shot as one step (the computer's renamed Each shot too), Targets before Ballistics; twelve steps on
  the phone, thirteen on the computer. A small control is brought into view with two touch heights above it, so Fix holes is not left
  under the Capture and Result switch. `Entry526AnswersTests` (3). The full audit (`GROUPLAB_TOUR_AUDIT=full`) passes at all 21
  computer and 21 phone combinations, a new `small Android, held sideways` among them (in CI); the known findings of the small Android,
  the iPhone SE and the turned iPhone went with the answers, and one is left (the share picture at the largest text). Contact sheets
  made locally and looked at; the weekly workflow makes them again.
- **HEIC on Windows and Linux (suggestion 74, finished).** Windows: WIC in memory, a new factory each time (`WindowsHeif`), BGR, else
  BGRA, else grey; turned by `System.Photo.Orientation` unless Windows has already turned it by the file's own box. Readable means a
  HEIF decoder in WIC and an HEVC decoder in Media Foundation (`CanRead`). Linux: libheif loaded at run time, `heif_init` where it has
  one, the HEVC decoder asked for (`LinuxHeif`); turned by the file's boxes, or by its EXIF orientation where it has none. Both hand on
  a JPEG with a new EXIF block holding only the camera fields GroupLab reads and orientation 1 (`HeicExif`, read through
  `ImageMetadataReader`, which never follows the GPS block). Missing: `HeicPictures.ForWindows` (Get the extensions opens both Store
  pages; Try again; reading again on coming back to GroupLab) and `ForLinux` (the command for Debian and Ubuntu, Fedora, Arch, from
  `/etc/os-release`; Copy the command). The session's copy and the report's picture now read through the loader, so a HEIC is not lost
  there on any computer. Checked here on this Windows computer with both extensions: two of Alan's own Samsung HEIF photos (local only,
  never committed, their location never read) open upright with their camera details. Two synthetic test pictures made by libheif's
  encoder on a runner (`tests/GroupLab.App.Tests/Fixtures/heic/`); Windows' codec reads no monochrome HEIC. CI's Linux job installs
  libheif so the Linux reader is tested. `Suggestion74HeicTests` (11). Request 127 is Alan's check with a real iPhone photo.

## Suggestion 81, Alan's yes of 2026-12-11: pooling where the phone's users look for it

Alan answered in the session ("yes, as you recommended"). **Open targets:** the list behind the target's name (tap it at the top of a
result) has **Pool these** when two or more saved sheets are open (`OpenTargetWords.PoolSheets`: each open target's saved session, in
the order opened, each once; a target not saved and a pooled group are left out), with a line naming how many it reads and how many it
leaves out (`PoolTheseWords`). It shows Sessions and hands the sheets to `SessionsPage.PoolSheets`, which ticks them on the new Pool
sheets list and runs the same `PoolChosen` (the computer's `ChosenPools` planner): a refusal stays in amber on that list with the sheets
ticked to change, a stand-in asks which sheet as before, and a pool is saved and opens as an open target. **Sessions:** **Pool sheets**
beside Compare loads (two or more saved sheets) opens a tick list of sheets only, Pool the chosen as its main button; Compare loads keeps
its own. The guide's pooling section names both; the Features sentence and its note follow. `Suggestion81PhonePoolTests` (3); the
whole phone suite run after.

## Alan's queue of 2026-12-11, item 1: a launch check on a device-like build before anything goes to Apple

**What differed.** From the iOS SDK's own targets (release/10.0.1xx): an iossimulator-arm64 build already goes through Mono's
ahead-of-time compiler in the device's mode, so the simulator's self-test was not as far from a device as believed; what differed was the
registrar (managed static on a device, dynamic or partial on the simulator), LLVM (a device only) and Mono's runtime (linked in on a
device, a separate library on the simulator). **Built:** `GroupLabDeviceLike=true` gives the simulator app the device's registrar and LLVM,
in both projects; every simulator build in ios-app.yml uses it, so the self-test, the sweep and the tour run code compiled as a phone's is;
`ios/launch-like-device.sh` builds it and starts it twice as a person would, failing when either start ends by itself or a crash report
appears; ios-app.yml's device job runs it, and **the nightly's iOS job runs it before building for a device**, so a build that closes on
launch is never signed or sent to TestFlight or App Review. `IosLaunchCheckTests` (3) hold the three in place. **Proved:** the check
caught two launch crashes, both of its own making, with the crash reports: linking Mono in on the simulator left its hot reload part
wanted as a library (that difference stays; the simulator cannot follow it), and leaving that library's old signature made the simulator
kill the app; ios-app 48799024413 then passed it, both starts open 40 s, and the self-test ran on the device-like build.
**Mended on the way:** ios-app.yml's two simulator jobs had been red since 10 December, from .NET SDK 10.0.405, whose hot reload library
failed codesign on every runner ("timestamps differ by 182 seconds"); its old signature is now taken off just before the SDK signs.
**Found:** the device build's LLVM evidence lists object files only for .NET's core library and the shared generic code, which agrees with
the SDK's source: `MtouchInterpreter=OpenCvSharp` starts its list with an implicit "all", so every assembly, GroupLab's own included, runs
in Mono's interpreter on iPhone and iPad, not only OpenCvSharp as the project's comment said. Question 121 asks about compiling the rest;
the first try (`compile_all`, ios-app 48806217781) crashed at the first picture read, in OpenCvSharp's `Mat.At<int>` called from compiled
code. **GroupLab Dev's simulator job flaked** on the device-like build (the keyboard's Next bar, once) and on the old build (a sweep step,
once); a second device-like run passed both, so the build is not the cause.

## Alan's queue of 2026-12-11, item 2: error report 76's leftovers, on both platforms

**The phone renames a pooled set:** Sessions' **Rename a session** lists pooled sets with the sessions, as Sessions does
(`SessionPools.Merged`), and a pooled set's row opens **Name this pooled set** with its own box and Save name
(`SessionNameCard.OnePool`, `RenamePool`); the name is written into the pool's record as the computer's Rename writes it, and any open
result of the pool takes it at once. **The name in the tab and Compare:** a named pool now opens labelled by its name
(`SessionPools.Open`), and both name a group by its marking's label, so the pool's tab ("Range day, GroupLab 3x3 2 MOA") and its group
in Compare lead with it on the computer and the phone; with no name it keeps what pooling called it. Renaming a pool on the computer
while its tab is open renames the tab, the one showing and those parked, and leaves nothing unsaved (`RenamePoolOpenCopies`).
**Found on the way:** a pool of one picture was called "1 pictures pooled"; it is "1 picture pooled" now. The guide, the Features
sentence and its note follow. `Report76Tests` (2), `Report76PhoneTests`; the Core, App and phone suites run whole after.

## Alan's queue of 2026-12-11, item 3: Phase 9, aligning a scan's bulls a sixth sooner

Measured with the bench gate and timers in `Align` (taken out after): the 600 dpi scan's alignment of each bull, 143 ms of 323 ms of hole
finding, was the largest step left that a person waits on (a photograph's codes stay as question 106 left them). About a third of its
processor time was each cell's two images made ready pixel by pixel. The render's level is now looked up by its byte, and the paper's level
blended from per-column and per-row weights that `PaperAt` itself now uses (`PaperAxis`). The align step is 118 ms, the scan's holes 289,
the whole scan 753 against 798; 74 markings over every local picture a sheet is found on (362 holes) are identical byte for byte, and the
bench's fingerprints and the Core suite are unchanged. docs/PERFORMANCE.md has the table and what was left alone and why. **A second
change:** the hole finder's blobs are found without copying the 32 megapixel picture first (OpenCV leaves it as it was, which
`FilledBlobsTests` holds): the marks step 41 to 34 ms, the same 74 markings identical byte for byte.

## Alan's queue of 2026-12-13, item 1: store-bought targets, the scale from a printed grid

**Built:** at the scale of Mark it by hand, a printed grid gives the scale: the two ends set where grid lines cross, along one line and
several squares apart, then how many squares apart they are (a whole number) and one square's size. The scale is an ordinary length,
the count times the size (`GridScale`, in Core, the same words on both platforms), so it saves and opens as any length does; counting
several squares makes a tap's error a smaller share of it. On the phone, **Use a printed grid** sits under the main button at the scale
(`MarkingAPage`), turning the one length box into two, and **Use a known length instead** goes back, keeping the ends set. On the
computer, the length tool's box has a second row, **Or, on a printed grid**, with the two numbers and **Use a printed grid**
(`MainWindow.AskLength`), and the tool's status line says how. Which target is this?'s Mark it by hand now names a printed grid's
squares among the true lengths. **Checked:** the Redfield style sight-in Champion sells (one diamond on an inch grid, and the five
diamond kind), Champion's quarter inch grid with its red center square and numbered edges, and the packs of solid squares with white
crosses, each drawn as a phone photographs it (on a table, a little off square, a shadow over one side), go straight to Which target is
this? with no red check and Mark it by hand first (`GridScalePhoneTests`, 4 cases). No such store target was to hand to photograph, so
the check is on drawn sheets. **Tests:** `GridScaleTests` (Core, 9), `GridScaleTests` (App), `GridScalePhoneTests` (5); four
`MarkingScreenTests` now find the length row by its button, since the grid row sits beside it. The Core and App suites pass (the Core
suite's two failures were the new class's bench line, added, and the release notes behind main, brought in by the rebase). The user
guide (section 1 and the phone's picture section) and its PDF, and the Features page's store-bought targets entry, say how.

## Alan's queue of 2026-12-13, item 4: Phase 9, the phone's photo reading, the corner codes first

Measured before and after in `docs/PERFORMANCE.md` (its newest section). **Taken, both exact:** a picture's marker search is kept with
the picture and given again (keyed by the picture, the backend and a digest of every pixel), where it ran up to four times on a
store-bought target the phone opens; and the code places are cut out side by side. **Measured:** the bench photograph's S0.identify 461
to 447 ms, its square-on read 534 to 482 ms, and "looks like" after no sheet is named from 26 to 412 ms to 0 to 59 ms. On the
emulator a marker search is 590 to 1,000 ms, so a store-bought target saves about one to three seconds there. **Identical:** all 386
local pictures read by both builds, the same 260 readings and 2,695 holes byte for byte, and the bench's result fingerprints unchanged.
**Not taken:** the QR reads themselves (question 106 keeps every place, and nothing reads codes on several threads). The 30 s one
set-of-3 photograph spends in whole-picture reads is a reading question, noted for report 60's next look.
`SheetsByMarkersTests.APicturesMarkersAreSearchedOnceAndAfreshWhenItsPixelsChange` holds the kept search.

## Alan's queue of 2026-12-13, item 2: error report 60's .338 leftovers

**Measured first** (`grouplab analyze --calibre 0.338` on the tester's six .338 pages, each page also looked at by eye): 8, 8, 6, no
frame, 2 and 6 holes, 30 in all. **The page that never read:** its 25 markers fitted no layout, because a definition lists its first
sheet's markers (GL-CF9-T-C: ids 0 to 63) and the second and third sheets of a set carry others, so nothing was read square on or cut
out and the whole picture's codes did not read. Every set page beyond the first, on the phone and the computer, has depended on its codes
reading whole. **Taken:** `LiveSheet.Fits` fits the tile whose ids the found markers carry most of (the listed markers where no other tile
carries more, so a first sheet fits exactly as before); the page reads from its two codes square on, 8 of 9 holes. **And:** for a hole read
from its torn fibers, a marker is kept clear of by its own square, not its quiet zone as well (`RenderDifferenceHoleDetector`, the
fibers' `OnPrinting`): one more hole beside a marker is found. 39 holes where there were 30. **The bench** (memory's rule: every local
picture with its stated caliber or none, and again forced to .338, old build against new, holes matched within 0.03 in): 386 pictures,
772 runs, 510 readings identical, none lost; the changes are the page, the hole, and three range photographs of second and third sheets
from 12 October that now read (4, 9 and 14 holes, looked at; the holes are the detector's ordinary reading of a steep photograph).
**Left:** a hole inside a marker, on a bull's number, at a diamond's tip, on the data code, a faint one on bare paper, and a torn pair
that may be two shots. A synthetic test for the marker change was tried and dropped: on a solidly printed sheet the specks beside a
marker are taken away by the clearance from solid print first, so it shows only on a dotted print such as the tester's; the tester's page
and the bench hold it. `SheetsByMarkersTests` gains every sheet of a set named by its markers, with codes found. Reply 60-6 is filed.

## Alan's queue of 2026-12-13, item 3: the iPhone's launch check sees more, and Ballistics among the phone's pictures

**The launch check** (`ios/launch-like-device.sh`, run by the nightly before anything is built for a device, and by ios-app): staying
open for 40 seconds was all it asked of the device-like build, and two kinds of launch fault get past that. A phone's system closes an
app that has drawn nothing for about 20 seconds, which a simulator never does, so a start that is slow on the runner's Mac is a start
killed on an older iPhone; and an error the app catches is written as a crash record and the app carries on, so its process never ends to
say so. The phone now logs `app.shown` at its first drawn frame (`Shell.FirstFrame`, once a run; Android logs it too), and after each of
the two starts the check reads the app's own log in its container: a start fails when it drew nothing, when its first frame came later
than `GROUPLAB_SHOWN_SECONDS` (10) after the launch, or when it wrote a crash record; the summary gives each start's time to its first
frame. The verdict's reading was tried on made-up logs (on time, late, a crash record, nothing drawn). `IosLaunchCheckTests` gains one
test. Nothing is sent to Apple by this; it only stops a build sooner. **Not covered, as before:** Mono's runtime is linked into a
device's app and stays a library on the simulator.

**Ballistics among the phone's pictures:** the emulator's screenshot walk (`scripts/scenarios/phone-screens.json`) opens Ballistics and
photographs it, `scripts/android-screens.sh` publishes it as `fold-ballistics-light.png` and `-dark.png`, and the walk's own test checks
it is pictured; until the emulator's next run takes them, SCREENSHOTS.md lists them as waiting and the Features page's Ballistics entry
says so. The Mobile suite passes with both changes (352).
**Proved on the runner, and the check corrected three times the same day.** ios-app runs 49080368871, 49084121982 and 49087534921 built
the device-like app and started it twice each; it drew on every start and stayed open. What failed was the check: the next start's
record of the start the check had terminated (now only a record carrying this start's process number counts), the simulator's own
delay in starting the process (now timed from `app.start` in the app's log), and the shared runner's speed, the same app drawing 2.6,
31.5 and 2.7 s after starting on first starts and 2.2, 1.3 and 12.8 s on second ones. A late first frame is now a warning past 20 s,
when a phone's system closes an app that shows nothing; a start fails when it never starts, draws nothing while open, or writes a
crash record of its own, so the nightly's builds for Apple are not stopped by the runner. **Passed** with it in ios-app run 49089649807: first frames 1.7 and 1.1 s after starting, no crash record. The Ballistics pictures are on main
(`fold-ballistics-light.png` and `-dark.png`, android-emulator run 49080371936).

## Entry 528: the 13 December consistency audit, with issue 84's summary and reports 85 to 88 (2026-12-14)

**The audit's six findings.** (1) The tour's Ballistics page gets its phone side from the emulator's `fold-ballistics` picture, which
shows the screen before a rifle and load are chosen: the caption says so, the parts are Rifle, Load and Air, the four views, and what the
solver needs, with three steps. `website/build.py`'s tour check now fails a page whose Mobile side is still `pending` when
`docs/figures/screens/phone/fold-<page>` exists, so this cannot come back. (2) The recent calibers and distances (suggestion 83) are
named on the tour's Shooting defaults, Capture's caliber row and the computer's marking Setup, where `MainWindow.OfferRecent` shows them.
(3) The Features card `open-anyhow` says where HEIC opens (phone, Mac, Linux with libheif, Windows with Microsoft's two extensions,
fetched from GroupLab), and that Windows is not yet tried with a real iPhone photo (request 127); `reworded` at nightly 272. (4)
PHONE-PARITY.md's `pool-set`, `other-targets`, `problem-dialog` and `shooting-defaults` rows carry nightlies 266 to 272. (5) The
README's Status clause says the Microsoft Store and Google Play's tests take every nightly and Apple one review at a time; its backing
in claims-backing.json is updated and "every nightly that passes its checks goes to each store" is retired wording. (6) Request 111 names
Mac build 263. Three sentences new to the site are backed; claims, consistency and the site build pass.

**Issue 84, at Alan's word (request 128, approved the same day):** `FuddBusterWords.Summary`, two sentences under the title and credit,
before the three sections, on the phone (`FuddBusterPage`) and the computer (`MainWindow.FuddBuster`); the user guide says so.
`Issue84PhoneTests` and `Entry447WindowsTests.FuddBusterSaysWhatItShowsBeforeItsSections`.

**Reports 85 to 88** (error-reports.md), all nightly 272 on Android. 86 and 88: two phantom holes in bull 9's gray area in two of the
three photos sent (references 4f31be39 and 6e7630e2), read the same by `grouplab analyze` at .224 and .338; they are the grayscale
print's uneven dot pattern under the torch, and report 60's dot-pattern rule does not reach a photo. A rule that a mark in gray must
reach near the paper's level would also refuse the real 5.56 holes in the gray rings, which read 0.59 to 0.68 of it against the
phantoms' 0.42 to 0.49, so the fix waits for a measured rule over the detection bench. About four torn-edge .338 holes are still missed
(report 60's case). 87: the caliber question has no backdrop and the page behind takes taps; a DESIGN NEEDED line for Alan. 85: no
codes read on the 0.6x and 3x lenses; no photo, cause not found. The guided camera's Ready leaving out the markers read is entry 291's
design (`SecondSittingTests.FewMarkersReadInTheStreamIsNotHoldSteadier`), not the cause.

## Alan's queue of 2026-12-14, item 3: question 121, the phones' imaging code reads a Mat without OpenCvSharp's generic calls

**What crashed** (question 121, ios-app 48806217781): with GroupLab's own code compiled ahead of time on the iPhone and OpenCvSharp left in
Mono's interpreter, the first picture read ended in a segmentation fault at `Mat.At<int>` in `OpenCvSharpBackend.FilledBlobs`, a generic
method returning a reference, called from compiled code into the interpreted assembly. **Replaced:** every generic Mat accessor in the
code the phones compile, 21 `At<T>` calls and 13 `GetArray` or `SetArray` calls in six files (`OpenCvSharpBackend`,
`OpenCvFingerprintBackend`, `StoreTargetOutline`, `StoreFingerprintBuilder`, `ScaleMarkerFinder`, `FingerprintSession`), now go through
`MatMemory` (`src/GroupLab.Cli/Imaging/MatMemory.cs`): whole arrays copied with .NET's own `Marshal.Copy`, single elements read from the
Mat's address and row stride taken once (`MatReader`), neither of them generic and neither calling into OpenCvSharp beyond its address
and size. **Identical:** the store-bought target code (outline corners at full precision, the scale-marker sighting, the codes, the
fingerprint and its bulls) on 73 pictures, the 48 store-bought target photographs and scans and 25 submissions, old build against new,
byte for byte; the GroupLab sheets' readings are inside item 1's bench below, whose baseline is the old build. `MatMemoryTests` holds
each reader to OpenCvSharp's own accessor element for element, a region of a larger Mat included, and fails on any generic accessor in a
file the phone project compiles. **Then:** the compile-all iPhone build again (ios-app, `compile_all`), recorded in question 121.

## Alan's queue of 2026-12-14, item 1: error reports 86 and 88, the phantom holes on printed gray refused

**Cause** (error-reports.md, 88 and 86): on grayscale laser prints photographed with the torch on, the gray's dot pattern reads lighter in
bands the size of a large hole, and two such patches in bull 9 of two of the three photos were taken for holes. Report 60's dot-pattern
rule judges scans only, so nothing refused them. **Built:** a mark lying on printed gray (half its pixels or more on print) and refused by
nothing else is judged by the same print round it, out to half the mark's size on every side (`RenderDifferenceHoleDetector.IsPlainPrint`,
`PlainPrint`): it is that print when its tone, smoothed over 0.01 in, stays within the print's own 1st to 99th percentile for at least
half its pixels; its fine texture (each pixel against its 0.006 in neighborhood) is 0.5 to 1.7 times the print's; under 0.22 of it is
smoother than the print's smoothest tenth; and it is not both lighter and darker than all of the print in more than 1.5% of its pixels,
which a hole's torn edge over the backer is. The print round it must be at least 0.3 of the mark's own size, or a hole across thin
printed lines is judged by the lines' few leftovers (`ZeroGridC3Tests`' grid crossing, 0.09 to 0.15). A refused mark takes no part in
the joined-hole look either. **Measured:** the three photos read 6, 7 and 8 holes where they read 8, 7 and 10, each phantom gone and
every hole kept. The whole local bench, 862 runs (431 pictures, each with its stated caliber or none and again as a .338), old build
against new: of 596 readings, 531 identical byte for byte and 65 changed; 147 holes gone at about 100 places, every one cropped and
looked at, every one printed gray, a printed diamond or a bull's printed center dot; 3 new: a real torn pair found on a 10 October photo
(a refused mark had been joined with it), and on one photo's black diamond edge a pair where an old build had two other marks, phantoms
either way. `DotPatternScanTests` and `DotScreenScanTests` read their sheets as photographs too: the bands and the fine screen are now
refused as the print. **Not changed:** the torn .338 holes over a white backer in the same photos (item 2).

## Alan's queue of 2026-12-14, item 2: report 60's last misses, measured and left

**The torn .338 holes in reports 86 and 88's photos** are not fiber-only holes: reading fibers on photographs as on scans (inside a
bull's cell only, since a photo's paper edge and staple tears read as fibers too) found none of them. They are ragged marks the
compactness rule refuses (`DIAG`: bull 3's second hole on the first photo, hull solidity 0.52 and 1.6 holes across; bull 2's cluster,
0.37), and `TornHole.Rescues` keeps a ragged mark only within 1.5 holes of a bull's middle. **Measured:** every ragged mark inside a cell
on every local picture read with its stated caliber, and every photograph again as a .338, 412 readings: lifting the distance limit
would keep 39 more marks; cropped, 19 are holes (the backer, the board or a scan's fiber ring showing through) and 20 are not (diamond
tips and edges, printed ring lines, markers, handwriting, printed gray). An invented hole is worse than a missed one, so nothing was
changed. What would separate them is a sign of the backer showing through, which the 19 have and the 20 lack; not built in this run.
**The set-of-3 photograph whose square-on views read nothing** no longer exists: over all 198 local photographs (a scratch sweep of
`SheetIdentification.Identify` with its detail), the 8 whose square-on views read no code are five 20 September range photographs with
GroupLab sheets cut off at the picture's edges, and three 4 October photographs of the 5 by 5 C bull sheet from far off, which the
whole picture names. Every set-of-3 photograph reads square on since 13 December's tile fit (`LiveSheet.Fits`). The time those five
range photographs spent is item 4's.

## Alan's queue of 2026-12-14, item 5: catching a launch crash that only compiled code has, before Apple does

**Where the gap was.** The simulator already builds GroupLab as a device does (entry of 2026-12-11: the SDK compiles iossimulator-arm64
ahead of time in the device's mode, and `GroupLabDeviceLike` gives it the device's registrar and LLVM), and the self-test, the sweep and
`ios/launch-like-device.sh` run that build. What nothing held was that the two builds compile the same code: a setting that compiled an
assembly for the device and not the simulator (`MtouchInterpreter`, `GroupLabCompileAll`, a new assembly, an SDK change) would leave a
crash in it to a phone. **Built:** `ios/same-compiled.sh` lists the assemblies Mono's LLVM compiled for each (its `*.llvm.o` files) and
fails when the device compiles one the simulator does not; the nightly runs it after the device build and before anything is signed or
sent, ios-app after the launch check. Both compile two today (.NET's core library and the shared generic code), so it passes as things
are. A `compile_all` run of ios-app (question 121) now builds the device and the launch check's simulator app with GroupLab's own code
compiled too, so its launch check starts the build being tried. `IosLaunchCheckTests.TheSimulatorsChecksRunTheCodeTheDeviceCompiles`
holds the order and the settings. **Proved on 1.0.258's fault:** a throwaway branch (`ios/launch-check-258`, ec17cdaa, never merged)
put back the one change 1.0.258 made to every launch, the pop-up list started as the app opens; ios-app 49421296858 failed it twice
over: the launch check's first start drew nothing (`drew nothing (no app.shown in its log)`), and the phone sweep found none of the
result screen's buttons, while the self-test alone passed. Main's last run passed both. So the launch check as it stands would have
stopped 1.0.258 before Apple, and the pop-up list is confirmed as the likeliest cause. **Not covered, as before:** Mono's runtime is
linked into a device's app and stays a library on the simulator.

## Alan's queue of 2026-12-14, item 4: Phase 9, the codes' reads

The reads themselves are OpenCV's fixed work on every place (question 106 (b) keeps them all) and nothing in them could be taken without
changing what is read (docs/PERFORMANCE.md has the figures). What was taken: an enlarged cut-out is read only while it stays within
the 8,000 px the whole picture keeps to (`SheetIdentification.WithinWorkingSide`), since a cut-out round a code placed by a stretched
fit can be the whole picture: one range photograph spent 348 of its 410 s identifying in two such reads, at up to 16,000 px.
**Identical:** all 431 local pictures named, with every step's counts, the same by the old and new builds; that photograph 418 s to 105.

## Alan's weekend targets of 2026-12-20: torn holes found by their middles, long false marks refused (2026-12-23)

**The case** (submission 2026-12-20_b4aa4c27, nightly 275 on Android, reproduced exactly on the computer): 25 shots at 25 bulls read as 25 marks, one
a staple and one hole missed, and the one-to-one matching moved four good shots to make room. Mean radius 0.826 in, extreme spread
3.604 in, sigma 0.659 in; with the fix 0.274, 1.106 and 0.218, every shot at its own bull.

**The rules** (`RenderDifferenceHoleDetector.SolidCore.cs`), applied once the size of a single hole is known and never when it is only a bound:

1. A mark refused for compactness alone, inside a bull's cell, is opened with a disc 0.7 of a hole across. It is a hole when one part is
   left, of 0.5 to 1.6 holes' area, no longer than 1.6 times its width, at least 0.7 of it differing from the print, at least 0.6 of it darker than
   0.75 of the paper, at most 0.3 of it on print, at least 0.6 of a hole from any other hole, and with at most 0.25 of a circle 0.8 of a hole
   out dark where nothing is printed. The last keeps out the board beside a sheet: a red board read 0.40, every real hole 0.15 or less.
2. On a photograph, a long mark kept as too small to be two holes is refused when the widest disc in it is under 0.57 of a hole, unless at
   least 0.4 of it is darker than 0.6 of the paper, or when under 0.55 of its widest part differs from the print. The exemption is for holes
   over a light board, which show only their shadowed rim: the four seen read 0.54 to 0.78. Scans are left out, because over the
   scanner's lid a real hole is a thin pale rim.

**Measured.** Every local picture, 350 of them, each at its stated caliber or none and again as a .338: 700 readings, of which 472 read as a
sheet. The rules touch 119. **68 marks more, every one cropped and looked at, every one a real hole. 53 marks fewer, every one looked at:**
shadows' edges, creases, handwriting, slivers of printed ring and marker, a staple, and one second mark on a hole already counted.
No real hole lost. Of the readings the rules do not touch, 24 drawn at random were identical. Two earlier versions of rule 2 were rejected on
these pictures: with no exemption it lost four real holes over light boards, and with it at 0.7 it still lost one. At 0.4 it leaves about
ten false marks that were there before, which is the right way round.

**Tests.** `SolidCoreTests`: the torn hole on a photograph and a scan, tears with no hole, a staple and a crease, a hole that is only its
rim, and the board beside a sheet. With the rules off the torn hole, staple and crease cases fail; with the exemption off the rim case does.

**The matching refuses a long chain** (`ShotAssignment.RefuseChain`, Alan, 2026-12-23, question 122). One mark too many at bull 25 and none at
bull 1 made one-to-one matching hand 25's hole to 19, 19's to 12, 12's to 7 and 7's to 1. A chain of two or more is now undone when its shots
are, by their medians, at least 2.5 times as far from the bulls they were given as the rest of the sheet's shots are from theirs, and
within twice that of their own nearest bull. A sheet whose every shot is off by the zero moves shots in chains too, but there every shot is equally far from its
bull, so it is never refused (`WholeSheetWrongBullTests` unchanged). The shots stay at their own bulls, the crowded bull's two are
flagged, and both screens name the two bulls.

**Every other case (Alan's item (a), the same day).** Every local picture that reads as a sheet, 236, was matched by the old and new rules on the same
marks, and on each of the sheets of six or more scoring bulls holding a mark each, one mark was left out, one false mark added at a random
place, and both, some 20,000 matchings. Counted as good shots leaving the bull they had before the change to the marks: with both faults, two or more
moved in 37 percent of matchings before and 25 after; with a false mark alone 39 and 27; with a missed hole alone 10 and 7. (Each build
is measured against its own unchanged reading, and the new one counts a few sheets fewer.) What was found and fixed, in
`ImpactOffsets.ReadWholeSheet` beside the chain:

1. **One false mark turned a whole-sheet offset on**, moving up to fourteen shots. A sheet of ten or more bulls, at least 0.8 of them with a mark, that fits
   as aimed once one mark is set aside is read as aimed.
2. **One mark more than bulls lost a real zero**, since no offset was looked for. On ten or more bulls it is now, leaving one mark out. The 6 ARC sheet
   on which Alan drew a line from each bull to its hole had bulls 17, 18 and 19 given the next bull's hole; now they have their own.

As read, 12 of the pictures change (seven sheets, some photographed more than once), and each was drawn and looked at. **A first version was
wrong and was caught by Alan's own table:** without the 0.8 it read scan 6's second row at the bulls it landed on, not the ones it was fired at,
and on sheets of six and nine bulls one mark is too large a share to judge by. `LoadBlockOnOsbTests.MarksGoToTheBullsAlanSaysTheyWereFiredAt` holds
both sheets. **Still not right, and it cannot be told from the holes:** scan 4 of 20 September, whose rows 1 and 2 landed a bull over before the
windage was changed; its photographs now keep shots at the bulls they are nearest and flag them, where they were carried along a chain before.
`LoadBlockOnOsbTests`: the photograph, now on the `test-data` release, reads 25 holes on 25 bulls; nightly 275's own marks no longer move a
good shot; the shifted sheet and the ordinary two-at-one-bull case are matched as before.

## Alan's item (b) of 2026-12-23: the ragged marks still refused, all measured, and one more rule

**Every ragged mark still refused** after the solid-middle rule, on all 472 readings of a sheet (236 pictures, each at its stated caliber or none and
again as a .338): 198 readings have at least one. For each, the disc one hole across that is most nearly all marked was measured: its share
marked, printed, dark and very dark, its fine texture, and how much of the band round it is marked. The 58 that lay on bare paper and were
marked all the way round were cropped and looked at; 12 of them had been found by another step.

**The rule** (`RenderDifferenceHoleDetector.DarkDisc`): a mark whose middle is no single hole's, because the hole runs into a printed edge, a marker
or the aim dot, is a hole where that disc is at least 0.88 marked, 0.85 darker than 0.75 of the paper, 0.35 darker than half of it, at most
0.15 print, and the band out to 1.3 of its radius at most 0.55 marked. **Swept over the 198:** it acts on eleven readings of six pictures, every mark a
real hole on its middle; compared with the build before it on the 83 of them read at their own caliber, two gain a hole that was missed and none loses or moves one.
The nearest thing that is not a hole, a board beside a sheet, has 0.29 of its disc very dark against 0.41 for the palest hole.

**Report 60's torn .338 holes over a white backer are still missed**, three on the two photographs of 14 December: a pale one beside bull 3, a pair at bull 2 joined to a
red pen stroke, and a faint 5.56 one in bull 1's gray. The first is the only mark of its kind on any local picture: bare paper, marked all
round, 0.30 dark and none of it very dark, texture 0.033. Every other pale mark as round is a board, a shadow or a curl, and a line drawn round one
example would be a guess, so none was. More photographs of large calibers over a white backer would settle it. **Tests:**
`SolidCoreTests.AHoleRunIntoSomethingElseIsFoundByTheDarkDiscInIt`. `LoadBlockOnOsbTests` is the OSB sheet's standing case.

## Entries 529 and 530: the 16 and 19 December consistency audits (2026-12-23)

**529.** (1) The App Store words on the download page, the Features card, PLATFORM-SUPPORT.md (and README) and the guide say a build that changes how
the iPhone build is made is tried on a real device first. (2) Alan applied for Play production again on 23 December; the five public pages
say so and that GroupLab waits, with no tester count, because Play Console showed only that at least 12 were opted in. (3, 4, 5, 7) The tour's
Capture, Session records, Compare and printing words, and the Compare feature's p-values. (6) The testing guide's two old lines; both
guides' PDFs regenerated. (8) `release-notes.py` drops "(Alan's queue ...)" and "(Phase N)" from a published note; 16 old lines cleaned;
`NoPublishedLineEndsInAProjectReference`. (9) The README's "linked above", the tour's toggles, STATE and request 111. The four public GitHub
issues are assessed in suggestions.md and `run-start.py` now lists them; request 130 asks how to answer.

**530.** (1) Every public page says GroupLab is in the Mac App Store, and the download page has a button to it. `mac_store_card` can no longer go
back to "not yet" while a newer version is with Apple (`mac-store-card-tests.py`, run by website.yml). testflight.yml asked for a publish
only when the iPhone's line changed; the Mac's now does too (`AChangedStoreLineAsksForAPublish`), and `consistency.py` compares the live
page with the status each week. (2) The waiting words of 529, not the fallback. (3) STATE and for-alan.md.

**Worth an article?** The detection work: no, it is this program's own tuning. The audits: no.

## Alan's item (c) of 2026-12-23: the hole stage on a photo, every result the same

The hole stage went from 5,092 to 237 ms on Alan's weekend photo, nearly all of it time that items 2 and (b) had added the same day and no
nightly had carried, and from 611 to 296 on a photo of a diamond sheet, on one processor of the computer; what changed, what was tried and left out, and the proof are in `docs/PERFORMANCE.md`. Proof: all 472 readings of the local pictures (every sheet at its own caliber and at .338) gave the same shots, bulls and scale on 168e90e9 and on this code. Worth an article? No: it
is this program's own arithmetic and changes nothing a shooter does.

## Alan's answers of 2026-12-23: the wishes from the public GitHub issues, and the phone's tabs

Request 130 answered (b): Code posts the replies, each after the nightly that carries its fix. Six pieces, one commit each.

1. **Issue 3, Bull by bull in the unit setting.** On the computer the rows of Bull by bull, and the lines under several aim points, use what the
   figures above them lead with (`Sized`): the scope's angle where the shot distance is known, the length where it is not or where Settings
   puts the size on the paper first. The other form is the row's tooltip. On the phone the rows follow the chips above the figures. Tests:
   `Entry228Tests`, `ResultFiguresTests.BullByBullIsInTheUnitOfTheOtherFigures`.

2. **Issue 4, the shots left out of the count hidden.** Under the plot, **Hide not counted (N)**, on the computer and among the phone's chips,
   offered only where a shot is left out, off until chosen and remembered (`PlotMarks.HideLeftOut`). The key then says "N not counted,
   hidden", the plot is framed without them, and one picked in the Shots list is drawn while it is picked. The figures, the sheet's own
   picture and the report are as before. Tests: `PublicIssuesTests`, `PublicIssuesPhoneTests`.

3. **Issue 5, Session records sorted by a column.** On the computer each heading is a button: a click sorts by its column, a second turns it
   round, and an arrow says which way (`SessionListing.Sorted`). Rows equal in the column stay newest first, a row with nothing there is last
   both ways, and the next start is newest first again. Resizing by hand was not built: the columns fit their widest text already. Test:
   `PublicIssuesTests.AHeadingOfSessionRecordsSortsByItsColumn`.

4. **Issue 2 point 4, the session lists in mil or MOA.** The mean radius in Session records and in the phone's Sessions lists is the scope unit's
   angle where the session has a distance, and a size on the paper where it has none (`SessionListing.MeanRadius`). Every row uses the one
   setting, never its own rifle's unit, so the column can be read down, and sorting by it sorts by angle with the sessions without a distance
   after. On the computer a row's tooltip has the size on the paper, and Settings' Size on the paper first keeps sizes in the list. One load's
   trend chart still draws sizes. Test: `SessionListingTests`.

5. **Issue 2 point 5, price per shot and batch number on a load.** Two optional fields, in Equipment on the computer and in The load under
   Ballistics on the phone; no figure uses them and there is no chart. The price has no currency of its own. The database goes to version 8
   (a copy is kept beside it first, as for every upgrade), and synchronization carries both. **Found on the way:** `SessionStore.Export`,
   the whole-database JSON, left out a load's bullet, brass, powder, charge, primer, lengths and notes, a rifle's kind, maker, cartridge,
   scope, stock and notes, and a barrel's date and notes. Nobody lost anything: no screen writes it, only the bench, and Export everything
   (`DataExport`), synchronization and the daily copies always had them. It now carries every field, as SESSION-SCHEMA.md says it does. Tests: `SessionStoreTests.EveryEquipmentFieldSurvivesTheDatabaseAndTheExport`, `EquipmentFormTests`.
6. **Issues 90 and 91, the phone's tabs.** Capture and Result are drawn as tabs on Android and iPhone: no fill, the one showing in orange
   words over a 3 px orange line, the other plain, one hairline under both (`PhoneStyles.Tab`, `CapturePage.WithBar`). Looked at in dark
   and light, rendered. Same names, ids and touch height, so a screen reader and the scripts find them as before.

The whole App suite found that point 1 had also reached the hand-placed aim points on the computer, whose test still expected inches, and
that the phone's aim points and its lit bull did not follow yet; both do now (`ResultView.SizeAt`).
`Entry353Tests.ContinueOnTheCaliberQuestionWorksWithTheKeyboardUp` failed about one run in three. **Cause: the test, not the phone.** The question
offers the calibers and distances used lately; with enough of them, left by whichever tests ran before, Continue sat under the keyboard's bar,
where a person presses Next or scrolls. The test now sets four of each itself, scrolls to Continue as a person would, and puts the settings
back. **Seen on the way, not changed:** on the smallest screen checked, 320 by 568, with four of each and the distance chosen, Continue's words
end 12 units under the bar until the question is scrolled.
**Error report 93, found and fixed while waiting for this work's checks:** a photo turned with Rotate left, or by its own tag, and scaled by hand had
across and up exchanged on the plot and in the zero correction. `GroupAnalysis.CompositeOffsets` now turns the offsets once for everything;
the cause and what was never wrong are in error-reports.md. Question 123, answered (b) by Alan the same day:
a rectangle's figures now turn too, to the quarter turn nearest what is shown (`RectangleReference.AsShown`), except a recognized store-bought
target's, which keeps its own top. This amends entry 26. `TurnedPhotoTests` holds it at all four turns, on a photo off square as well.

## Error report 94: a zeroing grid's words are not holes (2026-12-24)

A scan of a zeroing sheet with five holes gave 69 and 79. The expected artwork left out every word, and the measurement grid's title and axis
numbers were in none of the word layers the detector refuses, so they were residue. `RenderDifferenceHoleDetector.Artwork` now draws the
grid's words; every other sheet for shooting is drawn as before. Synthetic scans of the two mil grids, seven kinds of print each, read 27 to 95 before and 5 of 5
after, and 8 of 8 with three holes on the words. The tests had drawn the sheets without their words, which hid it; they draw them now.
The reporter's own scans were not sent. The same week's nightly 277 also stopped the site from publishing: its notes were the first to say
"GitHub issue", which the page's test took for a class name; both rules now allow it and a test holds every source the generator names.
Not worth an article: it is a fault in GroupLab's own reading, already said in the release notes.

## Issues 95 and 96: more than one load on a sheet, on the phone (2026-12-24)

Alan's yes to the first part. The phone could already split a sheet between loads, on the page behind How you shot this sheet, and somebody
never found it. The result now has a second row, More than one load on this sheet?, that opens the same page scrolled to Loads on this sheet;
Add a load there asks only a name, on a sheet over the page, so the keyboard never meets the page's pinned Done. A taken name is refused with
Ballistics' own words. The computer is unchanged. Held by
`ResultScreenTests.MoreThanOneLoadOpensTheLoadsAndALoadIsAddedThere`. Later, on his word: a bull set aside as a sighter, one bull marked by hand.

## Entry 531: device checks by machine, and what the open requests still need (2026-12-24)

- **The iPad, `scripts/ipad-check.py`**: opens GroupLab twice over the cable, then once with `--check-sample`
  (`mobile/GroupLab.Mobile/SampleCheck.cs`), which reads the demo's sample and keeps nothing. Build 278 passed two starts on Alan's iPad
  mini; builds from 280 have the sample check. It runs in `Run-Automation.ps1 -Job Nightly` and at the start of a run; a locked iPad says so
  and is tried again.
- **The sample's 24 of 25**: the demo's sheet is drawn with 25 holes and the computer and the phone both find 24, in every Mac run looked at
  back to 2026-12-13. Bull 23's is a pale hole over white with hardly an edge. Not a new fault; the check holds a device to the same 24.
- **The Mac**: `mac-store.yml` opens the store copy a second time after every nightly and requires the first run's session to be there and still to be the only one: the same
  sheet read again keeps its session (the first proof run failed on the check itself, which expected a second).
- **iPhone HEIC on Windows (127)**: two public photos, an iPhone 11 Pro Max's and a 13 Pro Max's, read whole and upright through Windows' own
  codecs; both were looked at. `RealIphonePhotosReadWholeAndUpright` repeats it on any folder named in `GROUPLAB_REAL_HEIC`; the
  photos are not in the repository.
- **NVDA (105)**: `screen-reader-speech.yml` walks GroupLab with the keyboard and keeps what NVDA says. First listen, nightly 278, 118 stops:
  on a first start Tab walked the window behind the four questions and the question was never read; the picture was silent. Both fixed
  (`Entry531SpokenTests`).
- **App Store Connect**: the key reads identifiers, certificates, devices (none registered) and profiles. GroupLab Team takes every build by
  itself, and Apple's interface has no way to change that (its update request has no such field), so 67 stays a click.
- **`grouplab print`** sends a sheet to one named printer or the M834; proven into a PDF, nothing printed on paper.
  **`scripts/Scan-Sheet.ps1`** scans the flatbed; the scanner answers, at most 300 dpi this way; no scan was made.
- **`scripts/setup/oracle-reader.sh` and `firebase-testlab.sh`**: rehearsed against stand-ins for `oci`, `gcloud`, `gh` and `curl`, making,
  refusing and undoing; never run against an account.
- **A nightly restarted for want of a Mac was missed by the Mac Store run**: `mac-store.yml` found a late nightly by `createdAt`, which on a
  release is its commit's date. It reads `publishedAt` now; nightly 279's Mac copy was started by hand on 2026-12-24.

## Google Play production approved, and four answers from Alan (2026-12-24)

- **Request 125: Google approved production on 2026-12-24.** The download page, the Android test page, README, PLATFORM-SUPPORT.md and
  ANDROID.md say so, and that the closed test is the way in until Google has reviewed the first public release. The Features entry and
  the guides still name the closed test, which stays true until the listing opens; they change that day.
- **The upload would have been put off.** Production was sent as a second submission seconds after the closed track's, with a rule to
  send nothing while Google reviews anything. `scripts/play-upload.py` now sends all three tracks in one submission, and sends the testing
  tracks alone if Google refuses production. Tested against a stand-in; the first real proof is the next nightly.
- **Production seems to have no countries.** `play-upload.py --read-only` reads 177 for the closed track and an empty reply (HTTP 204) for
  production. Only Play Console can set them: request 131.
- **Nightly 280 had published** (16:37 UTC) and is on the internal and closed tracks; nothing needed rerunning.
- **Request 61: yes**, waiting for the iPad on the cable. **70 and 16: closed.** **The iPad's driver: A**, a standing yes for that driver.

## Request 133: two or more on a tapped bull, and the question beside Fix holes (2026-12-26)

- **Alan: "133: yes, yes."** Question 124 (a) is built. `MarkingSession.KeptAtTapped` keeps every hole nearest a tapped bull there, however many, while
  every tapped bull has its two; where one is short, the sheet is matched with two places a tapped bull, as before. The other bulls are still matched one to one.
- **What follows from it:** `ReviewQueue` no longer calls such a bull doubled, and the count it expects rises with the bull's own holes, so five on one
  bull do not hide a bull with none. A bull said not to be fired at takes none. The read-back says "with two or more shots".
- **Measured.** Drawn sheets: 7, 3 and 10 on three bulls stay (issue 101's sheet), 4 and 4 on a 3 by 3 stay, and a stray still goes back to a tapped bull that is
  short (`TwoOrMoreTests`, seven cases). Real: six scans, every bull with two or more holes nearest it tapped, 9 of 9 bulls on two sheets kept them all; the
  other four have no such bull. The scratch run was deleted. No saved session changes: a reopened one is not matched again.
- **Shipped** in nightly 284 (bf17101c); the Discord reply (101-4) is posted. Its first run lost the Mac jobs to GitHub having no Mac free; they were rerun.
- **Phone:** one line under Fix holes opens How you shot this sheet, a plain first look (DESIGN NEEDED).
- **`oracle-reader.sh`, asked on 25 December: done already**, in aebe2bf7 of 24 December. `oci iam user create` gets `--email` where Oracle wants one, and
  `update-user-capabilities` leaves only API keys on. Confirmed by reading it on main and by `bash -n`, not by another run on Alan's account. The
  line in request 106 is pinned to the first script (ca0da5ae), whose undo misses its own policy; a new undo line has to name aebe2bf7 or later.

## Requests 106 and 62: the first real runs of the two setup scripts (2026-12-24)

- **Oracle**: secrets set. The look got 404 NotAuthorizedOrNotFound: ListBootVolumeBackups also needs VOLUME_INSPECT (Oracle's policy
  reference), which the policy left out. The key of the never activated user was accepted; a refused one gets 401.
- **`oracle-reader.sh`**: asks for an email where an identity domain wants one, turns off every capability but API keys (Alan did both by hand
  first), gives both permissions, and finds its policy on a second run: `oci iam policy list` needs `--compartment-id`, and the error was hidden.
  Options read from Oracle's own command line, 3.99.1; the flow rehearsed against stand-ins.
- **Firebase**: project and key set. The run chose four phones, then 403 on Google's results bucket, which needs `roles/editor`; the
  script gives that now. Test Lab shuts down on 2027-09-30 (Google's notice in gcloud); a replacement is needed before then.
- **Oracle, green** (run 51730117676) once Alan added the permission: four backups. It also raised a false alarm, public issue 10: the look was
  written for a weekly Full, which Alan's schedule of 2026-10-09 dropped. It now asks for a backup in the last twenty-six hours and at most five.
- **Test Lab, green and empty** (run 51730120523): "Passed" on four phones, and no results from any. Test Lab makes `files/testlab` before the
  install, so `TestLoop` got permission denied, ran nothing and idled to the time limit. The files now come through `/data/local/tmp`,
  results go to `testlab-results`, a start with no scenario says so and closes, and `scripts/testlab-results.py` judges every phone's steps.
- **Play production** (run 51737993621): 403, the upload key holds "Release apps to testing tracks" only (request 80's steps); request 132. The
  same run showed a second fault: sending a build again stopped at its symbols, which Google already had, and `tee` hid it. Both fixed.
- **Request 131**: production reads 177 countries and rest of world. **Report 98**: the baseline moved on Alan's yes, two numbers, the copy kept.

## Entry 532: five things for the week (2026-12-25)

- **1, the picture check.** docs/PERFORMANCE.md has the figures and the proof: `CaptureQuality` counts where it sorted, `PortableImaging.WarpPerspective`
  shares its rows, and `CaptureRecord` times its four steps for the log's `read.capture`. The first try at the shake step was slower (27 to 30 ms
  against 8), because `Math.Abs` on whole numbers guesses its branch wrong on picture noise; `Size()` has no branch. The first comparison of the 357
  photographs called 118 different: only the width of a printed time had changed, checked on every one of the 118.
- **2, the first log lines.** `DiagnosticLog.FirstLines` is 20 seconds: until then the writer flushes whenever it has nothing left to write. After that
  every two seconds, as before. `DiagnosticsTests.ARunCutOffAtItsStartLeavesItsFirstLines`; `scripts/android-force-stop.sh` cuts a real start off.
- **3, sighters and one bull by hand.** `BullAim.SetAside` goes with `Scoring` false, which every figure already goes by, so nothing else had to learn
  it. `MarkingSession.SetAsSighters` is one step: the bulls leave their load and the bulls fired at, and a round count that included their shots
  goes down with them. A bull set aside takes every hole nearest it when the shots are matched again; one hole a bull, the rule before, would
  have handed a sighter's second hole to its neighbor. Rows and columns keep the numbers they have on the paper (`SheetReading.Lines`).
  `BullAim.ByHand` and `MarkByHand`: the found holes on that bull go, nothing is matched to it, and a second reading puts none back. An older
  GroupLab opens such a file with the bull as a printed sighter and the same figures. `SightersAndByHandTests`, and one screen test for each on
  the phone and one on the computer. The look is a plain first one (DESIGN NEEDED in for-alan.md).
- **4, the audit** (docs-sonnet read, each finding checked before it was changed): TESTING-GUIDE.md said the Mac copy was not in the Mac App Store;
  RESTORE.md said Alan checks Oracle's backups by eye and that two scripts had not been run; RELEASE-PLAN.md said nightlies stay off the Store;
  ANDROID.md now says Test Lab does not check GroupLab yet. RESTORE.md had no row for Google Play's public release and has one. No open tour-audit
  or consistency issue. Pictures were not looked at.
- **5, the launch day.** `docs/play-launch.json` holds 32 changes in nine files and the backing for 15 new sentences; `scripts/play-launch.py` puts them
  in, all or none; `play-launch.yml` asks the public page every six hours with no key and does the rest by itself. Rehearsed on a copy of the
  repository: the site built and every generated section agreed. `tests/python/play-launch-tests.py` fails when somebody edits a sentence it replaces.
  Google answers 404 for GroupLab today and 200 for a public app.
- **Request 62's fix, rehearsed on the emulator.** The first two found that the results could not be fetched: a file GroupLab Dev copies out
  could be read by GroupLab Dev alone. The third (run 51742003287) passed all 20 steps with the results fetched by adb. A fourth, on the entry's own code, ran the
  scenario twice at once, because Android made the screen again three seconds in; the loop is now taken once, and run 51747292025 passed.
- **Request 62 closed on the real phones, nightly 281.** Test Lab run 51764005997: all 20 steps passed on three real phones and one virtual one,
  read from each phone's own results, 25 holes on each and the same `result=65620ff3f590e8a8`, in 1.0 to 1.9 seconds.

## Entry 533: the consistency audit of 25 December, and Google Play's first production release (2026-12-26)

- **1, nightly 281's two changes from a report.** An attribution in `docs/release-note-corrections.json`: `suggested` 2, `asked` 0, because nightly 279
  already counted that diagnostics note. The running total goes from 26 to 28 changes people suggested.
- **The check.** `built_from_report` in `scripts/release-notes.py` follows a noticed note's "(Entry 532, 3a)" to that section's heading in the
  planning log, and refuses the note when the heading names an issue, error report or suggestion and the commit has no Reported-via. Over the last
  215 commits with notes it names one, d07cf173, the one that was wrong. It reads headings only, so a report named only in a
  section's text is still missed. A commit that is no such thing is marked `"reported": "none"`, as before.
- **Phase 0 gate record, red on 71338837 (run 51773807055, 2026-12-25 10:55 UTC).** Not the code: Windows, Ubuntu and the Windows corners passed, and
  the two macOS jobs were cancelled after 15 minutes with no step run, GitHub's note on each being "The job was not acquired by Runner of type
  hosted even after multiple attempts", for lack of Mac machines. The two were asked for again on 2026-12-26 at 05:25 UTC: the one from
  Windows' corners passed, and `macos-latest` was cancelled again at 05:40 with no step run, so that run stays red. The same gate passed whole,
  every macOS job included, on a7ed7146 (run 51903321009), whose `src`, `tests` and `ios` are identical to 71338837's. The Mac App Store run
  of 18:12 UTC (51827344691) was cancelled the same way.
- **Test Lab, red on 2026-12-25 at 22:08 UTC (run 51855254180).** Google refused it with TEST_QUOTA_EXCEEDED, "Insufficient testing quota", after
  four runs started by hand the same day; no phone ran anything. Its log also says Google shuts Test Lab down on 30 September 2027.
- **Google Play production (request 132).** Run 51902927530, 2026-12-26 05:28 UTC: Google took nightly 281, version code 281, on the internal, closed
  and production tracks in one submission, and a fresh read in the same run found it on production. The public page still answered 404 a few
  minutes later, and by 06:35 UTC it was open: `play-launch.yml` put the launch words in itself (ae891c9c) and the site published them. One of its
  README lines put a date in the Planned section, which `ReadmeTests` forbids; the line now says "open to everyone". The run before it (51901909907) hung in its first step on GitHub's machine for nine minutes and was cancelled before it sent anything.
- **Error report 100, fixed.** "Some bulls took two or more" went back to one shot a bull when pressed, because `SheetReading.PatternOf` reads the answer
  from the rule and no bull tapped is no rule. `SheetReading.Shown` keeps what the person said, on the phone's `BullsPage` and the computer's Groups section.
  Three new test cases failed before the fix and pass after it. The next commit carries this entry's correction to nightly 281's notes.
- **Error report 99, Alan's yes to both (2026-12-26).** Android's `getHistoricalProcessExitReasons` is read at each start (`AndroidPhone.RunEnds`): the log's
  `app.ended` line says how the run before ended, and a run found without its exit carries the reason in `app.unclean` and in its record's `ended`. An
  ending is matched on the process id and on being no older than the run's marker, since Android gives ids out again. Only the reason's word and its
  number are kept, not Android's free text. Test Lab's scenario opens the printer check and stays 30 seconds; `BridgeTests` walks the same steps.

## Entry 536: the consistency audit of 28 December (2026-12-28)

- **1, nightly 284's suggestion.** An attribution in `release-note-corrections.json` counts it (asked 0: the post is already counted with the fix), so the
  running total goes to 29; nightly 285's card is the same suggestion and is not counted. `release-notes.py` now refuses a commit with a fixed note
  and a new or changed one under one Reported-via until `Reported-for: fix`, `change` or `both` says which. Over the last 400 commits it names only bf17101c.
- **2, 6 and 7.** The README and the home page say Google Play wherever they said "in testing" or left it out, and the Android row says "takes how you shot the sheet".
- **3.** The Features page says HEIC was checked on Windows with two real iPhone photos (entry 531). **4.** The E and C bulls: "only a few range days".
- **5.** `nightly.yml` passes its own number to `android-emulator.yml`, so the phone pictures are dated by the build they show; today's say 285.
- **The guided demo's weekly audit (issue 11, open).** 27 pictures were looked at, 15 of the 21 changed phone combinations. On the Android emulator the result picture's
  "Sighter" tags are wrong: an empty gray pill under the first sighter, no word, and nothing under the other two (step 4 in three of its passes).
  The same step drawn headless is right, and the emulator's log says nothing. Cause not known; whether a real phone does it is not known either. Also seen:
  the step number can cover the first letter of the row it marks (step 5), and at the largest text the card can open already scrolled down.
  The Mac's part of the audit did not run: GitHub had no Mac machine.

## Entry 535: the Fix holes card, and sighters and hand-marked bulls on the picture (2026-12-27)

- **1, Row A (phone).** Under Fix holes and its hint: a card with "How you shot this sheet", the answer in the question's own words
  (`SheetReading.Answer`) and a Change button 44 or more high; the dim line under it. Shown with more than one scoring bull, as before. The row further
  down keeps the full read-back. **The computer has no Fix holes button**: its question stands in the side panel with the three answers as
  cards, the chosen one marked, so there is no place for the same card.
- **2, Marks A.** `BullLooks` (Core) says which bulls and holes look how and places each tag: straight under the ring, then further down, above
  and to the sides, never on a hole, a hole's tag or a bull's number, drawn or printed. `LookInk` draws them for the computer's picture, the
  phone's result, Fix holes and the shared picture; `ReportPicture` draws the same on the one-page report, whose caption gains the key. The
  key is also under the result's picture and in the computer's Which bull each shot belongs to block.
- **A sheet's own printed sighters look the same** as bulls set aside, since both count in nothing. With Analyze sighters on, the computer
  keeps their dashed ring and tag and does not fade them. A bull both set aside and marked by hand is a sighter.
- **Inks.** Gray #5f5f5f and blue #1a5fb8. The canvas's #1f6fd1 was 1.46 to 1 from the rings' orange-red in lightness; the darker one is 1.8,
  4.5 or more on the paper and 3 or more on black (`ThemeTests`). Each ring has a paper edge, so it reads on a black bull.
- **Kept:** a lit or chosen bull's blue comes first, and on Fix holes the other holes still dim while a bull is chosen. The shared picture and the
  report draw rings only on these two kinds of bull, as they drew none before.
- **Tests:** `BullLooksTests` (five), the phone's four pictures in both themes, the card's words and size, the computer's canvas, key and report caption.

## Entry 534: a queue for the week (2026-12-27)

- **1, phone speed.** Read off Test Lab's three real phones: judging the marks was the slowest step, and is about three times sooner on the
  computer, 795 readings of 265 sheets the same. Figures and proof in `docs/PERFORMANCE.md`; the phones' own times are owed from the first Test Lab run on a build with it.
- **2, research.** One row still said "not yet", the .NET iPhone interpreter, waiting on question 121. That was settled when build 278 ran on the iPad, so
  it is **published**: `/research/dotnet-ios-interpreter/`. The other rows are decided.
- **3a, audit.** Four findings, all fixed: the README's download table still said "until GroupLab is on the Play Store"; UPDATES.md said GroupLab's own
  sideloaded APK would update itself "later" (it has since nightly 177); STATE.md's App Store versions; the tour's result page now names the
  card of entry 535.
- **3b, the open requests.** Gone through again by entry 531's rule. None changes: each one left needs an object, a hand, a decision or a sign-in of Alan's.
- **4, error report 99.** `scripts/android-printer-check.sh` opens Check your printer as the person did and tries one cause at a time, eleven rounds;
  `android-emulator.yml` runs it alone with `only_printer_check`. **It did not happen**: nine rounds that should leave GroupLab
  running did (memory filled down to 270 MB free among them), and two real phones kept the page open two minutes. Report 99 stays open; error-reports.md has every round.

## Entry 537: Alan's queue of 28 December (2026-12-29)

- **1, the empty Sighter tag (issue 11), fixed.** On the emulator the screen itself was right; the picture GroupLab made into a file was wrong, and
  the shared picture is made the same way. Three trials there: no exception and no toolkit error; the three tags placed right; a plain pill, another
  typeface and another weight all lost their words; the same words drawn as outlines did not. The cause is the clip `LookInk.Bulls` cut to the holes: with it
  the words are lost, and with the ring drawn as the arcs no hole covers (`LookInk.FreeArcs`), and nothing else changed, all three tags have
  their word. `SighterRingTests` holds the arcs against every hole, the look against the old ring, and that nothing drawn into a file uses a shaped clip.
  Why a clip does that on Android's drawing is not known, and whether a real phone did it was not tried. Errors of the drawing toolkit now reach the phone's log (`ToolkitLog`).
- **2, the torn fibers' search.** PERFORMANCE.md has the phones' times after entry 534 (the hole stage 521 to 312 ms on the quickest, 913 to 688 on the
  slowest) and the new work: judging the marks 80 to 84 ms before and 50 to 52 after on this computer, with 270 sheets read three ways each the same.
- **3, the proof checklist.** Row 27 proven on the emulator and Done in the README; row 29's requirement corrected, because the signed APK and the Play copy
  share a package name; the other 14 read again, and none can be proven by a machine alone. 15 of the 31 are left.
- **4, approved and unbuilt:** only GroupLab Dev on the iPad (request 61); `ipad-check.py` found no iPad on the cable. No DESIGN NEEDED line.
- **5, automation.** The emulator run shares a session and the computer opens it (`scripts/android-share.sh`), which takes two steps off request 50.
  `run-start.py` now lists a reply on a public issue even when the issue is closed, tested in CI; it found one on public issue 2 that nobody had seen.
  No other step of the 18 open requests can be done by a machine: they need an object, a person, a sign-in or a decision.
- **5, the audit.** `consistency.py` found nothing. The reading found eight rows of older tables in PROOF-CHECKLIST.md that still said what this entry had
  changed; all corrected. The README, the site, the guides, the store words and the release notes agree with each other.

**Worth an article?** The clip losing the words could save another developer a day, but the cause inside the toolkit is not known, so not yet.

## The archive

Older results, whole and unedited, banded by the entry they belong to. Nothing here is ever deleted.

- [`docs/notes/archive/results-026-050.md`](notes/archive/results-026-050.md), entries 026 to 050, 16 section(s).
- [`docs/notes/archive/results-051-075.md`](notes/archive/results-051-075.md), entries 051 to 075, 10 section(s).
- [`docs/notes/archive/results-076-100.md`](notes/archive/results-076-100.md), entries 076 to 100, 6 section(s).
- [`docs/notes/archive/results-101-125.md`](notes/archive/results-101-125.md), entries 101 to 125, 26 section(s).
- [`docs/notes/archive/results-126-150.md`](notes/archive/results-126-150.md), entries 126 to 150, 15 section(s).
- [`docs/notes/archive/results-151-175.md`](notes/archive/results-151-175.md), entries 151 to 175, 25 section(s).
- [`docs/notes/archive/results-176-200.md`](notes/archive/results-176-200.md), entries 176 to 200, 23 section(s).
- [`docs/notes/archive/results-201-225.md`](notes/archive/results-201-225.md), entries 201 to 225, 21 section(s).
- [`docs/notes/archive/results-226-250.md`](notes/archive/results-226-250.md), entries 226 to 250, 25 section(s).
- [`docs/notes/archive/results-251-275.md`](notes/archive/results-251-275.md), entries 251 to 275, 27 section(s).
- [`docs/notes/archive/results-276-300.md`](notes/archive/results-276-300.md), entries 276 to 300, 23 section(s).
- [`docs/notes/archive/results-301-325.md`](notes/archive/results-301-325.md), entries 301 to 325, 15 section(s).
- [`docs/notes/archive/results-326-350.md`](notes/archive/results-326-350.md), entries 326 to 350, 17 section(s).
- [`docs/notes/archive/results-351-375.md`](notes/archive/results-351-375.md), entries 351 to 375, 21 section(s).
- [`docs/notes/archive/results-376-400.md`](notes/archive/results-376-400.md), entries 376 to 400, 30 section(s).
- [`docs/notes/archive/results-401-425.md`](notes/archive/results-401-425.md), entries 401 to 425, 26 section(s).
- [`docs/notes/archive/results-426-450.md`](notes/archive/results-426-450.md), entries 426 to 450, 27 section(s).
- [`docs/notes/archive/results-451-475.md`](notes/archive/results-451-475.md), entries 451 to 475, 35 section(s).
- [`docs/notes/archive/results-476-500.md`](notes/archive/results-476-500.md), entries 476 to 500, 22 section(s).
- [`docs/notes/archive/results-501-525.md`](notes/archive/results-501-525.md), entries 501 to 525, 32 section(s).
- [`docs/notes/archive/results-526-550.md`](notes/archive/results-526-550.md), entries 526 to 550, 2 section(s).
- [`docs/notes/archive/results-milestones.md`](notes/archive/results-milestones.md), the milestone work, before results were written per entry, 145 section(s).

## Entry 538: adjustments as an angle and as a length (2026-12-30)

- **What it says now.** One shared form, `UnitSettings.Adjustment`: "1.15 MOA left (1.200 in at 100 yd)", the angle first in the scope's unit, the length in
  the person's inches, centimeters or millimeters at the sheet's own distance. The clicks stay where they were.
- **Where.** The line saying what to dial (`ZeroWords`), so the computer's analysis, the sighters' correction and the full PDF report; the phone's two zero rows
  (`AnalysisPanel`); Zero from this group on both; the zero offset carried into Ballistics; the correction for the rifle's own zero distance and the one
  carried to another distance, each with the length at that distance. A shared picture's "Center" line, which gave a length only, now has the angle too.
- **Already had both, unchanged:** the analysis's "On the paper" and "Scope" columns, the one-page report's center row and Point blank's zero.
- **Has no adjustment to show:** Compare loads (it shows where each center sits), the everything export and the shot CSV. The phone's dope table keeps
  its angle and clicks: it is a table by range, not a group's adjustment, and five columns fill the screen.
- **No distance:** nothing is guessed, and the words are the ones it had: there is no angle to show, so the length on the paper stands alone.
- **Found on the way:** on the phone, a scope in shooter's MOA had its zero rows and clicks in true MOA. They are now in SMOA. Those rows also give MOA to two places, as every
  other screen does.
- **Tests:** `Entry538Tests` checks the length against the angle at the distance, worked out from each unit's definition, for MOA, mil and SMOA in both unit systems.

## Entry 539: disk, Git's upkeep, the backup's gap and the screenshots (2026-12-30)

- **1, Git.** The newest backup said ok and no Git process ran; the three empty locks are in `grouplab-trash/2026-12-30/`. `git gc`, ordinary settings: `.git` 5,174 MB to
  2,719 MB, 22,618 loose objects to none, 108 packs to 2; `git fsck --connectivity-only` found nothing missing. `automation-report.py` now says when `maintenance.lock` or
  `index.lock` is over a day old, each week and at the start of every run.
- **1, the 53 branches** ahead of `origin/main`: 20 are in it by the same patch or the same file contents, 32 only by a commit of the same title whose contents
  differ, and `ios-xcode27-trial` not at all. None deleted (request 135).
- **2, the backup.** `grouplab-range-2026-09-20`: 67 files, 218 MB, none with a second copy, compared by hash with both repositories' history and every backed-up folder. In
  `SOURCES` and RESTORE.md. The nightly job, run by hand on 31 December at 07:52 UTC, says ok (4,600 MB), and its uploaded manifest lists all 67, each matching the disk. Others with files that have none: `grouplab-crashreports` 103, `grouplab-site` 62, `grouplab-research-drafts` 25, `grouplab-logs` 3 (request
  135). `grouplab-discord`'s are in `grouplab-crash-reports`; `grouplab-donor-pack`'s are in the repository.
- **3, `bin/alt`.** 246 MB of scratch to the trash, 4 MB left. `cleanup.py` now moves there whatever nothing has written to for seven days.
- **4, the screenshots, a proposal only** (request 134). 880 MB of pictures stored in 44 days, 600 a month; one set a week would have stored 239. The guide's PDF is 23 MB in Git's
  own packing, not the 0.27 GB its versions add up to.
- **Tests:** five more in `tests/python/backup-tests.py`, 36 in all.

## Decision log

One line per method choice where there was a real alternative: what was rejected, and why.

- **M0: `markerSize` is 8 modules, over the brief's 10.** TARGET-SCHEMA.md section 3.7, the renderer and FIDUCIAL-DECISION.md all put 8 modules in `markerSize`; 10 would print the wrong modules and two of the five sheets would not render.
- **M0: quiet zone of two modules, over a fixed 10 dmm.** It keeps each marker in the proportion FIDUCIAL-DECISION.md settled at 0.5 mm, so only the module scale changes.
- **M0: `GL-CF25-LTR` as printed, over the 454 dmm sighter gap of the pending geometry change.** The 0.5 mm sheet is then the Phase 0 sheet by identifier, which makes it the sweep's control; the sighter geometry does not bear on the module floor.
- **M0: each sheet's lattice derived at its own footprint, over forcing the 0.5 mm lattice onto all five.** The derivation rule is the format's, and an explicit lattice would be a different fiducial scheme; the count difference is handled at measurement by registering from the shared positions.
- **M0: a footprint parameter in `tools/layout/layout.py`, over a C#-only generator.** CONTRIBUTING.md makes the layout tool the authority; the C# derivation is checked against it marker for marker, and `layouts.json` is byte-identical with the parameter at its default.
- **M0: sheets named by module, frozen by identifier once printed.** Names a person can match to a printout while the set is live, and the entry 11 rule when it becomes a measurement input.
- **M1: the cross-section as a tangent angle integrated along arc length, over a height function of page position.** Integration makes the page-to-sheet map an isometry by construction; a height function stretches the sheet wherever it slopes.
- **M1: a cubic tangent angle, three coefficients, over five.** The brief's lower bound; noise-free recovery is exact at every bend swept, and each extra coefficient is more bend for noise to fit.
- **M1: corner residuals in image pixels, over page dmm.** A detector's corner error is a pixel quantity; reclassification and selection stay in page dmm so the Phase 0 distances mean what they meant.
- **M1: six starting ruling angles, over a single start.** The ruling angle has no gradient until the sheet bends, so one start can settle on the wrong family.
- **M1: focal length refined from the brief's EXIF estimate, over fixing it at the estimate.** Starts from 0.55 to 1.80 times truth all refine to within 1.4 percent; a fixed wrong focal length leaves the pose unable to reproduce even a flat sheet's homography.
- **M1: reclassify every corner at 12.7 then 2.54 dmm, over 2.54 only.** The rendered 1.00 in bow: 96 of 136 corners and a fail, against 136 and 0.00040 in.
- **M1: an F test at p = 0.001 for keeping the bend, over always fitting it or a fixed residual threshold.** Always fitting doubled a flat sheet's worst bull; a residual threshold would depend on scale and marker count, which an F test does not.
- **M1: synthetic corner noise from `main_flat1`'s residual, 0.52 px per axis, over the 0.16 px a clean render gives.** The render's figure would flatter the model; the flat frame's includes whatever its flat model left, so it is a ceiling.
- **M1: a forward-difference Jacobian, over analytic derivatives.** Fourteen parameters, and noise-free recovery to under 0.00001 in shows it is accurate enough.
- **M1: a bull whose edge profile has under 3 or over 4096 samples fails with a reason, over clamping the sample count.** A clamped count would still sample a mapping already known to be degenerate and report a centre from it.
- **M1: one starting focal length per joint fit, the EXIF candidate with the lower alone-fit residual, over the group median or a vote.** Four of the seven 2.2 mm frames carry one 35 mm equivalent and three the other, so a median or vote decides by frame count. Measured on those frames the choice does not matter: the costs are 0.1 percent apart and the fitted results are identical from either start.
- **M1: the joint-fit lens key left as focal length and f-number, with the table frames reported rather than regrouped.** Entry 6 settled the key, and regrouping after seeing these frames degenerate would be fitting the method to them.
- **M1: the lens held on the mounted frames was fitted flat and shared on the camera's flat frames, over the median of Phase 0's per-frame lenses or a fit on the full-marker bent frames.** A flat frame has no bend for the lens to absorb, a median breaks the pairing of k1 and k2, and a bent frame is the absorption being tested.
- **M1: the leftover-shape diagnostic on two terms, curvature along the rulings and a saddle, over a saddle alone.** A twist is a saddle only in the truth's rulings: the synthetic fit turned its rulings to 72 degrees, and in turned rulings a saddle is a difference of squares, half of which the bend absorbs.
- **M1: the real-frame lens run written and started before the sweep's numbers were read, over adjusting it to them.** Brief section 3.3's rule applied a second time.
- **M1: M1.2's "at random" marker rows relabelled as the first markers in raster order, over re-running them at random.** The label was wrong and the numbers right, and they are cited in entry 13; M1.7's sweep carries a random coverage of its own.
- **M1: corner quality placed on the sweep by a robust sigma over all corners, over the RMS of the kept corners.** The kept corners are truncated at 2.54 dmm, and their RMS stays between 0.9 and 1.2 px from 1 px of noise to 5.
- **M1: joint fits keyed on physical focal length, f-number, 35 mm equivalent and image size, over the equivalent and image size alone.** Entry 16 section 2 asks for the pixel geometry; the equivalent alone would join the cropped table frames to the main camera, which shares their 23 mm and their image size but not their distortion.
- **M1: the general developable surface as folds along turning rulings 10 dmm apart, over a smooth parametrisation of a tangent developable.** Rigid strips keep the isometry exact for any turn and reduce to the cylinder, within 0.018 dmm, when the rulings do not turn.
- **M1: a general surface whose rulings cross inside the page is undefined, over letting it fold through itself.** No sheet of paper takes that shape, and a fit that could reach it would report a shape that cannot exist.
- **M1: the minimiser takes a backward difference, and holds a parameter, at an undefined boundary, over a smooth barrier penalty.** The change leaves every fit that never meets the boundary unchanged, which the cylinder's raw rows confirm; a barrier would change every general fit's cost.
- **M1: stopped at the general surface with its joint fit unconverged and its alone fits as the measurement, over constraining its turn on weakly bent frames.** Entry 16 section 5 stops at the general developable surface, and a constraint would be a further model decision.
- **M1: one frame at a time by default, over the joint fit.** A user photographs one target at a time, the lens barely matters (M1.7), and sharing a camera cost `main1` a factor of two; the joint fit stays behind `--joint`.
- **M1: fewer than eight kept corners select the plane, over the bend.** Less evidence has to mean fewer parameters; the old default preferred the model with more.
- **M1: the correlation diagnostic on per-marker mean residuals between neighbouring markers, with a permutation null, over corner pairs or a variogram.** Corners of one marker share their detection and would read as structure that is not the sheet, and a permutation test needs no model of the noise.
- **M1: the mounted gate left at 0.005 in and recorded as open, over a separate looser gate.** Entry 17 section 2: the error budget argues for 0.003 to 0.005 in, and a number chosen after seeing the results is not a gate.
- **M2: morphology and blob extraction behind the imaging backend, the arithmetic, filters and measures in Core, over the whole primitive in Core or the whole primitive in the backend.** Core keeps no OpenCV dependency, and the port can be checked against the survey step by step because the backend calls are the survey's own.
- **M2: the baseline compared through the survey's own roll-up band, 0.15 to 0.55 in, over the detector's 0.60 in.** The survey's tables were computed through that band, and two detected holes fall between the two.
- **M2: render-and-difference opens with a 0.012 in disk, over the survey's 0.032 in.** After differencing only registration slivers remain to remove, and the survey's disk erased thin rims around pale cores, which were both detectors' misses.
- **M2: each bull's cell aligned to the observed image by phase correlation, over trusting the registration or opening wider.** The rings are fiducials already printed, and a wider opening would bring back the faint-hole misses.
- **M2: rim closure recorded and not gated, over a threshold between arrowheads and holes.** The two overlapped on synthetic sheets, and the synthesis draws no C-shaped rim, the case the signature exists to tolerate.
- **M2: merged neighbours split at an elongation of 1.45 by two-means, over refusing them as too large.** Refusal lost both holes of a pair; a split reports two and flags them.
- **M2: the oversized flag against the sheet's median, over a calibre size window.** The synthetic sheet carries no calibre; the median's failure when every bull holds a pair is reported.
- **M2: the synthesis calibration stopped at four iterations with its gaps reported, over iterating until it matched.** Each iteration moved one quantity at the cost of another, and the gaps' direction says which way the recall errs.
- **M2: thresholds set on seeds 1 to 3 and the gate read on seeds 1001 to 1003, over one seed set.** A threshold read off the seeds it is gated on is fitted to them.
- **M2: truth matched nearest pairs first within 0.15 in, over an optimal one-to-one matching.** Scoring should not share the rule of the assignment it is used to evaluate.

- **M3: special functions written for the engine, over a numerics package.** Nothing may be installed, and section 15.3's 1e-12 needs control of every step: the incomplete gamma prefactor through R's deviance form, and every upper tail computed as a tail.
- **M3: CorrNormal CEP through a trapezoid rule over angle on the Hoyt CDF, over Imhof's integral or a series.** The integrand is smooth and periodic, so the rule converges geometrically and matches shotGroups' hit probabilities to 1e-15.
- **M3: the minimum-volume ellipse by Khachiyan's algorithm at shotGroups' 0.001 tolerance, over an exact solver.** Section 15.3 says to match the tolerance or expect disagreement; at the package's tolerance it agrees to 3e-13.
- **M3: range statistics from ten groups per replication with running means, over simulating each group count separately.** Every cell keeps its full 10 million independent replications at a fifth of the cost of fifty-five groups.
- **M3: quantiles from 8,192-bin histograms, over storing ten million values per cell.** One bin is 7.3e-4 of the mean against a 5e-3 tolerance, and 65,536 bins ran three times slower for no measurable gain.
- **M3: the table read between rows by R's fmm spline on shotGroups' own grid, over simulating every n or interpolating linearly.** At n = 92 the spline reproduces shotGroups, and linear interpolation is 4.8e-5 off.
- **M3: a key held back only on evidence checked key by key, over excluding by dataset or loosening a tolerance.** The point of aim is detected from the fixture's own two centres, a Monte Carlo p-value by being an integer over 9999, and a disputed CEP by not being a root of its own distribution.
- **M3: the Fligner-Killeen statistic at 1e-10 relative, over 1e-12.** It subtracts n mean^2 from a sum of squares of up to 530 normal-quantile scores, which costs about three digits; the worst difference is 2.4e-12.
- **M3: the flyer expectation as an integral, over section 10's alternating binomial sum.** At 25 shots the sum's terms reach 5.2 million with alternating signs; the integral has no cancellation.
- **M3: the pre-pooling guard as pairwise F tests with Holm's adjustment, over Bartlett's test of homogeneity.** Section 11 names section 8.1's F test, and section 8.4 names Holm for its family.
- **M3: the engine's own xoshiro256** generator for resampling, over the runtime's Random.** Section 6 requires a recorded seed to reproduce an interval exactly, and the runtime does not promise its stream across versions.

- **Entry 20: bull centres from ring fits confirmed by centre dots, over the survey's annulus matched filter.** Holes break the rings and the scan's rings carry light stripes, so neither survives as a clean blob, while the dots do; the dot centroids are kept beside the ring centres and agree to a median 0.0019 in.
- **Entry 20: grid orientation found from the bulls, over trusting pixel order or reading EXIF orientation.** The photograph's pixels are stored a quarter turn from upright; lattice phase and the sighter line's 0.2-pitch offset place the grid whatever the storage, and an unmirrored layout picks the column direction.
- **Entry 19: the hole detector run on the whole photograph and on the registered sheet, over the whole photograph only.** Untuned on the whole frame it finds nothing, which is the finding; the sheet-only run shows what registration would let the same primitive do, and is labelled as that.

- **M4: the marking screen and the correction screen as one screen over one model, over a separate manual mode.** Entry 21 section 3 and DESIGN.md section 13 describe the same interactions; one immutable model gives both undo and a test surface that needs no window.
- **M4: the image shown from the pipeline's own OpenCV decode, over Avalonia's decoder.** The two can disagree about EXIF orientation, and a mark must land on the pixels the statistics and the detector use.
- **M4: the image sized by its decoded pixel grid, over the bitmap's size.** The bitmap's size follows the file's DPI tag; the headless test showed marks scaling with it.
- **M4: the UI built in C#, over XAML.** Avalonia 12 compiles bindings by default and the screen is one window; code keeps every control's wiring in one place a reader can follow.
- **M4: a headless test through the platform's pointer input, over calling the model directly.** It caught two faults that would have reached a person, which the model tests could not.
- **Entry 24: a dispersion figure withheld below five shots, over printing it with a warning.** A warning beside a three-decimal headline is what Alan read past; the count and the centre offset stay, because they are exact at any count.
- **Entry 24: each interval labelled with its exact coverage, over removing the c4 correction from the endpoints to make them 95 percent.** Brief section 5 has GroupLab match shotGroups' intervals; stating their coverage keeps that and stops the label from lying.
- **Entry 24: extreme spread's interval in the form that covers the expected spread, over shotGroups' `getRangeStat` form.** The latter covers 84.7 percent at two shots; entry 23 section 1 says to stay exact where shotGroups is not, and the harness still checks its form.
- **Entry 26: rotation as a view property of the marking state, over rotating the decoded pixels on load.** Rotating pixels changes the frame every saved position is in; a view property moves no mark, gives undo for free and reopens as it was left.
- **Entry 26: the stored pixel frame as the canonical frame, over the upright displayed frame.** It is the frame M4.1 files were already written in, so version 1 migrates without moving a mark, and it can be checked against the file itself.
- **Entry 24 section 5: the hole-size flag at nominal plus 0.132 in, over a ratio of the calibre.** Section 3.5 found the hole deficit roughly constant in absolute terms rather than proportional.
- **Entry 25: one application-wide unit setting, over a unit dropdown beside each input.** Entry 25 section 1 asks for it, and a setting that every figure obeys cannot leave one figure behind in inches.
- **Entry 25: "mil" as the milliradian, over the 6400 NATO mil of section 12.5's table.** Turrets are marked in milliradians; offering the NATO mil under the same name is the dialling error entry 25 warns about.
- **Entry 25: lengths and distance stored in inches whatever the setting, over storing in the unit the user worked in.** A file then means the same on every machine, which the test asserts by writing one marking under both settings.
- **Entry 25: printing through the system's PDF print command, over drawing pages to a printer from the application.** Avalonia has no printing API and nothing may be installed; the PDF is the path that already works, and what it cannot control is said on the screen and on the sheet.
- **Entry 25: the actual-size note as a render option, on in the print screen and off by default, over adding it to every render.** Phase 0's pages and the gates measured on them stay item for item as they were.
- **Entry 25: `/PrintScaling /None` in every PDF GroupLab writes, over only the print screen's.** A sheet printed from the command line is measured the same way and deserves the same request.
- **Entries 22 and 27: the scrubber in C#, over running `scrub_exif.py`.** Its library is not installed and nothing may be installed; the C# version follows the script's policy, keeps digital zoom for entry 27, and also removes XMP and trailing data, which the script leaves.
- **Entry 27: triage by decoded markers, holding rather than refusing what fails it.** Markers are the check the application already has; a held file costs a person one look and an `--accept`, where a refused one would need resubmitting.
- **Entry 22: the committed-image guard names the 16 photographs with GPS, over failing the suite until history is rewritten.** The rewrite is a decision for question 13; a named list keeps the suite green without letting a seventeenth image in or letting the list go stale.
- **Entry 28: rebuilding the aimed coordinates from the shot and a recovered aim, over excluding the four Fligner-Killeen keys as a known difference.** The rebuild reproduces R's doubles and all four statistics to 5.5e-13, so the gate checks something true rather than recording a gap; regenerating the fixtures at full precision would make it unnecessary.
- **Entry 28: a stated digital zoom of 0 read as 1 in the lens key, over keeping the tag's value.** The EXIF standard defines 0 as digital zoom not used, which is the geometry of 1, and every Pixel photograph in `scans/mounted/` states it.
- **Entry 28: refusing a `meta.json` whose opt-out field is missing, over treating it as false.** A missing opt-out is unknown, and publishing on unknown consent cannot be undone.
- **Entry 33: `grouplab analyze` composing `AutomaticMarking` and `GroupAnalysis`, over a separate pipeline for the command line.** The screen and the command then run the same code, so a fault found by one is fixed in both, which is how the sighter fault reached the marking screen's fix.
- **Entry 33: a printed sheet analysed even when its definition fails today's validator, over refusing it.** Validation decides whether to print a sheet; a sheet already on paper is what it is, and refusing it would make every Phase 0 sheet unanalysable.
- **Entry 33: `--target` required, over guessing the definition from the image.** Nothing reads the printed identifier or codes yet, and the built-in definitions share marker ids.
- **Entry 34: two of the owner's photographs held, over publishing all 28.** A screenshot and a messenger download cannot show who took them. Publishing someone else's photograph under GPL-3.0 cannot be undone, and holding one until Alan confirms costs nothing.
- **Entry 34: a donated submission whose files were all held published as a provenance record alone, over leaving it out.** The record shows that a consented submission arrived and why none of it is published, which is the question a contributor would ask.
- **Entry 34: a separate `publish-owner` path, over running the owner's photographs through `intake`.** Intake requires a consent record, and entry 34 section 2 rules out inventing one.
- **Entry 35: a missing camera make alone is enough to hold a file, over requiring a copy's file name as well.** Entry 35 section 1 calls the make the stronger signal. A person can still accept a held donated file by name, so a false hold costs a look, and a false publication cannot be undone.
- **Entry 35: an edited phone copy that keeps its camera metadata, the four `~2` photographs, not held.** The rule is about lost camera geometry. Those copies keep their make, model and focal length, and nothing in entry 35 asks for more.
- **Entry 37: a submission whose consent cannot be read withholds its files' hashes, over ignoring it.** The rule exists because publishing under ambiguous consent cannot be undone, and an unreadable `meta.json` is the most ambiguous consent there is.
- **Entry 37: a file held for a consent conflict cannot be accepted by name, unlike a file triage holds.** Triage is a judgement about usefulness that a person can overrule; an opt-out is the contributor's decision, and only the contributor can change it.
- **Entry 37: the two conflicted submissions not published even as provenance records.** Publishing a record of a submission whose consent is in question, with its answers and credit name, waits for the contributor's answer as the photographs do.
- **Entry 36: `DFdistr` left at its committed version, over committing a JSON whose numbers are strings or editing `sg_distr.R` here.** Nothing reads it, `tools/` is the authority and planning's to change, and a fixture committed in a broken shape would be read as correct later.
- **Entries 39 and 40: any unassigned shot on a sheet of several scoring bulls withholds every figure, over quoting the assigned shots alone.** Leaving shots out without saying so would be a different wrong number, and the sentence in their place tells the user exactly what to do.
- **Entry 40: a tap on printed ink placed where it was tapped, with a note, over snapping onto the ink and naming it.** The centre of a printed stroke is never the answer, and a tap placed where the user put it is at worst as wrong as the user.
- **Entry 39: a moved shot follows its nearest bull unless the user assigned it elsewhere, over keeping whatever bull it had.** A shot dragged across to the next bull is almost always a correction of position, and a deliberate reassignment is recognisable because it differs from the nearest.
- **Entry 39: an impact placed by press, drag and release, over click, drag, click.** It is one gesture with a finger or a pointer, and a plain tap still places a shot.
- **Entry 42: a text colour below 4.5:1 moved along its own hue, over changing which role the text takes.** Section 2 says so. The contrast is measured on the three surfaces text sits on, not on the sunk image area, which carries marks. Counting the image area too would have pushed light `faint` almost onto `dim`, erasing the difference between the two.
- **Entry 42: styles rebuilt when the theme changes, over binding each control to a theme resource.** The shell is built in code, and rebuilding one style set keeps every colour decision in `AppStyles` and `Tokens` rather than spread across every control.
- **Entry 42: a unit left at its figure's size for now, over splitting the figure text.** The existing tests read that text, and section 1 requires them to pass unchanged.
- **Entry 42: mark labels in light text on a dark plate, over text in the mark's colour.** The mark's colour as text could not be read on the first screenshots, and the colour survives as a bar beside the number.
- **Entry 41: image facts from the metadata GroupLab already reads, over reading the further facts section 2 permits.** Bit depth, lens model, ISO, exposure and a count of EXIF tags would each mean reading more of a photograph's metadata for the sake of a log, which is the step the rule exists to stop.
- **Entry 41: the directory named in symbols on the first log line, over the resolved path.** Section 3 asks that the first line report where the log is, and section 3 also forbids a path. `%LOCALAPPDATA%\GroupLab\logs` satisfies both.
- **Entry 45: `last_action` as the name of the last event logged, over a separate list of action names.** Every user action already writes a stable event name, such as `print.select`, and a second list would drift from it.
- **Entry 41: Send saves the package before sending, into the log directory when the user has not saved it.** Section 7 says the zip is kept if sending fails, and the only way to guarantee that is for it to exist before the attempt.
- **Entry 41: a crash record not rewritten when a second crash lands in the same second of the same process.** The receiver's name pattern leaves no room for a counter, and the first crash is usually the cause.
- **Entry 46: an alert ring at the measured size on a flagged hole, over every impact ring at its measured size.** The size check reads an extent only for a dark region on paper, so a measured ring for every shot would silently fall back to the calibre on ink and on a dark backer. Every ring stays comparable, and the one that disagrees shows by how much.
- **Entry 35 section 6 item 3: the definition from the sheet's QR codes, over choosing among definitions by registering against each.** A frame that passes its CRC names one definition. A registration that fits well against the wrong definition is possible, because the built-in definitions share marker ids.
- **Entry 35 section 6 item 3: refuse and ask when the codes do not settle it, over falling back to the nearest match.** Eight of the 37 Phase 0 images are not identified and fall back to naming the definition. A wrong definition would produce a plausible wrong group.
- **Entry 35 section 6 item 3: the frozen Phase 0 definitions shipped beside the application, over the live library only.** The sheets already printed carry the frozen identifiers, and the print screen's list does not show them.
- **Entry 37 section 5: no size recorded for a note with no unit, over assuming inches.** Every size in the first notes had its unit, and a wrong assumption is a scale error of 25.4 or 2.54 times, which the marking screen could not detect.
- **Entry 37 section 5: the stated size offered in the rectangle prompt, over setting the scale from it.** The size is the sheet's, and only a person can say which corners are the sheet's and which side was tapped first.
- **Entry 37 section 4: the scrubber's keep list left as entry 29 set it, with `LensModel` reported rather than added.** Adding a field to what is published is a publication decision, and the lens grouping does not need it.
- **Entry 46 section 3: the count line replaces the "Placed:" line, over keeping both.** They carried the same three numbers, and the one planning asked for sits above the figures where it is read first.
- **Entry 35 section 6 item 2: the gate record workflow left failing on Linux and macOS, over passing within a tolerance.** Entry 32 section 3 asks for byte identity or an explained difference, and choosing a tolerance that makes the difference pass would be choosing the gate.
- **Entry 47: double resolution tried second, over a capability fallback.** The WeChat module is present in the runtime packages for all three platforms. The failures were detection on code modules under five pixels, which only a larger working image can help.
- **Entry 47: resolutions past 8000 px skipped, over trying every one.** Doubling a 600 DPI scan cost 52.7 s and gave nothing the scan did not, and the bound lost no image on the sweep.
- **Entry 47: identification counted per platform in the gate record workflow, over a per-platform expectation in the unit tests.** No count is known yet for Linux or macOS, and an expectation written before measuring would be a guess.
- **Entry 48: Linux's gate record difference explained and left red in the workflow, over a Linux reference record or a rule that passes it.** Making the job green needs either Linux's own records committed as its reference, or a rule about which differences pass. The first adds about 12 MB and the second is a gate written after the results, so the choice is planning's.
- **Entry 48: the owner corpus republished from the originals through `publish-owner`, over editing the published files.** Every published file still comes from the one scrubber, and the 13 files without a lens model reproduce byte for byte, which shows nothing else changed.
- **Entry 49 section 1: the printed tables committed as Windows text files, over comparing the platforms with one another inside one run.** A committed reference fails a single platform's job on its own, and it states in the repository what the record is.
- **Entry 49 section 4: the README's platform guard requires equality with the CI matrix, over naming at least as many.** A README naming a platform CI does not build would be false in the other direction.
- **Entry 49 section 2: the marker sort held for question 15, over committing it with regenerated records.** It changes committed evidence and a benchmark the Phase 1 surface work is measured against, which entry 49 did not foresee, and the question file exists for a measurement that contradicts what was written down.
- **Entry 52: every record regenerated twice under identical code, without the sort and with it, over comparing the sorted run with the committed records.** Five records were already stale, and comparing against them would have credited their changes to the sort.
- **Entry 52: tables from fits no command reproduces left as measured and marked, over updating the columns that can be regenerated.** Half a row regenerated disagrees with its other half and with the conclusions written beneath the table.
- **Entry 52 section 3: reordering applied at the homography fit, over shuffling the detector's output.** The sort puts any shuffled detection back in order, so only a shuffle after it measures the registration's sensitivity to order.
- **Entry 52 section 3: the edge fit's leave-one-out run from the converged pass's start, over rerunning the whole locator per point.** It isolates one point's weight in the fit; rerunning the locator would also move the rays and confound the two.
- **Entry 49 section 2: the journal replayed by call order, with the image hash reported beside it, over looking each detection up by its image.** A platform whose raster differs would match nothing and replay nothing, and the rerun exists to hand it Windows' corners anyway.
- **Entry 49 section 2: only the two measurements whose tables differ replayed, over all eight.** The other six already print identically on macOS, so replaying them could only repeat what the gate record shows.
- **Entry 58 section 4: the opt-out's second key is what a file scrubs to, over the decoded pixels.** It collapses the four re-exports to one value as a pixel hash would, and it keeps a consent mechanism inside `GroupLab.Core`, which has no image decoder and whose tests run on every platform.
- **Entry 58 section 3: either key alone withholds, over requiring both.** The same reasoning as entry 37 section 1's two opt-out signals: redundancy is the point, and publishing under ambiguous consent cannot be undone.
- **Entry 55 section 3 item 1: the counts recorded in the stage record and in `grouplab measure --json`, over the committed spike records.** A field in the spike records would regenerate thirteen of them and move the gate record's raw comparison, for a diagnostic that changes no figure anybody reads.
- **Entry 55 section 3 item 1: a ray counted as marginal within a tenth of the crossing threshold on either side, over counting only the rays that failed it.** A ray that just cleared the threshold is as easily flipped by the image as one that just missed it, and the tenth is the convention the leave-one-out already uses for the rejection limit.
- **Entry 61 section 3: no catch added for `PlatformNotSupportedException`, over adding one defensively.** The runtime throws `Win32Exception` for a verb off Windows, so a catch for the other would assert a behaviour that does not exist and would outlive anybody who remembers why it is there.
- **Entry 64: the working tree left alone, over running the fix as written.** Nothing differed, so the command would have been a no-op dressed as a repair, and running it would have left a false record that something was cleaned.
- **Entry 61 section 5 item 2: the tarball built on `ubuntu-latest`, over pinning `ubuntu-24.04`.** Pinning would freeze the glibc floor deliberately and freeze it silently apart from the test matrix, which tracks `ubuntu-latest`; printing the release it built on keeps the day they diverge visible, which is what entry 63 section 2 asks for.
- **Entry 61 section 5 item 2: the step fails when the native imaging library is missing, over shipping whatever publish produced.** A tarball without `libOpenCvSharpExtern.so` installs, launches, and then cannot detect a marker, which is a failure that arrives late and in front of a user rather than in CI.
- **Entries 65 to 69: the concept image left uncommitted, over committing a second copy.** The committed `docs/figures/screens/assignment-editor.png` is the same picture pixel for pixel, and the copy would add 481 KB and a content-credential block to the history for nothing.
- **Entry 65 section 4 step 2: wording that names no platform, over "on Linux".** The branch it describes runs on macOS as well.
- **Entry 70 section 3: a moved shot recorded as the difference from the bull detection gave it, over a list of notices appended at each edit.** The difference is derived from state, so undo, redo and a shot moved back all keep it true without bookkeeping, and it stays visible for as long as it stands rather than until the next edit.
- **Entry 70 section 3: the counts rule falls back to the nearest free bull, over the nearest of all bulls.** A bull a person has decided is not available to the matching in either mode, so the two methods differ only in whether the matching is forced.
- **Entry 70 section 6: three status states, over styling only the failures.** Success needs its own colour for the same reason alert does: a line that reads the same whether it worked or not teaches people to stop reading it.
- **Entry 74: pinning read from `BullChosen` alone, over `Corrected` or a chosen bull.** A shot becomes corrected when it is moved or marked not a shot, and neither of those chooses a bull.
- **Entry 73 section 1: a shot's pool is its nearest bull's, with the margin still measured to every bull, over a pool chosen by page region.** The sheet already says which bulls are sighters, and nearest-bull is the rule's own fallback; a region would be a second geometry to keep in step with every definition.
- **Entry 73 section 1: the overall method reported as nearest-bull when either pool fell back, over reporting the scoring pool's.** Reporting one-to-one would hide that a pool stopped being matched, which is the thing section 13 says must be said; the reason names each pool.
- **Entry 73 section 5: no mark size invented when no calibre is set, over drawing a nominal diameter.** A ring at a made-up diameter reads as a claim about the bullet, which is the kind of implied fact section 2 rules out.
- **Entry 73 section 7: the interval labels left at their exact coverage, over matching them.** Entry 24 decided the label states the coverage the interval actually has.
- **Entry 71: intake run on a copy without the unlisted scan, over adding the scan to the manifest.** Whether the consent covers the scan is the contributor's question, and the submission as received is left as it is.
- **Entry 71: the worst bull reported beside the worst clean bull, over the worst bull alone.** On a shot sheet the holes cut the rings of the bulls they hit, and separating the two shows the error is registration.
- **Entry 76 section 4: the printed name reverted, over landing it with a box that covers both captions.** On a sheet already printed the wider box hid a real hole, and the analyser cannot tell which caption a sheet carries; where the name goes is question 16.
- **Entry 76 section 4: detection cancelled at checkpoints between stages, over interrupting a stage.** A stage stopped halfway leaves nothing a person can use, and the checkpoints are where the work can be dropped cleanly.
- **Entry 76 section 4: a moved shot drops its measured diameter, over keeping it.** The measurement described the point the detector chose, and a ring at that size around a point a person chose would claim a measurement nobody made.
- **Entry 76 section 1: the aspect's null integrated exactly, over a simulated table.** The density has a closed form for every n, so there is no table to extend or to seed.
- **Entry 76 section 2: the two split detections merged at their midpoints for the re-run, over the pipeline's figures or hand-picked positions.** The pipeline's figures count one hole twice, and the midpoint uses only what the pipeline found, which is the question entry 76 asked.
- **Entry 75: a shot with no bull named "unassigned, at x, y" in the list, over "unassigned" alone.** Two such shots would otherwise read the same, and the position is a fact the screen has, not an order.
- **Entry 77 section 3 item 1: a blob counted as swallowed only when it passed every shape filter, over every blob centred in a zone.** Printed matter leaves residue that the size and shape filters refuse anyway, and counting it would bury the one number that means a hole may have been lost.
- **Entry 77 section 3 item 2: the check made standing by an artwork fingerprint test, over running the corpus inside the test suite.** The corpus takes minutes and its counts differ by platform. The fingerprint is fast and exact on every platform, and it forces the comparison to be run where it can be.
- **Entry 77 section 3 item 2: the committed corpus punched with synthetic holes on three offset grids, over committing a real shot sheet.** No shot sheet has consent to be committed, and the Phase 0 scans are real print made before every change since.
- **Entry 77 section 4: oversize measured three ways, over the detector's diameter alone.** Entry 73's warnings came from the screen's size check, which is a different measurement, and the test had to see the one that was reported.
- **Entry 77 section 5: a sheet with no clear place prints no name, over shrinking the name further or trying another margin.** Section 5 states the rule. One place with one clearance is also what the placement test can check on every sheet.
- **Entry 77 section 5: the identifier caption left at the bottom beside the new name line, over moving it.** It is C6's recovery path, and its zone is what every sheet already printed is read with.
- **Entry 78 section 4: the calibre only vetoes a split, over also splitting a round blob of two holes' area.** Splitting on size alone would cut a genuinely odd hole to fit the expectation, which section 4's second guard rules out; the blob is flagged instead.
- **Entry 79 section 1: a measured ratio per image kind, over the calibre or one pooled ratio.** Scans and photographs measure holes differently, 0.944 against 0.986, and section 1 asked for them apart.
- **Entry 79 section 1: a photograph without camera data taken as a scan, over refusing the ratio.** There is nothing in such a file to tell the two apart, and the one such photograph measures 0.924, within the scan ratio's spread.
- **Entry 78 section 4: a calibre named after an uncorrected detection detects again, over asking.** Nothing a person did is lost, and a result found without the size is the one section 3 says is wrong.
- **Entry 80 section 2: the old sweep stopped unfinished, over letting it run.** Its synthetic holes were the wrong size, and its real rows used the bullet diameter, so its result could only have been discarded.
- **Entry 80 section 2: the synthetic holes scaled to read like .308 on a scan, over reweighting the sweep.** A scale fixes what the holes are; a weight would only change how much a wrong population counts.
- **Entry 80 section 2: no split threshold adopted, over adopting the survivor.** The only setting the real holes allow also changes the default without a calibre and moves committed synthetic records, and no real merged pair has been measured to say what it costs.
- **Entry 78 section 2: the residue fix proposed and not built, over a plain elongation cap.** A cap alone would refuse two real holes joined by the closing, a silent loss, and the safe form depends on the threshold still open.
- **Entry 81 section 2: the oversize flag rebuilt around a single-hole size, over keeping the median rule and lowering the calibre flag alone.** The median rule flagged ordinary holes on a tight sheet and let pairs through on a sheet full of them, so a calibre-only fix would have left the loud failure silent whenever no calibre is named.
- **Entry 81 section 2: the single hole without a calibre is the sheet's 25th percentile mark, over its median.** On the composite sheets half the marks were merged pairs, and the median moved to a pair's size and flagged none of them.
- **Entry 81 section 3: the residue fix on size and elongation together, over solidity.** Solidity overlaps across all three populations, real single holes reaching 0.59, while size splits the elongated ones cleanly.
- **Entry 78 section 2: a small elongated blob kept as one hole below 2.2, over refusing every blob the size vetoes.** Refusing a real hole is a silent loss, and the margin between the most elongated real hole, 1.72, and the split threshold, 1.80, is too thin to refuse on.
- **Entry 82 section 2: the floor used to veto and never to flag, over clamping the quarter-point alone.** On the clean photographs there were no round marks to clamp, and a floor that flagged would flag every real hole, since each is larger than the smallest a bullet makes.
- **Entry 82 section 2: the floor at 0.16 in, over 0.17.** 0.17 is the bullet; a .17 hole measures about 0.944 of it on a scan, and the floor must sit below any real hole.
- **Entry 82 section 3: two sizes need a gap of five pooled deviations, over three.** An even spread of sizes cut in half is 3.3 apart, so three would ask for a calibre on any wide one-calibre sheet.
- **Entry 82 section 3: no flags at all on two sizes, over tentative flags on the larger group.** Entry 82 asks for one sentence rather than many flags, and a sheet of two calibres would have every larger hole flagged as a merge.
- **Entry 82 section 6: the detector's flag drawn beside the size check's, over merging the two.** They measure different things, the detector's residual against the size check's dark region, and each says what it measured.
- **Entry 83 section 2: sizes converted at each blob's own scale, over leaving the detector alone as entry 83 section 4 asked.** Section 2's test found a wrong unit conversion rather than a tuning question. A size read 30 percent wrong on any oblique photograph is a defect, and the fix is a few lines.
- **Entry 83 section 2: the clean photographs' rise from 24 to 35 accepted, over restoring the single scale for the veto.** The single scale was wrong for real holes and for residue alike, and the residue it hid is the kind section 3 says cannot be resolved without a calibre.
- **Entry 83 section 4: the review queue computed from the marking, over storing it.** Every edit changes what needs review, and a stored queue would go stale; only a person's "keep it" is stored, because nothing else can know it.
- **Entry 83 section 4: the editor built into the marking screen, over a separate mode with Accept and analyse.** The statistics are already live on every edit, so an accept step would commit nothing. Discard edits is kept, as one undoable step.
- **Entry 83 section 4: the review keys taken on the tunnel route, over the window's key handler.** A focused button would otherwise take Space and Enter, and pressing Space would press the last choice again.
- **Entry 87 section 1: the screen's calibre size check removed, over keeping it and feeding it into the queue.** It measures the dark region connected to a mark, so a printed ring is part of every mark that touches one, and it read five confirmed single holes at about twice their size. Adding those five to the queue would have made the queue wrong rather than the panel.
- **Entry 87 section 1: `HoleSize` kept as a measurement.** The apparent extent is what the harnesses read and what the snap radius needs, and keeping it without a threshold is what makes the removal a removal of a judgement rather than of a number.
- **Entry 86 section 3: the enclosed-ink fraction recorded on every detection although nothing reads it.** It is the quantity that separates a hole on a ring from one beside it, it cost nothing to carry, and it is what proved the hypothesis wrong rather than plausible.
- **Entry 87 section 2: the README's states tied to DESIGN.md by a test, over a review habit.** Entry 60 found the README stale for days, and the two documents can now only disagree by failing a test.
- **Entry 90: the parametric editor and the visual designer deferred, over giving them a phase.** Alan is getting a specification from Jeff, and a phase for a screen nobody has specified would be a date attached to a guess. The deferral is explicit, carries its reason, and is checked by a test, which is the difference between parking something and losing it.
- **Entry 90: assisted hole placement raised as a question, over scheduling it or dropping it.** The detector differences against a definition and a store-bought target has none, so the bullet is not schedulable as written; but two of the three meanings of "assisted" are already built, so it is not droppable either. That is a design answer and not a wording fix.
- **Entry 90: the scope test requires a citation on a deferral.** A bullet could otherwise satisfy the test with the word alone, which is exactly the quiet drop the test exists to catch.
- **Entry 88: the oversize flag left alone although the measurement points at a defect in it.** Four of five flags on real material hold one hole's worth of ink inside a ragged hull, so flagging on ink area would remove them; the threshold is one the Phase 1 gate is measured against, and entry 83 section 3 says stop tuning the detector. Recorded with its numbers instead.
- **Entry 84: `PhotographHoleToCalibre` changed to the re-measured 0.948 and `ScanHoleToCalibre` left at 0.944.** The photograph figure was measured with the single-scale defect in place; the scan figure was not, and its 0.006 move comes from a longer verified hole list rather than from the fix.
- **Entry 84: the 25-shot rehearsal recorded as a rehearsal.** It measures the software's share of the two minutes and nothing about a person, so recording it as the Phase 3 gate would put a state of "done" on a page where the thing being gated has not happened.
- **Entry 94 section 1: the oversize threshold left at 1.35 while the quantity under it changed.** Area reads about six percent lower than the hull-derived reference it is compared against, so the threshold is already slightly stricter; and the value that would catch every 0.10 in pair would also flag S1b again, which is the false flag the change exists to remove.
- **Entry 94 section 1: the hull area kept beside the mark's area rather than dropped.** Solidity is the ratio of the two, and entry 88's shape measurements rest on it.
- **Entry 94 section 4: the split's two centres computed at detection time and carried on the flag, over computing them when the choice is taken.** The review queue has no image, and a choice that needs the pixels is a choice that needs a mouse.
- **Entry 94 section 2: subgroups keyed by bull rather than by shot.** A shot moves between bulls during review and its load does not; the sheet's layout is what holds the loads.
- **Entries 91 and 92: the zero correction refuses rather than rounds.** Where the offset is inside the sampling error the panel gives a shot count instead of a number, because a bare figure will be dialled.
- **Entry 93 section 3: high contrast derived from the dark tokens in code, over a fourth hand-drawn palette.** A palette that cannot be derived is evidence the roles carry values rather than meanings, and deriving it is what proves the concept is a design language rather than one screenshot.
- **Entry 95 section 2: the count item acts on its first candidate only.** Naming three and acting on one keeps it a key press; a person who disagrees with the ranking reaches the right mark through its own item or by selecting it.
- **Entry 95 section 2: every mark gets a size in holes, measured against the veto's size where no flag size exists.** The ranking needs a size on unflagged marks, which are most of the candidates, and only the flag's own size may raise the flag.
- **Entry 95 section 3: nothing changed for the mounted gate.** The investigation found where the error lives and what would separate the two explanations left; a change made before that photograph would be tuning against the frames being gated.
- **Entry 96 section 2: the warp that passes `IMG_5819` not adopted.** It was found on the frames being gated, it makes `IMG_5820` worse, and a model chosen because it passes the frames that prompted it is not a gate result.
- **Entry 97 section 1: a shot a person placed is neutral, not teal.** Teal means the software found it on its own, and a mark a person put down or moved is not that.
- **Entry 97 section 2: the marking keeps a copy of the rifle rather than its name.** A correction read from a saved marking must be the one that was right when it was shot, whatever the record book says since.
- **Entry 97 section 2: a barrel's count grows only on a person's step.** Counting automatically on detection would count a reopened sheet twice.
- **Entry 97 section 3: the per-stage rasters left for the next batch.** The records land live and cost nothing; the rasters would need keeping images the detector currently throws away, which section 19 allows for one interactive analysis and which deserves its own measurement of cost.
- **Entry 97 section 5: the window rehearsal pinned at 10 presses.** It is its own baseline at 300 DPI, and a ceiling the next batch must not raise.
- **Entry 98 section 3: a control added that the entry did not ask for.** The holed half and the clean half are different places on the page, and without the same split on unshot sheets a positional difference would have read as hole damage.
- **Entry 98 section 2: the nominal hole is .30 when nothing better is known.** It is the middle of what the corpus carries, and the sheet's own measured holes replace it as soon as the detector has run.
- **Entry 99: the editor ports the library's solver rather than calling it.** `tools/` is planning's and Python is not shipped; the port is held to the original by rebuilding ten sheets exactly.
- **Entry 99: the fewest markers allowed is 9, the fewest any built-in sheet carries.** It is the one figure the project has shown registration holding at, on GL-LR300-T's tile, and choosing a lower one would be a guess.
- **Entry 98 section 5: only the residual is kept.** The markers, corners and rejections were already in the result, so the interactive run's extra cost is one image.
- **Entry 101: the homography's final fit carried to convergence, over stopping at OpenCV's ten iterations.** A fixed iteration count reproduces the native figures only as far as every other detail of its solver does, and convergence is a definition every platform reaches the same way.
- **Entry 101: native code kept for the integer steps.** Candidate detection, decoding and RANSAC's inlier choice were identical on every platform in every gate record run; porting them would add risk to steps that already agree.
- **Entry 101: the contour lines fitted in double precision, over emulating OpenCV's single precision.** The emulation reproduces native and proves the contours are the same, but its answer is up to 0.09 px from the least-squares line it sets out to compute.
- **Entry 101 section 5: the picture carried on the stage record, over a separate artefact channel.** The record already reached the timeline live, so attaching the picture to it makes the two arrive together, and a trace put on the timeline after its run draws its pictures by the same path.
- **Entry 103 section 1: extreme spread drawn as the line between its two shots, over the concept's circle.** A circle that size reads as a region containing the shots; extreme spread is a distance between two of them.
- **Entry 103 section 1: Show work opens the timeline in the editor, over a second timeline in the analysis state.** The timeline already shows the work, and one copy cannot disagree with itself.
- **Entry 103 section 2: the flyer card says "further out than a group this size usually puts its worst" below one time in twenty, over always saying "not a flyer".** The old line said not a flyer whatever the distance; the card still leaves the call to the shooter.
- **Entry 103 section 3: held as a question, over running the sweep.** The sort was already committed by entry 52, and regenerating would have reproduced entry 101's records.
- **Entry 104 section 2: the worst shot calibrated by simulation at every count, over withholding the verdict below some count.** The calibration is valid from the dispersion minimum up and costs milliseconds, so there was no count where withholding was the more honest answer.
- **Entry 104 section 4: only the inked discs faded, over fading the whole bull.** Fading the paper as well turned it grey on dark chrome, and the paper-on-dark contrast is most of the concept's character.
- **Entry 105 section 6: the work bar defaulted closed, over open.** Alan asked for the strip off the screen; a failure stays a prominent error without it, and Show work turns red and says so when a stage fails.
- **Entry 105 section 7: a name read by its leading number only after the table, over the table alone.** "6.5 Creedmoor" and "30-06" are what shooters type, and their leading number is the table's name; a wildcat still falls through to the old rule and says what it read.
- **Entry 105 section 4: the mark drawn in the files' own colours until question 20 is answered, over recolouring it to the nearest tokens.** Recolouring would change a mark Alan chose to a set of colours nobody chose.
- **Entry 105 section 5: the icons drawn by a command from the committed mark, over a script outside the build.** The CLI already carries the imaging library, and nothing new is installed.
- **Entry 106 section 1: the viewer path on every platform with a confirmation dialog, over keeping the print verb anywhere.** The verb printed silently at the viewer's own scaling on Alan's machine, and GroupLab cannot see what any registered print command does.
- **Entry 106 section 4: the PDF drawn by the renderer's own writer, over printing the Markdown through a browser.** The other PDFs came from Chromium by hand; a command in the repository keeps the list and its PDF in step with the code, and installs nothing.
- **Entry 106 section 5: raised as question 21, over building it now.** It is about a run of its own, three decisions are open, and its test needs a PDF printer the CI runner may not have.
- **Entry 107 section 1: "9mm" read as a diameter, over refusing it.** The section's rule reads any number marked mm, and its test list refuses "9mm"; the rule is built and the conflict is question 22.
- **Entry 107 section 2: the quiet zone not counted in the margin refusal, over refusing on it.** The margin leaves bare paper and the quiet zone is bare paper, so it prints as intended, and a smudge near the edge lands on ink, which is refused on its own account.
- **Entry 107 section 2: `WindowsPrinter` in the CLI project, over the application.** The Core tests reach it there to print and measure a real job, and they already reference that project for the imaging backend.
- **Entry 107 section 2: markers located on the printed page with no fitting, over registering through a homography.** A homography absorbs scale and offset, which are the errors the test exists to catch.
- **Entry 108 section 2: designations compared as decimals at the value typed, over matching the text.** ".270" and ".27" are one value, and matching text would let one form through that the other refuses.
- **Entry 108 section 2: the refused value shown as typed with its unit, over normalising it.** The person sees their own entry named, which is what the refusal is about.
- **Entry 109 section 1: "why" as a compact disclosure on each item, remembered per item, over one panel of explanations.** An explanation read beside the figure it explains needs no hunting, and closed it is one short line.
- **Entry 109 section 1: the older size names mapped onto the five, over replacing every use.** Every existing use lands on the scale at once, and the test catches any new size.
- **Entry 109 section 2: settings as a screen in the main window, over a dialog.** The rail is navigation, and the gear is a destination like Print.
- **Entry 109 section 3: the flyer card's hedge kept in view, over moving it behind "why".** Without "by that measure alone" the verdict would say more than the test can.
- **Entry 109 section 3: excluded rows struck through, over a word in the row.** One number per shot leaves no room for a word, and the tooltip says it.
- **Entry 110 section 2f: the tolerances committed and pushed before the reference tables were generated, over writing them in the same commit.** The history then shows the order, which is the point of stating them first.
- **Entry 110 section 2f: both references generated on a GitHub runner, over installing Node and py-ballisticcalc here.** Nothing is installed on the development machine, and the same runner re-checks the JavaScript on every push.
- **Entry 110 section 2f: the G1 cases held as named known failures, over a red check or a wider tolerance.** A red check would block every other change, and a wider tolerance would make the gate mean nothing; the named list fails the day it is no longer true.
- **Entry 110 section 2a: the Coriolis vertical term held out rather than ported with its sign corrected.** The entry said to port it as it stands, so the conflict is a question, not a quiet fix.
- **Entry 110 section 2c: aerodynamic jump left out, over Litz's fit from memory.** The entry required the coefficients from the publication, which was not to hand.
- **Entry 110 section 2b: the rifle zeroed on the flat and then tilted, over zeroing at the shooting angle.** A rifle is zeroed at a range and then carried to the hill.
- **Entry 111 section 1: poncelet as the second transcription, over the gehtsoft ports.** Those are py-ballisticcalc's own ancestry, so agreeing with them would prove nothing; poncelet reached JBM's McCoy tables through JBM's files.
- **Entry 111 section 1: the JavaScript's tables kept only for the compatible mode, over deleting them.** The transcription check compares the port with the file as it is, and that needs the file's tables.
- **Entry 111 section 3: "why" as a plain button beside the item's last line, over a toggle.** The theme paints a checked toggle amber, and an open explanation needs no one's attention.
- **Entry 111 section 3: the count kept in the placement sentence, over the "Shots" row.** The sentence carries the count and how the shots were placed; the row carried the count alone.
- **Entry 111 section 4: the timing read from the log, over a stopwatch in the window.** The log already records every step with its time and no path, so the measurement needed no change to the application.
- **Entry 112 section 1: the sheet's registration kept in the marking file, over re-detecting on reopen.** Section 18 says no image is ever needed to reopen, and without the mapping a session reopened from its marking had no scale.
- **Entry 112 section 1: the proof image as a JPEG in the database, over a file beside it.** One file is the whole record, and the export carries it.
- **Entry 112 section 2: the report's words from the screen's own functions, over a second wording.** Two wordings drift, and the rule is that paper says nothing the screen does not.
- **Entry 112 section 3: deleting a sheet a session used allowed, over refusing.** Every session keeps its own copy of the definition, and refusing would make a sheet undeletable while any session of it is kept.
- **Entry 112 section 4: elevation carried by a central difference of the zero range, over a new solver input.** It needed no change to the validated solver, and a test holds it to a directly flown change within 1 percent.
- **Entry 112 section 4: the dope table on a Ballistics screen with its own rail slot, over a panel in the analysis.** The analysis column is 372 pixels, and the table has seven columns; question 26 asks.
- **Entry 113 section 2: the chart slot as Compare loads, over Reports.** The concept's chart icon is Compare loads, and a report is written from its analysis.
- **Entry 113 section 2: sessions at different distances compared as angles, over refusing.** Dispersion scales with distance, and the screen says it compared them as angles.
- **Entry 113 section 3: an optional fixed launch angle on the solver's input, over a zero-range difference for velocity.** A change of velocity with the zero kept would move the bore; the angle must be held, and without the field nothing changes.
- **Entry 113 section 4: the rule re-baselines the detected reading, over counting its moves as edits.** A rule is how the sheet is read, and flagging every shot it placed as moved would raise the doubles again.
- **Entry 113 section 6: JPEG pictures in GroupLab's own PDF writer, over another PDF tool.** The project's reading documents already come from that writer, and a JPEG goes in as it is.
- **Entry 113 section 7: the new screens held to their themes' tested text roles, over pixel contrast measurement.** The roles are what ThemeTests holds to their ratios, and a render's pixels vary between machines.
- **Entry 114 section 1: every filled shape drawn as a closed path, over keeping `FillRect` with a capability check.** Both drivers report the same RASTERCAPS, so a capability check cannot tell them apart; a path is honoured by every driver.
- **Entry 114 section 1: the page aborted when a drawing call fails, over printing what did draw.** A sheet with a marker missing looks normal and cannot be measured, and the fault is found only when it comes back from the range.
- **Entry 114 section 1: the in-app Print button demoted, over disabling it.** Hiding it would leave a person who wants it with no path and no reason; the screen now says what was wrong and what is safer today.
- **Entry 114 section 1: the drivers the tests print through are a fixed list, over enumerating the machine's printers.** A driver can open an application when it is printed to, as the OneNote one does.
- **Entry 115 section 2: bulls chosen with shift and click, over a plain click.** Every bull on a shot sheet has a hole on it, and a plain click there is the hole, which is what the editor has always done with it.
- **Entry 115 section 3: the velocity SD written to the load record with its provenance, over showing it on screen alone.** A figure that looks typed and a figure that was measured are different things, and the record is where the solver reads it.
- **Entry 115 section 3: the schema upgraded in place on open, over refusing an older database.** A person's sessions are not something to make them re-create, and the upgrade is one statement in one transaction.
- **Entry 115 section 4: a sheet read as the wrong definition warned about, over refused.** A damaged or marked-up sheet looks the same to the evidence, and the person can see the sheet.
- **Entry 115 section 4: the low-resolution threshold measured, over assumed.** The detector reads a sheet at 96 dpi and fails at 60, so the message is keyed at 120 rather than at the 150 that seemed obvious.
- **Entry 115 section 6: the corrected JavaScript generated from the original by a script, over edited by hand.** Every change is then exactly the five, and the file can be regenerated when the original changes.
- **Entry 116 section 1: a folder publish, over a single file.** The native OpenCV library then sits beside the executable where the loader expects it, nothing unpacks itself into a temporary folder on first run, and an antivirus sees an ordinary folder rather than the self-extracting shape it distrusts.
- **Entry 116 section 2: the shot sample generated by GroupLab, over shipping no shot sheet.** The repository holds no shot sheet that may be published, and a tester who cannot see the figures in the first minute has not seen GroupLab. It is question 29 all the same.
- **Entry 116 section 2a: the packaging script warns about a missing Inno Setup locally and refuses in a release.** A working copy should still build a zip on a machine with no installer tooling; a release that quietly shipped one asset of two would be worse than a failed release.
- **Entry 116 section 3: every asset attached twice, versioned and stable.** A bug report then names a build, and the README's front-page links keep working with nobody editing the README after a release.
- **Entry 117: the benchmark generates its own material, over reading anything a person has.** It then runs on a bare checkout, on CI and on a machine that has never analysed a target, and no case can quietly depend on one machine's folder.
- **Entry 117: the stage timings come from the stage record, over a second timing path.** Two clocks disagree eventually, and the one the application already files is the one a person sees in Show work.
- **Entry 117 section 3a: coverage checked by reflection over what does work, over a list of cases.** A hand list rots the moment a feature is added; this one named 25 gaps the first time it ran.
- **Entry 117 section 3b: the interface benchmark lives in the test project, over the command line.** Timing a control needs a windowing platform, and shipping a headless one inside the application to measure it would be a cost carried by every person to serve a benchmark.
- **Entry 117 section 3b: a dropdown measured by choosing from it, over opening its popup.** Choosing is the work; opening a popup headlessly crashes in the toolkit, and it would have been measuring the platform rather than GroupLab.
- **Entry 118: the anchors derived in the test from the heading text, over read from the list.** A renamed heading then fails the test rather than leaving a link that scrolls nowhere, which is the failure a reader cannot see.
- **Entry 118: the contents list after the Download section, over at the top.** Somebody who came to get the program should not have to read past a contents list to find it.
- **Entry 119 section 1: the updater ranks the trains, over SemVer's own text ordering.** SemVer puts beta below nightly because "b" sorts before "n", and section 4.5 needs the opposite. Question 30.
- **Entry 119 section 3: ECDSA P-256, over the Ed25519 the entry asks for.** .NET 10 has no Ed25519 and this machine has no NuGet source, so no package can be restored to provide one. The algorithm is named in every manifest, so a later change is one older builds refuse by name. Question 31.
- **Entry 119 section 3: the workflow fails loudly with no key, over publishing unsigned.** An unsigned manifest is one the application would have to trust without being able to check it.
- **Entry 120 section 4: the failing result carries its definition, over the screen falling back to the pipeline's words.** The advice written for a sheet that will not register was unreachable in exactly the case it was written for.
- **Entry 120 section 10: the preview sits in the grid row, over inside the scroll viewer.** Inside one it measured its own natural size and left the window two thirds empty; the scroll viewer is now used only when zoomed, where panning is the point of it.
- **Entry 121: the version raised to 0.2.0, over renaming what is already published.** v0.1.0 is history and stays where it is; the train moves above it instead.
- **Entry 122: one interface for everything outside the process, over telling the benchmark not to click that button.** An exclusion list would have fixed this button and left the next one to be found by somebody's browser opening.
- **Entry 461: version vectors noticed by hash at each run, over a revision counter bumped in every save.** A counter alone cannot tell
  "changed on two devices since they last met" from "changed twice on one", and bumping in every save would have touched every screen
  that saves; the hash finds a device's own changes wherever they were made, and the vector says how two versions stand.
- **Entry 391: the M834's feed taken as 99.30 percent, the mean of all five readings against the lengths drawn, over planning's 99.35 or the scan's 99.49 alone.** The scan is the most precise single reading and agreed with the rendering across, but its scale along the carriage is unproven, and the plain mean keeps every reading within the instruments' own 0.2 percent.
