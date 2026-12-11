# GroupLab on iPhone and iPad: the plan

NOTES-FROM-PLANNING.md entry 278 section 6 and entry 279 section 1. Alan decided on 2026-09-28 that GroupLab will be built for iOS. He
enrols in the Apple Developer Program as an individual from his iPad mini (6th generation). He has no Mac and no iPhone, and the plan needs
neither: GitHub's Mac machines build and sign every build, and TestFlight puts it on the iPad mini, and later on testers' iPhones. GroupLab 1.0 was released on the App Store on 2026-11-17, and TestFlight's public beta carries the nightlies.

**Status, 2026-11-17: GroupLab 1.0 (build 226) is released on the App Store; TestFlight's public beta carries on with the nightly builds.**

This is a plan with sizes. Nothing here is built yet except where a line says so.

## 1. What carries over unchanged

Everything below the screen is already platform-free .NET and runs on iOS as it is:

- `GroupLab.Core`: the target format, the renderer, detection, registration, the statistics, the ballistics, the picture check, the
  sessions database (SQLite through Microsoft.Data.Sqlite) and every figure and word the phone shows.
- The phone's screens that are Avalonia controls, not Android ones: the result, the figures, Sessions, Ballistics, Targets, Settings,
  Compare, Shots Needed to Zero, the first run, the printer check and the CSV import. **Moved (entry 290):** they are in
  `mobile/GroupLab.Mobile`, a plain .NET library the Android head links and the iOS head will, and the few Android calls in them are behind one interface,
  `IPhonePlatform`: the app's folders, the bundled sheets, a reduced decode, the memory budget, the camera, sharing, printing, pasting,
  and the update card. Because it is plain .NET it builds and is tested on any machine; `MobileProjectTests` holds it free of Android
  and iOS calls.
- The desktop's shared pieces the phone already links: settings, the plot, the curves, unit taps, the diagnostic log and error reports.

## 2. What is new, and how big

| Piece | What it is | Size |
|---|---|---|
| The iOS head | `ios/GroupLab.iOS`, an Avalonia iOS application, bundle ID `org.grouplab.app`, iPhone and iPad, with the shared mobile screens | 3 to 4 days, most of it moving the screens into the shared project |
| OpenCV for iOS | OpenCV and OpenCvSharp's native half built as a static framework for iOS arm64 (and the simulator), with the same modules as Android's `android/opencv/build-extern.sh`: the ArUco and AprilTag 36h11 detector, the QR readers, calib3d, imgproc; linked statically, since iOS loads no outside library | 2 to 3 days, most of it the first CI build |
| The camera screen | AVFoundation: a capture session, the preview layer, a photo output and a video data output for the live analysis at 1920 by 1440, 4:3 throughout; the same Capture B design, Guided and Manual, the picture score, the bubble level from Core Motion, and the torch, whose level iOS lets an application set while the camera runs; hosted in the Avalonia screen as a native view, as on Android | 4 to 5 days |
| Printing, sharing, files | The iOS print sheet, the share sheet, and the files picker through Avalonia's storage provider | 2 days |
| The OLED rules | The black idle screen while not in use, the screen kept awake only while a sitting drives it, and every setting put back | half a day |
| The build | A job on GitHub's `macos-26` machine with Xcode 26 that builds, signs and sends each nightly to TestFlight (section 3) | 1 to 2 days, most of it waiting for builds |

About three weeks of work in all, done a piece at a time around the rest of the inbox.

**OpenCV for iOS is built (entry 290 section 2).** `ios/opencv/build-extern.sh` builds OpenCV and opencv_contrib 4.13.0 as static
libraries, with the same modules as Android and none that need the camera, the screen or the GPU, then OpenCvSharp's native half from the
same tag as the managed package, cut to the same bindings as on Android and made a static library. It does this twice, for iPhone and
iPad (iphoneos arm64) and for the simulator on Apple silicon (iphonesimulator arm64), both with iOS 18.0 as the lowest version, merges each
into one archive with every third party library OpenCV built, checks that the archive defines the entry points GroupLab calls, and wraps
the two in `OpenCvSharpExtern.xcframework`, zipped with its SHA-256. The `ios` workflow runs it on `macos-26` with Xcode 26, caches the
result under a key made from the script, so it is rebuilt only when the script changes, and keeps it as the artifact `ios-opencv` for
thirty days. The head links it statically and calls it through `__Internal`.

