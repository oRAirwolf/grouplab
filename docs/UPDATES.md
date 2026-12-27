# How GroupLab updates itself

`NOTES-FROM-PLANNING.md` entries 119 and 121. This page is the whole of it: what a build is, what an update check sends, how a build is signed, what happens when something does not verify, and how the key is rotated.

## Trains

A **train** is a stream of builds you can follow.

| Train | What is on it | Today |
|---|---|---|
| **Nightly** | Every commit that passes the tests on Windows, Linux and macOS, where a failed test is run once more and passing then counts (entry 450). The website, the ships list and the release notes are checked on every push too, but in `checks.yml`, and none of them decides whether a nightly is built (entry 452) | The only train with builds on it |
| **Beta** | Builds somebody has looked at | Not available yet |
| **Release** | A numbered version somebody chose to release | Not available yet |

A version says which train it came from: `0.2.0-nightly.14` is a nightly, `0.2.0-beta.1` a beta, `0.2.0` a release. A build made on somebody's own machine is a **development build**: it has no train, says so on the settings page, and never offers to update itself.

**A less steady train takes from a steadier one, never the other way.** Someone on nightly is offered a newer beta or release; someone on release is never offered a nightly. Moving to a steadier train never downgrades you: it waits until that train passes what you have, and says so.

**The ordering is not quite SemVer, deliberately.** SemVer compares pre-release words as text, which would put `beta` below `nightly` because "b" sorts before "n". GroupLab ranks the trains by how steady they are instead, so a beta of a version reads as newer than a nightly of it. `UpdateOrder` is where that lives and says why; `SemanticVersion` stays strictly SemVer because it also reads tags. Question 30 in `QUESTIONS-FOR-PLANNING.md` asks the planning session to confirm it.

## What a check sends

**Nothing about you, and nothing about your shooting.** A check is one plain HTTPS GET for one small file at a fixed address:

```
https://github.com/oRAirwolf/grouplab/releases/download/nightly/update-manifest.json
```

The request carries a User-Agent naming GroupLab and its version, and nothing else: no account, no identifier, no machine name, no count of sessions, no targets. GitHub sees that some copy of GroupLab of some version asked for a public file, as any browser would. Because the address is fixed and public, the check never touches GitHub's API and cannot run into its rate limit.

Offline, or GitHub unreachable, means **no message at all**, only a line in the diagnostic log. A program that nags about the network when you are at the range is a program you turn off.

## What is signed, exactly

**The signature is over compact JSON, not the file as it is written.** The file is indented so a person can read it; the bytes that are signed have no line breaks at all.

That is not tidiness. Indented JSON is not the same on every machine: from .NET 9 the JSON writer's newline follows `Environment.NewLine`, so the same manifest serialises with a carriage return on Windows and without one on Linux. The nightly is signed on a Linux runner and verified on a Windows desktop, so for as long as the signed bytes were indented, **every published manifest was refused as BadSignature and no update could ever install**. It shipped that way in `v0.2.0-nightly.16` and was found by installing a nightly and watching it refuse its own train.

Compact JSON has no line break to differ over. `SignableBytesTests` holds the exact bytes for a known manifest, so changing them is a deliberate act rather than an accident: every manifest signed before such a change is refused by every build after it, and the other way round.

## The order builds are compared in

**Strict SemVer 2.0.0 precedence.** A pre-release sorts below the release it is named for, so `0.2.0-nightly.16` is older than `0.2.0`, and pre-release identifiers are compared one at a time, numbers as numbers and anything else as text.

Question 30 asked whether a train should rank above the version instead. It should not, and the reason is that the updater never needs it to. A train takes builds from itself and from steadier trains only: nightly accepts nightly, beta and release; beta accepts beta and release; release accepts release. So two builds are only ever compared when one is already allowed to replace the other, and plain version order is enough to say which is newer.

**If a third train is ever added**, the two ranks it needs are these, written down here rather than built, because a rank nothing uses is a rank nothing tests:

1. Trains are ranked by steadiness: release above beta above nightly. A build from a steadier train may replace one from a less steady train.
2. Within what a train accepts, SemVer precedence decides, and nothing else.

## What a build is signed with

Each build publishes `update-manifest.json`: its version, its train, its commit, when it was published, the release notes, and for every file its name, its size and its SHA-256. The manifest is signed, and **the application refuses a manifest whose signature does not verify, and any download whose SHA-256 does not match the manifest**, saying so in plain words rather than failing quietly.

### Two files, and when the first one can go

Every build publishes **two** manifests describing the same thing:

| file | what the signature covers | who reads it |
| --- | --- | --- |
| `update-manifest.json` | the manifest re-serialised from the record it was read into | every build up to and including nightly 44 |
| `update-manifest-2.json` | the exact bytes of the payload, carried base64 | nightly 45 and after, which look here first |

