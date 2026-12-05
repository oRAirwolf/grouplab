# For Alan: the archive

NOTES-FROM-PLANNING.md entry 317 section 4: answered requests and old summaries moved here whole from
`for-alan.md` on 2026-09-30, so the file read every day holds only what is open. Nothing here needs anything from Alan.

## 118. A Discord post asking for more Android testers, and for every tester to use it for two weeks, one paste, now (entry 514 section 1; rewritten 2026-12-04 for request 125)

**Answered 2026-12-05** (in the session): you posted the rewritten Discord message on 5 December. Request 125 carries on: keep 12 or more testers opted in, and apply again on or after 18 December.

**Rewritten 2026-12-04** after Google declined production (request 125). The first version, posted for the first 14 days, asked only for
two or three spare testers. Here is the new one in your voice for the Discord (announcements or general, whichever you use); the bot does
not post it. Change anything you like.

> Hey all, quick update on GroupLab for Android. Google looked at the Play Store test and wants two more weeks of testing before it
> lets GroupLab go public, with testers who actually use the app and send feedback. So two asks:
>
> If you're already testing on Android: please stay opted in, open GroupLab a few times a week over the next two weeks, and photograph
> or scan a target and let it analyze it now and then. Tell me what's wrong or what you'd change, either in the private feedback box on
> GroupLab's Google Play page or here on the Discord (Settings, Help and problems, Report a problem in the app works too). Fixes go out
> through Google Play as updates.
>
> If you've got an Android phone (Android 10 or later) and aren't testing yet, I'd love a few more of you. It takes a couple of minutes:
>
> 1. Join the GroupLab testers group on Google Groups with the Google account your Play Store uses. If the group page then says you
>    don't have permission to see it, that's normal, joining is all it's for.
> 2. Open the test's opt-in page on Google Play with the same account and press Become a tester.
> 3. Install GroupLab from Google Play.
>
> The links for all three are on https://grouplab.org/android-test/ . Thanks, it really helps.

**A good answer:** none needed; post it when it suits (sooner is better, as the two weeks are already running), or say if you want it changed.

## 124. One paste so the nightly backup runs with no window, about a minute, whenever suits (the stopped backup of 3 December)

**Answered 2026-12-04** (in the session): you pasted it and both tasks printed `conhost.exe --headless powershell.exe ...`, Nightly and Weekly; Code checked the times are unchanged (02:30 nightly, 03:30 Sunday). Tonight's 02:30 backup is the first with no window. **Opened 2026-12-04.** **Why:** on 3 December the nightly backup stopped 90 seconds after it started at 02:30, part way through
packing the files on this computer, and left no result. Nothing was wrong with the backup itself: Windows 11 runs it in a Windows
Terminal window, which ignores the setting that should hide it, and closing that window ends the backup on the spot (the task
says 0xC000013A, "ended from its window"). It may well have been closed by hand: a Claude Code session started on this computer three
minutes later. Code ran the backup again by hand on 4 December (the line above says how it went). The fix is to run both scheduled
tasks through a console with no window at all, so there is nothing to close. Code tried to make the change and the permission check
stopped it, because it changes Windows' scheduled tasks rather than a file here, so it is yours to paste. Only how the two tasks
start changes; their times, settings and what they run stay the same. `docs/RESTORE.md` has the command that puts it back.

**What to do:** paste this into an ordinary PowerShell window (not as administrator):

```powershell
try { foreach ($j in 'Nightly', 'Weekly') { $n = @{ Nightly = 'Nightly backup'; Weekly = 'Weekly check' }[$j]; Set-ScheduledTask -TaskPath '\GroupLab\' -TaskName $n -Action (New-ScheduledTaskAction -Execute 'conhost.exe' -Argument "--headless powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"C:\Dev\grouplab\scripts\Run-Automation.ps1`" -Job $j") -ErrorAction Stop | Out-Null }; Get-ScheduledTask -TaskPath '\GroupLab\' | ForEach-Object { "$($_.TaskName): $($_.Actions.Execute) $($_.Actions.Arguments)" } } catch { "STOP: $($_.Exception.Message)" }
```

**A good answer:** it prints two lines, `Nightly backup: conhost.exe --headless powershell.exe ... -Job Nightly` and
`Weekly check: conhost.exe --headless powershell.exe ... -Job Weekly`. A line starting `STOP:` means nothing useful changed; send
Code that line. Until it is pasted, if you see a terminal window open at 02:30, or early on a Sunday morning, leave it open; it closes
by itself in about twelve minutes.

## 119. Google's "Apply for production" questions, answers to copy, on or after 2 December (entry 514 section 1)

**Answered 2026-12-03** (in the session): you applied for production in Play Console on 3 December 2026 at 03:04 Denver time (10:04 UTC); Google says the review usually takes 7 days or less, so its answer is expected by about 10 December. Code watches for it at the start of every run: the play upload workflow tries production after each nightly and writes Google Play production in `docs/notes/external-status.md` when its answer changes, and an approval shows there as the first build accepted on production. A refusal, with Google's words, comes back here as a new request the same day.

**Opened 2026-11-23.** Once Play Console shows 14 days of 12 testers, it offers **Apply for production** (Dashboard, or Testing, Closed
testing). These answers come only from the record: the test's dates, the reports in `docs/notes/error-reports.md` and the release notes.
Two answers need a number only Play Console has; they say so in brackets. No tester is named. Once Google approves, the play upload
workflow sends each nightly to production by itself (entry 513).

### About your closed test

**How easy was it to recruit testers for your app?** Your choice; the record: twelve opted in within the first days and the count has
held, with no paid recruiting.

**Describe the engagement you received from testers during your closed test.**
> The closed test opened on 15 November 2026, and new builds that passed their checks went to testers through Google Play. Testers were
> people from the GroupLab Discord and visitors to grouplab.org/android-test/, which explains how to join. They used it the way the app
> is meant to be used, on their own targets. One tester went through every screen and Settings page on the first build and sent the
> app's own diagnostics; another photographed a sheet they had shot, corrected the count by hand, sent the target the hole finder
> had miscounted, with a note, and posted the same case with screenshots on the Discord. [Add the number of testers who installed it and
> any activity figure from Play Console's statistics.]

**Provide a summary of the feedback you received from testers, and how you collected it.**
> Feedback came two ways: Report a problem inside the app (Settings, Help and problems), which sends the app's log and diagnostics with
> the person's note, and the GroupLab Discord's bug-reports, feature-requests and help forums. Every report was read the same day. On
> Android: a first run through every screen found nothing wrong; a tap on the result picture that crashed an old build was already fixed
> in current builds; and on the 2 MOA sheet the printed center dots photographed darker than the rest of the print and were counted as
> shots, so real holes were flagged as several shots each, which was fixed. Testers on the other platforms in the same weeks asked for
> sessions with names of their own, a sheet's place in a printed set, and pooling a spare sheet in place of a spoiled one; all three were
> built.

### About your app

**Who is the intended audience of your app?**
> Adults who shoot at paper targets and want to measure their groups: hunters checking their zero,
> competitors, and handloaders comparing loads. The listing is rated for adults.

**Describe how your app provides value to users.**
> It turns a photograph of a shot target into the measurements a shooter otherwise works out with calipers: extreme spread, mean
> radius, the group's center against the point of aim, and how sure each figure is from the number of shots, in inches, centimeters, MOA
> or mils. It prints its own targets at an exact size, so the photograph can be measured accurately, and it keeps sessions so loads and
> days can be compared. It is free and open source, and sends nothing unless the person chooses to.

**How many installs do you expect your app to have in your first year?** Your estimate; pick the range you think fits.

### Production readiness

**What changes did you make to your app based on what you learned during closed testing?**
> The miscounted 2 MOA sheet: a dark mark lying wholly inside a printed center dot is now taken as the dot, not a shot (build 237),
> with a test made from the case. Sessions can be given names of their own (build 241). Each sheet of a printed set now prints its
> place in the set, and a spare sheet can stand in for a spoiled one when pooling a set (build 242).

**How did you decide that your app is ready for production?**
> Every build runs the automated test suite on Windows, macOS and Linux before it reaches anybody, and only a build that passes is
> sent to testers. Reports from testers were answered and fixed within days, the problems found were in measuring particular targets
> rather than in stability, and GroupLab 1.0 has been on Apple's App Store since 17 November.

**A good answer:** none needed; copy these into Play Console when it offers Apply for production, change what you like, then say it is
sent.

## 123. Mark your point of aim on Compare loads' pictures? One answer, whenever suits (suggestion 62)

**Answered 2026-11-26: (a)** (in the session: "62: a, leave the pictures as they are; the numbers say where each group sits"). Nothing changed; reply 62-3 tells the poster. **Opened 2026-11-26.** You said yes to suggestion 62 as recommended, and that is built: What the difference means, on the screen and on
the exported page, now says where each load's group sits from your aim and how far apart two loads' centers are, each with its range;
the export draws the range charts beside the groups and gives the shots needed as a table. The one part the recommendation left to you
is the pictures. Today each load's group is drawn about its own middle, by your choice in entry 309, so the pictures show shape and
size but not where each group landed. The poster asked for an X at the aim, which only means something if the groups are drawn about
the aim.

**What is needed:** one letter. (a) Leave the pictures as they are; the numbers say where each group sits. (b) The smallest change: the
view you get by tapping the pictures, where the loads are stacked on one picture, is drawn about the aim with an X there, and the
side-by-side pictures stay about their own middles. (c) Every picture, on the screen and the export, drawn about the aim with an X.

**A good answer:** "62: a", "62: b" or "62: c".

## 122. Take Mac 1.0.247 out of Apple's review: one yes, whenever suits (request 121)

**Answered 2026-11-26** ("cancel 247", in the session): Code took Mac 1.0.247 out of App Review through App Store Connect's API at 21:53 UTC (testflight.yml run 45908232329, its new withdraw input, request 122's one use); build 247 is never sent again and build 248 goes in by the half-hourly step. **Opened 2026-11-26.** Mac 1.0.247 is waiting for Apple's review and has exactly the fault Apple turned down 1.0 for: it closes the moment it opens, inside the sandbox every App Store copy runs in (request 121, in the archive, says how it was found). Left there, Apple will review it, turn it down again, and only then take the fixed build. Taken out now, the fixed build goes in as soon as Apple has processed it: the first nightly after the fix (248, building now) uploads it, and the half-hourly App Store step submits it by itself. A build you took back is never sent again (the App Store step now treats it like a turned-down one), so it does not matter whether you do this before or after build 248 arrives.

**What is needed, either way:** (a) reply "cancel 247" to the planning session and Code takes it out of review through App Store Connect's API, the one time a review in progress is cancelled; or (b) yourself: App Store Connect, Apps, GroupLab, the **macOS** column, version 1.0.247, then **Remove from Review** (Apple may call it **Cancel Submission**) and confirm. Nothing else to change there.

**A good answer:** "cancel 247" or "done" (you removed it), or "leave it" (Apple reviews 247, turns it down, and 248 follows).

## 121. Apple turned down GroupLab for Mac: copy Apple's words to the planning session (entry 516 section 2)

**Opened 2026-11-26.** App Store Connect shows the Mac's first App Store version, 1.0 (build 240), sent on 23 November, rejected by
App Review some time on 25 November; its review submission says "unresolved issues". Nothing told you, because the script put the
newest build on the version straight away and then spent a day asking Apple to review a submission Apple would not take back ("409 This
resource cannot be reviewed"). Both are fixed (entry 516): build 247 was resubmitted in its place at 08:52 UTC on 26 November, and a
rejection is now always written here. Apple's reason is only shown on App Store Connect's web page, never through the API Code reads, so if the
reason is something in the app or the listing, build 247 will be turned down for it too.

**What is needed:** App Store Connect, Apps, GroupLab, the **macOS** column, **App Review** (or the red "Rejected" message on the 1.0
page). Copy Apple's message, the guideline numbers and anything it asks for, and paste it to the planning session. Leave out any name
or email in it. Nothing else to do there: do not press Resubmit yourself, the workflow does it.

**A good answer:** Apple's words, pasted. If you would rather the Mac waits until the cause is fixed, say "pause the Mac" and Code stops
only the Mac's submissions.

**Answered 2026-11-26:** Apple's words, Guideline 2.1(a): "We were unable to review the app as it crashed on launch on Mac running macOS 27.2.1", on a MacBook Pro (14-inch, Nov 2024), reviewed 24 November; the crash logs Apple mentions did not show, and App Store Connect's API holds none either (no diagnostic logs on builds 240 or 247, no TestFlight crash feedback, nothing on the review submission). **The cause, found the same day on GitHub's Macs** (`mac-launch.yml`): inside Apple's sandbox, .NET started from its separate runtime libraries is refused macOS's LaunchServices, and the moment GroupLab makes its window application macOS stops it ("unable to get application ASN from launchservicesd ... aborting"). A ten line .NET program does the same; a ten line Swift program does not; the same .NET program published as one file runs. The Mac App Store copy is now published as one file, and GroupLab then passes its whole self-check inside the sandbox (reads the sample, saves a session, keeps a bookmark) and opens its window, with the hardened runtime as the store copy has it. The sandbox check in the nightly's Mac App Store job had been failing since 18 November and was put down to the test signature; it now stops the job, so a copy that fails there is never sent to Apple. Build 247 has the same fault, hence request 122.

## 120. Approve or change the sentence on which platforms are supported (entry 516 sections 3 and 4)

**Opened 2026-11-26.** The README, docs/PLATFORM-SUPPORT.md and grouplab.org's download page still say, in your words from entries 147
and 166, "Windows is the supported platform" and "Other platforms get proper attention once the pace of change slows and the Windows
application is generally working the way the developer wants it to", and of the Mac builds "These builds are an experiment rather than
a release". Since then GroupLab is on the App Store for iPhone and iPad (and tells iOS 18 to 25 that iOS 26 is the minimum supported),
the Mac copy has gone to the Mac App Store, Android is on Google Play's test, and every store follows the nightlies. Because the
sentences are recorded as your statement, Code changes nothing in them until you answer.

**Proposed replacement** (the planning session's draft): "Windows is where GroupLab is developed and tested by hand. iPhone and iPad on
iOS 26 or later are supported through the App Store, and Android 10 or later through the APK and Google Play's test. The Mac and Linux
builds are published and tested by the suite on every change, and reports from them are welcome." The Mac's "experiment rather than a
release" sentence would go, replaced by "The Mac build is signed and notarized, and is sent to the Mac App Store."

**A good answer:** "yes", or the words you would rather have, or "leave it". Tell the planning session; it comes back as an entry.

**Answered 2026-11-26:** use the proposed sentence as written, and the Mac line "The Mac build is signed and notarized, and is sent to the Mac App Store." Done the same day: docs/PLATFORM-SUPPORT.md carries both, "Other platforms get proper attention once the pace of change slows" is gone with the statement it belonged to, and the README and the download page are generated from it; the three old phrases are in docs/RETIRED-WORDING.json.

## 117. Should the bot edit its earlier Discord replies to the new last line? One yes or no, not urgent (entry 515)

**Opened 2026-11-23.** From entry 515 every reply the bot posts ends "This is an AI generated response." and names you nowhere. The
replies it posted before that, nine so far (reports 53, 55 twice, 57 twice, suggestion 56 twice, and questions 58 and 59), end "(Posted by
the GroupLab bot for Alan.)" and are left as they are. **A good answer:** "yes, edit them" (the bot changes only that last line, in place,
in each of its own messages) or "no, leave them".

**Answered 2026-11-23:** yes. At 22:28 UTC Claude Code edited all nine in place over ssh, changing only the last line to "This is an AI
generated response.": a dry run first (9 of 9 the bot's own, each ending with the old line), then every message's words saved to
`/home/ubuntu/grouplab-server/backups/2026-11-23T222816Z-discord-replies-old-line/messages.json` before the first edit, then the edit
(9 edited), and a second dry run found nothing left to change. Nobody was notified. Recorded in `docs/RESTORE.md`, with the undo.

## 116. Should the next iPhone version go to the App Store now? One question, a minute, whenever suits (request 115's first help thread)

**Opened 2026-11-23.** Quack asked in the help forum (question 59) why the App Store still refuses GroupLab on an iPhone XS Max on
iOS 18.7. The App Store copy is version 1.0, build 226, made before entry 505 lowered the floor, so it needs iOS 26. Every build since
236 installs on iOS 18 to 25 with your "not supported" warning, but only through TestFlight, and since entry 500 the public is no longer
invited there. So a person on iOS 18 to 25 has no way to install GroupLab until a newer App Store version is submitted, and that is your
word, as it was for 1.0 (entry 505 section 8; the planning session's note after entry 511). The reply posted to Quack says the developer
has the question and gives no date.

**A good answer:** (a) yes, submit the newest iPhone build as version 1.1 now; (b) not yet, wait for something first (say what); or (c)
leave it, the App Store stays at 1.0 for now. With (a), Claude Code sends it for Apple's review the way 1.0 went (entry 491) and tells Quack in the
thread once Apple releases it.

## 115. The Discord bot reads help and support too, and marks every new message for Claude Code to answer, one look and one paste, about five minutes, whenever suits (entry 512)

**Opened 2026-11-23.** You asked for Claude Code to read and answer every message in the help, support, feature-requests and
bug-reports forums. The bot now files each help or support thread as a report labelled `question` (and posts no "filed" line there,
because Claude Code answers it instead), and labels any report `new-reply` whenever anybody but you writes in its thread, reopening it
if closed. Your own messages are marked as yours and label it `alan-replied`, so Claude Code never answers over you. It finds the
forums by name whatever the case or a leading emoji. It is written and tested (84 checks); installing it needs today's server backup
confirmed first, which Claude Code cannot see (RESTORE.md rule 5).

**First, one look:** in the Oracle console, **Storage**, **Block Storage**, **Boot Volume Backups**: is there a backup created in the
last day? If there is none, stop and say so instead.

**Then this paste**, in your usual bash session on the server. It fetches the six files at ddb1e8fd and checks each against the
repository, shows every forum the bot can see and what it would file, without filing or posting anything (and stops if a forum is not
found or the bot lacks a permission in one, naming the permission), backs up the bot's script, installs the new one, runs it once
(which files the help and support threads already there, and posts nothing in them), shows its log and timer, and checks both sites.

```
mkdir -p /home/ubuntu/grouplab-server-512 && cd /home/ubuntu/grouplab-server-512 && for f in install.py grouplab-change-backup.py grouplab-discord-worker.py grouplab-set-discord-token grouplab-discord-worker.service grouplab-discord-worker.timer; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/ddb1e8fd/website/server/$f" || { echo "STOP: $f could not be fetched"; break; }; done; printf '%s\n' 'b76c3e8fe6a37df0cdedc2c6e46a46dec93abda2335da812d087e03ea1f137ed  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' '1ec49d481815e5264f351ca5e4ae421e6e291c4ff888067c10682e1b193dd7a5  grouplab-discord-worker.py' '82fca876d79928b20520154ec424b8530465b9b49bb055bb0a33d1d0d3220fb7  grouplab-set-discord-token' '9fab3f90ad7202f01d47f217e016a9c3f3caa43fd139cbd970c92f4507d607ec  grouplab-discord-worker.service' '759a3ced54099155cc524aed9c83879f5fd4148bf2c97445e1cfcbe50cc0de3f  grouplab-discord-worker.timer' | sha256sum -c || { echo "STOP: a file is not what the repository holds"; false; } && sudo systemd-run --quiet --wait --pipe --collect -p LoadCredential=discord-token:/etc/grouplab/discord-token -p LoadCredential=github-token:/etc/grouplab/error-token /usr/bin/python3 /home/ubuntu/grouplab-server-512/grouplab-discord-worker.py --dry-run > dry-run.txt; d=$?; cat dry-run.txt; if [ $d -eq 3 ]; then echo "STOP: the bot lacks a permission named above; give it there, then paste this again"; false; elif [ $d -ne 0 ]; then echo "STOP: the dry run did not finish"; false; elif grep -q 'no forum by that name' dry-run.txt; then echo "STOP: a forum was not found by its name; paste back what it printed"; false; fi && sudo python3 grouplab-change-backup.py --label discord-worker-questions --file /usr/local/sbin/grouplab-discord-worker.py || { echo "STOP: the backup did not finish"; false; } && sudo python3 install.py --discord || { echo "STOP: the install did not finish"; false; } && sudo systemctl start grouplab-discord-worker.service || { echo "STOP: the worker did not run; its log follows"; false; }; sudo tail -n 15 /home/airwolf/logs/grouplab-discord-worker.log; systemctl list-timers grouplab-discord-worker.timer --no-pager; for s in grouplab.org pissinhot.com; do echo "$s $(curl -s -o /dev/null -w '%{http_code}' https://$s/)"; done
```

**A good result:** six `OK`; `dry run: forums found: bug-reports, feature-requests, help, support`; a `forum channel` line for each
forum the bot can see, saying which it reads; a line for help and for support saying how many posts would be filed; `dry run: the
bot may post in the threads of bug-reports, feature-requests, help, support`; the backup folder's name; the install's done; a log with
`found the help forum`, `found the support forum` and a line `in help: issue #...` or `in support: issue #...` for each thread there, and
no Traceback or STOP; the timer listed with its next run within five minutes; and `grouplab.org 200` and `pissinhot.com 200`. **If it
stops on a permission**, the line above the STOP names it and the forum, for example "give its role Send Messages in Threads and Read
Message History there": in Discord, open that forum's settings, Permissions, add the bot's role and turn those on, then paste again.
**A good answer:** paste back what it printed. **To undo:** `sudo install -m 755 -o root -g root` the backup folder's copy of the script
over `/usr/local/sbin/grouplab-discord-worker.py`; reports already filed stay filed. **To stop posting without undoing anything:** the
`discord-replies/PAUSED` switch near the top of this file.

## 114. Should a session's name also print in the load block's square? One question, a minute, whenever suits (entry 511 section 1)

**Answered 2026-11-23:** left to the planning session, which chose (b), carefully (entry 512 section 3): a name typed on Targets before printing prints in the square beside the code, and each sheet of a set prints its place in the set large ("2 of 3"); the code keeps its size and quiet zone, and a name that does not fit is cut with an ellipsis.

**Opened 2026-11-23.** Sessions now have names of their own (suggestion 56, in nightly 241): Rename in Session records or F2 on the
computer, "Name this session" at the top of the analysis screen, and on the phone the result page and Rename a session. The same tester
asked in report 55's thread for a big sheet number and a short tag in the square at the bottom right of a filled load block, and you
said later, with session names. **What is needed:** whether a session's name should also print in that square. **Why it matters:** the
square holds the code GroupLab may read back from the sheet, and since report 55's fix it prints the serial in words when there is no
code; a name would go beside or under them, and a name typed after printing cannot be on paper already printed, so it would only help a
sheet named before it is printed. **A good answer** is one of: (a) yes, print the name in the square when one is typed on Targets before
printing, beside the code; (b) yes, and the big sheet number too (1, 2, 3 for each sheet of a set); (c) no, leave the square as it is
now; or anything else in your own words.

## 113. The Discord bot posts Claude Code's replies itself, one look and one paste, about five minutes, whenever suits (entry 511 section 2)

**Answered 2026-11-23:** Alan checked that day's Oracle boot volume backup and ran the paste at 08:03 UTC: six files OK, the dry run found both forums with every post filed and the bot allowed to post in both, the backup `2026-11-23T080353Z-discord-worker-replies`, the timer active, both sites 200, no STOP. The log shows 53-1, 55-1, 56-2 and 57-1 posted at 08:04 UTC. Claude Code confirmed over ssh that the installed worker matches 9cf53235; recorded in `docs/RESTORE.md` (entry 512).

**Opened 2026-11-23.** You asked for Claude Code's replies to go into the Discord threads without you copying them. Claude Code now
writes each reply as a file in `discord-replies/` in the private grouplab-crash-reports repository, and the bot posts it: once, in the
thread the report came from, as plain text with mentions switched off so nobody is pinged, ending "(Posted by the GroupLab bot for
Alan.)", at most five a run. It adds the words and the link to the report. It does not post in a thread that is locked or gone, or
where you have written since the reply was, and it waits for the nightly a reply speaks of. The bot token stays on the server; the
bot uses the GitHub token it already has. It is written and tested (68 checks); installing it needs today's server backup confirmed
first, which Claude Code cannot see (RESTORE.md rule 5). Four replies are waiting: reports 53, 55 and 57, and suggestion 56.

**First, one look:** in the Oracle console, **Storage**, **Block Storage**, **Boot Volume Backups**: is there a backup created in the
last day? If there is none, stop and say so instead.

