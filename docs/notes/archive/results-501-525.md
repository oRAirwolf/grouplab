# Phase 1 results, entries 501 to 525

Archived from `docs/PHASE1-RESULTS.md` under entry 160, exactly as written.

## Entry 500: the App Store is the way in on iPhone and iPad; the public TestFlight invitation retired (2026-11-18)

By the docs worker, checked on the main model. **1.** The download page's iPhone and iPad card says only that GroupLab 1.0 is on the App
Store, which gets a new version when one is submitted and approved; the "Join the iPhone and iPad beta" button, the TestFlight sentence
and point, and the "Install TestFlight first" fold are gone, and so is the TESTFLIGHT constant, used nowhere else; the Updating paragraph
and how-it-works.json no longer invite anyone to the beta. **2.** The README's download row links the App Store (from `readme.py`, whose
constant became APP_STORE), and the public-beta wording is gone from its lines and from docs/PLATFORM-SUPPORT.md (the README's platform
statement regenerated from it), the user guide and the testing guide (both PDFs regenerated); the GPL section 7 permission and the
statements that each nightly goes to TestFlight stay, since the beta goes on for its existing testers. `consistency.py` checked the three
documents link the TestFlight invitation and now checks they link the App Store. The two claims keys for the old button are gone and nine
new decided entries cite this entry; "Join the iPhone and iPad beta" and the public link are retired wording. Checks: readme current,
claims all backed, site build ok, consistency 0 findings, Core suite passing. Kept on purpose: the support page's line telling existing
testers how to send feedback from TestFlight.

## Entry 501: GroupLab for Mac on the Mac App Store, built as far as the sandbox; signing waits on request 110 (2026-11-18)

