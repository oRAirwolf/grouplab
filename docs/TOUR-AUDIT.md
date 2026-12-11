# The guided demo's audit

NOTES-FROM-PLANNING.md entry 526. Walk me through a demo is checked step by step on every platform, at every size, scale, text size
and look in `tests/tour-matrix.json`, and every week by `.github/workflows/tour-audit.yml`.

## The matrix

`tests/tour-matrix.json` lists the combinations, one list for the computer and one for the phone. Each has a size in points, a scale,
and where wanted the largest text size, the dark look, a step to start from (as a tour resumed part way), and a change of size at a step
(a window made smaller, moved to another screen, a foldable opened or closed, a phone turned).

- **The computer:** the smallest window GroupLab allows, the common laptop and desktop sizes at 100 to 200 percent, a 4K screen at 100
  percent, the Mac's Retina screens, Linux at 1x and 2x, the largest text, dark, a tour resumed at step 6, a window made smaller at step 5
  and one moved to a 150 percent screen at step 8.
- **The phone:** small and common Android phones, the Fold's outer and inner screens and both changes between them during a tour, Android
  tablets both ways up, the smallest and the common and the largest iPhones, an iPhone turned at step 3, the iPad mini and the largest iPad
  both ways up, the largest text, dark, and a tour resumed at step 7.

Ordinary CI walks the combinations marked `ci` (the smallest, a common and the largest on each platform, and the smallest at the largest
text) inside the App and Mobile suites, so a change that breaks the tour fails before it ships. `GROUPLAB_TOUR_AUDIT=full` walks them all.

## The checks

`tests/Shared/TourAudit.cs`, at every step of every combination:

- a. the step's control is on the screen and not cut by the edge of the panel it shows in;
- b. nothing else is drawn over it;
- c. the outline is round the control (cut only where the card begins, round a control too tall to sit beside);
- d. the card is wholly on the screen, not over the outline, and scrolls only at the largest text size;
- e. the step's number is on the screen, not on the card, and fits its badge;
- f. the card's pointer is on the edge that faces the outline;
- g. nothing in the card is cut off or overlaps (the layout audit every screen has);
- h. the card says which step of how many;
- i. every on-screen name the step's words use is on that screen as written. A test holds every capitalized name in the words to a list,
  so a new name is checked from the day it is written.

A finding the matrix lists under `known` for a combination, with why, is reported every week and fails nothing. Each is a look question
that is Alan's to answer (below).

## What the first audit found and fixed, 2026-12-10

- **The computer's printing step** outlined nothing at most sizes: Open to print sits under the sheet chosen in a list that scrolls, and
  was out of view. The step now brings it into view.
- **The computer's step number** was cut at the largest text size; its badge now grows with the number, and it moves to a corner of the
  outline the card leaves clear.
- **The computer's card in a cramped window** sat at the bottom over the part it described where a narrower card fits beside it; it now
  narrows, by the text size chosen, so its buttons always fit.
- **The computer's card at the bottom** pointed up at nothing when its part was beside it; it now points sideways at it.
- **The phone's card** now fits the smaller screens, outlines only the part of a long control left in view, asks once for a control to be
  scrolled into view with room for the card, and finds its place again after the screen changes size.
- **The words**, read as a new user would through docs-sonnet: five steps now say more plainly what is on the screen (phone steps 1, 10,
  11 and 13, computer step 11).
- **The audit itself:** the phone's dark combinations were first drawn half dark, because the phone's colors follow the application's look
  and not a window's; the walk now sets the look as the system does.

## Which combinations a real renderer draws

Every combination is drawn by Skia headless, with GroupLab's own fonts, on the machine running the tests. The weekly workflow also draws
the computer's tour on Windows, macOS and Linux runners, and the phone's on the Android emulator at six sizes, text sizes and looks
(`scripts/android-tour.sh`, `scripts/scenarios/phone-tour.json`). The iPhone simulator draws the same scenario in `ios-app.yml`, which
every nightly starts, as the iPhone is set and at the largest text size, and the weekly run collects the newest of those pictures.

## Each week

The workflow uploads every picture and one contact sheet per platform (`scripts/tour-audit.py`), compares the pictures with last week's
accepted set, and opens or updates one issue labelled `tour-audit`, even when every check passed. Code looks at the pictures that changed
or failed, fixes what is wrong, and closes the issue (CLAUDE.md, the weekly tour audit).

## Alan's answers, 2026-12-10

The three DESIGN NEEDED questions of the first audit, answered and built:

- **A phone held sideways (B):** a slim card, the step's words beside its count, End the tour and Next as an arrow, with no title (a
  screen reader still hears it); beside a whole page it keeps two touch heights of the page in view rather than three. The matrix's
  `small Android, held sideways` walks it in CI.
- **The smallest phones (B):** Next and End the tour side by side wherever both fit at their own width, one above the other where they do
  not (the largest text). The small Android's and the iPhone SE's known findings went with it.
- **The tours' steps (C):** the phone takes the computer's order where the screens offer the same thing (Fix a hole before the figures,
  Targets before Ballistics), its Shots and Each shot are one step as on the computer, and a step only one platform needs stays: twelve
  steps on the phone, thirteen on the computer. `Entry526AnswersTests` holds all three.