**Then this paste**, in your usual bash session on the server. It fetches the six files at 9cf53235 and checks each against the
repository, shows what the bot would file and post without doing either (and stops if the bot may not post in a forum's threads),
backs up the bot's script, installs the new one, runs it once (which posts the replies that are ready), shows its log and timer, and
checks both sites.

```
mkdir -p /home/ubuntu/grouplab-server-511 && cd /home/ubuntu/grouplab-server-511 && for f in install.py grouplab-change-backup.py grouplab-discord-worker.py grouplab-set-discord-token grouplab-discord-worker.service grouplab-discord-worker.timer; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/9cf53235/website/server/$f" || { echo "STOP: $f could not be fetched"; break; }; done; printf '%s\n' 'b76c3e8fe6a37df0cdedc2c6e46a46dec93abda2335da812d087e03ea1f137ed  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' 'bddba5d8f13d51b359444c92ff83a57f83288759791eed02e105295990175a2c  grouplab-discord-worker.py' '82fca876d79928b20520154ec424b8530465b9b49bb055bb0a33d1d0d3220fb7  grouplab-set-discord-token' '9fab3f90ad7202f01d47f217e016a9c3f3caa43fd139cbd970c92f4507d607ec  grouplab-discord-worker.service' '759a3ced54099155cc524aed9c83879f5fd4148bf2c97445e1cfcbe50cc0de3f  grouplab-discord-worker.timer' | sha256sum -c || { echo "STOP: a file is not what the repository holds"; false; } && sudo systemd-run --quiet --wait --pipe --collect -p LoadCredential=discord-token:/etc/grouplab/discord-token -p LoadCredential=github-token:/etc/grouplab/error-token /usr/bin/python3 /home/ubuntu/grouplab-server-511/grouplab-discord-worker.py --dry-run > dry-run.txt; d=$?; cat dry-run.txt; [ $d -eq 0 ] || { echo "STOP: the dry run did not finish"; false; } && ! grep -q 'may NOT post' dry-run.txt || { echo "STOP: the bot may not post in a forum's threads; give its role Send Messages in Threads there, then paste this again"; false; } && sudo python3 grouplab-change-backup.py --label discord-worker-replies --file /usr/local/sbin/grouplab-discord-worker.py || { echo "STOP: the backup did not finish"; false; } && sudo python3 install.py --discord || { echo "STOP: the install did not finish"; false; } && sudo systemctl start grouplab-discord-worker.service || { echo "STOP: the worker did not run; its log follows"; false; }; sudo tail -n 15 /home/airwolf/logs/grouplab-discord-worker.log; systemctl list-timers grouplab-discord-worker.timer --no-pager; for s in grouplab.org pissinhot.com; do echo "$s $(curl -s -o /dev/null -w '%{http_code}' https://$s/)"; done
```

**A good result:** six `OK`; `dry run: forums found: bug-reports, feature-requests`; `dry run: the bot may post in the threads of
bug-reports, feature-requests`; `dry run: replies: 4 waiting` with `would be posted in thread` for 53-1.md, 55-1.md, 56-2.md and 57-1.md; the backup folder's name; the install's done; a log with a
line `reply ...: posted in thread ...` for each of those and no Traceback or STOP; the timer
listed with its next run within five minutes; and `grouplab.org 200` and `pissinhot.com 200`. **A good answer:** paste back what it
printed. **To undo:** `sudo install -m 755 -o root -g root` the backup folder's copy of the script over
`/usr/local/sbin/grouplab-discord-worker.py`; messages already posted stay in Discord and can be deleted there by hand. **To stop
posting without undoing anything:** the `discord-replies/PAUSED` switch near the top of this file.

## 112. The Discord bot reopens a closed report when somebody replies, one look and one paste, about five minutes, whenever suits (entry 510 section 2)

**Answered 2026-11-23:** Alan checked that day's Oracle boot volume backup and ran the paste: six files OK, the dry run found both forums with nothing unfiled, the backup `2026-11-23T043024Z-discord-worker-new-reply`, the timer active, both sites 200, no STOP. Claude Code confirmed the installed worker matches the repository and that its runs since finish cleanly; recorded in `docs/RESTORE.md`.

**Opened 2026-11-22.** The tester's reply with a screen recording sat for two days on report 53, which was already closed, because
the bot adds a reply as a comment and the check Claude Code runs reads open reports only. The new bot reopens a closed report and
labels it `new-reply` when anybody but you (the Discord server's owner) replies in its thread; your own answers stay comments and
reopen nothing. It is written and tested (45 checks); installing it on the server needs today's server backup confirmed first, which
Claude Code cannot see (RESTORE.md rule 5). Until it is installed, Claude Code checks closed reports for replies itself, so nothing is
missed meanwhile.

**First, one look:** in the Oracle console, **Storage**, **Block Storage**, **Boot Volume Backups**: is there a backup created in the
last day? If there is none, stop and say so instead.

**Then this paste**, in your usual bash session on the server. It fetches the six files at 3034cd23 and checks each against the
repository, shows what the bot would file without filing anything, backs up the bot's script, installs the new one, runs it once,
shows its log and timer, and checks both sites.

```
mkdir -p /home/ubuntu/grouplab-server-510 && cd /home/ubuntu/grouplab-server-510 && for f in install.py grouplab-change-backup.py grouplab-discord-worker.py grouplab-set-discord-token grouplab-discord-worker.service grouplab-discord-worker.timer; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/3034cd23/website/server/$f" || { echo "STOP: $f could not be fetched"; break; }; done; printf '%s\n' 'b76c3e8fe6a37df0cdedc2c6e46a46dec93abda2335da812d087e03ea1f137ed  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' 'b6821c3ee7b6f511016f51c530527a9799504e52f53057d5e64cdf90ece00abd  grouplab-discord-worker.py' '82fca876d79928b20520154ec424b8530465b9b49bb055bb0a33d1d0d3220fb7  grouplab-set-discord-token' '9fab3f90ad7202f01d47f217e016a9c3f3caa43fd139cbd970c92f4507d607ec  grouplab-discord-worker.service' '759a3ced54099155cc524aed9c83879f5fd4148bf2c97445e1cfcbe50cc0de3f  grouplab-discord-worker.timer' | sha256sum -c || { echo "STOP: a file is not what the repository holds"; false; } && sudo systemd-run --quiet --wait --pipe --collect -p LoadCredential=discord-token:/etc/grouplab/discord-token /usr/bin/python3 /home/ubuntu/grouplab-server-510/grouplab-discord-worker.py --dry-run || { echo "STOP: the dry run did not finish"; false; } && sudo python3 grouplab-change-backup.py --label discord-worker-new-reply --file /usr/local/sbin/grouplab-discord-worker.py || { echo "STOP: the backup did not finish"; false; } && sudo python3 install.py --discord || { echo "STOP: the install did not finish"; false; } && sudo systemctl start grouplab-discord-worker.service || { echo "STOP: the worker did not run; its log follows"; false; }; sudo tail -n 15 /home/airwolf/logs/grouplab-discord-worker.log; systemctl list-timers grouplab-discord-worker.timer --no-pager; for s in grouplab.org pissinhot.com; do echo "$s $(curl -s -o /dev/null -w '%{http_code}' https://$s/)"; done
```

**A good result:** six `OK`; `dry run: forums found: bug-reports, feature-requests` with a line for each forum; the backup folder's
name; the install's done; a log with no Traceback or STOP (a line `issue #N: reopened for a new reply in its thread` only if somebody
other than you has replied on a closed report since); the timer listed with its next run within five minutes; and `grouplab.org 200`
and `pissinhot.com 200`. **A good answer:** paste back what it printed. **To undo:** `sudo install -m 755 -o root -g root` the backup
folder's copy of the script over `/usr/local/sbin/grouplab-discord-worker.py`; reports it reopened stay open until Claude Code closes
them.

## 110. Three Apple steps for GroupLab on the Mac App Store, about fifteen minutes, whenever suits (entry 501)

**Answered 2026-11-18:** Alan added macOS to GroupLab's App Store record (macOS App 1.0, Prepare for Submission) and set MACOS_INSTALLER_CERT_P12, MACOS_INSTALLER_CERT_PASSWORD and MACOS_STORE_PROFILE (the profile "GroupLab Mac App Store", Mac App Store Connect, org.grouplab.app, the Apple Distribution certificate). First numbered 107, which the Discord tester notes already had; renumbered 110 the same day. With them, nightly 233's Mac App Store copy was signed, packaged and sent to TestFlight (run 44409935372), Apple processed it as valid, and GroupLab Team has it (run 44411686807); nothing submitted. Opening it on a real Mac is request 111. The request as it was follows.

**Why:** you asked for the desktop application on the Mac App Store. It goes on GroupLab's existing App Store record as a second
platform (one listing, so buying or installing on one counts on the other; Apple calls it universal purchase), signed with the same
Apple Distribution certificate as the iPhone build, which already works for Mac apps. Apple wants two more things only you can make: a
**Mac Installer Distribution** certificate, which signs the installer package Apple takes for a Mac app, and a **Mac App Store**
provisioning profile. Nothing here submits anything for review; the Mac build goes to TestFlight's internal group only, and submission
waits for your word as 1.0 for the iPhone did. Keep every file below in `C:\Dev\keys\apple\`, which I never open.
**Needed, in order** (the shell is Git Bash in MobaXterm, in `C:\Dev\keys\apple`):

1. **macOS on the app record.** appstoreconnect.apple.com, Apps, GroupLab. In the left column, under the iOS App heading, the **+** beside
   the platforms (Add Platform), **macOS**. Done: a macOS App heading appears under iOS App. If Apple does not offer macOS there, say so
   and stop.
2. **A certificate request and the installer certificate.** In Git Bash, with your Apple ID's email in place of the words:
   `openssl req -new -newkey rsa:2048 -nodes -keyout grouplab-mac-installer.key -out grouplab-mac-installer.csr -subj "/emailAddress=YOUR-APPLE-ID-EMAIL/CN=Alan Hayes/C=US" || { echo "STOP: the request was not made"; false; }`
   Then developer.apple.com, Certificates, Identifiers & Profiles, Certificates, the + button, **Mac Installer Distribution**, Continue,
   choose `grouplab-mac-installer.csr`, Continue, Download, and save the `.cer` in the same folder as `mac_installer.cer` (rename it if
   Apple named it otherwise). Then, choosing a password when asked:
   `openssl x509 -inform DER -in mac_installer.cer -out mac_installer.pem && openssl pkcs12 -export -inkey grouplab-mac-installer.key -in mac_installer.pem -out grouplab-mac-installer.p12 -certpbe PBE-SHA1-3DES -keypbe PBE-SHA1-3DES -macalg sha1 && base64 -w0 grouplab-mac-installer.p12 | gh secret set MACOS_INSTALLER_CERT_P12 -R oRAirwolf/grouplab || { echo "STOP: the installer certificate did not reach GitHub"; false; }`
   then `gh secret set MACOS_INSTALLER_CERT_PASSWORD -R oRAirwolf/grouplab` and paste the same password. Done: both names are listed by
   `gh secret list -R oRAirwolf/grouplab`.
3. **The Mac App Store profile.** Certificates, Identifiers & Profiles, Profiles, the + button, under Distribution **Mac App Store
   Connect**, Continue, App ID `org.grouplab.app`, the **Apple Distribution** certificate you made for the iPhone (request 55), name
   `GroupLab Mac App Store`, Generate, Download. Then
   `base64 -w0 GroupLab_Mac_App_Store.provisionprofile | gh secret set MACOS_STORE_PROFILE -R oRAirwolf/grouplab || { echo "STOP: the profile did not reach GitHub"; false; }`
   (use the downloaded file's name if it differs). Done: listed. If `org.grouplab.app` is not in the App ID list for a Mac profile, say so.

**A good answer:** "Mac App Store steps done", or which step Apple would not let you do and what it said. Until the three secrets are
there, the Mac App Store build is made unsigned and sent nowhere, and the Mac download stays exactly as it is.

## 109. The Discord bot reads feature-requests too, one look and one paste, about five minutes, whenever suits (entry 492)

**Answered 2026-11-16 (entry 494 section 1):** Alan checked the Oracle boot volume backup and ran the paste at 11:49 UTC. Six
`OK`, the dry run found both forums, the backup folder is `2026-11-16T114908Z-discord-worker-suggestions`, the install and its run
filed the two feature-requests posts as issues 48 and 49 with no Traceback or STOP, and both sites answered 200. Recorded in
`docs/RESTORE.md`. The request as it was follows.

**Opened 2026-11-16.** You said yes to the feature-requests forum. The bot now files a post there as a GitHub issue labelled
`suggestion`, as it files bug reports; Claude Code assesses each in `docs/notes/suggestions.md` and builds nothing without your yes.
The new bot is written and tested; installing it on the server needs today's server backup confirmed first, which Claude Code cannot
see (RESTORE.md rule 5).

**First, one look:** in the Oracle console, **Storage**, **Block Storage**, **Boot Volume Backups**: is there a backup created today,
about 09:00 UTC? If there is none from the last day, stop and say so instead.

**Then this paste**, in your usual bash session on the server. It fetches the six files at 05b289ab and checks each against the
repository, backs up the bot's script, shows what the new bot would file without filing anything (the proof the entry asks for), then
installs it, runs it once, shows its log and checks both sites.

```
mkdir -p /home/ubuntu/grouplab-server-492 && cd /home/ubuntu/grouplab-server-492 && for f in install.py grouplab-change-backup.py grouplab-discord-worker.py grouplab-set-discord-token grouplab-discord-worker.service grouplab-discord-worker.timer; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/05b289ab/website/server/$f" || { echo "STOP: $f could not be fetched"; break; }; done; printf '%s\n' 'b76c3e8fe6a37df0cdedc2c6e46a46dec93abda2335da812d087e03ea1f137ed  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' '4a69a5ad8fd6c584bc01cc61ad24a470288e38769f7f29ad0f414dc94d7ccf24  grouplab-discord-worker.py' '82fca876d79928b20520154ec424b8530465b9b49bb055bb0a33d1d0d3220fb7  grouplab-set-discord-token' '9fab3f90ad7202f01d47f217e016a9c3f3caa43fd139cbd970c92f4507d607ec  grouplab-discord-worker.service' '759a3ced54099155cc524aed9c83879f5fd4148bf2c97445e1cfcbe50cc0de3f  grouplab-discord-worker.timer' | sha256sum -c || { echo "STOP: a file is not what the repository holds"; false; } && sudo systemd-run --quiet --wait --pipe --collect -p LoadCredential=discord-token:/etc/grouplab/discord-token /usr/bin/python3 /home/ubuntu/grouplab-server-492/grouplab-discord-worker.py --dry-run || { echo "STOP: the dry run did not finish"; false; } && sudo python3 grouplab-change-backup.py --label discord-worker-suggestions --file /usr/local/sbin/grouplab-discord-worker.py || { echo "STOP: the backup did not finish"; false; } && sudo python3 install.py --discord || { echo "STOP: the install did not finish"; false; } && sudo systemctl start grouplab-discord-worker.service || { echo "STOP: the worker did not run; its log follows"; false; }; sudo tail -n 20 /home/airwolf/logs/grouplab-discord-worker.log; for s in grouplab.org pissinhot.com; do echo "$s $(curl -s -o /dev/null -w '%{http_code}' https://$s/)"; done
```

**A good result:** six `OK`; `dry run: forums found: bug-reports, feature-requests`, a `bug-reports:` line saying 0 would be filed, and
a `feature-requests:` line saying how many posts would be filed (at least 1, the printer post that became entry 493); the backup
folder's name; the install's done; a log ending with `found the feature-requests forum` and an `issue #` line for each of those posts,
with no Traceback or STOP; and `grouplab.org 200` and `pissinhot.com 200`. The bot thanks each poster once in their thread, as it does
for bug reports. **A good answer:** paste back what it printed. **To undo:** `sudo install -m 755 -o root -g root` the backup folder's
copy of the script over `/usr/local/sbin/grouplab-discord-worker.py`; the issues it filed stay filed.


## 108. Accept Apple's pending agreement, so App Store Connect stops refusing GroupLab's requests (entry 486 section 1)

**Answered 2026-11-15 (entry 487 section 0):** Alan accepted the updated Apple Developer Program License Agreement (dated 2026-10-29)
at developer.apple.com, and the Free Apps Agreement shows Active from 2026-11-15. The request was never open here: the planning
session's audit of 2026-11-13 asked for it, and Alan had signed before Code next ran.

**What it was.** From 2026-11-13 15:24 UTC the TestFlight status check read "App Store Connect refused a request (403 This request
requires an in-effect agreement that has not been signed or has expired.)", so a nightly's iPhone and iPad upload would have been
refused too. The fix was to accept the pending agreement in App Store Connect, under Business, and on developer.apple.com.

## 107. Say yes (or no) to GroupLab posting the tester notes and thanks on the Discord for you, two minutes, whenever suits (entry 462 section 5)

**Answered 2026-10-21 (entry 466):** not for now. Alan, after reading drafts of what the script would post: "Lets just not do the notes for now." This replaces the yes of entry 464 section 0. The script and its step stay in place and switched off, no webhook is asked for, and the "For ..." notes stay in for-alan.md for Alan to pass on by hand. If it is ever taken up again: a note ends at its own end, anything with a path or another heading is refused, the wording is rewritten short and casual in Alan's voice, and drafts go to a private channel first.

**Opened 2026-10-21.** Today the "For Quack" lines in this file wait for you to pass them on by hand. Entry 462 section 5 asks for that
to be automated but kept off until you say yes, because it posts in the server in your name. What is prepared: `scripts/tester-notes.py`
gathers each new "For ..." note once its fix is in a published nightly and posts it as written here, opening the way you would
("Hey Quack, thank you for the keyboard report..."), through a Discord webhook in the channel you choose. The notes already in this
file are taken as passed on by you, so only new ones go; say if any of them never reached the tester. It runs after each nightly, posts each note once, and is switched off until a secret named
`DISCORD_TESTERS_WEBHOOK` exists. Every draft it would have posted is listed in the nightly's summary meanwhile, so you can read a few
first.

If yes: in Discord, the channel's **Edit Channel**, **Integrations**, **Webhooks**, **New Webhook**, name it GroupLab, **Copy Webhook
URL**. Then in PowerShell, in `C:\Dev\grouplab`, paste this and paste the address when it asks (it is not shown or saved anywhere else):

```
gh secret set DISCORD_TESTERS_WEBHOOK -R oRAirwolf/grouplab; if ($?) { echo "OK: set" } else { echo "STOP: the secret was not set" }
```

A good result: `OK: set`. **A good answer** is any of: "yes, in #channel", "no", or "yes but show me ten drafts first".

## 103. One question for your friend's copy of Litz's book, a minute once you hear back (entry 456)

**Answered 2026-10-20:** Alan, from the book: Top Gun's group size is the extreme spread of five-shot groups. GroupLab now sets each group beside the trend on that basis, the average five-shot extreme spread its sigma implies, on the computer and the phone.

**Why:** GroupLab is adding Bryan Litz's Top Gun figure, the average group a rifle of that weight and load is expected to shoot. It shows
the figure as Litz states it until we know what it measures, because comparing it with GroupLab's own group figures needs that.
**The question:** does Modern Advancements in Long Range Shooting, Volume III, chapter 3, say how many shots Top Gun's group size is
from, and whether it is extreme spread (the widest distance between two holes)? You said you are asking your friend (2026-10-19).
**A good answer:** the shot count and the measure, for example "5-shot groups, extreme spread", or a photo of the page that says it.

## 102. The Discord bot puts pictures on their issues, one paste, about five minutes, whenever suits (entry 429)

**Answered 2026-10-16 (07:45 UTC):** Alan ran the paste as written: all six files `OK`, the backup `/home/ubuntu/grouplab-server/backups/2026-10-16T074457Z-discord-worker-attachments`, the install done (it also kept `/usr/local/sbin/grouplab-discord-worker.py.20261016-014457.bak`), `OK: the token can put attachments on issues`, and the worker's log clean, with no `Traceback` and no `STOP`. Recorded in `docs/RESTORE.md`.

**Why:** with your word, the bot now puts each picture posted with a Discord bug report onto its private GitHub issue, so it can be
seen there and not only on this computer. The six pictures already filed (issues #30 to #34) are on their issues now. The server
still runs the old bot, so the next picture posted would only be kept privately. Nothing else on the server changes: only the bot's
own script, which is backed up first. The paste also proves your token change worked, by saving one small text file into the
crash-reports repository the way the bot will.

**Steps:** in MobaXterm, in your usual bash session on the server, one paste. It fetches the files, checks each against the
repository, backs up the bot's script, installs the new one, checks the token can save files, and runs the bot once:

    mkdir -p /home/ubuntu/grouplab-server-429 && cd /home/ubuntu/grouplab-server-429 && for f in install.py grouplab-change-backup.py grouplab-discord-worker.py grouplab-set-discord-token grouplab-discord-worker.service grouplab-discord-worker.timer; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/5baf3bbf/website/server/$f" || { echo "STOP: $f could not be fetched"; break; }; done; printf '%s\n' 'b76c3e8fe6a37df0cdedc2c6e46a46dec93abda2335da812d087e03ea1f137ed  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' 'aad44a75387a1d99c2a71ae763eeb7881450ef2b5599b13d0d0c7789ae683c17  grouplab-discord-worker.py' '82fca876d79928b20520154ec424b8530465b9b49bb055bb0a33d1d0d3220fb7  grouplab-set-discord-token' '9fab3f90ad7202f01d47f217e016a9c3f3caa43fd139cbd970c92f4507d607ec  grouplab-discord-worker.service' '759a3ced54099155cc524aed9c83879f5fd4148bf2c97445e1cfcbe50cc0de3f  grouplab-discord-worker.timer' | sha256sum -c || { echo "STOP: a file is not what the repository holds"; false; } && sudo python3 grouplab-change-backup.py --label discord-worker-attachments --file /usr/local/sbin/grouplab-discord-worker.py || { echo "STOP: the backup did not finish"; false; } && sudo python3 install.py --discord || { echo "STOP: the install did not finish"; false; } && sudo python3 -c 'import importlib.util as u; s=u.spec_from_file_location("w","/usr/local/sbin/grouplab-discord-worker.py"); w=u.module_from_spec(s); s.loader.exec_module(w); l,f=w.put_on_issue(open("/etc/grouplab/error-token").read().strip(),"discord/check/entry-429.txt",b"The Discord worker can put attachments on issues (entry 429).\n","Entry 429: the worker token can write contents"); print("OK: the token can put attachments on issues" if l else "STOP: the token cannot put attachments on issues ("+f+")")' && sudo systemctl start grouplab-discord-worker.service || { echo "STOP: the worker did not run; its log follows"; false; }; sudo tail -n 20 /home/airwolf/logs/grouplab-discord-worker.log

**A good result:** six lines ending `OK`, a line `done:` naming the backup folder, the install's own lines ending `done`, then
`OK: the token can put attachments on issues`, then the log's last lines with no `Traceback` and no `STOP`. `STOP: the token cannot put
attachments on issues (GitHub answered 403)` means the token still lacks Contents: Read and write on grouplab-crash-reports; the bot
still files every post and says on each issue that its picture could not be put there.

**A good answer:** the last lines it printed.

## 99. Which reply Quack's failed upload got, one read-only paste, two minutes, whenever suits (entry 418)


**Answered 2026-10-16:** the server's nginx logs are in Denver time (-0600), so this paste's UTC window found nothing. A corrected read-only paste over 11 October 19:00 to 12 October 04:59 local found the failed upload at 11/Oct/2026:20:53:26 -0600 with status 499 and 0 bytes (the connection closed before any reply), then 200 at 20:56, 21:02, 21:04 and 21:08, 429 at 21:09:50, and 200 at 22:00 and 22:01; the logs reach back to 21 September. Entry 418 section 1 is finished from it. **A paste that reads these logs uses Denver time** (-0600, and -0700 from 1 November).

**Why:** on 12 October the Send a target page told Quack it could not read the server's reply. That sentence means the reply
was not GroupLab's, most likely a "too large" page from Cloudflare or nginx, or a timeout. Code cannot reach the server's
logs itself (its connection is refused), and the fix's wording should say what really happened. Nothing waits on this: the new page is
built either way and says the status it gets.
**Steps:** paste this into your usual bash session on the server (MobaXterm). It only reads; it prints the time, the request, the status
and the size of every post to the upload page between 02:00 and 04:59 UTC on 12 October, and no addresses.

```
sudo sh -c 'n=0; for f in /var/log/nginx/domains/grouplab.org.log* /var/log/apache2/domains/grouplab.org.log*; do [ -e "$f" ] || continue; n=$((n+1)); echo "== $f"; case "$f" in *.gz) zcat "$f";; *) cat "$f";; esac | grep "12/Oct/2026:0[234]" | grep "/api/upload.php" | awk "{print \$4, \$6, \$7, \$9, \$10}"; done; [ "$n" -gt 0 ] || { echo "STOP: no grouplab.org access log was found under /var/log/nginx/domains or /var/log/apache2/domains"; false; }'
```
**A good answer:** the lines it printed, pasted back into the planning session. A line with 413 or 499 or 502 beside a POST is the one.

## 101. One word in the Claude Code session, so Discord pictures can go on their GitHub issues, one minute (entry 429)

**Answered 2026-10-15 (entry 429):** Alan sent the message in the session, adding that the `grouplab-error-reports` token now has Contents: Read and write on the crash-reports repository. The worker change is commit 5baf3bbf; the six pictures of #29 to #34 are on their issues; the server install is request 102.

**Why:** you said the Discord pictures may go on their GitHub issues, and that consent is now written down. The change that does it
(the bot saving each picture into the private crash-reports repository and showing it on its issue, and putting the six issues' pictures
there once) was stopped by Claude Code's own safety check, which treats moving people's posted pictures to another place as personal
data and wants your word in the session itself, not a note passed on. Nothing was changed on the server or on GitHub.

**Steps:** in the Claude Code session, send the message below. If you would rather the pictures stayed private after all, say that
instead and the consent will be marked withdrawn.

    Go ahead with entry 429 section 2: put the Discord attachments on their GitHub issues.

**A good answer:** that message. A server paste follows as its own request once the change is on main.

## 100. The Discord bot's fix, one paste, about five minutes, whenever suits (entry 427)

**Answered 2026-10-15 (entry 428):** Alan ran the paste as written at 08:56 UTC: six `OK`, the backup `/home/ubuntu/grouplab-server/backups/2026-10-15T085633Z-discord-worker-fix`, the install done with the units and token script unchanged and the token "already set, not read or printed", the timer started, and a log with no Traceback. The bot then filed four waiting posts as issues #31 to #34; #31, #32 and #33 were already fixed and are closed. Recorded in `docs/RESTORE.md`.

**Why:** request 98 worked: the bot found the forum and filed Quack's two posts as issues #29 and #30. Then it stopped on a picture in
the second thread that Discord's file store would not hand over, and it stops at the same place every five minutes, so no post after
it is filed (the report about the selected shot being hard to see is probably one of them). The cause is found and fixed: Discord's
file store refuses Python's own name for itself, so the bot now fetches pictures under its own name, says in the issue when a picture
cannot be fetched instead of stopping, and one post that goes wrong never stops the others. Both issues it filed are already fixed and
closed. Nothing else on the server changes: only the bot's own script, which is backed up first.

**Steps:** in MobaXterm, in your usual bash session on the server, one paste. It fetches the files, checks each against the
repository, backs up the bot's script, installs the new one and runs it once:

    mkdir -p /home/ubuntu/grouplab-server-427 && cd /home/ubuntu/grouplab-server-427 && for f in install.py grouplab-change-backup.py grouplab-discord-worker.py grouplab-set-discord-token grouplab-discord-worker.service grouplab-discord-worker.timer; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/a3ea5ecf/website/server/$f" || { echo "STOP: $f could not be fetched"; break; }; done; printf '%s\n' 'b76c3e8fe6a37df0cdedc2c6e46a46dec93abda2335da812d087e03ea1f137ed  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' 'a58a6c8709636b544985206a3c767f25b574f665ba59445fbf3dd0537d93c27f  grouplab-discord-worker.py' '82fca876d79928b20520154ec424b8530465b9b49bb055bb0a33d1d0d3220fb7  grouplab-set-discord-token' '9fab3f90ad7202f01d47f217e016a9c3f3caa43fd139cbd970c92f4507d607ec  grouplab-discord-worker.service' '759a3ced54099155cc524aed9c83879f5fd4148bf2c97445e1cfcbe50cc0de3f  grouplab-discord-worker.timer' | sha256sum -c || { echo "STOP: a file is not what the repository holds"; false; } && sudo python3 grouplab-change-backup.py --label discord-worker-fix --file /usr/local/sbin/grouplab-discord-worker.py || { echo "STOP: the backup did not finish"; false; } && sudo python3 install.py --discord || { echo "STOP: the install did not finish"; false; } && sudo systemctl start grouplab-discord-worker.service || { echo "STOP: the worker did not run; its log follows"; false; }; sudo tail -n 20 /home/airwolf/logs/grouplab-discord-worker.log

**A good result:** six lines ending `OK`, a line `done:` naming the backup folder, the install's own lines ending `done`, then the
log's last lines with no `Traceback` and no `STOP`, and a line "thread ...: issue #..." for each post that was waiting. A line
"thread ...: not filed this run" means that one post went wrong and the rest went on; say which.

**A good answer:** the last lines it printed.

## 98. A Discord bot that files the bug-reports forum by itself, about fifteen minutes, whenever suits (entry 419)

**Answered 2026-10-15 (entries 426 and 427):** Alan ran steps 1 to 3 on the evening of 14 October with the planning session's pastes at commit 77b3db39, because e959956a, which this paste first named, had been rebased away and GitHub answered 404 for it (the paste below now names 77b3db39; the six files are the same). Six `OK`, the backup `/home/ubuntu/grouplab-server/backups/2026-10-15T041559Z-discord-worker`, a clean dry run, the token written, and the first run filed issues #29 and #30 and then stopped on an attachment it could not fetch. Request 100 installs the fix.

**Why:** you asked for bug reports posted in the GroupLab Discord's bug-reports forum to be filed automatically. A small worker on the
server will read that forum every five minutes, file each new post as an issue in the private crash-reports repository, and reply once
in the thread, "Thank you, this is filed for the developer." It needs a bot of its own in Discord, which only you can make.
**All three steps are ready** (the worker is built and tested, entry 419).
1. Open https://discord.com/developers/applications, choose **New Application**, name it **GroupLab Bug Filer**, and create it. Under
   **Bot**, turn on **Message Content Intent** and save. Press **Reset Token**, copy the token, and keep it only until step 3; do not
   paste it anywhere else, not in a chat, a file or the planning session.
2. Under **OAuth2**, **URL Generator**: tick the scope **bot**, then the permissions **View Channels**, **Read Message History** and
   **Send Messages in Threads**, nothing else. Open the URL it makes, choose the GroupLab server and authorise. In the bug-reports
   forum's own permissions, check the bot's role can see the forum.
3. **The install, in two pastes**, in MobaXterm, in your usual bash session on the server. **Step 3a** fetches the files, checks each
   against the repository, backs up what it will change, and shows what it would do; nothing changes yet:

       mkdir -p /home/ubuntu/grouplab-server-419 && cd /home/ubuntu/grouplab-server-419 && for f in install.py grouplab-change-backup.py grouplab-discord-worker.py grouplab-set-discord-token grouplab-discord-worker.service grouplab-discord-worker.timer; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/77b3db39/website/server/$f" || { echo "STOP: $f could not be fetched"; break; }; done; printf '%s\n' 'b76c3e8fe6a37df0cdedc2c6e46a46dec93abda2335da812d087e03ea1f137ed  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' 'c503ffb2f16837690cb2cf95731fde55445ac41c30a1ab263db032d787c29c5f  grouplab-discord-worker.py' '82fca876d79928b20520154ec424b8530465b9b49bb055bb0a33d1d0d3220fb7  grouplab-set-discord-token' '9fab3f90ad7202f01d47f217e016a9c3f3caa43fd139cbd970c92f4507d607ec  grouplab-discord-worker.service' '759a3ced54099155cc524aed9c83879f5fd4148bf2c97445e1cfcbe50cc0de3f  grouplab-discord-worker.timer' | sha256sum -c || { echo "STOP: a file is not what the repository holds"; false; } && sudo python3 grouplab-change-backup.py --label discord-worker --units --file /usr/local/sbin/grouplab-discord-worker.py --file /usr/local/sbin/grouplab-set-discord-token --file /etc/systemd/system/grouplab-discord-worker.service --file /etc/systemd/system/grouplab-discord-worker.timer || { echo "STOP: the backup did not finish"; false; } && sudo python3 install.py --discord --dry-run || { echo "STOP: the dry run failed"; false; }

   **A good result of 3a:** six lines ending `OK`, a line `done:` naming the backup folder, then the dry run's list ending "dry run
   finished, nothing was changed". If a line says `FAILED` or `STOP`, stop there and say which.

   **Step 3b**, only if 3a ended well. It installs, asks for the bot token from step 1 with nothing shown as you type, starts the
   worker and runs it once:

       cd /home/ubuntu/grouplab-server-419 && sudo python3 install.py --discord || { echo "STOP: the install did not finish"; false; } && sudo /usr/local/sbin/grouplab-set-discord-token || { echo "STOP: the token was not set"; false; } && sudo systemctl start grouplab-discord-worker.timer && sudo systemctl start grouplab-discord-worker.service || { echo "STOP: the worker did not run; its log follows"; false; }; sudo tail -n 20 /home/airwolf/logs/grouplab-discord-worker.log

   **A good result of 3b:** "Written to /etc/grouplab/discord-token", then the log's last lines: "found the bug-reports forum in
   GroupLab" and one "thread ...: issue #..." for each post already in the forum. "can see no forum named bug-reports" means step 2's
   forum permission is missing; "a token was refused" means the token was copied wrongly, and running 3b again asks for it again.
**A good answer:** the last lines step 3b printed.

## 94. Three photographs of one sheet, about ten minutes, whenever suits (entries 399 and 411)

**Answered 2026-10-12 (entry 412):** closed, nothing can be done. Alan, 22:10 Denver on 2026-10-11: "I do not have any targets that I have shot left. Only the pictures and scans that I have already given you. If you have not gotten them, I do not have them." The 26 September sheet is gone as well as the three from 4 October. Both comparisons entry 399 wanted wait for new sheets shot at the next range trip and kept.

**Updated 2026-10-12 (entry 411):** the three sheets from 4 October are gone, so their scans are no longer asked for; that was our
mistake for not saying to keep them. How a sheet mounted at the range compares with its scan now waits for the next range kit, which
will say which sheet to bring home and keep.

**Why:** entry 399 measured where a photograph's error comes from. What is left on a sheet held flat is the paper's own small waves,
magnified by the phone's ultrawide lens at close range, and every picture so far was taken that way. Photographs with the main lens say
how much of it the lens adds.

**Steps:** if you still have the 6 ARC sheet shot with the Dominus K on 26 September, tape it flat on a table and take three photographs
with the phone's main lens (1x, not the ultrawide), from about 18 inches: square on, then about 20 degrees off, then about 35 degrees off.
Put them in `C:\Dev\grouplab-local\entry-399\` as they come off the phone.

**Keep:** that sheet, flat, until this request is marked answered; a line here will say when it can go.

**A good answer:** the three files in that folder, or "the sheet is gone".

## 97. Two pastes on the server: bring the upload intake worker up to date, about ten minutes, whenever suits (entry 404)

**Answered 2026-10-12:** Alan installed it at 03:59 UTC: "done: /home/ubuntu/grouplab-server/backups/2026-10-12T035824Z-intake-worker, 80941 bytes". `install.py --intake` kept the old worker as `/usr/local/sbin/grouplab-intake-worker.py.20261011-215904.bak` and wrote the new one; the secret setter, both units, `.user.ini` and the nginx include were already current; daemon-reload and enable --now ran, the timer is active; nginx needed no reload. Recorded in RESTORE.md rule 5.

**Why:** the server's upload intake worker is older than the repository's. The only difference in the worker is one log line (it says
which state a "Send everything I open" picture was sent in), but planning asked for it to be installed the usual way, backed up first
(RESTORE.md rule 5). Code's own connection to the server is refused by its permission check, so here it is for you, in two steps: the
first changes nothing on the server except a new folder and the backup; the second installs.

**First,** in the Oracle Cloud console, the newest `grouplab-daily` boot volume backup should be from today. If it is not, stop and say so.

**Step 1,** in MobaXterm, in your usual bash session on the server, paste this whole block at once:

    mkdir -p /home/ubuntu/grouplab-server-404 && cd /home/ubuntu/grouplab-server-404 && for f in install.py grouplab-change-backup.py grouplab-intake-worker.py grouplab-set-turnstile-secret grouplab-intake-worker.service grouplab-intake-worker.timer user.ini nginx.ssl.conf_grouplab; do curl -fsSL -o "$f" "https://raw.githubusercontent.com/oRAirwolf/grouplab/c95280d0/website/server/$f" || break; done; printf '%s\n' '604238d41e07436b8435735e49e62cd770a2ea85f354e159abf264bfd6202c54  install.py' '2bfd4f9eb61ca3888f15f0aadaaf843d8ea7c157a21d057df0c8e049a722c0dc  grouplab-change-backup.py' '013a72a4d38f1553ffd4dee9ba35e3adfa1cfcdd3ee6571bb6070bbb88a49330  grouplab-intake-worker.py' 'dd44d9f0f9b7f754985413a4a8fe9be30d5df179b241b9e21a35d961ab8d3675  grouplab-set-turnstile-secret' '32cbd478d2ddc36c95c0181f7b92997b183dbe31763d82b141bdbc1a52b94a13  grouplab-intake-worker.service' 'a91a4923ceca4a466d7e8b4313f0e06bac2192e49f643fca5575db34801000ae  grouplab-intake-worker.timer' '6f74a8a1477444fbe745ddbceb411106a6b7d57bb66452fde23babc1ca44c28c  user.ini' 'eb45d237287cd190a752fb2419ba45e38ce03f74c2fdf968a5442d96ce41a04e  nginx.ssl.conf_grouplab' | sha256sum -c - && sudo python3 grouplab-change-backup.py --label intake-worker --units --file /usr/local/sbin/grouplab-intake-worker.py --file /usr/local/sbin/grouplab-set-turnstile-secret --file /etc/systemd/system/grouplab-intake-worker.service --file /etc/systemd/system/grouplab-intake-worker.timer --file /home/airwolf/web/grouplab.org/public_html/.user.ini --file /home/airwolf/conf/web/grouplab.org/nginx.ssl.conf_grouplab && sudo python3 install.py --intake --dry-run

**A good result of step 1:** eight lines ending `OK`, a line `done: /home/ubuntu/grouplab-server/backups/2026-...-intake-worker, ...
bytes`, then the dry run's list, where each file says either "is already what it should be" or "would replace". Nothing on the server
has changed yet. If any line says `FAILED`, stop and say so.

**Step 2,** only if step 1 ended well. Paste:

    cd /home/ubuntu/grouplab-server-404 && sudo python3 install.py --intake

If its last lines say "The nginx include was already current", you are done. If instead they list nginx commands, run them one at a
time exactly as printed: `sudo nginx -t` first, and **only if it says the test is successful**, the reload and the two `curl` lines,
each of which should print `200`.

**Send back:** the `done:` line from step 1 (it goes in RESTORE.md) and the last ten lines of step 2.

**To undo it,** with the `done:` folder in place of `<backup>`: each file it listed is under `<backup>/files/` at its own path; `sudo cp
-a` each back over the installed one, then `sudo systemctl daemon-reload`, and if the nginx include was put back, `sudo nginx -t` and
then `sudo systemctl reload nginx`.


## 95. Check the Fix holes fix on the phone, about two minutes, once the next nightly is installed (entry 401, error report 27)

**Answered 2026-10-11 (entry 408):** Alan, 01:20 Denver: "It looks like request 95 is resolved." On nightly 184 or later, adding a hole in Fix holes asks which bull, and Fix holes comes back with the picture instead of going blank.

**Why:** the blank screen you hit after adding a hole in Fix holes is fixed: the question "Which bull was this hole fired at?" had no
bull buttons on it, and closing it left the page blank, so the hole you added was lost (your earlier marking was kept). A test now covers
it, but only your phone can show it working there.

**Steps:** install 0.2.0-nightly.184 (or later) in GroupLab Dev. Open any target with holes, tap Fix holes, put the
crosshair on a spot with no hole and add one. The question should list bulls, with GroupLab's choice first. Pick one, then tap Done.

**A good answer:** the bulls are listed, Fix holes comes back with the picture after you pick, and the result shows one more shot. If
anything goes blank again, send diagnostics as before and say so.

## 96. One page on your Samsung tablet, about a minute, whenever suits (entry 403)

**Answered 2026-10-11:** Alan opened the page with `?why` in both browsers on the tablet, and both picked Android, Looks like this device. Firefox and Chrome each send an x86_64 Linux user agent while the browser's own platform says `Linux armv81`, and the page's guess was "android, from an ARM processor under an x86_64 user agent" in both: entry 403's fix is confirmed on real hardware in both browsers (entry 406 section 2).

**Why:** the download page now reads two more things about the device before guessing, so your Galaxy tablet in Firefox should get
Android rather than Linux. Firefox's own documentation does not say what it reports when it asks for the desktop site, so only your
tablet can confirm it, and the page can now show what it saw.

**Steps:** on the tablet, in Firefox, open `https://grouplab.org/download/?why`. Under the device buttons there is a short list of lines
ending in "guess: ...". Note which device button is picked, and take a screenshot of the list (or copy the lines).

**A good answer:** "Android, Looks like this device", with the screenshot or the lines. If it still says Linux, the lines say why, and
that is what is needed. They hold only what the browser says about itself, nothing personal.

## 93. One paste on the server: the nightly checks the learning token itself, about three minutes, whenever suits (question 95)

**Answered 2026-10-11:** installed in two parts, after Alan checked the `grouplab-daily` backup was current. The first paste stopped silently after the backup: it checked the backup folder without sudo, and the folder is readable only by root (entry 406 section 3). The paste below is corrected to the form that worked. The server printed `learn-worker.new: OK`, the backup folder `/home/ubuntu/grouplab-server/backups/2026-10-11T004851Z-learning-token-check`, `grouplab-learn-worker.py: OK`, `backup holds the old worker`, and "The learning token reaches the error reports: yes; GroupLab's pull requests: yes." The backup is in RESTORE.md.

**Why:** you chose (b) for question 95: every nightly check now asks GitHub with the learning token for one error report and one pull
request, and writes "the learning token reaches the error reports: yes; GroupLab's pull requests: yes" (or GitHub's answer) into its log
and into `learning/summary.md`. The change is one file on the server, the learning worker. Code's own copy to the server was refused by
the session's permission check, so here it is for you. The block backs up the old worker first (RESTORE.md rule 5), fetches the new one
from GitHub, refuses it unless its fingerprint is the one below, installs it, and then runs the new check once. It never prints the token.

**First,** in the Oracle Cloud console, the newest `grouplab-daily` boot volume backup should be from today. If it is not, stop and say so.

**Then,** in MobaXterm, in your usual bash session on the server, paste this whole block at once:

    cd /home/ubuntu/grouplab-server && curl -fsSL -o learn-worker.new https://raw.githubusercontent.com/oRAirwolf/grouplab/main/website/server/grouplab-learn-worker.py && echo "cdf083f708aea46743f92df0de1c292280b15d3f8369d2cb39a983b73d9db0cf  learn-worker.new" | sha256sum -c - && mv learn-worker.new grouplab-learn-worker.py && B=$(sudo python3 grouplab-change-backup.py --label learning-token-check --file /usr/local/sbin/grouplab-learn-worker.py | sed -n 's/^done: \(.*\), [0-9]* bytes$/\1/p') && echo "backup: $B" && { sudo test -f "$B/files/usr/local/sbin/grouplab-learn-worker.py" && echo "backup holds the old worker" || { echo "STOP: the backup does not hold the old worker"; false; }; } && sudo install -m 755 -o root -g root grouplab-learn-worker.py /usr/local/sbin/grouplab-learn-worker.py && sudo systemd-run --quiet --pipe --wait -p LoadCredential=learning-token:/etc/grouplab/learning-token python3 -c 'import importlib.util as u; s = u.spec_from_file_location("w", "/usr/local/sbin/grouplab-learn-worker.py"); m = u.module_from_spec(s); s.loader.exec_module(m); print(m.token_check())'

**A good answer:** it prints `learn-worker.new: OK`, then `backup: /home/ubuntu/grouplab-server/backups/2026-10-10T...-learning-token-check`,
then `- The learning token reaches the error reports: yes; GroupLab's pull requests: yes.` Paste the backup line back to the planning
session so it goes in RESTORE.md. If the fingerprint line says `FAILED`, nothing was installed: say so. If the last line says `no (401)`,
the token is wrong or expired (make a new one as in request 88, then `sudo grouplab-set-learning-token`).

**To undo it,** if ever needed, with the backup line's folder in place of `<backup>`:

    sudo install -m 755 -o root -g root <backup>/files/usr/local/sbin/grouplab-learn-worker.py /usr/local/sbin/grouplab-learn-worker.py

## 92. Two lines on the server: does the learning token reach the error reports? About one minute, whenever suits (request 88)

**Answered 2026-10-10:** Alan ran both lines on the server and each printed `200`: the learning token reaches the error reports and GroupLab's pull requests. From question 95 (b), the nightly checks this itself every night.

**Why:** the token you set for request 88 is used only on a night the check finds a line worse, to file its report, and once a month
for a tuning pull request. A night with nothing worse never touches it, so a wrong or expired token would go unnoticed until the night
it matters. Code's own check on the server was not allowed this time, so here it is for you to run. Neither line prints the token.
**Steps,** in MobaXterm, in your usual bash session on the server, paste these two lines one at a time:

    sudo bash -c 'curl -s -o /dev/null -w "%{http_code}\n" -H "Authorization: Bearer $(cat /etc/grouplab/learning-token)" "https://api.github.com/repos/oRAirwolf/grouplab-crash-reports/issues?per_page=1"'

    sudo bash -c 'curl -s -o /dev/null -w "%{http_code}\n" -H "Authorization: Bearer $(cat /etc/grouplab/learning-token)" "https://api.github.com/repos/oRAirwolf/grouplab/pulls?per_page=1"'

**A good answer:** each prints `200`. A `401` means the token is wrong or expired: make a new one as in request 88 and run
`sudo grouplab-set-learning-token` again. A `404` means the token does not reach that repository: add it under **Repository access**
on github.com.

## 88. One token for the learning job, typed on the server, about five minutes, whenever suits (entries 394 and 395)

**Answered 2026-10-10:** Alan set the token on the server. The nightly check uses it only to file its report when a line reads worse, and the monthly tuning only for a pull request, so a quiet night does not prove it works; Code's own read-only check over SSH was refused by the session's permission check this run, so request 92 gives Alan the same check as two lines.

**Why:** the job that re-reads every sent target now runs on your web server (entry 395), because that is free. To open a regression
report in the private error-report repository, and later a pull request with better detection settings, it needs a token that reaches
those two repositories. It goes on the server only, typed by you, never into a file in any repository. Until it has one the job still
scores every target and writes its summary; it just cannot file the report or the pull request.
**Ready now:** the learning worker and its `grouplab-set-learning-token` command were installed on 2026-10-09.
**Steps:**
1. On github.com: your picture, **Settings**, **Developer settings**, **Personal access tokens**, **Fine-grained tokens**, **Generate new
   token**. Name it `grouplab-learning`, expiry one year. **Repository access: Only select repositories**: `grouplab-crash-reports`,
   `grouplab` and `grouplab-submissions-archive`. **Permissions:** Issues **Read and write**, Contents **Read and write**, Pull requests
   **Read and write**. **Generate**, and copy the token.
2. In MobaXterm, in your usual session on the server (the bash shell you land in), run:
   `sudo grouplab-set-learning-token`
   and paste the token when it asks. Nothing shows as you paste; press Enter.
**A good answer:** it prints `learning token set` and the next nightly check files its reports. Nothing else to do.

## 85. One more M834 check print, with nightly 181, about fifteen minutes (entry 391)

**Answered 2026-10-10:** print 3, with the stretch: caliper 150.0 across and 150.0 down, rulers 190 and 250; its 600 dpi scan 149.98 across and 150.07 down on the crosshairs, 189.93 and 249.93 on the rulers. True both ways to 0.05 percent, so the M834's check is now 150.0 by 150.0 (100.0 by 100.0 percent), and the measured feed stays 99.30 percent. Request 83 is unblocked.

**Why:** your two check prints showed the M834 prints short along the paper every time, 99.2 to 99.5 percent by five ways of
measuring, and true across it: the page GroupLab sends puts the crosshairs 150.02 mm apart across, and your scan measured 150.02. So
GroupLab now draws every page it sends straight to the M834 0.7 percent longer along the paper, on the phone and the computer alike.
This print says whether that makes it true, and gives the M834's printer check its new numbers: the one saved now (100.3 by 99.2
percent) is right only for sheets printed before the stretch.
**Steps,** on the Fold 7, with nightly 181 or later installed (its notes say pages printed straight to the Phomemo M834 are drawn longer):
1. Close the Phomemo app. In GroupLab, **Targets**, choose **GroupLab Printer Check, Letter**, check Paper in the M834 says **A
   continuous roll**, then press **Print on the Phomemo M834**.
2. Flatten the sheet under a book, then measure the same four numbers as before: the caliper across and down on the dashed lines, and
   the ruler across the bottom and down the side. If you can, scan it at 600 dpi as
   `C:\Dev\grouplab-local\m834-2026-10-08\check-print-3-600dpi.png`.
3. Settings, under **Printers**, open the **Phomemo M834** check and replace its two numbers with this print's caliper across and down
   (Digital caliper). Do the same on the computer if you saved one there.
4. Do not shoot on a sheet the M834 printed before this nightly: it is 0.7 percent short along the paper, and the new check will not
   correct it.
**A good answer:** the four numbers (down should now read about 150.0 and 250, across about 150.0 and 190), and the scan if you made one.

## 84. Two scale labels from the phone again, to confirm the fix, about ten minutes, once the nightly says it is in (entry 390)

**Answered 2026-10-10:** both labels (S3 and S4) came out the same, all four codes whole: codes 59.96 to 59.98 mm apart across (60.0 designed), rows 10.35 to 10.45 (10.5). The pause after each label fixed the shift. Both sit left of centre, as S1 did: the codes' ink is 0.30 to 0.72 mm from the label's left edge and 1.48 to 1.74 mm from its right, the print about 0.4 to 0.7 mm left of centre; question 94 asks whether to move it.

**Why:** of the two labels the phone printed on the M220 on 8 October, the first was right (its codes 59.99 and 59.96 mm apart across,
60.0 designed) and the second came out shifted about 7.5 mm left, with its left codes cut and wrapped round to the right edge. GroupLab
sent the same bytes for both, so the printer lost part of the second, which went out straight after the first finished. GroupLab now
leaves the printer eight seconds after each label before sending the next. This print says whether that was the cause.
**Steps,** on the Fold 7 or the tablet, with the first nightly whose notes say "the second of two M220 scale labels" installed:
1. The M220 on, with the 70 x 80 mm roll loaded. Close the Phomemo app.
2. GroupLab, **Targets**, **Scale markers**, check the label size says **70 x 80 mm**, then press **Print two scale labels on the Phomemo
   M220**. The screen says "printing label 1 of 2", then "label 2 of 2"; it takes about twenty seconds.
3. Tear the two labels off and lay them flat on the flatbed side by side, as square to the glass as you can.
4. Scan them at **600 dpi**, colour or greyscale, and save the scan as
   `C:\Dev\grouplab-local\m220-2026-10-08\two-labels-again-600dpi.png`.
**A good answer:** the scan saved there, and one line saying whether both labels look the same, with all four square codes whole on
each.

## 91. Before Code changes the server: check today's server backup and prove one restores, about twenty minutes (entry 397)

**Answered 2026-10-09 (entry 398):** newest backup 2026-10-09 09:02:44 UTC, incremental, Available; restored as `restore-test`, which came up Available at 47 GB and was terminated. Recorded in docs/RESTORE.md. The console names the action "Restore boot volume"; the steps below say so for the next time.

**Why:** you asked that anything Code changes on the web server is backed up first (entry 397). Code makes its own copy of every file it
touches, but the rule also asks that the whole-server backup in Oracle Cloud is less than a day old and has been shown to restore. Code
cannot see the Oracle console, and no restore of those backups has ever been tried. So the learning worker (entry 395) is built and
waiting, and nothing on the server changes until this is done.
**Steps,** in the Oracle Cloud console, region US West (San Jose):
1. **Storage**, **Block Storage**, **Boot Volume Backups**. Note the newest backup's date and time and its state; it should be from today,
   about 09:00 UTC, and **Available**.
2. The restore test: on that backup, **Restore boot volume** (the console's name for it). Any name, such as `restore-test`, the same compartment and availability
   domain, default size. Wait until the new volume says **Available** (a few minutes). Note its size.
3. Delete the test volume: **Block Storage**, **Boot Volumes**, `restore-test`, **Terminate**. Do not touch the server's own boot volume,
   and do not use Replace boot volume. Nothing on the server changes in any of this.
**A good answer:** "Newest backup <date and time>, Available; restore test passed, the volume came up Available at <size>, and is deleted."
Code then records the test in docs/RESTORE.md and goes on with the server.

## 90. One line in CLAUDE.md for merging the tuning job's pull requests, one minute, whenever suits (entry 396)

**Answered 2026-10-09:** Alan, in the session: "Also add the entry 396 tuning merge rule to CLAUDE.md." Done.

**Why:** your choice for request 89 was (b): Code reads a tuning pull request's table and merges it. That is a standing rule for Code, months
before the first such pull request, so it belongs in CLAUDE.md, which only you add to (as with request 87).
**Steps:** type into the Claude Code session yourself: `Add the entry 396 tuning merge rule to CLAUDE.md.`
**A good answer:** that line typed; or "leave it out", and the rule stays in docs/DETECTION-LEARNING-STUDY.md section 10, where Code
reads it when a pull request appears.

## 89. When the tuning job proposes better detection settings, who merges them? One answer, whenever suits (entry 394)

**Answered 2026-10-09 (entry 396): (b)**, Code reads the pull request's table and merges it; the rule is in docs/DETECTION-LEARNING-STUDY.md section 10.

**Why:** GroupLab now has a job that, once enough corrected targets have come in, searches its detection settings against every target
people have sent and corrected, and against the made-up test pictures. When it finds settings that are better on targets it held back
for checking and worse on nothing, it opens a pull request with only the new numbers and a before and after table. Every test and the
usual checks run on it. Nothing ships without one of these:
- **(a)** merged automatically when every test passes, and in the next nightly;
- **(b)** Code reads its short table and merges it, a few thousand tokens each time;
- **(c)** it waits for you.
**A good answer:** a, b or c. Until then any pull request it opens simply waits. It will not open one before about 50 corrected targets
have come in, which at today's rate is months away.

## 87. One line in CLAUDE.md for publishing research articles: yours to add or to approve, one minute (entry 393)

**Answered 2026-10-09:** Alan typed "Add the entry 393 publishing rule to CLAUDE.md."; the paragraph is in CLAUDE.md under "Is it worth an article?".

**Why:** entry 393 section 4 asks Code to write the "publish ready articles without asking" rule into CLAUDE.md. The permission check
on this computer refused it, because the request came from an inbox file and CLAUDE.md is Code's own standing instructions. That is a
sensible guard, so Code did not go round it. Everything else in entry 393 is done: twelve articles are published.
**Steps,** either one:
1. Add this paragraph yourself to CLAUDE.md, under "Is it worth an article?", after its first paragraph:
   "**Ready articles are published by Code without asking** (entry 393, Alan, 2026-10-08: "publish"). An article that meets entry 392
   section 1 (every checkable sentence backed, figures regenerated, simulations rerunnable, no pseudoscience, the developer not named,
   the existing byline) moves from `ready` to `published` and is listed in `website/research/PUBLISHED.md` with the date and the entry,
   in the same commit. An article that is only partly honest stays `draft`; nothing with an unbacked sentence is published. The entry's
   report names each article published."
2. Or type into the Claude Code session yourself: `Add the entry 393 publishing rule to CLAUDE.md.`
**A good answer:** either done; or "leave it out", and Code keeps following entry 393 without the line.

## 81. (Answered 2026-10-08: saved on the Fold 7 at 150.47 across by 148.81 down; the second print measured 149.71 by 149.03 with the caliper, 190 and 248 with the ruler, and 150.02 by 149.25 on its 600 dpi scan. The M834 feeds 99.30 percent of true, so GroupLab now draws its M834 pages 0.70 percent longer along the feed, entry 391; request 85 confirms it) The M834's printer check, saved, and one more print to confirm it, about fifteen minutes (entry 385)

**Why:** your two prints on nightly 175 printed whole and cleared the tear bar, and your measurements show the M834 prints true across
the paper (+0.31 percent) and 0.8 percent short along the feed (-0.80 percent by caliper and by ruler). Saved as the M834's printer
check, every photo of a GroupLab sheet printed on it measures in real inches, across and along the feed scaled separately. A second
print says whether the 0.8 percent repeats; if it does, GroupLab will stretch its own M834 prints along the feed to make them true.
**Steps,** on the Fold 7 (and on the computer too, if you photograph or open sheets there):
1. Settings, under **Printers**, check a printer: name it **Phomemo M834**, choose **Digital caliper**, and enter your numbers from
   today's check page in millimeters: **across 150.47**, **down 148.81**. GroupLab shows about 100.3 by 99.2 percent.
2. Print **GroupLab Printer Check, Letter** on the M834 once more (Paper in the M834: A continuous roll), and measure the same four
   numbers: the caliper across and down on the dashed lines, and the ruler across the bottom and down the side.
**A good answer:** the four numbers from the second print. Thermal roll paper curls: flatten the sheet under a book before measuring.

## 82. (Answered 2026-10-08: the worker reinstalled on 2026-10-07; two labels printed from the phone on 2026-10-08, label S1 right, its codes 59.99 and 59.96 mm apart across, S2 shifted, fixed in entry 390, request 84 to confirm) Send to GroupLab live, and the M220 printing from the phone, about ten minutes (entry 386, question 90)

**Why:** Send to GroupLab (Settings, About, on the phone) sends your logs and a note straight to the project, but the server's error worker
has to be reinstalled before it opens an issue for them; this session cannot reach the server. And the phone can now print scale labels
straight to the M220 over Bluetooth, which no real M220 has done yet.
**Steps:**
1. In MobaXterm, the two commands at the top of `docs/notes/panel.md` (an scp, then an ssh with the dry run and the install).
2. With nightly 177 or later on the Fold 7 or the tablet: the M220 on, with the 70 x 80 roll; GroupLab, Targets, Scale markers,
   **Print two scale labels on the Phomemo M220**. Allow nearby devices if asked, then press it again.
**2026-10-07 18:59 Denver, step 1 done (Alan):** `install.py --errors` replaced the worker (the old one kept as `.20261007-185910.bak`), the units and the nginx include were already current, the timer is enabled. Step 2 is still open.
**A good answer:** what the install said, and whether two labels came out (or what the screen said). If they came out, measure one with
a caliper across the two codes of a row: 60.0 mm centre to centre is right.

## 80. (Answered 2026-10-07: PLAY_SERVICE_ACCOUNT_JSON is set and Play's internal test showed nightly 110 before it; nightly 176 was then sent once by hand, run 37674523785, and Play took it as version code 176 on the internal track. Every nightly now goes by itself.) Google Play: let each nightly reach your Play testers by itself, about fifteen minutes, soon (entry 384)

**Why:** a tester who installed GroupLab from Google Play (or the plain APK) is still on nightly 130. Only GroupLab Dev updates itself;
the Play copy changes only when a build is uploaded, and the last upload written down is nightly 110 (27 September). With these
steps each nightly goes to the internal test by itself, and Play updates your testers' copies as it does any app.
**Steps:**
1. In Play Console: **Release**, **Testing**, **Internal testing**. Write down the version the newest release shows (for example
   0.2.0-nightly.130), so the record says which build your testers have now.
2. In Google Cloud (console.cloud.google.com), signed in with the account that owns the Play developer account: pick or create a
   project (name it grouplab-play), then **APIs and services**, **Library**, find **Google Play Android Developer API**, **Enable**.
3. **IAM and admin**, **Service accounts**, **Create service account**: name it grouplab-play-upload, give it no roles, **Done**. Open
   it, **Keys**, **Add key**, **Create new key**, **JSON**. A file downloads. Never send it to anyone or put it in the repository.
4. Back in Play Console: **Users and permissions**, **Invite new users**. The email is the service account's address (it ends in
   iam.gserviceaccount.com). Under **App permissions**, **Add app**, choose GroupLab, and tick only **Release apps to testing
   tracks** and **View app information**. No account permissions. **Invite user**.
5. On GitHub: the grouplab repository, **Settings**, **Secrets and variables**, **Actions**, **New repository secret**. Name:
   PLAY_SERVICE_ACCOUNT_JSON. Value: the whole of the downloaded file. **Add secret**. Then delete the downloaded file.
**A good answer:** "done", and the version from step 1. I then send the newest nightly to internal testing once by hand and check
it arrives; after that every nightly goes by itself, and a nightly is never held up by it.

## 79. (Answered 2026-10-07: Alan uploaded GroupLab Dev's verification APK for org.grouplab.app.dev; both package names are registered with the upload key.) Android developer verification: one APK left to upload, about two minutes (entry 378)

**Why:** the banner in Play Console. Since 30 September, certified phones in Brazil, Indonesia, Singapore and Thailand refuse an app from
outside Google Play unless its package name and signing key are registered; the rest of the world follows in 2027. Your Play app is
registered with Play's own key, but both APKs GroupLab publishes (the plain APK, `org.grouplab.app`, and GroupLab Dev,
`org.grouplab.app.dev`) are signed with your upload key, whose certificate's SHA-256 begins `98:B3:6D:56` and ends `1F:E3:FC`.
**2026-10-07, where it stands:** org.grouplab.app is verified with the upload key, no APK needed (Alan). Add key asks for the key's
SHA-256 fingerprint, not a certificate file: it is
`98:B3:6D:56:EF:6F:3D:62:CE:63:C8:06:6C:0B:0C:64:B4:72:14:1E:09:0A:F9:F4:93:A4:1B:D5:C5:1F:E3:FC`.
**What is left, for org.grouplab.app.dev:**
1. In Play Console, Android developer verification, the registration of **org.grouplab.app.dev** with that fingerprint, where Google
   asks for the APK: upload `C:\Dev\grouplab-local\android-verification\grouplab-verification-org.grouplab.app.dev.apk`. It has no
   code, only your snippet in `assets/adi-registration.properties`, signed with the upload key. The real app is never uploaded there.
**A good answer:** what the screen said after the upload, such as verified.

## 78. (Answered 2026-10-07, entry 385: both sheets printed whole on nightly 175 and cleared the tear bar; across +0.31, along the feed -0.80 percent; request 81 follows. Measure on the printer check page, which has the lines; the C bull sheet has no ruler line.) GroupLab prints straight to your M834 from the Fold 7 (request 73)

**Why:** your recording showed how the Phomemo app talks to the M834, and it also showed the app printed your C bull sheet **5.3 percent
small** (94.7 percent) with its last line cut, so targets printed through the app are the wrong size. GroupLab now sends the page itself,
at true size, the app's way; no real M834 has printed from it yet.
**Steps,** with the nightly after 2026-10-05 on the Fold 7:
1. The M834 on, paired with the phone as it was for the Phomemo app (close the Phomemo app first).
2. GroupLab, Targets, the C bull sheet (Letter), **Print on the Phomemo M834**. Allow nearby devices if asked, then press it again.
3. Measure the sheet's ruler line with a ruler, and scan the page at 600 dpi into `C:\Dev\grouplab-local\printers\`.
**A good answer:** "it printed, the ruler line measures N", or what the screen said if it did not.
**2026-10-06 (entry 377):** the first try stayed on "Connecting" because a Bluetooth call needed a permission GroupLab does not ask
for, and the error was lost. Fixed for the next nightly (173 or later): try again with it. It now says what it is doing at each step,
gives each way of connecting 12 seconds (four ways), has a Cancel, and says in the middle of the screen whatever stops it. If it still
fails, Settings, Send diagnostics, and say what the screen said.
**2026-10-06 (entry 381), the steps now:** nightly 173 printed a strip of a few millimetres because GroupLab closed the link 2 seconds
after handing the page to the phone, long before the printer had taken it. With the next nightly (174 or later):
1. **One press** of Print on the Phomemo M834, then wait: the screen says "The M834 is printing the page" for up to about a minute and a
   half (the Phomemo app took 45 seconds for a page), then "The M834 printed the page".
2. Measure the ruler line on the printed sheet.
3. If it still stops short, or the screen says the printer never said it had finished: Settings, Send diagnostics, and say what the
   screen said. The diagnostics now show every block and everything the printer answered.

**2026-10-07 (entry 382), the steps now:** the whole page printed on 174 but its end stayed behind the tear bar. With the next nightly
(175 or later), on a roll GroupLab feeds the sheet 15.5 mm further (your 0.61 in) after printing, so it should come all the way out.
1. Targets, the C bull sheet, under the print button: **Paper in the M834** says **A continuous roll**. Print once. A good answer: the
   whole sheet comes out past the tear bar, and the ruler line's length.
2. When you next have fanfold loaded: choose **Fanfold sheets** and print once. GroupLab feeds nothing extra there, since an 11 in page
   ends on the fold. A good answer: whether the sheet stopped with its perforation at the tear bar, short of it, or past it.

## 73. (Answered 2026-10-05: both files saved; decoded, see PHASE1-RESULTS, request 73.) When the Phomemo M834 arrives: two recordings from your Android phone, about twenty minutes, that day or later (entries 358 and 359)

**Opened 2026-10-03, rewritten 2026-10-04 (entry 359: Bluetooth only).** **Why:** GroupLab will print to the M834 over Bluetooth only,
never by USB cable and never through Phomemo's driver. Phomemo publishes nothing about how it talks, so GroupLab learns it from one page
printed by Phomemo's own app while the phone records the Bluetooth traffic. Until then the thermal print mode, the Letter targets in it
and the printer check on thermal paper are built and tested against recordings only. Nothing is sent anywhere; you copy two files to this
computer. **Steps:**
1. **The scan.** Install **nRF Connect for Mobile** (Nordic Semiconductor) from Google Play. Turn the M834 on. Open nRF Connect, tab
   **Scanner**, press **Scan**. Find the printer in the list (its name may be a code or a serial number rather than "M834"; it is the
   entry whose signal grows strong when the phone is next to it). Press **Connect** on it. When the list of services appears, press
   the three dots at the top right, **Save** or **Share** the log, and save it as a file. If it never appears in nRF Connect, say so:
   that means it uses classic Bluetooth only, and then the phone apps (Android first) are the M834's way to print and an iPhone cannot
   be, since an iPhone talks only Bluetooth LE to a printer without Apple's accessory programme.
2. **The recording.** On the phone, Settings, About phone, tap **Build number** seven times to unlock Developer options (skip if done).
   Settings, Developer options, turn on **Enable Bluetooth HCI snoop log**. Turn Bluetooth off and on again. Open the **Phomemo app**,
   print **one** page with a little text on it, and nothing else. Back in Developer options, turn the snoop log **off**.
3. **Getting the recording off the phone**, whichever is easier. Without a cable: Settings, Developer options, **Take bug report**,
   **Full report**; when the phone says it is ready, share it to yourself (Google Drive, email or Quick Share to this computer) and save
   it as `C:\Dev\grouplab-local\printers\m834-bugreport.zip`. With the phone's cable instead (USB debugging on, as for GroupLab Dev),
   in PowerShell: `adb bugreport C:\Dev\grouplab-local\printers\m834-bugreport.zip`. Either way, put the nRF Connect file in the same
   folder. I read them with `python scripts/printer-recording.py` (entry 363), which says what the app sent and whether the M834 is
   Bluetooth LE or classic only.
**A good answer:** "both saved in grouplab-local\printers", or what went differently.

## 66. How often GroupLab goes to the Microsoft Store: your choice, two minutes, whenever suits (entry 337)

**Opened 2026-10-01.** **Why:** the route is built: a run of "store submit" on GitHub sends a chosen build to the Store through
Microsoft's own submission service, with the keys you set up for request 38, and its result appears in `docs/notes/external-status.md`.
Nothing is sent until you say which builds go and how often. **My proposal:** a build goes to the Store when it has been the newest
nightly for seven days with no new error report and no open TestFlight or feedback problem, at most once a week; I start the run and tell
you here, and you can always say "not this one". **A good answer:** "yes to the proposal", or your own rule (for example "only when I
say", or "every two weeks").

**Answered 2026-10-04 (entry 369):** every nightly goes to the Store, from now on, automatically (store-follow.yml); "yes, submit" the newest now.

## 71. Switching on "send everything I open" and fuller error reports: your yes, and the store privacy forms, about twenty minutes (entry 357)

**Answered 2026-10-04 (entry 363 section 1):** "yes, switch both on". On for the computer from nightly 166; the phones wait for "forms updated", the checklist at the top of for-alan.md.
**Closed 2026-10-06 (entry 379):** "forms updated". All three switched on for the phones from nightly 173: the log with error reports,
Send everything I open, and sending targets (Wi-Fi only unless mobile data is allowed in Settings). What the forms now declare is in
docs/store/LISTING.md (Apple) and docs/store/PLAY.md (Google Play).

**Opened 2026-10-03.** **Why:** both are built and switched off, so no build sends more than before. Switching them on changes two
things you have promised: today a picture GroupLab could not read is never sent (the app's words, the website's "What GroupLab sends"
page and nightly 161's notes say so), and today an error report holds only the names of the last few things done. On, the choices
become **Send everything I open** (every picture opened, read or not, with what GroupLab worked out and the log), **Send finished
targets only** (today's automatic sending, renamed; nobody is moved without being asked), **Ask me each time** and **Never**; and an
automatic error report also carries GroupLab's log from this run and the last, with anything typed replaced by its length. **What you
would check in each store** (the repository does not record your current answers):
- **Apple, App Store Connect, App Privacy:** today the honest answers are Diagnostics (crash data; performance data from the survey)
  and an identifier (the survey's random installation number), not linked to you, not used for tracking, all optional. Once switched
  on, add Other Diagnostic Data and Product Interaction (the log). Photos change only when the phone can send targets, which it cannot
  yet (question 81).
- **Google Play, Data safety:** today App info and performance (crash logs, diagnostics) and Device or other IDs, collected, optional,
  encrypted in transit, not shared. Once on, add App activity (app interactions). Photos as for Apple.
- **Microsoft Store:** the privacy link stays the "What GroupLab sends" page; no questionnaire answer changes.
**A good answer:** "yes, switch them on" (or only one), and "the forms are updated" once you have done Apple and Google. Nothing goes
on until you say so.

## Summaries moved 2026-10-01 (entry 345), superseded by the public beta and the Store

GOOD MORNING (the run of 30 September, from 12:50 UTC; updated as it goes):
1. In nightly 137 (out at 15:30 UTC): the iPad's reading no longer hangs, Cancel always works and a reading stops after a minute (entry 313);
   Guided takes the picture about a second after the sheet is ready, and the level turns green (311); Send diagnostics in Settings, About,
   and GroupLab's own folder in the iPad's Files app (311); all four of your iPad screenshots' fixes (312); the caliber box finds any of
   600 cartridges as you type, with a setting for Calibers, Cartridges or Both (314: choose Calibers in Settings for your own use); the
   Mac download says "Apple silicon (M-series)" (316); and GroupLab Dev can be driven by a script over the cable (315).
2. The Microsoft Store: your submission is recorded (request 38). A check reads its status every six hours; at 15:45 UTC it read
   "Certification", not yet published. I say here when Microsoft answers.
3. TestFlight works again: nightlies 137 and 138 were signed and accepted, and your iPad mini updated itself to 137 by 16:20 UTC
   (read over the cable). Request 59's groups are still needed for the public beta and to keep every build flowing. Crash reports 11
   and 12 are fixed in 137 and closed. The iPad's own log, copied over the cable, gave crash report 9 its missing stack: a reading
   failed when one of the sheets that look alike could not be drawn. Fixed and tested (10259c6e), in nightly 139 (17:07 UTC), and closed.
4. Your usage (entry 317): 1 October 0.60 billion tokens by 14:20 UTC, two workers, and the run stopped there; this week so far 4.0
   billion, last week 5.4. Tomorrow one worker.
5. Also built, in the next nightly: GroupLab Dev can record the camera's last seconds and replay them to test Guided without anyone
   holding the phone; Firebase Test Lab would test on more phone models free (15 runs a day) but needs a Google project of yours, so
   nothing is set up. This file now holds only the open requests; answered ones and old notes are whole in for-alan-archive.md.

<!-- automation-week: written by scripts/automation-report.py each week; not a request -->
**This week, by itself** (not a request): backed up on 27 September (543 MB, backup-2026-09-27); the restore test passed on 27 September; 0 archived submissions copied here; cleanup freed 1 MB; on the server, workers deleted or archived: nothing; the server's own backup is from 2026-09-26; the Oracle boot volume backups are not seen by this report: Alan can check them in the Oracle console, under Boot Volume Backups, whenever he wants.
<!-- /automation-week -->

IOS, THE WINDOW'S SUMMARY (entry 290; written 2026-09-30 15:40 UTC, the window closes 02:00 UTC tonight):
1. The shared mobile project, both phones' screens in one place: done; Android is built and checked from it every night.
2. OpenCV for iOS: done and proven in CI (a static library for the iPhone and the simulator).
3. iOS in the nightly: done. Nightly 137 (15:30 UTC) was signed and accepted by TestFlight, both parts saying they use no
   non-exempt encryption; that was the fix for 135 and 136, which were signed but held back.
4. The simulator in CI: every tab, the imaging, your 25-shot sample identical to the desktop, a picked picture through to a saved
   session, Cancel back on Capture within a second, the camera panel above the preview, and the level green when flat: 61 checks, all
   passing on the build nightly 137 came from.
5. The camera: built (Guided and Manual, the torch on Auto, the level, the diagnostics overlay); the camera itself only a device shows.
6. Files, sharing, printing, the idle screen: done on the simulator; GroupLab's folder now shows in the iPad's Files app.
7. TestFlight: 137 and 138 uploaded; your iPad mini updated itself to 137 by 16:20 UTC. The two groups (request 59) are still needed
   for the public beta link.
Parity: 37 of the phone's features seen working on the simulator, 8 that only a device can show, 4 left out (Android's own updater
and the like). Left, with sizes: the 8 device checks (small, one sitting); GroupLab Dev on the iPad (medium, after request 61); the
public beta link (small, after request 59). The first TestFlight sitting on the iPad mini checks: Guided taking the picture about a
second after the sheet is ready; the level green when flat; a reading finishing, or Cancel working at once; the torch on Auto;
printing to your printer; a Google Photos picture shared in; Send diagnostics. With the cable in, I read GroupLab's log and folder
myself, so you only point the camera.

# Requests for Alan

## Summaries and notes, as they stood on 2026-09-30

STOPPED 2026-09-30 12:15 UTC at your request (not a request): the overnight run was stopped about 45 minutes in. Done and on main: the iPhone and iPad TestFlight upload is unblocked (the check now reports instead of stopping; proven on the next nightly), and requests 60 (the iPad on a cable) and 61 (the Apple steps for GroupLab Dev) are written. Built but not yet on main, pushed as three branches to review and merge next: the iPad reading hang and Cancel (entry 313), Guided firing sooner and the level (entry 311), Send diagnostics and the iPad's logs (entry 311), all of your iPad screenshots' fixes (entry 312), and GroupLab Dev for iPhone and iPad on the simulator (entry 315); the cartridge lookup (entry 314) is half done. Nothing is lost and nothing needs you for it; docs/notes/STATE.md has the detail.

UNDER WAY (entries 291 and 292, not requests): your second sitting's pictures and logs are pulled from the Fold 7 and kept on this computer only. Being built now, each by its own worker: the scale test's card readings against the three scans; the result picture upright with no empty space, holes fixed on their own zoomable page, and the Camera and Result buttons; the camera's distance words, "hold steadier" and the live view matched to the picture; a scoreboard that re-reads every sitting's pictures; and photos from Google Photos, Samsung Gallery and any other photo app. What to try at the next sitting comes with each.

PHOTOS FROM ANY APP (entry 292, not a request, in the next nightly): on the phone, Choose a photograph now opens Android's own photo picker, which shows Google Photos' cloud pictures too, and a new "From another app" lists Samsung Gallery, Google Photos, Drive and the rest by name. You can also share one or several pictures into GroupLab Dev from any app. To try at the next sitting: a Google Photos picture that is only in the cloud (the progress line, then the full size; Cancel partway), the same in airplane mode, one from Samsung Gallery, one from Drive, and share one from Google Photos and three at once from Samsung Gallery.

GROUPLAB CHECKS ITS OWN HOLE FINDING NOW (entry 291, not a request): every build re-reads made-up targets with shadows, glare, curl, blur and poor light, and fails if it gets worse. It also read every target photo from your second sitting (all four were your 6 ARC Dominus K sheet) and your three photos of 26 September, hole by hole against your scans: 169 of 173 holes found, 6 marks where there was no hole, typically a hundredth of an inch or two off. The two square-on photos were perfect; the two at 9 and 15 degrees missed or misplaced holes in the right-hand column, reading a hole and the paper beside it as one big mark. Next: a mark much bigger than your bullet goes to you to check. At the next sitting, square-on photos give the best results today, and a few angled ones help measure the fix.

FOR UNHOLY (entry 289): once nightly 126 is out, the 2 MOA sheets are in GroupLab under Targets, Centerfire load development: "GroupLab 3x3 2 MOA" for one page, or "..., Set of 3 Letter Sheets" for load development, each also with the C or E bull and on A4. Print at Actual size. Three details differ from what was asked (two corner codes, bulls numbered 1 to 9 on each page, the standard load block), because the sheet format cannot carry them yet; planning has them as questions 71 to 73.

READY (entry 286, 04:38 UTC): GroupLab Dev nightly 123 is on the Fold 7 (and the tablet), your data kept. The card photo screen opens: Settings, Printers, Add a printer, choose "A card and one photo", Next, then Take the picture. The phone is left on that screen for you.

GOOD MORNING (the night of 28 September, in five lines):
1. Out in nightly 122 (02:10 UTC): the camera test's fixes (line 2), a shot you leave out now left out of every figure (Unholy's report), CSV import that guesses its columns, exact definitions for mean radius and standard deviation, and the plan for iPhone and iPad (docs/IOS-PLAN.md, and request 55 for the Apple steps). The site is current.
2. THE CAMERA FIXES are in nightly 122 (on the tablet now, and on the Fold 7 the moment it is back on Wi-Fi): a bubble level in the middle; the torch goes off after the picture; the camera comes back after you leave GroupLab; what you frame is what is saved; the words no longer flip between closer and back; Camera and Result buttons stay in view; the shutter clicks and flashes at once; the picture on the result keeps its shape and stands upright; and a sheet whose codes were too small to read is read by enlarging each code, which named last night's refused picture. Try it when you like, with a printed sheet, and say "camera done" and anything that felt wrong.
3. The server read is done (request 52, 17:45 UTC): two processors, 10.2 GB of memory free, 36 GB of disk free, load 0.6. It has room to re-read sent targets, capped at one processor.
4. New tonight (entries 278 and 279), none before the camera test: 53, three test pages to print, scan and photograph with a card (ready in C:\Dev\grouplab-local\scale-test); 54, a store-bought target with five shots; 55, the Apple steps for iOS once your membership is active. The tablet has nightly 121 too and shows the black idle screen.
5. Updated 2026-09-29 02:17 UTC. Also built tonight: CSV import with guesses (phone and computer), marking a target by hand on the phone, Fudd buster mode, the target saving itself with the time shown, and a tap on a number switching that number alone.

**The home page's top picture is the README's product picture** (entry 287; not a request): the sheet, the computer and the phone, numbered 1 to 3 with the README's three lines under it, live once this change publishes. On a narrow screen the whole picture fits, the phone uncut, but the small numbered badges are hard to read on a phone; say if you want them bigger in the picture itself.

**The README's empty row is fixed** (entry 285; not a request): the three lines under the main picture are now a numbered list, with no header row for GitHub to draw.

**Behind the curtain is built** (entry 284; not a request, for planning to look at). Locally: build the site with `python website/build.py` and open `website/_site/tour/how-it-works/index.html`; on the site, once this change is published: https://grouplab.org/tour/how-it-works/, with /opencv/, /hole-detection/ and /pipeline/ under it. Every fact was checked; the corrections are listed in `docs/PHASE1-RESULTS.md` under entry 284 (the markers are 38 on today's sheet, 35 of 37 sheets are named from their codes, six draft articles are not linked, the trace is a real run).

**Is a self-improving detection engine worth it? The study** (entry 261; not a request; `docs/DETECTION-LEARNING-STUDY.md`). Yes, it is
possible and it needs no Claude to run. Build now a scoreboard that re-reads synthetic and real targets with every build; later, automatic
tuning of today's settings against it; not yet a learned model, because the failures found are not ones it fixes and the labelled holes do
not exist in the thousands it needs. The first measurement already found something: a sheet with a gentle curl across it (0.05 in) did
not register at all, while shadows, dim light, blur, noise and JPEG cost at most two or three holes of 25. On your server, whether it has
room is one read-only command away, which needs your approval in the morning.

**The phone's parity work, in order** (entry 258; not a request). Your "A" choices of entry 259 are the build spec. Each ships in its own
nightly and is tried at the next sitting. Rough sizes: (1) full figures with the explanation sheet, large; (2) the bulls you fired at,
medium; (3) Shots Needed to Zero's own page, medium; (4) compare loads, medium; (5) Ballistics as a fifth tab with Dope, Trajectory and
Hit chance, the largest; (6) the set as a checklist, medium; (7) the scan pill, small. Then marking targets GroupLab did not print, CSV
through the share sheet, large sheet advice, and opening a picture shared from another app. `docs/PHONE-PARITY.md` lists every feature
as on the phone, coming or left out, and the site build now fails on a feature with no row.

**DESIGN NEEDED** (entry 295 section 1.3; not a request for you; planning, please): **each load's group drawn in Compare on the phone.**
The approved Compare design (entry 259 screen 4, "one figure at a time") has only the dot-and-range chart, no picture of each load's group,
and "each load in its own color" is not built either. Planning, please draw the two groups for the phone (side by side, or overlaid in
two colors); everything else in entry 295 section 1 is built.

**MIL OR MOA, YOUR CHOICE (entry 294, not a request; in the next nightly):** GroupLab now asks on first start whether your scope is mil or MOA, each rifle keeps its own scope unit and click, and every aiming figure reads in that unit only, the other a tap away. You have already replied on the Discord. Mil bulls: your answer (entry 303) is an option in the target designer, not new sheets; it is being built.

**THE RESULT SCREEN AND THE CAMERA, FIXED (entry 291, not a request; in the next nightly):** the picture now stands upright and fills the width with no empty space; holes are fixed on their own page ("Fix holes": pinch to zoom, move, add, remove, undo, and it asks before throwing changes away), and the picture on the result can no longer be nudged by accident; the Camera or Result button you are on looks selected. An angled picture is read in about a second instead of up to thirty. The camera says "Move back" only when the printing runs out of the frame, "Move closer" when the codes are too small to read, and "Hold steadier" only when the frame is really blurred; the whole crosshair turns green when level. GroupLab Dev now keeps every picture of a sitting on the phone (a switch under About turns it off and deletes them). **At the next sitting:** about ten target pictures (filling the frame, far, off square, and two or three deliberately shaken), then Fix holes, the picture with the phone held four ways, and the green crosshair.

**DESIGN NEEDED** (entry 291 section 2.2; not a request for you; planning, please): **Move in Fix holes, under a fixed crosshair.** Marking A has only Add and Remove. Built meanwhile: "Move this hole" picks the hole up, the picture pans under it, "Put the hole here" drops it; "Add a hole here" full width under the picture, Move and Remove side by side, Undo and Done side by side, then "Back to the result".

**COMPARE AND ALL FIGURES, FIXED (entry 295, not a request; in the next nightly):** on the Fold 7, look at: the Sessions list, where each
row is named by its load, or by date and time where there is no load, with the sheet's name beneath (your two 5x5 sessions should read
by their times); Compare loads, Mean radius and CEP 90, where each name has its own line and the range and value sit beneath with nothing
overlapping and no empty area; Extreme spread, which now says it has no range to compare and points to mean radius; the card below in
plain words, with the dotted word explaining sigma; and a result's All figures, where "Zero, elevation" reads on one line with its value
and note underneath. The sideways picture and the hole buttons on the result are still being fixed (entry 291).

**DESIGN NEEDED (answered by entry 289)** (entry 279 section 4; not a request for you; planning, please): **the 2 MOA sheets Unholy asked for.** The sheets with
1 MOA circles are the 5x5 load development family, a 1.00 in bull (0.95 MOA at 100 yd, 0.87 MOA at 100 m, Letter and A4, plain, C and E),
and the 5x6, a 0.87 in bull. A 2 MOA bull is 2.09 in at 100 yd and 2.29 in at 100 m, and cannot sit on the 5x5's 38 mm pitch. Options:
**A**, 3 by 4 on one Letter or A4 page, 12 bulls at about 64 mm; **B**, 5 by 5 as a set of four sheets like the large format sheets, 25
bulls; **C**, both, B for load development and A for a quick group. Which, and which variants first? Everything else is chosen: Marking
A, Fudd buster page A and saving A with a setting are built, the tabs are next, and row 10's screens are chosen by entry 280.

**The Features page shows each new thing itself** (entry 256; not a request). These entries now have their own picture, drawn as the
sheet prints: **The E bull**, **The C bull** (with its dot), **Zeroing grids read through a scope** (all four C3 sheets, credited to you
with Jylee and Unholy) and **Large format on a home printer** (the four Letter sheets); and **Shots Needed to Zero** (credited to
Jylee) and **Ballistics and hit chances** (the Hit probability view) show their own views. Twelve entries still use a general screen and
are listed as gaps in `docs/figures/SCREENSHOTS.md` until each has its own crop. From now on a new bull, sheet or view is not finished
until it has its own picture there.

**The night of 27 September, in five lines** (entry 243 asked for it; not a request):
1. Finished: sets of sheets pool into one group; every analysis shows progress and can be canceled; the phone has a Targets screen and a side by side result on big screens.
2. Finished: the C bull (a diamond standing on a point, with a dot) and the E bull sit beside the usual one on three sheets each, and the designer and Made for your optic can draw them.
3. Finished: the tabloid and A3 sheets now print as sets of four Letter or A4 sheets; your old printouts still read.
4. Waits on you: **49**, pick the phone's look (A, B or C) from the page it links; **45**, reconnect the Fold 7 and the tablet so the screenshots and measurements can run.
5. Also done: entry 244 (the README now keeps itself current) and the server sitting (the survey worker installed, request 21 closed).

**Shots Needed to Zero, and how fast it is** (entry 252 sections 3 and 4; not a request). It is in the analysis screen's Advanced
figures, under the full CEP table, credited to Jylee. **How long:** about 0.15 to 0.2 seconds on your desktop for groups of 5, 10, 25 or
100 shots (measured), off the screen's own thread, only when that section is open and its inputs change, and remembered after that. The
Fold 7 and the tablet are measured at the next sitting (request 50); from the benchmark's ratios they should take about a quarter and half
a second. **What made it fast:** with the spread known, the answer is an exact formula, with no simulation at all; with the spread uncertain,
only the spread is simulated, 4,000 evenly spread draws rather than random ones, and the formula does the rest; the shot counts are found by
halving the range rather than trying every count. **What gave:** nothing; the numbers are good to far better than a shot, and the screen
says so. The short article is `shots-to-zero` on the research pages.

**Jylee's one-shot zero, evaluated** (entry 250 section 4; not a request). It can be done: the phone already reads the zeroing grid and
finds the hole's offset, and GroupLab already turns an offset into clicks. What is missing is the click value on the phone, a rifle on
the phone to take its usual spread from, and the zero correction on the phone's result screen. What one shot can honestly say: only an
error clearly bigger than the rifle's own spread (about 0.7 MOA for a rifle that shoots 1 MOA groups) is worth dialling off one shot;
anything smaller gets "fire more before adjusting". So one shot is for getting on paper and big errors, not a fine zero. The design that
fits GroupLab is "Zero, step by step": shot 1 gives a rough correction only when it is clearly outside the spread, each further shot
updates the clicks and their interval, and the screen says when more shots stop changing the answer; "Shots Needed to Zero" (entry 252)
is the same question from the other end. The full note is `docs/notes/ONE-SHOT-ZERO.md`. Jylee is credited by name.

**The Ballistics screen, laid out as the B you chose** (entry 247; not a request). Before and after, light, 1400 by 900:
[before](../figures/screens/before/ballistics-light-1400x900.png), [after, the trajectory](../figures/screens/after/ballistics-light-1400x900.png),
[after, the hit probability view](../figures/screens/after/ballistics-hit-light-1400x900.png). Three columns like the analysis: the
settings on the left in sections that fold, the chart and the full table in the middle, and the answer at one range on the right, with
the elevation large in amber; a row or a point on the chart chooses the range. The hit probability calculator is the middle's second
view, as your addition drew it. Nothing the solver or the simulation computes changed. Dark and high contrast follow the same tokens.



**The Fold 7 and the Tab S8 Ultra stay connected for testing** (entries 234 to 236): leave Wireless debugging on. The Essential PH-1
can be unplugged. When a phone needs you, the whole list comes here first, in one request (entry 212).

Newest first. Each request says what is needed, why it is needed, and what a good answer looks like.
An answered request is marked **answered** with the date and left here, because the reason something was
asked is worth as much later as the answer was at the time.

**How this file works.** NOTES-FROM-PLANNING.md entry 149 section 5: nothing is asked of Alan through the
Claude Code panel except a command he pastes into a shell. Everything else is written here and the run
carries on. The planning session reads this file and puts the requests to him in a form he can answer in
one sitting. His answers come back as an inbox entry, like everything else. A request here never stops
work: whatever does not depend on the answer is built anyway, and the report says which part is waiting.

At the start of a run, the count of open requests in this file is printed and nothing more.

---

# Answered requests

## 38. The Microsoft Store: your account, the name, and the keys that let releases go there by themselves

**Answered 2026-10-01** (entry 336): GroupLab is in the Microsoft Store, product 9NWJCXBKZNPZ, and you installed it and it works.

**Opened 2026-09-25. Being applied: Part A answered 2026-09-29 (entry 293); Part B, the first submission, was submitted for certification by Alan on 2026-09-30. Waiting on Microsoft's result, which I watch for; it closes when the Store lists GroupLab.** Everything you set works.
The Store package is built with your identity as a draft release, "GroupLab 0.2.0 for the Microsoft Store, draft", on
github.com/oRAirwolf/grouplab/releases (drafts are visible only to you): `grouplab-win-x64.msix`, 87.8 MB, version 0.2.0.0. Its identity
matches the four variables. Microsoft's certification kit passed it with warnings only, none blocking. GroupLab's release process signed
in to the Store and read the product back as "GroupLab" without submitting anything. The Store secret expires about 2028-09-28; a
reminder goes in well before, and a release that cannot sign in says the secret may have expired. One thing to know for Part B: the first
submission is version 0.2.0.0, and the Store only takes higher versions after it, so the first stable release sent to it by itself will be
0.2.1 or later.

**Opened 2026-09-25. Entry 224 section 3.** The Store package is built (CI makes it on every push) and `release.yml` sends each tagged
stable release to the Store by itself once these are in place. Part A is one sitting, about thirty minutes, mostly Microsoft's identity
check. Part B comes after I reply that the first package is ready, and is the Store's one hand-made first submission.

**Part A**

1. **The developer account.** At https://storedeveloper.microsoft.com, sign up as an **individual** developer (free). It asks for an
   identity check; that is the part that takes time.
2. **Reserve the name.** In Partner Center, **Apps and games**, **New product**, **MSIX or PWA app**, name `GroupLab`.
3. **The identity, into the repository's variables.** In the new product, **Product management**, **Product identity**, copy four values,
   then in PowerShell (each asks for its value):

```powershell
gh variable set STORE_IDENTITY_NAME -R oRAirwolf/grouplab            # Package/Identity/Name
gh variable set STORE_PUBLISHER -R oRAirwolf/grouplab                # Package/Identity/Publisher, the CN=... line
gh variable set STORE_PUBLISHER_DISPLAY_NAME -R oRAirwolf/grouplab   # Package/Properties/PublisherDisplayName
gh variable set STORE_PRODUCT_ID -R oRAirwolf/grouplab               # the Store ID, 9 followed by eleven letters and numbers
```

4. **The Entra application.** In Partner Center, **Account settings**, **Tenants**, associate your Entra tenant if it is not already. In
   Entra, register an application (`grouplab-store-publisher`, single tenant, no redirect) and make it a client secret. Back in Partner
   Center, **Account settings**, **User management**, **Microsoft Entra applications**, add it with the **Manager** role. The Seller ID is
   under **Account settings**, **Legal info** (or **Identifiers**).
5. **The four secrets**, in PowerShell (each asks for its value and does not show it):

```powershell
gh secret set AZURE_AD_TENANT_ID -R oRAirwolf/grouplab
gh secret set AZURE_AD_APPLICATION_CLIENT_ID -R oRAirwolf/grouplab
gh secret set AZURE_AD_APPLICATION_SECRET -R oRAirwolf/grouplab
gh secret set SELLER_ID -R oRAirwolf/grouplab
```

**A good answer for part A:** "done", once the eight lines above each say they were set. I then build the first package with your identity
as a draft release and tell you it is ready.

**Part B, after I say the draft is ready.** In Partner Center, **Start your submission** for GroupLab:
- **Pricing and availability:** free, all markets.
- **Properties:** category Sports; privacy policy `https://grouplab.org/research/what-grouplab-sends/`.
- **Age ratings:** answer as `docs/store/LISTING.md` says; expected 3+.
- **Packages:** upload `grouplab-win-x64.msix` from the draft release on github.com/oRAirwolf/grouplab/releases. Where it asks why the
  package needs **runFullTrust**, paste: "GroupLab is a desktop application built with .NET. It needs full trust to open the scans and
  photographs the person chooses, to print targets, and to save reports and sessions where the person chooses."
- **Store listing:** paste each block from `docs/store/LISTING.md` and upload its five screenshots.
- **Submit.** Certification takes a few days. After it, every tagged release is sent to the Store by itself.

---

## 64. A second sheet of each store-bought target, scanned the same way, about five minutes a target, whenever suits (entry 332)

**Closed 2026-10-01, not needed** (entry 341): "I do not plan on scanning other sheets. That is a waste of time. Just assume they are all
the same size or within an acceptable error limit." A store-bought target's scale is now used with a plain warning and a check one tap
away (entries 340 and 341).

**Opened 2026-10-01.** **Why:** a trial shows GroupLab can recognize the five Birchwood Casey targets from a small fingerprint (nothing
in the application yet), and finds their scale to about 0.06 percent, but only against the very sheet the fingerprint was made from.
Whether a remembered scale can be trusted depends on how much one printed sheet differs from the next. **Needed:** for each of the five
(the 6 in and 8 in Shoot-N-C bulls, the sight-in grid, the crosshair and the Eze-Scorer), one more unshot sheet scanned at 600 dpi in the
same corner of the glass as its blank, from a second pack where you have one. Save it as `blank-2.png` in that target's folder under
`C:\Dev\grouplab-local\commercial-targets\`, with a line in its `notes.txt` saying same pack or another. **A good answer:** "done, five
second sheets" (or which ones). If a product's two sheets agree within about 0.2 percent, GroupLab may remember its scale; if not, it
still finds the bulls but asks you for a scale check.

## 69. DESIGN NEEDED: making a store-bought target's fingerprint from a camera photo, the screens, from planning's concepts (entry 344)

**Answered 2026-10-02** (entry 348: "Fingerprint A on both."), and built the same day.

**Opened 2026-10-01.** **Why:** you asked to photograph poster-sized targets that will not fit a scanner and have GroupLab make their
fingerprints for everybody. The engine and a desktop command, `grouplab target-reference`, are being built now; the screens wait for the
concepts planning is drawing today: the steps, choosing how the scale is found (the printed size typed in, a GroupLab sheet or card in
the same photo, or two tapped points and a distance), confirming the bulls, and exporting the small file you send to Code. **A good
answer:** planning's drawings; nothing is needed from you before then.

## 68. DESIGN NEEDED: changing a chronograph pairing on the phone, for the planning session's concepts, no time from you now (entry 342)

**Answered 2026-10-02** (entry 351: "Go with pairing A."), and built the same day.

**Opened 2026-10-01.** **Why:** an imported Garmin Xero string now proposes its own pairing with the shots on both the computer and the
phone: where the chronograph's pauses split a string into groups and only one stretch is as many shots as the sheet, the rest are marked
as not this group's, then a shot the Xero left out, then one marked clean bore, and a skipped number gives the shot fired there no
reading. About a quarter of your strings (132 of 534) hold more than one group. On the computer every mark is a button on its row; the
phone shows the proposal and its reasons and can keep it, or keep the readings unpaired, but has no way yet to change a single mark.
**Needed:** a concept for that screen on the phone (a row per shot and reading with a tap to mark it, perhaps, and where the reasons sit).
**A good answer:** planning's drawing, or "keep it as it is" if the proposal and the computer are enough.

## 65. Garmin Xero exports for the chronograph reader (entries 333 and 334)

**Opened and answered 2026-10-01** (entry 334): "All of the xlsx files in here are garmin chronograph files G:\My Drive\chronograph.files\2026
and G:\My Drive\chronograph.files\2025. Check the older ones as the format may have changed." Copied, read and checked: every Garmin Xero
export reads (92 files, 536 strings, 9,863 shots); the 2023 radar exports, another maker's, read too, Experimental. Nothing was written
to G:\, and no place name or coordinate is read in.

## 63. A GitHub token so TestFlight feedback reaches me, about five minutes, as soon as suits (entry 326)

**Answered 2026-10-01 06:35 UTC** (entry 330): "request 63 done"; the secret is set. **Opened 2026-10-01.** **Why:** Unholy's screenshot and comments went to App Store Connect, where only you can read them. I can read
TestFlight with the key the nightly already has, but nothing I can run is allowed to write into the private
`grouplab-crash-reports` repository, where a tester's words have to go (this repository is public, so they can never go here). With this
token, every feedback item, comment and screenshot, is filed there as an issue by itself, the 14 days so far first; I read each one, fix
it, and say here which nightly the fix is in. The token can do nothing except write issues and files in that one private repository.

1. Open https://github.com/settings/personal-access-tokens/new signed in as oRAirwolf.
2. **Token name** `grouplab-feedback`; **Expiration** 1 year; **Resource owner** oRAirwolf; **Repository access** "Only select
   repositories", and pick **grouplab-crash-reports** alone.
3. Under **Permissions**, **Repository permissions**: **Issues** "Read and write" and **Contents** "Read and write". Nothing else.
4. **Generate token**, and copy it.
5. In PowerShell, run this, and paste the token when it asks:

```
gh secret set CRASH_REPORTS_TOKEN -R oRAirwolf/grouplab
```

   A good result: a line saying the secret CRASH_REPORTS_TOKEN was set. The token is then only in GitHub's secrets.
6. Tell planning "request 63 done".

If you would rather not wait for me, you can also tell planning in your own words what Unholy reported; I fix from that, and the token
still files the rest.

## 60. The iPad on a cable to this computer, like adb for Android, about fifteen minutes, whenever suits (entries 311 and 315)

**Answered 2026-09-30: done, by Code from the Windows shell with Alan tapping Trust and turning on Developer Mode.** The iPad is paired over USB on Apple's own driver and answers (iPad14,2, iPadOS 27.0.1), with Developer Mode on. After the iPad restarts, re-plug the cable. Notes below.

**Opened 2026-09-30.** **Why:** with this I can read GroupLab's own log live and copy its folder from the iPad over USB, the way adb works
for the Fold, instead of asking you for screenshots. Only GroupLab is read: never another app, a notification or anything else on the
iPad. The tool is pymobiledevice3, a Python program.

1. Install **Apple Devices** from the Microsoft Store (it brings the driver Windows needs to talk to an iPad).
2. Plug the iPad mini into this computer with a USB-C cable, unlock it, tap **Trust**, and enter the iPad's passcode.
3. In PowerShell:
   ```
   python -m pip install --user pymobiledevice3
   python -m pymobiledevice3 usbmux list
   ```
   A good result is a short block that names an iPad. Do not paste it anywhere; it carries the iPad's serial number.
4. For the automation of entry 315 later, Developer Mode as well: in PowerShell `python -m pymobiledevice3 amfi reveal-developer-mode`,
   then on the iPad Settings, Privacy & Security, Developer Mode, on, and let it restart; after the restart confirm **Turn On**.

**A good answer:** "the iPad is listed" and whether Developer Mode is on. Leave the cable in when you can.

**Being done by Code (Alan, 2026-09-30: "do request 60 yourself from the Windows shell").** Notes, newest last, one change at a time:

- *Starting point:* pymobiledevice3 in `C:\Dev\pmd3` (Python 3.13); Apple Mobile Device Support 19.4.0.10 from winget, its service
  running on 127.0.0.1:27015; iTunes and the Store's Apple Devices app removed; `usbmux list --simple` empty; no pair record in
  `C:\ProgramData\Apple\Lockdown` after Trust.
- *Found (read only):* the iPad (USB `VID_05AC&PID_12AB`) is bound to Windows Update's Apple driver `oem23.inf` 538.0.0.0 (2023):
  the composite device to `usbccgp` and its usbmux interface (MI_01) to Microsoft's WinUSB. That driver belongs with the Store app's
  own service. The service Mobile Device Support installs talks to the iPad only through Apple's own USB driver `usbaapl64.sys`, and
  that driver is not on this computer: the installed `Mobile Device Support` folder has no `Drivers` folder and the driver store holds
  only the 538 driver. Apple's MSI (the winget URL, 40,308,736 bytes, SHA-256 B60533FB...D360E9, signature valid, Apple Inc.) does
  carry `Drivers\usbaapl64.inf` (1.67, dated 2017), which claims `VID_05ac&PID_12ab` for the whole device. Windows ranks the newer
  538 driver first, so `usbaapl64` only takes the iPad once 538 is out of the way.
- *Plan, each step undoable:* (1) add `usbaapl64.inf` to the driver store (`pnputil /add-driver`); binds nothing by itself; undo:
  `pnputil /delete-driver <its oemNN.inf>`. (2) Export `oem23.inf` to `C:\Dev\grouplab-trash\2026-09-30\driver-oem23-538\` with
  `pnputil /export-driver`, then `pnputil /delete-driver oem23.inf /uninstall`, so the iPad falls back to `usbaapl64`; undo:
  `pnputil /add-driver <that folder>\*.inf /install`. (3) Restart Apple Mobile Device Service and list again. Then Trust on the iPad.
- *Done, 2026-09-30 about 12:45 UTC, each step elevated by a hidden PowerShell (the UAC setting let it through without a prompt):*
  (1) `pnputil /add-driver usbaapl64.inf`: published as `oem104.inf`; nothing rebound, list still empty. (2) `oem23.inf` exported to
  `C:\Dev\grouplab-trash\2026-09-30\driver-oem23-538\` (appleusb.inf, AppleUSB.cat, AppleLowerFilter.sys, AppleKmdfFilter.sys,
  AppleUsbFilter.dll), then deleted with `/uninstall`: the device record moved to `oem104.inf`, but the running stack kept the old
  filters until a restart. (3) Restarting the service: still empty. (4) `pnputil /restart-device`: refused, "pending system reboot".
  (5) `pnputil /remove-device <the iPad> /subtree`, then `/scan-devices`: the iPad came back on `USBAAPL64` alone (running), and
  `usbmux list` **lists the iPad**. No computer restart was needed. Windows Update may offer the 538 driver again later; if the list
  goes empty after an update, the same step 2 and 5 undo it.
- *Paired, 2026-09-30 12:26 UTC:* Alan unlocked the iPad and tapped Trust; `pymobiledevice3 lockdown pair` saved the pair record in
  `C:\ProgramData\Apple\Lockdown` (9,386 bytes) and `lockdown info` answers (iPad14,2, iPadOS 27.0.1). The live log filtered to
  GroupLab works once GroupLab is open (nothing else is read). `amfi reveal-developer-mode` ran, so the switch is now in Settings,
  Privacy & Security; Developer Mode is still off. **Left for Alan, only for entry 315 later:** turn Developer Mode on there and let the
  iPad restart. Copying GroupLab's folder needs file sharing in the app, which comes with the next build that carries entry 311.
- *After Developer Mode (Alan turned it on and confirmed it, 12:30 UTC):* the iPad stayed listed but every lockdown query hung for
  40 s. (6) Restarting Apple Mobile Device Service: the list went empty ("Device is not connected"); this service seems to find an
  iPad only when it arrives, not when the service starts. (7) The step 5 remove-and-rescan again: this time the iPad did not come
  back; the port shows two "Unknown USB Device (Device Descriptor Request Failed)". (8) One more rescan: no change. Needs a replug.
  Lesson: after the iPad restarts, re-plug the cable rather than restart the service or remove the device.
- *Replugged, 12:40 UTC:* no Trust prompt (the pair record held); `lockdown info` answers and `amfi developer-mode-status` reads
  true. Request 60 is done. For entry 315, iPadOS 17 and later reach developer services through a tunnel
  (`pymobiledevice3 lockdown start-tunnel`, elevated), set up when that work starts.

## 55. iOS: the Apple steps after you enrol, about forty minutes, once (entry 278 item 6)

**Answered 2026-09-30: all ten secrets are set** (the eight for iOS, including IOS_SHARE_PROFILE, and the two for the Mac), and the app is named GroupLab in App Store Connect. Nothing more to do: nightly 134 is the first to sign and send to TestFlight and to notarize the Mac build, and what it reports goes in the next report.

**Added 2026-09-30 (entry 306): the Mac, about twenty minutes, after the iOS secrets.** This signs and notarizes the Mac build, so it opens
without the xattr step. It needs the Account Holder role. The team ID and App Store Connect key you set for iOS are reused.

1. In Git Bash:

   ```
   cd /c/Dev/keys/apple
   openssl req -new -newkey rsa:2048 -nodes -keyout devid.key -out devid.csr -subj "/CN=Alan Hayes/C=US"
   ```

2. developer.apple.com, Certificates, the + button, Developer ID Application (G2 Sub-CA): upload devid.csr and download the .cer.
3. In Git Bash, in the same folder (choose a password when asked):

   ```
   openssl x509 -inform DER -in developerID_application.cer -out devid.pem
   openssl pkcs12 -export -legacy -inkey devid.key -in devid.pem -out devid.p12 -name "Developer ID Application"
   gh secret set MACOS_DEVID_CERT_P12 -R oRAirwolf/grouplab --body "$(base64 -w0 devid.p12)"
   gh secret set MACOS_DEVID_CERT_PASSWORD -R oRAirwolf/grouplab
   ```

   The last command asks for the password; paste it.

A good result: the next nightly's run summary says "macOS macos-arm64: signed, notarized and stapled" and that Gatekeeper accepted it
as a Notarized Developer ID. Code never opens that folder.

**Added 2026-09-29 (entry 290): an eighth secret, for the share extension.** The iPhone app now has a share extension (so Google Photos can
share into GroupLab), and it needs its own identifiers. Do these with the steps below, in the Apple Developer site, Certificates,
Identifiers and Profiles:

1. Identifiers, the + button, App Groups: create group.org.grouplab.app (description: GroupLab).
2. Identifiers, org.grouplab.app: turn on App Groups, Configure, tick group.org.grouplab.app, Save.
3. Identifiers, the + button, App IDs, App: create org.grouplab.app.share (description: GroupLab Share), turn on App Groups, tick
   group.org.grouplab.app, Continue, Register.
4. Profiles: edit the App Store profile for org.grouplab.app (or make it again) so it includes the app group, and download it. This
   replaces the file for IOS_PROFILE.
5. Profiles, the + button, App Store Connect: App ID org.grouplab.app.share, the same distribution certificate, name it GroupLab Share App
   Store, download it.
6. In Git Bash in the repository folder, with the two downloaded files (use their real names):

   ```
   base64 -w0 "GroupLab_App_Store.mobileprovision" | gh secret set IOS_PROFILE -R oRAirwolf/grouplab
   base64 -w0 "GroupLab_Share_App_Store.mobileprovision" | gh secret set IOS_SHARE_PROFILE -R oRAirwolf/grouplab
   ```

   A good result is two lines saying each secret was set. The next nightly's "The Apple secrets" step then lists all eight as "set, its
   shape is right".

**Opened 2026-09-28 (entry 278 item 6, entry 279 item 1).** **Not before** your Apple Developer Program membership (individual) shows as
active in the Apple Developer app. **Why:** the nightly's iOS job builds on GitHub's Mac machines and sends each build to TestFlight, and
for that it needs four things only you can make: an app identifier, a distribution certificate, a provisioning profile and an App Store
Connect API key. They go straight from your computer into GitHub's secrets with `gh secret set`; nobody else ever sees them, me included.
Keep every file below in `C:\Dev\keys\apple\`, which I never open. **Needed, in order** (the shell is Git Bash in MobaXterm, in
`C:\Dev\keys\apple`):

1. **Team ID.** developer.apple.com, Account, Membership details: copy the Team ID (ten letters and digits). Then
   `gh secret set APPLE_TEAM_ID -R oRAirwolf/grouplab` and paste it when asked. Done: `gh secret list -R oRAirwolf/grouplab` lists it.
2. **The app identifier.** developer.apple.com, Certificates, Identifiers & Profiles, Identifiers, the + button, App IDs, App. Description
   `GroupLab`, Bundle ID **Explicit** `org.grouplab.app`, no capabilities ticked, Continue, Register. Done: it is in the Identifiers list.
3. **A certificate request, made on Windows.** In Git Bash, with your Apple ID's email in place of the words:
   `openssl req -new -newkey rsa:2048 -nodes -keyout grouplab-dist.key -out grouplab-dist.csr -subj "/emailAddress=YOUR-APPLE-ID-EMAIL/CN=Alan Hayes/C=US"`
   Done: two new files, `grouplab-dist.key` (never share it) and `grouplab-dist.csr`.
4. **The distribution certificate.** Certificates, the + button, **Apple Distribution**, Continue, choose `grouplab-dist.csr`, Continue,
   Download. Save the downloaded `distribution.cer` in the same folder. Then, choosing a password when asked:
   `openssl x509 -inform DER -in distribution.cer -out distribution.pem && openssl pkcs12 -export -inkey grouplab-dist.key -in distribution.pem -out grouplab-dist.p12 -certpbe PBE-SHA1-3DES -keypbe PBE-SHA1-3DES -macalg sha1`
   then `base64 -w0 grouplab-dist.p12 | gh secret set IOS_DIST_CERT_P12 -R oRAirwolf/grouplab` and
   `gh secret set IOS_DIST_CERT_PASSWORD -R oRAirwolf/grouplab` (paste the password). Done: both listed.
5. **The provisioning profile.** Profiles, the + button, Distribution, **App Store Connect**, Continue, App ID `org.grouplab.app`, the
   certificate from step 4, name `GroupLab App Store`, Generate, Download. Then
   `base64 -w0 GroupLab_App_Store.mobileprovision | gh secret set IOS_PROFILE -R oRAirwolf/grouplab` (use the downloaded file's name if
   it differs). Done: listed.
6. **The API key.** appstoreconnect.apple.com, Users and Access, Integrations, App Store Connect API, Team Keys, the + button. Name
   `GroupLab CI`, Access **App Manager**, Generate. Copy the **Issuer ID** (above the table) and the **Key ID** (in the row), and Download
   the key: `AuthKey_<KeyID>.p8`, which Apple lets you download **once**. Then `gh secret set APPLE_API_ISSUER_ID -R oRAirwolf/grouplab`,
   `gh secret set APPLE_API_KEY_ID -R oRAirwolf/grouplab` (paste each), and `gh secret set APPLE_API_KEY_P8 -R oRAirwolf/grouplab < AuthKey_<KeyID>.p8`.
   Done: all three listed.
7. **The app record.** App Store Connect, Apps, the + button, New App: Platforms iOS, Name `GroupLab` (if Apple says it is taken, try
   `GroupLab Targets` and tell me which), Primary Language English (U.S.), Bundle ID `org.grouplab.app`, SKU `grouplab-ios`, User Access
   Full Access, Create. Done: the app page opens with a TestFlight tab.

**A good answer:** "Apple steps done", and the app name if it is not GroupLab. The seven secret names above are what the nightly's iOS job
reads; until they are all there it builds without signing and uploads nothing. Nothing here submits anything to the App Store.

## 53. Question 67 tested: three check pages, one scan each, card photos (entry 278 item 3), about thirty minutes

**ANSWERED 2026-09-29 (entry 291).** The scale test is done: the printer printed at its true size (the scans read 100.01 to 100.07%); the
card photos read about 0.4% large, most of it the card-thickness correction; outline B reads worst and A and C are about equal, C a little
ahead. The picture GroupLab took by itself was page A with your first card on it, so every Guided check passed. Request 56 is what to do
next.

**Opened 2026-09-28 (entry 278 item 3). TEST PAGES READY** (made 2026-09-28 by `grouplab scale-test-pages`; the label sits clear of every marker).
**Needed:**

1. Print `TEST-A.pdf`, `TEST-B.pdf` and `TEST-C.pdf` from `C:\Dev\grouplab-local\scale-test\` in one batch, at **100 percent**
   ("Actual size", never "Fit"), on Letter, on the same printer. Each says TEST A, B or C in large type and "not for use"; they differ
   only in the card outline: A the outline 3 mm outside the card (as built), B a hairline on the card's edge, C corner marks only.
2. Scan each printed page on the Brother flatbed at **600 dpi**, the whole page, before anything is laid on it. Save as `scan-A.png`,
   `scan-B.png`, `scan-C.png` (or .jpg, .tif) in the same folder. These scans are the truth for each page's real print scale.
3. On each page lay a **new** card (any bank or ID card) in its outline and take the printer check's card photo in GroupLab Dev
   (Settings, Printers, Add a printer, "A card and one photo", Next, Take the picture; once a printer is saved the button reads Check again). Then do the same with an **old, worn** card, and with a **dark** card if you have one.
   If GroupLab Dev cannot read page B or C, take ordinary phone photos instead, straight down, in room light, the whole page in view.
4. Copy the photos from the phone into the same folder named `A-new.jpg`, `A-old.jpg`, `A-dark.jpg`, `B-new.jpg` and so on.

**Why:** question 67 asks which outline lets the camera measure the card most accurately. You chose to test rather than choose; I
measure every card photo against its page's scan and report which outline reads most accurately and most consistently, new card and
old, with the numbers. **A good answer:** "scale test done", and which cards you used.

## 52. One approval: a read-only look at the server's size (entry 261 section 6), about one minute

**Answered 2026-09-28**: "run the server read", and the command ran at 17:45 UTC. Two processors, 11.9 GB of memory with 10.2 GB
available and no swap, 36 GB free of 45 GB, load 0.64. It has room; `docs/DETECTION-LEARNING-STUDY.md` section 6 has the sizing.

**What:** when you are at the computer, say "run the server read". I then run this one command, which stops for your approval in the
panel because every ssh does:

`ssh -i "C:\Users\Airwolf\Documents\ssh-key-2026-03-25.key" ubuntu@ssh.pissinhot.com "nproc; free -m; df -h /home; uptime"`

**Why:** entry 261 asked whether the server has the room to re-read every sent target by itself. This prints its processor count, memory,
free disk and load, and changes nothing. **A good answer:** "run the server read", then approve it once.

## 51. Five shots into a black diamond, and one scan (about 20 minutes at the range)

**Answered 2026-09-28 (entry 254). Nothing to do: no shots needed.** Your aim point card of 26 September already had a real shot through
the black of its C diamond. Its bright core is 0.194 in across, about what a hole shows on white paper; the simulation's holes in black
were far smaller than real ones, which is all that was wrong. Cut from the scan and set into GroupLab's own drawing of the C sheet, the E
bull and every C3 diamond, that real hole is found every time, with the caliber named or not. So the C3 zeroing grids are in the library
now, and the C and E sheets need no warning.

**Opened 2026-09-28 (entries 251 and 252, question 64).** **Needed:** print `C:\Dev\grouplab-local\zero-concepts\C3-GL-ZERO-MOA-100Y.pdf`
(or the MIL one) at 100 percent, fire five rounds at the diamond at any distance so most land **in its black**, and scan the sheet at 600
dpi like the others; put the scan with the rest. **Why:** the C3 grids are built, but the check before release found that GroupLab refuses
a hole in solid black as too small in its simulation; the same happens on the C and E bulls. Whether it happens with real holes is the one
thing a simulation cannot say, and one scan settles it. The GroupLab application will not read this printout yet (the C3 sheets are held
back), so I measure the scan here. **A good answer:** the scan, and which calibre it was.

## 49. How GroupLab should look on the phone: A, B or C

**Answered 2026-09-28 (entry 246): B, cards for the thumb. Built, and in nightly 115; nothing to do.** Real screenshots replace the
drawings. The Fold 7: [first run](../figures/screens/phone/fold-firstrun-light.png) ([dark](../figures/screens/phone/fold-firstrun-dark.png)),
[capture](../figures/screens/phone/fold-capture-light.png) ([dark](../figures/screens/phone/fold-capture-dark.png)), [a result](../figures/screens/phone/fold-result-light.png)
([dark](../figures/screens/phone/fold-result-dark.png)), [Targets](../figures/screens/phone/fold-targets-light.png) ([dark](../figures/screens/phone/fold-targets-dark.png)),
[Settings](../figures/screens/phone/fold-settings-light.png) ([dark](../figures/screens/phone/fold-settings-dark.png)). The tablet: [a result held
sideways](../figures/screens/phone/tab-result-landscape-light.png) ([dark](../figures/screens/phone/tab-result-landscape-dark.png)), [upright](../figures/screens/phone/tab-result-portrait-light.png)
([dark](../figures/screens/phone/tab-result-portrait-dark.png)), [Sessions](../figures/screens/phone/tab-sessions-landscape-light.png), [Targets](../figures/screens/phone/tab-targets-landscape-light.png),
[Settings](../figures/screens/phone/tab-settings-landscape-light.png). The Fold held sideways: [a result](../figures/screens/phone/fold-result-landscape-light.png) ([dark](../figures/screens/phone/fold-result-landscape-dark.png)), [Sessions](../figures/screens/phone/fold-sessions-landscape-dark.png).
The new icon beside GroupLab Dev's: [Fold](../figures/screens/phone/icons-fold.png), [tablet](../figures/screens/phone/icons-tab.png).
The Features page shows them for the phone's own features. The result is your Dominus K scan of 26 September.

**Needed:** your pick of three looks for the phone and tablet, or a mix of them. **Why:** entry 243 section 3.5 asked to bring the
desktop's look to the phone, and the look is not changed without you. **Where:** the page is private, at
https://claude.ai/artifact/LvBKewGhR2BaVRYfKeCdpz, and the same file is on this computer at
`C:\Dev\grouplab-local\design-concepts\phone-concepts-2026-09-27.html` (open it in a browser). It shows today's phone screens and
then each concept on four screens (the first run, a result, Settings and the new Targets screen), in dark, light or both.

- **A, the desktop carried over:** flat surfaces with hairlines, IBM Plex, a top bar with the wordmark, one amber button a screen. Closest to the desktop.
- **B, cards for the thumb:** the desktop's colors and type on rounded panels, big tappable choices, figure tiles. Most like other Android apps.
- **C, readout first:** a result opens on mean radius in large amber type with the other figures beneath; one first-run question a page. The most change.

**A good answer:** one letter, or parts from more than one ("C's result screen, A for the rest"). Only the chosen one is built, and its
screenshots from the Fold 7 and the tablet then replace these drawings. Nothing else waits on it: tonight's accent fix (the phone's
blue is now the desktop's amber) is a mismatch fixed, not a choice.

## 48. The Features page and the optic tour stop are up

**Answered 2026-09-27 (entry 242). Nothing to do; look when you like.** https://grouplab.org/features/ lists every feature by group, each
with the build it arrived in, its platforms and links to the tour, the user guide and the research behind it, and the three newest at the
top and on the home page. https://grouplab.org/tour/optic/ is the "Made for your optic" stop, with the Targets screen filled in for 100
yards at 10x and at 4x; every number on it is the generator's own. The planning session will look it over for anything missing.

## 47. Your benchmark questions: what has run, and what the survey page shows

**Answered 2026-09-27 (entry 240). Nothing to do.**

1. **Has the Windows application run a benchmark on any PC?** Yes, yours: your desktop ran it on nightly 111 at 10:29 UTC on 27 September,
   1.8 seconds, at most 482 MB, all 25 holes found, and it went with a report. That is the first desktop benchmark; nightly 110 never ran
   one (request 40). Whether anybody else's PC has is in the server's counts, which I read in the server sitting that closes tonight's queue.
2. **The Android ones:** the Tab S8 Ultra's screen said 4.6 seconds, at most 446 MB, 25 of 25, sent with a report. The Fold 7's line is
   request 44, since it was locked. Beside the spike's reference for the published scan (7.9 s desktop, 17 s Fold 7), which is a different
   and larger piece of work than the benchmark's own sheet, so the two are not the same measure.
3. **The page waits for ten a group, as written.** Until then https://grouplab.org/survey/ shows your three machines by name, as the
   project's own test devices, and says "not enough reports yet" for everybody else; operating systems and memory show the same way.
4. **More memory on bigger phones** (your suggestion): adopted as a rule that reads what each device has, and measured first. Working
   above 8 megapixels changed no result that matters, so every phone stays at 8 and a big phone's memory is kept in reserve; the details
   are in `docs/ANDROID.md` section 14.

## 45. The Fold 7 and the Tab S8 Ultra: reconnect both, about five minutes

**Answered 2026-09-28 (entry 246). Nothing to do.** You reconnected both; two sittings ran: the Fold's benchmark and memory,
GroupLab Dev, look B on every screen of both, and the icons. The devices can be put away.

**Opened 2026-09-27 (entry 234).** Both dropped off the desktop tonight: the phone script's first run restarted the connection program
while nobody was there to answer it, the Fold 7 now refuses connections (its Wireless debugging closed while it slept) and the tablet left
USB. The script is fixed so it cannot do that unattended again. Tonight's queue needs both: GroupLab Dev's first install and its log
(entry 234), the memory a picked photo costs on each (entry 239), the benchmark numbers (entry 240 and request 44), and the tablet's
side by side layout and the phone's Targets screen (entry 243).

1. **Fold 7:** unlock it; Settings, Developer options, **Wireless debugging** off and on again; in Developer options turn **Stay awake**
   on (the screen stays on while it charges); put it on the charger unlocked. While it is open, request 44's line is on GroupLab's
   Settings screen.
2. **Tab S8 Ultra:** unplug the USB cable and plug it back in; if the tablet asks "Allow USB debugging?", tick **Always allow** and press
   **OK**; turn **Stay awake** on too, and leave it on the charger unlocked.

A good answer is "both reconnected". Nothing on either is touched except GroupLab and GroupLab Dev, and the notifications on the lock
screen are never read.

## 44. The survey page: one line from the Fold 7's screen

**Answered 2026-09-28 (entry 246). Nothing to do.** Read over the desk's connection from the Fold's Settings: last run 27 September
18:22, 2.6 seconds, at most 438 MB, 25 of 25 holes, sent with a report. It is on https://grouplab.org/survey/ beside the desktop and the
tablet.

**Opened 2026-09-27 (entry 241).** The page is at https://grouplab.org/survey/ once the site has published this entry (about eight
minutes after the push). It shows your three machines by name as the project's own test devices: the desktop (1.8 s, from the desktop's
own settings) and the Tab S8 Ultra (4.6 s, from its Settings screen). **The Fold 7's result is missing** because the phone was locked
when the others were read, and I do not unlock your phone.

**What to do, about a minute:** on the Fold 7, open GroupLab, then Settings, and scroll to **The benchmark**. Tell the planning session the
line that begins "Last run", for example "Last run 27 September 2026, 04:15. The benchmark took 5.1 seconds and at most 450 MB of memory,
and found 25 of its 25 holes." That line is all that is needed; it goes on the page as the Fold's result.

**Also on the page, and nothing for you to do:** everybody else's figures appear there once the server side of entry 241 is installed
(the new survey worker and the site sync that keeps its figures in place), which I do with sudo in the same sitting as request 21. Until
then that half says "not enough reports yet", which is also true: a group needs ten machines before it is shown.

## 43. The Tab S8 Ultra: GroupLab on it, what the big screen showed

**Answered 2026-09-27 (entry 236).** Nothing to do. From now on the tablet is used only when a layout change needs it, like the older phones.

1. Nightly 111 is on the tablet and the Fold 7, and each has been started once; the Fold's first-run questions wait for you. The tablet's were answered with your choices during the check, and it was put back to 111 afterwards, so answer them again when you open it.
2. Portrait, landscape, Settings and a window at half and a third of the screen all work. The published sample analyzed the same as on the Fold (25 shots), in about 58 s against the Fold's 50 s, and about 555 MB at most.
3. **Plainly broken, fixed:** when the tablet restarted GroupLab's window while the old one was still closing (a change of window mode does it), GroupLab stopped. Fixed from the next nightly, and tried four times on the tablet without a stop.
4. **For the plan:** in landscape the analysis is a phone-width column in the middle of the screen; a big screen should show the plot and the sheet side by side. DeX was not tried (it is off).
5. Screenshots and logs are in `C:\Dev\grouplab-local\android-tabs8u-110\`.

---

## 42. GroupLab is back on your Fold 7

**Answered 2026-09-27 (entry 235 section 4).** Nothing to do. The nightly app (the APK signed with the upload key, now nightly 111) is installed
over wireless debugging and started once; it is waiting on its first-run sharing questions for your answers. It is the side-loaded copy, so a
later nightly APK installs over it, and the Play copy cannot until this one is uninstalled.

---

## 41. The Play build on your Fold 7, driven from the desktop: what it did

**Answered 2026-09-27 (entry 232).** Nothing to do; this is the report.

1. Connected over wireless debugging with no help needed. The first run had already been answered; Settings matched your choices except targets, which said "Send every target automatically", now **Ask me each time** as you asked; error reports and the survey are on. 110 offers no benchmark on the phone (confirmed; the next nightly does).
2. Cold start to the first screen in 0.52 s. The published 600 dpi sample (a 17 MB scan) analyzed correctly, 25 shots, in about 50 s from choosing it to the result, twice. Turning the phone kept the result. No crash and no ANR in the phone's log.
3. **Wrong and fixed:** the phone asked for the distance in meters and gave sizes in cm on a US phone (it could not see its region), and Settings showed the version as 0.2.0 rather than 0.2.0-nightly.110, which error reports carry too. Both are fixed from the next nightly.
4. **For the plan:** the phone has no Targets screen yet; 50 s for a large scan wants a progress line; the Play copy cannot be replaced by a nightly APK (uninstall first).
5. Screenshots and the log are in `C:\Dev\grouplab-local\android-play-110\`; the test file pushed to the phone was removed.

---

## 40. Did the benchmark run when you clicked Yes? No, and the window no longer leaves you wondering

**Answered 2026-09-27 (entry 227 section 2).** Nothing to do; this is the answer to your question.

**No, it did not run.** In nightly 110, Yes on the survey question only switched the survey on. The benchmark was a separate button
under the question, and answering closed the whole question, button included, so it was never offered again on that screen. Your own
log on this PC says the same: at 05:18 on 27 September (UTC) it records your Yes and a first report sent with no analyses and no
benchmark in it, and no benchmark run at all. The report holds only what the first run screen listed; nothing else was read.

**What changes, from the next nightly:** after Yes, the window asks whether to run the benchmark now or later instead of closing. Running
it shows its progress and a Cancel button, and says when it finished and what it found. Settings, under Sharing, shows whether the survey
is on, when the benchmark last ran and its result, and a button to run it now. The Android app gets the same.

---

## 39. The first full Oracle backup: one look in the console after Sunday 2026-09-27 09:00 UTC

**Answered 2026-09-27 (entry 235).** Your screenshot showed the first Full backup, and the schedules; you moved the weekly Full to Sunday
12:00 UTC, kept 13 days, so it no longer lands on the daily's two day retention. `docs/RESTORE.md` has all of it. Request 46 is the one
look to confirm the new schedule works, on or after 4 October.

What this request asked, kept for the record: five minutes, whenever you are next near the console.

The first backup (26 September, 09:01 UTC) is **Incremental**. Oracle keeps the chain of incrementals it needs by itself, so a restore
works today, but it rests on that chain. The policy makes a **Full** backup every Sunday, the first due on 2026-09-27 at 09:00 UTC. Once
one exists, the server can be brought back from that one backup alone.

In the Oracle console, **Block Storage, Boot Volume Backups**: look for **a second row whose type is Full**, state Available, created on
27 September. **A good answer:** "there is a Full backup dated 27 September", or a screenshot. If there is none by Monday, say so, and
the policy gets checked.

---

## 37. Signing the Windows download: a choice, whenever suits you

**Answered 2026-09-25: not yet** (entry 224 section 2). Alan: "As of right now, nobody is getting windows smart screen warnings. Lets
hold off for now." The comparison stays in `docs/RELEASE-PLAN.md` for when it is revisited. **Opened 2026-09-25. Entry 219 item D4.** Today a download of GroupLab shows Windows' SmartScreen warning. `docs/RELEASE-PLAN.md` sets out
the options with their current costs. **The recommendation: Azure Artifact Signing, about $120 a year**, for the direct download, signed
from CI with no key file for anyone to keep; and later the Microsoft Store, which is free for individual developers and removes the warning
for Store installs, once an MSIX package is worth making. An EV certificate no longer skips the warning, so it is not worth its price.

**A good answer** is one of: "Artifact Signing, go ahead" (then Code writes the exact setup steps, which need your Azure sign-in and an
identity check); "the Store first"; "an OV certificate"; or "not yet". Nothing is bought or set up until you say.

---

## 36. The Play Store install on the Fold 7: one try, two minutes

**Answered 2026-09-27 (entry 231).** You installed GroupLab on the Fold 7 from the Play Store through the testers' link and it opened
to the first-run sharing window. Nothing more to do. The Play copy and a nightly APK cannot be installed over each other; `docs/ANDROID.md`
section 12 says how to move between them. **Update (entry 234):** you uninstalled the Play copy on purpose, since
installing nightlies over adb is easier; from the next nightly, testing uses **GroupLab Dev**, which installs beside the Play copy, so the
two never have to be swapped again.

What this request asked, kept for the record:

On the Fold 7, signed in with an account on the testers list, open https://play.google.com/apps/internaltest/4701684356677501640, accept
the invitation, then install GroupLab from the Play Store page it leads to. If the side-loaded copy is still on the phone, uninstall it
first: Play will not replace a copy signed with a different key.

**A good answer:** "the Play Store install works" (it opens and shows its first screen), or what it said instead. Once it works, the
next request is automatic Play uploads, set up the way the Microsoft Store's are; it waits until then.

---

## 35. Backups and automation: the three things only you can do, one sitting, about fifteen minutes

**Answered 2026-09-27** (entry 230): all three steps are done. Steps 1 and 2 were done on 25 September; the first boot volume backup appeared in the console on 26 September at 09:01 UTC, state Available, type Incremental. Request 39 is the one look left, for the first Full backup. **Opened 2026-09-25. Entry 222.** Everything else in entry 222 is Code's: the nightly backup and its weekly restore test, the server
archiving submissions by itself, and the cleanup with its safety net. These three need you. Nothing here is urgent enough to interrupt
anything; the one that matters most is **3**, because today no copy of the server as a whole exists anywhere but on the server.

**1. The backups repository.** In PowerShell on this machine:

```powershell
gh repo create oRAirwolf/grouplab-backups --private --description "GroupLab nightly backups. Private; never made public."
```

A good result: a line ending `grouplab-backups`. Code never creates repositories, so this one is yours.

**2. The archive token**, so the server can put submissions in the private archive without this computer. On github.com: your picture,
top right, then **Settings**, **Developer settings**, **Personal access tokens**, **Fine-grained tokens**, **Generate new token**.
- Token name: `grouplab-archive-worker`. Expiration: 366 days.
- Resource owner: `oRAirwolf`. Repository access: **Only select repositories**, and choose `grouplab-submissions-archive` only.
- Permissions, Repository permissions: **Contents: Read and write**. Leave everything else as it is (Metadata read only is added by
  itself).
- **Generate token** and copy it. Then in the server's shell, where it will ask for the token and not show it:

```bash
sudo /usr/local/sbin/grouplab-set-archive-token
```

A good result: `the archive token is set`. Code installs that script before your sitting and says so in the panel; nobody but you ever
sees the token.

**3. A whole-server backup that lives off the server** (entry 222 section 6.2). The server's own HestiaCP backups are one copy a user,
kept on the server itself, so a disk failure or a bad command takes them with everything else. Oracle Cloud can copy the whole boot
volume every day, off the machine, inside the free tier. In the Oracle Cloud console:
- **Storage**, **Block Storage**, **Backup Policies**, **Create Backup Policy** in the compartment the server is in. Name it
  `grouplab-daily`. Add two schedules: **Incremental, Daily**, keep **2**; and **Full, Weekly**, keep **2**. That is four backups at most,
  inside the free tier's five.
- **Compute**, **Instances**, the server, **Boot volume**, then the boot volume's page, **Edit** (or **Assign backup policy**), choose
  `grouplab-daily`, save.

A good result: the boot volume's page shows the policy, and the next day **Boot Volume Backups** lists one. Until then Code's use of sudo
on the server stays limited to GroupLab's own files and its installer.

**Nothing else needs you.** The scheduled tasks on this computer run as you while you are logged on, so they need no password.

---

## 34. The hardware survey's server side: in the same sitting as 31, five more minutes

**Answered 2026-09-25** (entry 223): the reload and the checks passed, and the survey is now open. **Opened 2026-09-25. Entry 219 item D1, entries 207 and 208. The planning session checks these commands before you run them.** The
**Partly done 2026-09-25** (entry 220): `install.py --survey` ended `done` and `nginx -t` passed. Only the reload and the checks below
are left, which you already have.
survey is built in GroupLab and switched off: it is not asked and nothing is sent until this is installed and the next entry turns it
on. It adds a worker with no network that counts each report and deletes it within the hour. The receiver arrived with the site on
2026-09-25 and refuses every report until the survey is turned on, so nothing is stored before this is installed.

**1. In the server's shell**, after request 31, having copied these from the repository to `/home/ubuntu/grouplab-server/`:
`website/server/install.py`, `website/server/nginx.ssl.conf_grouplab`, `website/server/grouplab-survey-worker.py`,
`website/server/grouplab-survey-worker.service` and `website/server/grouplab-survey-worker.timer`.

```bash
cd /home/ubuntu/grouplab-server
sudo python3 install.py --survey --dry-run
sudo python3 install.py --survey
sudo nginx -t
sudo systemctl reload nginx
curl -sS -o /dev/null -w '%{http_code}\n' https://pissinhot.com/
curl -sS -o /dev/null -w '%{http_code}\n' https://grouplab.org/
curl -sS -X POST -o /dev/null -w '%{http_code}\n' https://grouplab.org/api/survey.php
systemctl list-timers grouplab-survey-worker.timer --no-pager
```

Run `nginx -t` and the reload only if the installer says the include changed; it prints them itself when it does.

**A good result.** The installer ends `done`; `nginx -t` says the test is successful; the two sites answer `200`; the empty POST to
the survey answers `503`, which is the receiver saying it is closed; and the timer is listed with a next run. Send those lines, and the
survey is turned on in the next entry.

---

## 32. The only copy of the submissions on this machine: a backup, your decision

**Answered 2026-09-27 (entry 235): "The archive is enough."** No second copy of `C:\Dev\grouplab-submissions` is set up.

What this request asked, kept for the record. **Opened 2026-09-25. Entry 215 section 4.** Once request 31 has run, the server no longer holds any
submission. What remains is `C:\Dev\grouplab-submissions` on this machine and the private archive on GitHub. The folder here is
outside the repository and, as far as anyone here knows, outside any sync.

**A suggestion, nothing more:** keep a second copy of that one folder somewhere that is not this disk, for example an external drive
copied to now and then, or the folder added to whatever backup this machine already has. I have set nothing up and will not.

**A good answer.** "Backed up to ..." or "the archive is enough". Either closes this.

---

## 31. Take other people's photographs off the web server: the pull again, fixed (the server steps are done)

**Answered 2026-09-25: done by Code** (entry 222 section 2.4): 9 on grouplab.org and 18 on pissinhot.com archived, proven and removed
from the server; `Test-SubmissionsArchive.ps1` restored and verified all 27 under Windows PowerShell 5.1 and PowerShell 7. Nothing is left for
you here. **Opened 2026-09-25. Entries 215 to 218, rewritten by entry 220. The planning session checks these commands before you run them.**
Your first run did the server side cleanly and pulled three submissions, then stopped at the archive with `gh.exe : release not
found`. That was Windows PowerShell 5.1 treating gh's normal words on stderr as fatal. **Nothing was removed from the server**: removal
comes after the archive in the script, and the first archive call stopped it. Every program the scripts run now goes through one helper
that judges by the exit code alone, and the archive was tested for exactly this case under Windows PowerShell 5.1 and PowerShell 7
(`tests/powershell/archive-tests.ps1`, now in CI as well). A dry run now changes nothing and says what it would do.

**Do not repeat the server steps** (`install.py`); they are done.

**In PowerShell on this machine**, a dry run of each first, then the real run. The first is grouplab.org, the second the old
pissinhot.com folder:

```powershell
cd C:\Dev\grouplab\scripts
.\Get-TargetSubmissions.ps1 -RemoteRoot /home/airwolf/web/grouplab.org/private/ready -WhatIf
.\Get-TargetSubmissions.ps1 -RemoteRoot /home/airwolf/web/grouplab.org/private/ready
.\Get-TargetSubmissions.ps1 -WhatIf
.\Get-TargetSubmissions.ps1
.\Test-SubmissionsArchive.ps1
```

**A good result.** Each dry run ends `Dry run: would archive and then remove N from the server; 0 would be kept there. Nothing was
changed.` (9 on grouplab.org). Each real run lists every folder as `archived and removed from the server`, then `N removed from the
server; 0 kept there.` and the ledger line. The last command ends `... restored and verified, 0 problem(s)`. A folder that is kept is
listed with its reason and stays on the server and here. Send the last lines of each.

**Why now.** It is other people's photographs on a web server, kept longer than they were promised.

---

## 30. Your older test phones: a note, nothing to do

**Opened 2026-09-25. Entry 207. Answered 2026-09-25**, entries 211 and 212, and kept as a note of what the phones are and when they are
needed; nothing is asked now. The **Essential PH-1**, Android 10, Snapdragon 835, 4 GB, read from the phone itself; the **Galaxy S20 5G**,
Android 13, 8 GB; and a **OnePlus 6T**, Android 11 (entry 213), optional at the milestone. They come out only at the milestones in `docs/ANDROID.md`: once
before the first Play closed testing release, in one sitting, and otherwise only for a problem the Fold 7 and the emulator cannot show.

---

## 29. The Fold 7: three steps, then put it away

**Opened 2026-09-25. Entry 209. Answered 2026-09-25**, entry 211: both screens turned upside down, and Google Drive offered a
folder in the picker. Everything that could be run over adb is done (entry 209: the resolutions, the cameras, the start up).
These three need your hands. GroupLab spike is already installed and its screen shows a **Screen** list, a **Run detection** button and a
**Choose a folder** button.

1. **Folded, upside down.** With the phone folded, open GroupLab spike on the cover screen. Turn the phone upside down, so the USB-C port
   is at the top, with rotation not locked. **Look for:** the spike's screen turns to read the right way up within a moment.
2. **Unfolded, upside down.** Unfold it and do the same on the inner screen: turn it so the hinge side that was on your left is on your
   right. **Look for:** the same, it turns. (Upside down was fixed in entry 205 and checked over adb with rotation locked at 180; this is
   the sensor doing it by itself.)
3. **The folder picker.** Press **Choose a folder**. Android's picker opens. Open its side menu (the three lines at the top left) and look
   at what is listed. **Look for:** whether **Google Drive** and **OneDrive** appear there at all, and if you tap one, whether its
   **Use this folder** button is offered or greyed out. Then press Back or cancel; there is no need to choose anything. If you do choose a
   folder, the spike notes only which app it came from, never the folder's name.

**A good answer.** Three short lines: "1 turned", "2 turned", and for 3 which of Google Drive and OneDrive appeared and whether either let
you use a folder. Then the phone can be put away.

**Why.** Step 3 decides whether the sync folder of `docs/ANDROID.md` section 8 is possible on Android at all.

---

## 27. Android: fold, unfold and turn the spike, about five minutes

**Opened 2026-09-25. Entry 202. Answered 2026-09-25**, entry 205: all passed; upside down portrait is fixed since. GroupLab spike is installed on the Fold 7 (its icon says "GroupLab spike"). Its screen lists, under
**Screen**, every size it has been given: the time, the size in dp, a word (compact, medium or expanded), and the pixels. This checks
that folding and turning keep it working, which only hands can do.

1. With the phone folded, open **GroupLab spike** on the cover screen and press **Run detection**. Wait until a line naming
   `gl-cf25-ltr-d-25-shots-600-dpi.png` appears, up to a minute.
2. **Unfold the phone** while it is open. It should carry on without restarting: the lines already there stay, and a new line appears
   saying **medium** or **expanded**, with the two panels now side by side.
3. **Turn the phone sideways**, then back. Each turn adds a line; nothing already there disappears.
4. **Fold it again.** It should go back to **compact** on the cover screen, with the two panels one above the other, and all the lines
   still there.
5. Settings, Display, **Font size and style**: move the font size to the largest, go back to the spike, and look at whether any text
   is cut off at its edges. Put the font size back.
6. The Tab S8 Ultra, if it is to hand: steps 1, 3 and 5 on it. Not needed for the first report.

**What to look for, and what to send back.** Anything that restarted (the lines vanished), anything drawn under the hinge or cut off,
and anything that took more than a moment to settle. A photograph of the phone's screen after step 4 is the easiest answer, and it
never needs to show anything but the spike. Plain words are fine too: "all fine", or what went wrong at which step.

**Why.** Entry 199 section 1.2: folding and turning are ordinary events and must keep the work. This decides whether Avalonia is right
for the phone before any real screen is built on it.

---

## 26. Android: the Fold 7 and the tablet, ready for a test build

**Opened 2026-09-25. Entry 198 section 3.1. Answered 2026-09-25**, entry 202: the Fold 7 is paired and `adb` lists it as
`SM_F966U1`. Wireless debugging turns itself off after a while; if it has, entry 202 says a one-line request goes here.

**On the Fold 7:** Settings, About phone, Software information, tap **Build number** seven times. Then Settings, **Developer
options**, turn on **Wireless debugging**, open it, and tap **Pair device with pairing code**. It shows an address with a port, and a
six-digit code.

**In PowerShell on this machine**, with the address and port the phone shows for pairing, then the code when asked:

```powershell
C:\Dev\tools\android-sdk\platform-tools\adb.exe pair <address:port shown under the pairing code>
C:\Dev\tools\android-sdk\platform-tools\adb.exe connect <address:port shown on the Wireless debugging screen itself>
C:\Dev\tools\android-sdk\platform-tools\adb.exe devices -l
```

The same for the Tab S8 Ultra if you want it tested in the same sitting; it is not needed for the first run.

**Why.** The first stage ends with the detector running on the phone and its time measured there. Nothing can be installed on it
without this.

**A good answer.** The last command lists the phone with the word `device` after it and a model name beginning `SM-F`. Say "phone
paired"; the addresses do not need to be sent. Wireless debugging turns itself off after a while, so it may need turning on again
when the test build is ready.

---

## 25. Android: the .NET Android workload and the Android SDK

**Opened 2026-09-25. Entry 198 section 3.2. Answered 2026-09-25**, entries 200 and 201: the workload is installed (10.0.401), the SDK
is in `C:\Dev\tools\android-sdk`, `ANDROID_HOME` points at it, and `adb version` prints `Android Debug Bridge version 1.0.41`. The first
try at the SDK step failed at restore; entry 201 found the likelier cause was running it while the workload install was still going in
the administrator window. **Nothing more to do.** The commands below are the ones that worked, in the order to run them, for the record
or another machine.

**First, in PowerShell run as administrator**, because the workload installs into Program Files. Wait until it prints
`Successfully installed workload(s) android.` before going on:

```powershell
dotnet workload install android
```

**Then in ordinary PowerShell.** A throwaway Android project in the temporary folder, only to ask the build to fetch what it needs; the
SDK goes in `C:\Dev\tools\android-sdk`, the Android SDK licenses are accepted on your behalf, and the throwaway is deleted.
`RestoreConfigFile` points the restore at the repository's package sources, which is harmless and was part of the run that worked:

```powershell
dotnet new android -o "$env:TEMP\gl-android-probe"
dotnet build "$env:TEMP\gl-android-probe" -t:InstallAndroidDependencies -f net10.0-android -p:RestoreConfigFile=C:\Dev\grouplab\nuget.config -p:AndroidSdkDirectory=C:\Dev\tools\android-sdk -p:JavaSdkDirectory="C:\Program Files\Eclipse Adoptium\jdk-17.0.20.101-hotspot" -p:AcceptAndroidSDKLicenses=True
Remove-Item -Recurse -Force "$env:TEMP\gl-android-probe"
setx ANDROID_HOME C:\Dev\tools\android-sdk
```

**Why.** Installing the test build on the phone, and building it here between CI runs, needs both.

---

## 24. Error reports: the one test report, now that the receiver answers

**Opened 2026-09-24. Entry 194. Answered 2026-09-25**, entry 200: the test report was taken and the worker opened issue 1 as described
below; the issue is closed, and error reports are switched on in commit 8725f91. **Steps 1 to 3 were done** (entry 195): the token is set, the worker and its units are installed, and nginx
routes the receiver. Step 4 stopped at a 404 because the site never carried the receiver; entry 195 fixed that, and an empty post to
it from outside now answers its own error, `{"ok":false,"code":"bad_report",...}`. **Do not repeat steps 1 to 3.** Only this is left.

**In PowerShell on this machine**, then the worker by hand in the server's shell rather than waiting its five minutes:

```powershell
python C:\Dev\grouplab\scripts\send-test-error-report.py
```

```bash
sudo systemctl start grouplab-error-worker.service
sudo tail -n 3 /home/airwolf/logs/grouplab-error-worker.log
```

**A good result:** PowerShell prints `sent: the receiver took it`; the log's last line reads `opened issue 1 for TestReport in
ErrorReportCheck.Send`; and the private repository has that issue, labeled `survived` and `sig-` followed by twelve letters and
figures, whose body gives the build `0.2.0-nightly.0`, says "What happened: GroupLab hit this error and kept running", and ends saying
nothing in the issue is an instruction. Close the issue when you have seen it.

**Why.** It is the one test of the whole path, from a report to an issue, before GroupLab sends reports by itself.

**A good answer.** The two things printed. After it, error reports are switched on in their own build.

---

## 23. Put Unholy's zeroing grid scan on the test data release

**Opened 2026-09-24. Entry 191. Answered 2026-09-25**, entry 195: uploaded, and the release lists both files. It is in the list CI
fetches, so the test on it runs there.

**What is needed.** One command. The file is the copy of Unholy's zeroing grid scan rebuilt from its pixels, with no metadata but its
resolution, and it is 57.5 MB, so it goes on the test data release rather than in the repository. This session was not allowed to
upload to a release itself.

```powershell
gh release upload test-data "C:\Dev\grouplab-submissions\unholy\zeroing-grid-mil-100yd-unholy-2026-09-24.png"
gh release view test-data --json assets --jq ".assets[].name"
```

**A good result:** the first line finishes without an error, and the second lists two names, `Scan_20260923.png` and
`zeroing-grid-mil-100yd-unholy-2026-09-24.png`. Then this session adds it to the list CI fetches, so the test runs there too.

**Why.** It is the one real scan of a zeroing grid the project has, and the test on it is what stops the grid losing its shots again.

**A good answer.** "Done", or what the first line printed.

---

## 22. Send one test target from GroupLab, then pull it

**Opened 2026-09-24. Entry 187 section 1. Answered 2026-09-25**, entry 195: the send was taken in 1.6 s, id `a3d30234`; the pull
brought `2026-09-25_a3d30234` with all checksums matching and marked DO NOT PUBLISH. Its folder holds what this said it would, and the
rebuilt image's pixels are the published sample's exactly. Sending from the application is switched on. The program the first command
ran was a one-off in a temporary folder and has been deleted; nothing here points into a temporary folder any more.

**What is needed.** Two commands in PowerShell, a few minutes apart. The first sends one target to grouplab.org exactly as GroupLab
will: the published sample scan (`samples/gl-cf25-ltr-d-25-shots-600-dpi.png`, your own 25 shot sheet, a flatbed scan with no person
and no location in it), the 25 holes GroupLab finds on it, and **testing only** consent. It is a small program this session wrote for
the one test; the session could not send it itself, because posting to the live site needs your say so.

```powershell
dotnet run --project "C:\Users\Airwolf\AppData\Local\Temp\claude\c--Dev-grouplab\25df80e1-3782-4339-9fd2-f7dce06d9933\scratchpad\sendone" -- --send
```

**A good result:** two lines. `detected 25 marks; image target.png, 17602175 bytes, sha256 c52412d8...` and then
`answer after N s: 200 {"ok":true,"id":"xxxxxxxx"}`. The eight characters after `id` name the folder: today's date in UTC, an
underscore, and those eight, for example `2026-09-24_1a2b3c4d`. If the answer is anything but 200, or takes more than a minute, that
is worth a line back as it is; a slow send is what request 21 is for.

Wait three minutes for the worker, then pull:

```powershell
cd C:\Dev\grouplab\scripts
.\Get-TargetSubmissions.ps1 -RemoteRoot /home/airwolf/web/grouplab.org/private/ready
```

**A good result:** `Pulled 2 submission(s)`, the test and the photograph request 15 brought back, then `All checksums match.`, and
both named under `marked DO NOT PUBLISH`. The test's folder in `C:\Dev\grouplab-submissions` holds `001_target-rebuilt.png`,
`meta.json`, `DO-NOT-PUBLISH` and `CONSENT.txt`. `Pulled 0` means the worker has not finished yet; run the pull again in two minutes.

**Why.** Every part of sending has been tested against a stand in, and none of it against the real server. One real target from the
real program to the real worker is the test the upload page had before it opened.

**A good answer.** The two lines from the send and the last lines of the pull. Then sending is switched on in its own build, and the
test is added to request 12's list for removal.

---

## 21. Optional: longer timeouts for the application's receiver

**Answered 2026-09-27 (entry 235 section 3). Nothing to do.** Done without you, as you said to: the server's copy of the include was
already the repository's, so the five minute block was in and nothing needed reloading. The checks: the receiver answers an empty post
with 400, grouplab.org/targets/ 200 and pissinhot.com 200. The survey worker of entry 241 went in at the same sitting, and the four
workers' time limits, which systemd had been ignoring, are now in force.

**Opened 2026-09-24. Entry 165. Optional, and nothing waits on it.** After this was first written, the new receiver on the live site replied to an empty post
with its own 400 through the nginx include already installed, so the receiver is reachable without this. What the
block below adds is a five minute timeout for a large photograph on a slow line, and a server copy of the include that matches the
repository's. Whether and when sending is switched on is question 55, for the planning session.

**What is needed, in the server's shell.** Copy `website/server/nginx.ssl.conf_grouplab` from the repository to
`/home/ubuntu/grouplab-server/`, then:

```bash
cd /home/ubuntu/grouplab-server
sudo python3 install.py --intake --dry-run
sudo python3 install.py --intake
sudo nginx -t && sudo systemctl reload nginx
sleep 60
curl -s -o /dev/null -w '%{http_code}\n' -X POST https://grouplab.org/api/app-submission.php
curl -s -o /dev/null -w '%{http_code}\n' https://grouplab.org/targets/
curl -s -o /dev/null -w '%{http_code}\n' https://pissinhot.com/
```

**A good result:** the dry run names the nginx include as the one file it would replace and nothing missing; `nginx -t` says the
syntax is ok and the test is successful; and the three lines read **400**, **200** and **200**. The 400 is the new receiver
answering an empty post with "The target arrived without its package", which is right. A **404** on the first line would mean the include is
not the one expected, and nginx should be reloaded only after `nginx -t` passes.

**Why.** The application cannot run Turnstile, so it posts to its own receiver, `api/app-submission.php`, protected by the same size
limits, rate limits, hourly cap and disk floor as the upload page, and landing in the same quarantine for the same worker. The receiver
publishes with the site on its own. The include answers every `.php` name it does not list with a 404, so the new receiver needs its
own block there, with a longer timeout because a phone photograph on a slow line takes a while. The worker does not change.

**A good answer.** The output of the block.

---

## 19. Can the ST-4 sheet of 2026-09-20 still be scanned?

**Opened 2026-09-24. Entry 158 program A. Answered 2026-09-24**, entry 187 section 7: the sheet no longer exists. Program A steps 3
and 4 now wait on another commercial gridded sheet, which request 20 asks for in one line.

**What is needed.** If you still have the orange ST-4 sheet with the twenty groups, a 600 dpi scan of it, on the flatbed you used for the
GroupLab sheets. It is larger than Letter, so two overlapping scans are fine; say which half is which.

**Why.** What five shots tell you needs every shot placed, and in the photographs the holes of a group touch and merge: GroupLab found about
one shot in seven as a mark of its own. On a scan it tells one hole from two by their size.

**A good answer.** "The scan is <file>", or "the sheet is gone", which settles that program A needs another sheet shot for it.

---

## 18. Photographs of a scanned GroupLab sheet at 40 to 60 degrees

**Answered 2026-09-27 (entry 238).** Your nineteen photographs of the Dominus K sheet, from straight down to 66 degrees, did it: everything up to 36 degrees matched the scan, and from 38.5 degrees GroupLab started reading marks that are not shots. The limit is now 37 degrees, and the article on curled and angled paper shows it. No more photographs are needed, and the dim light did no harm.

**Opened 2026-09-24. Entry 157. Optional, and nothing waits on it: a limit is set without it.**

**What is needed.** Any GroupLab sheet you have shot and also scanned at 600 dpi, or one you will scan: five or six photographs of it at
about 40, 45, 50, 55 and 60 degrees off square, the phone's normal camera, the whole sheet in the frame, and the scan beside them. The
photographs can go in `C:\Dev\grouplab-range-2026-09-20\photos` or a new folder of the same kind; say which.

**Why.** Entry 157 asks for the angle past which GroupLab refuses a photograph to be measured, not chosen. Your 2026-09-20 photographs
reach 35 degrees and every one of them worked, so the measurement says the limit is somewhere above 35 without saying where. GroupLab
refuses past 40 for now (question 54). Photographs of a scanned sheet at steeper angles show where the holes and bulls stop agreeing with
the scan.

**A good answer.** "The photographs are in <folder>, of the sheet in <scan file>." Nothing else.

---

## 17. Take the test data release off the releases page

**Opened 2026-09-24. Entry 185. Answered 2026-09-24**, entry 188: Alan made the release a draft and it has left the releases page. The
`test-data` tag is still there; CI finds the draft through the API by that tag and the tests that read the file ran. If it ever has to
be undone, the command is `gh release edit test-data --draft=false`.

**What is needed**, in Git Bash on your machine, once the checks on the newest commit on main are green:

```bash
cd /c/Dev/grouplab
gh release edit test-data --draft=true
gh release list --limit 5
```

**A good result:** the list shows the builds and no longer shows "Test data, not a build". The release is not deleted: a draft is only
hidden from the public page, and its file stays attached.

**Why.** It sat among the builds, where people look for something to download. A draft is off that page. Its file is then no longer at
the public download address, so the CI job that can see drafts now fetches it and hands it to the tests, which was pushed first so this
command breaks nothing. The command needs your approval, which is why it is here.

**A good answer.** "Done", and the next CI run's test data job saying it read the release through the API. If that run cannot read the
file, this puts it back exactly as it was:

```bash
gh release edit test-data --draft=false
```

---

## 15. Install the worker that keeps the opt out, and send back the one it refused

**Opened 2026-09-24. Entry 183. Answered 2026-09-24**, entry 186: Alan ran it as written at 11:10 MDT. The dry run named the worker as
the one file to replace; the install kept the old one as a dated backup and re-enabled the timer; the refused submission went back to
quarantine and at 11:13 the log read `back from refused, tried again`, `rebuilt ... again`, `clean, clamdscan` and `ready, 1 files,
opted out of the public data set`. Its folder in ready holds the PNG, `meta.json` and `DO-NOT-PUBLISH`, and no `refused.txt`.
Opted out submissions are accepted from here on.

**One check, only if you are curious.** The installer removes its own older dated backups of a file when it makes a new one, so
`/usr/local/sbin` should hold exactly one `grouplab-intake-worker.py.*.bak`. This line lists them; one line of output is right,
and more than one means the pruning missed, which is worth a line back and nothing else. Do not delete anything.

```bash
ls -la /usr/local/sbin/grouplab-intake-worker.py.*.bak
```

**What is needed, in the server's shell.** First the fixed worker. Copy `website/server/grouplab-intake-worker.py` from the
repository to `/home/ubuntu/grouplab-server/`, then:

```bash
cd /home/ubuntu/grouplab-server
sudo python3 install.py --intake --dry-run
sudo python3 install.py --intake
```

**A good result:** the dry run names the worker as the one file it would replace and nothing missing, and the second
line installs it. The receiver has not changed.

Then the submission it refused, back to quarantine so the worker does it again. The first line shows what is there: a
PNG, `meta.json`, `DO-NOT-PUBLISH`, `refused.txt` and `.attempts`.

```bash
sudo ls -la /home/airwolf/web/grouplab.org/private/refused/2026-09-24_272b33e2
sudo mv /home/airwolf/web/grouplab.org/private/refused/2026-09-24_272b33e2 /home/airwolf/web/grouplab.org/private/quarantine/
sudo touch /home/airwolf/web/grouplab.org/private/quarantine/2026-09-24_272b33e2
```

Within two minutes the worker's timer runs. Then:

```bash
sudo tail -n 6 /home/airwolf/logs/grouplab-intake-worker.log
sudo ls -la /home/airwolf/web/grouplab.org/private/ready/2026-09-24_272b33e2
```

**A good result:** the log's last lines say `back from refused, tried again`, then that the photograph `was rebuilt by an
earlier run`, `rebuilt ... again`, `clean, clamdscan`, and `ready, 1 files, opted out of the public data set`; and the
folder in ready holds the PNG, `meta.json` and `DO-NOT-PUBLISH`, with no `refused.txt`.

**Why.** The receiver writes a `DO-NOT-PUBLISH` marker beside `meta.json` when the box is ticked, and the worker tried to
decode every file in the folder as an image, the marker included, so it refused the whole submission. The worker now
rebuilds only the files the receiver recorded, carries the marker through to ready, and refuses loudly if the marker and
`meta.json` ever disagree. That submission's original was already deleted by the run that refused it, so the worker
rebuilds again from its own PNG, through the same scan.

**A good answer.** The output of the three blocks.

---

## 14. Let the virus scanner take whole files as a stream

**Answered 2026-09-24.** Entry 183: Alan made the change, and the next upload's log read `clean, clamdscan`. Every upload is virus scanned from here on.

**Opened 2026-09-24. Entry 182.**

**What is needed, in the server's shell.** First clamd's limits. The backup goes to your server folder, which nothing reads as
configuration; the first line shows whether the package manages `clamd.conf` from debconf, and the fourth stops it doing so, so a package
upgrade does not put the old limits back; the third and sixth show the four values before and after.

```bash
sudo debconf-show clamav-daemon | grep -E 'debconf|StreamMaxLength|MaxFileSize|MaxScanSize'
sudo cp -p /etc/clamav/clamd.conf /home/ubuntu/grouplab-server/clamd.conf.before-stream
grep -E '^(StreamMaxLength|MaxFileSize|MaxScanSize|AlertExceedsMax) ' /etc/clamav/clamd.conf
echo 'clamav-daemon clamav-daemon/debconf boolean false' | sudo debconf-set-selections
for kv in 'StreamMaxLength 400M' 'MaxFileSize 400M' 'MaxScanSize 400M' 'AlertExceedsMax yes'; do k=${kv%% *}; if grep -q "^$k " /etc/clamav/clamd.conf; then sudo sed -i "s/^$k .*/$kv/" /etc/clamav/clamd.conf; else echo "$kv" | sudo tee -a /etc/clamav/clamd.conf >/dev/null; fi; done
grep -E '^(StreamMaxLength|MaxFileSize|MaxScanSize|AlertExceedsMax) ' /etc/clamav/clamd.conf
sudo systemctl restart clamav-daemon
until clamdscan --ping=1 >/dev/null 2>&1; do sleep 5; done; echo "clamd is answering"
head -c 60000000 /dev/urandom > /tmp/grouplab-stream-check.bin
clamdscan --stream --no-summary /tmp/grouplab-stream-check.bin; echo "exit $?"
rm /tmp/grouplab-stream-check.bin
```

**A good result:** the sixth command prints `StreamMaxLength 400M`, `MaxFileSize 400M`, `MaxScanSize 400M` and `AlertExceedsMax yes`;
then "clamd is answering"; then a line ending `OK` and `exit 0` for a 60 MB file, which the old 25 MB limit would have refused. If
anything goes wrong, `sudo cp -p /home/ubuntu/grouplab-server/clamd.conf.before-stream /etc/clamav/clamd.conf` and a restart put it back.

Then the worker that streams, and the installer that checks those limits. Copy `website/server/grouplab-intake-worker.py` and
`website/server/install.py` from the repository to `/home/ubuntu/grouplab-server/`, and:

```bash
cd /home/ubuntu/grouplab-server
sudo python3 install.py --intake --dry-run
sudo python3 install.py --intake
```

**A good result:** the dry run lists the worker as the file it would replace and names nothing missing. If it lists a clamd.conf line,
the first block did not take.

**Why.** The worker handed clamd an open file from inside its sandbox, and clamd's AppArmor profile refused it as a disconnected path, so
nothing has been scanned. Streaming sends the bytes instead, so nothing about the sandbox or AppArmor changes. The limits are 400 MB
because the largest file the worker scans is the rebuilt PNG, up to about 361 MB at the worker's 120 megapixel cap; Ubuntu's 25 MB would
refuse even a 600 dpi scan's rebuild, and a file over `MaxFileSize` or `MaxScanSize` is skipped and called clean unless
`AlertExceedsMax` is on.

**A good answer.** The output of both blocks, and then send one photograph through grouplab.org/targets: the worker's log should say
`clean, clamdscan` for it.

---

## 13. Clear what the test suite left in %TEMP% before entry 179

**Opened and answered 2026-09-24**, entry 179 section 1.1: Alan asked for the cleanup to be done for him rather than by hand, so I did
it in one listed command: 15,456 `grouplab-*` entries and 4,292 empty random folders made by `dotnet test` since 2026-09-13, about
1.2 GB. Nothing to do.

---

## 12. Remove the old pissinhot.com submissions from that server, when you choose

**Opened 2026-09-24. Entry 178 section 4. Answered 2026-09-25 by being replaced**: entry 215 made the pull remove what it has
verified and archived, and request 31 is the one sitting that clears the backlog this asked for. Kept for the record.

**What is needed.** Your entry 129 decision is that the server keeps nothing once it has been read. The 18 old submissions are still on
pissinhot.com. In PowerShell:

```powershell
cd C:\Dev\grouplab\scripts
.\Remove-ReadSubmissions.ps1 -WhatIf
.\Remove-ReadSubmissions.ps1
```

**A good result:** the dry run lists what it would remove and what it would leave alone and why; the real run removes those and ends with
`done: N removed`. **It removes only what the ledger marks ingested**, after checking the copy here still matches, and the ledger marks 6 of
the 18: the other 12 are left alone, and say so, until they are ingested. That is the rule working, not a fault.

**Added by entry 187, ready since entry 195: the test target from request 22.** It is pulled, checked and marked read in the ledger.
It is removed from grouplab.org, not pissinhot.com, and never kept as test data:

```powershell
cd C:\Dev\grouplab\scripts
.\Remove-ReadSubmissions.ps1 -RemoteRoot /home/airwolf/web/grouplab.org/private/ready -Only 2026-09-25_a3d30234
```

**Why.** A photograph somebody sent, sitting on a web server that no longer receives any, is a risk nobody agreed to.

**A good answer.** "Done", or "not yet".

---

## 11. The virus scanner as a daemon, HEIC, and the committed intake worker

**Opened 2026-09-24. Entry 176. Answered 2026-09-24**, entry 181: installed at 03:57 Mountain, the ClamAV daemon and HEIC support
in cleanly and the drop-in out; the worker then would not start on Windows line endings, which Alan's hot fix removed and entry 181
stops for good.

**What is needed, in the server's shell, in this order.**

1. The scanner's daemon and client, and HEIC decoding. Your server has the room: 11,927 MB, and clamd keeps about a gigabyte.

   ```bash
   sudo apt-get install -y clamav-daemon clamdscan libheif-examples
   sudo systemctl enable --now clamav-daemon
   until clamdscan --ping=1 >/dev/null 2>&1; do sleep 5; done; echo "clamd is answering"
   echo hello > /tmp/grouplab-clamd-check.txt && clamdscan --fdpass --no-summary /tmp/grouplab-clamd-check.txt; echo "exit $?"
   heif-convert --version | head -1
   free -m
   ```

   **A good result:** "clamd is answering" within a minute or two, then a line ending `OK` and `exit 0`, a version from heif-convert, and
   `free -m` showing about a gigabyte less available than before.

2. The committed worker, its unit and the installer. Copy `website/server/grouplab-intake-worker.py`,
   `website/server/grouplab-intake-worker.service` and `website/server/install.py` from the repository to `/home/ubuntu/grouplab-server/`,
   then:

   ```bash
   cd /home/ubuntu/grouplab-server
   sudo python3 install.py --intake --dry-run
   sudo python3 install.py --intake
   ```

   **A good result:** the dry run lists the worker and its unit as the files it would replace and nothing about missing packages. If it
   names a missing package, install that one and run it again.

3. The hot fix out, so the committed limit applies:

   ```bash
   sudo rm /etc/systemd/system/grouplab-intake-worker.service.d/memory.conf
   sudo rmdir /etc/systemd/system/grouplab-intake-worker.service.d
   sudo systemctl daemon-reload
   systemctl show grouplab-intake-worker -p MemoryMax -p RestrictAddressFamilies
   sudo systemctl start grouplab-intake-worker.service
   journalctl -u grouplab-intake-worker.service -n 20 --no-pager
   ```

   **A good result:** `MemoryMax=1677721600`, `RestrictAddressFamilies=AF_UNIX`, and a journal with no `oom-kill`, ending in the worker's
   own lines.

**Why.** The worker was killed for memory on every run, because standalone clamscan loads its whole database into the worker's 1 GB.
With the daemon the database lives once in clamd, and the worker keeps a tight limit that is now derived from its pixel cap. Phones send
HEIC, which Ubuntu's Pillow cannot read. And a scanner that does not complete is now said in each file's record and by the pull script.

**A good answer.** The outputs of the three blocks.

---

## 10. Replace the site sync's hot fix with the committed version

**Opened 2026-09-24. Entries 174 and 175. Answered 2026-09-24**, entry 178 section 5: installed at 03:37 Mountain, both hashes
`bb8a8636...`, and the server's sync matches the repository again. Its comment was reworded afterwards in `dcf01a1` and nothing else;
the next reinstall picks that up, and nothing needs doing for it.

**What is needed.** Your hot fix of entry 175, `CHECK_TRIES = 12` and `CHECK_WAIT_SECONDS = 10` edited into
`/usr/local/sbin/grouplab-site-sync.py`, is now what the repository says, and the repository's copy also reads nginx's
`open_file_cache_valid` when it runs and waits that long plus half a minute. Copy `website/server/grouplab-site-sync.py` from the
repository to `/home/ubuntu/grouplab-server/`, then in the server's shell:

```bash
cd /home/ubuntu/grouplab-server
sudo python3 install.py --dry-run
sudo python3 install.py
sha256sum /usr/local/sbin/grouplab-site-sync.py grouplab-site-sync.py
```

**A good result:** the dry run says it would replace the sync script and nothing else, the real run says it wrote it and kept the old one,
and the two hashes at the end are the same. The hot fix's backup, `grouplab-site-sync.py.before-window`, can stay where it is.

**Why.** So the server runs what the repository says again, and the next change to the sync is not undone by an edit made by hand.

**A good answer.** The four lines ran, and the hashes match.

---

## 8. The friend's 2026-09-23 scan is 56 MB: publish it whole, or smaller?

**Opened 2026-09-24. Entry 162 section 1. Answered 2026-09-24**, by entry 171 section 6: Alan left it to the planning session on one
condition, nothing that causes space problems later, and it chose 3. The rebuilt scan is a download on the `test-data` release, CI
fetches it and checks its SHA-256, and `samples/PROVENANCE.md` names the release and the hash. Any future sample over about 10 MB goes
the same way, and `TestDataTests` fails if one is committed.

**What is needed.** A choice of how to publish `Scan_20260923.png`, which the friend has consented to.

**Why.** Rebuilt from its pixels with no metadata, it is still 55,971,430 bytes, because scanner noise does
not compress. Scan 3, the other published sample, is 16.8 MB. A file committed to git is carried by every
clone for ever and can only be removed by rewriting history, which this project has done once already and
does not want to repeat. The consent record is written in `samples/PROVENANCE.md` and the tests already run
the scan wherever it is on the machine, so nothing waits on this except CI running those tests too.

**The choices.**

1. **Commit it whole, 56 MB.** Every test runs everywhere, including CI, on exactly the sheet that showed
   the defect. GitHub warns above 50 MB and refuses above 100.
2. **Commit it at 300 dpi, about 14 MB.** Still a real scan of the real sheet, and GroupLab reads 300 dpi
   routinely. The figures move slightly, so the tests would hold the 300 dpi numbers.
3. **Publish it as a download on a GitHub release, not in the repository.** Nothing is added to every clone;
   CI fetches it by its SHA-256 when it runs the tests.

**A good answer.** 1, 2 or 3. I would pick 3: it keeps the repository small and the tests exact.

---

## 7. What name, if any, should the macOS tester be thanked under?

**Opened 2026-09-24. Entry 166 section 5. Answered 2026-09-24**, by entry 171 section 6: thank him as **Fenix**. The credit itself is
entry 166 section 5's work, in the queue.

**What is needed.** The name the macOS tester would like to appear under in the project's list of people who
tested it, or a line saying he would rather be listed as an anonymous macOS tester.

**Why.** He ran nightly 93 on a MacBook Pro, sent the first macOS diagnostic log and answered the checklist,
which found two real defects: Command shortcuts that do nothing and pinch zoom that was never built. He is
owed credit, and a name is not something to invent.

**A good answer.** A name and how he wants it written, or "anonymous". Until then he is credited as an
anonymous macOS tester.

**Also coming, and not yet written here:** entry 165's receiver for targets sent from the analysis screen
reuses entry 129's quarantine, worker and folders. If building it shows it needs anything on the server
beyond request 1's five steps, those commands are added here in full as soon as that is known.

---

## 6. May one crop of one photographed hole be published?

**Opened 2026-09-23. Entry 153 section 5. Answered 2026-09-24**, by entry 171 section 6. Alan: "Yes any of my photographs or scans can
be published unless I specify one cannot." Recorded in `samples/PROVENANCE.md` as a standing consent for his own photographs and
scans, which does not reach anything a friend shot; the 2026-09-16 friend scan is still never published.

**What is needed.** Permission to publish a crop of a single bullet hole from one of the photographs from
the 2026-09-20 range day, about three quarters of an inch square, showing the hole and the paper around
it. Not the sheet, not the load block, not anything that identifies the place.

**Why.** Entry 153 section 5 asks for three crops of real holes with their measurements drawn on: a clean
one, one with a shadow on one edge, and a torn or overlapping pair. Three crops are now on the article and
all three are from the sample scan, because that scan is the only real material with a consent record. The
shadow case is the whole finding of question 38, it is the reason a photographed hole measures anywhere
from 0.9 to 1.45 times the bullet, and it exists only in a photograph. The article currently describes it
and cannot show it, which is exactly the gap this entry was written to close.

**A good answer.** Yes or no. If yes, a line saying so, and the crop is made the same way the others were:
rebuilt from pixels, no metadata carried, no location read at any point, and a consent record committed
before the image is. If no, the article keeps the line explaining why there is no photograph there, which
is honest and costs nothing.

---

## 5. Pre-approve the commands ordinary work needs, so you are asked once instead of fifty times

**Opened 2026-09-23. Entry 160 section 6. Answered 2026-09-24**, entry 186: Alan applied the commands. Before that, entry 171 section 6: Alan applied it with one change. The existing
`settings.local.json` allowed `git push *`, which covers a force push and contradicted this request's own promise that a force push
would still ask, so that rule is removed and the narrow push rule below replaces it. Closed when Alan confirms.

**What is needed.** One setting change on your side, so that ordinary commands in this repository run
without a prompt each time.

Create `C:\Dev\grouplab\.claude\settings.local.json` with the content below, or add these lines to the
`permissions.allow` list if that file already exists. It is your own local file, it is not committed,
and nothing here changes what the repository does.

```json
{
  "permissions": {
    "allow": [
      "Bash(git status:*)", "Bash(git diff:*)", "Bash(git log:*)", "Bash(git show:*)",
      "Bash(git add:*)", "Bash(git commit:*)", "Bash(git fetch:*)", "Bash(git rebase:*)",
      "Bash(git push origin phase-1:main)", "Bash(git ls-tree:*)", "Bash(git for-each-ref:*)",
      "Bash(grep:*)", "Bash(rg:*)", "Bash(find:*)", "Bash(ls:*)", "Bash(wc:*)",
      "Bash(head:*)", "Bash(tail:*)", "Bash(cat:*)", "Bash(sed -n:*)",
      "Bash(dotnet build:*)", "Bash(dotnet test:*)", "Bash(dotnet run --project src/GroupLab.Cli:*)",
      "Bash(python:*)", "Bash(python3:*)", "Bash(php:*)",
      "Bash(gh run list:*)", "Bash(gh run view:*)", "Bash(gh release list:*)", "Bash(gh release view:*)"
    ]
  }
}
```

**Why.** You have been approving every command, including `git status`. A one hour run becomes several
hours of your attention, and each prompt costs a round trip of context as well as your time. The list
above is written out in `CLAUDE.md` under "The commands ordinary work needs", so what it covers is on
the record rather than only in a settings file.

**What it deliberately leaves out, and what will still stop and ask you every single time:** anything
with `sudo`, any `ssh` or `scp`, `rm -rf`, `git push --force`, any `git tag`, any change to a repository
setting, and anything writing outside the repository. Those are the ones worth reading before you say
yes, and they stay that way.

**A good answer.** "Done", or a narrower list if any line above is more than you want to pre-approve.
Removing lines only costs prompts; it breaks nothing.

---

## 4. The Discord channel names, and the server's own rules

**Opened 2026-09-23. Entry 151 sections 1.2 and 1.5. Answered 2026-09-24**, by entry 171 section 3: the planning session built the
server and gave the channels and the rules itself. They are in `website/links.json`, which the community page reads.

**What is needed.** The names of the channels inside each of the five groups on the Discord server, and the
text of the server's rules.

**Why.** `grouplab.org/discord` is a real page now instead of a redirect, and entry 151 asks it to show the
channel list in plain words so somebody can see what they are joining before they join, and to summarise the
rules so they are readable before joining rather than only after. The five group names are known, so the page
is live and honest with a line about each group. The channels inside them are not, and nothing invented them:
the page says what each group is for and stops there. The rules section on the page is the project's own
expectations, written here, not a copy of the server's.

**A good answer.** A paste of the channel list, and a paste of the rules channel. Both go into
`website/links.json`, which is the one source the page reads, and the page becomes exact without a rewrite.

---

## 3. The photograph annotations, for the paper-tearing program

**Opened 2026-09-23. Entry 158 section 2. Answered 2026-09-24**, by entry 172: the ST-4 target's annotated photograph is the only
annotated material, and program A runs on it. The twenty six photographs stay available without ground truth.

**What is needed.** For the 100 yard precision rifle photographs, which shot is which in each group, and
the load behind it: most were five shots with a 6.5 Creedmoor, and the annotations say which photograph
is which so a hole can be tied to a shot rather than guessed at.

**Why.** Entry 158 asks whether the conclusions drawn about supersonic bullets tearing paper are real or
an artefact of how the holes were measured. That question cannot be answered from unlabelled holes. Step 1
of the program is the part that needs Alan, and the rest of the program is designed around what the
annotations turn out to say.

**A good answer.** Per photograph: the number of shots, the cartridge, and anything known about which hole
came from which shot. Approximate is useful. "I do not remember for that one" is also useful, because it
takes that photograph out of the evidence rather than leaving it in as a guess.

**Already in hand with the planning session.** Written down here so it is on the record; not chased.

---

## 2. The hit probability screenshots

**Opened 2026-09-23. Entry 156. Answered 2026-09-24**, entry 180: done on Alan's side, as entry 156's sections 7 and 8 record the
Blackburn Defense calculator's inputs, outputs and the two ideas to take from it. Entry 156 is built from those.

**What is needed.** Screenshots of the hit probability tools Alan already uses, as a reference for what a
shooter expects to see and which inputs are worth showing first.

**Why.** Entry 156 puts hit probability on the Ballistics screen, computed from the shooter's own measured
dispersion rather than from a number typed in. The mathematics is decided. The layout and the defaults are
not, and guessing them produces a screen that is correct and unfamiliar. A screen a shooter recognises
from the tools they already use is one they can read without being taught.

**A good answer.** Any screenshots at all, with a line saying which tool each one is from and which parts
of it he actually looks at. The parts he ignores are as useful as the parts he uses.

**Already in hand with the planning session.** Written down here so it is on the record; not chased.

---

## 1. The target upload page: the end to end test, then the redirect

**Opened 2026-09-23. Answered 2026-09-24**, entries 177 and 178. The end to end test went through from a desktop browser and a phone,
`pissinhot.com/targets` redirects to `grouplab.org/targets/` and the old receiver answers 410, and the last pull from pissinhot.com found
nothing new. **Entry 129 is complete.** Request 12 is the one thing left from it, and it is optional.

**The redirect as it was actually run, which is the version to follow if it is ever done again.** Entry 178: the first version of these
instructions put the backup beside the include, and HestiaCP loads every `nginx.ssl.conf_` file in that folder, so nginx loaded the backup
too and `nginx -t` failed on a duplicate directive. The backup goes outside the folder:

```bash
sudo cp -p /home/airwolf/conf/web/pissinhot.com/nginx.ssl.conf_targets /home/ubuntu/grouplab-server/pissinhot-nginx.ssl.conf_targets.before-redirect
sudo tee /home/airwolf/conf/web/pissinhot.com/nginx.ssl.conf_targets >/dev/null <<'EOF'
# pissinhot.com/targets moved to grouplab.org/targets. NOTES-FROM-PLANNING.md entries 129 and 173.
client_max_body_size 96m;

location = /targets      { return 301 https://grouplab.org/targets/; }
location = /targets.html { return 301 https://grouplab.org/targets/; }
location = /api/upload.php {
    default_type text/plain;
    return 410 "Target uploads have moved to https://grouplab.org/targets/\n";
}
EOF
sudo nginx -t && sudo systemctl reload nginx
sleep 60
curl -s -o /dev/null -w '%{http_code} %{redirect_url}\n' https://pissinhot.com/targets
curl -s -o /dev/null -w '%{http_code}\n' -X POST https://pissinhot.com/api/upload.php
curl -s -o /dev/null -w '%{http_code}\n' https://pissinhot.com/
```

The minute's wait is on purpose: a graceful reload lets an old nginx worker answer a request or two before it exits, and the first check
straight after the reload read 200 for `/targets` before every later one read 301. It had not failed.
