#!/usr/bin/env bash
# Entry 534 item 4, error report 99: GroupLab closed on a person's Android phone in the 30 seconds after they opened Check your printer. This
# tries to make that happen on an emulator, one cause a round: the page opened as they opened it (scripts/scenarios/phone-printer-check.json),
# then left alone, a phone short of memory, the screen turned, the look, text size and language changed, taps and typing, GroupLab sent to the
# background and brought back. After each round it asks whether the same process is still running, and where it is not, starts GroupLab Dev
# again and keeps what Android says of the ending, GroupLab's own app.ended line, and Android's crash log. The last two rounds end GroupLab on
# purpose, by a swipe from the recent apps and by Android taking its memory back, to show what each looks like in the log.
#
# Usage: android-printer-check.sh <GroupLab Dev APK for x86_64> <output folder>. Needs adb on the path and one emulator attached.
# .github/workflows/android-emulator.yml runs it alone when only_printer_check is chosen. It fails only when GroupLab closed in a round
# that did not close it on purpose.
set -uo pipefail

APK=${1:?the APK}
OUT=${2:?the output folder}
PKG=org.grouplab.app.dev
EXTRA=org.grouplab.test.scenario
OPEN=phone-printer-check.json
HERE=$(cd "$(dirname "$0")/.." && pwd)
mkdir -p "$OUT"

