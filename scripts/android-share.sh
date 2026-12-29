#!/usr/bin/env bash
# NOTES-FROM-PLANNING.md entry 537 section 3, docs/PROOF-CHECKLIST.md row 27: a session shared from the phone, carried to the computer.
# GroupLab Dev reads the sample sheet on the emulator and its own Share this session is pressed; Android's share sheet must open, and the
# file offered to it is copied off, with how many shots the phone says it holds. The workflow then opens that file in the computer's own window
# (tests/GroupLab.App.Tests, SessionFileTests.ASessionSharedFromARunningPhoneOpensInTheWindow). Every wait is bounded.
#
# Usage: android-share.sh <GroupLab Dev APK for x86_64> <output folder>. Needs adb on the path and one emulator attached.
set -uo pipefail

APK=${1:?the APK}
OUT=${2:?the output folder}
PKG=org.grouplab.app.dev
EXTRA=org.grouplab.test.scenario
NAME=phone-share.json
HERE=$(cd "$(dirname "$0")/.." && pwd)
mkdir -p "$OUT"
stop() { adb logcat -d > "$OUT/logcat.txt" 2>&1 || true; echo "::error::$1"; exit 1; }

adb wait-for-device
adb shell 'while [ "$(getprop sys.boot_completed)" != "1" ]; do sleep 2; done'
adb shell svc power stayon true || true
adb shell input keyevent 82 || true
adb shell settings put global hide_error_dialogs 1 || true
adb install -r -g "$APK" > "$OUT/install.log" 2>&1 || { cat "$OUT/install.log"; stop "GroupLab Dev did not install on the emulator"; }
COMPONENT=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$PKG" | tr -d '\r' | tail -1)

put() {
  adb push "$1" "/data/local/tmp/$2" > /dev/null
  adb shell chmod 644 "/data/local/tmp/$2"
  adb shell run-as "$PKG" sh -c "'mkdir -p files/scenario; cp /data/local/tmp/$2 files/scenario/$2'"
  adb shell rm -f "/data/local/tmp/$2"
}

# The sample sheet at 300 dpi, as the sweep reads it; its consent is in samples/PROVENANCE.md.
python3 -c "import PIL" 2> /dev/null || python3 -m pip install --quiet --user pillow > /dev/null 2>&1 || true
python3 - "$HERE/samples/gl-cf25-ltr-d-25-shots-600-dpi.png" /tmp/share-sample.png <<'PY'
import sys
from PIL import Image
image = Image.open(sys.argv[1])
image.resize((image.width // 2, image.height // 2), Image.LANCZOS).save(sys.argv[2], dpi=(300, 300))
PY

adb shell am force-stop "$PKG"
adb shell run-as "$PKG" sh -c "'rm -rf files/scenario cache/shared'"
put /tmp/share-sample.png sample.png
put "$HERE/scripts/scenarios/$NAME" "$NAME"
adb logcat -c || true
adb shell am start -W -n "$COMPONENT" --es "$EXTRA" "$NAME" > "$OUT/start.txt" 2>&1

# The share sheet covers GroupLab, so it is looked for on Android's side, not in the scenario's status.
sheet=""
for _ in $(seq 1 100); do
  sheet=$(adb shell dumpsys activity activities | tr -d '\r' | grep -E 'ResumedActivity' | grep -iE 'chooser|resolver' | head -1)
  [ -n "$sheet" ] && break
  sleep 3
done
adb exec-out screencap -p > "$OUT/share-sheet.png" 2> /dev/null || true
[ -n "$sheet" ] || stop "Share this session was pressed and Android's share sheet did not open"
echo "Android's share sheet: $sheet"

file=$(adb exec-out "run-as $PKG find cache/shared -type f" | tr -d '\r' | head -1)
[ -n "$file" ] || stop "the share sheet opened with no session file behind it"
adb exec-out "run-as $PKG cat '$file'" > "$OUT/shared.${file##*.}"
adb logcat -d -s GroupLab:I > "$OUT/grouplab.log" 2>&1 || true
shots=$(grep -o 'session\.share.*shots=[0-9]*' "$OUT/grouplab.log" | tail -1 | sed 's/.*shots=//')
[ -n "$shots" ] || stop "the phone's log has no session.share line, so there is nothing to hold the file to"
echo "$shots" > "$OUT/shots.txt"
echo "shared from the phone: $(basename "$file"), $(wc -c < "$OUT/shared.${file##*.}") bytes, $shots marks"
adb shell am force-stop "$PKG"
