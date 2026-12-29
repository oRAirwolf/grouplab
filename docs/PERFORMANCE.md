# Performance

**The Performance phase has begun, and has changed no figure.** Entries 342 and 352 made the first changes, each measured against every gate before it was kept; the record below is measured after them. This page is the baseline the phase started from, the method it follows, what each round changed, and the wasteful things noticed while measuring. `DESIGN.md` section 21 Phase 9 is the phase itself; `NOTES-FROM-PLANNING.md` entry 117 is where it came from.

Alan's words are the reason it exists: "Once the program is working as intended, I want to add an optimization phase to work on making the software perform better. I can already tell it is somewhat slow running." He has not said where, and nothing here guesses: every operation is measured and the answer is left to name itself.

## The baseline gate, entry 388 section 4

Planning said on 2026-10-07 that the application has settled enough to measure. The baseline is in `docs/performance-baseline.json`,
measured 2026-10-08 on TACIT-BLUE (Release, commit ca0075c7, nothing else working), and nothing was changed for speed. A
later measurement on the same machine fails the gate when a figure is **more than a quarter slower and 20 ms slower** than its baseline
(`BenchGate`), and a figure the baseline names that was not measured fails too. CI still reports and does not gate. All three passed on
the code that set the baseline, the bench's eleven figures within 7 percent of it.

```
grouplab bench --gate docs/performance-baseline.json
GROUPLAB_PERF_GATE=1 dotnet test tests/GroupLab.App.Tests -c Release --filter Phase9BaselineTests
pwsh scripts/startup-time.ps1 -Gate
```

Moving the baseline is planning's decision, with `--baseline`, `GROUPLAB_PERF_BASELINE=1` and `-Baseline` on the same three.

| The wait, in a person's terms | Median, ms |
|---|---|
| start-up to a usable window (five launches of the Release build) | 1,081 |
| a new window ready to use, in the process | 147 |
| open a 600 dpi scan, as Open opens it, decoded off the window's thread | 965 |
| switch between three open targets, each with the scan | 7.3 |
| images / load a 600 dpi Letter scan | 634 |
| images / load a phone photograph | 47 |
| measurement / identify the sheet from its codes | 210 |
| measurement / the generated sheet, stage by stage | 437 (462 before entry 392) |
| measurement / the generated sheet, stage by stage: S5-S8.holes | 294 (333 before entry 392) |
| measurement / a 600 dpi scan, stage by stage | 1,671 (2,604 before entry 392) |
| measurement / a 600 dpi scan, stage by stage: S5-S8.holes | 693 (1,769 before entry 392) |
| measurement / find holes on a target GroupLab did not print | 296 |
| statistics / the whole analysis of a marking | 1.2 |
| end to end / one sheet from file to figures | 530 |
| end to end / a batch of ten sheets | 4,150 |

**The emulator** (`android-emulator.yml` with `baseline`, `scripts/android-perf.sh`): GitHub's x86_64 emulator with software drawing,
so a record of the emulator rather than a phone, and never a gate. Its figures are in the baseline file under `emulator`.

**What the gate was planned to cover, and still does:**

- **The times a person actually waits:** start-up to a usable window, opening an image, a full analysis of a 600 dpi Letter scan, a full analysis of a phone photograph, the analysis screen after Accept, and a batch of ten sheets.
- **Per platform**, because the answer differs: this desktop today, and a mid-range Android phone when Phase 6 exists. A phone is several times slower, and an analysis that is merely slow here is unusable there.
- **Responsiveness separately from speed.** A window that freezes for four seconds feels worse than one that works for six and says what it is doing. The interface table below records the freeze as its own figure for exactly that reason.
- **Memory too**, since a 600 dpi colour scan is about 25 MB before anything is derived from it.

## Entry 537 item 2, 2026-12-29: the torn fibers' search from its set cells only, every result the same

**The phones' own times after entry 534.** Test Lab's run of 2026-12-29 (52423391067, nightly 285) read the same sample scan on the same three
phones as the run before it (52008237776, nightly 283), one reading each:

| ms, nightly 283 and then 285 | b8q | cubs | houji |
|---|---|---|---|
| the hole stage | 521, 312 | 746, 543 | 913, 688 |
| of that, judging the marks | 319, 121 | 405, 198 | 500, 225 |
| of that, aligning each bull | 60, 52 | 95, 93 | 107, 145 |

The `result=` fingerprint is 65620ff3f590e8a8 on every phone in both runs. Judging the marks was still the slowest step of the hole stage, so it
was taken again. On the computer nearly two thirds of it was one part, finding where specks of torn paper gather:

| On TACIT-BLUE, 8 processors, median ms of 15 | Before (c98649e8) | After |
|---|---|---|
| the phones' picture (8 MP), judging the marks | 80 to 84 | 50 to 52 |

- **Every starting point read a whole disc of the picture, up to four times over**, 32,606 of them on this scan. The specks are now listed row by
  row with running totals, so a disc's middle comes from the two ends of each row. Every sum is of whole numbers, so none can differ.
- **How full each square is** came from a table of totals the size of the picture, 32 MB of it. It now comes from counts moved down a row at a
  time, on every processor, and rows with too few specks near them are passed over.

Proof: 270 different sheets kept here, each read with no caliber, at .224 and at .338, gave the same holes, the same fingerprint and the same
refused marks in all 810 readings on both versions. `WhiteBackerSpeedTests` compares the starting points, in their order, and 1,600 discs with the plain way.
**The phones' own times after it are owed**, from Test Lab's first run on a build with it.

## Entry 534 item 1, 2026-12-27: judging the marks on a scan, about three times sooner, every result the same

**Measured on real phones first.** Test Lab's run of 2026-12-26 (52008237776, nightly 283) read the sample scan, caliber named, on three phones:

| ms | b8q | cubs | houji |
|---|---|---|---|
| the hole stage | 521 | 746 | 913 |
| of that, judging the marks | 319 | 405 | 500 |
| preparing the picture | 274 | 263 | 302 |
| the codes | 202 | 260 | 313 |

So judging the marks was the slowest single step. Most of it was the look for torn fibers over a white backer (error report 60), which runs on
every scan with a caliber named:

| On TACIT-BLUE, 8 processors, median ms | Before (cf27fde0) | After |
|---|---|---|
| the phones' picture (8 MP), judging the marks | 124 | 44 |
| the 600 dpi scan, judging the marks | 367 | 125 |

- **Each pixel's color was worked out for the whole picture**, a call a pixel, to judge a few specks. It is now asked only for a speck's own pixels.
- **The specks' map, the print near them and the coarser copy** are made on every processor, and a mask is grown a strip of columns at a time.
- **Most starting points settle on a cluster already found.** That is asked before the disc is judged, and empty cells are passed over many at a time.

Proof: every distinct local picture was tried on both versions, and the 265 that are GroupLab sheets, each read with no caliber, at .224 and at .338, gave the
same holes, the same `result=` fingerprint and the same refused marks in all 795 readings. `WhiteBackerSpeedTests` compares the new masks with the plain
way, pixel by pixel. What is left of the other two slow steps, preparing the picture and
reading the codes, is OpenCV's own decoding (question 106). **The phones' own times after it** are at the top of entry 537's section, above.

## Entry 532 section 1, 2026-12-25: the picture check, about five times sooner, every result the same

On Alan's iPad mini, nightly 278 read a photo of a real sheet in 11.3 s, of which the picture check (`S4.capture`) took 8.1 s and finding the holes 1.1 s.
The check has four steps, and each was timed on TACIT-BLUE on a real photo made 12 MP:

| On TACIT-BLUE, in ms | Before (b08d572f) | After |
|---|---|---|
| the sheet flattened | 24 | 3 |
| focus | 9 | 6 |
| shake | 8 | 6 |
| exposure | 44 | 2 |
| all four | about 85 | about 17 |

- **Exposure, focus and shake sorted every value to find a middle or a share.** The values are whole numbers of a small range, so they are
  counted instead, which gives the same number exactly.
- **The sheet was flattened one row after another.** The rows are now shared between the processors, and a point inside the picture reads its four
  neighbors straight (`PortableImaging.WarpPerspective`).

Proof: `CaptureQualitySpeedTests` compares the counting with the old sorting, and the flattening with one row at a time, to the bit; and all 357
different photographs kept here were read by b08d572f and by this code with the same words, and the same written reading to the byte for each of
the 141 that wrote one. On the iPhone simulator 30 readings gave the same four `result=` fingerprints before and after (ios-app runs 51568779933 and 51745550454),
but what it reads is a scan, which skips this check, so it gives no time. **No iPhone or iPad has timed it yet**: the log now has the four steps
on a line `read.capture`, and the iPad's own figure goes here from the first photo read there on a build that carries it.

## Alan's queue of 2026-12-23, item c: the hole stage on a photo, every result the same

The steps a real phone timed on Alan's photo of 20 December (`read.stage`, the submission's own log): holes 1,034 ms, of which judging the
marks 694, codes 844, markers 376. On a photo of a diamond sheet from 14 December: holes 1,348 to 1,434, of which the paper 413 to 477.

| On TACIT-BLUE, one processor, code compiled ahead as a phone's is, best of 12 | Before (168e90e9) | After |
|---|---|---|
| Alan's photo of 2026-12-20, the hole stage | 5,092 ms | 237 ms |
| the same, judging the marks | 4,808 | 146 |
| a photo of a diamond sheet, the hole stage | 611 | 296 |
| the same, drawing the sheet | 153 | 30 |
| the same, the paper and the bulls' ink | 236 | 112 |
| a photo of a ring sheet, the hole stage | 290 | 242 |

- **A diamond's sine and cosine were worked out for every pixel**, and 256 times for every pixel on its edge. They are one pair for the whole
  shape (`Outline.SquareFrame`), and the sums after them are the same in the same order.
- **A ring asked every pixel of its empty middle and of its solid ink** how much of it was covered. Each row's two runs are found once, a whole
  pixel short of where the edge is sampled (`SceneRasterizer.FillBand`).
