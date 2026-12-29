# What proves each feature, and what is still needed

NOTES-FROM-PLANNING.md entry 331 section 3. The README lists 31 features as built, not proven. For each: what would prove it (its
written gate, or a proposed one where none is written), what was measured on 2026-10-01 with material already on Alan's computer or on
the `test-data` release, and the result. Everything that still needs Alan is gathered at the end as one checklist for one sitting.

This file decides no state. Where a written gate was found met, it is listed under "For planning" for planning to decide; README.md is
unchanged.

**Entry 363 (Alan's answer to question 79, 2026-10-04):** rows 7, 22 and 26 are now Done in the README, and Phase 0's row says its scan half is met and its photograph half (row 1) is not. Row 6 stays Built, not proven until its MANOVA and ratio-interval fixtures exist.

**2026-10-08, the rows whose proof needs no hardware:** each was given a test against real behaviour, on Alan's own scans and exports where
they exist and on rendered sheets where they do not. Rows 6, 8, 13, 15, 21 and 23 are now proven against their gates by the tests their rows
name; row 16 too, once question 91 decided the report's zero sentence (below). Every other row still needs the material
in the checklist at the end, a change to detection, or a gate planning has not written.

## Entry 464 section 2, 2026-10-21: what a machine has proven, and what the rest needs

Planning's word this time: every row a machine can prove honestly (computer-made pictures with known answers, emulator and simulator
runs, round trips through files) moves to proven with its evidence, and nothing that needs a real camera, printer, chronograph, range or
person does. **Before: 27 of the 31 rows built, not proven** (7, 18, 22 and 26 were Done), 29 such lines in the README with the two
outside the 31 (the rest of the desktop from the keyboard, and sync). **After: 16 of the 31, 18 lines in the README.** Each test named was
run again on 2026-10-21 and passed, with the test-data release's files (checked against their SHA-256) where it needs them.

**Moved to Done in the README**, the evidence a machine gives:

| # | feature | evidence |
|---|---|---|
| 6 | Significance testing | `compareGroups` keys against `shotGroups` (Phase 2 fixtures); `SignificanceKnownTruthTests`, the MANOVA and the ratio interval on 20,000 simulated sheets each |
| 8 | Subgroups within one sheet | `LadderSubgroupTests.EachRowOfALadderSheetReadsAsASheetOfItsOwn`, Alan's dominus-k scan read as a five-load ladder |
| 11 | Shots per bull for doubles | `DoublesSheetTests`: a computer-made GL-CF25-LTR at 300 dpi, 20 holes of known place, through the real detector and matching |
| 12 | `grouplab compare-photos` | `PhotoComparisonTests.OnAlansOwnScanAndPhotographItReadsBothGates`, Alan's scan and Fold 7 photograph from the test-data release; entry 399 read gate 2 with it on seven mounted frames |
| 13 | The rounds fired as a check | `RoundsFiredOnARenderedSheetTests.TwoShotsThroughOneHoleAreFlaggedWhenTheRoundsFiredAreEntered`, a computer-made sheet through the real detector |
| 15 | Session records | `RealSessionProofTests.AlansOwnSessionKeepsItsFiguresThroughSaveReopenExportAndImport`, through the window, a round trip through files |
| 16 | The session report PDF | `Entry170Tests.TheReportsZeroSentenceIsTheScreensLinesJoined` and `RealSessionProofTests.AlansOwnSessionsReportGivesTheScreensZeroVerdict`, with the report tests on generated sessions |
| 17 | The target library | No gate was written; the one held is every action the README names done through the window, with a session still opening after its sheet is deleted: `Entry112Tests.TheLibraryKeepsOwnSheetsBesideTheBuiltInOnesAndAsksBeforeDeleting`, and `OwnSheetsTests` for the files |
| 21 | Garmin Xero import | `ChronographWorkbookTests.EveryOneOfAlansExportsReadsWhereTheyAreHere`, every one of Alan's exports on this computer (never on CI) |
| 23 | Load against load on screen | `RealSessionProofTests.AlansTwoSuppressorSessionsCompareOnScreenAsTheComparisonSays` |
| 31 | `grouplab bench` | The baseline gate passed on the computer that set it (entries 388, 415 and 433, docs/PERFORMANCE.md). Run again on 2026-10-21 while other builds and test runs shared the computer, its timings were from a third slower to four times as slow, which the gate rightly failed; that run measured the load, not GroupLab. Run again the same evening with nothing else working, on the merged head of entries 464 and 465 (Release, `--runs 3`), the gate passed on all thirteen figures |