**Why there are two.** The first format is verified by serialising the record a build read the manifest into and checking those bytes against the signature. A build that does not know a field drops it on the way back out, so the bytes it checks are not the bytes that were signed, and it refuses the update as `BadSignature`. Entry 138 section 5 added one field, nightly 42 published with it, and nightly 37 answered `update.check result=Refused refusal=BadSignature`: every build already installed was unable to update itself at all. The revert is in `6545cf2`; entry 139 is the fix.

**So the first format is frozen.** It carries exactly the fields it carried on 2026-09-22 and can never carry another. `UpdateManifest.Legacy()` is the only door into it, `UpdateSignature.Sign` goes through that door, and `PublishedManifestTests.TheFirstFormatsSignedBytesAreHeldToARecordedString` holds its signed bytes to a recorded string so a change has to be looked at rather than slipped past.

**When the first file may be retired.** When no installation that reads only it can still be in use. Concretely, all three of these:

1. There is a beta or a release published from the second format, so nobody is on the nightly train by necessity.
2. Every nightly up to 44 is beyond the thirty the workflow keeps, so none of them can be installed fresh any more.
3. Nothing has asked for `update-manifest.json` for sixty days.

**How we will know.** GitHub counts asset downloads per release: `gh api repos/oRAirwolf/grouplab/releases/tags/nightly --jq '.assets[] | {name, download_count}'` gives the count for each file on the rolling release, and the rolling release is where every automatic check looks. While `update-manifest.json` keeps climbing, somebody out there is still on a build that reads only it. When it stops moving for sixty days and the two conditions above hold, drop it from the workflow's two `gh release create` lines and from `UpdateTrain.ManifestAddress`, and say so in an entry.

Until then, **the first file is published unchanged with every build**, and the cost of keeping it is one small file.

**The algorithm is ECDSA over the P-256 curve with SHA-256.** Entry 119 asked for Ed25519. .NET 10 has no Ed25519 of its own, and this project cannot add a package for one: the machine GroupLab is built on has no NuGet source configured, so a restore uses only what is already in its cache. P-256 is in the box on every platform GroupLab builds for, and OpenSSL on the build runner signs it with one command. Every signed manifest names its algorithm, so moving to Ed25519 later is a manifest the application can tell apart rather than a silent change. Question 31 records it.

### The key

- **The private half lives only as a GitHub Actions secret**, named `GROUPLAB_UPDATE_SIGNING_KEY`. It is never in the repository, never in a file in a working copy, and never in a message.
- **The public half is compiled into the application**, in `src/GroupLab.Core/Updates/UpdateKeys.cs`.
- **A build with no public key installs nothing.** It says "This build carries no update key, so it cannot tell a real update from a forged one and will not install any", and points at the download page. That is the safe way round.
- **The workflow fails loudly rather than publishing unsigned.** The nightly checks for the secret before it builds anything, and stops with the reason in the run summary when it is missing.

### Making the key, once

```
grouplab update-key
```

prints both halves and what to do with each. Then:

1. `gh secret set GROUPLAB_UPDATE_SIGNING_KEY` in the repository, and paste the private half when it asks.
2. Paste the public half into `UpdateKeys.PublicKey` and commit it.

The private half is a base64 PKCS#8 key on one line. Anyone who has it can sign an update that GroupLab will install, so it is treated as the password it is.

### Rotating the key

Rotation is the same three steps with one addition, and it is not free: **every build already installed trusts the old key only**, so a build signed with a new key is refused by everything older than the change.

1. Make a new pair with `grouplab update-key`.
2. Set the secret to the new private half.
3. Commit the new public half.
4. **Tell people.** Builds older than step 3 will say the signature does not match and will stop offering updates; those copies have to be downloaded again by hand. The settings page's refusal names the reason so a person can act on it.

Rotate when the private half may have been seen by anybody else, and at no other time.

## What the updater does

1. **It checks on every launch by default**, in the background after the window is up. It never slows or blocks starting.
2. **How often is yours to choose:** on every launch, once a day, once a week, or never. "Check now" always works.
3. **A newer build shows as a bar in the window**, not a dialog, naming the version and showing its notes. Three choices: **Update now**, **Later**, **Skip this version**. Later asks again at the next check. Skip stays quiet until something newer than the skipped build appears.
4. **Update now is silent.** GroupLab downloads the file, checks its SHA-256 against the manifest, verifies the manifest's signature, and installs with no installer windows and no administrator prompt, because the installer is a per-user one. If it has to close to finish, it **saves everything first**, says in one line that it will close and reopen, and comes back on the screen you were on.
5. **The zip and the Linux tarball cannot replace themselves.** They check and notify in the same way, and the bar's button reads **Get the download** rather than Update now, because an archive was unpacked wherever its owner chose and GroupLab does not write over a folder it did not make.