- **A mark's pixels were found by testing each against its outline.** Five places now take each row's run from `RowInside` (entry 410).
- **A web of creases across the whole sheet** (one mark 2,208 by 1,680 pixels on Alan's photo) was tested pixel by pixel at every place a hole's
  disc could lie. The disc's rows are now subtractions from sums made once, at the same sample points (`DarkDisc`), and a mark already too
  large to be a hole no longer has its moments summed. **The look at such marks was new in 6b109e80 and 168e90e9, so nearly all of the first
  row gives back what those two had added, before any nightly carried it.**
- **Tried and refused**: skipping marks over ten holes across, which would have been quicker still. It lost a real hole, shot through the top
  edge of a sheet and joined to a mark along that edge, on two of the pictures below.
- **Tried and not kept**: judging the marks side by side, and drawing the bulls' two inks side by side. One mark held nearly all the time, and
  each drawing already uses every processor.

Proof: `SceneRasterizerRingTests` compares 160 rings and diamonds with the pixel by pixel fill, to the bit; and all 472 readings of the local pictures (every sheet at its own caliber and at .338) gave the same shots, bulls and scale on 168e90e9 and on this code. These are the computer's times; no phone has timed this build yet.

## Alan's queue of 2026-12-14, item 4: the codes' reads, a cut-out read no larger than the whole picture is

**Measured first** (scratch timers, taken out after; Release, this desktop): on five range photographs of GroupLab sheets, the marker
search is 126 to 481 ms a photo and each place read square on costs WeChat's reader 46 ms on average, the second reader's decode 7,
its search 8 and its multi-decode 6; cutting the places out about 34 ms a photo. Where WeChat finds a code and the second reader cannot
decode it, WeChat's own text was never a GroupLab frame (7 of 7, its byte payload mangled), so it gives no shortcut; making the two
readers once instead of for each read saves 0.2 ms in 100. What question 106 keeps, a read of every place by both readers, is OpenCV's
own fixed work and was left. **Found:** where the markers place a code by a fit stretched far past them, the cut-out round it is
clipped to the picture and can be the whole picture. A range photograph of a blank sheet with two GroupLab sheets cut off at its edges
spent 381 of its 410 s identifying in "cut out where the markers put them and enlarged", two of its 14 cut-outs being the whole 4,000
by 3,000 picture read at 2, 3 and 4 times, 174 s each, none of them reading anything. **Taken:** a cut-out is enlarged only while its
longest side stays within the 8,000 px the whole picture's own resolutions keep to (`SheetIdentification.WithinWorkingSide`); a code in
a cut-out that large is large enough for the whole picture's reading. **Nothing moved:** every local picture, 431, identified by the old
build and the new (a scratch sweep printing the sheet named and every step's counts): all identical; their time in identification,
six at once, 2,642 s before and 2,320 after; that photograph 418 s to 105, another 81 to 78, a far photograph of an E bull sheet 41 to
28. `SheetIdentificationTests.ACutOutIsEnlargedOnlyWithinTheWorkingSide` holds the limit.

## Alan's queue of 2026-12-13, item 4: the phone's reading of a photograph, the corner codes first, every result the same

**Measured first** (timers in a scratch test, taken out after: twelve local photographs read as the phone reads them, `Identify` at the
phone's 4,096 px and, where it names no sheet, the sheets sharing the markers' layout and the most alike, each three fresh runs, Release,
this desktop): reading the codes square on is 156 to 534 ms on a GroupLab sheet, almost all of it the QR reader on each place, which
question 106 keeps; a picture whose codes read nowhere spends seconds in the whole-picture reads, the reader's own fixed sequence, which
cannot run on several threads. What was left to take without moving a byte was work done twice: **the marker search**, the same OpenCV
search on the same pixels, ran again in every step that wanted the markers, up to four times on a store-bought target the phone opens
(the codes' places, the check for no marker, the sheets sharing a layout, the most alike); and **the code cut-outs**, each its own managed
warp, were made one after another.

**Taken, two changes, which cannot move a byte:** a picture's markers are kept with it (`LiveSheet.PhotographMarkers`, keyed by the
picture, the backend and a 64-bit digest of every pixel, under a millisecond on 12 megapixels) and given again, a picture whose pixels
have changed searched afresh (`SheetsByMarkersTests`); the places are cut side by side, each into its own slot, in the order of the
places. The codes are still read one at a time, every place of them.

| median ms, three runs | before | after |
|---|---|---|
| the bench's photograph (`grouplab bench --area measurement`, S0.identify) | 461 | 447 |
| reading the codes square on, the bench's photograph | 534 | 482 |
| the same, a range photograph of a load sheet | 211 | 172 |
| cutting out the places, those two | 85 and 51 | 59 and 40 |
| looks like, after no sheet was named: five store-bought or unread pictures | 26 to 181 | 0 |
| the same, the steep range photograph that reads no code | 412 | 59 |

A store-bought target on the phone now searches for markers once where it searched three or four times; on the Android emulator a search
is 590 to 1,000 ms (entry 514), so that is about one to three seconds a picture there, and nothing on a GroupLab sheet that reads.
**Nothing moved:** every local picture (386, with its stated caliber or none) read by the old build and the new: the same 266 runs wrote
a reading, 260 files, 2,695 holes among them, every one identical byte for byte; the bench's result fingerprints are unchanged.
**Left alone:** the whole-picture reads on a picture whose codes read nowhere (one set-of-3 photograph takes 30 s in them), because a
read cannot be made cheaper or shared out without changing what it reads; why the square-on views of that photograph read nothing is
a reading question, not a speed one, and goes to the next look at report 60's photographs.

## Alan's queue of 2026-12-11, item 3: aligning a scan's bulls a sixth sooner, every result the same

**Measured first** (`grouplab bench --gate`, Release, this desktop, 16 cores, then timers put into `Align` and taken out after): everything
is well inside the gate, most figures about half the October baseline. With a photograph's codes left by question 106 (454 ms), the
largest step left that a person waits on is the 600 dpi scan's alignment of each bull, 143 ms of its 323 ms of hole finding. Of it, about
105 ms was the 28 bulls' cells measured at once and 22 ms laying the render over the picture; within the cells, OpenCV's phase correlation
took about 1,050 ms of processor time over the 16 cores and getting each cell's two images ready about 470 ms, because every pixel
worked out its paper level from scratch (`PaperAt`: two divisions, two floors and four clamps a pixel) and the render's level with four
operations on a byte.

**Taken, one change, which cannot move a byte:** the render's level depends only on its byte, so it is looked up from 256 worked out once;
the paper level's two columns and weight are worked out once a column and once a row (`PaperAxis`), and blended with the same expression
`PaperAt` uses, which now calls the same two pieces. The same operations on the same numbers in the same order give the same doubles.
The phase correlation and the overlay are unchanged.

| `grouplab bench --gate`, median ms | before | after |
|---|---|---|
| a 600 dpi scan, stage by stage | 798 | 753, then 751 with the second change |
| of that, finding the holes | 323 | 289 |
| of that, aligning each bull | 143 | 118 |
| the generated sheet, finding the holes | 122 | 116 |
| a phone photograph, finding the holes (its cells are small) | 94 | 93 |

**Nothing moved:** `grouplab analyze-folder --calibre 0.308 --markings` over every local picture a sheet is found on, before and after:
74 markings, 362 holes among them (the 20 September range day's 32 photographs and 5 scans, the 35 Phase 0 pictures and the 2
committed samples), identical byte for byte; the bench's result fingerprints are unchanged and the Core suite passes. **Left alone:** the
phase correlation is two thirds of the step and is OpenCV's own, on cells whose size the registration decides, so making it cheaper
means measuring on smaller or padded cells, which moves a shift; the batch of ten sheets is the command line's folder verb one sheet
after another, and reading several sheets' codes at once is ruled out (OpenCV's QR reader hung macOS and corrupted memory on Linux).

**The second, the marks step** (41 ms on the scan, timers taken out after): 39 ms of it was finding the blobs on the whole 32
megapixel picture, a copy of it 10 ms, the outlines 5, a blank to fill them into 2.5 and the connected components 16, then 22 blobs in
under a millisecond. **Taken, one change, which cannot move a pixel:** the copy is gone, because OpenCV's findContours (since 3.2)
copies the picture into its own bordered buffer and leaves its input as it was; `FilledBlobsTests` holds OpenCV to that. The marks step
is 34 ms (33 to 37), the whole scan 751 ms; the same 74 markings identical byte for byte again. The connected components are left: the
order of the blobs comes from OpenCV's labelling, which a cheaper way would have to reproduce exactly.

## Alan's queue of 2026-11-24, part 3: opening a photo and finding holes on the phones, every result identical

**Measured first, step by step.** Finding the holes (S5 to S8) now times its own nine steps (`RenderDifferenceResult.Took`): drawing the
sheet, warping it onto the picture, the sheet's mask, the dot-pattern check, the paper's level, aligning each bull, the residual, the
morphology and judging the marks. The phone's log writes them as `read.holes`, with the cores it had and whether code is compiled as it
runs, and `phone.detect` now ends with a **result fingerprint** (`ReadFingerprint`: sixteen hex digits of SHA-256 over every bull's and
hole's position, diameter and bull, to the bit), so a change made for speed is shown to change nothing on a device where only the log comes
back. The bench files the same steps under each stage-by-stage figure and prints the fingerprint. Neither enters a trace or a report.

**The computer is not the reason.** `grouplab bench --area measurement --runs 3` (Release, this desktop), with 16 cores and with 2
(`DOTNET_PROCESSOR_COUNT=2`, as the emulator has): a phone photograph's holes 104 and 140 ms, the 600 dpi scan's 334 and 472 ms, the same
fingerprints both ways. The emulator took 5,300 to 10,100 ms on the same kind of picture, about fifty times the computer's with as many
cores, while the stages that are mostly OpenCV took only 3 to 12 times. So the time was in how Android compiles GroupLab's own code.

**What changed: Mono's LLVM code generator for Android's Release builds** (`EnableLLVM`, `GroupLab.Android.csproj`). Android's Release
build was already compiled ahead of time; LLVM compiles it again with a real optimizer. Two runs of `android-emulator.yml` on the same
commit with the baseline, side by side (45520552937 without, 45520556735 with), the emulator's x86_64 at 2 cores:

| median ms, the emulator | without LLVM | with LLVM |
|---|---|---|
| start-up to a usable window (5 launches) | 1,886 | 1,290 |
| read the 600 dpi scan, from the picture to its result (6) | 9,871 | 4,455 |
| of that, finding the holes | 4,349 | 1,414 |
| of that, the codes | 1,737 | 1,005 |
| of that, making the working copy | 1,294 | 735 |
| switch between three open targets (12) | 243 | 109 |
| the sweep's two photographs, the whole reading (7) | 9,155 to 16,734 | 3,637 to 7,753 |

| a sweep photograph's hole steps, ms, typical | render | warp | mask | paper | align | residual | morphology | marks |
|---|---|---|---|---|---|---|---|---|
| without LLVM | 170 to 536 | 576 to 1,280 | 106 to 416 | 209 to 516 | 1,130 to 2,087 | 345 to 1,155 | 934 to 4,195 | 267 to 2,438 |
| with LLVM | 70 to 301 | 75 to 356 | 79 to 185 | 75 to 186 | 283 to 1,236 | 42 to 291 | 80 to 322 | 351 to 686 |

**Every result identical:** the two pictures' fingerprints are the same in both builds on every reading (f5050b3fb21ea0a9 and
3ffa05ba4620ee59, 7 readings each), and so are the hole counts. The APK is 1 MB smaller with LLVM (65.9 MB against 66.9), and the build
takes about a minute longer for each architecture (3 min 5 s against 4 min 8 s for the emulator's). Nothing in the computer's builds
changed. **On a phone's arm64, the same bits are expected but not yet seen:** the one way LLVM could move a
result there is fusing a multiply and an add into one instruction, and Mono's compiler asks LLVM for that only with its fast-math option
(`--ffast-math`, the only place `-fp-contract=fast` appears in the arm64 compiler of the 10.0.12 pack), which GroupLab's builds do not
pass; without it LLVM fuses only operations marked for it, which Mono's code does not carry. A real phone is arm64 and several times faster than the emulator; the Galaxy Fold 7's log of 27 September found the 600 dpi
sample's holes in 2,864 ms on an earlier build, so the same share is expected there, which the next sitting's log will show
(`read.holes`, `phone.detect`'s fingerprint).

**The iPhone: not measurable in CI, so nothing changed.** The iOS simulator run on the same commit (ios-app 45520857473) reads a picture
in 20 to 37 s, its holes 14 to 37 s, because the simulator runs GroupLab's code in Mono's interpreter: its log says `jit=False`. **Corrected
2026-12-11 (question 121):** the SDK does compile a simulator build ahead of time, and the iPhone and iPad run GroupLab's code in the
interpreter too, because `MtouchInterpreter=OpenCvSharp` starts with an implicit "all"; the simulator's figures say more about a phone
than was written here. A device build with LLVM asked for (`MtouchUseLlvm`) passed (ios-app 45526275997, 4 min 16 s against 4 min
47 s without), though its log could not show that LLVM ran (errors only, no build log kept, 63 MB either way). **Question 120 answered
(b), 2026-11-25: on for the iPhone and iPad**, on Android's evidence (`GroupLabAppleLlvm`); each device build now says in `ios-llvm.txt`
whether LLVM ran. The iPhone's own figures, and its fingerprint against a build without LLVM, wait for a real device at request 50's
sitting.

## Entry 514 section 5, 2026-11-23: a phone photograph on Android, stage by stage

**Measured** on the Android emulator in CI (x86_64, android-emulator.yml), not a phone: GroupLab Dev's own `read.stage` lines for the
seven pictures its sweep and audit read in one run, median ms, in three runs of the same code (45159520629, 45176570502 and
45192535919). The computer's column is `grouplab bench --area measurement --runs 3` on the bench's phone photograph (Release, this
desktop).

| stage | emulator, three runs | computer |
|---|---|---|
| prepare (the working copy) | 668 to 889 | |
| load | 268 to 384 | |
| S0.identify (the codes) | 1,291 to 2,497 | 464 |
| S2.fiducials (the markers) | 590 to 1,000 | 86 |
| P0.bulls | 586 to 722 | 23 |
| S5-S8.holes | 4,207 to 6,416 | 97 |
| S9.assign | 98 to 144 | |

**Where the time goes on Android.** Finding the holes is about half of a photograph's read on the emulator, then the codes, the
markers and the bulls. Against the computer, the stages that are mostly OpenCV (the codes, the markers) are about 3 to 12 times slower,
and the ones that are mostly GroupLab's own code (the holes, the bulls) 25 to 66 times. It is not the vector code falling back: with the
computer's hardware vectors turned off (`DOTNET_EnableHWIntrinsic=0`) the holes went from 97 to 135 ms, nowhere near.

**A correction, the same day.** The second run was first taken for GroupLab Dev compiled ahead of time, against the first compiled just
in time, and the difference between them for the effect of it. Both were compiled ahead of time: the project turns off only the
profiled kind (`AndroidEnableProfiledAot=false`), and a Release build for Android then compiles every assembly ahead of time; the
published app holds 109 such libraries, GroupLab's own among them, and both measuring builds were the same size within 4 KB. The
difference was the emulator's from run to run, which the third run shows. Question 119, asked on that reading, is withdrawn. Android's
managed code is already compiled ahead of time; what is not on is Mono's LLVM code generator for it (`EnableLLVM`), which the measuring
switch on the emulator's workflow now builds instead, for a later look across several runs, since one run cannot be told from another.

**Nothing published changed.** The codes stay as question 106 left them; the holes and the markers were each taken already on the
computer (entries 474, 484 and 505) without any figure moving, and nothing exact was found that would change Android's share of them.

## Entry 507 section 2, 2026-11-21: the splash on the computer, and what it costs

The splash (concept C) shows while GroupLab starts and closes as soon as the main window is open. Opening the records and reading the
target library now run on the thread pool from the first line of `Main`, beside Avalonia's own start-up, instead of inside the main
window's constructor; they are the splash's first two steps, and building the screens is the third. `scripts/startup-time.ps1` now finds
the main window by its title, because Windows takes the splash for the process's main window while it is up, and it prints when the
splash first showed. Seven launches each, this machine, nothing else working:

| Build | Main window before | Main window after | Splash first showing |
|---|---|---|---|
| Release, as the gate measures it | 1,210 | 1,316 | 657 |
| Published and precompiled, as it ships | 697 (with the splash turned off) | 711 | 361 |

- **As it ships, the splash costs about 14 ms**, inside the spread of the launches (651 to 706 without it, 706 to 720 with it), and the
  person sees GroupLab at 361 ms instead of nothing until 697.
- **In the gate's plain Release build it costs about 100 ms**, because creating the first window of the process (about 100 ms) and showing
  it (about 100 ms) is mostly first-time work done by the JIT, which the precompiled build has already done; the main window then builds
  about 90 ms sooner and shows as quickly. 1,316 is inside the gate (a quarter and 20 ms over 1,081), which passed.
- **The work moved off the window's thread was small:** the log's `app.startup.work` lines say 35 ms for the records and 62 ms for the
  library, both finished before the splash first draws. Without the splash it saves nothing measurable (1,238 against 1,210).
- **Nothing waits for the movement.** The shots, the spread and the label run on the render thread, so they keep moving while the window's
  thread builds the screens; between steps start-up waits for one frame (5 to 8 ms in the log) so the shots already dropped are drawn
  before that thread is busy. The splash closes once the main window is open, or 300 ms after it first drew if that is later; the main
  window is never held back for it. The log's `app.startup` line gives each part's time from the process starting.

## Entry 505 section 3.4, 2026-11-20: the measurement area again, and the marker step looked at, nothing changed

`grouplab bench --area measurement --runs 5` (Release, TACIT-BLUE, commit 5620fb5c): a 600 dpi scan stage by stage 795.5 ms (2604.2
in the record below, before entries 474 to 484), a phone photograph 811.7, Find holes on a store-bought target 105.7. The largest stages
left: the photograph's codes (S0.identify, 458 ms), kept as they are by question 106 (b); hole finding on the scan (S5 to S8, 330 ms),
taken three times already (entries 392, 433, 447, 474); and the markers (S2.fiducials, 94 ms on the scan, 84 on the photograph), which
no entry had looked at. On a scan that step is one pass of OpenCV's marker detector over the whole page; on a photograph it is two by
design, a first pass sized from a guess and a second sized from the markers it read (entry 322 section 1). The only cheaper way, finding
the markers on a reduced picture and refining their corners at full size, moves the corners by fractions of a pixel, so no figure would
stay the same, and it was not tried. Nothing was changed.

## Entry 484 section 2, 2026-11-08: the chance of a hit in a little over half the time, and Find holes on a store-bought target in about a third, every result the same

**Measured first** (`grouplab bench --runs 5` on commit 5dfdb5f4, then timers put into `HitProbability` for this and taken out after):
with the photograph's codes left by question 106 and the scan's holes and bulls taken down in entries 474 and 481, the next step a
person waits on that had never been worked is a hit probability, 87 ms for the answer and a three-point curve. Of each, about 16 ms
found the rifle's zero, 17 ms the velocity's drop per foot per second where the group was shot, 30 ms flew the trajectories each source
moves, and 23 ms drew the strings. The zero and the drop per fps were worked out again by every model built for one answer, four times
for the same rifle, and the thousand chi-square quantiles the strata come from again for the same degrees of freedom.

**Taken, one change, which cannot move a value:** `HitProbability` keeps the last eight of each (`Recent`), by the inputs they were
worked out from, a record compared field by field, and works each out the same way when it is not kept. The trajectories and the
strings are unchanged.

| `grouplab bench --runs 5`, median ms | before | after |
|---|---|---|
| a hit probability, the answer and its curve | 87 | 49 |

**Nothing moved:** 576 answers, each with its curve, written out before and after as the bit patterns of every chance, interval, cost,
spread and scatter point, over four rifles (one with its launch angle given, one with latitude and spin), three distances, four
precisions with and without degrees of freedom, every preset, and one and two shots, twice over so that kept and not kept answers both
ran: the two files, 56 MB each, are identical byte for byte. The ballistics tests pass.

**The second, Find holes on a target GroupLab did not print** (Experimental), 274 ms on the bench's drawn black-bull target. Timers in
`AnyTargetHoleFinder.Find`, taken out after: more than half of it was the paper's and the print's levels, OpenCV's grey close by a disc
121 pixels across and open and close by one 61 across on the picture reduced to about 100 dots an inch, then the dark holes and the light
ones, which open grey images too. The native filter takes the largest or smallest value under every point of the disc at every pixel.

**Taken, one change, which cannot move a pixel:** `GreyMorphology` does a grey open and close from the element's rows, as
`BinaryMorphology` does for 0 and 1 images (entry 392): the largest over the element's rows of each row's largest within that row's half
width, every half width of a row had by widening the last one a pixel, beyond the image counting as neither, as OpenCV's default border.
`OpenCvSharpBackend.Morphology` sends every image with an ellipse to it that is not 0 and 1; the neutral-darkness detector's grey open
goes the same way. `GreyMorphologyTests` hold the open and the close to OpenCV's to the byte on 15 pictures, from 1 pixel wide to 850 by
1100 at a radius of 60, with shading, noise, 0 and 255, and marks over all four edges.

| `grouplab bench --runs 5`, median ms | before | after |
|---|---|---|
| find holes on a target GroupLab did not print | 274 | 90 to 104 (two runs) |

**Nothing moved:** the command line built before and after: `scoreboard --corpus` on the four local corpus folders, `scoreboard
--synthetic` and `scoreboard --any-target` the same but for their time columns, and `grouplab analyze --calibre .308 --json` on the 600 dpi
sample, the 600 dpi phase 0 scan and the 19 local corpus photographs the same marking file, byte for byte, and the same printed stages
once times are left out. **The bench gate passed** on 2026-11-08 (row 31 of docs/PROOF-CHECKLIST.md), every figure at or below its
baseline. **Looked at and left:** the user-guide PDF, 577 ms, made by the command line only, never while somebody waits.

## Entry 481 part D, 2026-11-07: finding the bulls, about three times sooner, every result the same

**Measured first** (timers put into `SheetMeasurer.LocateBulls` and the locators' `Window.Levels` for this and taken out after; Release,
this desktop, `grouplab analyze` on the 600 dpi scan `scans/phase0/gl-cf25-ltr-1-600-dpi.png`, three runs): the bull stage about 195 ms
cold, and `Window.Levels`, the grey levels inside each bull's page circle, about 2,000 ms of it summed over the threads that locate the
bulls at once: 81 calls, about three passes for each of 25 bulls, mapping 31.7 million pixels back to the page one at a time, about 63 ns
each, to ask whether each is inside the circle. Each pass asks again about nearly the same window.

**Taken, one change, which cannot move a pixel:** a page circle seen through a homography is convex, so on each row of the window the
pixels inside it are one run. `Window.Levels` now finds the run's two ends by testing pixels inward from each side of the window with
the same test as before, and counts the pixels between them without mapping them. Only for a homography, with or without a lens's radial
distortion; a marker mesh, a bent sheet or a curved surface is still mapped pixel by pixel. `BullLevelsTests` holds the histogram to the
pixel-by-pixel one on up to 860 windows, from a flat scan to a steep photograph and with radial distortion well past a phone's.

| `grouplab bench --runs 5`, median ms | before | after |
|---|---|---|
| a 600 dpi scan: P0.bulls | 117 | 35 |
| a 600 dpi scan, stage by stage | 849 | 774 |
| a phone photograph: P0.bulls | 45 | 21 |
| the generated sheet: P0.bulls | 21 | 8 |
| one sheet from file to figures | 280 | 259 |
| a batch of ten sheets | 2,173 | 2,083 |

**Nothing moved:** the command line built before and after: `scoreboard --corpus` on the four local corpus folders, `scoreboard
--synthetic` and `scoreboard --any-target` are the same but for their time columns, and `grouplab analyze --calibre .308 --json` on the
600 dpi sample, the 600 dpi phase 0 scan and the 19 local corpus photographs gives the same marking file and the same printed stages,
bull for bull and hole for hole, once times are left out. **Stopped here, on purpose:** what is left is the photograph's codes (S0.identify,
about 450 ms, question 106's (b) leaves it), decoding a 600 dpi PNG (about 330 ms, libpng's own), and the hole stage, measured and taken
down in entry 474; nothing else in the bench is a tenth of a second.

## Entry 474 section 1, 2026-10-26: finding the holes, a fifth sooner, every result the same

**Measured first** (timers put into `RenderDifferenceHoleDetector.Detect` for this and taken out after; Release, this desktop, the 600
dpi sample with 25 holes, six warm runs, median ms): drawing the sheet at 600 dpi 81, mapping it onto the picture 37, the alignment 125,
the residual 44, the open 11, the close 10, the marks one by one 122 (of which the moved print check 46 and the moments 13; the rest is
OpenCV outlining and labelling the whole mask), about 466 in all.

**Taken, three changes, none of which can move a pixel:**

- **The sheet drawn in bands of rows at once** (`SceneRasterizer`): every fill touches only the rows it covers and each pixel sees the same
  items in the same order, so each band draws all items clipped to its rows. 81 to 19 ms. `SceneRasterizerBandsTests` holds the pixels to
  the one thread's at 600 dpi, with words, stretched, a region, scaled and the value channel, at 7, 64 and the chosen number of bands.
- **The moved print check's darkest and lightest within the opening** (`DiscExtremes`): the disc taken row by row, each row's stretch
  grown from the one a pixel narrower, about three times the radius a pixel rather than the disc's area. 46 to 10 ms.
  `DiscExtremesTests` holds it to the disc walked whole on 300 random images, boxes and radii from 0 to 15.
- **The residual's paper level**: the blocks either side of each column and row worked out once, and the level by the same sum as
  `PaperAt`. 44 to 30 ms.

| `grouplab bench --runs 5` | before | after |
|---|---|---|
| a 600 dpi scan: S5-S8.holes | 403 | 310 |
| the generated sheet: S5-S8.holes | 189 | 117 |
| a phone photograph: S5-S8.holes | 125 | 97 |
| one sheet from file to figures | 327 | 267 |
| a batch of ten sheets | 2,755 | 2,126 |

**Nothing moved:** the command line built before and after: `scoreboard --corpus` on the four local corpus folders, `scoreboard
--synthetic` and `scoreboard --any-target` are line for line the same but for their time columns, and `grouplab analyze --json` on the
600 dpi sample and the 15 local corpus photographs is the same file to the last digit once times are left out. **The bench gate passed**;
start-up 1,162 ms against 1,081, within it. **The window's gate** (`Phase9BaselineTests`) fails on "a new window ready to use", 172 ms
here against 147, and fails the same on the code before this change (184 and 187 in two runs), so it is older than this and is written
down here for the next round rather than chased now. **Not changed:** the alignment's phase correlations (entry 433 says why), OpenCV's
outlining and labelling of the mask, which cannot be cut down without risking a mark joined differently, and the first trajectory, already
warmed in the background (entry 414) and precompiled in every desktop build since nightly 220. Nothing reads QR codes on several threads.

## Entry 464 section 4, 2026-10-21: from opening a picture to its analysis, stage by stage, on the desktop and the phone's path

**Measured** on this desktop (Release, commit 88f8aeb4) while other work was building on the machine, so every figure is a median and
before and after were measured by turns under the same load. Two paths, each in one process, one run thrown away and then five, the
whole measured twice: the window's (Open's decode, the codes, the analysis keeping the timeline's pictures, then every figure the analysis
screen shows) and the phone's (`PhoneAnalysis.Run` headless, as GroupLab Dev reads a picture handed to it, the stages as it logs them).
Four pictures: the 600 dpi sample with 25 holes (a flatbed scan), two Fold 7 photographs of the local corpus (sitting-2026-09-29
picture-1 and range-2026-10-04 load-sheet-close, Alan's own, kept on his computer) and the bench's phone photograph of the frozen Phase 0
sheet. The timings were taken by a test written for this and deleted after. Median ms, the mean of the two rounds:

| picture, path | open or prepare | decode | codes | markers | bulls | capture | holes | assign, figures | whole |
|---|---|---|---|---|---|---|---|---|---|
| 600 dpi sample, window | 231 | in open | 296 | 108 | 115 | | 588 | 17 | 1,378 |
| 600 dpi sample, phone | 249 | 31 | 196 | 33 | 31 | | 137 | 7 | 717 |
| Fold 7 picture-1, window | 37 | in open | 414 | 53 | 49 | | 117 | 15 | 743 |
| Fold 7 picture-1, phone | 58 | 35 | 412 | 51 | 48 | | 124 | 7 | 805 |
| Fold 7 load-sheet-close, window | 76 | in open | 351 | 208 | 94 | 116 | 199 | 2 | 1,113 |
| Fold 7 load-sheet-close, phone | 99 | 42 | 309 | 156 | 71 | 110 | 141 | 6 | 1,020 |
| Phase 0 photograph, window | 57 | in open | 555 | 91 | 45 | 60 | 152 | 0 | 1,046 |
| Phase 0 photograph, phone | 94 | 39 | 478 | 62 | 43 | 41 | 104 | 0 | 907 |

"Prepare" is the phone making its working copy (decoding, shrinking to the working size and writing it); on a phone that decode is
Android's, so only the rest of the phone's path is the phone's own code here. "Markers" is S2 and S3, "capture" the bent sheet's fit.

**Where the time goes, warm.** On a photograph, reading the sheet's codes is the largest stage, 310 to 555 ms of 740 to 1,110: the two QR
readers on each place a code may be, one place at a time, which question 106 left as it is (entry 462 section 0). Finding the holes is
next, 104 to 199 ms, then on the bent sheet its markers and the fit. On the 600 dpi scan finding the holes is the largest, 588 ms at full
size against 137 on the phone's working size, and opening it is 231 ms, nearly all the PNG decode. The figures after Accept are under 15 ms.

**Where the time goes, cold: the first picture after start.** `grouplab analyze` in a fresh process, five runs each, median, read the
Fold 7 picture-1 in 1,603 ms and the 600 dpi sample in 2,646. Warm, the same stages are far cheaper: finding the bulls 336 ms against
about 50, assigning 41 against 5, measuring the group 194 against 7, finding the holes 485 against about 120. That difference is .NET
compiling GroupLab's own code as it is first used, and running it unoptimized until it has been used enough, as entry 414 section 1.2
found for the first trajectory. The same command published precompiled (`dotnet publish -p:PublishReadyToRun=true`, into a scratch
folder) read the same two in 1,069 and 2,307 ms; turning tiered compilation off read them in 1,355 and 1,902, but entry 414 measured that
to make the solver three times slower for good. **Not changed, and why:** publishing precompiled is a change to how every desktop build
is packaged (the analysis library alone grows from 4.1 to 8.6 MB) and to the start-up the baseline gate holds, and the phone's own
equivalent (Android's AOT, off in its project) changes the download too, so it goes to planning as a question with these figures rather
than being taken here.

**Taken for the desktop builds, entry 471 (question 110 (a)).** `src/GroupLab.App/GroupLab.App.csproj` sets `PublishReadyToRun` on any
publish for a runtime, which is how every desktop build is made (the Windows installer, zip and Store package, both macOS builds and the
Linux tarball); the phones publish their own projects and are unchanged, Android's AOT left for later. **Checked against the corpus
first, 2026-10-23**, the command line published both ways for win-x64: `scoreboard --corpus` on the four local corpus folders and
`scoreboard --synthetic` are identical but for their `medianMilliseconds`, and `grouplab analyze` on the 600 dpi sample writes the same
marking, all 1,080 values. **Cold**, `grouplab analyze` on the Fold 7's picture-1 in a fresh process, five runs each alternated: 1,531
to 1,543 ms (median 1,534) before, 1,102 to 1,113 (median 1,109) precompiled, about a quarter sooner. **The cost**: the desktop app
published for win-x64 is 219.4 MB unpacked and 91.2 MB zipped before, 245.7 and 102.8 precompiled, about an eighth more to download.
The published downloads, which carry more than the app, grew alike from nightly 219 to 220, the first precompiled: the Windows zip 114.4
to 126.5 MB, the installer 87.1 to 96.3, Linux 97.6 to 109.4, macOS 81.4 to 91.9 (Apple silicon) and 101.3 to 113.1 (Intel). The
download page says it with the zip's own figures.

**Taken: a JPEG's two decodes side by side** (the next commit). A JPEG's grey cannot be made from its colour decode (entry 130), so it
is decoded twice; the two decodes are independent, so the grey is now decoded on another thread while the colour is decoded and reduced,
and the phone reads its working copy with one read of the file rather than two.
`ImageLoaderSameResultTests.AJpegDecodedSideBySideGivesTheSeparateLoadersImagesToTheBit` holds it: on the committed phone photograph and a
render written as a JPEG, at full size and at a working size, the grey and the brightest channel are the separate loaders' to the bit,
the editor's included. Before and after by turns, same load, median ms:

| | before | after |
|---|---|---|
| bench, load a phone photograph, three benches of five each | 57 to 58 | 33 to 43 |
| the window's open, the three photographs | 36 to 77 | 23 to 48 |
| the phone's decode of its working copy, all four pictures | 30 to 42 | 19 to 26 |
| bench, load a 600 dpi Letter scan (a PNG, decoded once already) | 352 to 357 | 350 to 364 |

The whole reading moves by those 10 to 30 ms, which is inside the noise of the rest of it here. **Nothing moved:**
`scoreboard --corpus` on the four local corpus folders, `scoreboard --synthetic` and `corpus counts`, committed and local, are line for
line the same before and after but for their time columns; `grouplab analyze` on the 600 dpi sample, Fold 7 picture-1 and the Phase 0
photograph prints the same but for its times; and the four pictures' holes, on both paths, are the same to the last digit. Nothing reads
QR codes on several threads.

## Entry 461 section 2.2, 2026-10-21: a phone photograph's codes, measured, and nothing exact left to take

**Measured** with timers put into `OpenCvSharpBackend.Read`, `LiveSheet.CodePlaces` and `SheetIdentification.Identify` for this
measurement and taken out after: the bench's phone photograph (`scans/phase0/20260913_130543.jpg`, the frozen Phase 0 sheet), `grouplab
analyze`, Release, this desktop, three fresh runs. Reading its codes square on took 662 to 861 ms for 8 places, 2 holding a code:

| step | ms |
|---|---|
| finding the markers in the whole photograph (`PhotographMarkers`, 33 found) | 68 to 92 |
| the sheets sharing those markers (9 of 68) and where each prints its codes | about 35, 16 of it the first sheet's layout |
| cutting out the 8 places square on (`WarpPerspective`) | 4 to 8 each, about 40 |
| WeChat's reader on each of the 6 places with no code | 44 to 68 each |
| the second reader's detect and decode on those 6 | 5 to 35 each |
| the 2 places with a code (WeChat 7 to 9, the decode 6 to 15) | 13 to 24 each |

**Why nothing was changed.** About 450 ms is the two readers failing in full on the six empty places, which are where the other sheets
sharing the frozen sheet's markers print their codes. A failing read is the reader's fixed sequence (two scales and four binarizers in
WeChat), so it cannot be cut short and give the same answer on every picture; reading fewer places changes how many codes a picture is
said to have read, which entry 415 already called a decision, not a speed-up. The marker search is OpenCV's with the sizes the picture
needs, and its result is not the measurement's (that searches again sized from the sheet's own markers). Making the readers once and
keeping them was measured in entry 415 and gained nothing. So the choice goes to planning as question 106, and the bench baseline is
unchanged. The current sheets' photographs read in 167 to 283 ms (entry 415); this photograph is slow because of the sheet it shows.
Nothing reads QR codes on several threads.

**Answered 2026-10-21 (entry 462 section 0): (b), leave it.** Every place is still read, so a picture showing two sheets is still
caught. Phase 9 has no next step queued.

## Phase 9, 2026-10-20: the residual thresholded before it is opened, finding the holes on a 600 dpi scan about a fifth sooner

**Measured first** (`grouplab bench --runs 5`, Release, this desktop): the slowest single step left in reading was finding the holes on the
600 dpi scan, then reading a phone photograph's codes. Timers put into `RenderDifferenceHoleDetector.Detect` for this measurement and taken
out after gave, warm, on the 600 dpi scan: the alignment about 150 to 200 ms (its phase correlations, which entry 433 showed cannot be made
cheaper and keep every shift), drawing the sheet about 90, **the open of the grey residual 69 and the threshold after it 16**, the marks
about 50, the warp about 40, **setting everything beyond the sheet to paper 37, on one thread**, and the residual about 40, 8 of it
zeroing beyond the sheet on one thread.

**The change, and why it is the same answer.** The residual was opened with a disc and then thresholded. For a flat element the two can
be taken in either order: after the erosion a pixel is at or above the threshold exactly where every point of the disc around it was at
or above it before, and after the dilation exactly where some point was, so thresholding first and opening the 0 and 1 image gives every
pixel the old order gave. A 0 and 1 image is opened by `BinaryMorphology.Open`, the same row-run method entry 392 made for the close,
which the imaging backend now takes for an open as well as a close of any 0 and 1 image. Setting the area beyond the sheet to paper now
counts and fills a row at a time on every core, and the residual is zeroed beyond the sheet and thresholded inside its own pass.
`BinaryMorphologyTests.ThresholdingThenOpeningIsOpeningThenThresholdingToTheByte` holds both halves on eight grey pictures with discs on
and past the edges and rows and columns set from side to side: OpenCV's grey open then the threshold against the threshold then the
managed open, and the managed open against OpenCV's own open of the same 0 and 1 image, every pixel.

| | before | after |
|---|---|---|
| bench, a 600 dpi scan (no holes): S5-S8.holes, median of three benches of five, alternated | 492 ms | 378 ms |
| bench, a 600 dpi scan, stage by stage | 1,038 ms | 918 ms |
| bench, a phone photograph: S5-S8.holes | 143 ms | 127 ms |
| bench, one sheet from file to figures | 325 ms | 323 ms |
| bench, a batch of ten sheets | 2,741 ms | 2,690 ms |
| `grouplab analyze` on the 600 dpi sample with 25 holes, a fresh process each, median of five, alternated | 1,134 ms | 1,024 ms |

The generated sheet's figures moved both ways between benches (184 to 270 ms before, 196 to 288 after) while a game was running on the
machine, and are left out. **Nothing moved:** `scoreboard --corpus` on the four local corpus folders, `scoreboard --synthetic`,
`scoreboard --any-target` (whose binary opens now take the managed path too), and `corpus counts`, committed and local, are line for line
the same before and after but for their time columns, and `grouplab analyze` on the 25 hole sample prints the same. The identify sweep
was not run: nothing it calls changed. Nothing reads QR codes on several threads.

## Entry 447 section 4.3: a mark's rows found by halving, finding the holes about a sixth sooner on photographs

**Measured first** (`grouplab bench --runs 5`, Release, this desktop): the slowest single steps left in reading were finding the holes
on the 600 dpi scan (483 ms) and reading a phone photograph's codes (448 ms). In the codes, the 445 ms are 70 ms finding eight places
and about 375 ms reading them: a place with a code reads in about 12 ms, one without in 50 to 70, because the second detector runs only
when the first finds nothing. Stopping once every code of the sheet is read was tried and taken back: the bench's photograph is a
frozen sheet printing four codes of which two are in the picture, and the identify sweep's 148 s did not move. Working a mark's
moments as whole numbers with a table for its ink was tried and taken back too: timed beside the old moments on the same marks, the
two took the same time. What the timing beside them did show is where a mark's moments go: on load-sheet-close, 470 of its 1,006 ms.

**The cause, and the change.** The moments, the split and every other walk over a mark visit its pixels row by row inside its convex
hull, and each row's two ends were found by testing pixels from each end of the mark's box against the hull, every test costing one step
per hull corner: on a large mark with a long hull, millions of tests. A pixel is inside where no edge of the hull puts it on the other
side, and each edge's test as computed changes side at most once along a row, so a row's inside pixels are one run; from one pixel found
inside where the hull's edges cross the row, `RowInside` now finds the run's two ends by halving. A row where that pixel is not inside is
walked as before (`RowInsideWalked`). On every row of every mark in the 19 local corpus pictures, and on 1,500 random hulls with flat
edges and whole-pixel corners (`RowInsideTests`), the ends are the walk's.

| | before | after |
|---|---|---|
| finding the holes, 15 local corpus photographs, median of three each, summed | 13,260 ms | 11,044 ms |
| the same, median picture | 655 ms | 565 ms |
| the same, load-sheet-close (its moments 470 to 15 ms) | 1,055 ms | 702 ms |
| bench, a phone photograph: S5-S8.holes | 172 ms | 140 ms |
| bench, the generated sheet: S5-S8.holes | 222 ms | 189 ms |
| bench, a 600 dpi scan (no holes): S5-S8.holes | 481 ms | 477 ms |

**Nothing moved:** the four local corpus scoreboards, `scoreboard --synthetic`, `corpus counts` and `identify sweep` are line for line
the same before and after but for their time columns. Nothing reads QR codes on several threads.

## Entry 433: finding the holes, measured again, and a cheaper close

**Measured first, from one Release build** (timers put into `RenderDifferenceHoleDetector.Detect` for this measurement and taken out
after), on the 16 corpus photographs the four local scoreboards read and on the 600 dpi sample with 25 shots, warm, median ms:

| stage | photographs (fastest, median, slowest) | 600 dpi scan |
|---|---|---|
| drawing the sheet and the expected picture | 24, 94, 370 | 221 |
| the paper, the sheet's edge and the inks | 16, 46, 353 | 86 |
| the alignment, all cells (phase correlation inside it: 244 ms of work on a photograph, 837 on the scan, spread over threads) | 16, 52, 134 | 159 |
| the residual, the open and the threshold | 18, 32, 100 | 145 |
| the close | 3, 44, 437 | 202 |
| the marks' outlines | 15, 24, 70 | 78 |
| the marks one by one (moments 72 and 127 of it; the moved print check 4 and 90) | 5, 132, 608 | 344 |
| all of finding the holes | 125, 498, 1726 | 1238 |

The note under entry 352 named the close and the phase correlations; the marks one by one are now the largest step, and the close second.

**The close, made cheaper without moving anything.** An erosion keeps a pixel only where it was set, since the element's middle row
reaches the pixel itself, so each row is now worked only from its first set pixel to its last; a dilation sets nothing further than a
row's half width beyond another row's set pixels, so each row in reach is combined only over that stretch (`BinaryMorphology.Pass`).
Every pixel is the answer the whole row gave before: `BinaryMorphologyTests` compares it with OpenCV's own close on ten pictures and six
more with marks inside a wide picture, and a stretch cut too short fails 16 of the 18. On the 600 dpi sample the close went from 202 ms
to 102 and finding the holes from about 1238 to 1133; on a photograph, whose residual has set pixels across most rows, the median close
went from 44 to 42 and the slowest from 437 to 322. `grouplab bench --runs 5` hardly moves (its 600 dpi scan has no holes, so its close
was already cheap: 474 to 472 ms; the generated sheet 193 to 179; the phone photograph 173 to 169). **Nothing moved:** the four corpus
scoreboards, the synthetic one, `corpus counts` (committed and local) and the identify sweep are identical before and after but for their
time columns. **The baseline gate passed** (finding the holes 179 ms on the generated sheet against 294, 472 on the 600 dpi scan against 693).

**The phase correlations, not changed, and why.** OpenCV's `phaseCorrelate` already pads each cell to its best transform size, and the
cells already run at once; what is left is the transforms themselves, about 33 ms of work a cell at 600 dpi. A smaller or differently
sized transform gives different shifts, so it cannot be made cheaper and keep every result. Nothing here reads QR codes on several threads.

**Next, if planning wants it:** the moments of each mark, 72 ms on a typical photograph and up to 590 on one with a large mark, are a
plain sum over each mark's pixels, the order of whose additions fixes the last digit.

## Entry 415 section 3: reading a photograph's codes, still on one thread

**Where the time goes.** `SheetIdentification.Identify` on the 600 dpi sample, five Fold 7 pictures of the 2026-09-27 and 28 sittings and
six camera stills (Alan's, on his computer), median of three runs after one thrown away, this desktop: finding where each code should be
and cutting it out square on (`LiveSheet.CodeViews`) is 40 to 120 ms; the rest is decoding the cut-outs, 8 to 10 of them on a Letter
sheet, each through OpenCV's WeChat locator and decoder and then, every time, its multi-code detector and decoder as well.

**Kept: a cut-out stops at its first code.** The square-on reading uses only the first code a cut-out gives, and the multi-code pass only
ever added codes after it, so the reader now stops once the first detector has one (`IImagingBackend.ReadFirstInCutOut`); where the first
finds none both run as before. The code is the same either way.

| picture | reading the codes before | after |
|---|---|---|
| the 600 dpi sample | 252 ms | 230 ms |
| five Fold 7 pictures | 184 to 383 ms | 167 to 283 ms |
| six camera stills | 79 to 113 ms | 64 to 86 ms |
| the one whose codes read only enlarged | 7285 ms | 7287 ms (its cut-outs read nothing square on, so nothing changes) |

The identify sweep's scans read 10 to 15 percent sooner (293 to 256 ms on scan 1). **Nothing moved:** `scoreboard --corpus` on the four
local corpus folders, `scoreboard --synthetic`, `corpus counts` and `identify sweep` are line for line the same before and after, the time
column aside; every picture names the same sheet, tile and number of codes. Still one thread: nothing here reads two codes at once.

**The baseline gate passed** (`grouplab bench --runs 3 --gate docs/performance-baseline.json`): identifying a 600 dpi scan from its codes
120 ms against the baseline's 171; the bench's phone photograph's identify stage 462 against 463, its codes not read square on.

**Measured and taken back:** making the two detectors once on each thread and keeping them, where each read makes its own, gained nothing
(within 2 percent either way), so making them is cheap and the change was not kept. **Left, and why:** the decoding itself is what is left,
and the only way to do less of it is to read fewer codes, which changes how many codes a picture is said to have read; that is a
decision, not a speed-up. **Section 3.2, finding the holes, not done this round:** its binary closing is already managed code (entry 392),
what is left is inside OpenCV, and entry 416, a feature Alan chose, was taken first under the same budget.

## Entry 414 section 1.1: a scan decoded once

**Measured first.** A 600 dpi scan was still decoded twice: grey, then in colour for its brightest channel (`Load` then
`LoadMaxChannel` on the command line, a grey and a colour decode in the window's `LoadForEditor`). Each decode of the 600 dpi sample is
about 170 ms of the 645 the load took, warm, on this desktop. OpenCV's own BGR to grey conversion does not give the grey decode (entry 130
found it a level off at about eight percent of pixels), because a PNG's grey decode is libpng's conversion, not OpenCV's.

**What changed.** libpng's conversion, with no gamma in the file, is red, green and blue weighted 9797, 19234 and 3737 parts of 32768 and
truncated, a pixel whose three channels are equal left as it is. Made from the colour decode that way (`ImageLoader.GreyLikeLibpng`), it is
the grey decode at every pixel of the 600 dpi sample, two of Alan's 600 dpi scans, a camera PNG, the screen renders, and palette, alpha
and grey PNGs; OpenCV's conversion and two rounded variants were 8 to 60 percent of pixels off. A gAMA or sRGB chunk turns on libpng's
gamma correction and moved 103,817 of 921,600 pixels, so a PNG naming its gamma, colour space or profile, a 16 bit PNG, a JPEG and an
image brought down to a working size are decoded twice as before (`OneDecodeServes`). `LoadGreyAndMax` serves the command line's
analysis, the fingerprint and scale marker readers and the bench; the window's open uses the same grey.
`ImageLoaderSameResultTests.OneDecodeGivesTheSeparateLoadersImagesToTheBit` holds it, the gamma file included.

**Nothing moved.** `scoreboard --corpus` on all four local corpus folders, `scoreboard --synthetic`, `corpus counts` and `identify sweep`
are line for line the same before and after, time columns aside.

**Before and after,** `grouplab bench --runs 5`, median ms, this desktop: loading a 600 dpi Letter scan 645 to 337; the 600 dpi scan,
stage by stage, 1348 to 1034; one sheet from file to figures 338 to 302; a phone photograph, a JPEG, unchanged (48). In the window,
`Phase9BaselineTests`, opening a 600 dpi scan 1020 to 823 (the baseline says 965). The three baseline gates passed.

## Entry 414 section 1.2: the first trajectory

**What it is.** Nothing in the solver is built on first use: there is no table or cache to build. It is .NET's tiered compilation. In a
fresh process the first three trajectories to 1000 yards took 113, 110 and 70 ms and the fourth 6, then 4.3 for every one after: the
solver's loops run as quickly compiled code until they have been used enough to be compiled properly, from how they were used. With
tiered compilation turned off every flight is 14 ms, three times slower for good, so that is not the answer.

**What changed.** Once the window is up (the desktop's `Opened`, the phone's start), `SolverUse.WarmInBackground` flies eight dope tables
on one thread of the lowest priority, once per run. A dope table half a second after start then takes 6.4 ms rather than 114, and the
first three about 15 rather than 300; the Ballistics screen draws more than one. It costs nothing a person waits for: start-up to a
usable window was 1112 ms against the baseline's 1081, inside the gate, and the work starts after the window exists. The arithmetic is
the same whichever way the code was compiled, so no figure changes (`SolverWarmUpTests`).

## Entry 414 section 1.3: the CEP table

**Measured again: 0.4 ms**, not 125. Entry 170 (2026-09-24) found the cost: `GroupStatistics.HoytCdf` doubled its rule until two sums
agreed to 1e-16, below a double's rounding, and ran to a million points; at 1e-14 the CEPs take about 2 ms with every shown digit the
same. The 125 ms in the list below was measured on 2026-09-20, before that; the record since 2026-10-01 has said 0.4. Nothing to change.

## Entry 410 section 3: finding the holes, the marks' own sums

**Measured first, warm, in one process** (`analyze-folder`, the step timings taken inside `RenderDifferenceHoleDetector.Detect` for this
measurement and removed after): the closing of the threshold mask was 3 to 14 ms and the alignment's phase correlations 22 to 130, not the
largest steps the note above names; that note was written before entry 392 moved the closing into managed code. The largest step was the
loop over the candidate marks: 85 to 109 ms on a Fold 7 picture and 550 to 760 ms on the 600 dpi sample, nearly all of it each mark's
moments (about 200 ms there for 34 marks) and the two-centre split (about 280 ms).

**What changed, and why nothing can move.** Both tested every pixel of a mark's box against its hull, a sign check against each edge.
A hull is convex, so on any row the pixels it accepts are one run; the run's two ends are now found from the two sides of the row and the
pixels between are summed in the same order, so the sums are the same additions. The split's squared distances are products rather than
`Math.Pow`, over flat arrays: a product is the correctly rounded square on every platform.

**Nothing moved.** The old and the new code analysed the same fifteen pictures (the 600 dpi sample, the nine corpus pictures and five of
Alan's six range scans of 2026-09-20): 346 holes, the same labels, and every centre the same to six decimals of an inch.

**Before and after,** `grouplab bench --runs 5`, median ms, this desktop: the generated sheet, finding the holes, 261 to 168, and the whole
sheet 381 to 289; a phone photograph, finding the holes, 199 to 181; the 600 dpi scan, which has no holes, 491 to 494. Warm, the
candidate loop on the 600 dpi sample went from about 560 ms to 100, and on a Fold 7 picture from about 90 to 30. The baseline gate passed.

**Put back after nightly 185, and taken back again in entry 414:** reading the codes all at once (entry 400). It went back once the macOS
Mobile suite had passed without it, under a test that read two pictures together ten times inside a time limit. The Phase 0 gate
record's identify sweep on Linux then crashed in native code three times in twelve runs while the codes were read at once (runs
38041674253, 38148249192 and 38246210673: two segmentation faults and "malloc(): unsorted double linked list corrupted"), and never in
the 28 runs while they were read one at a time. OpenCV's QR detectors on several threads at once corrupt memory on Linux, which Android
is, so the codes are read one at a time on every platform, and the test that read two pictures at once went with it.

## Entry 400: the phone's reading of a photograph, about a tenth sooner, part taken back

Planning named it: the phone's whole reading of a camera photograph, from the picture to its result (`PhoneAnalysis.Run`). Measured headless
on this desktop, Release, nothing else running, as entry 342 did: the 600 dpi sample and the nine Fold 7 pictures of the 2026-09-28 and 29
sittings, each stage as the analysis logs it, medians of three rounds before and five after. Entry 399 had just sent these untagged
pictures through the lens fit, which added a new cost on the bent ones: registering them, 95 to 230 ms, nearly all of it the bend's fits
with each marker left out in turn.

**The slowest stage was reading the codes**, 190 to 420 ms a picture: about 90 to find where each code should be and cut it out square on,
then about 300 to read the ten cut-outs one after another, 20 to 60 ms each, six of them at places where another sheet sharing the layout
would put a code. On the one picture whose codes read only enlarged, 7.6 of its 8.0 s.

**What changed, and why no figure can move.** Each code's cut-out is read by detectors of its own, so the ten are read at once and then
taken in their order exactly as before; the cut-outs enlarged on a hard picture likewise. Finding the code places looked for the markers
twice in the same picture and now looks once. The bend's fits with each marker left out are each their own, so they run at once and are
summed in the markers' order, which gives the same result to the last bit.

| picture | before (entry 399's code) | after |
|---|---|---|
| the 600 dpi sample | 765 ms | 661 ms |
| eight ordinary Fold 7 pictures | 689 to 1056 ms, mean 893 | 508 to 684 ms, mean 613 |
| the one whose codes read only enlarged | 8016 ms | 4562 ms |

Over the nine Fold 7 pictures the reading takes 38 percent less in all, and 31 percent less for an ordinary one. Reading the codes is now
85 to 144 ms on an ordinary picture. **Nothing moved:** `compare-photos` on ten photographs, `scoreboard --corpus`, `scoreboard
--synthetic` and `identify sweep` are the same line for line before and after but for their time columns.

**On the bench:** a new figure, "a phone photograph, stage by stage" (the Phase 0 phone photograph, its codes then the whole analysis),
683 ms; "identify the sheet from its codes" moved from 209.5 to 109.6 ms. The emulator's record reads the 600 dpi scan, not a camera
photograph, so it has no before and after for this. What is left on a photograph: finding the holes, 132 to 282 ms; the phone's decoding
and shrinking of the picture, 46 to 126 ms; reading the codes; finding the markers again for the measurement, about 45 ms.

**Taken back the same day, in part.** The build of entry 401 ran every suite clean on Windows and Linux, but on macOS the Mobile suite,
six minutes until then, ran for an hour until the job's limit ended it, with no test named. Reading the codes at once is the change that
puts OpenCV's QR detectors on several threads together, which nothing else in GroupLab does, so the codes are read one at a time again
while the cause is found; the bend's fits at once (plain arithmetic, like the bull locator's since entry 352) and the markers found once
stay. Measured again, five rounds: an ordinary Fold 7 picture 796 ms on average (was 893 before entry 400, 613 with the codes read at
once), the hard picture 7965 ms; the bench's "a phone photograph, stage by stage" 950 ms and "identify the sheet from its codes" 170.8
ms. CI now names a test that runs fifteen minutes (`--blame-hang-timeout`). If the next macOS run passes, the reading at once goes back
behind a test that runs it on every platform; if it hangs again, the test it names says what did it.

## Entry 392 section 2: the first optimization, hole finding on a 600 dpi scan

Planning named it: the hole stage, 1769 ms of the 2604 a 600 dpi scan took. The close of the binary mask by a disc 67 px across was about
1700 ms of it, because OpenCV takes the maximum over every point of the disc at every pixel. `BinaryMorphology.Close` gives the same close
from each row's distance to the nearest set or unset pixel and the element's own row half widths, read from OpenCV, in 17 ms; every
result is identical, pixel for pixel on 133 real closes and in every corpus output (docs/PHASE1-RESULTS.md, entry 392). The hole stage is
now 693 ms and the scan 1671. What is left in it: the alignment, about 220 ms, the open, about 100, the rasterising, about 110. The four
figures above moved; the rest keep their 2026-10-08 values, because the machine ran under another program's load that night.

## The method

- **Measure first, always.** No change is made because something looks slow.
- **The record is committed**, so a change's effect is a difference between two committed tables rather than an opinion.
- **CI reports and does not gate.** Runner speed varies between runs and between machines, so the committed record is measured on Alan's own desktop and any CI figure is for information, exactly as the raw gate records are today.
- **The Phase 0 gate record is the safety rail.** Every gate table must stay identical through every optimisation. A faster routine that moves the last digit of a measurement is a defect, not an improvement, and the record catches it on the same push. An optimisation that does change a figure has to be argued as a correction, with its reasoning written down, the way entry 101's convergence fix was.
- **Profile before choosing.** Name where the time actually goes, per stage, before touching anything: this project has already been surprised by a ten-iteration limit inside a native library.
- **Cheap wins first:** work done twice, images copied that could be shared, work done at 600 dpi that a smaller image would settle, and anything computed for a screen nobody opened.

## How the record is made

Both tables are regenerated by a command, never by hand.

```
grouplab bench --runs 5 --record docs/PERFORMANCE.md
```

`grouplab bench` takes no file from anybody. Every case runs against material committed in this repository or generated by GroupLab from its own sheet: a rendered sheet, a 25 shot sample it shoots at with a seeded generator, Alan's own committed scans and photograph, and a sessions database it fills itself. It runs on a bare checkout, on CI, and on a machine that has never analysed a target. Each case runs once to warm up, then five times; the figure is the median and the brackets are the fastest and slowest run.

The interface table is measured by the same benchmark driven headlessly, because a window needs a windowing platform that the command line build does not carry:

```
GROUPLAB_BENCH_TO_DOCS=1 dotnet test tests/GroupLab.App.Tests --filter ControlBenchTests
```

**Neither list is maintained by hand.** `BenchCoverageTests` enumerates everything in GroupLab that does work and fails when one has no bench case, and `ControlBenchTests` walks the visual tree of every screen and fails when a control a person can click is neither measured nor excluded by name. What is excluded is named in the tables with its reason, because exclusion by silence is how a benchmark rots.

## What was found while measuring, and not changed

Entry 117 optimises nothing: each of these is a candidate with its measurement beside it, for the phase to take up.

- **Hole detection is the analysis.** On the generated 300 dpi sheet, S5-S8 is 622 ms of an 824 ms analysis; on Alan's 600 dpi scan it is 2103 ms of 3649 ms. Nothing else in the pipeline is close.
- **Finding the bulls costs four times what registering the page does, and grows faster than the image.** P0 is 158 ms at 300 dpi and 818 ms at 600 dpi, against 42 ms and 79 ms for the markers. The image grows fourfold between those resolutions and this stage grows fivefold.
- **Identifying the sheet from its codes is 530 ms** on a 2550 by 3300 image, which is more than ten times the marker stage that follows it and reads the same page. Its own spread is wide, 239 ms to 539 ms, which says the cost depends on where in the library the answer is found. Entry 115 section 5 saw the same thing at 600 dpi, where identification was 9.7 to 13.7 s of a 17.7 to 22.8 s analysis.
- **The CEP table was 125 ms** (0.4 since entry 170; entry 414 section 1.3) for two figures, which is twice the whole analysis of a marking that contains it and the only statistic anywhere near the cost of an image. It is a numerical integration.
- **A 600 dpi image was decoded twice** (a PNG once since entry 414 section 1.1). Loading is 634 ms, and the pipeline reads the same file again for its strongest channel: one decode could give both.
- **Saving a session is 65 ms**, almost all of it writing the marking as JSON rather than the database write.
- **The first trajectory costs about a hundred milliseconds and the next costs four** (tiered compilation, warmed in the background since entry 414 section 1.2), so something in the solver is built on first use. A person waiting for a dope table pays it once, on the screen where they are already waiting.
- **A batch of ten sheets is ten separate analyses**, 8.7 s for ten copies of a sheet that takes 958 ms alone. Nothing is shared between them, not even the definition's derived layout.

## The baseline of entry 331, 2026-10-01

Planning asked for a baseline and nothing optimised: the bench record below was measured again today, and three things it does not cover
were measured beside it, on the same desktop (TACIT-BLUE, 16 processors, Release build, commit a21be7c1).

- **Start-up to a usable window:** 1.9 s median over five launches of the desktop application (1.6 to 2.2 s), timed from starting the
  process to its main window existing, with Alan's own settings and records.
- **Memory once idle:** about 180 MB working set four seconds after the window appears (179 to 182 MB), the same in private bytes.
- **The phone's own pipeline on this desktop's processor** (`PhoneAnalysis.Run`, what a phone runs after the picture is taken, measured
  headless): the 600 dpi sample scan 2.7 s median (2.4 to 3.0 s), a Fold 7 photograph from the 2026-09-29 sitting 2.5 s (2.4 to 2.8 s),
  peak 450 MB. A phone is several times slower than this desktop; the time on a phone itself waits for a device (request 50's sitting,
  or Firebase Test Lab, request 62).

**Slowest, in a person's terms:** a batch of ten sheets, 11.8 s; one 600 dpi scan measured stage by stage, 4.5 s, most of it hole
detection, as in the first record; start-up, 1.9 s; one sheet from file to figures, 1.1 s.

**Slower than 2026-09-20, not yet explained:** every image case is 20 to 35 percent slower than the first record (one sheet 0.96 to
1.15 s, ten sheets 8.7 to 11.8 s, a 600 dpi scan's measurement 3.6 to 4.5 s). Work was added since (the lens refit, the second marker
pass for a sheet far away, the printed-shape test), and this machine's load during the run was not controlled; a run on an idle machine
would tell the two apart, and is the first thing the Performance phase should do.

**Entry 342: most of it was the machine, not the code.** The 2026-09-20 code (commit a506d666) and today's (663a29c6), both Release,
were benched by turns on the same desktop, three rounds of three runs, so whatever else the machine was doing fell on both alike. Loading
a 600 dpi scan took 669, 664 and 695 ms on the old code against 662, 653 and 673 on the new; a 600 dpi scan measured stage by stage 4109,
4153 and 3735 ms against 4081, 3973 and 4828. The whole path from a file to the figures is the one place the new code looks slower: one
sheet 987 and 1002 ms against 1053 and 1349, ten sheets 9198 and 9016 against 9987 and 12348, about 7 percent in the quieter round. The
rounds themselves differed by up to 25 percent, because a second worker was building and testing on the machine, so a difference of 7
percent cannot be bisected across nightlies here; the end to end case on an idle machine is still the measurement that would settle it,
and the work added since (the lens refit, the second marker pass, the printed-shape test) is the expected cost if it holds.

## The phone's pipeline, stage by stage, entry 342

`PhoneAnalysis.Run` headless on this desktop (Release, the machine quiet), on the 600 dpi sample and the nine Fold 7 pictures of the
2026-09-28 and 29 sittings (Alan's own, kept on his computer). Each stage's time is what the analysis logs as it goes (`read.stage`).

**Where the time went before.** On the sample, of about 1.6 s: hole detection 0.62 s, reading the sheet's codes 0.49 s, finding the bulls
0.22 s, making the working copy 0.20 s, the rest under 0.03 s each. On the eight ordinary Fold 7 pictures, of 1.3 to 2.0 s: reading the
codes 0.60 to 0.95 s, the largest stage on every one, then holes 0.3 s and bulls 0.15 s. One picture of the nine (20260928-181549) took
13 s, 12.4 of it reading codes: none read square on, so the whole picture was read at full, half and quarter size (3.7 s, finding none, as
the corner search entry 195 needs on a scan) and then each code cut out and enlarged (7.7 s), where all four read.

**What was slow inside reading the codes.** Each code is first cut out square on where the markers say it is, ten places on a sheet, and
read. A cut-out that did not read went on to the search of a whole sheet's corners that the reader falls back on: thirds, quarters and
eighths of the cut-out, eight more reads of pieces that cannot hold a whole code. About 100 ms a failed cut-out, against 30 to 70 ms for
one that read. The cut-outs are now read as themselves only (`IImagingBackend.ReadCutOut`); a whole picture keeps the corner search.

**After,** the old and new reading measured by turns in one process on the same ten pictures, three rounds each:

| picture | reading the codes before | after |
|---|---|---|
| the 600 dpi sample | 462 ms | 208 ms |
| eight ordinary Fold 7 pictures | 467 to 949 ms | 191 to 415 ms |
| the one whose codes read only enlarged | 12.5 s | 8.5 s |

The whole analysis is now 1.27 s on the sample (1.26 to 1.40) and 1.10 s on a Fold 7 picture (1.10 to 1.11). **Nothing moved:** every
picture names the same sheet, tile and number of codes, and the Phase 0 spikes' tables (sheets, photos, markers, refinement, threshold,
scale, field, detectors), the identify sweep, both scoreboards and the corpus counts are identical before and after but for their time
columns (the identify sweep's d-sheet scans read in 300 and 380 ms where they took 553 and 648).

**What is left, and why it was not changed here.** Hole detection (0.3 to 0.8 s) and the bull locator (0.15 to 0.3 s) are now the largest
stages, and both decide figures, so a change there needs its own measurement against every gate. The slow picture's 3.7 s of whole-picture
reading before its cut-outs could be skipped when the markers already placed the codes, but that changes which resolution a sheet is
said to be read at in the identify sweep, so it is a decision rather than a speed-up.

## GroupLab Dev on an idle phone, entry 343

**Not measured on a device.** What is held instead: GroupLab Dev's only background work is the update check, about every six hours,
which WorkManager runs only on an unmetered network, with the battery not low and the storage not low; a download happens only when a
newer build exists. Leaving the screen lets go of the camera, its torch and the level's sensor, and that sensor is the only one, with no
location, wake lock, alarm or foreground service anywhere in the Android project; a test in the Core suite reads the source for all of it,
since no emulator runs in CI. At request 50's sitting, `adb shell dumpsys batterystats` for GroupLab Dev after an idle hour goes here.

## Entry 352: the 7 percent settled, and the next round

**The 7 percent was the machine.** With nothing else running, the 2026-09-20 code (a506d666) and the code of entry 352 (d677caab), both
Release, were benched by turns, four rounds of five runs each (`grouplab bench --area "end to end"`). A batch of ten sheets took 8645 to
8685 ms on the old code and 8377 to 8420 on the new; one sheet from file to figures 966 to 971 against 938 to 949. The rounds agreed within
half a percent, so the new code is about 3 percent faster than the old, not 7 slower: entry 342's difference came from the second worker
building beside it.

**Where the time went.** On the desktop's whole path, one generated sheet from file to figures (about 940 ms): finding the holes 614 ms,
finding the bulls 154, reading the markers 44, the rest decoding and the small stages. Inside finding the holes, timed step by step: 315 ms
was the two-centre split that every mark large enough to be two holes is given, so that a person told "this may be two shots" can take both;
136 ms the alignment of each bull's cell by phase correlation; 84 ms the closing of the threshold mask; drawing and placing the expected
artwork about 50 ms. On the phone's path (`PhoneAnalysis.Run` headless on this desktop, the same ten pictures as entry 342) the holes and
the bulls were again the largest stages after reading the codes.

**What changed, and why no figure can move.**

- **The split** found the same pixels twenty times over, testing each against the mark's hull every time. The pixels that take part are
  now found once, in the order they were always visited, and the twenty rounds run over them; a round that leaves both centres exactly
  where they were ends the loop, since every later round would repeat it. The same additions in the same order give the same centres to
  the last bit.
- **The alignment** measures each bull's cell from images nothing writes to, so the cells are measured at once and gathered in their
  order, which is all that reads them.
- **The bulls** are located the same way: each from the image and the mapping alone, at once, and what the stage records is then written
  bull by bull in the order it always was, so the trace is unchanged too.

**Nothing moved.** The Phase 0 spikes' tables (sheets, photos, markers, refinement, threshold, scale, field, detectors) match
`scans/phase0/measurements/tables` and the run before the change, the synthetic and any-target scoreboards and the local corpus's counts
are the same line for line, all but their time columns, and every picture below finds the same number of holes.

**Before and after on the desktop,** the same machine idle, five runs each, median in ms:

| case | before | after |
|---|---|---|
| a batch of ten sheets | 8279 | 3897 |
| a 600 dpi scan, stage by stage | 3623 | 2550 |
| one sheet from file to figures | 924 | 486 |
| the generated sheet, stage by stage | 838 | 407 |

**Before and after on the phone's path,** median of three runs after one thrown away, in ms:

| picture | whole reading | finding the bulls | finding the holes | reading the codes |
|---|---|---|---|---|
| the 600 dpi sample | 1485 to 1185 | 206 to 48 | 777 to 540 | 210 to 211 |
| eight ordinary Fold 7 pictures | 880 to 1230, now 695 to 871 | 146 to 257, now 21 to 42 | 256 to 492, now 180 to 283 | 190 to 395, unchanged |
| the one whose codes read only enlarged | 7832 to 7563 | 145 to 21 | 305 to 266 | 7163 to 7061 |

**What is now slowest, and left.** On a photograph, reading the sheet's codes is again the largest stage (190 to 395 ms), and on the one
picture read only enlarged it is 7 s of 7.6; skipping its whole-picture reads is the decision entry 342 named, not a speed-up. Finding the
holes is next (180 to 540 ms), most of it now the closing of the threshold mask and the alignment's phase correlations, both inside
OpenCV. On the desktop, decoding a 600 dpi PNG (630 ms) is the largest single step left in reading a scan; entry 414 section 1.1 decodes it once.

## The record

Measured 2026-10-08 on TACIT-BLUE, 16 processors, Microsoft Windows NT 10.0.26300.0, Release build, commit ca0075c7, 5 timed runs of each case after one thrown away.

Every figure is milliseconds: the median, and in brackets the fastest and slowest run. The Performance phase measures every change against this record, and its gate will be written from it.

### The slowest first, which is the work queue

| ms, median (low to high) | Case |
|---|---|
| 4149.8 (4129.1 to 4307.7) | end to end: a batch of ten sheets |
| 2604.2 (2594.7 to 2615.3) | measurement: a 600 dpi scan, stage by stage |
| 633.6 (632.8 to 641.1) | images: load a 600 dpi Letter scan |
| 529.6 (494.4 to 536.1) | end to end: one sheet from file to figures |
| 461.8 (420.1 to 599.8) | measurement: the generated sheet, stage by stage |
| 295.7 (278.3 to 301.4) | measurement: find holes on a target GroupLab did not print |
| 209.5 (206.4 to 226.2) | measurement: identify the sheet from its codes |
| 134.0 (133.4 to 134.3) | images: load the same sheet at 300 dpi |
| 98.1 (91.3 to 102.0) | documents: user-guide PDF |
| 88.6 (85.9 to 97.6) | rendering: the icon set |

### definitions

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| read a sheet definition | 0.3 (0.3 to 0.4) | Reading GL-CF25-LTR.gltd.json from disk into the model. 0 diagnostics. |
| validate a sheet definition | 0.5 (0.5 to 0.5) | Every conformance check the validator makes, on one sheet. 0 diagnostics. |
| derive the layout | 0.1 (0.1 to 0.1) | The bull lattice, the marker positions and ids, the code corners and the data block cells. 38 markers, 4 code corners, no data block, 15 grid lines, layout recognised. |
| encode and decode the code payload | 0.5 (0.4 to 0.6) | The sheet to a GLTD-B body and frame, and back again. 70 byte frame, decoded back. |

### rendering

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| sheet to PDF | 2.5 (2.3 to 9.8) | Building the sheet's pages and writing them as a PDF, which is what Save PDF does. 1 page, 99 kB. |
| sheet drawn for the printer | 0.8 (0.8 to 0.9) | Laying the sheet out for a 600 dpi Letter printer and checking every mark against the paper and the margins. The device itself is excluded. 4443 items, fits. |
| rasterise the sheet at 300 dpi | 52.1 (51.3 to 69.5) | Drawing the sheet into an image, which is what generates a sample and what the tests measure against. 2550 by 3300 px. |
| the icon set | 88.6 (85.9 to 97.6) | Every Windows and Linux icon size from the mark, which is a build step rather than something a person waits for. 10 files. |
| read the target library | 3.8 (3.4 to 4.2) | Every sheet in the library read and laid out, which is what the library screen shows. 54 sheets. |

### images

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| load a 600 dpi Letter scan | 633.6 (632.8 to 641.1) | Decoding the file and building the grey and strongest-channel images the analysis works on. 4958 by 6458 px, PNG. |
| load the same sheet at 300 dpi | 134.0 (133.4 to 134.3) | Decoding the file and building the grey and strongest-channel images the analysis works on. 2479 by 3229 px, PNG. |
| load a phone photograph | 47.0 (46.4 to 47.6) | Decoding the file and building the grey and strongest-channel images the analysis works on. 4000 by 3000 px, JPEG. |
| load the generated sample | 87.8 (86.3 to 89.6) | Decoding the file and building the grey and strongest-channel images the analysis works on. 2550 by 3300 px, PNG. |

### measurement

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| identify the sheet from its codes | 209.5 (206.4 to 226.2) | Reading the printed codes and finding which definition they name, which is what happens before anything is measured. GroupLab 5x5 Load Development, Letter. |
| the generated sheet, stage by stage | 461.8 (420.1 to 599.8) | One analysis of the 25 shot sample, with every stage of the pipeline filed as its own figure from the stage record. 25 holes, 0 markers not found. |
| &nbsp;&nbsp;the generated sheet, stage by stage: S1.scale | 0.0 (0.0 to 0.0) | part of the generated sheet, stage by stage |
| &nbsp;&nbsp;the generated sheet, stage by stage: S2.fiducials | 56.0 (49.0 to 59.0) | part of the generated sheet, stage by stage |
| &nbsp;&nbsp;the generated sheet, stage by stage: S3.register | 0.0 (0.0 to 0.0) | part of the generated sheet, stage by stage |
| &nbsp;&nbsp;the generated sheet, stage by stage: S4.verify | 0.0 (0.0 to 0.0) | part of the generated sheet, stage by stage |
| &nbsp;&nbsp;the generated sheet, stage by stage: P0.bulls | 22.0 (19.0 to 39.0) | part of the generated sheet, stage by stage |
| &nbsp;&nbsp;the generated sheet, stage by stage: S5-S8.holes | 333.0 (311.0 to 422.0) | part of the generated sheet, stage by stage |
| &nbsp;&nbsp;the generated sheet, stage by stage: S9.assign | 5.0 (4.0 to 25.0) | part of the generated sheet, stage by stage |
| a 600 dpi scan, stage by stage | 2604.2 (2594.7 to 2615.3) | The same pipeline on Alan's own 600 dpi scan, which has no holes in it: the registration cost at the resolution a scanner gives. 0 holes, 4 markers not found. |
| &nbsp;&nbsp;a 600 dpi scan, stage by stage: S1.scale | 0.0 (0.0 to 0.0) | part of a 600 dpi scan, stage by stage |
| &nbsp;&nbsp;a 600 dpi scan, stage by stage: S2.fiducials | 91.0 (79.0 to 94.0) | part of a 600 dpi scan, stage by stage |
| &nbsp;&nbsp;a 600 dpi scan, stage by stage: S3.register | 0.0 (0.0 to 0.0) | part of a 600 dpi scan, stage by stage |
| &nbsp;&nbsp;a 600 dpi scan, stage by stage: S4.verify | 0.0 (0.0 to 0.0) | part of a 600 dpi scan, stage by stage |
| &nbsp;&nbsp;a 600 dpi scan, stage by stage: P0.bulls | 110.0 (106.0 to 122.0) | part of a 600 dpi scan, stage by stage |
| &nbsp;&nbsp;a 600 dpi scan, stage by stage: S5-S8.holes | 1769.0 (1759.0 to 1780.0) | part of a 600 dpi scan, stage by stage |
| &nbsp;&nbsp;a 600 dpi scan, stage by stage: S9.assign | 0.0 (0.0 to 0.0) | part of a 600 dpi scan, stage by stage |
| the review queue | 0.1 (0.1 to 0.2) | Everything the analysis wants settled before it will measure, raised from one marking. 4 items, 4 open. |
| find holes on a target GroupLab did not print | 295.7 (278.3 to 301.4) | Find holes, experimental, on a drawn black-bull target at 200 dpi with the scale set by hand: the three ways a hole is told from the print, and their merge. 12 proposed for 16 holes. |
| what to say about the sheet | 0.0 (0.0 to 0.0) | The sentences the marking screen shows when a sheet is imperfect: the print scale, the doubt, and the refusal with what to do next. Measured in the sheet's own inches; if the sheet was not pri. |
| print the stage trace | 0.0 (0.0 to 0.0) | Laying the whole trace out as grouplab analyze prints it, at its fullest. 2625 characters over 9 stages. |

### storage

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| a chronograph string | 0.0 (0.0 to 0.0) | Reading a string of velocities, pairing it with the shots and taking its spread, as the Ballistics screen does. 25 pairs, SD 2.01 fps. |
| save a session | 4.2 (3.9 to 4.8) | Writing one analysed sheet to the sessions database, as Save does. session 6. |
| reopen a session | 0.9 (0.8 to 1.0) | Reading one back, which is what opening a session from the list does. 25 shots. |
| query a few hundred sessions | 9.0 (8.6 to 11.2) | The Session records list over a database the benchmark fills itself with 300 sessions. 300 sessions, 43 on one rifle. |
| export and import the database | 8.1 (7.6 to 9.8) | The whole database out as JSON and back into an empty one, which is what a person's backup is. 376 kB. |

### statistics

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| sigma and mean radius with intervals | 0.0 (0.0 to 0.0) | The Rayleigh estimate and its exact interval, which every headline figure comes from. sigma 0.0949 in. |
| the CEP table | 0.4 (0.4 to 0.4) | CEP 50 and CEP 90 under both the correlated normal and the Grubbs-Patnaik approximations. CEP 50 0.1102 in. |
| the bootstrap interval | 7.9 (7.7 to 8.5) | The resampled interval around the mean radius, at the committed number of resamples. 0.103 to 0.144 in. |
| the shape tests | 0.0 (0.0 to 0.0) | The circularity test with its resamples and the vertical stringing test, which are the two judgement cards. circularity p 0.538, stringing correlation 0.22. |
| the shot order trend | 0.9 (0.9 to 0.9) | Whether the group opened up as it was shot: a rank correlation against 9999 shuffles of the same shots, which is the slowest of the shape answers. correlation -0.13, p 0.520. |
| the flyer calibration | 0.3 (0.3 to 0.3) | What the worst shot of a group this size is expected to be, which the worst-shot card is read against. worst expected at 2.727 sigma. |
| group comparison | 2.1 (2.1 to 2.2) | Two groups compared by dispersion and by centre, with the tests' verdicts and what each could have detected. 1 pair. |
| hit probability | 0.0 (0.0 to 0.0) | The chance of a hit inside a named radius, at both ends of the sigma interval. 100.0 percent inside half an inch. |
| the range statistic intervals | 0.0 (0.0 to 0.0) | Extreme spread and the other range statistics read off the simulated table, with their intervals. sigma 0.2155 in from a 1 in spread. |
| the zero correction | 1.1 (1.1 to 1.2) | The group centre's offset from the point of aim with its uncertainty, and the refusal when it cannot be told from chance. a correction with its verdict. |
| the whole analysis of a marking | 1.2 (1.2 to 1.3) | Every figure the analysis screen shows, from a marking: the path a person waits on after Accept. 25 shots measured. |

### solver

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| one trajectory | 20.7 (4.3 to 128.4) | A single flight to 1000 yards at the solver's own step, which is what every dope table is made of. 11 points, 35.6 MOA at the far end. |
| a dope table | 4.3 (4.3 to 6.4) | The table the Ballistics screen shows, in the person's own units and clicks. 21 rows. |
| a hit probability | 87.6 (82.2 to 93.3) | Entry 156's answer at 600 yards on the middle confidence preset: ten thousand strings, the costs of every source and a curve against distance. 30 percent first round, 10 costs, 3 curve points. |

### documents

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| user-guide PDF | 98.1 (91.3 to 102.0) | Laying USER-GUIDE.md out and writing it as a PDF, pictures and all. 1390 kB. |
| testing-guide PDF | 14.4 (14.1 to 15.6) | Laying TESTING-GUIDE.md out and writing it as a PDF, pictures and all. 276 kB. |
| the volunteer pack | 1.9 (0.9 to 2.8) | The sheet and its page of instructions together, as the print screen gives them. 103 kB. |
| the one-page report | 79.2 (71.1 to 86.7) | One result's one-page report with its picture, and the box's lines and mean radius circle of a shared picture. 216 kB, 9 lines. |

### end to end

| Case | ms, median (low to high) | What, and what it did |
|---|---|---|
| one sheet from file to figures | 529.6 (494.4 to 536.1) | Everything a person waits for after choosing an image: decoding it, identifying the sheet, registering, finding the holes, assigning them and measuring the group. 25 shots, measured. |
| &nbsp;&nbsp;one sheet from file to figures: S1.scale | 0.0 (0.0 to 0.0) | part of one sheet from file to figures |
| &nbsp;&nbsp;one sheet from file to figures: S2.fiducials | 51.0 (48.0 to 56.0) | part of one sheet from file to figures |
| &nbsp;&nbsp;one sheet from file to figures: S3.register | 0.0 (0.0 to 0.0) | part of one sheet from file to figures |
| &nbsp;&nbsp;one sheet from file to figures: S4.verify | 0.0 (0.0 to 0.0) | part of one sheet from file to figures |
| &nbsp;&nbsp;one sheet from file to figures: P0.bulls | 20.0 (19.0 to 21.0) | part of one sheet from file to figures |
| &nbsp;&nbsp;one sheet from file to figures: S5-S8.holes | 313.0 (294.0 to 332.0) | part of one sheet from file to figures |
| &nbsp;&nbsp;one sheet from file to figures: S9.assign | 4.0 (3.0 to 5.0) | part of one sheet from file to figures |
| &nbsp;&nbsp;one sheet from file to figures: S10.group | 5.0 (5.0 to 6.0) | part of one sheet from file to figures |
| a batch of ten sheets | 4149.8 (4129.1 to 4307.7) | Ten analyses one after another, as analyze-folder runs them, where no picture is kept for a timeline. 250 shots over ten sheets. |

### Measured by name, and not measured

Entry 117 section 3b: exclusion is by name in the record, never by silence.

| Not measured | Why |
|---|---|
| printing: print to a printer | It uses paper and can open an application on the machine. The work before the device, laying the sheet out and checking it against the paper, is measured as "sheet checked for a printer". |
| printing: the system print dialog | It waits for a person. |
| files: open, save and export dialogs | They are the operating system's own windows and wait for a person. What happens after the file is chosen is measured. |
| storage: delete a session | It destroys data. Saving, reading back and querying are measured. |
| network: the update check and any link out | GroupLab makes no network call, and a benchmark that made one would be the first. |
| interface: every control on a screen | Measured by the headless interface benchmark, which has a windowing platform; see docs/PERFORMANCE.md. |

## The interface, control by control

Every control a person can click, found by walking the window rather than from a list. **To responsive** is the freeze: the
click handler's own time on the interface thread. **To settled** is the moment nothing further is coming. **To painted** is the
screen finished. Passes is how many layout passes the click caused.

| Screen | Control | Responsive | Settled | Painted | Passes | |
|---|---|---|---|---|---|---|
| analysis | Every figure is shown in these units. Nothing stored changes. | 306.9 | 401.2 | 401.2 | 2 | on the interface thread |
| marking, a sheet detected | Every figure is shown in these units. Nothing stored changes. | 244.5 | 298.1 | 298.1 | 2 | on the interface thread |
| settings | Every figure is shown in these units. Nothing stored changes. | 86.6 | 234.4 | 234.4 | 2 | on the interface thread |
| marking, empty | Target library | 128.3 | 149.9 | 150.0 | 2 | on the interface thread |
| marking, empty | Print a target | 75.4 | 101.2 | 101.3 | 1 | on the interface thread |
| target library | Print a target | 90.6 | 98.1 | 98.1 | 1 | on the interface thread |
| settings | Print a target | 66.1 | 73.6 | 73.6 | 1 | on the interface thread |
| analysis | Target library | 31.0 | 70.9 | 70.9 | 2 | on the interface thread |
| session records | Print a target | 55.4 | 62.7 | 62.7 | 1 | on the interface thread |
| marking, a sheet detected | Print a target | 53.7 | 60.7 | 60.7 | 1 | on the interface thread |
| analysis | Print a target | 51.9 | 59.5 | 59.6 | 1 | on the interface thread |
| marking, empty | Ballistics | 6.0 | 56.7 | 56.7 | 2 |  |
| compare loads | Print a target | 42.7 | 50.6 | 50.6 | 1 | on the interface thread |
| ballistics | Print a target | 42.7 | 49.9 | 49.9 | 1 | on the interface thread |
| marking, a sheet detected | Target library | 32.4 | 48.9 | 48.9 | 2 | on the interface thread |
| target library | Target library | 31.1 | 47.0 | 47.0 | 2 | on the interface thread |
| session records | Target library | 32.1 | 47.0 | 47.0 | 2 | on the interface thread |
| target library | Letter · 36 + 4 | 37.1 | 40.2 | 40.2 | 1 | on the interface thread |
| target library | A4 · 25 + 3 | 28.9 | 35.7 | 35.7 | 2 | on the interface thread |
| target library | 24 in roll · 30 + 3 | 28.6 | 31.6 | 31.6 | 1 | on the interface thread |
| target library | Letter · 25 | 26.3 | 30.7 | 30.7 | 1 | on the interface thread |
| target library | Tabloid · 30 + 3 | 26.7 | 29.8 | 29.8 | 1 | on the interface thread |
| target library | Letter · 25 + 3 | 26.4 | 29.5 | 29.5 | 1 | on the interface thread |
| session records | Ballistics | 3.2 | 29.0 | 29.0 | 2 |  |
| target library | A3 · 25 + 3 | 25.9 | 28.8 | 28.8 | 1 | on the interface thread |
| target library | Letter · 1 | 25.8 | 28.8 | 28.8 | 1 | on the interface thread |
| target library | 36 in roll · 36 + 3 | 25.1 | 28.2 | 28.2 | 1 | on the interface thread |
| target library | Tabloid · 25 + 3 | 24.9 | 28.0 | 28.0 | 1 | on the interface thread |
| analysis | Ballistics | 2.9 | 27.9 | 27.9 | 2 |  |
| target library | Letter · 30 | 24.8 | 27.8 | 27.8 | 1 | on the interface thread |
| compare loads | Analyse | 20.0 | 27.4 | 27.4 | 2 | on the interface thread |
| settings | Target library | 8.2 | 26.5 | 26.5 | 2 |  |
| target library | 42 in roll · 40 + 3 | 23.2 | 26.5 | 26.5 | 1 | on the interface thread |
| marking, a sheet detected | Analyse | 3.0 | 24.4 | 24.4 | 2 |  |
| target library | Letter · 25 + 5 | 19.6 | 22.9 | 22.9 | 1 | on the interface thread |
| target library | A4 · 25 + 5 | 18.5 | 21.5 | 21.5 | 1 | on the interface thread |
| ballistics | Target library | 7.7 | 17.9 | 17.9 | 2 |  |
| marking, empty | Settings | 1.9 | 15.8 | 15.8 | 2 |  |
| compare loads | Target library | 8.4 | 13.6 | 13.6 | 2 |  |
| target library | A4 · 6 | 9.5 | 12.5 | 12.5 | 1 |  |
| target library | Letter · 6 | 11.0 | 11.0 | 11.0 | 1 |  |
| analysis | Distances | 4.0 | 10.9 | 10.9 | 2 |  |
| analysis | Analyse | 2.1 | 9.6 | 9.6 | 2 |  |
| marking, a sheet detected | Lengths | 3.3 | 9.5 | 9.5 | 2 |  |
| marking, empty | Session records | 4.4 | 8.2 | 8.2 | 2 |  |
| marking, empty | Rotate right (]) | 1.6 | 7.0 | 7.0 | 1 |  |
| session records | Analyse | 2.1 | 6.0 | 6.0 | 2 |  |
| marking, empty | A rifle needs a name and its scope's click. A barrel's detail is its round count so far, a load's is its components. | 5.7 | 5.8 | 5.8 | 2 |  |
| analysis | Session records | 3.5 | 5.5 | 5.5 | 2 |  |
| marking, a sheet detected | Session records | 4.2 | 4.8 | 4.8 | 2 |  |
| marking, empty | Compare loads | 3.4 | 4.6 | 4.6 | 2 |  |
| marking, empty | Apply | 4.0 | 4.3 | 4.3 | 2 |  |
| session records | Session records | 3.5 | 4.2 | 4.2 | 2 |  |
| target library | Session records | 3.4 | 4.0 | 4.0 | 2 |  |
| session records | Compare loads | 2.7 | 3.7 | 3.7 | 2 |  |
| marking, a sheet detected | Ballistics | 2.9 | 3.7 | 3.7 | 2 |  |
| target library | Ballistics | 2.6 | 3.6 | 3.6 | 2 |  |
| analysis | Compare loads | 2.4 | 3.5 | 3.5 | 2 |  |
| target library | Analyse | 2.2 | 3.3 | 3.3 | 2 |  |
| marking, a sheet detected | Compare loads | 2.3 | 3.2 | 3.2 | 2 |  |
| target library | Compare loads | 2.3 | 3.2 | 3.2 | 2 |  |
| marking, empty | Show work | 3.1 | 3.1 | 3.1 | 2 |  |
| marking, empty | Rotate left ([) | 2.7 | 2.7 | 2.8 | 1 |  |
| analysis | Angles | 2.5 | 2.7 | 2.7 | 2 |  |
| marking, a sheet detected | Angles | 2.5 | 2.7 | 2.7 | 2 |  |
| marking, empty | Accept and analyse | 2.7 | 2.7 | 2.7 | 1 |  |
| analysis | Lengths | 2.4 | 2.6 | 2.6 | 2 |  |
| marking, a sheet detected | Distances | 2.4 | 2.6 | 2.6 | 2 |  |
| settings | Session records | 2.0 | 2.5 | 2.5 | 2 |  |
| compare loads | Session records | 2.0 | 2.5 | 2.5 | 2 |  |
| ballistics | Session records | 1.9 | 2.4 | 2.4 | 2 |  |
| session records | Settings | 2.2 | 2.4 | 2.4 | 2 |  |
| compare loads | Ballistics | 1.3 | 2.3 | 2.3 | 2 |  |
| target library | Settings | 2.1 | 2.3 | 2.3 | 2 |  |
| analysis | Settings | 2.1 | 2.3 | 2.3 | 2 |  |
| marking, a sheet detected | Settings | 2.0 | 2.2 | 2.2 | 2 |  |
| settings | Ballistics | 1.3 | 2.0 | 2.0 | 2 |  |
| ballistics | Ballistics | 1.2 | 1.9 | 1.9 | 2 |  |
| settings | Distances | 1.8 | 1.9 | 1.9 | 2 |  |
| ballistics | Analyse | 0.9 | 1.9 | 1.9 | 2 |  |
| compare loads | Compare loads | 1.0 | 1.7 | 1.8 | 2 |  |
| settings | Analyse | 0.8 | 1.7 | 1.7 | 2 |  |
| settings | Compare loads | 1.0 | 1.7 | 1.7 | 2 |  |
| ballistics | Compare loads | 1.0 | 1.7 | 1.7 | 2 |  |
| settings | Angles | 1.3 | 1.5 | 1.5 | 2 |  |
| settings | Lengths | 1.3 | 1.5 | 1.5 | 2 |  |
| marking, empty | Detect on a GroupLab sheet | 1.0 | 1.1 | 1.1 | 2 |  |
| session records | Compare the chosen | 0.9 | 1.1 | 1.1 | 2 |  |
| marking, empty | Analyse | 0.5 | 1.1 | 1.1 | 2 |  |
| compare loads | Settings | 0.8 | 1.0 | 1.0 | 2 |  |
| settings | Settings | 0.8 | 1.0 | 1.0 | 2 |  |
| ballistics | Settings | 0.8 | 1.0 | 1.0 | 2 |  |
| marking, empty | Set | 0.9 | 0.9 | 0.9 | 1 |  |
| ballistics | Keep these on the records | 0.7 | 0.8 | 0.8 | 2 |  |
| ballistics | Accept the mapping | 0.6 | 0.6 | 0.6 | 1 |  |
| marking, empty | Scale: rectangle (R) | 0.1 | 0.5 | 0.5 | 2 |  |
| marking, empty | Impact (I) | 0.1 | 0.5 | 0.5 | 2 |  |
| marking, empty | Add rifle | 0.3 | 0.5 | 0.5 | 2 |  |
| marking, empty | Select (V) | 0.1 | 0.4 | 0.4 | 2 |  |
| marking, empty | Scale: length (L) | 0.1 | 0.4 | 0.4 | 2 |  |
| marking, empty | Add this sheet's shots | 0.2 | 0.3 | 0.3 | 2 |  |
| marking, empty | Pan (P) | 0.1 | 0.2 | 0.3 | 2 |  |
| marking, empty | Point of aim (A) | 0.1 | 0.2 | 0.2 | 2 |  |
| marking, empty | Undo (Ctrl+Z) | 0.2 | 0.2 | 0.2 | 1 |  |
| marking, empty | Zoom in | 0.2 | 0.2 | 0.2 | 1 |  |
| ballistics | Start again | 0.1 | 0.2 | 0.2 | 2 |  |
| marking, empty | Add barrel | 0.1 | 0.2 | 0.2 | 2 |  |
| marking, empty | Add load | 0.0 | 0.1 | 0.1 | 2 |  |
| marking, empty | Shots per bull | 0.1 | 0.1 | 0.1 | 2 |  |
| marking, empty | Clear | 0.1 | 0.1 | 0.1 | 1 |  |
| ballistics | Work out the table | 0.1 | 0.1 | 0.1 | 2 |  |
| marking, empty | Redo (Ctrl+Y) | 0.1 | 0.1 | 0.1 | 1 |  |
| marking, empty | dropdown 4, unnamed | 0.1 | 0.1 | 0.1 | 1 |  |
| ballistics | Twist, in per turn | 0.0 | 0.1 | 0.1 | 2 |  |
| ballistics | Target | 0.0 | 0.1 | 0.1 | 2 |  |
| ballistics | Work it out | 0.0 | 0.0 | 0.0 | 2 |  |
| ballistics | Drag model | 0.0 | 0.0 | 0.0 | 2 |  |
| ballistics | Its reference atmosphere | 0.0 | 0.0 | 0.0 | 2 |  |
| marking, empty | Zoom out | 0.0 | 0.0 | 0.0 | 1 |  |
| settings | Detailed logging | 0.0 | 0.0 | 0.0 | 1 |  |
| analysis | Detailed logging | 0.0 | 0.0 | 0.0 | 1 |  |
| marking, a sheet detected | Detailed logging | 0.0 | 0.0 | 0.0 | 1 |  |
| marking, empty | dropdown 1, unnamed | 0.0 | 0.0 | 0.0 | 1 |  |
| session records | Rifle | 0.0 | 0.0 | 0.0 | 1 |  |
| ballistics | Rifle | 0.0 | 0.0 | 0.0 | 1 |  |
| marking, empty | dropdown 3, unnamed | 0.0 | 0.0 | 0.0 | 1 |  |
| marking, empty | Load on the chosen bulls | 0.0 | 0.0 | 0.0 | 1 |  |
| marking, empty | Fit the image to the view | 0.0 | 0.0 | 0.0 | 1 |  |
| session records | Load | 0.0 | 0.0 | 0.0 | 1 |  |
| ballistics | Load | 0.0 | 0.0 | 0.0 | 1 |  |
| marking, empty | dropdown 2, unnamed | 0.0 | 0.0 | 0.0 | 1 |  |

### Controls not clicked, by name

| Control | Why |
|---|---|
| Design your own sheet | It opens the designer in the Targets panel, which is walked as its own screen when the editor benchmark is written. |
| Duplicate | It writes a sheet into the person's own library, which is data a benchmark must not add to. |
| Open image… | It opens the operating system's file picker, which waits for a person. Opening the file afterwards is measured as its own case. |
| Open, export or report a problem | Its items open file pickers, which wait for a person. |
| Print… | It prints to a device. Since entry 155 it is the Targets panel's own, and it is there on Windows only. |
| Read the list | It reads the clipboard, which belongs to whoever is at the machine. |
| Report a problem… | It writes a report package and then opens a file picker. |

## Temporary files, entry 179

| where | before, 2026-09-24 | after |
|---|---|---|
| `%LOCALAPPDATA%\Temp\claude\c--Dev-grouplab` | 17.96 GB, as Alan measured it; 18.4 GB by `du` | 707 MB, this session's one App build folder |
| test leaks in `%TEMP%` | 14,987 `grouplab-settings-*.json` (956 MB), 60 `grouplab-bench-*` (245 MB), 5 `grouplab-end-to-end-*` (23 MB), 4,301 empty random folders | none from a run: every test writes into `grouplab-tests/<run>`, removed at exit, and the runner's own two folders go with its redirected temp |

What filled the scratch area was this session's own work, not the suite: 14 copies of the App test build output at about 705 MB each
(9.9 GB), clones and history-rewrite copies of the repository (1.6 GB), downloaded release assets and packages (1.1 GB), rendered and
rasterised sheets and one-off research folders (about 3 GB), and about 800 small scripts. The 56 MB scan's two copies were among the
downloads. All 927 were deleted in one command once listed; the three entries still in use were kept.

Then, entry 179 section 1.1: ten earlier session folders idle for a day, the suite's 15,456 leftover `grouplab-*` entries and 4,292 empty
random folders in `%TEMP%`, 1.45 GB, went in a second listed command. A full Core run afterwards left nothing, and the scratch area stayed
at 707 MB.

