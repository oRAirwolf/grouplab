# Research articles

NOTES-FROM-PLANNING.md entry 142. Thirty articles for <https://grouplab.org/research/>, with who writes each and where it has got to. Updated after every commit that moves one.

## Batch 1 is ready for review, and nothing is published

**As it was on 2026-09-22; kept as written (entry 481 part C).** All eighteen went live on 2026-09-23 with batches 1 to 3, as
`website/research/PUBLISHED.md` records; of the thirty below, only `aim-points-by-optic-class` is not published, and it waits on request
86's range sitting (the red dot, prism and medium power classes).

The Research page, the navigation link, the article format, the build and its checks are in, with **articles 1, 3, 5 and 6 written**. Nothing is on grouplab.org: entry 142 section 4 publishes a batch only after Alan sends "publish research batch 1".

**To review it**, the pages are rendered under `docs/figures/research/`, one narrow and one desktop for each. **All eighteen of my own articles are written and rendered as of 2026-09-22**, in three batches; the twelve planning drafts are imported. Nothing is published: the whole section waits for Alan's review. The site also builds locally with `python website/build.py`, and `website/_site` can be served with `python -m http.server` from inside it.

**About those renders.** Entry 142 section 4.1 asks for phone and desktop widths. Chrome's command line screenshot on this machine does not emulate a phone: it lays the page out at about 800 pixels whatever window size it is given and then crops the picture to the size asked for, so a "390 wide" render is a crop of a wider page and shows text running off an edge that is not really there. I checked this against an existing page, `/guides/`, which crops identically. So the narrow renders are taken at 860, the width where the site's own mobile layout begins, which Chrome does honour. A true phone render needs device emulation through the DevTools protocol, which is not set up here.

## Importing a planning draft

The twelve drafts arrived in `C:\Dev\grouplab-research-drafts` on 2026-09-22, one folder each with `article.md`, its figures and the script that makes them, its data and its sources. Nothing there is written to, renamed or deleted.

Each one ends with a list of what to check against the repository before it goes in. **Article 4's three checked out exactly**: the 86 percent ammunition figure at 25 shots is `docs/STATISTICS.md` section 5's own number, the mean radius scale marks are word for word what `MeanRadiusScale.cs` holds, and the headline figure is in the logo's amber as the draft says.

**Their figure scripts need numpy, scipy and matplotlib, and this machine has no package source to install from.** The build says so by name and uses the committed figure beside the script, rather than failing: a script that needs a package that is not here is not a broken script. Anything else a script does wrong still fails the build. `_style.py`, the shared chart style the drafts import, sits at `website/research/_style.py` and the research folder is on the path when a script runs.

## What is built

- `website/research/<slug>.md`, front matter and body, one file an article.
- `website/research/<slug>/figures/*.py`, a script for every chart, run on every site build before the pages are written. `lead.svg` or `lead.png` is the index thumbnail.
- `website/research/<slug>/*.csv`, the data behind a chart, downloadable from the article.
- The build fails on an article with incomplete front matter, a data file it offers that is not there, a figure script that does not run, a link to a figure that is not built, or any published image carrying EXIF, XMP, IPTC or GPS data.
- `ResearchArticleTests` fails if an article quotes one of GroupLab's own constants that the code no longer uses, if it uses an em dash or a banned term, or if its samples line names no number.

## The thirty

