# Apple's and Microsoft's stores, as the scheduled checks last saw them

Written by scripts/status-note.py from the testflight and store status workflows (entries 335 and 336), only when a state changes. Both sessions read it at the start of a run; anything here that needs Alan goes into for-alan.md the same day.

<!-- status:testflight -->
## TestFlight, 2026-12-15 07:21 UTC

- Build 275 for Public Beta: waiting for beta review, review waiting for review.
- Both groups have build 273.
- GroupLab Team also has build 275, 274, newer than Public Beta's; it was added by hand and is left there.
- Mac build 275 for Mac testers: waiting for beta review, review waiting for review.
- Apple approved Mac build 272 for Mac testers, who can install it; Alan copies the public link from App Store Connect (Apps, GroupLab, TestFlight, Mac testers, Public Link). The link is never written here.
<!-- /status:testflight -->

<!-- status:app-store -->
## The App Store version, 2026-12-15 07:21 UTC

- App Store version 1.0.272 (build 272): waiting for review.
- The App Store page: https://apps.apple.com/app/id6817635137
- On the App Store now: version 1.0.261; TestFlight stays the way in.
- App Store, iPhone and iPad: version 1.0.272 (build 272) is waiting for review; build 274 waits until the review ends.
- App Store, iPhone and iPad: build 275 stay on TestFlight only: they compile GroupLab's own code ahead of time, and none goes to App Review until Alan has tried one on a real iPhone or iPad and said it is fine (question 121, compile-all.json).
- App Store, Mac: version 1.0.263 (build 263) is waiting for review; build 275 waits until the review ends.
<!-- /status:app-store -->

<!-- status:store -->
## The Microsoft Store, 2026-12-15 13:57 UTC

- Microsoft Entra gave the Store API a token: HTTP 200.
- The Store login works: the Store API answered 200 and the product is named GroupLab. Nothing was submitted.
- Published in the Store: yes.
- The Store carries package version 1.0.275.0.
- No submission is waiting on Microsoft.
<!-- /status:store -->

<!-- status:store-submission -->
## store-submission, 2026-12-15 07:05 UTC

- The Store submission of grouplab-win-x64.msix, 93721269 bytes
- Submission 1152921505702714984: Certification.
<!-- /status:store-submission -->

<!-- status:store-search -->
## store-search, 2026-10-06 00:04 UTC

- Store search for GroupLab: found
<!-- /status:store-search -->

<!-- status:play -->
## Google Play production, 2026-12-16 05:29 UTC

- Production, 2026-12-16: blocked: Google refused it (HTTP 400: {
-   "error": {
-     "code": 400,
-     "message": "Precondition check failed.",
-     "status": "FAILED_PRECONDITION"
-   }
- }
- ). It goes by itself the first night Google allows it.
<!-- /status:play -->

## Google Play production application, written by hand (request 125, not a status block)

- Applied for in Play Console on 2026-12-03 at 10:04 UTC (request 119).
- Declined by Google on 2026-12-04: "More testing required to access Google Play production. Testers were not engaged with your app
  during your closed test, or you did not follow testing best practices, which may include gathering and acting on user feedback
  through updates. Before applying again, test your app using closed testing for an additional 14 days with real testers."
- Apply again no earlier than 2026-12-18, with at least 12 testers opted in throughout (request 125). The block above keeps saying
  "Precondition check failed" after each nightly until Google approves; that is expected.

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