**The lowest iOS version: 18.0 to install, 26 supported** (entry 505 section 1, 2026-11-20, Alan's answer to entry 502: the middle way plus a warning screen). Entry 206 section 4 had worked the floor out as an iPhone 11 on iOS 26 or later, which stays the supported version: iOS 26 runs on
every iPhone from the 11 of 2019 on and on the iPad mini (6th generation), which is the test device; one floor lets the camera code use
one set of AVFoundation calls with no version checks; and nothing older can be tested, since there is no device to test it on.

**Could it be iOS 18? Measured 2026-11-19 (entry 502); chosen 2026-11-20 (entry 505).** Someone asked; Alan wants the answer without being tied
to old phones. On the trial branch `ios/floor-18-trial` (never merged) the app, the share extension and OpenCV were built for iOS 18.0
with Xcode 26 and the iOS 26 SDK, and the `ios app` workflow ran once there (run 44559880612):

- **It builds with nothing to change.** No call GroupLab makes needs anything newer than iOS 18: the platform analyzer listed 0
  warnings on the simulator build, and the device build passed with warnings counted as errors. That covers the camera, the photos and
  files pickers, the share extension, printing, text sizes and the window code. The one version check in the iPhone code is about the
  top of the range, not the floor: iOS 27 retires `canOpenURL`, and the photos self-test stops asking it from 27 on. The Duo work
  (entry 480) is the same: it is about the SDK GroupLab is built with, and adds nothing an iOS 18 floor rules out.
- **It runs.** On an iPhone 16 Pro Max and an iPad mini (A17 Pro), both on iOS 18.6, all 88 self-test checks passed and none failed (the
  screens, the pickers, the share and print sheets, OpenCV and the sample scan, 25 shots and mean radius 0.232 in as on 26), and the dark
  theme, the iPad, landscape and the desktop comparison passed too. Real taps and the camera itself were not run: the simulator has no
  camera and the Real taps leg is not in this workflow. GitHub's Mac image carries no iOS 18 simulator, so the run downloaded iOS 18.6
  (8.86 GB), about 18 minutes before the boot.
- **Apple would take it.** Uploads must be built with the iOS 26 SDK, which does not change, and must run on iOS 13 or later (Apple's
  upcoming requirements, since 2026-09-09); App Store Connect keeps no floor of its own, and `scripts/testflight.py` never reads one.
- **Who it helps.** Per Apple's lists, iOS 18 runs on the iPhone XS, XS Max and XR (2018) and the iPad 7th generation (2019), and iOS
  26 does not; every other device on iOS 18 can install 26 for free, and is better served by updating.
- **What it would cost to keep.** Today no code: 0 version checks, and none of the 75 iPhone changes since 2026-09-19 used a call newer
  than iOS 18. Testing it every night would be one more Mac leg of about 55 minutes (37 for the simulator job, 18 for the runtime), free
  on this public repository but on the Mac runners that already left nightly 232 without one twice. The real cost is the unknown: no
  device on iOS 18 to try the camera on, and every error report from one would have to be weighed.
- **The way out, now live and unchanged.** The floor goes back to 26, with no fallback ever written, at the first of: the platform analyzer
  flagging a call (it fails the build already, so nobody can add one by accident), a fix or feature that would need different code on
  18, or Apple's last security update for iOS 18. Whoever installed GroupLab keeps the build they have, and the App Store offers a person
  who once downloaded GroupLab its last compatible version (Apps & Purchase History); somebody new on iOS 18 could no longer get it.
- **The middle way, now chosen.** The floor is 18 and nothing is promised beyond the build passing: no iOS 18 leg, no testing on 18, and the way
  out above. On a device below iOS 26 a warning screen comes first, and the person must accept no support and no guarantee to go on.

Keeping iOS 26 was the recommendation ((a) of entry 502); Alan chose the middle way with the warning screen on 2026-11-20 (entry 505).

**What is built (entry 290 section 2 items 3 and 4):** the head, `ios/GroupLab.iOS`, with the shared screens, the sheets in its bundle,
the icon from the desktop's mark, OpenCV linked statically, and the camera's place holding the files picker until the camera arrives. The
workflow `ios app` builds it for the simulator and for a device, unsigned, and runs a self-test on an iOS 26 simulator: every place along
the bottom is opened and photographed, the imaging is checked on a rendered sheet, and the committed sample scan is analyzed through the
phone's own pipeline and compared with the desktop running the same checks in the same job.
Since 2026-12-11 (Alan's queue, item 1, after request 126) the simulator app is built as a device builds it
(`GroupLabDeviceLike`: the device's managed static registrar and LLVM; Mono stays a separate library, which the simulator needs), and
the nightly starts that build twice before it builds anything for a device (`ios/launch-like-device.sh`): if it ends by itself or
leaves a crash report, nothing is signed or sent to TestFlight or App Review. The first runs of the check caught two launch crashes of
the check's own making, a missing library and an invalid signature, each with dyld's or the kernel's crash report.

**The camera (entry 290 section 2 item 5):** built in `ios/GroupLab.iOS/Camera`, Capture B as on Android. An AVFoundation session on the
back wide camera in the 4:3 mode whose stream is nearest 1920 by 1440 (`PhoneCamera.ChooseMode` in Core, the rule CameraX follows on
Android), its preview shown whole, a photo output taking that mode's largest 4:3 picture as a JPEG (a HEIC is turned into a JPEG, since
OpenCV on iOS reads none), and the stream's luminance judged frame by frame by the same Core rules as on Android. Guided and Manual, the
torch (off, on, or automatic in five steps of strength by the same TorchGovernor as on Android, and always off once the picture is taken), tap to focus, the level from Core Motion's gravity turned with the
screen, and the camera let go in the background and taken again in the foreground. The overlay is UIKit's own views in one native view,
for the reason Android's is Android's. The iPad mini has one camera at the back, so there is no lens button. Core Motion's gravity needs
no permission, so the only question iOS asks is the camera's. On the simulator, which has no camera, Take a picture opens the files
picker instead, and the self-test proves that it does and that a picture which is not a JPEG comes out as one.

**Sharing, printing, pasting and the idle screen (entry 290 section 2 item 6):** the simulator's self-test hands a GroupLab PDF of the
sample sheet to Share and to Print and checks that iOS's share sheet and print sheet each open and close with GroupLab still there, puts
the sample scan on the pasteboard and presses Paste a picture on Capture through to a saved session, and `ios/selftest.py` reads the idle
screen's screenshot and fails unless it is black to every edge, the strips behind the status bar and the home indicator included.

**Pictures from anywhere (entry 292 section 2):** built in `ios/GroupLab.iOS/Photos` and `ios/GroupLab.Share`. **Choose a photo**
opens the Photos picker (`PHPickerViewController`, images only), which shows the whole library, photographs kept only in iCloud Photos
included, and asks for no permission, since GroupLab sees only what is chosen. It asks for the photograph as it was taken (the current
representation, the file itself, never a copy made for the screen); one kept only in iCloud downloads through the item provider, whose
progress is the same progress line and **Cancel** as on Android, and Cancel stops the download. **From another app** opens Files
(`UIDocumentPickerViewController` for `public.image`), which reaches iCloud Drive, Google Drive, OneDrive, Dropbox and every other
installed Files provider, and downloads a cloud file itself before handing it over. iOS gives no app a way into another app's library, so
**Google Photos reaches GroupLab by sharing**: a share extension, `org.grouplab.app.share`, puts GroupLab in the share sheet of Google
Photos, Photos and every other app, copies each shared picture whole into the app group `group.org.grouplab.app`, and opens GroupLab at
`grouplab://shared`; document types make **Open in GroupLab** work from Files and other apps. Either way the picture goes straight into
analysis, several shared at once as a set, one per sheet; a share the extension could not open GroupLab for waits and is read the next
time GroupLab opens. A HEIC photograph is written as a JPEG for OpenCV, at full size and without its location. Whether the device is
online comes from Network's path monitor, so a photograph that could not be fetched is said to be for that reason. The simulator's
self-test opens and cancels both pickers, reads the sample scan into analysis through **Open in**, and through a share left in the app
group as the extension leaves one and opened at `grouplab://shared` through iOS by the call the extension makes; the workflow checks
that the extension is inside the application and that iOS registered it. When the simulator itself opens that address, iOS asks "Open in
GroupLab?" first, which is why the sitting checks what a share shows. The signed build signs the extension with its own App Store profile, for `org.grouplab.app.share`, and
both profiles carry the app group (section 3).

## The first TestFlight sitting

What only a device can prove, checked on the iPad mini with the first TestFlight build that carries the camera. Each line is a yes or a
no, and a no comes back as a note with what was seen.

1. **The question.** The first Take a picture asks for the camera in iOS's own words and GroupLab's sentence; after Allow, pressing again
   opens the camera. After Don't Allow, GroupLab says so and does not crash.
2. **The preview fills 4:3.** The whole picture is shown, nothing cut from its edges, with black bars rather than a stretch, upright and
   in portrait, in both landscapes and upside down.
3. **The panel.** Back, the instruction, the torch, the checks line and the quality bar are all visible above the preview, the preview
   starting under the panel (entry 313 section 2), and none is under the status bar or the home indicator; the shutter and the two modes are under the camera and answer a tap.
4. **Guided fires.** Over a printed GroupLab sheet the words settle (no flicker between Move closer and Move back), the ring fills, and
   the picture is taken by itself about a second after the words say Hold it there (entry 311 section 1).
5. **Manual shutter.** In Manual the picture is taken only when the shutter is pressed; the mode is remembered after closing GroupLab.
6. **The torch.** Torch: On lights it at full strength while framing, and it goes off the moment the picture is taken; Torch: Off never
   lights it. After Back, and after a picture, it is off. **On Auto (entry 302)**, in a dim room it comes on at the lowest of its five levels and steps up a level at a time, about
   every second and a half, only while the paper is still dim; over glossy paper, or with a bright spot from the torch on the sheet, it
   steps down or goes off, and does not come back up to the level that glared; on paper already bright it goes off. It never flickers.
   The log's `camera.torch` lines give each change, its level of five and its reason, which the sitting's notes can quote.
7. **How far away.** The same sheet photographed at 1.5, 2, 2.5 and 3 ft (45, 60, 75 and 90 cm), flat and upright at a backer: at which
   distance the corner codes stop reading (question 77, answered "A and B": the guide says about 2 ft until this measures it).
8. **The level.** Flat over a sheet on a table the dot sits in the ring and the whole crosshair turns green, as on Android (entry 311
   section 2); raising an edge sends it toward that edge, in portrait and in landscape. The log's `camera.level` lines give the gravity,
   the screen's turn and the tilt, when it turns green or stops and every two seconds.
9. **Background and foreground.** With the camera open, go to the Home Screen and come back: the preview runs again, the torch is as
   chosen, and the analysis carries on. The same with the iPad locked and unlocked, and with Split View or Slide Over opened over it.
10. **End to end.** The picture taken is read: the picture check shows, then the result with the holes, and the session is saved with
   the sheet named; a picture taken in landscape is read the right way up.
11. **The shutter's timing.** The press is answered at once, with iOS's shutter sound and the white flash, within about 0.3 s, and the
    result follows as soon as the reading allows. Measured from a screen recording started in Control Center, frame by frame from the
    press to the flash and to the result; the log's `camera.shutter` lines hold the same steps, but the iPad cannot hand its log over yet.
12. **Tap to focus.** A tap on the preview sharpens that part of the sheet and holds it until the next tap.
13. **The Photos picker (entry 292).** Choose a photo opens Photos with no question about access; a photograph on the iPad is read
    at its full size, and a HEIC one reads the right way up.
14. **A photograph kept only in iCloud.** With Optimize iPad Storage on, a photograph not on the iPad downloads with the line saying how
    far it has got, and Cancel stops it and returns to Capture. The same with Wi-Fi off says the iPad is offline.
15. **Files.** From another app opens Files; a picture from iCloud Drive and one from Google Drive or OneDrive, where installed, are read.
16. **Shared from Google Photos.** GroupLab is in Google Photos' share sheet; sharing a photograph there opens GroupLab and reads it straight
    into analysis, with no question from iOS in between, or with only its "Open in GroupLab?" (note which). The same from Photos, and
    with three shared at once, which are read as a set.
17. **Open in GroupLab.** From Files, Share, then GroupLab in the row of apps (or Open in), opens GroupLab and reads the picture.
18. **A share while GroupLab is closed.** Quit GroupLab, share a picture into it: it opens and reads it. If iOS will not let the share
    sheet open GroupLab, the sheet says the picture is waiting, and opening GroupLab reads it.
19. **The sheet beside the numbers (entry 290 section 6).** On the iPad mini in landscape, a result shows the sheet on one side and
    the numbers on the other, and turning the iPad back to portrait puts them one above the other again. The iPhone simulator cannot
    show it: in landscape it is 832 points wide inside its safe area, and the side by side layout starts at 840.

## 3. Building without a Mac

The nightly workflow gains an iOS job on GitHub's `macos-26` runner, free for a public repository, with Xcode 26. It builds the head,
signs it with the distribution certificate and two App Store provisioning profiles, one for the application and one for its share
extension, and uploads it to TestFlight with the App Store Connect API key. The signing material and the key are secrets Alan sets himself
with `gh secret set`, request 55 in `docs/notes/for-alan.md` says how; neither session ever sees them. Until all eight are there, the job
builds without signing and uploads nothing, so a nightly never fails for want of them. The secrets it reads: `APPLE_TEAM_ID`,
`IOS_DIST_CERT_P12`, `IOS_DIST_CERT_PASSWORD`, `IOS_PROFILE`, `IOS_SHARE_PROFILE`, `APPLE_API_ISSUER_ID`, `APPLE_API_KEY_ID` and
`APPLE_API_KEY_P8`.

**The share extension (entry 292 section 2.3) needs its own identifiers in the Apple Developer site**, beside the application's:

1. An **App Group**, `group.org.grouplab.app` (Certificates, Identifiers and Profiles, Identifiers, App Groups).
2. The application's App ID, `org.grouplab.app`, with the **App Groups** capability on and that group ticked.
3. A second App ID, `org.grouplab.app.share`, for the extension, with **App Groups** on and the same group ticked.
4. A second **App Store** distribution profile, for `org.grouplab.app.share`, made with the same distribution certificate; and the
   application's profile made again (or edited and downloaded again) after step 2, so it carries the group.

The application's profile goes in `IOS_PROFILE` and the extension's in `IOS_SHARE_PROFILE`, each as base64. The signed publish gives each
project its own profile (`GroupLabAppProvision` and `GroupLabShareProvision`, which `scripts/ios-signing.py --properties` builds), because a
single profile given on the command line would reach the extension too; `ios/signing-dry-run.sh` proves that with made-up values in every
nightly and every push to an `ios/` branch, and after the publish the job checks that the package carries the extension and that each
bundle holds its own profile.

**In every nightly (entry 290):** the nightly's `ios` job builds GroupLab for iPhone and iPad with the nightly's version on `macos-26`,
with OpenCV from the `ios` workflow's cache. It is not among the jobs publishing waits for, so the other builds are never held up by it.

**The check that decides (entry 290):** `scripts/ios-signing.py --check` reads the eight and prints one line for each, set or not and
whether its shape is right, never a value. None set: the build is not signed and nothing is sent, exit 3. All eight set and right: it
signs. Some set, or one malformed: it fails, naming the secret and what is wrong with it (a team ID that is not ten capitals and digits, a
certificate that is not base64 or not a .p12, a profile for another team or another app than `org.grouplab.app` or, for the extension,
`org.grouplab.app.share`, a profile without the app group `group.org.grouplab.app`, an issuer that is not a UUID, a key that is not a
.p8), so a mistake is found on the night it is made. Its self-test runs with made-up values in every build.

**GroupLab Dev for iPhone and iPad (entry 315's amendment):** the same sources built with `-p:GroupLabDev=true` make a second
application, `org.grouplab.app.dev`, named GroupLab Dev under its own light icon, with its own app group `group.org.grouplab.app.dev`,
share extension `org.grouplab.app.dev.share` and address, so it installs beside GroupLab. Its Info.plist and entitlements are made from
GroupLab's own by `scripts/ios-dev-app.py`, and a test fails while they are out of step. Only GroupLab Dev carries the developer tools,
starting with scenario files (entry 315 section 2); they are compiled out of GroupLab, not hidden, and a test and the `ios app` workflow
both check that GroupLab carries none of them. The `ios app` workflow builds GroupLab Dev for the simulator and runs a scenario in it.
GroupLab Dev also carries the automation bridge (entry 315 section 1), as on Android: bound to 127.0.0.1 only, so iOS asks for no local
network permission, reached with `scripts/app-bridge.py --platform ios`, which forwards the port with `pymobiledevice3 usbmux forward`
and reads this run's key from `Documents/bridge/key`; docs/ANDROID.md describes its commands and what it cannot do yet.
GroupLab Dev also has the replay camera (entry 315 section 3): the same clip format as Android, recorded into `Documents/clips/` and replayed through the same shared code; docs/ANDROID.md describes it.
The nightly's `ios-dev` job builds it for a device every night and, once `IOS_DEV_PROFILE` and `IOS_DEV_SHARE_PROFILE` are set (request
61), signs it with the same certificate and sends it to TestFlight for the internal group only; `scripts/ios-signing.py --check-dev`
decides, and a missing or malformed profile is a warning, never a failed nightly.

Alan installs from TestFlight on the iPad mini. iPhone testers come later, by TestFlight invitation.

## The iPhone Duo (entry 480, 2026-11-07)

Apple's iPhone Duo, on sale since 2026-10-23, has a 5.4 in outer screen and a 7.6 in inner screen that opens like a book. Only an
application built with the iOS 27.1 SDK or later fills the inner screen; an older one is shown there in an iPhone-shaped window. Every
GroupLab build so far, nightly 222 included, is built with Xcode 26 and so is shown that way.

**What is ready.** GitHub's `xcode-27` image (macOS 27, arm64) has Xcode 27.1 as its default and an iPhone Duo simulator under iOS 27.1.
Microsoft's first workload set for Xcode 27.1, 10.0.402.1, compiles GroupLab (the one call iOS 27 retired, `CanOpenUrl` in the
self-test, is asked only below 27 now). `scripts/ios-xcode27.py` makes the whole change to a workflow: the runner, Xcode 27.1, the
workload set it is given in place of the rollback to 26.5.10318, the iOS 27 simulators, and a leg on the iPhone Duo that runs the tour
upright and on its side and records each screen's size. The lowest iOS stays 26.

**What it waits on, and what to watch for.** The 10.0.402.1 workload trims away properties and events a library implements explicitly
(IL2037, ios app run 42344190162), here Avalonia's application delegate, view controller and text input, which is what typing uses.
That is [dotnet/macios issue 26969](https://github.com/dotnet/macios/issues/26969): fixed upstream, and its maintainer said on
2026-10-22 it will be in the next .NET 10 release. Silencing the error could ship a TestFlight build where the keyboard does not work,
so nothing is moved until a workload set after 10.0.402.1 carries the fix. Then: `python scripts/ios-xcode27.py
.github/workflows/ios-app.yml <version>`, start ios-app.yml, and once it is green the same on `nightly.yml`, with `IosSigningTests`'
runs-on line changed in the same commit. Nothing is needed from Alan. **Checked 2026-11-08:** issue 26969 still open; the only later workload set, 10.0.403 (published 2026-10-25), carries the same iOS manifest, 27.1.10018, so it holds no fix. What to look for is a workload set whose `Microsoft.NET.Sdk.iOS` is past 27.1.10018, or a dotnet/macios release after 27.1.10018. **Checked 2026-11-15
(entry 480's dated check):** issue 26969 was closed on 2026-11-11, and workload set 10.0.404 (package 10.404.0, published 2026-11-10)
carries iOS 27.2.10000, which wants Xcode 27.2; GitHub's xcode-27 image has it. `scripts/ios-xcode27.py` now takes the Xcode as a third
argument (`... 10.0.404 27.2`; the set version, not the package's 10.404.0). On the trial branch `ios-xcode27-trial` (ios app runs
43700870496 to 43710299858) the device build, the iPhone and iPad tours and GroupLab Dev's scenario all pass on Xcode 27.2, so the
trimming of 26969 is gone. Two things on the image were fixed in ios-app.yml itself, for every runner: the Duo has two screens, so a
screenshot takes each (`shot`, `-displayN`), and there is no Simulator.app to turn the iPad from its menu, so that one landscape tour is
skipped with a warning when it is missing. **Not moved yet:** the Duo leg. The simulator starts folded and GroupLab lays out on the
outer screen (the Shell 466 by 678, display 1 at 1398 by 2034; the inner, display 3, is 2007 by 2853 and was only photographed), with an
84 point inset on the right when upright; upright, the self-test stopped at the picture check instead of the result ("no session was
saved"), while on its side it passed. Until that is understood, nightly.yml stays on macos-26 and Xcode 26, because a build that may
misbehave on the Duo is worse than a letterboxed one. Next: unfold the simulator before the tour, and see whether the picture check's
buttons are inside the screen at that inset.

**What is held already, without the new SDK.** `Entry480FoldTests` folds and unfolds at the Duo's reported sizes (outer 466 by 678
points, inner 626 by 890 and 890 by 626; the simulator leg will record the real ones) on the result, in Fix holes, on Capture and in
Ballistics: the session, the marks, the zoom, the place under the crosshair and half-typed words all stay. Two faults it found are
fixed: the crosshair moved to another part of the target when the screen changed size, and a result turned on its side stayed one
column, because it read the window's shape before the window had taken its new size. `Entry462PhoneLayoutTests` lays out every place
at the three Duo sizes, in both themes and at the largest text, with nothing cut off or past the edge.

**The crease, decided (entry 482 section 1, Alan's 1A):** on the inner screen held upright the five places along the bottom stay evenly
spaced, with Ballistics on the fold, as on the Galaxy Z Fold 7 opened. No layout changes for it. If the iOS 27.1 build shows a real
problem at the fold, such as a control the system will not let a person tap there, it is reported rather than the layout changed.

**An idea, not built:** if the Duo lets the outer screen show the camera's preview while GroupLab runs on the inner screen, a person
could see the target framed from the front. Capture only has to work on whichever screen is open, and it does.

**The App Store:** from April 2027 a submission needs iPhone Duo screenshots. Nothing to do until a version with the Duo build is submitted: 1.0 has been on the App Store since 2026-11-17 and TestFlight carries the nightlies.

## Before submitting to the App Store (entry 489 section 2, 2026-11-15)

A reviewer's pass over GroupLab for version 1.0, before Alan says yes to submitting. Nothing was attached or submitted. Code has no Mac,
so it is what the simulator runs already recorded plus a read of what ships; nothing here was tapped by hand.

**Changed: Apple's privacy manifest.** Neither the application nor its share extension had a `PrivacyInfo.xcprivacy`, and App Store
review asks for one: a missing required-reason declaration is the most likely rejection (ITMS-91053). Both now declare the system calls
the .NET runtime and OpenCV make (file timestamps C617.1, time since boot 35F9.1, free disk space E174.1, user defaults CA92.1), and the
application declares the same data types as its App Privacy answers (docs/store/LISTING.md, entry 379), none linked to the person and
none used for tracking. Proven to build and run on the simulators by ios app run 43715309477 on the branch `ios-privacy-trial`.

**Checked, and fine:**
- **A fresh install and the first-run questions:** the walk of apple screens run 43702178215 reset GroupLab to a first run and
  answered its questions on an iPhone 17 Pro Max and an iPad Pro 13-inch (M5); every step passed.
- **Walk me through a demo,** start to finish, on both: "every step's control found; nothing left behind" (47 s on the iPhone, 53 s on
  the iPad).
- **Permissions:** the camera's purpose string says what it is for and that the picture stays on the device; saving a result's
  picture uses the add-only photo permission, with its own plain string; choosing a photo uses Apple's picker, which needs no
  permission. Neither string says "this app".
- **iPad multitasking and rotation:** all four iPad orientations, a launch screen, and no full-screen requirement, so Split View and
  Stage Manager are open; the iPad tours upright and on its side pass on macos-26 (on xcode-27 the side tour needs the Simulator app,
  which that image lacks).
- **The largest text size:** the screen sweep at the largest Dynamic Type size passes in every recent ios app run, the trial branch's
  included.
- **No other platform on iOS screens:** the only Google Play wording is GroupLab Dev's own line, shown on Android's Dev build alone.
  "Beta" and "TestFlight" appear only in self-test details, never on a screen.
- **Links:** every address the phone opens answers (grouplab.org, the user guide's phone section and its anchor, what GroupLab sends,
  support, the Discord page, GitHub and its release pages). The phone has no donation link, and the support page takes no payment, so
  guideline 3.1.1 does not arise.
- **Report a problem** sends from the phone (Entry363SenderTests); **nothing crashed** in the last ios app run on main (42453772315)
  or on the trial branches' iPhone, iPad and GroupLab Dev legs.
- **Export compliance:** `ITSAppUsesNonExemptEncryption` is false; GroupLab uses only the system's HTTPS.

**What a reviewer might still raise:** the 18+ rating for named rifles and loads is expected and matches Play. Version 1.0 needs a build
whose short version is 1.0, which nightly 226 is the first to carry (entry 488). The share extension has no screen of its own to review.
Nothing found needs a decision, so no question was written.

## 4. The App Store, and the licence

Entry 279 section 1 adds to LICENSE a GPLv3 section 7 additional permission for distribution through Apple's App Store and TestFlight
under Apple's terms, and CONTRIBUTING says that every contribution is accepted under the licence with it. Alan is the only copyright holder, so
he can grant it. No other project's GPL code enters the iOS build: the AprilTag code table is BSD-2-Clause, the fonts are under the SIL Open
Font License, the packages are MIT or Apache-2.0, and OpenCV, opencv_contrib and OpenCvSharp are Apache-2.0 (`THIRD-PARTY-NOTICES.md`).
**Submitted, 2026-11-15 (entry 491).** At Alan's word, the planning session attached build 226 to version 1.0 and submitted it at
20:36 Denver time; its state is "Waiting for Review" (Apple says up to 48 hours). It is free in all 175 countries or regions, and not
offered on Apple silicon Macs or Apple Vision Pro, which nobody has tried. Release of 1.0 was manual; from entry 513 (2026-11-23) every new build is
submitted and, once Apple approves it, released automatically (version 1.0.242 went to review that day). The testflight workflow reads the version's state beside TestFlight's into `docs/notes/external-status.md`, read
only, so a nightly never takes the version out of review. Version 1.0 was released on 2026-11-17; TestFlight stays the way in for the nightlies. The details are in
docs/store/LISTING.md.

## 5. In what order

1. The secrets and the app record (request 55), which need only Alan and can happen first.
2. The shared mobile project, which improves the Android build too, since one set of screens serves both.
3. OpenCV for iOS in CI, then the head with the screens and no camera, sent to TestFlight: the first build on the iPad mini.
4. The camera screen.
5. Printing, sharing, files and the OLED rules.
