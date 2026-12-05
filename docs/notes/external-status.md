# Apple's and Microsoft's stores, as the scheduled checks last saw them

Written by scripts/status-note.py from the testflight and store status workflows (entries 335 and 336), only when a state changes. Both sessions read it at the start of a run; anything here that needs Alan goes into for-alan.md the same day.

<!-- status:testflight -->
## TestFlight, 2026-12-04 06:18 UTC

- Both groups have build 254.
- Apple approved Mac build 252 for Mac testers, who can install it; Alan copies the public link from App Store Connect (Apps, GroupLab, TestFlight, Mac testers, Public Link). The link is never written here.
<!-- /status:testflight -->

<!-- status:app-store -->
## The App Store version, 2026-12-04 20:13 UTC

- App Store version 1.0.254 (build 254): released on the App Store.
- The App Store page: https://apps.apple.com/app/id6817635137
- App Store, iPhone and iPad: nothing newer to submit; on the App Store: version 1.0.254.
- App Store, Mac: version 1.0.248 (build 248) is waiting for review; build 252 waits until the review ends.
<!-- /status:app-store -->

<!-- status:store -->
## The Microsoft Store, 2026-12-04 20:51 UTC

- Microsoft Entra gave the Store API a token: HTTP 200.
- The Store login works: the Store API answered 200 and the product is named GroupLab. Nothing was submitted.
- Published in the Store: yes.
- No submission is waiting on Microsoft.
<!-- /status:store -->

<!-- status:store-submission -->
## store-submission, 2026-12-03 14:54 UTC

- The Store submission of grouplab-win-x64.msix, 93628447 bytes
- Submission 1152921505702585850: PreProcessing.
<!-- /status:store-submission -->

<!-- status:store-search -->
## store-search, 2026-10-06 00:04 UTC

- Store search for GroupLab: found
<!-- /status:store-search -->

<!-- status:play -->
## Google Play production, 2026-12-04 06:17 UTC

- Production, 2026-12-04: blocked: Google refused it (HTTP 400: {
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
