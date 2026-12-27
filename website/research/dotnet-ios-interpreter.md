---
title: "Naming one assembly put the whole .NET iPhone app in the interpreter"
description: "MtouchInterpreter=OpenCvSharp reads as though it interprets OpenCvSharp and compiles the rest. It interprets everything. What that cost, what broke when we compiled the rest, and a launch check that catches such a crash on a simulator."
group: How GroupLab is built
number: 46
written: 2026-12-27
data_date: "2026-12-11 to 2026-12-24"
samples: "two self-test runs on an iPhone simulator, one interpreted and one compiled, one crash found by the first compiled run, and one iPad running the compiled build"
state: published
no_figure: "The article is about a build setting; its findings are two settings, one crash and a table of single runs."
found: "In a .NET iPhone project, MtouchInterpreter set to one assembly's name leaves every assembly in the interpreter. The setting that interprets that one and compiles the rest is -all, then the name. Compiled code then crashed calling a generic method that returns a reference in the interpreted assembly, and reading the memory directly fixed it."
sure: "The setting's meaning was read in the SDK's source for .NET 10 and agrees with what our builds contained. The times are one run each on a shared build machine, and no real device timed both builds."
sources:
  - "The setting and its comments: `ios/GroupLab.iOS/GroupLab.iOS.csproj`; the SDK's reading of it: `Application.IsInterpreted` in dotnet/macios, branch release/10.0.1xx."
  - "The question, the crash and both runs: `docs/notes/archive/questions-answered.md`, question 121 (runs 48806217781, 49270618992 and 49436418511 of ios-app)."
  - "The replacement for the generic calls: `src/GroupLab.Cli/Imaging/MatMemory.cs` and `MatMemoryTests`."
  - "The launch check: `ios/launch-like-device.sh`."
---

## The setting

An iPhone app may not compile code as it runs, so .NET compiles it ahead of time. Some code cannot be: OpenCvSharp, the wrapper GroupLab reads pictures through, hands OpenCV a callback that needs a piece made at run time, and the app stopped with "Attempting to JIT compile method". .NET has an interpreter for such code, and a setting that names the assemblies it should run:

```
<MtouchInterpreter>OpenCvSharp</MtouchInterpreter>
```

We read that as "interpret OpenCvSharp, compile everything else", and wrote so in a comment above it. The SDK reads it differently. Its list starts with an implicit "all", and a name adds to it. So that line interprets every assembly, our own included. What we meant is written this way:

```
<MtouchInterpreter>-all,OpenCvSharp</MtouchInterpreter>
```

Nothing warns you. The app builds, starts and gives the right answers, only slowly. We found it because a device build that asked for the LLVM compiler had object files for .NET's core library and its shared generic code, and none for our own assemblies.

## What broke when the rest was compiled

The first build with the corrected line started and showed every screen, then ended in a segmentation fault at the first picture it read. The fault was at `Mat.At<int>`, a generic OpenCvSharp method that returns a reference, called from our compiled code into the interpreted assembly.

We replaced every generic accessor in the code the phones run, 21 `At<T>` calls and 13 `GetArray` or `SetArray` calls in six files, with plain copies of the picture's memory: `Marshal.Copy` for a whole array, and an address and a row length for one element. The results were compared with the old build's and were the same byte for byte. A test now fails if a generic accessor comes back.

## What it changed

| One run of each, iPhone simulator on a shared build machine | everything interpreted | all but OpenCvSharp compiled |
|---|---|---|
| the self-test, which photographs every screen and reads the sample | 9 min 26 s | 5 min 10 s |
| building the app | 5 min | 27 min |

The sample scan read to the same 25 shots, and every number the self-test compares with the computer's was identical. These are single runs, so take the direction and not the exact times. On a real iPad the compiled build was tried and works. We have no time from a real device for the old build on the same picture, so we do not know how much faster a person's photo reads.

## A check that starts the app as a phone does

One of our earlier versions passed every simulator test and closed at once on a real iPhone. A simulator build for an Apple silicon Mac is already compiled ahead of time, but it differs from a device's build in the registrar, which connects .NET classes to Apple's, and in LLVM. Both can be switched to the device's way. Our check builds the simulator app like that and starts it twice, as a person would. It fails if either start ends by itself, leaves a crash report, or shows nothing within 20 seconds.

It runs before anything is signed. It cannot cover everything: .NET's own runtime has to stay a separate library on the simulator. And it only starts the app, so it would have missed the crash above, which needed a picture to be read. That takes a test that uses the app.

## What this means

**If you ship a .NET app on iPhone with one assembly in the interpreter,** look at the setting today. If it is a bare name, your whole app is interpreted. Put `-all,` in front of it, then run something that uses the app's real work, not only its first screen, because calls between compiled and interpreted code can fail in ways neither build shows alone.

**If your simulator tests pass and your app closes on a phone,** build the simulator app with the device's registrar and LLVM, and start it twice before you sign anything.
