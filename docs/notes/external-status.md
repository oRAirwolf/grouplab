# Apple's and Microsoft's stores, as the scheduled checks last saw them

Written by scripts/status-note.py from the testflight and store status workflows (entries 335 and 336), only when a state changes. Both sessions read it at the start of a run; anything here that needs Alan goes into for-alan.md the same day.

<!-- status:testflight -->
## TestFlight, 2026-12-12 04:59 UTC

- Build 268 added to Public Beta, with its release notes as What to Test.
- Build 268 submitted for Beta App Review.
- Build 268 for Public Beta: waiting for beta review, review waiting for review.
- Both groups have build 267.
- GroupLab Team also has build 268, newer than Public Beta's; it was added by hand and is left there.
- Apple approved Mac build 263 for Mac testers, who can install it; Alan copies the public link from App Store Connect (Apps, GroupLab, TestFlight, Mac testers, Public Link). The link is never written here.
<!-- /status:testflight -->

<!-- status:app-store -->
## The App Store version, 2026-12-12 04:59 UTC

- App Store version 1.0.261 (build 261): rejected by App Review.
- The App Store page: https://apps.apple.com/app/id6817635137
- On the App Store now: version 1.0.257; TestFlight stays the way in.
- Apple's App Review turned down GroupLab 1.0.261 (build 261). Apple's own words are under App Review in App Store Connect, which this check cannot read; the planning session copies them into for-alan.md. TestFlight goes on as before.
- App Store, iPhone and iPad: Apple's App Review turned down GroupLab for iPhone and iPad 1.0.261 (build 261) (REJECTED). Nothing was changed or submitted, so it can still be answered: read Apple's message under App Review in App Store Connect and, if Apple offers to approve it as a bug fix or the issue is only the listing, reply to Apple there first. A newer build goes in only on your word: "put the next build in for iPhone 1.0.261" (request 126).
- App Store, Mac: Apple's App Review turned down GroupLab for Mac 1.0.252 (build 252) (REJECTED). Nothing was changed or submitted, so it can still be answered: read Apple's message under App Review in App Store Connect and, if Apple offers to approve it as a bug fix or the issue is only the listing, reply to Apple there first. A newer build goes in only on your word: "put the next build in for Mac 1.0.252" (request 126).
<!-- /status:app-store -->

<!-- status:store -->
## The Microsoft Store, 2026-12-11 15:06 UTC

- Microsoft Entra gave the Store API a token: HTTP 200.
- The Store login works: the Store API answered 200 and the product is named GroupLab. Nothing was submitted.
- Published in the Store: yes.
- The Store carries package version 1.0.266.0.
- No submission is waiting on Microsoft.
<!-- /status:store -->

<!-- status:store-submission -->
## store-submission, 2026-12-11 18:08 UTC

- The Store submission of grouplab-win-x64.msix, 93691528 bytes
- Submission 1152921505702681587: PreProcessing.
<!-- /status:store-submission -->

<!-- status:store-search -->
## store-search, 2026-10-06 00:04 UTC

- Store search for GroupLab: found
<!-- /status:store-search -->

<!-- status:play -->
## Google Play production, 2026-12-12 04:58 UTC

- Production, 2026-12-12: blocked: Google refused it (HTTP 400: {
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
