#!/bin/sh
# Alan's queue of 2026-12-14, item 5: the simulator's checks (the self-test, the sweep, the tour and ios/launch-like-device.sh) can only
# catch a crash that comes from code compiled ahead of time if the simulator's build compiles the same code ahead of time as the device's.
# The SDK compiles iossimulator-arm64 in the device's mode, and GroupLabDeviceLike gives it the device's registrar and LLVM; this holds
# that true build by build, so a setting that one day compiles something for the device and not for the simulator (MtouchInterpreter,
# GroupLabCompileAll, a new assembly, an SDK change) fails here instead of on a phone in Apple's hands.
#
# What it compares: the names of the object files Mono's LLVM code generator writes for each assembly it compiles (*.llvm.o under the
# project's obj folder), for ios-arm64 and for iossimulator-arm64. Run it after both builds, in the same job. It fails when the device
# compiles an assembly the simulator does not; one compiled only for the simulator is said and let pass, since the device's code is what
# a person runs. With LLVM off (GroupLabAppleLlvm=false) neither build writes these files and it says so and passes.
#
# Usage: sh ios/same-compiled.sh [project folder, default ios/GroupLab.iOS]
set -u
project="${1:-ios/GroupLab.iOS}"
out="same-compiled"
mkdir -p "$out"
summary() { [ -n "${GITHUB_STEP_SUMMARY:-}" ] && echo "$1" >> "$GITHUB_STEP_SUMMARY"; return 0; }
list() { find "$project/obj" -path "*$1*" -name '*.llvm.o' 2>/dev/null | sed 's|.*/||; s|\.llvm\.o$||' | sort -u; }
list "/ios-arm64/" > "$out/device.txt"
list "/iossimulator-arm64/" > "$out/simulator.txt"
device=$(wc -l < "$out/device.txt" | tr -d ' ')
simulator=$(wc -l < "$out/simulator.txt" | tr -d ' ')
echo "compiled ahead of time with LLVM: $device for the device, $simulator for the simulator"
if [ "$device" -eq 0 ] && [ "$simulator" -eq 0 ]; then
  echo "neither build wrote LLVM's object files (LLVM off, or the builds are not here), so there is nothing to compare"
  summary "Compiled ahead of time: nothing to compare (no LLVM object files from either build)."
  exit 0
fi
[ "$simulator" -gt 0 ] || { echo "STOP: the device build compiled $device assemblies ahead of time and the device-like simulator build none"; summary "Compiled ahead of time: the simulator's build compiled none of the device's $device."; exit 1; }
[ "$device" -gt 0 ] || { echo "STOP: the simulator build compiled $simulator assemblies ahead of time and the device build none; is the device build in this job?"; exit 1; }
only_device=$(comm -23 "$out/device.txt" "$out/simulator.txt")
only_simulator=$(comm -13 "$out/device.txt" "$out/simulator.txt")
[ -z "$only_simulator" ] || echo "compiled for the simulator only (let pass): $(echo "$only_simulator" | tr '\n' ' ')"
if [ -n "$only_device" ]; then
  echo "::error::The device compiles ahead of time what the simulator's checks run another way: $(echo "$only_device" | tr '\n' ' ')"
  summary "Compiled ahead of time: the device compiles $(echo "$only_device" | wc -l | tr -d ' ') the simulator does not, so its checks cannot see them."
  exit 1
fi
echo "the simulator's checks run the same compiled code as the device: $(tr '\n' ' ' < "$out/device.txt")"
summary "Compiled ahead of time: the same $device assemblies for the device and the simulator."
exit 0
