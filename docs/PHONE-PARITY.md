# What the phone does, feature by feature

NOTES-FROM-PLANNING.md entry 258. Alan: "The mobile application should be able to do everything that the desktop can except for features
that require a desktop or are completely unsuited for a mobile device."

Every feature on the Features page (`website/features.json`) has one row here: **on the phone**, **coming** with its stage, or **left out**
with the reason. The site build fails when a feature has no row, or when a row says "on the phone" and the feature does not list Android,
or the other way round. So a new desktop feature is not finished until it is on the phone or listed here as coming or left out.

**The screens' designs are Alan's choices** (entry 259, "A" for all six, and the scan proposal approved), from the planning session's phone
concepts; the build spec is entry 259's own words. Anything a chosen concept does not settle goes to `docs/notes/for-alan.md` under
"DESIGN NEEDED:", and is not decided here.

**How it is built** (entry 258): what the desktop computes lives in shared code, so the phone and the desktop cannot give different numbers.
The engines were already shared before this began: the analysis's figures and their explanations (`AnalysisPanel`, `FigureExplanations`),
the aimed bulls (`AimedBulls`), Shots Needed to Zero (`ShotsToZero`), comparing loads (`LoadComparison`), ballistics and hit probability
(`HitProbability` and the solver), pooling a set (`SetPool`) and a scan's printed scale (`ScaleReference`). Making saved sessions into groups to compare moved from the desktop into `CompareSessions`, and the hit chance's precision from a marked group into `HitFromGroup` (entry 258). What is left for the phone is
its screens, in entry 259's order, each shipped in its own nightly and tried at the next device sitting.

