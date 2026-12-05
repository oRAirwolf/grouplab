# Apple's and Microsoft's stores, as the scheduled checks last saw them

Written by scripts/status-note.py from the testflight and store status workflows (entries 335 and 336), only when a state changes. Both sessions read it at the start of a run; anything here that needs Alan goes into for-alan.md the same day.

<!-- status:testflight -->
## TestFlight, 2026-12-05 15:21 UTC

- Build 257 added to Public Beta, with its release notes as What to Test.
- Build 257 submitted for Beta App Review.
- Build 257 for Public Beta: waiting for beta review, review waiting for review.
- Both groups have build 254.
- GroupLab Team also has build 257, 256, 255, newer than Public Beta's; it was added by hand and is left there.
- Apple approved Mac build 252 for Mac testers, who can install it; Alan copies the public link from App Store Connect (Apps, GroupLab, TestFlight, Mac testers, Public Link). The link is never written here.
<!-- /status:testflight -->

<!-- status:app-store -->
## The App Store version, 2026-12-05 15:21 UTC

- App Store version 1.0.255 (build 255): waiting for review.
- The App Store page: https://apps.apple.com/app/id6817635137
- On the App Store now: version 1.0.254; TestFlight stays the way in.
- App Store, iPhone and iPad: version 1.0.255 (build 255) is waiting for review; build 257 waits until the review ends.
- App Store, Mac: build 252 submitted for App Review as version 1.0.252, released by itself once approved.
- Apple's App Review turned down GroupLab for Mac 1.0.248 (build 248). Apple's words are under App Review in App Store Connect; build 252 was submitted in its place.
<!-- /status:app-store -->

<!-- status:store -->
## The Microsoft Store, 2026-12-05 07:46 UTC

- Microsoft Entra gave the Store API a token: HTTP 200.
- The Store login works: the Store API answered 200 and the product is named GroupLab. Nothing was submitted.
- Published in the Store: yes.
- The Store carries package version 1.0.254.0.
- The waiting submission's status: CommitStarted.
<!-- /status:store -->

<!-- status:store-submission -->
## store-submission, 2026-12-05 12:18 UTC

- The Store submission of grouplab-win-x64.msix, 93632930 bytes
- Submission 1152921505702605642: PreProcessing.
<!-- /status:store-submission -->

<!-- status:store-search -->
## store-search, 2026-10-06 00:04 UTC

- Store search for GroupLab: found
<!-- /status:store-search -->

<!-- status:play -->
## Google Play production, 2026-12-05 07:39 UTC

- Production, 2026-12-05: blocked: Google refused it (HTTP 400: {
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
