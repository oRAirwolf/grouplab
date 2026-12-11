#!/bin/sh
# Queue item 1 of 2026-12-11, after request 126: Apple closed 1.0.258 at once on launch on a real iPhone and iPad while the simulator's
# self-test passed. The simulator's code goes through the ahead-of-time compiler in the same mode as a device's, but two things still
# differ, and each has a history of crashes that only a device shows: the registrar (a device build uses the managed static one, the
# simulator the dynamic or partial one) and LLVM (a device only, GroupLabAppleLlvm). GroupLabDeviceLike=true builds the simulator app
# with both as a device has them (ios/GroupLab.iOS/GroupLab.iOS.csproj), and this starts it twice as a person would, a first start and
# a second, and fails when either ends by itself or leaves a crash report. Mono's runtime stays a separate library on the simulator,
# which cannot start with it linked in; that third difference is the one this cannot cover.
#
# Usage: sh ios/launch-like-device.sh "<OpenCV frameworks>" "<OpenCV linker flags>"
# Run from the repository's top on a Mac runner with Xcode 26 and the iOS workload; the workflows ios-app and nightly run it before
# anything is signed, so a build that closes on launch never reaches Apple.
set -u
frameworks="$1"
flags="$2"
seconds="${GROUPLAB_LAUNCH_SECONDS:-40}"
out="launch-like-device"
mkdir -p "$out"
summary() { [ -n "${GITHUB_STEP_SUMMARY:-}" ] && echo "$1" >> "$GITHUB_STEP_SUMMARY"; return 0; }

dotnet build ios/GroupLab.iOS --configuration Release -r iossimulator-arm64 -p:GroupLabDeviceLike=true \
  -p:GroupLabOpenCvFrameworks="$frameworks" -p:GroupLabOpenCvLinkerFlags="$flags" \
  -bl:"$out/build.binlog" -v:minimal -clp:ErrorsOnly > "$out/build.log" 2>&1 \
  || { grep -E "error" "$out/build.log" | head -60; echo "STOP: the device-like simulator build failed, its errors above"; exit 1; }
app=$(find ios/GroupLab.iOS/bin/Release -path '*iossimulator-arm64*' -name 'GroupLab.iOS.app' -type d | head -1)
[ -n "$app" ] || { echo "STOP: the device-like simulator build made no application"; exit 1; }
llvm=$(find ios/GroupLab.iOS/obj -path '*iossimulator-arm64*' -name '*.llvm.o' 2>/dev/null | wc -l | tr -d ' ')
echo "device-like simulator build: $(du -sh "$app" | cut -f1), LLVM object files: $llvm"

udid=$(xcrun simctl list devices available -j | python3 -c '
import json, sys
devices = json.load(sys.stdin)["devices"]
found = [(runtime, d) for runtime, ds in devices.items() if "iOS-26" in runtime for d in ds if d["name"].startswith("iPhone")]
found.sort(key=lambda p: (p[0], "Pro" in p[1]["name"], p[1]["name"]))
print(found[-1][1]["udid"] if found else "")')
[ -n "$udid" ] || { xcrun simctl list runtimes; echo "STOP: no iOS 26 iPhone simulator on this runner"; exit 1; }
xcrun simctl boot "$udid" 2>/dev/null || true
xcrun simctl bootstatus "$udid" -b > /dev/null || { echo "STOP: the simulator did not boot"; exit 1; }
xcrun simctl uninstall "$udid" org.grouplab.app 2>/dev/null || true
xcrun simctl install "$udid" "$app" || { echo "STOP: the simulator refused the device-like build"; exit 1; }

reports="$HOME/Library/Logs/DiagnosticReports"
marker="$out/started"
touch "$marker"
failed=""
for start in first second; do
  xcrun simctl launch --console-pty "$udid" org.grouplab.app > "$out/console-$start.log" 2>&1 &
  launcher=$!
  waited=0
  while [ "$waited" -lt "$seconds" ]; do
    kill -0 "$launcher" 2>/dev/null || break
    sleep 1
    waited=$((waited + 1))
  done
  xcrun simctl io "$udid" screenshot "$out/$start-start.png" > /dev/null 2>&1 || true
  if kill -0 "$launcher" 2>/dev/null; then
    echo "the $start start: still running after $seconds s"
  else
    echo "::error::The device-like build ended by itself $waited s into its $start start"
    tail -40 "$out/console-$start.log"
    failed="$failed $start"
  fi
  xcrun simctl terminate "$udid" org.grouplab.app 2>/dev/null || true
  wait "$launcher" 2>/dev/null || true
  sleep 2
done

crashes=$(find "$reports" -newer "$marker" \( -name 'GroupLab*' -o -name '*grouplab*' \) 2>/dev/null)
if [ -n "$crashes" ]; then
  echo "::error::The device-like build left crash reports"
  for f in $crashes; do cp "$f" "$out/" 2>/dev/null; head -60 "$f"; done
  failed="$failed crash-report"
fi
xcrun simctl shutdown "$udid" 2>/dev/null || true

if [ -n "$failed" ]; then
  summary "### iOS launch check FAILED:$failed. Built for the simulator as a device builds it (managed static registrar, LLVM, $llvm LLVM object files), it did not stay open; nothing is sent to Apple."
  exit 1
fi
summary "### iOS launch check: built for the simulator as a device builds it (managed static registrar, LLVM, $llvm LLVM object files), started twice and stayed open $seconds s each time, no crash report."