adb wait-for-device
adb shell 'while [ "$(getprop sys.boot_completed)" != "1" ]; do sleep 2; done'
adb shell svc power stayon true || true
adb shell input keyevent 82 || true
adb shell settings put global hide_error_dialogs 1 || true
adb install -r -g "$APK" > "$OUT/install.log" 2>&1 || { cat "$OUT/install.log"; echo "::error::GroupLab Dev did not install on the emulator"; exit 1; }
COMPONENT=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$PKG" | tr -d '\r' | tail -1)
case "$COMPONENT" in "$PKG"/*) ;; *) echo "::error::No launcher activity for $PKG ($COMPONENT)"; exit 1 ;; esac

pid() { adb shell pidof "$PKG" | tr -d '\r'; }
status() { adb exec-out "run-as $PKG cat files/scenario/results/status 2>/dev/null" | tr -d '\r' || true; }
# An emulator that went down in the middle leaves zero bytes in the file, which make grep call it binary and find nothing.
applog() { adb exec-out "run-as $PKG find . -name 'grouplab-*.log' -exec cat {} +" 2> /dev/null | tr -d '\r\000'; }
booted() { adb shell cat /proc/sys/kernel/random/boot_id | tr -d '\r'; }

# A fresh start with the page open, or a failure said.
open_page() {
  adb shell am force-stop "$PKG"
  adb shell run-as "$PKG" sh -c "'rm -rf files/scenario; mkdir -p files/scenario'"
  adb push "$HERE/scripts/scenarios/$OPEN" "/data/local/tmp/$OPEN" > /dev/null
  adb shell chmod 644 "/data/local/tmp/$OPEN"
  adb shell run-as "$PKG" sh -c "'cp /data/local/tmp/$OPEN files/scenario/$OPEN'"
  adb logcat -c || true
  adb shell am start -W -n "$COMPONENT" --es "$EXTRA" "$OPEN" > "$OUT/start.txt" 2>&1
  for _ in $(seq 1 40); do [ "$(status)" = done ] && break; sleep 2; done
  [ "$(status)" = done ] && [ -n "$(pid)" ] || return 1
  # GroupLab writes its log every two seconds.
  for _ in 1 2 3 4 5; do sleep 2; applog | grep "$(date -u +%Y-%m-%d)" | tail -40 | grep -q "printer.check" && return 0; done
  return 1
}

left_alone() { sleep 180; }
trimmed() { for level in RUNNING_MODERATE RUNNING_LOW RUNNING_CRITICAL; do adb shell am send-trim-memory "$PKG" "$level"; sleep 15; done; }
# The phone's memory filled by other programs, 150 MB at a time, until Android has under 300 MB to give or has closed GroupLab, then held a
# minute. All at once took the emulator itself down (the first run, 52094239139), which says nothing about GroupLab.
short_of_memory() {
  local was; was=$(pid)
  available() { adb shell cat /proc/meminfo | grep MemAvailable | tr -dc '0-9'; }
  echo "available at first: $(( $(available) / 1024 )) MB"
  for n in $(seq 1 30); do
    adb shell "timeout 150 sh -c '(head -c 150000000 /dev/urandom; sleep 150) | tail -c 150000000 > /dev/null'" > /dev/null 2>&1 &
    sleep 3
    [ "$(pid)" = "$was" ] || { echo "GroupLab ended with $(( $(available) / 1024 )) MB available, after $n pieces"; break; }
    [ "$(available)" -gt 307200 ] || { echo "held at $(( $(available) / 1024 )) MB available, after $n pieces"; sleep 60; break; }
  done
}
turned() {
  adb shell settings put system accelerometer_rotation 0
  for r in 1 0 3 0 1 0; do adb shell settings put system user_rotation $r; sleep 5; done
}
look_and_text() {
  adb shell cmd uimode night yes; sleep 6; adb shell cmd uimode night no; sleep 6
  adb shell settings put system font_scale 2.0; sleep 8; adb shell settings put system font_scale 1.0; sleep 8
  adb shell wm density 560; sleep 8; adb shell wm density reset; sleep 8
}
language() { adb shell cmd locale set-app-locales "$PKG" --locales de-DE; sleep 10; adb shell cmd locale set-app-locales "$PKG" --locales en-US; sleep 10; }
taps_and_typing() {
  # The printer's name, typed in and the keyboard put away, then taps and drags all over the page: 400 events of Android's own monkey.
  adb shell input tap 500 700; sleep 2; adb shell input text "Office"; sleep 2; adb shell input keyevent 111; sleep 2
  adb shell monkey -p "$PKG" --pct-touch 60 --pct-motion 40 --throttle 100 -s 99 --ignore-security-exceptions 400 > "$OUT/monkey.txt" 2>&1; sleep 10
}
away_and_back() {
  for wait in 3 15 40; do adb shell input keyevent 3; sleep "$wait"; adb shell am send-trim-memory "$PKG" BACKGROUND 2> /dev/null; adb shell am start -n "$COMPONENT" > /dev/null 2>&1; sleep 8; done
}
screen_off() { adb shell svc power stayon false; adb shell input keyevent 223; sleep 45; adb shell input keyevent 224; adb shell input keyevent 82; sleep 10; adb shell svc power stayon true; }
swiped_away() { local t; t=$(adb shell am stack list | tr -d '\r' | grep "$PKG/" | grep -oE 'taskId=[0-9]+' | head -1 | cut -d= -f2); adb shell am stack remove "${t:-0}"; sleep 10; }
memory_taken() { adb shell input keyevent 3; sleep 5; adb shell am kill "$PKG"; sleep 5; }

closed=0
round() {
  local name=$1 expected=$2
  if ! open_page; then
    echo "$name: the page did not open (status: $(status))" | tee -a "$OUT/rounds.txt"
    adb logcat -d > "$OUT/logcat-$name.txt" 2>&1 || true; closed=1; return
  fi
  local before after boot; before=$(pid); boot=$(booted)
  "$name" 2>&1 | sed "s/^/  /" | tee -a "$OUT/rounds.txt"
  after=$(pid)
  if [ "$(booted)" != "$boot" ]; then echo "$name: the emulator itself restarted, so this round says nothing about GroupLab" | tee -a "$OUT/rounds.txt"; return; fi
  if [ "$before" = "$after" ] && adb logcat -d -b crash | grep -q "$PKG"; then after=crashed; fi
  if [ "$before" = "$after" ]; then echo "$name: still running, the same process" | tee -a "$OUT/rounds.txt"; return; fi
  adb logcat -d > "$OUT/logcat-$name.txt" 2>&1 || true
  adb logcat -d -b crash > "$OUT/crash-$name.txt" 2>&1 || true
  sleep 5
  adb shell am start -W -n "$COMPONENT" > /dev/null 2>&1; sleep 10
  applog > "$OUT/log-$name.txt"
  echo "$name: ended (process $before, now ${after:-none}); $(grep 'app.ended' "$OUT/log-$name.txt" | tail -1)" | tee -a "$OUT/rounds.txt"
  adb shell dumpsys activity exit-info "$PKG" | grep -m1 -A3 "ApplicationExitInfo #0" | tr -d '\r' | sed 's/^/  /' | tee -a "$OUT/rounds.txt"
  [ "$expected" != stays ] || closed=1
}

for name in left_alone trimmed turned look_and_text language taps_and_typing away_and_back screen_off; do round "$name" stays; done
# Android may close any app when memory runs out; what matters is what it then says.
round short_of_memory either
for name in swiped_away memory_taken; do round "$name" ends; done
adb shell am force-stop "$PKG"
[ "$closed" = 0 ] || echo "::error::GroupLab closed, or did not open, in a round that should have left it running; rounds.txt says which"
exit $closed
