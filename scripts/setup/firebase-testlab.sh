#!/usr/bin/env bash
# Request 62 as one paste into Google Cloud Shell (NOTES-FROM-PLANNING.md entry 531): a Firebase project of its own for Test Lab on the free
# plan, an account that can act in that project and nowhere else, and the secret and variable .github/workflows/testlab.yml waits for. Alan runs it.
# The account is Editor there, because Google's own results bucket takes a run from nobody less, and a bucket of ours needs billing.
# No billing account is attached, so nothing can be charged. The key exists only in this run's temporary folder and in GitHub's secret.
#   bash firebase-testlab.sh          makes them
#   bash firebase-testlab.sh undo     deletes the project (Google keeps it 30 days, then it is gone) and the secret and variable
set -uo pipefail
here=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d) || exit 1
trap 'rm -rf "$work"' EXIT
umask 077
. "$here/github-cli.sh"
command -v gcloud > /dev/null || stop "this is not Google Cloud Shell: open https://shell.cloud.google.com and paste there"
project=$(gcloud projects list --filter="name=grouplab-testlab AND lifecycleState=ACTIVE" --format="value(projectId)" | head -1)

if [ "${1:-}" = undo ]; then
  github_cli
  [ -z "$project" ] || gcloud projects delete "$project" --quiet || stop "the project was not deleted"
  gh secret delete FIREBASE_TESTLAB_KEY -R "$REPO" > /dev/null 2>&1
  gh variable delete FIREBASE_PROJECT_ID -R "$REPO" > /dev/null 2>&1
  echo "OK: the project, the secret and the variable are gone"
  exit 0
fi

github_cli
if [ -z "$project" ]; then
  project="grouplab-testlab-$(od -An -N3 -tx1 /dev/urandom | tr -d ' ')"
  gcloud projects create "$project" --name=grouplab-testlab || stop "Google did not make the project; its words are above"
fi
gcloud services enable firebase.googleapis.com testing.googleapis.com toolresults.googleapis.com iam.googleapis.com --project "$project" \
  || stop "the services were not switched on; its words are above"
code=$(curl -s -o "$work/said" -w '%{http_code}' -X POST -H "Authorization: Bearer $(gcloud auth print-access-token)" -H "x-goog-user-project: $project" \
  -H "Content-Type: application/json" -d '{}' "https://firebase.googleapis.com/v1beta1/projects/$project:addFirebase")
# 409: it is a Firebase project already. 403: Firebase's terms were never accepted, which only the console can do.
case "$code" in
  200|409) ;;
  403) stop "open https://console.firebase.google.com once, accept its terms, choose Add project and pick $project, then paste this again" ;;
  *) stop "Firebase was not added to the project (answer $code)" ;;
esac
account="grouplab-ci@$project.iam.gserviceaccount.com"
gcloud iam service-accounts describe "$account" --project "$project" > /dev/null 2>&1 \
  || gcloud iam service-accounts create grouplab-ci --display-name="GroupLab CI" --project "$project" || stop "the account was not made"
for role in roles/editor; do
  done=""
  # A new account takes a few seconds to be known.
  for _ in 1 2 3 4 5 6; do
    gcloud projects add-iam-policy-binding "$project" --member="serviceAccount:$account" --role="$role" --condition=None > /dev/null 2> "$work/role" && done=yes && break
    sleep "${WAIT:-5}"
  done
  [ -n "$done" ] || { cat "$work/role"; stop "$role was not given"; }
done
gcloud iam service-accounts keys create "$work/key.json" --iam-account="$account" --project "$project" > /dev/null 2>&1 || stop "no key was made"
secret FIREBASE_TESTLAB_KEY < "$work/key.json"
gh variable set FIREBASE_PROJECT_ID -R "$REPO" --body "$project" > /dev/null || stop "GitHub did not take FIREBASE_PROJECT_ID"
echo "OK: Test Lab is ready, on the free plan with no billing. Say 'request 62 done'."