**1. The sandbox audit** is docs/MAC-APP-STORE.md, read from the code: GroupLab's own files all land in the container and work as they are;
a session's picture, reopened later by path, is now copied in the sandbox into GroupLab's own `originals/` folder, once a picture by its
SHA-256 (`MainWindow.KeptHere`); the sync folder is reached through a security-scoped bookmark made when it is chosen and resolved before
the first run (`MacSandbox`, `syncBookmark`); Save for a printer app asks for a folder in the sandbox; links and files open through
NSWorkspace (`TheOutsideWorld.OpensThings`); Open marking already asks for a photo it cannot see; the desktop has no camera and its M834
path is Windows only; the network is client only; the JIT is the one runtime exception kept. **Nothing needs a temporary exception**, so
nothing stopped the build. **2.** Universal purchase on GroupLab's existing record, so the store copy is `org.grouplab.app` (the download
stays `org.grouplab.GroupLab`, and the two can sit on one Mac with their own records); the App Privacy answers hold. What only Alan can
do is request 110 (first numbered 107, which the Discord tester notes already had), written at the start: macOS on the record, the Mac Installer Distribution certificate, the Mac App Store profile.
**3.** `mac-store.yml` after each nightly: the store copy published with `GroupLabDistribution=store` (updater off, and Settings says the
Mac App Store keeps it up to date), bundled by `macos-bundle.py --store-build` (version 1.0, the nightly's number as the build, the
encryption answer, the profile inside), checked inside the sandbox by `--self-check` (reads the demo sheet, accepts and analyzes it,
saves a session, keeps the picture, follows a bookmark, all in the container), and, once request 110's secrets exist, signed for the
store, packaged with `productbuild` and sent to TestFlight's internal group. Run by hand on GitHub's Mac machines (three runs on
2026-11-18): the store copy publishes and bundles; signed ad hoc it starts in the sandbox, which makes its container, and is then stopped,
because the sandbox refuses it the connection to LaunchServices every window application needs ("unable to get application ASN from
launchservicesd ... aborting"); a copy signed for the store runs only once installed from TestFlight. So the step reports in the summary
without turning the run red, and the proof that it reads a sheet and saves a session in the sandbox needs a development signature or the
TestFlight build on a real Mac. The first two runs also found the .NET libraries in Contents/MacOS must be signed, as the download signs them. Held off a Mac by `MacBundleTests` (the store copy's plist and
profile) and `Entry501Tests` (a picture kept once in `originals/`, the open hook, the store's words). **3.4** waits for the submission
entry. **4.** Nothing was submitted; the line saying GroupLab for Mac is ready to submit waits until a TestFlight build works.

**Signed and on TestFlight, 2026-11-18, request 110 answered** (first numbered 107, which the Discord tester notes already had; renumbered, archived, and `ForAlanTests.EveryRequestNumberIsUsedOnce` holds the numbers apart). Two faults were found before the first upload and fixed in 94827fba: `testflight.py` read every build on the record, so the first Mac build, sharing the iPhone build's number, would have been taken for the newest iPhone build and added to Public Beta and submitted for Beta App Review; it now reads the iPhone and iPad builds only (`filter[preReleaseVersion.platform]`), and `--mac-internal` gives a Mac build to GroupLab Team and nothing else. And .NET's `createdump`, a second executable the store refuses without a sandbox of its own, is left out of the store copy. The first run (44409935372) found one more executable in the bundle, the command line `grouplab`, and signed it into the app's sandbox (app-sandbox with inherit); the copy was signed with Apple Distribution, packaged by `productbuild` with the Mac Installer Distribution certificate, and altool sent it; its GroupLab Team step stopped on a missing pyjwt. The second run (44411686807, 14a27170) found Apple already had build 233, waited for nothing, and read Mac build 233 as valid and already in GroupLab Team (the internal group's automatic distribution). The half-hourly TestFlight step on 14a27170 then moved the iPhone 1.0.233 on as before and never touched the Mac build. Whether the copy runs in the sandbox, reads a sheet and saves a session is request 111, on a real Mac.

## Entry 505: iOS 18 allowed with an unsupported warning, question 116 (a), and the week's queue (2026-11-20)

**1.** The iPhone and iPad application, its share extension and OpenCV are built for iOS 18.0 (`SupportedOSPlatformVersion` in both
projects, `IOS_MIN` in `ios/opencv/build-extern.sh`), the three lines entry 502 measured on `ios/floor-18-trial`; the trial's workflow
changes were not taken, so there is no iOS 18 leg and the self-test stays on iOS 26. The branch is in the trash
(`C:\Dev\grouplab-trash\2026-11-20\ios-floor-18-trial.bundle`, verified) and deleted here and on GitHub. Below iOS 26 the phone's start
shows `UnsupportedIosView` before the first run's questions (`Shell.Begin`), in Alan's words, with the switch that turns "Try GroupLab
anyway" on; the acceptance is kept with the version (`unsupportedOsAccepted`), and `UnsupportedIos.Due` shows it again only below 26
on a version not accepted, never on 26 or later, never on Android or a Mac running the iPad application (`IosPhone.IosVersion`).
**"Not now" differs from the words:** iOS gives an application no way to close itself and Apple's guidelines ask that it never does,
so it stops the start, saves nothing, and says "GroupLab has not started" with a way to read the warning again. Settings, About says
"Unsupported iOS version (18.6): no support, no guarantee." on such a device. A scripted run accepts it as a person would
(`Scenario.AnswerFirstRun`). Error reports from below 26 are headed "unsupported iOS" in `docs/notes/error-reports.md` (section 5).
The way out in IOS-PLAN.md is live, unchanged. README, PLATFORM-SUPPORT.md (and so the download page), the user guide and its PDF say
"Requires iOS 26 or later. It also installs on iOS 18 to 25, without support."; the App Store description gains it with the next
version Alan releases, set in App Store Connect (docs/store/LISTING.md); nothing was submitted. **Tests:** `Entry505UnsupportedIosTests`
(the show and hide rule over 12 versions, Alan's words, the switch and Not now, the shell remembering the version and asking again on a
new one, the About line). The OpenCV archive is rebuilt for 18.0 by the next `ios` run on main, before the nightly's iPhone build.

**2.** Question 116 is closed, (a): `scripts/testflight.py` (`mac_testers`) already returned the link and never printed it; its line now
says only that Apple approved the Mac build for Mac testers and where Alan copies the link (Apps, GroupLab, TestFlight, Mac testers,
Public Link), and that line is what reaches external-status.md and so for-alan.md. Self-test passed.

**3.1.** Nothing to build. Entry 495's "sheet question on the phone" is the computer's question before a sheet a pool uses is deleted
(`SessionPools.DeleteSheetQuestion`); the phone deletes a session only when it is a reading nobody saw (a stopped reading, a picture
taken again), so no saved sheet can be deleted from under a pool there. The day the phone gains a delete for a saved sheet, it asks
that question.

**3.2 (a).** Look 1A's "?" beside an unsure line's hole was drawn at the hole's top left whatever lay there, on the computer and on the
phone's Fix holes page, so it sat on the hole's own tag whenever the tag had gone there. Now it is drawn after the tags, at the first
corner round the hole (top left first, then the other corners, then the four sides, further out in steps) that lies on no tag, bull
number, hole or other "?" (`MarkTags.Questions`; `MarkingCanvas`, `BullLineInk.Questions` on `MarkingAPage`). On the crowded sheet at
four zooms and the hand-marked target at three, with every hole asked about at once, none lies on anything (`MarkTagsTests`, 2 new);
with corners alone 2 of 26 did at the smallest zoom, hence the sides. The phone's result picture still draws no tags: whether it should is
a DESIGN NEEDED line in for-alan.md, and the next item was taken.

**3.2 (b).** Not built: question 117. Keeping both checks of one printer means each printer travelling in sync on its own, and the
App Store's GroupLab 1.0 and earlier nightlies sync the printers as one whole list, so a newer build that stopped writing it would look
to them like a device that deleted every printer. (a), a record per printer with the whole list still written for older builds, is
recommended; the "which to use?" question would then be a DESIGN NEEDED line.

**3.2 (c).** Entry 499 section 3.3's light hole closed in by dark print, built. With no design known the snap now looks first for a light
middle with dark all round it (`Snapping.LightOutline`): centres within half a hole of the click, light themselves, a light-middle radius
from a quarter to three quarters of a hole, counted where 41 of the 48 directions (`LightShare`, 0.85) show light just inside and dark
just outside, then refined twice by a circle fitted where the dark starts. On the rebuilt torn ring of error report 50 (orange meeting
black, `SnapStaysPutTests`) every one of the seven clicks lands 0.5 to 0.6 pixels from the centre, against 19 to 23 off before; a hole
through solid black on a white-lid scan, which used to stay where it was clicked, lands within 1.5 pixels. A hole dark all through finds
no light middle and goes on to the outline as before; a ring on paper finds its own centre either way. The touching pair, a click on print
with no hole and a hole on paper are unchanged, and all 3250 Core tests and the 63 App marking and snap tests pass.

**3.3.** Nothing to write that needs nobody. Of the 45 articles 44 are published; the one draft, `aim-points-by-optic-class`, waits on
request 86 (the range sitting through other optics), which the entry skips. Every other row under "Worth an article?" in RESEARCH.md
already carries its decision and reason; today's snap fix is added there as not written.

**3.4.** Measured again and nothing changed (PERFORMANCE.md, entry 505 section 3.4): the scan's stages 795.5 ms, the photograph's 811.7;
what is left is the photograph's codes (question 106 (b)), hole finding (taken four times) and the marker step, which is OpenCV's
detector over the page and could only be made cheaper by moving the corners.

**3.5.** The consistency pass (docs-sonnet) read the README, PLATFORM-SUPPORT.md, the user and testing guides, the store listings and the
site's features, links and tour against 1.0 and this entry, and found nothing false: every iPhone line says the App Store and the iOS 18
sentence, every Android line the open closed test, the newest nightly is 235, and no retired wording is left. The tour's two sentences
about the "?" ("beside the hole") still hold. `Get-TargetSubmissions.ps1` is **not retired**: submissions no longer need it, but its
`-CrashReports` pull is still the only way to fetch an error report's log package, and the issue each report becomes says to use it;
for-alan.md says so.

## Entry 504: the pooled set's choice as concept A, question 115 (a), and Mac testers for request 111 (2026-11-20)

**1.** Entry 498's plain rows are replaced by concept A on both platforms, from one shared model, `PoolChoices.Build`
(`src/GroupLab.Core/Sync/PoolChoices.cs`): each version's sheets in its own order, read by `SessionPools.InOrder`, each tagged
**same** (both have it), **only in this one** (amber, counted) or **not here yet** (grey with a dashed edge, `DashedTag`, never counted
and never amber, even when the other version lacks it too); a pool naming one sheet twice is the same only as often as the other names
it. The count is the amber items only, how it was pooled once plus each sheet only in one version, and the line names them ("2
differences: how the sheets were pooled, and sheet 3"; the phone's "3 differences: how pooled, sheets 3 and 4"). The computer's
`ShowPoolConflict` is a dialog 820 wide: the line, the two cards side by side (this computer's on the left, "made", the other's
"arrived"), and Decide later (text only), Keep both as two pooled sets, Keep this computer's, Keep the other's, right-aligned. The phone's
`ShowPoolChoice` is a full page, Choose a version, with Back, the cards stacked and the four choices fixed at the bottom in two rows of
two, each 48 tall. The pool is named by the rifle and load its sheets share, else "Pooled set of N sheets", dated by its newest sheet.
Held by `PoolChoicesTests` (five: the three tags, the count and both lines, not here yet never counting, a sheet named twice),
`Entry463Tests` (the computer's choices, line and tags) and `Entry463PhoneTests` (the page, its line, tags, Back and 44 or taller
buttons); entry 498's own tests are kept. The guide's sync part describes it, with a new screenshot, `pool-conflict`, rendered by
`Entry109Tests`. **2.** Question 115 answered (a): "beta or stable" is "numbered release" in README.md, scripts/readme.py and
docs/RELEASE-PLAN.md; the consistency check finds it nowhere else. **3.** `scripts/testflight.py` (`mac_testers`, run by every testflight
workflow run after the iPhone and iPad step, on its own so a refusal there moves nothing here) makes the external group Mac testers where
it is missing, with a public link limited to 5, puts the newest Mac App Store build in it with its notes as What to Test, answers the
export question and submits it for Beta App Review; while a Mac build of the group waits for review nothing newer is added. Only Mac
builds go in, Public Beta never takes one, and nothing is submitted for App Store review; the self-test holds all of that. The link is
never printed (question 116), and request 111 carries the friend's four steps.

## Entry 503: consistency audit of 19 November, seven findings (2026-11-19)

All seven fixed in one change, by docs-sonnet and checked by the main model: the README's In progress state now fits an application in use and still being built; the README says 1.0 reached the App Store and the Microsoft Store from nightly builds on Alan's word, and what the eight release checks are now for is question 115; the testing guide points at Google Play's closed test (PDF regenerated, the old phrase in RETIRED-WORDING.json) and no longer says test build; the guides page says the newest build; the support page names TestFlight feedback for testers still on the beta; Features has cards for the App Store and Google Play's closed test, with their PHONE-PARITY.md rows; How it works says Built, not Planned. Checks: readme --check, claims --check (all backed), consistency 0 findings, the site build ok, 98 Core tests on the README, features, wording, guides, parity and claims passed.

## Entry 502: could GroupLab run on iOS 18? A study on a branch, nothing shipped (2026-11-19)

On `ios/floor-18-trial`, never merged, the app, the share extension and OpenCV were built for iOS 18.0 with the iOS 26 SDK and `ios app` ran once (run 44559880612). The platform analyzer listed 0 warnings on the simulator build, and the device build passed with warnings as errors, so no call GroupLab makes needs more than iOS 18. On an iPhone 16 Pro Max and an iPad mini (A17 Pro) on iOS 18.6 all 88 self-test checks passed, none failed, the sample scan gave 25 shots and mean radius 0.232 in as on 26, and the dark theme, iPad, landscape and desktop comparison steps passed. Not run: Real taps (not in that workflow) and the camera (none on the simulator). The runner had no iOS 18 runtime, so it downloaded iOS 18.6, 8.86 GB, about 18 minutes with the boot; a nightly leg would be about 55 minutes of a Mac runner. Apple takes uploads built with the iOS 26 SDK down to iOS 13, and `testflight.py` reads no floor. The devices helped are the iPhone XS, XS Max, XR and the iPad 7th generation. Recommendation (a), keep iOS 26, with the way out and the middle way written down in `docs/IOS-PLAN.md` in case Alan prefers (c).

## Entry 506: the 2 MOA center dot, printers in sync one by one (question 117 (a)), and tags on the phone's zoomed result (2026-11-21)

**1.** Error reports 52 (diagnostics, package 2026-11-20_5e12187f, pulled read only with `Get-TargetSubmissions.ps1 -CrashReports
-KeepOnServer`) and 53 (the Discord post naming it) were one report: a photograph of `GL-CF9-LTR` read on nightlies 233 and 235 as 16
holes, nine real .30 caliber holes and the printed center dot (0.197 in) of seven bulls, found as 0.14 in marks 0.004 to 0.013 in from
the bulls' centers. With no caliber named the hole size came from the smaller marks, so each real hole was flagged as about 3.3 holes.
The dots read darker in the photograph than the rest of the print the residual is scaled by. `RenderDifferenceHoleDetector` now refuses
a dark mark lying wholly inside a printed solid disc no wider than the largest hole (`PrintedDots`, `InsideAPrintedDot` with 0.02 in of
slack, `DarkerThanThePrint`); a hole beside or across a dot, or one showing light through it, is still found. `PrintedDotTests` darkens
the dots of a synthetic 2 MOA sheet and failed before the change. The photograph was not in the package, so the mechanism is inferred
from the log and the screenshots; the Discord reply asks for the photograph through grouplab.org/targets. Commit ac96c06b; issues
closed.

**2.** Question 117 (a). `SyncEngine` writes each printer's check as its own record (`PrinterKind`, keyed by name) beside the whole
`printers` setting, which it still writes, marked `perPrinter`, for GroupLab 1.0 (build 226) and older nightlies. `MergePrinterList`:
a list from a newer build changes nothing (its printers arrive one by one); an older build's list is merged by name and each printer's
own date, which is taken as the later of its `measuredOn` and its `changedOn` (the entry says "changedOn"; in the code `changedOn` is
only set when a printer is marked calibrated or serviced, so on its own it would be empty for most printers). A printer not here is
added unless it was deleted here on or after its date; a newer check replaces this one, which is kept aside; an older one is left; two
of the same date wait for the person. Nothing missing from an older build's list is removed, and where the merge leaves a different
list, it is sent back as the newer one, so 1.0 takes every printer kept. Two devices changing any record to the same content are no
longer asked about it. The question is `PrinterChoices` in concept A's pattern, on the computer (`ShowPrinterConflict`) and the phone
(`ShowPrinterChoice`), counted in the Sessions banner and offered under the printer in Printers and paper. `PrinterSyncTests` plays 1.0
by its own rules for the list and covers: add and delete between two new builds, Keep both and Use the other's, 1.0 and a nightly
ending with every printer, 1.0 never deleting on the nightly, a nightly's delete not undone by 1.0's stale list, 1.0's newer and older
checks, 1.0's same-day check waiting, and two nightlies merging one 1.0 list without a question. Commit 46d07536.

**3.** The phone's result picture (`ResultView.SheetPicture`) now pinches in and out about its middle (1 to 8 times the fitted size), is
dragged while enlarged without the page scrolling under it, and a tap on it still lights a bull. At the fitted size nothing changes. Once
enlarged, the holes' tags are placed by look 1A's rule (`MarkTags.Place`, the bulls' printed rings where known) and drawn only where
`MarkTags.Overlaps` finds nothing, with the "?" kept clear of them as on Fix holes; pinched back out they go. **What differs from what
the answer pictured:** look 1A moves a tag outward until it is clear, so on every sheet tried, a crowded one of sixteen holes on two
touching bulls included, the tags fit as soon as the picture is enlarged at all; in practice they appear on the first pinch in. If Alan
wants a larger threshold it is one number. `Entry506PhoneTagsTests`. The phone's code is the same on Android and the iPhone.

**4.** STATE.md rewritten.

## Entry 507: error report 54, and the splash on the computer as concept C, animated (2026-11-21)

**1.** The new Discord report was error report 54, not 52 or 53 again: nightly 236 on a Mac, Session records' date column a fixed 96
pixels and the mean radius column a fixed 220, so "2026-11-15, 21:06" read "2026-11-15,..." and the interval was cut. Both columns now
take the width of their widest text in the font they are drawn in (`MainWindow.SessionColumnsFor`), never narrower than before and
capped at 200 and 340 so the sheet's name keeps its room. Columns still cannot be dragged; nothing is cut off now, so that is not
proposed. `CrashReport54Tests` failed before the change. Commit f7d53745; issue closed; the Discord reply is in for-alan.md.

**2.** The splash (`StartupSplash`), concept C as the canvas draws it: 600 by 360, the dark ground and its 30 pixel grid, the mark, name
and `SemanticVersion.Words` ("GroupLab 1.0, build 236"), the group on its crosshair and ring with "0.47 in", and the steps bottom left,
the current one bright and finished ones dimmed with ", done". Three real steps: **Opening your records** and **Loading the target
library**, which now run on the thread pool from the first line of `Main` beside Avalonia's own start-up (`StartupWork`; the window's
constructor takes what they opened, and a failure is thrown in the constructor exactly where the window always reported it), then
**Getting the screens ready**, the main window's constructor. `StartupSequence` marks each step as it really ends: one shot drops in a
step (twice its size to its own, 150 ms), the last fills the group, draws the extreme spread (200 ms) and shows the teal center and the
label; the main window is shown the moment it is built and the splash closes when it opens (or 300 ms after first drawing, if later),
with no taskbar entry, no close button, never taking the focus, centered on the screen (Avalonia's CenterScreen; the main window opens where the system puts a new window, normally the same screen, and a person with two screens is worth asking). The
movement is composition animations on the render thread, so it continues while the window's thread builds; between steps start-up waits
for one frame (at most 100 ms if none comes). With less motion asked for (Settings, or the system: Windows' animation effects, macOS's
Reduce motion, GNOME's animations), the finished picture shows from the start and only the lines change. A window that cannot be built
closes the splash and is thrown from `Main` as before. **What differs from the canvas:** its spread line joined two shots that are not
the farthest apart; the splash joins the two that are, as an extreme spread does; and the mark and name are the brand's lockup art, as in the header, rather than a typed 34 pixel name, which is not on GroupLab's type scale. **Phones:** Android 12 and later's system start screen
stands on #131417 with the icon on #1a1c20 (`values-v31/styles.xml`) whatever the phone's light or dark setting; the iPhone's launch
screen is #131417 (`LaunchBackground` color in both Info.plists). **Not done:** the iPhone's empty outline of the home screen, which
needs a storyboard drawn for every screen size; the canvas's own note says only the icon and the color change. **Time**
(`scripts/startup-time.ps1` now finds the main window by title and prints the splash's time): as it ships, precompiled, 697 ms to the
main window without the splash and 711 with it, the splash showing at 361; in the gate's plain Release build 1,210 before and 1,316
after, inside the gate, the extra being the first window's one-time setup. PERFORMANCE.md has the table. `Entry507SplashTests` (14):
the shots following the steps for three, four and five steps, no added wait when the work is already done, the window waiting for the
work and not the splash, a failed build, less motion, the version words, the window's manners, the drawn picture, the records handed
over once, a records failure reported by the window, and the phones' grounds. The Features page lists it, without a picture: it shows
for under a second and the screenshot walk opens GroupLab already started. The user guide does not describe the first seconds, so it is
unchanged.

**3.** STATE.md rewritten.

## Entry 508: the iPhone's launch screen as an outline of the home screen, proved on the simulator, the logs split, the zoomed result pictured (2026-11-21)

**1.** `LaunchScreen.storyboard` replaces the plain launch color (Info.plist and Info.dev.plist name it with `UILaunchStoryboardName`; the
project names it as an `InterfaceDefinition`, its default items off, so it can never be left out silently). It draws the Capture page
as the iPhone shows it at the usual text size, measured from the Fold's screenshot and the code: the lockup at its least height (36, the
page's 16 plus the logo's 8 from the top of the safe area, `CapturePage.LogoLeast`), the caliber card (147 down, 88 high, corner 10),
Take a picture (250 down, 48 high, the amber pill) and the pair Choose a photo and Print a target (314 down, two equal pills 8 apart),
and the bar along the bottom (72 above the home indicator's area to the edge, the panel color under a one point rule). No words but the
name, which is the application's own lockup, light and dark. The colors are `Tokens.Light` and `Tokens.Dark`, in light and dark
appearances, since the phone follows the system's appearance unless the person chose one in Settings (a launch screen cannot read that
choice, so someone who chose dark on a light phone sees the light outline first). Auto Layout to the safe area makes it the same on
the iPad, the iPhone Duo and sideways. **Where it differs from the canvas:** the Phones board drew a top bar with "GroupLab" in it and
three equal panels; the real first screen has no top bar but the lockup, so the outline follows the screen, as the entry's own rule
(line up with the real first screen) asks. The intro sentence and anything below the pair are left out: their height depends on the
width and the text size. **ibtool refuses user-defined runtime attributes in a launch screen** (ios app run 44903286973), so the
rounded corners are stretchable 3x images whose caps hold the corners, written with the colors and the storyboard by
`scripts/ios-launch.py`. `Entry508LaunchScreenTests`: the plists, the project item, no text and no runtime attributes, each color and
each shape's fill and edge against the palette in both appearances, the lockup byte for byte the application's.

**2.** The ios app workflow now checks, after the simulator build, that Info.plist names the storyboard, that
`LaunchScreen.storyboardc` is in the bundle, and that the compiled asset catalog holds the three colors, the lockup and the three
shapes. **Run 44903286973 failed** at ibtool (the runtime attributes, above). **Run 44903839710 passed** on all three jobs, the launch
screen's checks among them, but its one screenshot at launch came before iOS had drawn anything (all black). **Run 44906341195 passed**
on all three jobs (GroupLab Dev's after one rerun of its real-tap step, below) and its burst caught the launch screen in its first
shot, light: the lockup, the empty card, the amber pill, the two choice pills and the bar, then the Capture page over it. On that
440 point iPhone the intro wraps to two lines, so the real card and buttons sit about 20 points higher than the outline, which was
measured where it wraps to three (402 points); on a phone of the common width they meet. **Not caused by this entry:** GroupLab Dev's
real-tap step on Targets' keyboard Next fails now and then (44891904639 at 09:56, before any of this entry's commits, and 44906341195's
first attempt: the button covered by a light-dismiss overlay or not showing); it passed on the rerun and in 44903839710. What opens the
overlay is listed in STATE.md as work that needs nobody.

**3.** `scripts/split-logs.py`, run by the chores worker after copying the three logs and the archive to the trash folder: 36 notes
entries and 33 results sections moved (a new `notes-2026-11.md` and `results-476-500.md`); every heading of the 278 in the notes, 48 in
the results and 15 in the questions is still in the live file or the archive, and no link in the repository points into the notes by
anchor. The live notes went from 278 KB to 79 KB.

**4.** GroupLab Dev's scenarios gained a `zoom` step: the result's picture put at the top of the page and enlarged by a quarter at a
time until the holes' tags show (failing if they never do), or by a given factor. The screenshot walk takes `result-zoomed` on the
Fold after the result and zooms back out; `PhoneScreensScenarioTests` runs the walk headless and holds it. The emulator run 44903608845 took it (eede5ffb, `fold-result-zoomed-light` and `-dark`): the whole sample sheet at the first step
in, 1.25 times, every hole's number in its tag clear of the rest, as entry 506 found. It is now the phone picture of "Every hole
found" on the Features page and of the tour's marking page, whose caption and parts were rewritten for it (the landscape result it
replaces there is still taken and still on the analysis page's list of sources). Commit c3fad756.

## Entry 510: the reply with a video on closed issue 53, two new reports, and the worker that reopens a closed issue (2026-11-22)

**1, the suggestions.** Two open: issue 56 asks to rename a session so Session records can tell rows apart; the computer already has
"This sheet's own label" in the shot column, shown after the sheet's name in Session records, but it is hard to find, and the phone has
none. Issue 55's thread adds a large sheet number and tag in the load block's square. Both in `docs/notes/suggestions.md` with a
recommendation (a Rename on Session records rows and the label on the phone; the numeral later, with it); nothing built.

**1, the reply with the video.** Listing every `discord` issue's comments since 2026-11-20 found it on closed issue 53: a 43 second
screen recording on an iPhone, build 238 (2.7 MB, kept on the issue and pulled to `C:\Dev\grouplab-discord`). Frames read with OpenCV
in a scratch environment: caliber chosen first, 9 shots found, no center dot taken, so entry 506's fix holds. Two new faults on the
result's picture (entry 506 section 3's zoom): every hole circle a fixed 9 units whatever the zoom, and after the first pinch the
picture kept every touch from the gesture recognizers (entry 374 section 4's guard against the page scrolling), the pinch's own
included, so it could be zoomed neither further nor back. Fix holes' viewer had the same guard and the same fault. Fixed by
`TwoFingers`, which both pictures use to follow two fingers themselves while enlarged, and by `SheetPicture.HoleRadius` (9 units fitted,
the bullet's own size once enlarged, as Fix holes draws it). `Entry510PinchTests` raise real touch pointers; the two pinch tests fail
with the tracking switched off. Issue 53 reopened for the reply, closed with the commit.

**Also, new bug report 55** (taken first, CLAUDE.md): a filled load block printed its bottom-right square empty when the serial was not
four Crockford characters ("T-0002", or none), because the refused instance code drew nothing, and the preview always drew the blank
block. Now the square carries the sheet's code and the serial in words when it has no code, `PrintPanel.Options` draws the preview
with the PDF's own choices and follows the fields as typed, and the line under the preview says what the code needs
(`Report55LoadBlockSquareTests`, `PrintScreenTests.TheFilledPreviewIsThePdfsPageAndTheLineSaysWhatTheSquareNeeds`).

**2, the gap.** `grouplab-discord-worker.py` now reopens a closed issue and labels it `new-reply` when a later message in its thread
is by anybody but the server's owner (read once from Discord and kept in the state); the owner's own answers stay comments.
`tests/python/discord-worker-tests.py`: 45 pass, four of them new. Installing it needs sudo and Alan's look at the Oracle backup, so it
is request 112, with its install and undo written in `docs/RESTORE.md`. Until it is proven, `scripts/closed-replies.py` lists closed
`discord` issues with a reply after closing that nothing has answered, beside the open issue list (CLAUDE.md).

**Worth an article?** No: a fix of two faults, nothing another shooter or developer would do differently.

## Entry 509: the consistency audit of 2026-11-22, five findings (2026-11-22)

**1.** The iOS 18 to 25 line no longer sits beside the App Store link as if the App Store copy installed there: README, PLATFORM-SUPPORT.md
(and so the download page's table), USER-GUIDE.md and its PDF say GroupLab installs on iOS 18 to 25 from build 236, and the App Store
copy (version 1.0, build 226) still needs iOS 26 until its next version. **2.** The download page's App Store panel now reads the
released version and its build from `docs/notes/external-status.md` (`app_store_copy`, `app_store_words` in website/build.py), so it
follows the next release by itself, and says what later builds changed on iPhone and iPad reaches the App Store with its next version;
the Features card "On iPhone and iPad, from the App Store" says the same, marked reworded for nightly 239. **3.** "the newest build" in
the user guide and "the guide to trying GroupLab for the first time" in the guides page's description; "newest test build" and "trying
the test build" are in `docs/RETIRED-WORDING.json`. **4.** README and ANDROID.md say each nightly goes to Play's internal test and its
closed test, the closed track only when Google is not reviewing an earlier one (entry 487, play-upload.yml `--tracks internal,alpha`).
**5.** STATE's iOS line: on the App Store, the nightlies to TestFlight for the testers already in it. The new site sentences are backed
in claims-backing.json. Nothing was submitted to the App Store; that stays Alan's word.

**Worth an article?** No: wording kept in step with what GroupLab does.

## Entry 511: naming a session (suggestion 56), and the Discord bot posting Code's replies (2026-11-23)

**2, taken first, because it ends in Alan's paste.** The Discord worker (`website/server/grouplab-discord-worker.py`) now reads
`discord-replies/` in `grouplab-crash-reports` each run, with the GitHub token it already holds, and posts at most five waiting replies,
each once, in the thread its issue was filed from (`thread_of`, the worker's own state; a `thread:` line that disagrees is refused). The
words go as plain text, `allowed_mentions` empty and link previews off; then a comment on the issue with the words and the message's
link, and the file moves to `posted/`. Refused, with a line on the issue and the file moved to `not-posted/`: a locked or gone thread, a
message by the server's owner since the reply's `written:` time (read by the Discord id that time gives), and words that break the rules
(`reply_problems`: bold, an at sign, a link other than grouplab.org or GroupLab's releases, over 1900 characters, no closing line "(Posted
by the GroupLab bot for Alan.)"). `post-after: nightly N` waits until GroupLab's public releases list nightly N. An archived thread that
is not locked is opened again first. A run that stopped between posting and keeping the link finds its own message and posts nothing
twice. `discord-replies/PAUSED` stops everything. The dry run says whether the bot may post in each forum's threads, worked out from its
roles and the forums' overwrites (`thread_permissions`), and what each waiting reply would do. 68 checks pass in
`tests/python/discord-worker-tests.py`, 23 of them new. Committed at 9cf53235; request 113 installs it (a look at that day's Oracle boot
volume backup, six hashes, a dry run that stops if the bot may not post, the change backup, the install, one run). RESTORE.md has the row
and the undo. The backlog: 53-1 (the second pinch and the circles), 55-1 (the load block square) and 56-1 (session names, being built)
are in `discord-replies/`; report 52's reply and report 54's were not written again, because Alan had posted both on 21 November.

**1, suggestion 56, yes to (a) and (b).** The name is the label the analysis screen already kept (`MarkingState.SheetLabel`), so no
schema change: `SessionStore.Rename` writes it into the stored marking (`MarkingFile.WithLabel`) and the stored sheet name, which keeps
its old shape ("target, name") so a device on an older build reads it as before; `SessionSummary.Label` is read from the marking in
the list's query (`json_extract`, guarded by `json_valid`). `SessionNames` puts the name first: it names the session (in place of the
load, still told apart by date and time where two share it), and the line beneath is the target alone; `Titled` makes the Session
records sheet column "name, target". On the computer: Rename in each session row's menu (Open, Rename) and on F2, typed in place, Enter
to save, Escape to leave it (`MainWindow.SessionNames.cs`); the box at the top of the analysis column as "Name this session", beside
"on" and the target's name, Enter or leaving it saves; the tab is "name, target". A tab holding the renamed session, showing or
parked, takes the name, so its next save keeps it. On the phone: the same box on the result page (`SessionNameCard`), Rename a session
under Sessions, and the result's title "name, target"; an open result of the same session takes the name. Tests: 6 in
`SessionRenameTests`, 2 in `Entry511Tests` (App), 2 in `Entry511PhoneTests`; the Core, App and Mobile suites run one after another
before the push. User guide section 6 and its PDF, the Features page (`session-names`, since next), the tour's Session records and
analysis stops, and PHONE-PARITY.md changed with it. The large numeral in the load block's square stays open as "later, with session
names"; whether the session's name should print there is request 114. Issue 56 closed with the commit, for nightly 241.

## Entry 512: the Discord bot reads help and support and marks every message; a session's name in the load block; a loose sheet in a set (2026-11-23)

**Request 113, closed.** Alan ran it at 08:03 UTC; over ssh the installed worker's sha256 is bddba5d8..., 9cf53235's, and its log shows
53-1, 55-1, 56-2 and 57-1 posted at 08:04 UTC; the timer is active. Recorded in RESTORE.md with the backup folder and its undo.

**1. The worker reads four forums** (`website/server/grouplab-discord-worker.py`, committed at ddb1e8fd). Forums are found by
`canonical(name)`: lower case with any leading emoji, dash, dot or space removed, so a forum named with a question-mark emoji and a dash before Help reads as help. Help and support threads
are issues labelled `discord`, `question` and the forum's name, posting no "filed" line (`FORUMS[...]["thanks"]`). Every later message on
an issue labels it `new-reply`, open or closed, reopening it if closed (`reopen_for_reply`); the server owner's message is marked "(Alan,
the server's owner)" on its comment and labels it `alan-replied`, never reopening it. Labels are made once each and remembered in the
state (`make_labels`). The dry run lists every forum channel the bot can see and which it reads, says "no forum by that name" for one of
the four it cannot find, names each permission the bot lacks in a forum it reads ("give its role Send Messages in Threads and Read
Message History there") and then ends with code 3. 84 checks pass in `tests/python/discord-worker-tests.py`, 16 of them new.
Request 115 installs it, in the same form as 113, and the paste stops on code 3 or a forum not found.

**2. The standing rule** is in CLAUDE.md under the error reports: at every check, one reply file for every new message from anybody
but Alan or the bot, labels removed once answered, a thread Alan wrote in last left to him, every reply posted listed in for-alan.md.

**3. Request 114, (b) carefully.** `RenderOptions.SheetName`, typed in a new Session name box on Targets (`PrintPanel`), prints in the
load block's square, and a sheet of a set prints its place there, "2 of 3", up to `SceneBuilder.SquarePlaceSize` (8 mm), about four times
the other words (`AddSquareWords`). Both print whenever the square carries words; the lines are centred on the square as a whole, so a
sheet with neither prints exactly as before (`ASingleSheetWithoutANamePrintsExactlyAsBefore`). The code's case has no room: the square
is 280 dmm and the version 11 code 244 dmm with its quiet zone; nothing is added there and Targets says so (`NameNotWithCode`), and
question 118 asks where they should go. The six set designs' printed artwork changed, so `grouplab corpus counts` was run: 55 of 55
images unchanged (the load block is an excluded zone for hole finding), recorded with `--write`. The phone has no Session name box yet;
its sets print their place from the same code.

**Report 57's suggestion, yes to the narrow case.** `SetPool.StandsIn` (one page, the set's page size, the same bulls and rings) and
`SetPool.FindStandIn` find loose sheets ticked with one set's sheets; Pool the chosen counts each as a sheet missing from those ticked,
asks "Which sheet of the set does this one replace?" with a button for each where several are missing, and refuses in amber where none
is (`PoolRefusal.NoPlaceLeft`). The pool saved from it keeps the loose sheet's place in its numbers, and `SessionPools.SharedDefinition`
now takes the set's design for a pool whose other sheets stand in for it, so it opens again whole. `Entry512StandInTests` (Core) and
`Entry512StandInPoolTests` (App) hold it. The user guide, the Features page (`square-name`, and `pool-set` widened) and the Targets tour
page's load block line say both.

**Worth an article?** No: neither is research or a measurement.

## Entry 513: every new build to every store, Apple releasing by itself (2026-11-23)

- **App Store, iPhone, iPad and Mac:** `scripts/app-store.py --run`, from `testflight.yml` after every nightly and every half hour. The
  newest processed build from a nightly with published notes goes on an App Store version named by its own version, release type after
  approval, then to App Review through review submissions; one review per platform at a time, never cancelled; an approved version held
  for release is released; a turned-down version is reused by the next build and said in for-alan.md. The listing is made whole first
  (the iOS 18 to 25 sentence; for a first Mac version the iPhone listing's keywords and links, `docs/store/apple/mac-description.txt`,
  five screenshots fitted to 2880 by 1800 from the desktop screens by `apple-screens.py mac`, and the iPhone version's review contact).
  `--inspect` reads only (run 45169660718 found what the script expects). Self-test of 21 checks, held by `TestFlightTests`.
- **Submitted 2026-11-23 11:59 UTC** (run 45170084864): iPhone and iPad 1.0.242 (build 242) and the Mac's 1.0 (build 240).
- **Mac store copy numbered 1.0.<build>** (`macos-bundle.py`): every store build said 1.0, which Apple would refuse after the first Mac
  release. `MacBundleTests`.
- **Google Play production:** `play-upload.py --production` takes the closed track's newest completed release; until Google allows it,
  one dated blocked line a day in external-status.md. `play-upload-tests.py`, 19 checks.
- **Pause:** `STORE_SUBMISSIONS_PAUSED`, a repository variable or a file, in testflight.yml, play-upload.yml and store-follow.yml.

## Entry 515: the Discord bot's replies end "This is an AI generated response." (2026-11-23)

- `SIGNED` in `website/server/grouplab-discord-worker.py` is the new line; `reply_problems` refuses a reply ending with the old line or
  none, and any reply naming Alan. `discord-worker-tests.py`, 89 checks. No reply was waiting; the nine posted before are unchanged
  (request 117).
- Installed by Code at 12:15 UTC from 5eeeed2b: hashes `OK`, dry run posting nothing, backup first, one run, timer, both sites 200;
  recorded in `docs/RESTORE.md` with request 115's install of 11:02 UTC.

## Entry 514: an overnight queue (2026-11-23)

1. **Google Play's public listing:** request 118, a Discord post in Alan's voice for two or three more Android testers (12 opted in, 5
   days of 14); request 119, answers to Google's Apply for production questions from the record only, for 2 December or after.
2. **The iOS real-tap flake on Targets' keyboard Next:** GroupLab Dev's log of run 44891904639 showed the keyboard room recording the
   keyboard closed seven seconds after it came up, with the box still focused and no tap from anybody, and nothing raising the bar again.
   An input pane saying Open with no rectangle was taken for closed; now it takes the pane's own or changes nothing, the watch runs
   while a box has the focus and raises the bar again, and every close says why (`keyboard.closed why=`). `Entry514KeyboardTests`, four
   cases that fail without it; the phone suite passes (293). proved by 3 green runs of the iOS app workflow in a row, 45174815465, 45179981633 and 45187081635.
3. **Accessibility by machine:** `Entry514AccessibilityTests` (every computer screen, Settings page and window in dark, light and high
   contrast) and `Entry514PhoneReadingOrderTests` (every phone place read top to bottom by the automation tree, both themes); nothing
   found. `docs/ACCESSIBILITY-AUDIT.md`.
4. **Every file GroupLab opens:** a pooled set's file and a picture under another kind's name added to `BadFilesTests`; both pass as
   the code is. GroupLab opens no PDF.
5. **A phone photograph on Android:** the emulator's stages in three runs of the same code, in `docs/PERFORMANCE.md`: the holes 4,207
   to 6,416 ms, the codes 1,291 to 2,497. Question 119 was asked on a wrong reading (the build is already compiled ahead of time) and
   withdrawn; the measuring switch builds with Mono's LLVM code generator instead.
6. **Consistency after entry 513:** the README, the guide and the download page say every store follows the nightlies.

## Alan's queue of 2026-11-24 (in the session), part 1: the phone's Session name box, Delete this session with the sheet question, the App Store wording (2026-11-25)

**1.1. The Session name box on the phone's Targets.** A sheet with a load block has a Session name box under its picture (60
characters, "optional, such as Rifle A 140 gr"), and the picture follows it as it is typed. Print, Share the PDF, both printer-app
shares, the M834 print and the plotter page all print it in the load block's square (`TargetsPage.SessionNameFor`, `RenderOptions.SheetName`,
the computer's entry 512 rendering). The phone prints the load block blank, so the square always carries words and the name always
prints; the computer's case of a filled block's code filling the square cannot arise there. A sheet with no load block shows no box.
**Tests:** `Entry512PhoneNameTests` (2).

**1.2. Entry 495's sheet question on the phone.** Entry 505's 3.1 found nothing to ask it on, because the phone deleted no saved
session. Now a saved session's result has Delete this session: it asks first, plainly or, where pooled sets use the sheet, with the
computer's question (`SessionPools.DeleteSheetQuestion`, naming each pool); Delete takes it out of the store and out of each pool, which
keeps its other sheets, and deletes the phone's copy of the picture once no other session keeps it (`SessionStore.CountWithImagePath`,
since one picture can be several sessions, report 40); Keep it puts the choice back. A change made after deleting does not save the
session again. A pooled result keeps only Delete this pooled set. **Tests:** `Entry495PhoneDeleteTests` (2).

**1.3. The App Store wording** (docs worker). Apple's public lookup on 2026-11-25 has the iPhone and iPad copy at version 1.0.243
(released 2026-11-24 18:22 UTC; 1.0.242 on 2026-11-23 22:33 UTC), minimum iOS 18.0. README, PLATFORM-SUPPORT.md (the download page),
the user guide (PDF regenerated), Features (`app-store`, reworded at nightly 245) and docs/store/LISTING.md now say the App Store copy
installs on iOS 18 to 25 without support and follows the nightlies, each released by Apple once approved; "still needs iOS 26" and "is
with Apple for review" are retired wording. **The Mac's 1.0 is not released:** external-status.md had it in review at 21:34 UTC on
2026-11-24 and the App Store page shows no Mac version, so nothing says it is; the queue's "the Mac 1.0" was taken as still to come.

**Checks:** Mobile suite 300 passed, 6 skipped; Core 3,300 with the bench coverage line for the new classes; App suite before commit;
claims all backed, readme current, site build ok. The usage guard stops at 95 until the week resets (2026-11-26 02:00 UTC).

## Alan's queue of 2026-11-24, part 2: Pool the chosen takes any sheets, on the computer and the phone (2026-11-25)

Alan said yes to the general case of report 57's suggestion. **One planner for both** (`ChosenPools.Plan`, Core): sheets of one set
pool as the set, counted by their codes (entry 243); a loose sheet with the set's bulls stands in for a missing sheet, asking which where
several are (entry 512); **any other mix** (different designs, loose sheets of one design, or a loose sheet when every sheet of the set is
ticked already) pools as separate sheets in the order ticked, each shot about its own bull with its own sheet's scale, the model pooled
pictures have used since entry 423 (`SetPool.CompositeOfPictures`), and is saved as a pool of pictures, so it reopens, shares and syncs
as any pool does. Still refused, in amber: one loose sheet alone, and sheets shot at different distances (more than half an inch apart)
or with different calibers, because their inches do not pool; a sheet's distance and caliber are its marking's or, where the marking has
none, its session's. The words moved to Core (`PoolRefusal`) so the phone says the same. **Computer:** Session records' Pool the chosen
uses it, with the hint "Tick two or more sheets to read them as one group, each shot about its own bull; the sheets of a set count by
their codes." **Phone:** Sessions, Compare loads gains Pool the chosen under Compare; a refusal is an amber card under it, a stand-in's
question is a page of Sheet N choices, and the pool is saved and opened as a saved pool's row opens. **Look:** a DESIGN NEEDED line in
for-alan.md (where the phone's button sits, and whether a mixed pool's key names each sheet's design); built the plainest way meanwhile.
**Tests:** `ChosenPoolsTests` (4), `Report57PoolRefusalTests` (rewritten: pools, saves and reopens three mixed sheets, then refuses one
sheet, distances and calibers), `Entry512StandInPoolTests` (its last step now pools four as separate sheets), `Report57PhonePoolTests`.
Docs (docs worker): the guide's "not built yet" paragraph, Features `pool-set`, PHONE-PARITY.md and suggestions.md's issue 57 entry.

## Alan's queue of 2026-11-24, part 3: Phase 9 on the phones, Android about twice as fast to read a picture, every result identical (2026-11-25)

**Measured:** finding the holes now times its nine steps (`RenderDifferenceResult.Took`), which the phone's log writes as `read.holes`
with its cores and whether code is compiled as it runs, and `phone.detect` ends with a result fingerprint (`ReadFingerprint`, every bull's
and hole's position, diameter and bull, to the bit); the computer's bench files the same steps and prints the fingerprint. On the computer
with 2 cores a photograph's holes take 140 ms, against 5.3 to 10.1 s on the Android emulator, so the cores were not the reason: Android's
compiled code was. **Changed:** Android's Release builds use Mono's LLVM code generator (`EnableLLVM`). On the emulator, two runs side by
side (45520552937, 45520556735): start-up 1,886 to 1,290 ms, the 600 dpi scan read in 9.9 s to 4.5 s (its holes 4.3 s to 1.4 s),
switching targets 243 to 109 ms, the sweep's photographs 9.2 to 16.7 s to 3.6 to 7.8 s; **every result identical**, both pictures'
fingerprints the same in every reading of both builds; the APK 1 MB smaller, the build about a minute longer. `android-emulator.yml`'s
measuring switch is now `no_llvm`. **iPhone:** the simulator in CI runs GroupLab's code in Mono's interpreter (`jit=False`, nothing
compiled ahead of time there), 20 to 37 s a reading, so it says nothing about an iPhone, which runs code compiled ahead of time; the
device build with LLVM is tried in a measuring run, and a real iPhone's figures wait on a sitting (PERFORMANCE.md). The fingerprints
also showed that a picture reads the same every time on each platform, but the iOS simulator and the Android emulator give different
fingerprints for the same picture (arm64 against x86_64, OpenCV's own code paths among them); nothing claims otherwise. **Tests:**
`ReadFingerprintTests`; the bench coverage line for the fingerprint. Details and tables: docs/PERFORMANCE.md.

## Alan's queue of 2026-11-24, part 4: the consistency pass, hole finding on dot-printed scans checked, and a tidy (2026-11-25)

**4.1 Consistency** (docs worker, after parts 1 and 2 had updated the App Store and Pool the chosen wording): the README, the site's
sources, USER-GUIDE.md and PLATFORM-SUPPORT.md agree with each other and the code. One stale sentence fixed: TESTING-GUIDE.md said the
iPhone build "is released on the App Store as version 1.0"; it now says 1.0 was released on 17 November and each nightly that passes its
checks follows once Apple approves it (PDF regenerated). One fault in the site's build, fixed on the main model: the download page's
App Store line read only the status file's old wording ("App Store version 1.0 (build 226): released"), and since entry 513 the status
check writes "On the App Store now: version 1.0.243", so the page still said version 1.0; it now reads either (`app_store_copy`, website
build.py) and says version 1.0.243, from build 243. The platform table's iPhone column reads "first released as version 1.0 on
2026-11-17" rather than naming 1.0 as the copy. Claims all backed, readme current, consistency 0 findings, site build ok.

**4.2 Hole finding on printed and scanned sheets after report 60's fix.** The corpus: `grouplab corpus counts`, 55 of 55 images
unchanged from the record. Then a sweep (a scratch test, deleted once it had answered) of synthetic E-bull and C-bull sheets, nine .22 holes
on the print of each, the bulls printed as a laser printer's screen at 45 degrees (85 and 141 lines an inch, 30 to 60 percent covered,
as a scanner sees it: each pixel the share the dots cover) and scanned at 150, 300 and 600 dpi, each read with the scan check and
without it (as nightly 243 did):

| what was scanned | with the check | without it |
|---|---|---|
| 40 to 60 percent screens, every resolution (GroupLab's blue and red tints print at about 35 to 42 percent on a black and white printer) | every hole found that the plain black sheet finds, nothing extra | up to 86 false holes at 600 dpi with the fine screen, 24 to 35 at 300 |
| a 30 percent screen at 300 or 600 dpi | 3 to 7 of 9 | the same 3 to 7 of 9 |
| plain black print, paper grain up to 20 levels | never read as a dot pattern (texture at most 0.032, against 0.06) | the same |
| a dark backing behind the paper, solid or dots | no hole on the print found | the same: a dark hole in dark print cannot be told from it |

So the fix never removed a hole the old reading found and never added one; it took away every false hole the screens made. The two
limits are older than it: a screen lighter than about 40 percent at 300 dpi and finer, and a scan without the white lid behind the paper.
**Test kept:** `DotScreenScanTests` (a 141 and an 85 line screen at 40 and 60 percent found whole with nothing else, the false holes
without the check, plain print with grain never a dot pattern).

**4.3 Tidy, backups first** (the newest backup 2026-11-24 09:30 UTC, its last restore test passed; announced in panel.md): the packaging
build output in `out/` from 20 September (`publish`, `pubobj`, `package`, 1.16 GB, rebuilt by the packaging scripts) deleted as build
output; `out/guide`, `out/reports`, `out/screens`, `out/sample-check.png` and an old tree listing (about 105 MB, generated, untouched since
September and 11 October) moved to `C:\Dev\grouplab-trash6-11-25\`, kept 14 days; the trash day 2026-11-08 emptied by
`scripts/cleanup.py`. Left alone: `Claude outputs/` (it may be Alan's own), the Phase 0 print set in `out/` and `reference/`.

## Question 120 answered (b): LLVM on for the iPhone and iPad builds, on Android's evidence (2026-11-25)

**Done.** `GroupLabAppleLlvm` in `ios/GroupLab.iOS/GroupLab.iOS.csproj` turns on `MtouchUseLlvm` for a Release device build
(`ios-arm64`) only; the simulator interprets and never gets it, and `-p:GroupLabAppleLlvm=false` builds one without it. The switch, one
line, and its undo are in `docs/RESTORE.md`. `ios/llvm-evidence.sh` runs after the device build in `ios-app.yml` and after the signed
publish in `nightly.yml`: it counts LLVM's object files (`*.llvm.o`) and its arguments in a detailed build log, writes `ios-llvm.txt`
(kept 90 days as `ios-device-llvm` and `ios-nightly-llvm`), a line in the step summary, and a warning when LLVM was asked for and is not
seen. The detailed log itself is deleted on the runner, never uploaded, since the nightly writes it beside the signing secrets.
**Proved before the nightly:** the unsigned device build (ios-app 45543325296, on 4e9031db) says `llvm: ran`, with 230 LLVM argument
lines in its log, LLVM output files named for the assemblies (the four kept in `ios-llvm.txt` include the share extension's and
the SDK's), and two `*.llvm.o`
left in its obj folder; the device job took 5 min 34 s.

**The Mac:** the Mac App Store copy is the computer's application (`mac-store.yml` publishes `src/GroupLab.App` for `osx-arm64`), on
.NET's own runtime and compiled ahead of time with ReadyToRun since question 110; it has no Mono, so there is no LLVM to turn on and
nothing in it changed. Question 120's option (b) said otherwise, and that was wrong.

**Still to do:** the first nightly's `ios-llvm.txt` shows LLVM ran (recorded here when it has); new error reports from iPhone, iPad and
the Mac are read for anything LLVM could cause, and the switch goes off at once if one is; at request 50's sitting, with an iPhone or
iPad to hand, the sweep picture read on a build with LLVM and one without, `read.holes` and the result fingerprint compared, then the
number goes in `docs/PERFORMANCE.md`. The two DESIGN NEEDED looks from part 2 stay as built (Alan).

## Entry 516: the consistency audit of 25 November, and why the Mac App Store copy kept getting a 409 (2026-11-26)

**Section 2, the 409, first.** App Store Connect's review submissions (a read-only inspect, testflight run 45785427242) showed the
Mac's 1.0 (build 240), submitted on 23 November, **rejected** by App Review on 25 November, its review submission left in
`UNRESOLVED_ISSUES` with the item `REJECTED`. `scripts/app-store.py` then did what entry 513 designed, putting the newest build (247) on
the turned-down version, but asked Apple to review that same submission again, and Apple refuses until the rejected item is resolved:
the associated error, now printed, was "Version is not ready to be submitted yet". The refusal's associated errors had been dropped by
`said_by`'s predecessor in `scripts/testflight.py`, so the status note repeated a bare 409 for a day, and the rejection itself was said
nowhere, because a rejection was only reported when no newer build was ready. Fixed: refusals carry their associated errors (named by
kind, never by id) and where the newest version stands; inspect lists the review submissions; a rejection is said for Alan whether or
not a newer build replaces it; `Apple.submit` marks a rejected item resolved, as "Resubmit to App Review" does, and if Apple refuses
that, gives up only that answered submission and makes a new one (never one in review). **Result:** testflight run 45786792184, "App
Store, Mac: build 247 submitted for App Review as version 1.0.247". Apple's reason for the rejection is not in the API; request 121
asks Alan to copy it from App Store Connect, since build 247 will be turned down for the same reason if it is in the app or the listing.

**Section 1:** testflight.yml now asks for a publish of the site when the App Store version in external-status.md changes, as
store-status.yml does for the Store (`WebsiteWorkflowTests.BothStatusWorkflowsPublishTheSiteWhenAStoreVersionChanges`, and testflight.yml
joins the allowed dispatchers). The download page's generated "The App Store copy is version N, from build N" line is backed by a rule
in claims-backing.json, since an exact sentence would have gone unbacked, and the page been held back, with every new version.
**Section 3:** the second tester's steady use through nightly 247 (reports 54, 55, 57, 60 and issue 62) added to PLATFORM-SUPPORT.md,
the README and the download page; the Mac panel says Apple turned down the first version and the newest build went in its place.
**Section 4:** request 120. **Section 5:** the Support and Discord pages say the forum replies are often written by an AI assistant and
end "This is an AI generated response." **Section 6:** pool-set's sentence says Delete this session "asks first", reworded for
nightly 247. **Section 7:** the user guide's phone section and section 6's list name Delete this session; the PDFs regenerated.
**Section 8:** Quack's thanks names the dot-printed scans behind nightly 244's fix. **Section 9:** STATE.md rewritten; also, nightly
247's `ios-nightly-llvm` says `llvm: ran` (question 120's first check).

## Requests 120 and 121: the platform sentence, and why the Mac App Store copy crashed on launch (2026-11-26)

**Request 121, the crash.** Apple turned down Mac 1.0 (build 240), Guideline 2.1(a), "crashed on launch on Mac running macOS 27.2.1".
App Store Connect's API holds no log of it (`scripts/apple-crash-logs.py`: no diagnostic signatures on Mac builds 240 or 247, no TestFlight
crash feedback, nothing attached to the review submission). `mac-launch.yml`, run by hand on GitHub's macOS 26.7.2 machines, built
nightly 247's store copy as `mac-store.yml` does and started it on a fresh container:

| Started | Result |
|---|---|
| no sandbox, from the shell or as a double click | runs; the self-check passes |
| hardened runtime and the JIT key only | runs (JIT is fine) |
| sandbox, from the shell, as a double click, with the hardened runtime, with .NET's diagnostics off, executable renamed | aborts within a second |
| a ten line .NET program making `NSApplication`, sandboxed the same way | aborts the same way |
| a ten line Swift program doing the same, also named `.App` | runs |
| the ten line .NET program as one file, as native code, and as one file with the loose libraries, data files or a loaded library added | runs |
| GroupLab published as one file, sandboxed, ad hoc and with the hardened runtime | runs, opens its window, self-check `ok: true` in the container |

The crash report (`scripts/ips-summary.py`): main thread, `[NSApplication sharedApplication]` from Avalonia's start, `_RegisterApplication`,
`abort()`; macOS's log: "Connection init failed at lookup with error 159 - Sandbox restriction" for `com.apple.coreservices.launchservicesd`,
then "_RegisterApplication(), unable to get application ASN from launchservicesd, and this application requires an ASN, so aborting."
The nightly's own sandbox check had shown this since 18 November and was put down to the ad hoc signature, so it was let pass.

**Changed:** the Mac App Store copy is published as one file (`PublishSingleFile` in `GroupLab.App.csproj`, store copy on macOS only;
the Developer ID download and the other platforms are unchanged); `mac-store.yml`'s sandbox check stops the job instead of being noted;
`app-store.py` never resubmits a build taken back from review (`DEVELOPER_REJECTED` sets the floor, with a self-test); the menu bar says
GroupLab instead of "Avalonia Application". Held by `Request121Tests`. Request 122 asks Alan whether to take 1.0.247 out of review: it
has the fault. **Not proven yet:** a store-signed copy installed from the App Store on macOS 27; the runners run macOS 26.7.2, and
Apple's next review is that proof.

**Nightly 248** carries it. Its Mac App Store job skipped itself: the nightly ran for a screenshot commit on top of the commit it tagged, and
the job looked for a tag on the run's commit only. Started by hand, 248's store copy passed the sandbox check (now a gate), was signed,
uploaded and given to GroupLab Team; the job now also takes a numbered nightly released after the run began. It waits behind 1.0.247's
review until request 122 is answered.

**Request 120.** The proposed platform sentence and the Mac line, as written, in `docs/PLATFORM-SUPPORT.md`, so the README and download
page; "Other platforms get proper attention once the pace of change slows" went with them; the three old phrases are retired.

## Entry 517: the scale asked for where marking by hand lands, and the phone's "Which target is this?" one size (2026-11-28)

Two problems a user told Alan about directly; both are in docs/notes/error-reports.md.

- **Section 1, the scale.** On the computer the length and rectangle tools did ask for the true length, but only after points were
  tapped, and after Mark it by hand nothing but the status line said so; the Scale part of the right column was under the setup, below
  the fold at 1280 by 720. `MainWindow.ScaleAsk.cs` puts Set the scale at the top of the right column from every way into marking by
  hand (the which-target question, the sheet problem, the sheet chooser, whose own Mark it by hand picked no tool, Find holes without a
  scale, and coming back from a store-bought target) until a scale is set, with the three ways to give one and the inputs moved inside.
  The phone was checked and has no such gap: its marking by hand opens at the scale step.
- **Section 2, the size.** Measured headless: the computer's question is 500 by 365 the first time and the second, at 1280 by 720, 1060
  by 720 and 1920 by 1080. The phone's opened as a card over the list behind it, and Back from a choice came back to that list, full
  screen; it now fills the screen and Back comes back to it (`ProblemSheet.Over` with `fill`). The phone's first choice's title was in
  the color meant for amber on a clear row, so it never showed; a row that is primary is now tinted amber with its words in the text
  color (`PhoneStyles`).
- **Tests:** `Entry517Tests` (the card, its inputs, its place, and going once a scale is set; the size first and after at three sizes),
  `Entry517PhoneTests` (full size first and after Back at three sizes, the first title's color, dismissing still shows the list), and both
  sweeps (`DesktopSweepTests.WhichTargetIsOneSizeEveryTime`, `MobileSweepTests.WhichTargetIsOneSizeEveryTime`).

## Entry 518: entry 517's two problems were on Android; the phone's scale path rechecked (2026-11-28)

- **Every Android route from "Which target is this?"**, walked in the code and the headless phone: "It is a GroupLab sheet" leaves the
  list of sheets, each with its size; a store-bought target recognized with no size chosen opens marking at its scale step; Find holes
  is offered only once a scale is set; Share and the camera ask the same question. "It is a store-bought target" opens the steps that
  save a reference file for the project, which give the open picture no scale.
- **The cause:** the one way to a scale, Mark it by hand, had a title that did not show (entry 517 fixed the color), so the person saw
  no way to set one. Come back to from either choice, the question now says first that the picture still has no scale and that Mark it
  by hand gives it one, a length you know such as the target's printed size typed in (`OpeningWords.StillNoScale`, `Entry517PhoneTests`).
- **Records:** both entry 517 reports in error-reports.md now say Android and what nightly 251 fixes on the phone; Alan's line in
  for-alan.md says it in the words that fit Android.

## Entry 519: the consistency audit of 28 November, and error report 64 (2026-11-30)

- **Error report 64 (and issue 9 reopened, the same session), Android, nightly 249:** the phone's page of choices for a picture it could
  not read was wrapped in two scrollers round one list; Cancel on marking by hand showed the second while the first still held the list,
  and the layout threw "already has a visual parent". One scroller now (`ResultView`); `ErrorReport64Tests` threw the report's error
  before and passes after. No other phone page wraps one list twice.
- **Finding 1, the Mac App Store card:** generated from external-status.md (`mac_store_card` in website/build.py), so it says version
  1.0.248 is waiting for review today and follows each Mac review by itself; its claims backing is a rule, like the iPhone panel's.
- **Finding 2:** docs/MAC-APP-STORE.md opens with 240 turned down, 247 withdrawn and 248 in review.
- **Finding 3:** the dark sheet behind the target on the glass, on Shoot a target's step 5 and in TESTING-GUIDE.md (its PDF regenerated).
- **Finding 4:** the home page's LOADS card says two or more loads.
- **Finding 5:** PHONE-PARITY.md's `compare`, `other-targets` and `problem-dialog` rows carry suggestions 62 and 63 and entries 517 and 518.
- **Also:** README's "What is not finished yet" names the Mac App Store's state.

## Entry 520: the consistency audit of 1 December (2026-12-03)

- **Finding 1, suggestions not counted:** nightlies 245, 249 and 251 each carried a change asked for in the Discord (suggestions 61, 62
  and 63) whose commit had no Reported-via trailer; an `attributions` record for each in docs/release-note-corrections.json makes the
  running total 9 changes people suggested (README regenerated). `release-notes.py` now fails a new commit whose note names a
  suggestion with no Reported-via trailer, as it does for an error report; its self-test holds the pattern.
- **Finding 2, "(Report 64)":** nightly 252 is published, so its note stays as it is; a new note saying "(Report N)" is refused from
  here on (self-test: refused in a new note, not in an old one).
- **Finding 3:** TESTING-GUIDE.md's macOS item says the Mac copy is not in the Mac App Store yet, and the download page says where its
  review stands; testing-guide PDF regenerated.
- **Finding 4 (optional), not done:** Compare loads on the phone cannot be reached by the screenshot scenario without new steps (a
  load on a sheet, or sessions of two loads); the tour says "not yet pictured there", which is true.

## Entry 521: Compare loads lettered in the order ticked (suggestion 67, 2026-12-03)

- **Order:** Session records on the computer and Compare loads on the phone keep the rows ticked as a list in the order ticked
  (`SessionPools.Tick`): a row unticked and ticked again goes to the end, one ticked twice stays put. `SessionPools.Chosen` returns the
  sessions and pools in that order, so the letters A, B, C, the colors, Where each center sits and its table, the range charts and the
  exported page all follow it. One line under the comparison on both screens says so; the phone's choosing page asks for them in that order.
- **Pool the chosen:** both screens now take the sheets in the order ticked, so "in the order ticked" in its words is true; a mixed pool is
  saved with its sheets in that order. A set still counts its sheets by their codes.
- **Tests:** `Entry521TickOrderTests`, `Entry521PhoneTickOrderTests`, `ChosenPoolsTests.TickedRowsKeepTheOrderTheyWereTickedIn`;
  `PoolRecordTests` now expects the order given.

## Alan's request of 4 December: the evening's Discord posts, and Google's refusal of Play production (2026-12-04)

- **Discord:** two threads had new posts. Error report 68 (bug-reports, nightly 254 on a Mac): two copies of one sheet of a set, pooled as
  separate sheets since error report 66, opened as "Marked by hand" with no sheet picture and no rings. Cause: a pool of separate sheets
  was opened with no design on the computer when pooled and on both platforms when reopened. Fixed: where every sheet prints the same bulls
  ring for ring in any ink (`SetPool.SameBulls`, `anyInk`), the pool keeps the first sheet's design (`SessionPools.PicturesDesign`);
  `ChosenPoolsTests.SheetsWithTheSameBullsPooledAsSeparateSheetsKeepTheirDesign`, `Report57PoolRefusalTests`. The post's request B (bulls
  in the same places but another shape) is suggestion 68, waiting for Alan. Issue 67: the poster confirmed entry 521 works; thanked, closed.
  Replies 68-1, 68-2 (`post-after: nightly 255`) and 67-4 written.
- **Google Play production:** applied for 2026-12-03, declined 2026-12-04 ("more testing required"; 14 more days of closed testing with
  real testers). Request 125 opened (reapply no earlier than 2026-12-18, 12 or more testers opted in throughout, the reapplication answers
  drafted from the Android error reports 45, 51 to 53 and 64, the two problems told to Alan on 28 November, the suggestions built, and
  nightlies 237, 240, 241, 242, 251, 252 and 254); request 118's Discord post rewritten to ask for more testers and two weeks of use.
  Every page saying production follows now says Google asked for more testing (see entry 522 section 1). **The opted-in count:** not
  readable by Code; the publishing interface's testers resource lists only the Google Group on the track, so it is in Play Console.

## Entry 522: the consistency audit of 4 December (2026-12-04)

- **1, Play wording:** overtaken by Google's refusal the same evening; the download card, /android-test/, PLATFORM-SUPPORT.md (README,
  download page) and ANDROID.md say Google asked for 14 more days and GroupLab applies again no earlier than 18 December. Making the
  card follow external-status.md is not done: the play block cannot tell a pending application from a refusal.
- **2, nightly 253's count:** an attribution of one more fix (`docs/release-note-corrections.json`); running total 19 fixes from 26 error
  reports. `release-notes.py` now counts each fixed note naming its own error report as a fix with its own post when Reported-via gives one
  source with that many, and fails the commit when the counts differ (`split_reports`, three self-test checks).
- **3, the Mac tester's range:** the same tester sent every Mac post since nightly 236 (checked on the issues, no name written); the
  three places now say "every few builds since nightly 236", with the backing extended.
- **4, PHONE-PARITY.md:** suggestion 67 on `compare`; error report 66, entry 521 and error report 68 on `pool-set`.

## Entry 523: three jobs that need nobody (2026-12-07)

- **1, the iOS real-tap flake on Targets' keyboard Next.** Two causes, from the runs' own logs. **Run 44906341195, first attempt:** the
  window found `LightDismissOverlayLayer` over Next for the whole Targets part: the tap that focused the distance box lasted long enough
  to count as holding it and opened the box's Cut, Copy and Paste menu, whose layer takes the next press only to close itself. Entry 447
  had turned holding off for that press on the box, but Avalonia's hold gesture asks the element that has the pointer captured or under
  it (its `Gestures.cs`), here the box's text presenter, and `IsHoldingEnabled` is not inherited (checked headless: `inherits=False`, the
  inner parts still `True`), so the hold-off never took effect. Now holding is off on the box and every part inside it until the release
  (`KeyboardRoom.HoldOffForAFocusingPress`), and the box's menu lets its closing press go on to what lies under it, as the system's own
  edit menus do (`KeyboardRoom.MenuLetsThePressThrough`, logged as `keyboard.menu`), so with the menu open Next works in one press;
  the tap check counts such a menu as no cover (`PressGoesThroughTheMenus`). **Run 45549873792:** the simulator's screen thread stood
  still for 6.3 s after the first keyboard, the system then closed the keyboard by itself with the box still focused, before the press,
  and the press landed on the page. GroupLab cannot keep a keyboard the system takes away, so a hold on the bar that finds this taps the
  field again with a real press, waits for the keyboard and presses the bar again (`Scenario.KeyboardWentByItself`,
  `scenario.keyboard-gone` in the log). `Entry523KeyboardTests` (four; three fail without the fixes); the phone suite passes (317, 6
  skipped). Proved by three green iOS app runs in a row, 47783512101, 47791096367 and 47797307215, every real-tap step passing.
- **2, phone tour pictures.** The emulator's walk (`phone-screens.json`) now scrolls a result to its figures, makes a second load with the
  new `second-load` step (the newest session of the sample sheet as First load and a copy a week before as Second load, as the desktop's
  Compare loads picture is made), ticks both and compares them. Emulator run 47784301615 took `fold-figures` and `fold-compare`, light
  and dark; the tour's Showing the work and Compare loads pages show them, with their parts and steps, and no longer say "not yet
  pictured". **Ballistics not done:** opened from the result it shows "Rifle: none, Load: none" and "The solver needs a rifle and a
  load", not the dope or the hit chance its page describes, so it is out of the walk, its two pictures removed, and it stays "not yet
  pictured" until the walk can enter a rifle and a load. Nothing else in the README or on the site referred to these pictures.
- **3, Entry507SplashTests on this computer.** The splash kept two `SolidColorBrush` objects in static fields; a changeable brush
  belongs to the thread that made it, which is whichever thread first touches the class. Two of its tests (the version line and the
  shot counts) run on ordinary test threads; where one ran first, the brushes were made there, and the six that draw the splash on the
  screen's thread failed with "The calling thread cannot access this object because a different thread owns it". Reproduced on the old
  code by touching the class from a plain thread first; the order is the runner's choice, which is why CI never met it (a whole App run
  here on 2026-12-07 passed even before the fix: 701 passed, 43 skipped). The brushes are immutable now, which belong to no thread;
  `Entry523SplashThreadTests` fails on any static field of the splash that belongs to a thread.

## Entry 524: the consistency audit of 7 December (2026-12-08)

Nine small findings, all fixed in one commit. The release line every nightly appends now names every platform and never says unsigned, and `scripts/platform-support.py --check` fails if it does either; the Features page counts an iPhone and iPad feature as a phone feature; the phone's Compare loads and figures pictures are on the Features page; the README's Mac App Store line names no version; the releases page, the tour and the README say how often builds and pictures really follow the application; nightly 258's internal note about Ballistics is corrected for later builds; the platform statement's "them" is repaired. Site build, its four test files, claims, README and platform checks pass.

