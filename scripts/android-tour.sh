#!/usr/bin/env bash
# NOTES-FROM-PLANNING.md entry 526 section 2.2: the guided demo on a real Android renderer, every step pictured, at several screen sizes,
# densities, text sizes and dark, for the weekly tour audit (.github/workflows/tour-audit.yml). The emulator's screen is set with wm size
# and density, its text size with font_scale and its look with uimode; each pass starts GroupLab Dev with scripts/scenarios/phone-tour.json
# (mobile/GroupLab.Mobile/Dev/Scenario.cs, the demo step with screenshotEach), and copies the pictures back named as the headless audit
# names its own, phone-android--<pass>--NN.png, so scripts/tour-audit.py puts them on a contact sheet beside the headless ones.
# A pass whose demo could not find a step's control, or that GroupLab Dev ended during, fails the run.
#
# Usage: android-tour.sh <GroupLab Dev APK for x86_64> <output folder>. Needs adb on the path and one emulator attached.
set -uo pipefail

APK=${1:?the APK}
OUT=${2:?the output folder}
PKG=org.grouplab.app.dev
EXTRA=org.grouplab.test.scenario
NAME=phone-tour.json
HERE=$(cd "$(dirname "$0")/.." && pwd)
mkdir -p "$OUT/pictures"

adb wait-for-device
adb shell 'while [ "$(getprop sys.boot_completed)" != "1" ]; do sleep 2; done'
adb shell svc power stayon true || true
adb shell input keyevent 82 || true
adb shell settings put global window_animation_scale 0 || true
adb shell settings put global transition_animation_scale 0 || true
adb shell settings put global animator_duration_scale 0 || true
adb shell settings put global hide_error_dialogs 1 || true
adb install -r -g "$APK" > "$OUT/install.log" 2>&1 || { cat "$OUT/install.log"; echo "::error::GroupLab Dev did not install on the emulator"; exit 1; }
COMPONENT=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$PKG" | tr -d '\r' | tail -1)
case "$COMPONENT" in
  "$PKG"/*) ;;
  *) echo "::error::No launcher activity for $PKG ($COMPONENT)"; exit 1 ;;
esac

put() {
  adb push "$1" "/data/local/tmp/$2" > /dev/null
  adb shell chmod 644 "/data/local/tmp/$2"
  adb shell run-as "$PKG" cp "/data/local/tmp/$2" "files/scenario/$2"
  adb shell rm -f "/data/local/tmp/$2"
}

failed=0
# name, pixels across, pixels down, density (160 is one point a pixel), text scale, night. The passes come in on descriptor 3 and every
# adb call reads nothing, because adb shell reads standard input and took the other five passes in the first run (run 48600875956).
while read -r pass width height density text night <&3; do
  [ -n "$pass" ] || continue
  adb shell wm size "${width}x${height}" < /dev/null
  adb shell wm density "$density" < /dev/null
  adb shell settings put system font_scale "$text" < /dev/null
  adb shell cmd uimode night "$night" < /dev/null > /dev/null
  adb shell am force-stop "$PKG" < /dev/null
  adb shell run-as "$PKG" sh -c "'rm -rf files/scenario/results files/scenario/$NAME.ran; mkdir -p files/scenario'" < /dev/null
  put "$HERE/scripts/scenarios/phone-tour.json" "$NAME" < /dev/null
  adb shell am start -W -n "$COMPONENT" --es "$EXTRA" "$NAME" < /dev/null > /dev/null
  start=$(date +%s)
  status=""
  while [ $(( $(date +%s) - start )) -lt 600 ]; do
    status=$(adb exec-out "run-as $PKG cat files/scenario/results/status 2>/dev/null" < /dev/null | tr -d '\r' || true)
    [ "$status" = "done" ] && break
    sleep 3
  done
  echo "$pass: status after $(( $(date +%s) - start )) s: ${status:-none}"
  [ "$status" = "done" ] || { echo "::error::the tour did not finish in the $pass pass"; failed=1; }
  mkdir -p "$OUT/raw/$pass"
  adb exec-out "run-as $PKG find files/scenario/results -type f 2>/dev/null" < /dev/null | tr -d '\r' | while read -r file; do
    [ -n "$file" ] || continue
    adb exec-out "run-as $PKG cat '$file'" < /dev/null > "$OUT/raw/$pass/$(basename "$file")"
  done
  for shot in "$OUT/raw/$pass"/tour-*.png; do
    [ -f "$shot" ] || continue
    step=$(basename "$shot" .png); step=${step#tour-}
    cp "$shot" "$OUT/pictures/phone-android--$pass--$step.png"
  done
  echo "$pass: $(ls "$OUT/raw/$pass" | grep -c '^tour-') pictures"
  if grep -q "not found:" "$OUT/raw/$pass"/results.json 2> /dev/null; then
    echo "::error::the $pass pass: $(grep -o 'not found:[^"]*' "$OUT/raw/$pass/results.json" | head -1)"
    failed=1
  fi
  adb shell am force-stop "$PKG" < /dev/null
done 3<<'PASSES'
small-android-360x640 720 1280 320 1.0 no
small-android-largest-text 720 1280 320 2.0 no
common-android-412x915 1080 2400 420 1.0 no
common-android-dark 1080 2400 420 1.0 yes
android-tablet-800x1280 1600 2560 320 1.0 no
android-tablet-landscape 2560 1600 320 1.0 no
PASSES

adb shell wm size reset || true
adb shell wm density reset || true
adb shell settings put system font_scale 1.0 || true
adb shell cmd uimode night no > /dev/null || true
echo "$(ls "$OUT/pictures" | wc -l) pictures"
exit $failed
