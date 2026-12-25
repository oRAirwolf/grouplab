#!/usr/bin/env bash
# Request 106 as one paste into Oracle Cloud Shell (NOTES-FROM-PLANNING.md entry 531): a user that can only list the volumes and
# read the boot volume backups, its key, and the five secrets the Monday look needs (.github/workflows/oracle-backups.yml). Alan runs it; Code cannot.
# It makes one user, one group, one policy and one key, all named here, and changes nothing else. The private key exists only in this run's
# temporary folder and in GitHub's secret; it is never printed. If Oracle wants an email address for the user it is asked for here, given to
# Oracle and kept nowhere else. Run again it uses what is there and replaces the key.
#   bash oracle-reader.sh          makes them
#   bash oracle-reader.sh undo     takes all four away again, and the five secrets
set -uo pipefail
NAME=grouplab-backup-reader
GROUP=BackupReaders
here=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d) || exit 1
trap 'rm -rf "$work"' EXIT
umask 077
. "$here/github-cli.sh"
tenancy="${OCI_TENANCY:-}"
region="${OCI_REGION:-}"
[ -n "$tenancy" ] && [ -n "$region" ] || stop "this is not Oracle Cloud Shell: open it from the console's top bar and paste there"

id_of() { oci iam "$1" list --all --compartment-id "$tenancy" --name "$2" --query 'data[0].id' --raw-output 2> /dev/null | grep '^ocid1' || true; }
keys_of() { oci iam user api-key list --user-id "$1" --query 'data[].fingerprint | join(`\n`, @)' --raw-output 2> /dev/null | grep ':' || true; }

user=$(id_of user "$NAME"); group=$(id_of group "$GROUP"); policy=$(id_of policy "$NAME")

if [ "${1:-}" = undo ]; then
  github_cli
  [ -z "$policy" ] || oci iam policy delete --policy-id "$policy" --force || stop "the policy was not deleted"
  if [ -n "$user" ]; then
    for f in $(keys_of "$user"); do oci iam user api-key delete --user-id "$user" --fingerprint "$f" --force || stop "a key was not deleted"; done
    [ -z "$group" ] || oci iam group remove-user --user-id "$user" --group-id "$group" --force > /dev/null 2>&1
    oci iam user delete --user-id "$user" --force || stop "the user was not deleted"
  fi
  [ -z "$group" ] || oci iam group delete --group-id "$group" --force || stop "the group was not deleted"
  for n in OCI_USER OCI_TENANCY OCI_FINGERPRINT OCI_REGION OCI_KEY; do gh secret delete "$n" -R "$REPO" > /dev/null 2>&1; done
  echo "OK: the user, its key, the group, the policy and the five secrets are gone"
  exit 0
fi

github_cli
if [ -z "$user" ]; then
  about="Reads the list of boot volume backups for GroupLab's weekly check"
  if ! user=$(oci iam user create --name "$NAME" --description "$about" --query data.id --raw-output 2> "$work/user"); then
    # A tenancy with identity domains makes no user without an email (request 106, 2026-12-24: "The primary email must be specified").
    grep -qi email "$work/user" || { cat "$work/user" >&2; stop "Oracle did not make the user; its words are above"; }
    echo "Oracle wants an email address for the new user. Use one of yours that no Oracle user has; name+oracle@gmail.com reaches name@gmail.com."
    printf 'Email: '
    read -r email < /dev/tty || stop "no email address was read"
    case "$email" in *?@?*.?*) ;; *) stop "that is not an email address; paste the line again" ;; esac
    user=$(oci iam user create --name "$NAME" --description "$about" --email "$email" --query data.id --raw-output) \
      || stop "Oracle did not make the user; its words are above"
  fi
  [ -n "$user" ] || stop "Oracle gave no name for the user it made; paste the line again"
fi
if [ -z "$group" ]; then
  group=$(oci iam group create --name "$GROUP" --description "May list volumes and read boot volume backups, nothing else" --query data.id --raw-output) \
    && [ -n "$group" ] || stop "Oracle did not make the group; its words are above"
fi
# It signs in with its key and nothing else: no console password, tokens, or other credentials.
oci iam user update-user-capabilities --user-id "$user" --can-use-api-keys true --can-use-console-password false --can-use-auth-tokens false \
  --can-use-smtp-credentials false --can-use-db-credentials false --can-use-customer-secret-keys false \
  --can-use-o-auth2-client-credentials false > /dev/null || stop "the user's other ways to sign in were not turned off; Oracle's words are above"
# Already in the group is not a fault.
oci iam group add-user --user-id "$user" --group-id "$group" > "$work/add" 2>&1 || grep -qiE "already|exists|409" "$work/add" || stop "the user was not put in the group"
# Listing boot volume backups also asks for "inspect volumes" (Oracle's policy reference, Block Volume); without it the look was refused.
may="[\"Allow group $GROUP to read boot-volume-backups in tenancy\", \"Allow group $GROUP to inspect volumes in tenancy\"]"
if [ -z "$policy" ]; then
  oci iam policy create --compartment-id "$tenancy" --name "$NAME" --description "GroupLab's weekly look at the backups" \
    --statements "$may" > /dev/null || stop "Oracle did not make the policy; its words are above"
else
  oci iam policy update --policy-id "$policy" --statements "$may" --version-date "" --force > /dev/null \
    || stop "Oracle did not change the policy; its words are above"
fi
openssl genrsa -out "$work/key.pem" 2048 2> /dev/null && openssl rsa -in "$work/key.pem" -pubout -out "$work/public.pem" 2> /dev/null || stop "no key was made"
old=$(keys_of "$user")
fingerprint=$(oci iam user api-key upload --user-id "$user" --key-file "$work/public.pem" --query data.fingerprint --raw-output) \
  && [ -n "$fingerprint" ] || stop "Oracle did not take the key; its words are above"
printf '%s' "$user" | secret OCI_USER || exit 1
printf '%s' "$tenancy" | secret OCI_TENANCY || exit 1
printf '%s' "$fingerprint" | secret OCI_FINGERPRINT || exit 1
printf '%s' "$region" | secret OCI_REGION || exit 1
secret OCI_KEY < "$work/key.pem"
for f in $old; do oci iam user api-key delete --user-id "$user" --fingerprint "$f" --force > /dev/null || echo "An older key of this user's was not removed."; done
echo "OK: five secrets set; the key is in GitHub only. Say 'request 106 done'."