**Left built, not proven**, and exactly what would prove each:

| # | feature | what would prove it |
|---|---|---|
| 1 | Registration from an off-axis photograph | A shot GL-CF25-LTR-D sheet, kept flat, scanned at 600 dpi, then photographed with the Fold 7's main lens square on, at about 20 degrees and at about 35 (a camera and a range) |
| 2 | Developable-surface model | A current sheet mounted as at the range, photographed, then scanned flat; and a change to the surface model first, since seven frames of one sheet cannot choose it |
| 3 | Render-and-difference detection | No material: a change to detection that removes the 4 false marks on the corpus without a cause made up for those pictures; a computer-made sheet cannot stand in for the corpus's paper |
| 4 | A mark much bigger than your bullet | A real sheet with two shots through one hole, the count written down; and on computer-made sheets one torn clean hole is ringed at 1.48 holes' area, so the rule or the proposed gate's second half has to change first |
| 5 | The statistics engine against `shotGroups` | No material: point 2 cannot be met on `shotGroups`' own `DFcm` and `DFinch`, which put shot 242 in different series; planning would have to restate point 2 |
| 9 | The review queue | Alan, at the computer, correcting the wrong-bull scan's misassignments in under two minutes, timed by `grouplab timing` (a person) |
| 10 | Keyboard operation | The same sitting as 9, with the keyboard alone (a person) |
| 14 | Printing from inside GroupLab on Windows | One sheet printed with GroupLab's own Print, scanned at 600 dpi and measured (a printer and paper) |
| 19 | Volunteer print pack | A pack printed and its bull 1 to bull 5 distance measured with a ruler (a printer and paper) |
| 20 | Chronograph strings by hand | A sheet shot bull 1 to bull 25 in order with the Garmin Xero recording, its string number on the load block (a range and a chronograph) |
| 24 | Velocity regression | The same sheet and string as 20, paired shot for shot (a range and a chronograph) |
| 25 | Hit probability at another distance | One load, a five shot group at 100 yards and another at 300, each on its own load sheet (a range with 300 yards) |
| 27 | The result on the phone, shared sessions | **Proven on the Android emulator** (entry 537, below): GroupLab's own Share this session, Android's share sheet, and the file opened in the computer's window |
| 28 | The Targets screen on the phone | A sheet printed from the phone's Targets screen, scanned and measured (a printer) |
| 29 | Signed APK, development build, Play internal test | One start of the copy installed from Google Play on a real phone; it replaces the signed APK, so the two cannot sit side by side (entry 537) |
| 30 | Marking by hand on the phone | A shot store-bought target marked by hand on both phones, against request 9's click noise (a person and the phones) |

Outside the 31, the two lines the README adds: **the rest of the desktop from the keyboard** (entry 442) has no gate, and a person using
it is what it is for; **sync between devices** (entries 461 and 463) needs two real devices, a computer and a phone, on one cloud folder,
each changing a session and seeing the other's change, and a change made on both kept both ways.

## Entry 484 section 3, 2026-11-08: the rows that need nobody, run again

Planning's word: do every item that needs no device sitting, no range trip, no printer and no answer from Alan, and mark each with its
evidence. **No row moves**, because none of the 16 still built, not proven can be proven by a machine alone:

- **Rows 1, 2, 4 (its first half), 20, 24, 25 and 30** need a sheet shot at the range or photographed and scanned (the range list below).
- **Rows 14, 19 and 28** need a printer and paper; **9 and 10** a person at the computer; **27 and 29** a phone sitting (request 50).
- **Row 3** needs a change to detection that removes the corpus's four false marks for a cause that is not made up for those pictures;
  entry 434 traced each and found none that separates them from real holes. **Row 4's second half** needs the rule or the proposed
  gate changed first, since one clean torn hole reads 1.48 holes' area on a rendered sheet. **Row 5's point 2** needs planning to restate
  it. Each is a decision for planning, not material, so none is done here.

**What a machine could do, done on 2026-11-08:** the 18 tests this file names as evidence all still exist under those names, and the
whole Core suite (3,181 passed, the only failure the inbox line while this entry was in the inbox) and App suite (656 passed) ran on
commit 9a38be6c, including every one of them; `grouplab bench --gate docs/performance-baseline.json` passed (row 31). So the rows proven
by tests, 6, 8, 11, 12, 13, 15, 16, 21 and 23, and the rows met, 7, 17, 18, 22, 26 and 31, still hold today.

