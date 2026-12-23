# What is supported, and what is not

NOTES-FROM-PLANNING.md entry 147 section 3. **This file is the one source of this statement.** It is word for word as Alan settled it, and it is not to be reworded; entry 166 section 4 replaced the macOS paragraph with what the first tester on a real Mac checked, and nothing more. It avoids the first and second person on purpose, and it says "they" of the author on purpose.

Entry 147 section 3.2, as entry 168 section 5 amended it: the statement appears on the download page and in `README.md`, both generated from here, and every release that carries a macOS asset gets one line generated from its lead sentences with a link to the download page, because a published release is frozen and a whole copy on it goes stale. Nothing else may restate it, because a second copy is a copy that goes stale and nobody notices which one is wrong.

- `website/build.py` renders it into `/download/`.
- `scripts/platform-support.py` writes it into `README.md` between its two markers, and checks that it is current.
- `.github/workflows/nightly.yml` appends the one line `scripts/platform-support.py --release` makes to a release whose assets include a macOS build.

**iPhone and iPad, on the App Store** (entry 278 section 6, Alan's decision of 2026-09-28; entry 206 section 4 recorded the facts). iPhone is
about 60 percent of phones in the United States and half in the United Kingdom (StatCounter, August 2026). The supported floor is an iPhone 11 on
iOS 26 or later, and from build 236 it also installs on iOS 18 to 25, without support (entry 505), and the App Store copy does too
since version 1.0.242, which Apple released on 2026-11-23; Avalonia runs on iOS; the engine needs OpenCV built for iOS, which GitHub's macOS build machines do without anyone owning
a Mac; and distribution needs the paid Apple developer program, which the project joined. `docs/IOS-PLAN.md` is the plan. **The iPhone Duo** (entry 480): GroupLab runs on it, but until it is built with Apple's iOS 27.1 tools its inner screen shows
GroupLab in an iPhone-sized window; that build waits on a fix in Microsoft's iOS tools (dotnet/macios issue 26969). The Duo's sizes are
held in GroupLab's own tests only, and nobody on the project has one.

**Old builds still exist** (entry 306 section 4). A macOS build before nightly 135 was not signed, and still needs `xattr -dr com.apple.quarantine /Applications/GroupLab.app` in Terminal, after moving `GroupLab.app` into Applications. This sentence stays here only: the README and the download page describe the current, signed build.

---

**Windows is where GroupLab is developed and tested by hand.** iPhone and iPad on iOS 26 or later are supported through the App Store, and Android 10 or later through the APK and Google Play's test. The Mac and Linux builds are published and tested by the suite on every change, and reports from them are welcome.

**Linux builds are published and are worth trying.** The download is a self-contained 64-bit tarball, so it runs on most desktop distributions without anything else being installed alongside it. The test suite runs on Linux on every build. Hands-on testing has not started yet. Linux can be tested here on virtual machines under VMware Workstation, and there is no bare metal Linux machine, but the real reason is that the application is still under heavy development, with features, layouts, appearance and internal workings changing daily. Testing a moving target on a second platform would mostly produce findings that are obsolete a week later.

**macOS builds are published, and the Apple silicon build has been run on two Macs.** Two testers have run it. The first ran nightly 93 on a MacBook Pro with an M5 Max, under macOS 27, natively rather than under Rosetta. macOS blocked the first launch of that unsigned build, and a Terminal command cleared it; builds from nightly 135 on are signed and notarized by Apple. Opening, detecting and analyzing the published sample, saving a session, printing a target to PDF, quitting with Command Q and sending the diagnostics report all worked, and text was sharp on the Retina display. Command shortcuts such as Command Z did not work, and pinch zoom had not been built on any platform; both are fixed in builds after nightly 94, and neither fix has been checked on a Mac yet. The second ran nightly 190 on a Mac with Apple silicon, opened flatbed scans, marked holes with the Impact and Select tools, dropped several scans in at once and pooled sheets in Session records. Since then the second tester has used it steadily, sending reports every few builds since nightly 236. **The Intel build has never been run on a Mac.** The tests run on macOS on every build. The Mac build is signed and notarized, and is sent to the Mac App Store. GroupLab has been in the Mac App Store since 18 December 2026, when version 1.0.275 arrived there, and later builds reach it one review at a time. GroupLab's own updater does not install a Mac download, and the developer still does not own a Mac.

## Minimums

The lowest each platform needs. The operating system floor is .NET 10's own support list, which nothing can go below; memory, disk and
screen are GroupLab's measurements; nothing is listed for a platform that has no published build.

| | Operating system | Built and published | Memory | Disk | Screen |
|---|---|---|---|---|---|
| **Windows** | Windows 10 version 1607 or later; version 1809 or later for the Microsoft Store copy | x64 only; Arm64 and 32-bit x86 are not built | 4 GB, 8 GB recommended | 240 MB installed | a window about 1060 wide for the analysis screen |
| **macOS** | macOS 14 or later | Apple silicon and Intel | 4 GB, 8 GB recommended | 240 MB on Apple silicon, 270 MB on Intel | as Windows |
| **Linux** | Ubuntu 22.04, Debian 12, Fedora 42, RHEL 8 or later; glibc 2.27 or later | x64 only; Arm64 is not built | 4 GB, 8 GB recommended | 260 MB installed | as Windows |
| **iPhone and iPad** | Requires iOS 26 or later (an iPhone 11 or newer). GroupLab also installs on iOS 18 to 25, without support, from the nightlies (from build 236) and from the App Store (from version 1.0.242, released by Apple on 2026-11-23); the App Store copy follows the nightlies one review at a time. | arm64, from the App Store (first released as version 1.0 on 2026-11-17) | not measured yet | not measured yet | as Android |
| **Android** | Android 10 or later | arm64 only: an APK with every nightly, and Google Play's closed test, open to anyone | 4 GB | under 100 MB installed | 360 dp wide; a rear camera of 8 MP or more with autofocus |

Where the figures come from:

- **Operating systems:** .NET 10's supported list (github.com/dotnet/core, `release-notes/10.0/supported-os.md`). For Android, .NET lists
  Android 14 and later as what Microsoft tests; GroupLab's minimum of Android 10 rests on GroupLab's own testing instead, because Android
  14 and later is only about half the phones in use.
- **Memory:** analyzing the 600 dpi sample scan peaks at 733 MB on the desktop, measured on 2026-09-25; the application also holds the
  image to show it. 4 GB leaves the operating system its share; 8 GB is recommended for large scans. On Android the engine works at 8
  megapixels, where it peaks at about 370 MB on a Galaxy Z Fold 7.
- **Disk:** the unpacked download, in MB: Windows 238 on nightly 224, measured on 2026-11-07, without OpenCV's video reader; Linux 259, macOS 231 on Apple silicon and 262 on Intel on nightly 221, measured on 2026-10-26; each saved session adds about 220 KB for its proof image, so a hundred
  sessions take about 22 MB.
- **Screen:** the analysis screen: below the default width the side columns narrow, and on the narrowest window the figures move under the picture; 1060 wide is the size every desktop window is tested at.

## What happens once the application settles

**Android is built and in testing**, because that is the mobile platform in daily use here. Every nightly carries a signed APK, it runs on a Galaxy Z Fold 7 and a Galaxy Tab S8 Ultra, and Google Play's closed test is open: anyone can join by joining the GroupLab testers group, https://groups.google.com/g/grouplab-testers, then opting in at https://play.google.com/apps/testing/org.grouplab.app, and installing from https://play.google.com/store/apps/details?id=org.grouplab.app; https://grouplab.org/android-test/ has the three steps. Google declined production access on 4 December 2026 and asked for 14 more days of closed testing with testers who use the app. GroupLab applied again on 23 December 2026 and waits for Google's answer; the closed test stays open meanwhile, and no date is promised. Until Google approves it, GroupLab is on Google Play only through the closed test. It photographs or opens a sheet in Guided or Manual mode and checks every picture, reads it with the same engine as the desktop, shows every figure the desktop does with a tap to say what each means, takes how you shot the sheet, works out Shots Needed to Zero, compares loads, gives the dope, the chance of a hit and Point blank, prints targets and keeps sessions; it also marks any target by hand, under a fixed crosshair. `docs/PHONE-PARITY.md` lists what the phone does, feature by feature. `docs/ANDROID.md` has the plan and what each stage found. Hands-on Linux testing follows, on virtual machines. More macOS testing depends on somebody with a Mac running the signed builds.

## Running the macOS build

From nightly 135, the macOS build is signed with a Developer ID, notarized by Apple and stapled. Move `GroupLab.app` into your Applications folder and open it; the first time, macOS checks it with Apple and opens it.

## Why Windows and Linux stay unsigned

Signing the Windows build needs a code signing certificate, which has not been bought, and Windows says "Windows protected your PC" about any program nobody has paid to sign. The Microsoft Store copy is signed through the Store and does not show that warning. Linux does not ask for a signature at all.

The macOS build is different: it is signed and notarized by Apple, using the Apple developer program the project joined to put GroupLab on iOS (Apple mobile, below). Running the macOS build, above, says what that means for opening it.

## Signing elsewhere

The one-off 25 dollar Google Play developer fee has been paid. A signed Windows version is in the Microsoft Store, and a code signing certificate for the direct downloads may be bought if the price turns out to be reasonable.

## Apple mobile

GroupLab for iPhone and iPad is on the App Store. It is tested on an iPad Mini, sixth generation, and built and signed on GitHub's Mac machines, because the developer still does not own a Mac and does not need one for this. Version 1.0 was released on the App Store on 17 November 2026. A nightly that passes its checks goes to Apple when no review is open; one that changes how the iPhone build is made is tried on a real device first. Each version is released automatically once Apple approves it, one review at a time, so the App Store copy follows the nightlies by the days a review takes, or longer while a build waits to be tried. The plan is docs/IOS-PLAN.md. On the iPhone Duo, GroupLab runs, but its inner screen shows GroupLab in an iPhone-sized window until a fix in Microsoft's iOS tools lets it be built with Apple's newest tools; the Duo has been checked only in GroupLab's own tests, because nobody on the project has one.

## Other Linux builds

The published Linux build is x86-64. Other targets can be added to the nightly builds on request: Arm64 for a Raspberry Pi or an Arm laptop, or a package built for a particular distribution rather than a tarball. Adding one is a line of configuration rather than a project. The reason a dozen are not published already is simply that nobody has asked for them.

Requests go to support@grouplab.org, naming the distribution and the architecture.

## Reports from Linux and macOS are welcome

A report is useful even when the answer is that it crashed on startup. "It opened and the buttons are the wrong size" is a useful report, and so is a crash report: **Report a problem** in the settings, or **Make a report** on an error's banner, sends it from GroupLab when you press **Send**. The Discord's bug-reports forum works too, and a post in its feature-requests forum becomes a suggestion that is read and answered, and support@grouplab.org is for anything private.