| Feature | Key | On the phone | Stage or reason | On iPhone and iPad |
|---|---|---|---|---|
| A GroupLab sheet reads itself | `reads-itself` | on the phone | entry 313 section 1: Cancel works at once from any step and keeps the picture to read again or to choose its sheet; a reading stops itself after a minute, the time the screen was locked not counted | on iOS |
| Every hole found, and every one yours to change | `every-hole` | on the phone | entry 291 section 2: changed on a page of their own, Fix holes, under a fixed crosshair with zoom and undo; the result's picture takes no touch | on iOS |
| The bulls you aimed at | `aimed-bulls` | on the phone | entry 259 screen 2, "tap the bulls on the sheet" | on iOS |
| A sheet shot off by the same amount | `whole-sheet` | on the phone | | on iOS |
| Which bull each shot belongs to | `bull-lines` | on the phone | entry 407 section 1: a line from every hole to its bull, unsure ones dashed in orange with a ?, Lines to bulls on the result, Next unsure hole and tap a bull then holes in Fix holes, Mark this bull by hand there (entry 532), its holes blue and tagged (entry 535), Bull by bull | on iOS |
| How you shot the sheet, in plain words | `groups-plain` | on the phone | entry 407 section 2: the result row How you shot this sheet opens the same two parts, loads included; More than one load on this sheet? opens it at the loads, with Add a load there (issues 95 and 96), and Set bulls aside as sighters (entry 532); a card under Fix holes shows the answer (entry 535) | on iOS |
| Barrels under their rifle | `barrels-under-rifles` | left out | the phone keeps rifles and loads, with Delete and rename, in the forms on Ballistics, which Settings, Rifles and loads opens (a rifle goes with its barrels); it has no barrel screens, so barrels are chosen on the computer | left out |
| Paper and backing, kept for the next sheet | `paper-backing` | on the phone | entry 407 section 6: the same closed fold under the caliber and distance on the camera page | on iOS |
| Works in your scope's unit | `scope-unit` | on the phone | entry 294 section 1: the first run asks mil or MOA with the length beside it, the Scope unit at the top of Settings, Units and figures, the rifle form's scope unit and click chips, and every aiming figure in the scope's unit | on iOS |
| Tap a number to switch units | `unit-tap` | on the phone | entry 273: tiles and figure rows, press and hold for every unit, the note at the bottom | on iOS |
| Check your printer once, for real inches from photos | `printer-scale` | on the phone | entry 271: the ruler card and a scan's offer on the result, the sentence on Capture; the printer is chosen by the last one kept; entry 493: Numbers from another GroupLab, and both numbers under each printer to copy | on a device |
| Any target you already shoot | `other-targets` | on the phone | entry 279 section 2, Marking A: the scale, the aim points and the holes under a fixed crosshair, and a template kept; entry 318 section 2: Find holes (Experimental) at the holes, in GroupLab Dev only while the computer offers it to everyone; entry 481 part E: a flatbed scan offers its own stated resolution as the scale at the first step, used only if chosen; entries 517 and 518: Which target is this? opens full screen, Back from marking by hand or a store-bought target returns to it, and it says when the picture has no scale yet (nightly 251); the scale from a printed grid on Mark it by hand (`GridScale`, nightly 272) | on iOS |
| Store-bought targets recognized | `store-targets` | on the phone | entries 340 and 341: one of the nine store-bought targets GroupLab knows goes straight to Marking A, named, its bulls placed and its printed size the scale with the warning and Check the scale beside it, after "Which target is this?" where its sizes look alike, a sheet under the picture that never covers the bull (entry 465 3B) | on iOS |
| A problem said in the middle of the window | `problem-dialog` | on the phone | entry 356, boards "B, final candidate, on a phone" and "Not an error": a sheet in the middle of the screen, stacked, Choose the sheet first, Take it again, Store-bought or hand-drawn remembered for the picture, and More choices; the calm "Which target is this?" for a picture with no GroupLab marks; photographed at the next sitting; entries 517 and 518: Which target is this? fills the screen when it opens, Back from marking by hand or a store-bought target comes back to it, its first choice Mark it by hand shows its title, and it says when the picture still has no scale (nightly 251); a picture with no GroupLab markers goes straight to Which target is this?, and every Retake card offers Mark it by hand (`PhoneAnalysis.NoMarkers`, nightly 271) | on iOS |
| Teach GroupLab a store-bought target | `add-store-target` | on the phone | entry 348, Fingerprint A on a phone: five full-screen steps from Targets, a five-part progress bar with Back at the top and one big button at the bottom, the photo taken or chosen, and Save and share the file through the share sheet; photographed at the next sitting | on iOS |
| Scale markers beside a target | `scale-markers` | on the phone | entry 365: Targets, Scale markers prints or shares the corner brackets, scale bars and board stickers (and the stickers for a label printer's app) and measures a board; Add a store-bought target and marking by hand take the scale from them or a bank card, blanked at once; entries 372 and 380: four scale labels shared for the printer's app, at the Label size loaded, chosen and remembered as on the computer; photographed at the next sitting; entry 386: on Android, two scale labels printed straight to the Phomemo M220 over Bluetooth LE | on iOS |
| Open by dropping or pasting | `open-anyhow` | on the phone | entry 258: a picture shared into GroupLab or opened with it from another app, and Paste a picture on Capture | on iOS |
| Pictures from any photo app | `any-photo-app` | on the phone | entry 292: Android's photo picker, From another app, and sharing one or several from any app; entry 423: the pickers take several at once, and the sheets of one set open as the set's checklist with the pooled group showing; the phone's own, so the computer's row is Open by dropping or pasting. On iPhone and iPad: the Photos picker, Files, and a share extension, since iOS lets no app into Google Photos' library; the simulator proves the pickers open and a shared or opened picture is read, and choosing, iCloud and the share sheet wait for a sitting with an iPhone or iPad | on a device |
| The figures you read off a target | `six-figures` | on the phone | | on iOS |
| Shots Needed to Zero | `shots-to-zero` | on the phone | entry 259 screen 3, its own page | on iOS |
| Velocity and the vertical | `velocity` | on the phone | entry 323 section 3, Phone B: a card above All figures, the band's chip under the plot, readings pasted on a page of their own; entry 416, the card's Conditions row opens the conditions on the day as a sheet, with Use these | on iOS |
| Chronograph readings where the figures are | `readings-on-analysis` | on the phone | entry 407 section 7: the velocity card offers Import a file and Type them in in the same place, both opening its readings page; no drop area on a phone | on iOS |
| Pair readings with shots, a row per reading | `chrono-pairing` | on the phone | entry 351, Pairing A: a row per reading with one mark to tap, a sheet from the bottom with the computer's four choices, a swap said, Keep this pairing and Leave unpaired; photographed at the next sitting | on iOS |
| CEP circles, any percent | `cep` | on the phone | entry 259 screen 1, full figures | on iOS |
| Every figure explained | `why` | on the phone | entry 259 screen 1, the explanation sheet | on iOS |
| Compare loads honestly | `compare` | on the phone | entry 259 screen 4, one figure at a time; entry 295: each name on its own line, sessions named by load, date and time, and extreme spread pointing to mean radius; entry 309 section 2: each load's group drawn in its own color, which the iOS self-test checks with two loads; suggestion 61: the Export card shares the comparison as a picture or a PDF of the computer's own page, or saves the picture to the gallery; suggestion 62: how far each group's center sits from the point of aim and the shift between loads, with ranges, on the phone and in the export (nightly 249); suggestion 63: Where each center sits, a chart on Compare loads and its export, with the loads lettered A, B, C (nightly 251); suggestion 67: the loads lettered in the order ticked (nightly 254) | on iOS |
| Sessions over time | `sessions` | on the phone | | on iOS |
| Naming a session | `session-names` | on the phone | entry 511 section 1: the name box on the result page, and Rename a session under Sessions, the shared phone pages | on iOS |
| Ballistics and hit chances | `ballistics` | on the phone | entry 259 screen 5, its own tab; printing the dope card is still to come | on iOS |
| Point blank range | `point-blank` | on the phone | entry 455, Ballistics' Point blank tab: the same answer and words as the computer (`PointBlankReport`), the card shared or printed on the M220, the zero kept and put back | on iOS |
| Scope and mount | `scope-and-mount` | on the phone | entry 456, Ballistics, Rifle: the same fields, what the scope and mount allow, the sight scale factor and its tracking test, and Top Gun, worked out by the same code as the computer (`ScopeMount`); "out of elevation" in the dope table | on iOS |
| Fudd buster mode | `fudd-buster` | on the phone | entry 279 section 3 and entry 281 section 2, page A: the same three sections as the desktop's window | on iOS |
| Walk me through a demo | `demo-tour` | on the phone | entry 446: twelve steps (thirteen until Alan's answer of 2026-12-10 to entry 526, which took the computer's order) on the phone's own screens with the desktop's sample (`DemoSample`), offered once after the first questions and from Settings; the phone's Back or End the tour stops it, and nothing is kept unless chosen | on iOS |
| Work it from the keyboard | `keyboard` | left out | entry 442 says the phones are not part of it: a phone is worked by touch, and a hardware keyboard on a phone or tablet is not yet asked for | left out |
| Shots in and out as CSV | `csv` | on the phone | out through Android's share sheet since entry 258; in under Sessions since entry 278, CSV B: the group as it will be read and GroupLab's guesses, each tapped to change | on iOS |
| The Targets screen | `targets` | on the phone | the phone's Targets screen (entry 243) | on iOS |
| Made for your optic | `optic` | on the phone | on the phone's Targets screen | on iOS |
| Zeroing grids read through a scope | `zero-grids` | on the phone | in the phone's Targets library, previewed with their words | on iOS |
| Large sheets | `large-sheets` | on the phone | entry 258: the photograph detail advice on the Targets screen, and a set shared as one large page with cut lines for a plotter | on iOS |
| Real inches from a scan | `true-size` | on the phone | entry 259 screen 7, the scan pill; a phone photograph cannot measure its print size | on iOS |
| Photographs at an angle | `angle` | on the phone | | on iOS |
| Sessions between phone and computer | `share-session` | on the phone | | on iOS |
| The phone follows your region | `phone-region` | on the phone | | on iOS |
| Send a target to the project | `send-targets` | on the phone | entry 363 section 3.5: the computer's package and queue, Wi-Fi only unless mobile data is allowed, a target read and shown sent or asked about as chosen, and Send everything I open; switched on from nightly 173 (entry 379, `sendTargetsPhones`) | on iOS |
| Error reports | `error-reports` | on the phone | | on iOS |
| The hardware survey | `survey` | on the phone | | on iOS |
| Several targets open at once on the phone | `open-targets-phone` | on the phone | concept A (Alan, 2026-10-07), the phone's half: the target's name at the top of its result or marking opens Open targets, a row each with its picture, Analysis or Marking, not saved, and a close button that asks first over marks not saved; photographed at the next sitting | on iOS |
| The bottom bar at the largest text sizes | `bar-largest-text` | on the phone | entry 413 (Alan chose B): the phone's own bar; at text sizes where a name would not fit its fifth, the five icons alone, larger, each still named for TalkBack; the iPhone follows Dynamic Type too since entry 415 (question 97), up to Android's largest size by size, and the same bar follows; the simulator's sweep holds its largest-text pass, at AX5, to larger text and the icons alone | on iOS |
| Words explained where they appear | `explain-words` | on the phone | a figure's name opens its explanation by a tap (entry 259 screen 1), and a secondary line naming a glossary word explains it by a tap (entry 258) | on iOS |
| Updates that list what you skipped | `updates` | left out | Google Play updates the phone's application; the desktop's update bar has nothing to do there. The sideloaded GroupLab Dev has its own updater, `android-updates` | left out |
| GroupLab updates itself on Android | `android-updates` | on the phone | entries 288 and 386: the Android updater, in GroupLab Dev's APK and the plain APK, never in the copy for Google Play | left out |
| Builds for the Mac | `mac` | left out | a platform, not something a phone can do | left out |
| A start window that shows what is loading | `splash` | left out | entry 507 section 2: the phones keep the system's own start screen, now on GroupLab's dark ground | left out |
| Pool the sheets of a set | `pool-set` | on the phone | entry 259 screen 6, the set as a checklist, which since entry 420 also opens the pooled plot (See the pooled group): the saved sheets of the set's design shot the same day; since entry 495 the pooled group is saved as a pool record, listed in Sessions, shared as one file and deletable, as on the computer; Sessions, Compare loads has Pool the chosen as a second choice under Compare (report 57: any sheets, a refusal in an amber card, the question Which sheet of the set does this one replace?); the result page of a saved session has Delete this session, which asks the sheet question and names any pooled set that uses it; error report 66: two pictures of one sheet of a set pool as separate sheets (nightly 253); entry 521: in the order ticked (nightly 254); error report 68: sheets with the same bulls keep their sheet's picture and rings (nightly 255); suggestion 81: Pool these on the open targets and Pool sheets in Sessions (nightly 266); report 76: Rename a session renames a pool, and its name leads its tab and Compare (nightly 267) | on iOS |
| A session's name and the sheet's place in its set, on the paper | `square-name` | on the phone | entry 512 section 3: each sheet of a set printed from the phone carries its place in the set from the shared rendering; the Session name box is on the phone's Targets too, under the sheet's picture (60 characters; it prints in every print and share route, and the phone prints the load block blank, so the name always prints) | on iOS |
| The E bull | `e-bull` | on the phone | | on iOS |
| The C bull | `c-bull` | on the phone | | on iOS |
| Large format on a home printer | `large-on-letter` | on the phone | | on a device |
| On iPhone and iPad, from the App Store | `app-store` | left out | the App Store is Apple's; on Android the same job is Google Play's, `play-closed-test` | on iOS |
| On Android, from Google Play | `play-closed-test` | on the phone | entry 532: public since 26 December 2026, every nightly through Google Play; the closed test's three steps stay at grouplab.org/android-test/ | left out |
| GroupLab Dev for testers | `dev-build` | on the phone | | left out |
| Sync between your devices | `sync` | on the phone | entry 463: Settings, Sync and your data, Sync between devices, a page of its own with the same items stacked; the folder through Android's folder picker; a session changed on two devices stacked on a centred sheet | on iOS |
| Settings in eight categories | `settings-menu` | on the phone | entry 468: Settings opens the list of the same eight categories, each with its choices in one line and Find a setting at the top; a page has ‹ Settings back and Put this page back as it came; the text follows the phone's own size, as it always has, and Reduce motion is offered | on iOS |
| Daily copies of your records | `daily-copies` | on the phone | entry 468: the copies stay in GroupLab's own storage, with Back up now and Restore a copy on Sync and your data; Export all my data is the way off the phone, and the page says so | on iOS |
| Shooting defaults | `shooting-defaults` | on the phone | entry 468: the distance a new target starts with and the paper; the camera's Starts in and its sound, phone only; rounds fired and rifle and load are computer only, because the phone asks for neither per target; the recent calibers and distances under their boxes (suggestion 83, nightly 271) | on iOS |
| The sheet beside the numbers on a big screen | `big-screen` | on the phone | | on a device |
| Print a sheet from the phone | `phone-targets` | on the phone | Android's print dialog or a PDF; on Android also straight to a Phomemo M834 over Bluetooth at true size, with Paper in the M834 for a roll or fanfold (requests 73 and 78, entries 381 and 382) | on a device |
| Guided or Manual on the camera | `capture-modes` | on the phone | entry 291 section 3: the guidance follows what the picture will read, and "Move back" only when the printing leaves the frame; on iPhone and iPad the panel sits above the preview, not over it (entry 313 section 2) | on a device |
| Every picture checked | `picture-check` | on the phone | | on iOS |
| The 2 MOA sheets | `two-moa` | on the phone | entry 289: in the phone's Targets library with the other built-in sheets | on iOS |
| Several targets open at once | `target-tabs` | left out | the phone keeps several targets open through Open targets (`open-targets-phone`); only the tab strip and the keyboard shortcuts are left out, because they are for the computer's wide window and keyboard | left out |
| Label targets for a thermal printer | `label-targets` | left out | entry 358: the label targets are in the phone's Targets library and the phone shares any sheet for a label printer's own app (entry 363), and prints a sheet straight to the Phomemo M834 over Bluetooth (true size still being checked), its scale labels and the point blank card on the Phomemo M220 over Bluetooth, but the preview of the dots is on the computer's print panel only | left out |
| Every shot, and which count | `shots-table` | on the phone | entry 280 section 2, Shots A: the Shots page from a result, where a bull chosen in Bull by bull brings the picture into view; on the computer, Shots and clicks under the shot table, and a click on the picture brings its place in the side panel into view | on iOS |
| Zero from this group | `zero-from` | on the phone | entry 280 section 2, board ZeroFrom: its own page, and the offset handed to Ballistics; a window on the computer | on iOS |
| Several aim points on one target | `aim-points` | on the phone | entry 280 section 2, board MultiAim: a chip per aim point in its own color and "+ Aim point" | on iOS |
| A picture to share | `share-picture` | on the phone | entry 280 section 2, Share A: Save to gallery (Pictures, GroupLab) and Share; Save picture on the computer | on a device |
| The one-page report | `one-page-report` | on the phone | entry 280 section 2, board Report: shared or printed through Android's own dialogs | on a device |

**iPhone and iPad** (entry 290 section 6). The last column says where each feature stands on iOS: **on iOS** where it runs there and the
simulator self-test has seen it, **not yet** while the iOS build is being made, **on a device** where it is built but only an iPhone or
iPad can prove it (the camera, the torch, the level, printing to a real printer, iCloud or Google Photos, sharing from another app), and
**left out** where the phone leaves it out too. The screens are one shared project the Android and iOS heads both link
(`mobile/GroupLab.Mobile`), so a feature on Android is most of the way to iOS; what is left is the head's own part and proving it on the
iOS Simulator. `docs/IOS-PLAN.md` has the plan, and `ios/GroupLab.iOS/SelfTest.cs` and `ios/selftest.py` say what the simulator's self-test
actually checks. The site build holds this column to those four words.

**Diagnostics on the phone** (entry 311 section 3; entry 386 section 4 added **Send to GroupLab**, the logs and a note sent by the error
reports' route, first, while the phones' senders are on). Settings, Help and problems, **Send diagnostics**, on Android and iOS alike: the newest logs, the
crash records and the kept pictures in one zip through the share sheet. On iPhone and iPad, GroupLab's Documents folder shows in the
Files app, with the log and, when **Keep every picture taken** is on (off until turned on there, on until turned off in GroupLab Dev), a
sitting's pictures; `scripts/ipad-logs.py` streams GroupLab's own log from an iPad on a USB cable and copies that folder, touching
nothing else on it. Entry 315 section 4 adds **Show diagnostics on the camera** beside it, off until turned on on both phones: the
camera's frame rate, instruction and failing check, tilt and torch, and the reading's step and time, with memory and heat, drawn over the
camera and the reading screen. The desktop has its own report package under **Report a problem**, so neither is a separate feature.

## Phones sold outside America (entry 292 section 4)

Alan: "This may be especially important for europeans that have access to a lot of phones that are not available in america." Europe and
South America buy far more of these than the US does. GroupLab writes nothing for any one brand: their galleries answer the standard
Android requests that Choose a photograph, From another app and sharing use (`docs/ANDROID.md` section 18), and their clouds hand a
photograph over through the gallery's own stream, with the same progress, offline and whole-photograph rules. Something brand-specific is
written only when a test on that brand shows it is needed. Where a phone has no Google Play services, Choose a photograph offers the apps
instead of the photo picker, and nothing else GroupLab needs depends on Google Play services.

Which brands a real person has tried, and which are reached only by the standard requests so far:

| Brand | Its gallery and cloud | Tried by a person | On iPhone and iPad |
|---|---|---|---|
| Samsung (One UI) | Samsung Gallery, Samsung Cloud and OneDrive | yes, on the Galaxy Z Fold 7 and Tab S8 Ultra; entry 292's pickers at the next sitting | not yet |
| Google Pixel | Google Photos | not yet: the standard requests only | not yet |
| Xiaomi, Redmi and POCO (HyperOS, MIUI) | Gallery, Xiaomi Cloud | not yet: the standard requests only | not yet |
| OPPO, OnePlus and realme (ColorOS, OxygenOS, realme UI) | Photos, HeyTap Cloud | not yet: the standard requests only | not yet |
| vivo (OriginOS, Funtouch OS) | Albums, vivo Cloud | not yet: the standard requests only | not yet |
| Honor (MagicOS) | Gallery, Honor Cloud | not yet: the standard requests only | not yet |
| Nubia and RedMagic | Gallery | not yet: the standard requests only | not yet |
| Motorola | Google Photos, Gallery | not yet: the standard requests only | not yet |
| Huawei (EMUI, HarmonyOS) | Gallery, Huawei Cloud; no Google Play services | not yet: the standard requests only; the Android emulator without Google Play is the stand-in | not yet |

The user guide says, one line a brand, how to let GroupLab Dev run in the background, because these phones' battery managers stop
background work; the update check also runs at every launch, so it never depends on background work alone. The device survey
(`docs/SURVEY.md`) says which of these brands testers actually use, and a tester who tries one is added to this table.