## Entry 537 item 3, 2026-12-29: every row read again, one more proven

**Row 27 is proven and is Done in the README.** On the Android emulator GroupLab Dev read the sample sheet and its own Share this session was
pressed; Android's share sheet opened on the file, "Sharing 1 file"; and that file, opened in the computer's own window, held all 25 marks the
phone said it shared, with its scale and its picture (`scripts/android-share.sh`,
`SessionFileTests.ASessionSharedFromARunningPhoneOpensInTheWindow`, run 52431890318). It now runs for every nightly that changes the
application. An iPhone's share sheet has not been tried this way.

**Row 29 asked for something no phone can do.** The signed APK and the copy from Google Play carry one package name, `org.grouplab.app`, so
one replaces the other; only GroupLab Dev sits beside either, which was shown on 2026-10-12. What is left is one start of the copy installed from
Google Play on a real phone. GroupLab is open to everyone there, so Alan's own phone is enough, and it needs no other build beside it.

**The other 14 were read again and none can be proven by a machine alone.**

| rows | why not |
|---|---|
| 1, 2, 4 (its first half), 20, 24, 25 and 30 | a sheet shot at the range; none has come in since entry 472 |
| 14, 19 and 28 | a sheet on real paper: one word that paper is in, and Code prints, and scans it once it is on the glass (entry 531) |
| 9 and 10 | the gate is a person's two minutes |
| 3, 4 (its second half) and 5 (point 2) | a change to detection or a gate restated by planning, as said under entry 484 |

So **15 of the 31** are still built, not proven, where 16 were. The rows proven by tests were run again with the whole suites for this entry.

## Entry 472 section 5, 2026-10-24: each line still needing Alan, smallest first

Read again on 2026-10-24. Nothing new has come into `grouplab-local` since entry 464 (the range kit in `range-next` is still waiting for
its trip), so no row moved on material. Sync between devices, outside the 31, is now held in tests by two and three simulated devices on a
cloud that behaves as OneDrive, Google Drive and Dropbox do (entry 472 section 3, `CloudClientTests`); what it still needs is below. Each
line is one thing to do, what it proves, and about how long it takes, the shortest first, so the quickest can be handed over first.

| # | What Alan does | Proves | About |
|---|---|---|---|
| 1 | **Nothing now: proven on the emulator, entry 537** (was: share one session from the Fold 7 and open the file on the computer) | 27 | |
| 2 | Install GroupLab from Google Play on one phone and start it (entry 537: it replaces a copy from the download page, so the three were never possible side by side) | 29 | 3 minutes |
| 3 | At the computer, correct the wrong-bull scan's misassignments with the keyboard alone, detailed logging on | 9 and 10 | 10 minutes |
| 4 | Turn on sync on the computer and one phone, on one cloud folder, and change one session on each | sync, first half | 10 minutes, then weeks of ordinary use with one device away for some days |
| 5 | Print one sheet with GroupLab's own Print on Windows and scan it at 600 dpi | 14 | 15 minutes |
| 6 | Print one sheet from the phone's Targets screen and scan it at 600 dpi | 28 | 15 minutes |
| 7 | Print a volunteer pack and measure bull 1 to bull 5 with a ruler | 19 | 20 minutes |
| 8 | Photograph a shot sheet that has a scan with the iPhone and with the iPad | 26 on Apple's phones | 15 minutes, once a shot sheet is kept |
| 9 | A tester with an iPhone Duo, once a build fills its inner screen (entry 480): open GroupLab on the outer and inner screens, and fold and unfold on a result | the Duo, beyond the simulator | 10 minutes, waiting for a tester with a Duo |
| 9 | At the range, two shots through one hole on a spare load sheet, the count on the block; scan it at home | 4, and 13 on paper | 5 minutes there, 5 at home |
| 10 | At the range, a doubles sheet: two shots on each of bulls 1 to 10; scan it | 11 on paper | 10 minutes there, 5 at home |
| 11 | At the range, a ladder sheet: five or more loads, a few bulls each; scan it | 8 on paper | 20 minutes there, 5 at home |
| 12 | At the range, one GL-CF25-LTR-D load sheet shot bull 1 to bull 25 in order with the Garmin Xero recording, string number on the block; kept flat, scanned at 600 dpi, then photographed square, at about 20 degrees and about 35 with the Fold 7's main lens | 1, 12, 20 and 24 | 30 minutes there, 20 at home |
| 13 | A store-bought target shot with the count written down, scanned and photographed, then marked by hand on both phones at the sitting (request 58, with request 9) | 30 | a range trip, then 30 minutes |
| 14 | One load shot as a five shot group at 100 yards and another at 300, each on its own sheet | 25 | a range with 300 yards |
| 15 | One stapled, curled sheet photographed three times, once the surface model has changed | 2 | 10 minutes, later |

