#!/bin/sh
# Queue item 1 of 2026-12-11, after request 126: Apple closed 1.0.258 at once on launch on a real iPhone and iPad while the simulator's
# self-test passed. The simulator's code goes through the ahead-of-time compiler in the same mode as a device's, but two things still
# differ, and each has a history of crashes that only a device shows: the registrar (a device build uses the managed static one, the
# simulator the dynamic or partial one) and LLVM (a device only, GroupLabAppleLlvm). GroupLabDeviceLike=true builds the simulator app
# with both as a device has them (ios/GroupLab.iOS/GroupLab.iOS.csproj), and this starts it twice as a person would, a first start and
# a second, and fails when either ends by itself or leaves a crash report. Mono's runtime stays a separate library on the simulator,
# which cannot start with it linked in; that third difference is the one this cannot cover.
#
# Queue item 3 of 2026-12-13: staying open is not all a phone asks. After each start this also reads the app's own log: a start fails
# when it drew nothing within GROUPLAB_SHOWN_SECONDS (the app logs app.shown at its first frame; a phone's system closes an app that
# shows nothing for about 20 seconds, which a simulator never does, so a start slow here is a start killed there), and when the app
# caught an error and wrote a crash record, which it does and carries on, so the process never ends to say so.
#
# Usage: sh ios/launch-like-device.sh "<OpenCV frameworks>" "<OpenCV linker flags>"
# Run from the repository's top on a Mac runner with Xcode 26 and the iOS workload; the workflows ios-app and nightly run it before
# anything is signed, so a build that closes on launch never reaches Apple.
set -u
frameworks="$1"
flags="$2"
seconds="${GROUPLAB_LAUNCH_SECONDS:-40}"
shown_limit="${GROUPLAB_SHOWN_SECONDS:-20}"
out="launch-like-device"
mkdir -p "$out"
summary() { [ -n "${GITHUB_STEP_SUMMARY:-}" ] && echo "$1" >> "$GITHUB_STEP_SUMMARY"; return 0; }

# Alan's queue of 2026-12-14, item 5: a run that compiles GroupLab's own code ahead of time (ios-app's compile_all, question 121) starts
# that build here too, since a launch crash that only compiled code has is the one this check exists for. Question 121 (b), 2026-12-14:
# every build now compiles it, so that is the default here, as it is in the project; GROUPLAB_COMPILE_ALL=false checks the old build.
compile_all="${GROUPLAB_COMPILE_ALL:-true}"
dotnet build ios/GroupLab.iOS --configuration Release -r iossimulator-arm64 -p:GroupLabDeviceLike=true -p:GroupLabCompileAll="$compile_all" \
  -p:GroupLabOpenCvFrameworks="$frameworks" -p:GroupLabOpenCvLinkerFlags="$flags" \
  -bl:"$out/build.binlog" -v:minimal -clp:ErrorsOnly > "$out/build.log" 2>&1 \
  || { grep -E "error" "$out/build.log" | head -60; echo "STOP: the device-like simulator build failed, its errors above"; exit 1; }