| # | Slug | Title | Group | Writer | State |
|---|---|---|---|---|---|
| 1 | `photo-hole-size` | Why a photo cannot tell you your bullet's size | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 2 | `hole-is-not-the-bullet` | A bullet hole is not the bullet | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 3 | `primer-comparison` | Did the primer matter? A real comparison | Range tests | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 4 | `mean-radius-or-extreme-spread` | Mean radius or extreme spread? | Measuring groups | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 5 | `how-grouplab-reads-a-target` | How GroupLab reads a target | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 6 | `wrong-bull` | When shots land on the wrong bull | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 7 | `uploads-rebuilt-from-pixels` | Every upload is rebuilt from pixels | How GroupLab is built | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 8 | `can-you-see-the-bull` | Can you see the bull? Aim points and optics at 100 yards | Range tests | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 9 | `scans-against-photos` | Scans against phone photos: how close is close enough? | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 10 | `safe-updates` | How GroupLab updates itself safely | How GroupLab is built | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 11 | `how-many-shots` | How many shots do you need? | Measuring groups | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 12 | `pooling-groups` | Pooling groups: when two sheets are one load | Measuring groups | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 13 | `cep-explained` | CEP 50 and 90 explained | Measuring groups | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 14 | `velocity-sd-small-samples` | Velocity SD from 5, 10 and 20 shots | Measuring groups | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 15 | `moa-mils-inches` | MOA, mils and inches: one group four ways | Measuring groups | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 16 | `when-to-adjust-zero` | Zeroing: when to adjust and when to leave it | Measuring groups | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 17 | `one-hole-or-two` | One hole or two? | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 18 | `curled-angled-paper` | Curled, angled and wrinkled paper | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 19 | `wind-or-rifle` | Wind or rifle? | Range tests | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 20 | `blank-sheet-zero` | Zeroing on a blank sheet with a hand-drawn cross | Reading targets | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 21 | `photographing-targets` | How to photograph a target so it measures well | Guides | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 22 | `printer-true-size` | Does your printer print at true size? | Guides | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 23 | `scanner-traps` | Scanner traps: cropping, DPI and colour | Guides | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |
| 24 | `choosing-the-markers` | Choosing the markers | How GroupLab is built | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 25 | `designing-a-readable-target` | Designing a target GroupLab can read | How GroupLab is built | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 26 | `what-grouplab-sends` | What GroupLab sends from your computer | How GroupLab is built | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 27 | `nightly-builds` | Nightly builds, from commit to installer | How GroupLab is built | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 28 | `smaller-installer` | Cutting the installer from 97 MB to 81 MB | How GroupLab is built | Code | **published 2026-09-23** (batches 1 to 3; this table said written until entry 481 part C) |
| 29 | `aim-points-by-optic-class` | Aim points for 1x to high power optics | Range tests | Planning | **draft** (entry 392): the red dot, prism and medium power classes are not shot yet; request 86 |
| 30 | `range-test-log` | The range test log | Range tests | Planning | **published 2026-10-09** (entries 392 and 393): checked number by number, every checkable sentence backed |

## Rules that apply to every one

- Every figure states its sample size. Nothing is called proven that the shots cannot prove.
- No em dash, no OnTarget, no barrel harmonics, no barrel time, no velocity or accuracy nodes.
- Images of Alan's sheets are re-encoded from pixels at a web size with no metadata. The orange commercial target is never shown or named, and the friend's scan waits for its consent record.
- No GPS, location or timestamp data is read, printed or published, from anything.
- Nothing in `C:\Dev\grouplab-research-drafts` is written to, renamed or deleted. Drafts are read and brought across.

## Figures come in both themes

NOTES-FROM-PLANNING.md entry 143 section 1.2. Every figure used to be drawn on a near-white surface, which glared against the site's dark theme and looked pasted on.

`_style.py` now writes two files for every figure. `save(fig, path)` draws it once, writes the light version, recolours the same figure to the dark palette, and writes it beside the first as `<name>-dark.png`. **No figure script had to change**, and recolouring rather than redrawing is what keeps the two identical in everything but colour: same artists, same data, same layout, so a figure cannot come out saying two different things in two themes.

Only the neutrals move. The three data colours, blue, orange and aqua, were chosen to sit on either background and are untouched. Anything a script coloured deliberately still means what it meant.

**Two faults the first run produced, both invisible to a build that only checks files exist:**

- Every dark figure had a black title on a black background. An axes has three title artists, one for each position, and this style puts titles on the left, so recolouring `ax.title` recoloured an empty string.
- "Chasing the zero" came out with a white cross on the chart and a black one in the key for it, because a legend's sample marks are copies made when the legend was built.

So the build looks at the picture: every figure must have a dark version, and every dark version's corner must be the dark surface. Two figures are exempt and named in `PAPER`, because they are photographs of white paper, where white is the subject rather than the theme.

## Three states, and a record of what went live

Entry 143 section 1.3. Front matter said `status: published` on articles that were not published, because the word was doing two jobs: finished, and on the site.

- `state: draft` is being written. It is built and reachable by its own address, carries a notice saying so, and is not on the index.
- `state: ready` is finished and reviewed, waiting for its batch. Same treatment, different notice.
- `state: published` is on the site.

**The third one is not a thing an article can say about itself.** `website/research/PUBLISHED.md` is the record of publishing having happened, with a date and a batch, and the build refuses both halves of a disagreement: a page claiming to be published that is not listed, and a page listed there that does not claim it. So publishing stays a decision somebody took on a day.

## Worth an article? The standing rule, and what was decided

NOTES-FROM-PLANNING.md entry 158 section 1. After any research, measurement or investigation, decide whether it is worth an article and
record the decision either way. **The test: would this change what another shooter does, or what another developer builds?** If yes, it
is written, and a negative result is no reason to skip it. The two reasons expected most often for not writing are "the data cannot
separate the effect from the confounds" and "already covered by article N".