Not for Alan: 3 (a change to detection), point 2 of 5 (cannot be met on `shotGroups`' own series), 17 (no gate) and the rest of the
desktop from the keyboard (no gate).

## The 31

Results are from 2026-10-01 unless a date says otherwise. "Proposed" marks a gate nobody has written yet.

| # | feature | what proves it | today's result |
|---|---|---|---|
| 1 | Registration from an off-axis photograph of a sheet held flat | Phase 0 gate: worst bull center within 0.005 in on an off-axis photograph of a sheet held flat | **Not met, closer** (entry 399). `grouplab compare-photos`, the four Fold 7 captures of 2026-09-29 against the 600 dpi scan of the same sheet (dominus-k): worst bull 0.0124, 0.0117, 0.0077 and 0.0143 in, medians 0.0019 to 0.0034 in; the 2026-09-26 pictures of dominus-k and magnus-m 0.0057 and 0.0102 in. The earlier 0.0155 to 0.0216 in were read with no lens correction, because those copies carry no camera tags; GroupLab now corrects the lens on such a photograph too. What is left is the paper's relief between the codes seen through the 13 mm equivalent ultrawide (PHASE1-RESULTS.md, entry 399 section 1). Those pictures were 1 to 15 degrees off square; none was taken at 20 or 35, nor with the main lens, and the sheets are gone (request 94 closed, entry 412): it waits for a sheet shot at the next range trip and kept. |
| 2 | Developable-surface model | Phase 1's mounted photograph gate, 0.005 in | **Not met** (0 of 7 frames; entry 399 section 3). With the lens and the bend the median bull is 0.0018 to 0.0046 in on all seven, but the worst is 0.051 to 0.117 in: on five it is the sighter S1, an inch below the last row of codes, where no current GroupLab sheet puts a bull; inside the codes the worst is 0.0051 to 0.0122 in on four frames and 0.063 to 0.116 in on the three where the curl left 2 to 8 codes unread. The cylinder reads those three at 0.034 to 0.055 in, but choosing it from seven frames of one sheet would be fitting these pictures, so the model was not changed. What would settle it: a current sheet, mounted as at the range, photographed and scanned flat afterwards; the 4 October sheets that request 94 asked for were thrown away, so it waits for the next range kit, which says to keep one (entry 411). |
| 3 | Render-and-difference hole detection | Phase 1 gate: at least 99 percent of holes found, no false positives, matched at 0.15 in | **Not met.** `grouplab scoreboard --corpus` over the nine corpus photographs with a hole truth: 222 of 223 holes found (99.6 percent) since entry 417, 4 false marks since entry 415 (6 before), 3 on the crinkled .22 LR diamond sheet, where a window's edges stretched or a crease's shadow lay wider than print can move, and 1 on the tape's edge below the frame of the taped 2026-09-26 dominus-k picture. Entry 434 traced each again and changed nothing: two are a stretched window's edges joined to its aiming dot's crescent, one is the far half of a hole split from the crease shadow it closed into, one is faint residue a quarter of a calibre in size; a hole's step all round its rim does not separate them from real holes, which step as weakly. The one missed is a hole inside a printed marker (load-sheet-22lr); magnus-c-6.5's torn hole, refused as not compact until entry 417, is found as a ring. The four 2026-09-29 pictures alone: 100 of 100, none false. |
| 4 | A mark much bigger than your bullet goes to you | Proposed: every mark holding two holes is ringed, and no clean hole is | **Not met as proposed; half met** (entry 399 section 4). **On a rendered sheet too** (entry 414 section 4, `RoundsFiredOnARenderedSheetTests.TheMarkHoldingTwoShotsIsRingedAndOneTornCleanHoleIsToo`): the ragged hole two .308 shots made is ringed at 1.39 holes' area, and so is one clean hole whose torn rim reads 1.48, so size alone cannot meet the second half; the count is what names the mark (row 13). No clean hole is ringed on the corpus photographs: the 7 rings on clean single holes in three of the 2026-09-29 pictures (1.4 to 3.1 holes' area) were all on the right-hand column, where reading those untagged pictures without a lens correction misplaced the printed artwork, and with the correction none is ringed. No two true holes are closer than one bullet anywhere in the corpus, so the first half still cannot be tested on a real photograph; on rendered sheets every double is still found (`RoundsFiredOnARenderedSheetTests`). |
| 5 | The statistics engine against `shotGroups` | Phase 2 gate, STATISTICS.md 15.5 points 1 to 6 | **Points 1 and 3 to 6 met; point 2 not** (as recorded: only on `shotGroups`' own series split of shot 242). The fixture, distribution, coverage and specification tests passed today. |
| 6 | Significance testing | STATISTICS.md 15.5 for the `compareGroups` keys; for the MANOVA row and the ratio interval, proposed: known-truth fixtures, as 15.2 describes for what `shotGroups` cannot provide | **Met for the `compareGroups` keys** (their tests passed 2026-10-01). **Proven 2026-10-08 for the MANOVA row and the ratio interval** by `SignificanceKnownTruthTests`: `TwoGroupManovaIsHotellingsTwoSampleTest` (the two-group MANOVA equals Hotelling's T² written out independently), `TheManovaRejectsAlikeCentresAsOftenAsItsLevelSays` (2, 3 and 4 groups with one centre: p below 0.05 in 4.9 to 5.3 percent of 20,000 sheets) and `TheDispersionRatioIntervalCoversTheTrueRatioAsLabelled` (95.0 percent at equal sizes; 94.6 percent exactly at 5 shots against 25, where the c4 correction only nearly cancels, as STATISTICS.md 8.1 says). |
| 7 | Hit probability inside a radius | STATISTICS.md 15.3 tolerance and 15.5 point 5 | **Met** (its tests passed today). |
| 8 | Subgroups within one sheet | Proposed: each subgroup's figures equal its shots analyzed as a session of their own | **Proven 2026-10-08** by `LadderSubgroupTests.EachRowOfALadderSheetReadsAsASheetOfItsOwn`: the dominus-k scan read as a five-load ladder, a row each, one shot excluded; every figure of every row equals that row alone analyzed as a session told which bulls were aimed at. Not told, four of the first row's five shots go to the row below. No real ladder sheet yet. |
| 9 | The review queue | Phase 3 gate: a full 25-shot target with several misassignments corrected in under two minutes | Not measurable without a person: the wrong-bull scan exists; the gate is Alan's two minutes, timed by `grouplab timing`. |
| 10 | Keyboard operation | Phase 3 gate, done with the keyboard alone | Not measurable without a person: the same sitting as 9. |
| 11 | Shots per bull for doubles | Proposed: a real doubles sheet is matched without the queue raising every second shot | **Proven on a rendered sheet** (entry 414 section 4) by `DoublesSheetTests`, written for entry 113: GL-CF25-LTR at 300 dpi with two shots in each of bulls 1 to 10 and none in 11 to 25. Without a rule every second shot is pushed onto an empty bull and raised; with the rule naming the bulls that took two, or reading by nearest bull, all 20 sit where they were fired and nothing is raised. A real doubles sheet is still the gate's own word (material below) |
| 12 | `grouplab compare-photos` | Proposed: it reads gates 1 and 2 on real pictures | **It works on real pictures:** the five rows of item 1, with holes 24 or 25 of 25 found, none false, worst hole 0.090 in. It reads the gates; it does not meet them. **Proven 2026-10-18 on Alan's own pair** (entry 447 section 4.2) by `PhotoComparisonTests.OnAlansOwnScanAndPhotographItReadsBothGates`: the 6 ARC dominus-k scan and its Fold 7 photograph from the test-data release, worst bull center 0.0057 in, 25 of 25 holes found, none false, worst hole 0.034 in. |
| 13 | The rounds fired as a check | Proposed: a sheet with a known count and one hole holding two shots is flagged | **Proven 2026-10-08 on a rendered sheet** by `RoundsFiredOnARenderedSheetTests.TwoShotsThroughOneHoleAreFlaggedWhenTheRoundsFiredAreEntered`: GL-CF25-LTR at 300 dpi, two .308 holes two thirds of a bullet apart on one bull, read by the real detector; with 26 rounds entered the count item is raised and names the ragged hole, which also has its own item. It is named second, behind a single hole with a torn rim read at 1.48 holes, and the detector found no halves in it, so neither item offers the second shot as a key press. Not yet on paper. |
| 14 | Printing from inside GroupLab on Windows | A sheet from the fixed print path checked on paper | Not measurable: nothing has been printed from the fixed path. |
| 15 | Session records | Proposed: a session saved, reopened, exported and imported gives the same figures | **Proven 2026-10-08 on one of Alan's own** by `RealSessionProofTests.AlansOwnSessionKeepsItsFiguresThroughSaveReopenExportAndImport`: the dominus-k session saved by Accept and analyse, reopened after another sheet, exported with Export all my data and imported in a second window shows the same figures, cards and zero, line for line. |
| 16 | The session report PDF | Proposed: every line equals what the analysis screen shows | **Met as proposed on generated sessions** (report tests passed 2026-10-01). **Met on Alan's own too, by question 91's rule (2026-10-08):** the one line the dominus-k test found was the zero verdict; planning chose the screen's wording, its lines joined into one sentence in the report, and `Entry170Tests.TheReportsZeroSentenceIsTheScreensLinesJoined` holds it; since entry 410 `RealSessionProofTests.AlansOwnSessionsReportGivesTheScreensZeroVerdict` holds it on the dominus-k session itself (passed 2026-10-11). |
| 17 | The target library | No gate | Its tests passed today (built-in library, and the library screen's layout). |
| 18 | Support link | One browser launch once a page exists | **Met 2026-10-18** (entry 447 section 4.2): grouplab.org/support/ is live, built by the site, and `OutsideWorldTests.TheSupportButtonAsksForTheSupportPageAndOpensNothing` shows Support GroupLab asks for exactly that one address. README row now Done. |
| 19 | Volunteer print pack | Proposed: printed at size within 0.5 percent and used once | Not measurable: no pack has been printed. |
| 20 | Chronograph strings by hand | Phase 5: readings reconciled against marked shots | Not measurable: no sheet has been shot with its string recorded in order. |
| 21 | Garmin Xero import | Every one of Alan's exports reads | **Proven 2026-10-08** by `ChronographWorkbookTests.EveryOneOfAlansExportsReadsWhereTheyAreHere`, run on this computer over all 387 of Alan's files (294 .xlsx, 89 .xls, 2 .xlsm, 2 .csv): every one reads and every Garmin Xero string has shots. It runs only where his folder is, never on CI. |
| 22 | Ballistic solver validated | Phase 5's first half, BALLISTICS-VALIDATION.md's tolerances, written before the comparison | **Met** (as recorded; the independent comparison tests passed today). |
| 23 | Load against load on screen | Proposed: the screen's verdicts equal the comparison on two real sessions | **Measured.** The two 6 ARC suppressor scans (dominus-k, magnus-m), 25 shots each, through the comparison the Compare screen calls: sigma 0.347 and 0.341 in, "These two loads group alike as far as these shots can tell, and put their groups in different places" (dispersion p = 0.907, centers p = 0.049), and about 434 shots each to tell a 10 percent difference. **Proven 2026-10-08 on the screen** by `RealSessionProofTests.AlansTwoSuppressorSessionsCompareOnScreenAsTheComparisonSays`: the two sessions chosen in Session records and compared; the screen's groups, tests, verdicts, powers and headline equal the comparison of the two markings worked out without the screen, and say it (sigma 0.347 and 0.341 in, dispersion p = 0.906, centers p = 0.049). |
| 24 | Velocity regression | Proposed: one real string paired with its shots | Not measurable: no paired string. |
| 25 | Hit probability at another distance | Proposed: the prediction against a group measured at the second distance | Not measurable: no load shot at two distances. |
| 26 | The camera capture path | Phase 6 gate: camera capture and lens distortion fitted on the device | **Measured.** The four Fold 7 captures of 2026-09-29, as the phone itself marked them: lens distortion fitted on the phone in every one; 97 of 100 holes found, 4 false marks, median hole error 0.012 to 0.014 in, worst 0.086 in, against the scan of the same sheet. No iPhone or iPad capture yet. |
| 27 | The result on the phone, shared sessions | Request 33 steps 6 and 7 | **Proven on the Android emulator** (entry 537): a session shared through Android's share sheet opened in the desktop's window with all 25 marks, its scale and its picture. An iPhone's share sheet has not been tried this way. |
| 28 | The Targets screen on the phone | Proposed: a sheet printed from the phone measures true size | Not measurable: nothing printed from a phone. |
| 29 | Signed APK, development build, Play internal test | No gate | **Two of the three side by side on an emulator** (entry 414 section 4): nightly 188's signed APK and GroupLab Dev installed together on an Android 16 emulator (x86_64, running the arm64 builds under Android's translation), and each started to its first log line, `0.2.0-nightly.188` and `0.2.0-nightly.188-dev`. The signed APK and the Play copy share one package name, so all three can never be installed together (entry 537); one start of the Play copy on a real phone is left |
| 30 | Marking by hand on the phone | Proposed: within the click noise of request 9 | Not measurable: no hand marking on a phone of a shot store-bought target, and request 9's noise is not measured. |
| 31 | `grouplab bench` | Phase 9's baseline gate (entry 388 section 4): no figure more than a quarter and 20 ms slower than `docs/performance-baseline.json` | **Met** on 2026-10-08: the gate passes on the code that set the baseline (docs/PERFORMANCE.md). **Met again 2026-11-08** (entry 484 section 3), on this computer, every figure at or below its baseline, a batch of ten sheets 2,114 ms against 4,150. |

## For planning: written gates found met

1. **Hit probability inside a radius (7):** STATISTICS.md 15.3 and 15.5 point 5.
2. **The ballistic solver (22):** BALLISTICS-VALIDATION.md's tolerances, which are Phase 5's first half.
3. **Significance testing (6), for the `compareGroups` keys only.**
4. **The camera capture path (26), in the Phase 6 gate's own words** (capture and lens distortion fitted on the device), on the Fold 7.
   The gate has no number; the numbers measured are above.
5. **Phase 0, its first half:** a 600 dpi scan of a printed sheet, worst bull 0.00275 in on the dominus-k scan today. The second half,
   the off-axis photograph, is not met (item 1).

6. **Significance testing (6), the MANOVA row and the ratio interval** (2026-10-08): their known-truth tests pass; whether they are the
   fixtures entry 363 asked for is planning's to say.
7. **Garmin Xero import (21)** (2026-10-08): every one of Alan's 387 exports reads, the gate in its own words.
8. **The support link (18)** (2026-10-18, entry 447 section 4.2): one browser launch, for the live page; the entry said to move the README
   row with the proof, so it is Done there.

Not met against a written gate: 1, 2, 3, and point 2 of 5. Met against a proposed gate: 8, 11 and 13 (on rendered sheets), 12 (on Alan's
own scan and photograph, 2026-10-18), 15 and 23, by the tests their rows name; 16 only on generated sessions.

## Sorted for the next range trip, entry 414 section 4

Every row not yet proven, 2026-10-12: whether a test, the emulator, the headless walks or material already in `grouplab-local` could
prove it now, and where not, exactly what it needs. **R** marks material one range trip can bring home; entry 414 section 5 puts it in one
kit (`C:\Dev\grouplab-local\range-next\`).

| Row | Provable now? | Exactly what it needs |
|---|---|---|
| 1, 12 | No: no shot GroupLab sheet is left (entry 412) | **R.** One load sheet GL-CF25-LTR-D, 25 shots one to a bull, any rifle; kept flat; at home scanned at 600 dpi, then taped flat and photographed with the Fold 7's main lens square on, at about 20 degrees and at about 35. |
| 20, 24 | No: no string recorded with its order | **R.** The same sheet as rows 1 and 12, shot bull 1 to bull 25 in order with the Garmin Xero recording, its string number on the load block. |
| 4, 13 on paper | Half, on a rendered sheet (above) | **R.** On one bull of a spare load sheet, two shots at the same point so they go through one hole, the count written on the load block; kept and scanned. |
| 11 | Yes, on a rendered sheet (above) | **R.** A doubles sheet: GL-CF25-LTR, two shots on each of bulls 1 to 10 and none on the rest, 20 shots of .22 LR; kept and scanned. |
| 25 | No | **R, only where the range has 300 yards.** One load, a five shot group at 100 yards and another at 300, each on its own load sheet with the distance on the block. |
| 30 | No | **R, then home.** A store-bought target from request 58, shot (count written), scanned; then marked by hand on both phones at the phone sitting, with request 9. |
| 2 | No: needs a change to the surface model first | Home, later: one stapled, curled sheet photographed three times. |
| 3 | No: 4 false marks left on the corpus after entries 415 and 434, none with a cause general enough to change detection for | Nothing more to shoot. |
| 5, point 2 | Cannot be met on `shotGroups`' own series | Nothing. |
| 9, 10 | No: a person timed | Home, at the computer: two minutes with the wrong-bull scan, keyboard alone. |
| 14 | No | Home: one sheet printed with GroupLab's own Print on Windows, scanned at 600 dpi. |
| 18 | No | The support page's address, when there is one. |
| 19 | No | Home: a volunteer pack printed, bull 1 to bull 5 measured with a ruler. |
| 27 | Yes, on the emulator (entry 537) | Nothing. |
| 28 | No | Home or phone sitting: a sheet printed from the phone's Targets screen, scanned. |
| 29 | Two of three, on the emulator (above) | One start of the copy from Google Play on a real phone (entry 537). |
| 17 | No gate | Nothing. |

## The checklist: material still needed, one list for one sitting

Entry 342 item 4: one list, ordered by how many of the 31 each piece of material would prove, then by how little it takes. Where it is
done is in brackets. Nothing in it can be settled without Alan: every line needs paper shot, printed or photographed, or a person timed.

1. **A sheet shot in a known order with its Garmin Xero string recorded**, the order written down: proves 20 and 24, and checks the
   pairing the Xero's own timing now proposes (entry 342) against the truth. (Range, then the scanner.)
2. **A sheet with two shots through one hole** somewhere on it, the count written down: proves 4, and 13 on paper. (Range.)
3. **A shot GroupLab sheet**, kept from the next range trip (the dominus-k sheet is gone, entry 412), scanned at 600 dpi, then taped flat
   and photographed with the main lens square, at about 20 degrees and at about 35 degrees: proves 1 and 12. (Range, then home.)
4. **Two minutes with the wrong-bull scan**: correct its misassignments with the keyboard alone, detailed logging on: proves 9 and 10.
   (Home, at the computer.)
5. **A shot store-bought target**, scanned and photographed, then marked by hand on both phones: proves 30 with request 9, and gives the
   recognition of entries 340 and 341 its first shot sheet (request 58). (Range, home, the phone sitting.)
6. **A doubles sheet**: two shots on chosen bulls on purpose: proves 11. (Range.)
7. **A ladder sheet**: five or more loads, a few bulls each: proves 8. (Range.)
8. **One load shot at 100 yd and at 300 yd**, a group at each: proves 25. (Range.)
9. **One sheet printed with GroupLab's own Print** on Windows, then scanned at 600 dpi: proves 14. (Home.)
10. **A volunteer pack printed**, its bull 1 to bull 5 distance measured with a ruler: proves 19. (Home.)
11. **A capture on the iPhone and on the iPad** of a shot sheet that has a scan: proves 26 on Apple's phones. (Phone sitting.)
12. **Nothing now**: a session shared from a phone and opened on the desktop is proven on the emulator (27, entry 537).
13. **A sheet printed from the phone's Targets screen**, then scanned: proves 28. (Phone sitting.)
14. **GroupLab installed from Google Play and started** on one phone: proves 29. (On the phone.)
15. **One stapled, curled sheet photographed three times**, once the surface model has been changed: proves 2. (Home, later.)
16. **The support page's address**, when there is one: proves 18.
17. **Two real devices on one cloud folder** for a few weeks, one of them away for some days: proves Phase 7's sync, its side by side and
    its tidying of old change files (entry 464), which the README marks built, not proven and which is outside the 31. (Home.)

Every sheet from the range is also scanned at 600 dpi, which is what lets each one be measured against its own photographs. Item 3
needs a change to detection rather than more material (197 of 198 holes, 2 false marks), item 31's gate is written and met (entry 388),
and items 5, 6, 7, 8, 15, 16, 17, 21, 22 and 23 need nothing more from Alan (question 79 asks planning about the written gates
found met): 16 is met, its report's zero verdict the screen's on generated sessions and on Alan's own (entry 410), 17 has no gate, and point 2 of 5 cannot be met on `shotGroups`' own
series.