app=$(find ios/GroupLab.iOS/bin/Release -path '*iossimulator-arm64*' -name 'GroupLab.iOS.app' -type d | head -1)
[ -n "$app" ] || { echo "STOP: the device-like simulator build made no application"; exit 1; }
llvm=$(find ios/GroupLab.iOS/obj -path '*iossimulator-arm64*' -name '*.llvm.o' 2>/dev/null | wc -l | tr -d ' ')
echo "device-like simulator build: $(du -sh "$app" | cut -f1), LLVM object files: $llvm, everything but OpenCvSharp compiled: $compile_all"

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
shown_report=""
for start in first second; do
  launched=$(python3 -c 'import time; print(int(time.time() * 1000))')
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
  # The app's own log for this start: when its first frame was drawn, and any crash record it wrote and carried on from.
  data=$(xcrun simctl get_app_container "$udid" org.grouplab.app data 2>/dev/null)
  logs="$data/Documents/logs"
  # The process this start made, as simctl printed it: a crash record is this start's only when it carries this process's number. The
  # next start writes one for the start before it, which this check ended by terminating it (app.unclean), and that is not a crash.
  pid=$(grep -o 'org.grouplab.app: [0-9]*' "$out/console-$start.log" | head -1 | sed 's/.*: //')
  # A start fails when it never started, drew nothing while it stayed open, or wrote a crash record of its own. How long its first frame
  # took is said, and a warning past the limit (20 s, when a phone's system closes an app that shows nothing): on the shared runner the
  # same app's first frame came 2.6, 31.5 and 2.7 s after app.start on a first start and 2.2, 1.3 and 12.8 s on a second, the simulator
  # took up to 56 s to start the process (runs 49080368871, 49084121982, 49087534921), and a check that guessed at the runner would
  # stop the nightly's builds for Apple for nothing.
  verdict=$(python3 - "$logs" "$launched" "$shown_limit" "${pid:-0}" <<'PY'
import datetime, glob, json, os, re, sys
logs, launched, limit, pid = sys.argv[1], int(sys.argv[2]), float(sys.argv[3]), sys.argv[4]
def ms(stamp):
    return int(datetime.datetime.strptime(stamp, "%Y-%m-%dT%H:%M:%S.%fZ").replace(tzinfo=datetime.timezone.utc).timestamp() * 1000)
# The first frame is timed from the app's own app.start line, not from the launch: on a busy runner the simulator took 24 s to start the
# process (run 49080368871), and that is the simulator's time, not the app's.
lines = []
for path in sorted(glob.glob(os.path.join(logs, "grouplab-*.log"))):
    for line in open(path, encoding="utf-8", errors="replace"):
        if " app.start" in line or " app.shown" in line:
            try:
                lines.append((ms(line.split()[0]), " app.shown" in line))
            except ValueError:
                continue
lines.sort()
began = max((at for at, shown_line in lines if not shown_line and at >= launched - 2000), default=None)
shown = None if began is None else min((at for at, shown_line in lines if shown_line and at >= began), default=None)
crashes = []
for path in glob.glob(os.path.join(logs, "crash-*.json")):
    name = os.path.basename(path)
    if re.search(r"-" + re.escape(pid) + r"\.json$", name):
        try:
            record = json.load(open(path, encoding="utf-8"))
            first = (record.get("exceptions") or [{}])[0]
            crashes.append(f"{name}: {first.get('type', '?')}: {str(first.get('message', ''))[:160]}")
        except (OSError, ValueError):
            crashes.append(name)
problems = []
if began is None:
    problems.append("never started (no app.start in its log)")
elif shown is None:
    problems.append("drew nothing (no app.shown in its log)")
problems += [f"wrote a crash record, {c}" for c in crashes]
words = f"{(shown - began) / 1000:.1f} s" if shown else "-"
slow = f"; slow: over {limit:g} s" if shown and (shown - began) / 1000 > limit else ""
print(("ok " + words + (f" (the simulator took {(began - launched) / 1000:.1f} s to start it){slow}" if began else "")) if not problems else "FAIL " + "; ".join(problems))
PY
)
  echo "the $start start, its own log: $verdict"
  case "$verdict" in
    ok*) shown_report="$shown_report $start ${verdict#ok };"
         case "$verdict" in *slow:*) echo "::warning::The device-like build's $start start drew its first frame late: ${verdict#ok }" ;; esac ;;
    *) echo "::error::The device-like build's $start start: ${verdict#FAIL }"; failed="$failed $start-log" ;;
  esac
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
summary "### iOS launch check: built for the simulator as a device builds it (managed static registrar, LLVM, $llvm LLVM object files), started twice and stayed open $seconds s each time, no crash report; first frame drawn:$shown_report none of its own crash records."