| investigation | decision | why |
|---|---|---|
| A shaped clip that loses every word of a picture made into a file on Android, and finding torn paper from its set cells (entry 537) | not yet | The first would save a developer a day, but why the clip does it is not known; the second is this program's own tuning |
| Telling a torn hole from a ragged mark by its solid middle, and a thin false mark from a hole that is only its rim (Alan's weekend targets, 2026-12-20) | not written | This program's own tuning, on pictures mostly not public; nothing a shooter does changes |
| Aligning a 600 dpi scan's bulls a sixth sooner, every byte the same (Alan's queue of 2026-12-11, item 3) | not written | Nothing a shooter does changes, and a developer's lesson, work a per-pixel interpolation out once a row and once a column with the same expression, is already the method on `docs/PERFORMANCE.md`. |
| What a .NET iOS simulator build shares with a device's, a launch check built as a device builds it, and `MtouchInterpreter` naming one assembly interpreting them all (Alan's queue of 2026-12-11, item 1; question 121) | **written and published** (entry 534, 2026-12-27), `/research/dotnet-ios-interpreter/` | Changes what another developer builds: the SDK's own source shows the simulator is already compiled ahead of time, that naming one assembly leaves every assembly in the interpreter, and how a launch check on a device-like simulator build catches launch crashes. The first compile-all run crashed at OpenCvSharp's reference-returning `Mat.At<int>` from compiled code; the calls replaced, it runs on a real iPad (nightly 278). |
| Entry 514 section 5: a phone photograph's stages on the Android emulator | not now | the data cannot separate the effect from the confounds: an emulator in CI, not a phone, and runs of the same code differ by a third |
| A splash's cost at start-up, precompiled and not (entry 507 section 2) | not written | One application on one machine: a first window costs about 200 ms of JIT work in a plain build and almost nothing precompiled, which is the expected effect of precompiling, recorded in PERFORMANCE.md. |
| A light hole closed in by dark print, found by its light middle (entry 505 section 3.2) | not written | A fix to the snap with no design known, measured on one rebuilt page from a tester's scan whose pixels cannot be published; nothing a shooter does changes beyond installing it, which the release note says. |
| Whether GroupLab could run on iOS 18 (entry 502) | not written | A decision about GroupLab's own floor; that a .NET iOS app built with the iOS 26 SDK needed no change at an iOS 18 floor is one measurement of one code base, which would not change what another developer builds; the study is in IOS-PLAN.md |
| OpenCV's video reader in every Windows download, found listing files for the light installer (entry 474 section 4, entry 481 part B) | **written**, as the section "Found the same way again, six weeks later" of `/research/smaller-installer/` (entry 481 part C) | It is the same lesson as the article found the same way: 12 MB of every Windows zip that never ran, found only by listing the files for another question. A section, not an article, because the article already makes the point and this is its second instance. |
| A recognized store-bought target marked as a failed stage on Show work (entry 481 part A) | not written | A screen's wording counted an expected miss as a failure; found while making a clip and fixed, and the release note says so. |
| Hit probability by simulation, and what each error source costs a first round (entry 156; no row until entry 464 section 3 looked for undecided work) | written: [Where a first-round miss comes from](../website/research/where-a-first-miss-comes-from.md) (entry 464 section 3) | It changes what a shooter does: past 500 yd the wind call costs the most first-round hits in every case but one, a guessed distance next, and a 10 ft/s velocity SD under one in a hundred; and at 300 yd with a good reading, correcting off one shot lowers the next shot's chance. Worked from GroupLab's hit probability and its presets, which are its own judgment and the article says so; figures held by ArticleFiguresTests. |
| Velocity and the vertical: how much of a group's vertical its velocity spread makes at each distance (entries 322 section 3, 329 and 416; no row until entry 464 section 3 looked for undecided work) | written: [How much of your vertical is your velocity?](../website/research/how-much-vertical-is-velocity.md) (entry 464 section 3) | It changes what a shooter does: a velocity SD of 10 ft/s adds 0.02 in of vertical SD at 100 yd and 2.93 in at 1000, so a 100 yard group cannot judge a load's velocity, and at 1000 yd it is half of a good rifle's vertical. Worked from GroupLab's solver for one load; figures held by ArticleFiguresTests. |
| Top Gun's trend against a group's own sigma, and how many shots it takes to tell them apart (request 103, entry 462 section 2.1) | written: [Does your rifle group as well as Top Gun says it should?](../website/research/top-gun-and-your-groups.md) | It changes what a shooter does: one or two groups say nothing against the trend, and it takes about 50 shots to catch a 25 percent shortfall nine times in ten. Figures held by ArticleFiguresTests. |
| A canted rifle and a canted rail at distance (entry 456 section 1, entry 462 section 2.2) | written: [What a canted scope costs at distance](../website/research/canted-scope-at-distance.md) | It changes what a shooter does: a level matters past a few hundred yards, and a rail decides how far the elevation reaches. Worked from GroupLab's solver for one load. |
| The sight scale factor and what tracking error costs a first-round hit (entry 456 section 2, entry 462 section 2.3) | written: [When a click is not what it says](../website/research/when-a-click-is-not-a-click.md) | It changes what a shooter does: a 2 percent error, called typical by the sources, costs nearly half the hits at 1000 yd. Real error sizes are sourced, not measured here. |
| Screen reader audits on the computer, Android and the iPhone (entry 461 section 2.1) | not written | A check of names, not of what a real screen reader says: until request 105's sitting with a real one, there is no result another developer could rely on. Decide again after it. |
| Synchronization through the person's own cloud folder (entry 461 section 3, entry 463) | not written | How it works is in the user guide's Sync part and the README; what another developer could use (version vectors over a shared folder) is textbook. Decide again if real use turns up something the design did not expect. |
| Precompiled desktop builds: the first picture after start, and whether results change (entry 464 section 4, entry 471 question 110) | not written | A build setting with the expected effect (the first photograph about a quarter sooner, identical results on the corpus, a download an eighth larger); it changes nothing a shooter does, and .NET's own documentation already says it to a developer. The figures are in docs/PERFORMANCE.md. |
| The site's accessibility audit (entry 462 section 1) | not written | Ordinary engineering: axe-core in a browser over every page found the usual kinds of fault, recorded in PHASE1-RESULTS.md. |
| Where a phone photograph's codes spend their time (entry 461 section 2.2) | not written | Ordinary engineering a shooter never sees, and nothing was changed: the time is OpenCV's two readers failing on places where other sheets print their codes; docs/PERFORMANCE.md keeps the table and question 106 the choice. |
| The four false hole marks left on the corpus, and a hole's step all round its rim (entry 434) | not written | Nine photographs with a hole truth cannot separate the mechanism from the sheets it was found on, and the one test tried separated nothing: real holes step as weakly as the false marks. Already covered in substance by entry 415's row. |
| Where finding the holes spends its time, and a cheaper close (entry 433) | not written | Ordinary engineering a shooter never sees: a 600 dpi scan's holes found about a tenth sooner and a photograph's no sooner. The one finding another developer could use, that a binary erosion need only work from each row's first set pixel to its last, is a line in PERFORMANCE.md, not an article. |
| Reading a photograph's codes, a cut-out stopped at its first code (entry 415 section 3) | not written | Ordinary engineering a shooter sees only as a reading a few tens of milliseconds quicker; PERFORMANCE.md keeps the tables. |
| The six false hole marks on the corpus, and a crinkle's moved print (entry 415 section 2) | not written | Nine photographs with a hole truth cannot separate the mechanism from the sheet it was found on: two marks removed, both on one crinkled sheet, and the first version of the change lost holes on a zero grid's crossings. PHASE1-RESULTS.md records each mark's cause; worth revisiting when the learning loop's corrected submissions reach the held-out share. |
| A scan decoded once, the first trajectory, the CEP table (entry 414 section 1) | not written | Ordinary engineering a shooter never sees beyond a faster open; the one finding another developer could use, that OpenCV's grey decode of a PNG is libpng's own truncated sum and not its BGR to grey conversion, is recorded with its measurements in docs/PERFORMANCE.md. |
| Reading a sheet's codes at once crashing Linux (entry 414) | not written | The data cannot separate a fault in OpenCV's QR detectors from one in how they were called: the crashes were three in twelve runs and left no core to read. docs/PERFORMANCE.md records the runs and why it was taken back. |
| A force-stop in the middle of a reading (entry 414 section 2) | not written | It did not reproduce in five rounds, so there is nothing for a shooter to do differently; the check runs after every nightly. |
| The corpus's six false marks, entry 410 section 1 (`grouplab scoreboard --corpus`, local) | not written (entry 461, 2026-10-21) | Decided twice since on the same sheets: entry 415 section 2 and entry 434 found that nine photographs with a hole truth cannot separate a crease's shadow from the sheet it was found on, and the one test that removed the shadows also removed real holes. Already covered by entry 415's row; it reopens only when the learning loop's corrected submissions give a held-out share with creased sheets. |
| What an Android tablet's browser says when it asks for the desktop site (entry 403) | not written | One page's guess fixed; what the browsers report is in PHASE1-RESULTS.md and the published documentation it cites, and a shooter only needs the right download button. |
| Fix holes going blank after a hole was added, error report 27 (entry 401) | not written | A fault in one screen, found and fixed; nothing in it changes what a shooter does beyond installing the fix, which the release note says. |
| The phone's reading of a photograph made about a third faster (entry 400) | not written | Reading independent pieces at once is ordinary engineering, and nothing in it changes what a shooter does; docs/PERFORMANCE.md holds the measurement. |
| Where a photograph's bull-centre error comes from, and photographs that lost their camera tags (entry 399, `grouplab photo-parts`) | **written**, as part of the article on how far off square a photograph can be (entry 401 item 3) | It changes what a shooter does: a photograph sent through an app that drops its camera details was read with no lens correction, and the error that is left comes from the paper's own relief magnified by a wide lens, so flattening the sheet matters more than squaring up to it; whether the main lens from farther away helps as the geometry says is for request 94's photographs to show. |
| Twelve planning drafts brought to ready, entry 392 section 1 | **eleven ready, one draft** | Each changes what a shooter does or reads, which is why they were proposed; the work was checking them. Corrections found: the shotGroups author's name, a sheet's bull count, a barrel-life claim, CEP 90 against mean radius, a removed zero picture, the first-run units, the CEP circles' strokes, a scan's believed resolution, a friend named, and entry 391's feed mean (99.28 percent, not 99.30). aim-points-by-optic-class waits on request 86. |
| The M834's feed over two prints (entry 391), and the M220 label (entry 390) | **written**, as a section of article 22, `printer-true-size` (entry 392) | It changes what a shooter does: check a printer across and down, because one printer was true across its head and 0.7 percent short along its feed every time. Measured numbers only. |
| Phase 9's baseline, desktop and emulator (entry 388 section 4) | not written | A record to measure later changes against, with nothing changed and nothing found that another shooter or developer would act on; docs/PERFORMANCE.md holds it. |
| The phone's quality sweep at three widths (entry 388 section 2) | not written | A check of GroupLab's own screens; what it finds is fixed or put to planning, and the method is a test, not a finding. |
| A second line for store-bought fits carried by many features, question 87 (`grouplab fingerprint-trial shipped`, docs/notes/fingerprint-trial.md) | **no** | Already covered by the fingerprint trial's own article when it is written (entry 332's row above): that features alone name the wrong store-bought target is its main finding, and this run adds one number to it, wrong fits of 590 features among the Shoot-N-C artworks, which belongs there as a sentence. |
| The range photographs of 4 October through recognition and Find holes, entry 374 section 1 (`grouplab scoreboard --corpus`, local) | **no** | The data cannot separate the effect from the confounds: one photograph of each store-bought target, counts only, no hole positions; GroupLab's own sheets found 137 of 145 with no false mark, which the scale and detection articles already say. Revisit with request 58's sheets. |
| Which bull each shot belongs to, entry 376 Part A (Alan's tablet photo, 399 places for one hand-added hole) | **written and published** (entry 461, 2026-10-21), as two sections of `/research/wrong-bull/` | It changes what another developer builds: a sheet of one shot a bull is a matching problem with a prior (the shooting order), and a tie the holes cannot break is asked, not guessed. The phone's pictures were not needed: the numbers are in results-376-400.md and the tests named in the article. |
| Corner brackets that do not depend on the cut, entry 375 (`grouplab surface-trial --brackets`) | **written**, as a section of `/research/scale-markers-beside-a-target/` (entry 402) | Already covered in part by the scale markers article still to be written (entry 365): it belongs there as one section, that the brackets' codes give the scale and a gap of 10 mm moves it by nothing, on computer-made photos only. |
| A sheet shot one bull off in every shot, entry 374 (the C bull of 4 October) | **written and published** (entry 461, 2026-10-21), in `/research/wrong-bull/` with entry 376 Part A | The C bull is the second unzeroed sheet (the first, 2026-09-26, was already in that article), and what it shows, that a row higher fits exactly as well and only the shooting order separates them, belongs with the bull matching rather than the zeroing article. |
| The Phomemo M834's print commands from one recording, request 73 (docs/PHASE1-RESULTS.md) | **written and published**, `/research/phomemo-m834-print-commands/` (entry 402) | It would change what both do: a shooter printing a target through the Phomemo app gets it 5.3 percent small, and a developer gets the M834's raster (LZO1X in 4 KB blocks over the serial port), which nothing published describes. Next session, with Alan's first direct print. |
| Scale markers beside a target, entry 365 (`grouplab marker-trial`) | **written and published**, `/research/scale-markers-beside-a-target/` (entry 402), on computer-made photos only, saying so | It would change what a shooter does: a measured board gave 0.015 percent, a scale bar 0.06, corner brackets 0.07 on 12 in and 0.2 on a poster, a bank card 0.15, on computer-made photos. Written once request 76's photos on real paper confirm or correct the figures, since every figure so far assumes a perfect print. |
| Finding a store-bought target's corners on a counter, entry 362 (src/GroupLab.Cli/Imaging/StoreTargetOutline.cs) | not written (entry 461, 2026-10-21) | Five photographs on one counter cannot separate what the surface does from what the method does, and request 74's kitchen table photos have not come in three weeks; GroupLab already says on screen when it cannot find the corners, and Add a store-bought target lets the person place them. Reopened only if request 74's photos and a few more surfaces arrive. |
| A fingerprint of store-bought targets, entry 332 (docs/notes/fingerprint-trial.md) | **written and published** (entry 461, 2026-10-21), `/research/recognizing-store-bought-targets/` | Decided on what exists, as Alan's decision of 2026-10-01 (entry 341) says: no second sheets, so the article says the scale is measured only against the learned sheet and shows the warning a shooter checks. The developer's half, that features alone name the wrong product and a color layout read through the fit removes it, with question 87's run, stands on 323 pictures. Synthetic, which its first lines say; no maker's artwork shown. |
| The detector under synthetic degradations, entry 261 (docs/DETECTION-LEARNING-STUDY.md section 1) | not written (entry 461, 2026-10-21) | Still synthetic holes on one sheet, which cannot separate what a condition does from what a real hole does; the scoreboard has no real sent photographs sorted by condition yet, and what a shooter would do (light evenly, flatten the sheet) is already in photographing-targets and curled-angled-paper. |
| Nineteen angled photographs of one scanned sheet (entry 238) | written, as a section of curled-angled-paper, with a figure | It tells a shooter how steep a phone can be held and why, and it moved GroupLab's own limit from 40 to 37 degrees. |
| Phone photos of three load sheets against their scans (entry 233) | written, as a section of photographing-targets | It changes what a shooter does at the kitchen counter: shade all of the sheet or none, hold it down outside the print; and it shows the suppressor result can be repeated with a phone. |
| Question 38: a photographed hole has no size constant | **already covered** | Articles 1, `photo-hole-size`, and 2, `hole-is-not-the-bullet`, are that finding. |
| Question 44: the bent-sheet model predicts a held-out marker as well as a fitted one | **not written** | It improved the bull centers on seven of seven photographs and worsened the hole positions on seven of seven, so there is no conclusion yet that a developer could build on, and the model is not adopted. Revisit if a model improves both. |
| Entry 130: photographs against scans of the same sheets | **already covered** | `scans-against-photos` is that comparison. |
| Entry 157: how far off square a photograph can be | **written and published**, `/research/how-far-off-square/` (entry 402), with entry 399's numbers | Up to 32 degrees the holes in a photograph kept the square-on photographs' error, while the bull centers grew three times worse. That changes how a shooter holds the phone. But nothing past 35 degrees has been measured against a scan, and the article's useful sentence is where it stops working; request 18 asks for the photographs that would say. |
| Entries 196 and 197: a touching pair is found as two shots about half the time, wherever it sits | not written (entry 461, 2026-10-21) | Twenty synthetic seeds a case, and the only real sheet with many touching holes is the orange commercial target, which no article shows; question 57 (a sheet of two to four marks) was answered on 2026-09-25 and brought no real sheet. What a shooter would do, say how many rounds you fired, is in the user guide's review section and in one-hole-or-two's subject. |
| Entry 198: OpenCV with ArUco and WeChat QR under OpenCvSharp on Android | **written and published** (entry 461, 2026-10-21), `/research/opencv-on-android-from-dotnet/` | It changes what another developer builds: no published runtime carried those modules for .NET on Android when looked at, and the build is one script with two traps, a binding compiled to nothing and 16 KB pages. The build has run in every Android build since 2026-09-25. |
| Entry 157: a white sheet on a white board cannot be outlined | **not written** | A limit of GroupLab's own outline finder, with nothing a shooter would do differently beyond what the application already tells them. |
| Entry 158 program A step 2: the scan detector on overlapping holes in photographs | not written (entry 461, 2026-10-21) | Its only sheet is the orange commercial target, which no article names or shows, and the result, about one shot in seven found alone, measures a scan detector on photographs it was never built for. Steps 3 and 4 still need the sheet scanned (request 19). |
| Entry 226 section 2: two suppressors, one 25 shot sheet each | **written**, `suppressor-shift` | It changes what a shooter does (check the zero after swapping cans), and the test just detects a 0.28 in shift at p = 0.049. The confounds are named in the article next to the result, with the three sheets that would separate them. |
| Entry 226 section 1: the zeroing grid could not be read through a scope | **not written** | Already covered by `designing-a-readable-target` and the visibility rule of `can-you-see-the-bull`; the grid's redesign is described in docs/TARGET-LIBRARY.md section 5. |
| Entry 252 sections 3 and 4: shots needed to zero, and entry 250 section 4's one-shot zero | **written**, `shots-to-zero` | It changes what a shooter does: within one click takes a handful of shots, the closest click can take hundreds, and a one-shot zero is honest only for large errors. |
| Entry 158 program B: hole size against velocity and nose shape | **covered in part, and extended** | Step 1 is articles 1 and 2. What cannot yet be separated, and the test that would, is added to article 1's "What we still do not know". |
| Entry 322 section 2: why the lens fit leaves the far column of markers out on angled pictures | **not written** | The far column was off the sheet's plane in that one sitting, a lifted margin, and no lens model reaches it; four pictures of one sheet cannot say how often paper lifts or by how much, and docs/DETECTION-LEARNING-STUDY.md section 9 holds the measurement. |
| Entry 324 section 1: a bent-sheet registration for a lifted far margin | **written and published**, `/research/bent-sheet-registration/` (entry 402), saying it rests on two pictures | It would change what a developer builds (a smooth correction over the lens fit, taken only when it predicts the markers the flat fit left out), but it rests on two angled pictures of one sheet; worth an article once a second sitting with a lifted or curled sheet confirms it. |
| Entries 331 section 1 and 352 item 2: printed numbers on store-bought blanks taken for holes | **written**, `printed-numbers-are-not-holes`, published 2026-10-09 (entries 392 and 393) with a figure of drawn shapes; two numbers with no record behind them were taken out | It changes what another developer builds: a test that removes print by its stroke width also removes real holes, whose dark rim is drawn like a stroke (44 on the fifteen scans), and a small closed counter is what separates a printed 6 from them. No picture of the maker's artwork is shown. |
| Entry 344: a fingerprint and its scale from a camera photo of a poster | not written (entry 461, 2026-10-21) | Every photograph was synthetic with no lens distortion, and no real phone photo of a real poster exists (request 69 was the screens, not a sitting). What it adds to the fingerprint article, that typing the printed size beat a GroupLab sheet beside a poster, cannot stand without one. |
| Entry 334: Alan's 387 chronograph exports read | **not written** | Three strings of 831 whose own figures differ from their shots, two of them an SD of 0.0, is worth a line in the user guide (it is there) rather than an article; what a shooter would do differently is only to read the shots rather than the summary. |
| Entries 342 and 352 item 4: where the analysis spends its time | **not written** | Nothing a shooter does changes, and what a developer would take from it, profile before changing anything and keep every figure identical, is already the method on `docs/PERFORMANCE.md`. |

## Program A: the ST-4, 5 and 10 shot groups

Entry 158 section 2, run on the 2026-09-20 ST-4 sheet with Alan's twenty groups and 115 shots, as entry 172 replaced step 1. The ST-4 is the
orange commercial target, so under the rules above no article names or shows it.

**Registration from the sheet's own grid**, `grouplab st4`, `GridRegistration`. The printed 1 in grid's crossings are found from the
orange lines and counted into a lattice, so every crossing's true place is known. Eight of the nine frames registered; the ninth, the whole
sheet from furthest back, gives the grid at 48 pixels an inch and too few crossings. The root mean square residual of the crossings, in grid
inches:

| frame | pixels an inch | homography | with the lens's radial terms |
|---|---|---|---|
| 185950, close | 480 | 0.019 | 0.013 |
| 185953, close | 456 | 0.028 | 0.021 |
| 185956, close | 444 | 0.031 | 0.021 |
| 185958, close | 504 | 0.018 | 0.012 |
| 190001, close | 396 | 0.044 | 0.029 |
| 190005, whole sheet | 180 | 0.018 | 0.013 |
| 190009, whole sheet, oblique | 180 | 0.048 | 0.045 |
| 185944, whole sheet, square on | 168 | 0.050 | 0.044 |

The lens's terms lower the residual on every frame, by a third on the close ups, as entry 157 section 4.4 found on GroupLab's own sheets.
What remains, 0.012 to 0.045 in, holds the crossing finder's own error, a few pixels, and a sheet that is not flat on its board, which a
homography with two radial terms cannot follow.

**Detection on overlapping holes, step 2.** The neutral darkness detector, built for scans, with the 0.264 in calibre, finds **54 of the
400 shots in view across the eight frames as a mark of their own**, about one in seven; every other shot is merged into a neighbour's mark,
or not found. A five shot group is typically one or two marks between 0.3 and 0.6 in across, which is two or three touching holes read as
one. Marks found on the printed grid away from every group are few, 13 in all. Two close ups, 185950 and 185958, and the oblique frame
placed their marks away from the groups they show, because their lattice was offset or miscounted; their counts are not to be read.

**The same group in several frames**, entry 172 section 3 item 2. Where a group's marks were found in more than one frame, their center
agreed within 0.006 to 0.17 in on the frames that aligned, and by up to 0.77 in where a frame found a different subset of the merged holes.
So the photograph does not move a group by much; what it changes is which holes the detector can see.

**Steps 3 and 4 wait.** What five shots tell you needs every shot placed, and this detector cannot place overlapping holes in a photograph.
A 600 dpi scan of the same sheet might: on a scan GroupLab tells one hole from two by their size, which is what that part was built for.
Request 19 asks Alan whether the sheet can still be scanned. Entry 172's zero offsets, section 2 item 4, wait for the same reason, and also
need the aiming marks' own positions measured rather than read off the annotated photograph.

## Program B: what would separate speed from everything else

Entry 158 section 3. **Step 1 is measured and published**: on the 2026-09-20 scans a hole measures 0.765 of the bullet for the .22 LR,
0.92 to 0.95 for the 6 ARC and the two 6.5 Creedmoor sheets, articles 1 and 2. The spread of a single hole about its sheet's median is
large: `docs/SCAN-MEASUREMENTS.md` section 3.5 measured a standard deviation of 0.024 to 0.043 in in hull diameter on four of its five groups of 29 to
104 holes, about 0.09 to 0.16 of the bullet.

**Step 2, what is confounded.** The .22 LR differs from the centerfire sheets in every way at once: speed, about 1080 against 2500 to
2845 ft/s; nose, round against spitzer; construction, bare lead against a jacket; and diameter, 0.222 against 0.243 and 0.264. The paper,
the scanner and the afternoon were the same, but the distance each was shot at and its backing were not recorded as the same. So the data
says a .22 LR hole closes up more and cannot say why. Question 38 already showed how strongly the light moves a photographed hole, which is
why only scans are used here. The scanner is a Brother MFC-J430W, a Letter flatbed (entry 235): GroupLab's own Letter sheets fit it, and
a commercial sheet larger than Letter is photographed and measured with the four-point method and the per-bull scale of entry 228, with a
ruler or a GroupLab scale card laid on it when it has no printed scale.

**Step 3, the test that would settle it.** Everything held but the cartridge:

- One printed batch of GroupLab 25-bull Letter sheets, one backing, stapled the same way, one distance, 50 yd, and one flatbed at 600 dpi.
- **The core set** (entry 235, what Alan has and can shoot in one afternoon): .22 LR subsonic, .22 LR high velocity, .300 Blackout
  subsonic, and 6.5 Creedmoor or 6 ARC. The .22 LR pair is the cleanest speed comparison on offer: one width, one kind of bullet, two
  speeds, and it is the rimfire question itself. **Extras if there is time:** 8.6 Blackout subsonic, .510 Whisper, and the other of 6 ARC
  and 6.5 Creedmoor. **.300 Blackout supersonic is dropped:** Alan has none and would have to load it. What it would have added is a
  second speed pair at another width; it would not have isolated speed anyway, because a subsonic and a supersonic .300 Blackout use
  bullets of different weight and shape. `docs/RANGE-PLAN-HOLE-SIZE.md` is the one page plan for the range.
- One shot to a bull, so no hole touches another, **two sheets, 50 holes, for each cartridge**, the sheets shot in an interleaved order so
  the light and the paper's age are not on one cartridge's side.

**How many holes.** With a per-hole standard deviation of 0.12 of the bullet, the middle of section 3.5's range, comparing two cartridges'
mean ratios at the 5 percent level with 80 percent power needs 2 (1.96 + 0.84)^2 (0.12 / d)^2 holes each to see a difference d: 90 for
0.05, 23 for 0.10, 10 for 0.15. The .22 LR sits 0.17 below the centerfire mean, so 50 each sees a difference that size with room to spare
and one of 0.067 at the 80 percent power. Two sheets per cartridge, rather than one of 50, keep a single sheet's paper or backing from
passing as the cartridge's.

**The two comparisons that decide it:** the four subsonic cartridges against each other, 0.222 to 0.510 in at one speed, which is diameter
alone; and .300 Blackout subsonic against supersonic, and .22 LR subsonic against high velocity, which is speed alone at one diameter (with the core set, the .22 LR pair alone does this). If
the subsonic ratios agree whatever their diameter and differ from the supersonic ones, it is speed. The round nose against spitzer cannot
be separated by this set and is said so.

**Step 4.** The article waits for the data. Until then article 1 says what can and cannot be separated. Request 20 asks Alan to shoot the
test when he can.