## The mechanism, and why it is this one

**GroupLab updates itself by running its own Inno Setup installer silently.** It downloads the installer the signed manifest names, checks its SHA-256, saves your work, starts the installer with `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /relaunch=yes`, closes, and the installer puts the new build in place and starts it again.

The alternative was a maintained updater framework, and it was not taken for one plain reason: **this repository has no NuGet source configured**, so no package can be added to it at all. That is a fact about the machine and the build, not a judgement about the frameworks. Against that:

- The installer already exists, is built by the same workflow on every commit, and is the file a tester downloads by hand anyway. One artefact, one code path, one thing to keep working.
- It is a per-user install (`PrivilegesRequired=lowest`), so nothing asks for administrator rights, which was a requirement rather than a preference.
- Its silent switches are documented and stable, and `/relaunch=yes` is read by a five-line `[Code]` function in `packaging/windows/grouplab.iss`, so GroupLab comes back up rather than leaving the person staring at a closed window.
- Nothing new has to be trusted. A framework would be one more thing between a signed manifest and the files on disk.

What it costs is written below under "If a new build will not start".

**Only Windows can do this.** The zip and the Linux tarball were unpacked wherever their owner chose, and GroupLab does not write over a folder it did not make. On those platforms the bar says a newer build exists and points at the download, and the person installs it the way they installed the first one.

### If a new build will not start

**This cannot be guaranteed, and pretending otherwise would be worse than saying so.** The installer replaces the program folder in place; the previous build's files are gone once it has run. There is no second copy kept aside and no automatic roll back.

What is true, and what you do:

1. **Your work is never at risk.** Everything you care about lives in `%APPDATA%\GroupLab`: the settings, the sessions database, your own sheets and the log. No installer and no uninstaller touches that folder. A bad build cannot lose a session.
2. **Every nightly keeps its own release.** The workflow publishes `v<version>` alongside the rolling `nightly` tag and keeps the newest thirty. So the build you were on yesterday still exists at its own address.
3. **To go back:** download the previous build's installer from its own release page and run it. It installs over the broken one, and your things are exactly where you left them.
4. **If that does not work**, say so: the support page at <https://grouplab.org/support/> says how to report it, and support@grouplab.org reaches Alan directly. Include the build line from the settings page.

**When this changes.** Keeping the previous install beside the new one, with a "Roll back to <version>" shortcut, is built at the first of these two things happening, and not before:

1. the beta train opening, or
2. Alan saying that a second person is testing GroupLab.

Until then the three steps above are the answer, because the whole argument for keeping a second copy is that somebody who cannot diagnose a broken build is left stuck, and today there is nobody in that position. Proving the new build starts before the old one is removed, which is what the updater frameworks do, is **not** to be built: it is the right answer for a product with a support queue and the wrong one here. This was question 33, answered by entry 124 section 2.

## What a tester will see, honestly

- **SmartScreen.** No code signing certificate exists, so Windows may warn on a freshly downloaded installer: "Windows protected your PC", then More info and Run anyway. Nothing here works around that, and nothing should: the fix is a signed build, which costs money the project has not spent.
- **A nightly may be broken.** Passing the tests is not the same as somebody having used it.
- **An update is a new build, not a patch.** The whole application is replaced.

## What the workflow needs from the repository

The nightly publishes with `GITHUB_TOKEN`, and `nightly.yml` asks for `permissions: contents: write`. That is not sufficient on its own. **Settings, Actions, General, Workflow permissions must be set to "Read and write permissions".**

This was established rather than assumed. With the repository default left at read-only, the publish step failed with `HTTP 403: Resource not accessible by integration` on `POST /repos/oRAirwolf/grouplab/releases`, although the job log printed `Contents: write` in its own token summary. After the setting was changed and nothing else, the same workflow on the same commit published `v0.2.0-nightly.12` and moved the rolling `nightly` release without any other change:

- refused, default read-only: <https://github.com/oRAirwolf/grouplab/actions/runs/35572294871>
- published, default read and write: <https://github.com/oRAirwolf/grouplab/actions/runs/35573031594>

The reason the workflow-level `permissions:` block is not enough is that it can only narrow what the repository default already allows; it cannot raise it. A workflow asking for more than the default gets the default, and the log prints what was asked for rather than what was granted, which is what made the first diagnosis a guess until it was tested.

## Where your things are

Updating never touches `%APPDATA%\GroupLab`: your settings, your sessions database, your own sheets and the log stay where they are, before and after. Removing GroupLab leaves that folder too; delete it when you want the data gone.

## On Android

