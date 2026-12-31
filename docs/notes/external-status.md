# Apple's and Microsoft's stores, as the scheduled checks last saw them

Written by scripts/status-note.py from the testflight and store status workflows (entries 335 and 336), only when a state changes. Both sessions read it at the start of a run; anything here that needs Alan goes into for-alan.md the same day.

<!-- status:testflight -->
## TestFlight, 2026-12-31 07:54 UTC

- Build 287 added to Public Beta, with its release notes as What to Test.
- Build 287 submitted for Beta App Review.
- Build 287 for Public Beta: waiting for beta review, review waiting for review.
- Both groups have build 286.
- GroupLab Team also has build 287, newer than Public Beta's; it was added by hand and is left there.
- Mac build 287 added to Mac testers, with its release notes as What to Test.
- Mac build 287 submitted for Beta App Review, for Mac testers only.
- Mac build 287 for Mac testers: waiting for beta review, review waiting for review.
- Apple approved Mac build 286 for Mac testers, who can install it; Alan copies the public link from App Store Connect (Apps, GroupLab, TestFlight, Mac testers, Public Link). The link is never written here.
<!-- /status:testflight -->

<!-- status:app-store -->
## The App Store version, 2026-12-31 07:54 UTC

- App Store version 1.0.287 (build 287): waiting for review.
- The App Store page: https://apps.apple.com/app/id6817635137
- On the App Store now: version 1.0.286; TestFlight stays the way in.
- App Store, iPhone and iPad: build 287 submitted for App Review as version 1.0.287, released by itself once approved.
- App Store, Mac: version 1.0.283 (build 283) is waiting for review; build 287 waits until the review ends.
<!-- /status:app-store -->

<!-- status:store -->
## The Microsoft Store, 2026-12-29 19:58 UTC

- Microsoft Entra gave the Store API a token: HTTP 200.
- The Store login works: the Store API answered 200 and the product is named GroupLab. Nothing was submitted.
- Published in the Store: yes.
- The Store carries package version 1.0.286.0.
- No submission is waiting on Microsoft.
<!-- /status:store -->

<!-- status:store-submission -->
## store-submission, 2026-12-31 06:59 UTC

- The Store submission of grouplab-win-x64.msix, 93864921 bytes
- Submission 1152921505702901376: PreProcessing.
<!-- /status:store-submission -->

<!-- status:store-search -->
## store-search, 2026-10-06 00:04 UTC

- Store search for GroupLab: found
<!-- /status:store-search -->

<!-- status:play -->
## Google Play production, 2026-12-31 06:49 UTC

- Production: nothing sent, production already has version code 287.
<!-- /status:play -->

## Google Play production application, written by hand (request 125, not a status block)

- **First production release sent on 2026-12-26 at 05:28 UTC**: nightly 281, version code 281, taken by Google after Alan's tick (request 132). The
  public page answered 404 a few minutes later.
- **Approved by Google on 2026-12-24**, on Alan's word.
- Applied for in Play Console on 2026-12-03 at 10:04 UTC (request 119).
- Declined by Google on 2026-12-04: "More testing required to access Google Play production. Testers were not engaged with your app
  during your closed test, or you did not follow testing best practices, which may include gathering and acting on user feedback
  through updates. Before applying again, test your app using closed testing for an additional 14 days with real testers."
- Applied for again by Alan in Play Console on 2026-12-23. Play Console checked that at least 12 testers were opted in and showed no
  exact count. Waiting for Google's answer (request 125). The block above keeps saying "Precondition check failed" after each nightly
  until Google approves; that is expected, and the night it stops saying so is the sign that Google has said yes.

## The Mac App Store, 5 December, corrected by hand on 2026-12-06 (not a status block)

- **Apple did not turn down Mac 1.0.248.** The line written here at 15:22 UTC on 5 December ("Apple's App Review turned down GroupLab
  for Mac 1.0.248 (build 248) ...") was GroupLab's own submission step speaking, not Apple. App Store Connect, App Review, shows the
  26 November macOS submission as "Removed", with no message from Apple.
- What happened: at 15:20 UTC (testflight run 47535644613) the step read the Mac version in a turned-down state while its submission was
  still Apple's, moved that version to build 252 and submitted it, which left the 248 submission removed. The new macOS submission,
  1.0.252, has waited for review since 2026-12-05 15:21 UTC and is left exactly as it is.
- Fixed on 2026-12-06 in the submission step: while any review submission is Apple's, nothing on that platform is changed or
  submitted, a turned-down state counts only when the submission shows it rejected, and nothing but Alan's withdraw (requests 121 and
  122) cancels a submission.
