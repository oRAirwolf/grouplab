#!/usr/bin/env bash
# Request 62: Firebase Test Lab's game loop, rehearsed on an emulator in Test Lab's own order: the files are pushed first, GroupLab Dev is
# installed after them, and it is started with the game loop's action. It must run every step of android/testlab/scenario-1.json, leave its
# results where Test Lab pulls them, and close by itself. .github/workflows/android-emulator.yml runs this before the screen sweep.
#
# Usage: android-testlab.sh <GroupLab Dev APK for x86_64> <output folder>. Needs adb on the path and one emulator attached.
set -uo pipefail

APK=${1:?the APK}
OUT=${2:?the output folder}
PKG=org.grouplab.app.dev
PUSHED=/data/local/tmp/grouplab-testlab-
RESULTS=/sdcard/Android/data/$PKG/files/testlab-results
HERE=$(cd "$(dirname "$0")/.." && pwd)
PHONE=emulator-34-en-portrait
mkdir -p "$OUT/$PHONE"

adb wait-for-device
adb shell 'while [ "$(getprop sys.boot_completed)" != "1" ]; do sleep 2; done'
adb shell svc power stayon true || true
adb shell input keyevent 82 || true
adb uninstall "$PKG" > /dev/null 2>&1 || true
adb push "$HERE/android/testlab/scenario-1.json" "${PUSHED}scenario-1.json" > /dev/null
adb push "$HERE/samples/gl-cf25-ltr-d-25-shots-600-dpi.png" "${PUSHED}sample.png" > /dev/null
adb install -g "$APK" > "$OUT/install.log" 2>&1 || { cat "$OUT/install.log"; echo "::error::GroupLab Dev did not install on the emulator"; exit 1; }
adb logcat -c || true
adb shell am start -a com.google.intent.action.TEST_LOOP -t application/javascript -p "$PKG" --ei scenario 1

closed=no
for _ in $(seq 1 180); do
  sleep 5
  # Closed is its screen gone, as Test Lab sees it; the process may stay a while.
  [ "$(adb shell dumpsys activity activities | grep -c "ActivityRecord.*$PKG/")" = 0 ] && { closed=yes; break; }
done
adb logcat -d > "$OUT/logcat.txt" 2>&1 || true
adb shell ls -laR "$RESULTS" > "$OUT/on-the-phone.txt" 2>&1 || true
adb pull "$RESULTS" "$OUT/$PHONE/" > "$OUT/pull.log" 2>&1 || { echo "the results could not be pulled:"; tail -3 "$OUT/pull.log"; head -5 "$OUT/on-the-phone.txt"; }
adb shell rm -f "${PUSHED}scenario-1.json" "${PUSHED}sample.png" || true

echo "model=emulator,version=34,locale=en,orientation=portrait" > "$OUT/devices.txt"
python3 "$HERE/scripts/testlab-results.py" "$OUT" "$OUT/devices.txt" > "$OUT/verdict.md"
status=$?
cat "$OUT/verdict.md"
[ -n "${GITHUB_STEP_SUMMARY:-}" ] && cat "$OUT/verdict.md" >> "$GITHUB_STEP_SUMMARY"
if [ "$status" != 0 ]; then grep -aE " GroupLab *:" "$OUT/logcat.txt" | tail -40; echo "::error::Test Lab's game loop did not run the scenario"; fi
if [ "$closed" != yes ]; then echo "::error::GroupLab Dev did not close by itself, which is how a game loop ends"; status=1; fi
exit $status