`NOTES-FROM-PLANNING.md` entry 288. The sideloaded Android builds update themselves the same way: the same trains, the same ordering and the
same signed manifest. Today those are GroupLab Dev and, since nightly 177 (entry 386), the sideloaded APK of GroupLab itself, which has the
same package as the copy from Google Play, both on the nightly train. The copy from Google Play never has any of this, because Google Play updates it.

**What it reads.** One plain HTTPS GET of the second manifest, `update-manifest-2.json`, at launch and about every six hours, with the
same User-Agent and nothing else. The nightly lists GroupLab Dev's APK in it as platform `android`, kind `apk-dev`, and GroupLab's own as
kind `apk`, each with its size and SHA-256, at a fixed address beside the desktop files. The signature is verified over the bytes as they arrived before anything reads them.
Since entry 450 the desktop files are published first and the Android ones join them when the Android build finishes, so for those
minutes the newest nightly has no Android download. Entry 454: the second manifest therefore also lists, for each platform, the
newest build that has a file for that platform, with the file on that build's own numbered release (`v0.2.0-nightly.N`), its size and
SHA-256. While nightly N has no Android file, Android's entry stays on the newest earlier nightly that had one, so Windows, Linux and
Android may name different versions, and that is correct. The phone compares its own version with its own platform's entry, not the
newest build overall, installs that one, and never offers a build equal to or older than the one installed. When nothing is newer it
says so in its own words, for example "You have the newest GroupLab Dev for Android, 0.2.0-nightly.202.", and never names another
platform's number or a missing file. When the Android files arrive the manifest is written again with them, signed with the same key,
and replaces the first. The first manifest, `update-manifest.json`, is frozen and unchanged: copies installed before this change ignore
the new list, the top of the manifest names the newest build's Android file only when it belongs to that build (so an older phone is
never handed an older APK under a newer number), and those copies wait for a nightly that has its Android file, as before. A nightly
whose Android files were not added can have them added from its own run with `gh workflow run android-files.yml -f run=<nightly run id>
-f version=<version>`; the run's files last a day. Nightly 203's were added this way on 2026-10-19.
Offline is silent, as on the desktop: a line in the log and nothing on screen.

**How it downloads.** On Wi-Fi only by default (an unmetered network, which is what Android calls it), in the background, through
WorkManager, and resumably: a download a lost connection broke carries on from where it stopped, and the finished file is checked against
the signed size and SHA-256 all the same. "Update now" downloads on any network, because the person chose to.

**What it checks before installing.** The SHA-256 again, and that the APK is signed by exactly the certificates the installed copy was
signed with. Anything that fails either check is deleted, logged and never installed. Android would refuse a different signer itself;
checking first means nobody is asked to install something that then fails.

**How it installs.** Through a PackageInstaller session, which needs the "Install unknown apps" permission for GroupLab. The first time,
GroupLab says in one sentence why it wants it and opens that settings page. A copy installed by adb, or by opening the APK, has another
installer of record, so Android asks for one tap to confirm its first self-update. From then on GroupLab is its own installer of
record, and on Android 12 and later it asks Android to install without a tap (`USER_ACTION_NOT_REQUIRED`). Before Android 12 every
update asks once.

**Never in the middle of work.** Not while the camera is open, a sheet is being read or a change is unsaved (marking by hand, a CSV being
imported). An automatic update that installs without a tap waits until GroupLab leaves the screen, so nothing closes under anybody; "Update
now" installs at once unless something is open. It is an in-place update, so sessions, settings and pictures stay.

**What it shows.** Settings, Updates and about: the installed version, the newest on its train and when that was checked, **Update now**, and the switch
**Install updates automatically**, on by default for GroupLab Dev. A notice when an update is downloaded, and after it installs,
"Updated to nightly N" with a link to that build's notes.

**Never in a Play build.** The updater is its own build flavor, `-p:GroupLabUpdater=true`, on by default only for GroupLab Dev's APK.
Without it the updater's code, WorkManager and the permission to install packages are not in the build at all; the project refuses to
build an AAB with it; the nightly fails if the AAB's manifest asks to install packages; and a copy whose installer of record is Google Play
turns the updater off in case one ever arrives there another way. `UpdaterFlavorTests` holds all of it, and `AndroidUpdatesTests` holds the
rules: a bad signature, a wrong hash, a different certificate, an older version, another train and offline.

**The key.** The nightly signs GroupLab Dev's APK with the upload key, and the copies installed over adb were those nightly APKs. Checked
on 2026-09-29 with `apksigner verify --print-certs`: nightly 124's APK and the copies installed on the Fold 7 and the tablet carry the same
certificate (SHA-256 beginning `98b36d56ef6f3d62`), so an adb-installed copy and its self-update have the same signer. adb stays for
tests and logs only.
