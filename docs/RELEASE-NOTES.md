# Release notes

Every build of GroupLab anyone could download, newest first. This file is the source of truth: the page at <https://grouplab.org/releases/> is built from it, and it reads here on GitHub too.

GroupLab 1.0 is ready to use and still in active development, so a new build arrives often; the builds before 1.0 were pre-releases.

**How to read this.** Every build says what is in it, whoever it affects. **What you will notice** is the part you meet: something on screen, something that behaves differently, something new or gone, something fixed, or a change to what gets installed. **Under the hood** is everything else in the application in plain words, such as a check that now runs or work nobody can perceive yet. Changes to this website, the guides and the research are not listed here, because they are not in the application; the website says when it changes. A build shows only the headings it has, and a build that changed nothing in the application says so in one line. Where a build has something wrong with it that matters, it says so under **Known issues**.

**Every entry was rewritten on 2026-09-24 from its build's own commits** (NOTES-FROM-PLANNING.md entry 168). Notes that had been cut off at a line break are whole again; website, research and documentation changes are gone from the builds, because they are not in the application and the website says when it changes; and a build that changed nothing in the application says so in one line and names the build it is the same as. **Known issues** sections are kept exactly as they were written. Two builds, nightly 25 and nightly 12, keep the text they were published with, because their notes were written before today's checks existed.

**Why the nightly numbers skip.** Up to nightly 91 a nightly was numbered by the workflow run that built it, and a run that was cancelled or skipped still took its number. From nightly 92 the number is the last published build plus one, so from there a gap means a number was never used, and a build that should not have been made is named as such below rather than hidden.

---

## 1.0.0-nightly.287

**2026-12-31**, commit `80273aa`. Nightly.

**What you will notice**

- Elevation and windage adjustments now also show the length at the target's distance (inches or centimeters), for ballistic apps such as Applied Ballistics that take an elevation offset in length units, as Alan asked.
- On the phone, the zero correction for a scope set in shooter's MOA (SMOA) is now shown in SMOA, with its clicks; it was shown in true MOA.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.287)

---

## 1.0.0-nightly.286

**2026-12-29**, commit `c586dc7`. Nightly.

**What you will notice**

- On Android, a shared picture of a sheet with a sighter bull could lose its words, such as the Sighter tag; the words now stay.
- With your caliber entered, finding the holes on a scan is a little faster again, and the holes it finds are the same.

**Under the hood**

- Correction: the line under Fix holes that opens How you shot this sheet, new in nightly 284, was suggested by a person on the Discord, and its notes did not say so.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.286)

---

## 1.0.0-nightly.285

**2026-12-27**, commit `3f32b93`. Nightly.

**What you will notice**

- A sighter bull is now faded, with a dashed gray ring, gray holes and a small tag, and a bull you marked by hand has blue rings on its holes and a tag of its own, on the picture, the picture you share and the one-page report.
- GroupLab finds the holes on a scan sooner when you have entered the caliber; the holes it finds are the same.
- On the phone, a card under Fix holes now shows how you said you shot the sheet, with a Change button beside it.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.285)

---

## 1.0.0-nightly.284

**2026-12-27**, commit `bf17101`. Nightly.

**What you will notice**

- On the phone, How you shot this sheet can now be opened from a line under Fix holes, so you can answer it before fixing any hole.
- A bull you tap under Some bulls took two or more now keeps every hole nearest it, however many, unless another bull you tapped is short of its two; before, a third shot could be counted on the bull beside it (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.284)

---

## 1.0.0-nightly.283

**2026-12-26**, commit `91b6021`. Nightly.

**What you will notice**

- While you tap the bulls that took two shots, GroupLab now says to choose Every hole to its nearest bull if a bull took three or more; with the other answer, a third shot could be counted on the bull beside it (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.283)

---

## 1.0.0-nightly.282

**2026-12-26**, commit `7e677a5`. Nightly.

**What you will notice**

- On How you shot this sheet, Some bulls took two or more now stays chosen when you press it, on the phone and the computer; it went back to one shot on each bull before you could tap a bull (found from an error report sent from GroupLab).
- Correction: sighters and marking one bull by hand in nightly 281 came from a person who uses GroupLab; its notes did not say so.

**Under the hood**

- On Android 11 and later, GroupLab now notes the phone's own reason when it last closed, such as a crash or too little memory, so a report of GroupLab closing by itself can be explained.

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.282)

---

## 1.0.0-nightly.281

**2026-12-25**, commit `d07cf17`. Nightly.

**What you will notice**

- You can now set a bull aside as a sighter, so its shots count in no load and no figure, on the phone and the computer.
- You can now mark one bull by hand on a sheet GroupLab read, without touching any other bull, where its holes were missed or misread.

**Under the hood**

- The check of a picture's sharpness and light before it is read now takes about a fifth of the time it did on the computer, with every result the same; phones run the same check.
- GroupLab now writes the first lines of its log at once, so a start that is cut off still shows what happened.
- The daily check on Google's test phones no longer runs twice at once when a phone changes a setting while it starts.
- The phone test on Google's service can now fetch what each phone recorded; the files were readable by the development app alone.
- GroupLab Dev, the test version, now runs its daily check on Google's test phones; before, it started there and did nothing.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.281)

---

## 1.0.0-nightly.280

**2026-12-24**, commit `72cd31a`. Nightly.

**What you will notice**

- On Android, Export all my data in Settings makes its file again; before this it failed and nothing was shared (found from an error report sent from GroupLab).
- A screen reader now reads each of the first questions out loud before its answers, Tab no longer wanders to the buttons behind a question or a message, and the picture says what it is when you reach it.

**Under the hood**

- On iPhone and iPad, GroupLab can now read its own made-up sample when asked over a cable, keeping nothing, so each new build is checked on a real iPad.

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.280)

---

## 1.0.0-nightly.279

**2026-12-24**, commit `ce76688`. Nightly.

**What you will notice**

- On the phone, a result now asks "More than one load on this sheet?" and takes you straight to where you say which bulls had which load; you can add a new load there by its name, without going to Ballistics (suggested in an error report sent from GroupLab).

From your reports and targets in this build: 1 change suggested in an error report sent from GroupLab.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.279)

---

## 1.0.0-nightly.278

**2026-12-24**, commit `0da52b7`. Nightly.

**What you will notice**

- On GroupLab's zeroing sheets, the title and the numbers along the edges are no longer counted as holes; a scan with five holes could give 60 or more. Analyze an earlier scan of one again to correct it (found from an error report sent from GroupLab).
- Turning a photo after you set its scale from a rectangle now turns the group's plot and the zero correction with it; you no longer have to set the rectangle again (found from an error report sent from GroupLab).

From your reports and targets in this build: 2 fixes from 2 error reports.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.278)

---

## 1.0.0-nightly.277

**2026-12-24**, commit `7e18e3b`. Nightly.

**What you will notice**

- A load can now carry its price per shot and its batch or lot number, in Equipment on the computer and in the load form on the phone; both are optional (suggested in a GitHub issue).
- Session records on the computer now sorts by any column: click its heading, such as the mean radius, and click again to turn the order round (suggested in a GitHub issue).
- Shots you left out of the count can now be hidden on the group's plot with Hide not counted, on the computer and the phone; it is off until you choose it, and the plot's key says how many are hidden (suggested in a GitHub issue).
- On a photo you turned, or one your camera saved on its side, with the scale set by hand, the group's plot and the zero correction no longer mix up across and up; group sizes were always right (found from an error report sent from GroupLab).
- Bull by bull now shows each bull's center and spread in mil or MOA, like the figures above it, once the shot distance is known; it used to stay in inches (found from a GitHub issue).
- When you mark a target by hand, each aim point's own figures on the phone are in mil or MOA too once the shot distance is known, like the rest of the result (suggested in a GitHub issue).
- On the phone, Capture and Result at the top now look like tabs: the one you are on has orange words over a thick orange line, so it is no longer taken for a button (suggested in an error report sent from GroupLab).
- Your saved sessions now show their mean radius in mil or MOA where the distance is known, on the computer and the phone, so targets shot at different distances can be compared (suggested in a GitHub issue).

From your reports and targets in this build: 2 fixes from 2 error reports, 6 changes suggested in 5 GitHub issues and an error report sent from GroupLab.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.277)

---

## 1.0.0-nightly.276

**2026-12-23**, commit `6838e20`. Nightly.

**What you will notice**

- A hole that runs into a printed edge, a marker or the aim dot is now found, where its joined outline used to get it refused.
- When one hole is missed and one mark is false on a full sheet, GroupLab now leaves the good shots at their own bulls and tells you which bull has no hole and which has two, instead of moving shots along and blaming the zero.
- GroupLab now finds a hole whose torn edges reach far out, and on a photo it takes fewer staples, creases, shadow edges and pen strokes for shots by mistake (found from an error report sent from GroupLab).
- Finding the holes on a photo takes less time, about half as long on a sheet with diamond bulls, and finds the same holes.

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.276)

---

## 1.0.0-nightly.275

**2026-12-15**, commit `ca0793a`. Nightly.

**What you will notice**

- On iPhone and iPad, GroupLab's own code now runs compiled ahead of time, so reading a photo should take much less time; these builds go to testers first and reach the App Store only after a check on a real device.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.275)

---

## 1.0.0-nightly.274

**2026-12-15**, commit `f0f1c43`. Nightly.

**What you will notice**

- On a photograph of a sheet printed in grayscale, GroupLab no longer takes the printer's uneven gray for holes; a mark is now set aside when nothing in it differs from the gray around it (found from an error report sent from GroupLab).
- On the phone, the caliber question now dims the page behind it and ignores taps there, with a stronger edge and a shadow, so it cannot be mistaken for part of the page (found from an error report sent from GroupLab).
- A photo with GroupLab sheets cut off at its edges no longer takes minutes to read, because GroupLab no longer enlarges the whole picture several times over looking for a single code.

**Under the hood**

- The phone now reads the picture library's numbers by copying them directly, taking out what crashed a trial iPhone build; every picture reads exactly as before.

From your reports and targets in this build: 2 fixes from 2 error reports.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.274)

---

## 1.0.0-nightly.273

**2026-12-14**, commit `d043d3d`. Nightly.

**What you will notice**

- Fudd buster mode now opens with two plain sentences saying what the page shows before its numbers start, on the phone and the computer. (Issue 84) (suggested in an error report sent from GroupLab).

From your reports and targets in this build: 1 change suggested in an error report sent from GroupLab.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.273)

---

## 1.0.0-nightly.272

**2026-12-13**, commit `35b4937`. Nightly.

**What you will notice**

- Marking a store-bought target by hand can now take its scale from its printed grid: set two places where grid lines cross, several squares apart, then type how many squares apart they are and the size of one square.
- The second and third sheets of a printed set are now recognized from their corner markers, so a page whose codes are hard to read no longer fails, and a hole just beside a printed marker on a white-backed scan is now found. (Error report 60) (found from a Discord post).
- The phone reads a photo of a target a little sooner, about one to three seconds sooner for a store-bought target, with exactly the same results.

**Under the hood**

- The phone now notes when its first screen is drawn, and an iPhone build that takes too long to show it, or records an error while starting, is stopped before it is sent to Apple.

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.272)

---

## 1.0.0-nightly.271

**2026-12-13**, commit `84cd9a3`. Nightly.

**What you will notice**

- The calibers and shot distances you used lately are now one-tap buttons under the caliber and distance boxes, on the phone and the computer, so you no longer type them each time. (Suggestion 83) (suggested in a Discord post).
- On the phone, a picture GroupLab cannot measure now offers Mark it by hand right on its card, to set the scale from a known length such as a printed grid, and a store-bought grid target is no longer taken for a GroupLab sheet whose codes would not read. (A Discord post, 2026-12-12).
- A photo of a target GroupLab did not print, such as a store-bought sight-in target, no longer shows a red Retake score on the phone; it goes straight to Which target is this?, with Mark it by hand first. (A Discord post, 2026-12-12).

From your reports and targets in this build: 1 change suggested in a Discord post.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.271)

---

## 1.0.0-nightly.270

**2026-12-12**, commit `314dd21`. Nightly.

**What you will notice**

- From two shots, every group figure is now shown with its range beside it, and below five shots a plain warning says how little so few shots can tell; Compare loads and the zero corrections also work from two shots, and each comparison gives its p-value. (Suggestion 82) (suggested in a Discord post).

From your reports and targets in this build: 1 change suggested in a Discord post.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.270)

---

## 1.0.0-nightly.269

**2026-12-12**, commit `d8c2e87`. Nightly.

**What you will notice**

- From three shots, the analysis now shows the extreme spread on its own, the figure a maker's accuracy guarantee uses, with how far the true group could be from it; every other figure still waits for five shots. (Suggestion 82) (suggested in a Discord post).

From your reports and targets in this build: 1 change suggested in a Discord post.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.269)

---

## 1.0.0-nightly.268

**2026-12-11**, commit `246c2ce`. Nightly.

**Under the hood**

- Finding the holes on a scan is a few milliseconds quicker again, with every result exactly the same.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.268)

---

## 1.0.0-nightly.267

**2026-12-11**, commit `5d36a33`. Nightly.

**What you will notice**

- On the phone, Rename a session under Sessions now renames a pooled set too, and a pooled set's own name now leads its tab and its group in Compare on the computer and the phone. (Error report 76) (found from a Discord post).

**Under the hood**

- Behind the scenes, notes on how the iPhone and iPad app runs its code were corrected; nothing that is sent to phones changes.
- Behind the scenes, a test switch measures whether the iPhone and iPad app could run faster; nothing that is sent to phones changes.
- Finding the holes on a 600 dpi scan is a little quicker, about a tenth, with every result exactly the same.
- Behind the scenes, the iPhone and iPad simulator checks build again after a .NET update stopped them, so every new build is started and tested on the simulator before it is sent.
- Behind the scenes, the iPhone and iPad simulator checks build again after a .NET update stopped them, so every new build is started and tested on the simulator before it is sent.
- Behind the scenes, the iPhone and iPad simulator checks build again after a .NET update stopped them, so every new build is started and tested on the simulator before it is sent.
- The iPhone and iPad app's simulator checks now run a copy built the same way as the one sent to phones, so a problem that only shows on a real device is more likely to be caught first.

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.267)

---

## 1.0.0-nightly.266

**2026-12-11**, commit `357c9cf`. Nightly.

**What you will notice**

- On the phone, the list of open targets now has Pool these when two or more saved sheets are open, and Sessions now has Pool sheets beside Compare loads, so pooling sheets is where you look for it. (Suggestion 81) (suggested in an error report sent from GroupLab).

From your reports and targets in this build: 1 change suggested in an error report sent from GroupLab.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.266)

---

## 1.0.0-nightly.265

**2026-12-11**, commit `2af8400`. Nightly.

**What you will notice**

- HEIC photos from an iPhone now open on Windows and Linux too: on Windows once Microsoft's HEIF and HEVC extensions are installed, on Linux with the system's libheif, and where they are missing GroupLab says what to install and how to send a JPEG. (Suggestion 74) (suggested in a Discord post).
- The guided demo on the phone now takes the computer's steps in the same order, its buttons sit side by side, and held sideways its card is slim with Next as an arrow.

From your reports and targets in this build: 1 change suggested in a Discord post.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.265)

---

## 1.0.0-nightly.264

**2026-12-11**, commit `f8e1c25`. Nightly.

**What you will notice**

- HEIC photos from an iPhone now open in GroupLab on a Mac; on Windows and Linux GroupLab says how to send a JPEG instead. (Suggestion 74).
- On the phone, holding a session's row in Sessions now offers Delete, and Delete several deletes the sessions you tick; on the computer, Delete the chosen does the same in Session records. (Suggestion 80).
- On the phone, Choose a photo now opens the picker first and asks for the caliber once the photo is chosen, with the photo shown above the question. (Suggestion 73) (suggested in a Discord post and 2 error reports sent from GroupLab).
- On the phone, Undo and Done on Fix holes now stay at the bottom of the screen, as do the buttons that finish marking by hand and How you shot this sheet. (Suggestion 79).

**Under the hood**

- The iPhone and iPad copy is compiled exactly as in the last build; a change made in error earlier today was undone before any build carried it.

From your reports and targets in this build: 1 change suggested in a Discord post and 2 error reports sent from GroupLab.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.264)

---

## 1.0.0-nightly.263

**2026-12-10**, commit `053505d`. Nightly.

**What you will notice**

- On the computer, the guided demo's Print a sheet step now scrolls Open to print into view and outlines it, the step's number grows with the text size so it is never cut, and in a small window the card narrows to sit beside what it describes.
- On phones and tablets, the guided demo's card now fits small screens and stays clear of what it describes, outlining only the part in view, and it finds its place again when the screen changes size, as when a foldable is opened or closed.
- Several of the guided demo's steps now say more plainly what is on the screen, and the computer's printing step names Open to print.

**Under the hood**

- The weekly check of the guided demo now pictures every step on the Android emulator at all six of its sizes.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.263)

---

## 1.0.0-nightly.262

**2026-12-10**, commit `1290320`. Nightly.

**What you will notice**

- During the guided demo on a phone or tablet, the amber outline no longer lands on the caliber question's words: the demo steps aside while the question is open, comes back if you cancel it, and ends if you go on to read your own picture.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.262)

---

## 1.0.0-nightly.261

**2026-12-10**, commit `0d30286`. Nightly.

**What you will notice**

- On the phone, the plot of your group on the result can now be pinched back out once you have zoomed into it, instead of only moving; a double tap still fits it again (found from an error report sent from GroupLab).

From your reports and targets in this build: 1 fix from 1 error report.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.261)

---

## 1.0.0-nightly.260

**2026-12-10**, commit `930d8f9`. Nightly.

**What you will notice**

- On the computer, a hole can be clicked and dragged again after Tap the bulls you fired at was left on for an earlier sheet: that tapping, and a bull chosen to give holes to, now end when you open or switch to another target. (Error report 77) (found from a Discord post).
- On the computer, a sheet's codes are now read one reading at a time, so pressing Detect again while a sheet is still being read no longer makes the reading fail with no code read. (Error report 75) (found from a Discord post).
- In Session records on the computer, a pooled set's row now has Rename in its menu and on F2, as a session's row has, and its name leads the row there and on the phone. (Error report 76) (found from a Discord post).

From your reports and targets in this build: 3 fixes from 3 error reports.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.260)

---

## 1.0.0-nightly.259

**2026-12-08**, commit `2978119`. Nightly.

**What you will notice**

- On iPhone and iPad, GroupLab no longer closes the moment it opens, which Apple found in the previous build before it reached the App Store.

[Downloads for this build](https://github.com/oRAirwolf/grouplab/releases/tag/v1.0.0-nightly.259)

---

## 1.0.0-nightly.258

**2026-12-07**, commit `5130310`. Nightly.

**What you will notice**

- On the phone, a first tap into a box while the phone is busy no longer opens the Cut, Copy and Paste menu by mistake, and with that menu open, Next above the keyboard now works in one press.

**Under the hood**

- The start-up picture's two colors are now made so that any part of the program can use them, which kept its own checks from failing now and then on one computer.
- The test build's picture-taking run on the phone now also reaches Compare loads with two loads, Ballistics and the figures, so grouplab.org can show them.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.257

**2026-12-05**, commit `3441cb7`. Nightly.

**What you will notice**

- On the computer, a pooled set is now saved in Session records as soon as it shows, as on the phone, so its row is there before you accept it, and Accept and analyze, Save or closing its tab update that same row. (Suggestion on issue 46) (suggested in a Discord post and an error report sent from GroupLab).
- On a phone the result now shows the sheet with its holes and Fix holes first, with the figures under it, so you check what was found before you read the numbers. (Suggestion 69).

From your reports and targets in this build: 1 change suggested in a Discord post and an error report sent from GroupLab.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.256

**2026-12-05**, commit `5ee4cbc`. Nightly.

**What you will notice**

- Pool the chosen now draws sheets whose bulls are in the same places but have another shape, such as a C bull and an E bull sheet of the 3x3 2 MOA layout, as the first sheet ticked, and says so. (Suggestion 68) (suggested in a Discord post).
- On the phone, Settings, Updates and about now has Copy under the version, and Help and problems has Copy under the reference a sent report gives, since neither could be selected. (Error report 70) (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report, 1 change suggested in a Discord post.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.255

**2026-12-05**, commit `4fd1bd5`. Nightly.

**What you will notice**

- Pool the chosen now keeps the target's picture and rings when the sheets pooled print the same bulls, such as two copies of the same sheet, instead of opening them as marked by hand with no bull drawn. (Error report 68) (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.254

**2026-12-03**, commit `1a7f791`. Nightly.

**What you will notice**

- Compare loads now letters the loads in the order you ticked them, on the screen and the exported page, so a load ladder ticked in charge order reads that way, on the computer and the phone. (Suggestion 67) (suggested in a Discord post).

From your reports and targets in this build: 1 change suggested in a Discord post.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.253

**2026-12-03**, commit `688cd42`. Nightly.

**What you will notice**

- On a flatbed scan with dark paper behind the target, holes in bulls printed as a gray made of dots are found again instead of being taken for the dots. (Error report 65) (found from 2 Discord posts).
- Pool the chosen now pools two printed copies of the same sheet of a set as separate sheets, such as two sheet 3s relabeled for another load, instead of showing only one. (Error report 66).

From your reports and targets in this build: 1 fix from 2 error reports.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.252

**2026-11-30**, commit `169c5e2`. Nightly.

**What you will notice**

- On the phone, Cancel on marking by hand from the choices for a picture GroupLab could not read now brings those choices back instead of running into an error. (Report 64) (found from an automatic error report).
- The volunteer pack now says to lay a sheet of dark paper behind the target when you scan it, so the holes show against it.

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.251

**2026-11-28**, commit `3f2234d`. Nightly.

**What you will notice**

- Compare loads now draws where each load's center sits from your aim, with the range it could really be, beside a table of the centers and how far apart they are, on the computer, the phone and the exported page; the long sentences are cut to one line and each load is lettered A, B, C. (Suggestion 63).
- On the phone, Which target is this? now says when the picture still has no scale, after adding a store-bought target or leaving marking by hand, and that Mark it by hand gives it one, such as the target's printed size typed in.
- Marking by hand now asks for the scale at the top of the right column on the computer, with a length you know, the sheet's printed size or the paper's edges found for you; on the phone, Which target is this? fills the screen, Back comes back to it, and its first choice shows its title.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.250

**2026-11-27**, commit `df1c590`. Nightly.

**What you will notice**

- On a flatbed scan of a sheet shot over a white paper backer, GroupLab now finds the holes from the torn paper around them when you have entered the caliber, where before most large holes there were missed. (Error report 60) (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.249

**2026-11-27**, commit `ab13fd1`. Nightly.

**What you will notice**

- Compare loads now says how far each load's group sits from your aim and how far apart two loads' groups are, each with its range, and its exported page draws the range charts and lists the shots needed as a table. (Suggestion 62).

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.248

**2026-11-26**, commit `1fab547`. Nightly.

**What you will notice**

- On the Mac, the menu bar now says GroupLab, and the Mac App Store copy no longer closes the moment it opens, the crash Apple turned its first version down for.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.247

**2026-11-25**, commit `4e9031d`. Nightly.

**What you will notice**

- On iPhone and iPad, GroupLab is now built with the faster compiler Android got on 24 November, which there halved the time to read a scan with the same results; the iPhone's own figures come from the next device test.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.246

**2026-11-25**, commit `54bea04`. Nightly.

**What you will notice**

- Pool the chosen in Session records now pools any sheets you tick, such as a loose sheet with the sheets of a set or sheets of different designs, each shot measured about its own bull; sheets shot at different distances or with different calibers are still kept apart. (Error report 57) (suggested in a Discord post).
- On the phone, Compare loads under Sessions now has Pool the chosen, which pools the sessions you tick into one group the same way as on the computer. (Error report 57).
- On the phone, a session name typed on a sheet's page under Targets now prints in the square at the bottom right of its load block, as it does from the computer.
- On the phone, the result of a saved session now has Delete this session, which asks first and names any pooled set that uses the sheet; that pooled set keeps its other sheets.
- On Android, reading a photo or a scan now takes about half as long in GroupLab's tests, and finding the holes about a third as long, with the same results as before.

**Under the hood**

- The phone's log now says how long each step of finding the holes took, with a check that shows a reading's result did not change.

From your reports and targets in this build: 1 change suggested in a Discord post.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.245

**2026-11-24**, commit `5227e46`. Nightly.

**What you will notice**

- Compare loads can now be exported as a PDF or as a picture of the same page, on the computer and the phone: each load's group, its figures and their ranges, what the difference means and the tests, with GroupLab and grouplab.org small at the foot, ready to post. (Suggestion 61).

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.244

**2026-11-24**, commit `b734fb4`. Nightly.

**What you will notice**

- On a flatbed scan of a sheet whose bulls printed as a gray made of dots, as a black and white laser printer prints a blue or red bull, finding the holes no longer takes the dots and the rainbow bands of a color scan for holes. (Error report 60) (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.243

**2026-11-23**, commit `2b49884`. Nightly.

**What you will notice**

- On iPhone and iPad, the bar with Next above the keyboard no longer disappears while you are still typing in a box, and if it ever does go, it comes back by itself while the keyboard is up.

**Under the hood**

- The Mac App Store copy now shows its build in its version number, 1.0 followed by the build, as on iPhone and iPad.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.242

**2026-11-23**, commit `a07ad52`. Nightly.

**What you will notice**

- Each sheet of a set now prints its place in the set in large figures, such as 2 of 3, in the square at the bottom right of its load block, and on the computer a session name typed on Targets before printing prints above it whenever that square carries words (suggested in 2 Discord posts).
- On the computer, a loose sheet with the same bulls as the set's sheets can now stand in for a spoiled sheet when you pool a set: it counts as the sheet missing from those ticked, and GroupLab asks which one where several are missing. (Error report 57, entry 512).

From your reports and targets in this build: 1 change suggested in 2 Discord posts.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.241

**2026-11-23**, commit `0d77956`. Nightly.

**What you will notice**

- A session can now be given a name of its own: Rename on its row in Session records (or F2), or the Name this session box at the top of the analysis screen, and on the phone the result page or Rename a session under Sessions; the name shows first, with the target after it.
- When Pool the chosen cannot pool the sessions you ticked, it now says why in amber, naming each target design and how many sheets of it, and the status bar says it too, instead of a small gray line that was easy to miss. (Error report 57) (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.240

**2026-11-23**, commit `dff1aa5`. Nightly.

**What you will notice**

- On the phone, a picture you have zoomed into now pinches further in or back out as often as you like, on the result and on Fix holes, and each hole's circle grows with the picture to your bullet's size. (Error report 53, entry 510) (found from 2 Discord posts).
- When you print a sheet with its load block filled in, the square at its bottom right now prints the sheet's code and your serial in words whenever it cannot hold its code, the preview shows exactly what will print, and a line says the code needs a serial of four letters or digits. (Error report 55, entry 510).

From your reports and targets in this build: 1 fix from 2 error reports.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.239

**2026-11-21**, commit `0d16cb7`. Nightly.

**What you will notice**

- On the iPhone and iPad, the start screen is now an empty outline of GroupLab's home screen in your phone's light or dark appearance, so GroupLab seems to open straight onto it.

**Under the hood**

- The iPhone's new start screen now draws its rounded shapes in a way Apple's build tools accept.
- The phone's screenshots for grouplab.org now include the result's picture zoomed in with each hole's number beside it.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.238

**2026-11-21**, commit `020b7c7`. Nightly.

**What you will notice**

- While GroupLab starts on the computer, a small window now shows the version, the step it is on and a group of shots that fills in as each step finishes, and on phones the start screen now has GroupLab's dark background.
- In Session records on the computer, the date column now shows the time in full and the mean radius shows its whole interval, where on a Mac both were cut off (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.237

**2026-11-21**, commit `a9fc669`. Nightly.

**What you will notice**

- On the phone, the result's picture now pinches in and out, and once you zoom in each hole's number appears beside it, placed clear of the other numbers and holes.
- A printer checked on two of your synced devices now shows both checks side by side so you choose which numbers to use, or keep both under two names, and a printer you delete on one device stays deleted on the others.
- On the 2 MOA sheet, a printed center dot that photographs darker than the rest of the print is no longer counted as a shot, so the real holes beside it are no longer flagged as several shots each (found from an error report sent from GroupLab and a Discord post).

From your reports and targets in this build: 1 fix from 2 error reports.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.236

**2026-11-20**, commit `5620fb5`. Nightly.

**What you will notice**

- A click on a hole through dark print, such as a hole in a black bull scanned with the lid closed, now lands on the hole instead of staying where you clicked.
- The question mark beside an unsure line to its bull no longer covers that hole's number; it now goes where it lies on no number, tag or hole.
- GroupLab for iPhone and iPad now also installs on iOS 18 to 25, without support: below iOS 26 it first shows a warning you accept once for that version.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.235

**2026-11-20**, commit `afd202c`. Nightly.

**What you will notice**

- When a pooled set is changed on two of your synced devices, GroupLab now shows both versions side by side, with each sheet marked as in both, only in one, or not on this device yet, and says how many differences there are.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.234

**2026-11-19**, commit `91278db`. Nightly.

**What you will notice**

- On iPhone and iPad, GroupLab no longer reports that it closed without shutting down when the system simply ended it in the background; a close while you are using it is still reported. (Report 6) (found from an automatic error report).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.233

**2026-11-18**, commit `829c7ff`. Nightly.

**Under the hood**

- A Mac App Store copy of GroupLab is now built after each nightly and checked inside Apple's sandbox; it is not offered anywhere yet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.232

**2026-11-18**, commit `43aff07`. Nightly.

**What you will notice**

- You can now turn off Snap to holes on the marking screen, or hold Alt as you click, to put a hole exactly where you click, which helps with touching holes and holes in dark print (suggested in a Discord post).
- When marking by hand on a target GroupLab did not print, a click the snap cannot match to a hole now stays where you clicked instead of moving onto dark print, and a click on one of two touching holes stays on that hole.
- When a pooled set is changed on two of your synced devices, Sessions now says so and lets you keep either version or both, instead of leaving the choice out of sight.

From your reports and targets in this build: 1 change suggested in a Discord post.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.231

**2026-11-17**, commit `92a9694`. Nightly.

**What you will notice**

- Find holes now finds holes that show as rings, as a flatbed scan with the lid closed makes them, and places each on its center; two holes touching come up as two marks for you to check. (Error report 50) (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.230

**2026-11-17**, commit `32e4f97`. Nightly.

**What you will notice**

- Marking by hand on a store-bought target, a click on a hole that touches the dark print now lands on that hole, and the dashed preview shows it there, instead of being pulled onto the edge of the print. (Error report 50) (found from a Discord post).

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.229

**2026-11-16**, commit `d223aec`. Nightly.

**What you will notice**

- A pooled set of sheets is now saved in Session records as a record of its own, on the computer and the phone: it opens again from there, follows any hole you fix on its sheets, can be compared beside other groups, and can be shared as one file that opens whole on another GroupLab; asked for in two reports on the GroupLab Discord.

From your reports and targets in this build: 1 change suggested in 2 Discord posts.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.228

**2026-11-16**, commit `35bfa89`. Nightly.

**What you will notice**

- Check your printer has a fifth way, Numbers from another GroupLab: type in the two numbers another computer or phone shows under that printer in Printers and paper, which now shows both, so a phone without a scanner can use a computer's scan; a tester suggested it on the GroupLab Discord.

From your reports and targets in this build: 1 change suggested in a Discord post.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.227

**2026-11-16**, commit `2ae9462`. Nightly.

**What you will notice**

- Sharing a pooled set of sheets now explains that each sheet's session file is what to share, and Export saves the pooled shots as a CSV instead of a file that opened with the shots off the edge of the screen. (Error report 47) (found from a Discord post).
- A pooled set of sheets is no longer saved as a broken session when you press Accept and analyze on it; it now says it is not kept on its own, since each sheet keeps its own record, and the phone's pooled group does the same. (Error report 46) (found from a Discord post).

From your reports and targets in this build: 2 fixes from 2 error reports.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 1.0.0-nightly.226

**2026-11-15**, commit `05abdd8`. Nightly.

**What you will notice**

- GroupLab is now version 1.0: it is ready to use and still in active development, and suggestions and error reports are always welcome through Settings, Help and problems, Report a problem.
- Settings, the update messages and the release notes now name each build the way a person reads it, such as GroupLab 1.0, build 226, with the exact version still shown for reports.
- The iPhone and iPad build now carries Apple's privacy manifest, which the App Store asks for, declaring the same data as its privacy answers.

**Under the hood**

- Testers who join GroupLab's closed test on Google Play now get each nightly build too, with that build's own notes.
- Several changes that nobody using the application will notice: the project's own records, pictures for the stores, and a safer nightly backup.

These notes were written afterwards, from this build's own commits, because the build was first published with a short note saying they could not be written in time.

[Every change in this build](https://github.com/oRAirwolf/grouplab/compare/v0.2.0-nightly.225...05abdd8066c8f416b3cf34493a5af7e34b240b47), from commit `05abdd8`.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.225

**2026-11-08**, commit `54c6871`. Nightly.

**What you will notice**

- Correction: the Rifles and loads row in the phone's Settings in nightly 224 was a change a person suggested in a report, not a fix; its notes named the report twice and counted it as a fix.
- Working out your chance of a hit on Ballistics, with its curve against distance, now takes a little over half the time, with every figure the same.
- Find holes on a target GroupLab did not print now finishes in about a third of the time, proposing exactly the same holes.
- The contact box in Report a problem no longer promises a reply; it says an email address you type is kept only in a saved report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.224

**2026-11-07**, commit `9b9df1d`. Nightly.

**What you will notice**

- A flatbed scan with no scale now offers its own stated resolution as the scale, on the computer and the phone, with the number shown; it is used only if you choose it, and the scale then says it came from the scan.
- Settings on the phone now has a Rifles and loads row that opens them in Ballistics, where they are kept, and Back returns you to Settings; a person suggested it in an error report sent from GroupLab (found from an error report sent from GroupLab).
- A length measured from the corner of a picture is no longer described as coming from the scan's own resolution.
- Opening a picture of a store-bought target GroupLab recognizes no longer marks Show work in red as if a stage had failed; the target has no GroupLab codes to read, and that is no longer counted as a failure.
- Finding the bulls on a sheet is about three times faster, so a 600 dpi scan is read about a tenth of a second sooner and a phone photograph a little sooner, with every result the same.
- The Windows download is about 12 MB smaller: a video reader that came with the image library, and that GroupLab never used, is no longer included.

From your reports and targets in this build: 1 fix from 1 error report.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.223

**2026-11-07**, commit `c5db920`. Nightly.

**What you will notice**

- On a phone or tablet turned on its side, or a folding phone opened, mid-result, the result now puts the sheet and the numbers side by side as it should, and Fix holes keeps the crosshair on the same spot of the target.
- Giving a rifle, barrel or load a new name now renames it instead of keeping a second one beside it, on the computer and the phone, and a name already in use is refused. (Error report 42) (found from an error report sent from GroupLab).
- Correction: nightly 222's fixes for deleting rifles, barrels and loads and for a session replaced by a new sheet on the same picture came from three error reports people sent from GroupLab; its notes did not say so.
- On the phone, the question of which bulls you fired at now shows its answers, and closing it no longer raises an error and leaves you stuck on the question. (Error report 43) (found from an automatic error report).

**Under the hood**

- The iPhone and iPad app's built-in self-check now works with Apple's newest tools.

From your reports and targets in this build: 2 fixes from 2 error reports.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.222

**2026-10-26**, commit `c3bd808`. Nightly.

**What you will notice**

- Rifles, barrels and loads can now be deleted, in Equipment on the computer and in Ballistics on the phone; it asks first, and sessions saved with them keep the name. (Error report 38).
- On the phone, a new sync folder names this phone by its maker and model instead of GroupLab's version line; Find a setting finds more settings by everyday words such as Dropbox or bigger; and at the larger text sizes the marking screen's field names wrap instead of running past their box.
- A new sheet marked on the same picture as an earlier one is now saved as a session of its own instead of replacing the earlier session; any lost this way can be put back from a daily copy in Settings. (Error reports 39 and 40).

**Under the hood**

- On the phone, a sync still running when you stop syncing no longer records itself as the last sync afterwards.
- Nothing changes for a person using GroupLab; the project can now make its own screen recordings for its videos.
- Reading a target finds its holes about a fifth sooner on a large scan and on photographs, with every result exactly as before.
- The phone's screen walk now pictures the Sync between devices page, using a sample folder in the app's own storage, for the website.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.221

**2026-10-24**, commit `70a3b0d`. Nightly.

**What you will notice**

- A damaged session file, marking or GroupLab data file is now refused with a plain reason instead of failing, a data file is imported whole or not at all, and a sync file a cloud service left damaged now waits until it arrives whole.
- On Android, the back gesture now returns to the screen before on a result, the picture's check, How did you shoot this sheet, Add a store-bought target and the printer check, where it could close GroupLab or skip a page.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.220

**2026-10-23**, commit `497d9ee`. Nightly.

**What you will notice**

- In Settings, Sync and your data, each other device in the sync folder now has Forget this device, for one that will not sync again: tidying stops waiting for it and nothing in the folder is deleted.
- Choosing a different, empty sync folder now writes all your records there, where before only changes made afterwards reached it.
- Correction: on the phone, a GroupLab data file opened from another app works as it did in nightly 217 and shows what importing it would add on Settings, Sync and your data; nightly 218's notes wrongly listed two fixes for it.
- On the phone, holes found on a target with no bulls no longer carry numbers, as on the computer, because a number beside a hole reads as the order the shots were fired.
- The computer downloads now come precompiled, so the first photograph after GroupLab starts is read about a quarter sooner; the downloads are about an eighth larger.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.219

**2026-10-23**, commit `6feb3f9`. Nightly.

**What you will notice**

- On Android, the back gesture on Settings, Sync and your data now goes back to Settings. Before, it made a copy of your records instead.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.218

**2026-10-22**, commit `4882f86`. Nightly.

**What you will notice**

- Settings now says what a new target starts with, how the phone's camera starts and whether it makes a sound, and whether the analysis opens with every figure, and on the computer you can choose a larger text size; Reduce motion turns every flash into a still tint.
- On the phone, opening a GroupLab data file from another app shows what importing it would add straight away again.
- On the phone, a GroupLab data file opened from another app shows what importing it would add on Settings, Sync and your data, as before.
- Settings is now a side menu of eight categories with a search box and one page at a time, and GroupLab keeps a daily copy of your records that you can restore from Settings.

**Under the hood**

- Opening a window no longer rebuilds GroupLab's styles when the text size is already the one chosen in Settings.
- The guide, the tour and the Features page now describe Settings as its eight pages, with the daily copies of your records and the shooting defaults.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.217

**2026-10-22**, commit `294ffe0`. Nightly.

**What you will notice**

- GroupLab now tidies old change files out of your sync folder once every device has read them, keeps them 14 days in the folder's trash, and says in Sync between devices what it tidied and freed.
- A phone photograph is now opened and read a little sooner on the computer and the phone, with exactly the same result as before.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.216

**2026-10-21**, commit `4234a59`. Nightly.

**What you will notice**

- The scale badge on the analysis now sits at the top of the figures with a line saying how the scale was found, such as from the printed markers on all 3 sheets against your printer check, and the sheet's name at the top has its full room.
- Which target is this? is now a short bar along the bottom of the picture, with the bullseye moved up whole above it so it is never covered; on the phone it is a sheet under the picture.
- The guided demo's card now sits beside the part it describes, with a small pointer toward it, instead of covering the words it is about.
- The first run now asks one question at a time, with Back, Skip for now and Next, so each question and its buttons fit on a small screen, and a skipped question is asked again next time.
- On the marking picture each bull's number now sits outside its ring and each hole's number in a tag that covers no other number or hole, several holes on one bull fanned out in a column, and the shot you select is an open magenta ring that leaves the hole in sight, on the computer and in Fix holes on the phone.
- On the phone, Scale markers on Targets now reads as plain text, with a button beside each marker's name that explains it, and at the largest text sizes Made for your optic puts one field to a row with its label above it.
- On Compare loads, two loads now keep their group pictures at their size and the rest of the card says What the difference means: both loads' main figures side by side, whether these shots can tell them apart, and how many shots would.
- On the analysis, the shots list's headings now name their unit, such as across, in, and the plot's key sits in a compact box under the plot instead of over it, in two columns where it fits; on the phone the key sits under its plot too.

**Under the hood**

- On the phone's tour, the step's number no longer sits on the card's words when the card has to cover part of the screen it describes.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.215

**2026-10-21**, commit `29eee02`. Nightly.

**What you will notice**

- Sync between devices: your sessions, rifles, loads and sheets can now stay the same on your computer and your phones through a folder your own cloud app already keeps in step, with no account; set it up in Settings.
- In Conditions on the day, the link to the rifle's page wraps onto its own line instead of running off the side of a wide window.
- Across the computer and the phone, nothing is cut off at small window sizes or the largest text any more: table headings, long choices and labels wrap, trimmed names show in full when you point at them, and the hint inside an empty box is easy to read.
- A save, a print or a file that will not open now says so in the middle of the window, as other failures do, instead of in a small line, on the computer and the phone.
- Speeds read in feet a second everywhere, and the phone names distances and lengths as the computer does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.214

**2026-10-21**, commit `fd6fe5a`. Nightly.

**What you will notice**

- Screen readers on the phone no longer stop on empty lines of text, and the website link on Capture says what it opens.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.213

**2026-10-21**, commit `a6473d1`. Nightly.

**What you will notice**

- With the screen reader on Android, the outline now sits on the control being read rather than above it, and the More buttons and the bulls to tap are a full finger's size.
- Screen readers now read a button that holds words and a picture by its words, where they read a code name before, on the computer and the phones, and the phone's benchmark button is as easy to tap as the others.

**Under the hood**

- GroupLab can now keep several devices in step through a folder your own cloud app already syncs; nothing switches it on yet, and the first start of this build copies your records aside before updating how they are stored.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.212

**2026-10-20**, commit `375eb0f`. Nightly.

**What you will notice**

- Several copies of one page dropped or chosen together are now asked about once: pool them as one group, or keep a tab each.
- The window for importing shot coordinates now names each of its choices for a screen reader, and Fudd buster can be read down from the keyboard.
- The shot you select now stands out further in the dark themes: its magenta is purer, and further from every other color on the plot.
- Reading a 600 dpi scan is faster again: finding the holes takes about a fifth less time, and finds exactly the same holes.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.211

**2026-10-20**, commit `c37d2d3`. Nightly.

**What you will notice**

- Top Gun now sets your own groups beside Bryan Litz's trend, as the average five-shot group your shots imply with its range, and says when yours is clearly wider or tighter.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.210

**2026-10-20**, commit `f162e39`. Nightly.

**Under the hood**

- The Windows download's sample sheet now carries only its own consent record, so a change to the website's consents no longer makes a new build.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.209

**2026-10-19**, commit `34d259e`. Nightly.

**Under the hood**

- The development build's scripted test on the iPhone simulator no longer gives up on a button the simulator has not yet finished drawing after its first keyboard.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.208

**2026-10-19**, commit `3d934df`. Nightly.

**Under the hood**

- The development build's scripted test now records, when a tap cannot reach its button, everything that decides whether it could, to find a rare miss on the iPhone simulator.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.207

**2026-10-19**, commit `1bf4da2`. Nightly.

**What you will notice**

- Opening a rifle, barrel or load on the Equipment screen now starts at the top of its page, instead of where the last one you scrolled was left.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.206

**2026-10-19**, commit `37b93f3`. Nightly.

**What you will notice**

- Make a report now sends from GroupLab: write what happened and press Send, and the report goes to the project with its error and logs, with email or an issue on the project's page only when sending cannot be done.
- The rifle's page has a Scope and mount part: how much rail cant still zeroes and how far your elevation reaches, a sight scale factor from a tracking test that corrects every click, and Bryan Litz's Top Gun group for each load.
- A third Ballistics view, Point blank, shows how far you can hold dead on and still land your chosen share of shots in an animal's vital zone or a target, how to set the zero in clicks, and prints a card for the rifle.
- On a small phone, the heading that opens the tracking test on the rifle's page now wraps onto a second line instead of being cut off.
- Next unsure hole, and saving while a rebuilt panel had the focus, no longer raise an error on the computer, and tapping the result sheet on the phone away from every hole no longer does either (found from 5 automatic error reports).

**Under the hood**

- A target GroupLab sends now says whether it went by itself or because you pressed Send, one word and nothing personal, so the notes can say where the targets behind a detection change came from.
- The development build's scripted test now notes any moment the screen stops answering, to find a rare stall on the iPhone simulator.

From your reports and targets in this build: 1 fix from 5 error reports.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.205

**2026-10-19**, commit `d1093d2`. Nightly.

This build has no change to the application; it behaves exactly as nightly 204 does. Only the consent record beside the Windows download's sample sheet is longer.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.204

**2026-10-19**, commit `c9389b3`. Nightly.

**What you will notice**

- A phone now updates to the newest nightly that has an Android file, even when a newer nightly's Android download is late or missing, and says plainly when it already has the newest.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.203

**2026-10-19**, commit `d1c07ea`. Nightly.

**Under the hood**

- The development build's scripted test logs the pop-ups and gestures it sees, to find the last cause of a lost tap on the iPhone simulator.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.202

**2026-10-19**, commit `ff9f61c`. Nightly.

**What you will notice**

- On the phone, tapping into a box while the keyboard first comes up can no longer be taken for a long press, which could still open its Cut, Copy and Paste menu and take your next tap.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.201

**2026-10-18**, commit `7cfa9eb`. Nightly.

**What you will notice**

- On the phone, tapping into a box while the keyboard first comes up no longer opens its Cut, Copy and Paste menu by mistake, which then took your next tap.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.200

**2026-10-18**, commit `ad0d43e`. Nightly.

**What you will notice**

- On the computer's marking screen the arrow keys now nudge the selected hole one pixel of the picture, ten with Shift held, with one Undo for a run of presses, and move the view when no hole is selected.
- On Android, iPhone and iPad, Walk me through a demo now takes you round the phone's own screens on a sample sheet GroupLab makes itself, offered once after the first questions and any time from Settings, and nothing it makes is kept unless you choose.
- Screen readers now name every control GroupLab's screens tab to on the computer, among them the column grips, the caliber box and the picture, and on the phone they read each screen before the bar along the bottom.
- Finding the holes in a photograph is about a sixth quicker, and up to a third on a sheet with large marks, with every result unchanged.

**Under the hood**

- The development build's scripted test logs every press it receives, to find out where a rare lost tap goes on the iPhone simulator.
- The development build's tap test on the iPhone simulator now records why a tap could not reach its button, to find a rare lost first tap on the keyboard's Next.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.199

**2026-10-18**, commit `04e1af4`. Nightly.

**What you will notice**

- On the computer the arrow keys now work: in the shot table Up and Down choose the shot before and after and Left and Right go to the same bull on the next sheet of a set, and elsewhere they move between buttons in a row, as Quack asked.
- Choosing a shot in the shot table with Space no longer sends the next Tab back to the top of the window: the focus stays on the row you chose, thanks to Quack's report.
- The caliber line under Load no longer turns into a garbled figure such as .568.96 cm after its size was switched to centimeters, which Quack spotted; it always shows inches and millimeters.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.198

**2026-10-17**, commit `15815b9`. Nightly.

**What you will notice**

- New users can choose Walk me through a demo, on first launch or from Settings, for a guided tour on a sample target GroupLab makes for it; nothing it makes is kept unless you ask.
- The guided demo's printing step now works on macOS and Linux, pointing at Open to print and choosing the sheet first.
- A screen reader now names each button down the left side of the window, such as Targets and Session records.

**Under the hood**

- GroupLab can now work out the figures for the website's new statistics guide and set its PDFs on A4 as well as Letter, with tables; nothing in the application changes.
- The user guide's downloadable PDF now carries the guide's new pictures, with numbered outlines on the buttons the text talks about, and phone pictures at a phone's size.
- The PDF writer can now give a document bookmarks for its sections; only the guides use it, and every sheet and report is written exactly as before.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.197

**2026-10-17**, commit `a50420c`. Nightly.

**What you will notice**

- On a pooled set, the small sheet at the top left of the analysis now shows every sheet's shots, each in its sheet's color, and a click on a bull picks only the shots fired at that bull. (Issue 35, thanks to Quack).

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.196

**2026-10-16**, commit `0206b66`. Nightly.

**What you will notice**

- A second picture shared or opened into GroupLab after a result now asks for its caliber where you can see it, instead of quietly doing nothing.

**Under the hood**

- The built-in check for iPhone and iPad finds your exported data file where GroupLab saves it, so it tests the export again.
- A 600 dpi scan's holes are found about a tenth sooner, with exactly the same result as before.
- The built-in check for iPhone and iPad answers the caliber question on every target, as you do, so it tests reading a picture again.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.195

**2026-10-15**, commit `92799db`. Nightly.

**What you will notice**

- With many targets open, the tab strip's scrollbar now sits in its own row below the tabs, so it no longer covers their names and close buttons.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.194

**2026-10-15**, commit `95f3e10`. Nightly.

**What you will notice**

- The shot you select is now ringed in magenta, a color nothing else in GroupLab uses, so it stands out on a single sheet as well as in a pooled set.

**Under the hood**

- Nothing in the application changes; this records that pictures posted in the GroupLab Discord's bug-reports forum may go on their private bug reports.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.193

**2026-10-15**, commit `7aaa4ce`. Nightly.

**What you will notice**

- The shot you select now stands out with a larger ring and a crosshair over everything else, on the picture, the plot and the small sheet, and its row in the table has an amber bar and bold numbers, even in a pooled set with many shots and in the dark theme.
- Connecting to a label printer now starts each way of connecting at once, so a busy device no longer counts its own delay against the printer and gives up on one that would have answered.
- The Shots list ends with the group's center, the figure the zero correction uses, and a shot you mark as a sighter is now left out of the zero correction and the plot as it already was from the group's figures.
- The zero correction now says leave it, and why, for an axis too close to the aim to tell from the scatter instead of leaving it out without a word, and Settings can give both clicks always instead.
- Scans or photos of one set dropped onto GroupLab together now open in one tab, pooled, with no button to press, as Quack and Jylee asked, and Check one sheet opens any sheet alone to fix it. A picture dropped onto a tab that already holds a target now opens beside it instead of replacing it.
- On the phone you can choose several photos at once, and the sheets of one set chosen together open as the set's checklist with the pooled group showing.

**Under the hood**

- A change made earlier today to how GroupLab applies its look after a change of text size is taken back, as the fault it answered was in the checks rather than the application.
- The ballistic solver's warm-up when GroupLab starts is now checked to run in the background by where it runs, not by how long it took on a busy computer.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.192

**2026-10-14**, commit `80f49fd`. Nightly.

**What you will notice**

- A click on a hole or a bull on the picture now brings its place in the side panel fully into view and flashes it twice, the line under the picture says what the click did, and on the phone a bull chosen in Bull by bull brings the picture into view the same way; thank you to Jylee for the idea.

**Under the hood**

- Nothing you can see changes: a description inside the part that reads a sheet's codes is put right, so the Android build completes again.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.191

**2026-10-14**, commit `3b03ab6`. Nightly.

**What you will notice**

- You can now enter the day's temperature, altitude, humidity and shot angle under Velocity and the vertical, on the computer and the phone, and GroupLab uses them to work out how much of your vertical came from velocity.
- Pool the chosen now opens your pooled set on the analysis screen in its own tab, each sheet's shots in their own shade; dropping several scans opens each in its own tab, and accepting the same picture again updates its record instead of adding another; thank you to Quack for asking.
- On the iPhone, GroupLab's text now grows and shrinks with your own text size setting (Larger Text), as it does on Android, and follows a change while GroupLab is open.
- Accepting a sheet a second time no longer loses the chronograph readings you had added to it.
- On a flatbed scan, GroupLab now finds the holes that show the scanner's white lid through them, centers them, snaps a hand-placed hole to its middle, and lets you drag a hole again after clicking a bull; thank you to Quack for the report.
- On a crinkled sheet, GroupLab no longer marks a hole where the edge of a printed bull moved with the crease.

**Under the hood**

- Changing the text size while GroupLab is open no longer risks an error on macOS and Linux.
- Reading a sheet's codes from a photograph takes a little less time.
- The website's Send a target page now sends a whole set of up to 30 photos in one go, with a progress bar and plain errors.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.190

**2026-10-12**, commit `4303b73`. Nightly.

**What you will notice**

- The command line's render can now draw a sheet's bulls in red or blue, as Print does in the application.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.189

**2026-10-12**, commit `a710771`. Nightly.

**What you will notice**

- GroupLab reads the square codes on a sheet one at a time again, because reading them all at once could make it close suddenly while reading a picture, on Linux and possibly on Android.
- A 600 dpi scan now opens sooner, in about four fifths of the time, and the first ballistics tables after starting GroupLab no longer take longer than the rest; every result is the same.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.188

**2026-10-12**, commit `c4f8502`. Nightly.

**What you will notice**

- At Android's largest text sizes, the phone's bottom bar now shows its icons alone, larger, instead of squeezing the names; your phone still reads each one out by name.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.187

**2026-10-12**, commit `3a64762`. Nightly.

**What you will notice**

- Text on Android now grows and shrinks with the phone's own text size setting; at the largest sizes a long button label wraps and a figure's unit can sit under its number.

**Under the hood**

- The setting that makes the phone's text follow Android's text size no longer keeps unused screens in memory.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.186

**2026-10-11**, commit `074866f`. Nightly.

**Under the hood**

- A photographed sheet's codes are read at the same time again rather than one after another, so a phone picture is read a little sooner.
- The setup's paper and backing section can be pictured on grouplab.org as it looks when opened.
- Finding the holes on a sheet takes less time, with exactly the same holes found.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.185

**2026-10-11**, commit `3ecf22a`. Nightly.

**What you will notice**

- With no chronograph readings, the analysis now lets you import a file, drop one on it, or type the speeds right there, and matches them to your shots.
- Every hole now has a line to the bull it was given, and lines worth a second look are dashed in orange with a question mark; tap a bull, then tap holes to give them to it or take them away.
- Switching from a thermal printer back to your sheet printer no longer leaves a red warning about the page being cut off. Thanks to Quack on the Discord for the report.
- A barrel's length and twist, a rifle's cartridge and scope, and a load's powder, charge and primer are now kept when you close GroupLab; before, they were lost.
- Paper and backing now sit in a closed "For the hole size studies" section at the bottom of the setup, and are remembered for your next sheet unless you turn that off; the phone can record them too.
- Barrels now sit under their rifle: each rifle lists its barrels with the one on now, the setup names rifle and barrel together, and your existing barrels are moved under their rifles after GroupLab keeps a copy of your data.
- Leaving a shot out no longer asks why, and the session's folder now opens from the ··· menu at the top right instead of the bottom bar.
- The Shots list is now short rows; open one to change its bull, say when it was fired, count it or leave it out, or delete it as not a hole, which can still be undone.
- The Groups section now asks how you shot the sheet in plain words, lets you tap bulls that took two or that you did not fire at, sets loads by row or column, and reads back what GroupLab will make of it.

**Under the hood**

- The banner for a chosen bull names a numbered bull as "bull 7", and the screens for this release's changes are now drawn for grouplab.org from the application itself.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.184

**2026-10-10**, commit `df55224`. Nightly.

**What you will notice**

- On the phone, adding a hole in Fix holes now shows the bulls to choose from when it asks which bull the hole was fired at, and answering no longer leaves the page blank; before this, the hole you were adding was lost, though your earlier marking was kept.
- A photo of a GroupLab target that has lost its camera details, for example after passing through a messaging app, is now measured with its lens corrected, so its bulls read closer to where they are and clean holes at the far side are no longer ringed as possible doubles.
- On the phone, a photographed GroupLab target's result comes up about a tenth sooner after the picture is taken, measured by running the phone's own reading on a computer.

**Under the hood**

- Nothing changes beyond what the corrected note for entry 400 says; this puts back the earlier way of reading a sheet's codes while a test that stopped on one platform is looked into.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.183

**2026-10-09**, commit `36254cf`. Nightly.

**Under the hood**

- Nothing in the application changes; the project can now build its command line for an arm64 Linux server, to read sent targets there.
- Behind the scenes, every target sent from GroupLab with your corrections is now read again by each new build and compared with what you kept, moved, added and removed, so a build that reads real targets worse is caught; only numbers are kept.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.182

**2026-10-09**, commit `e79a0df`. Nightly.

**What you will notice**

- Reading a 600 dpi scan is faster: finding the holes now takes well under half the time it did, about 0.7 seconds instead of 1.8 on the test computer, and finds exactly the same holes.

**Under the hood**

- A seldom used way of reading a bent sheet, offered only by a test command, no longer stops partway on a photograph that holds more than one target.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.181

**2026-10-09**, commit `fdefb50`. Nightly.

**What you will notice**

- On the phone, closing the last open target from the Open targets sheet after going back to Capture no longer reports an error; the start of Capture shows as it should. (Error report 26).
- Pages printed straight to the Phomemo M834 from the phone or the computer are now drawn 0.7 percent longer along the paper, because two test prints showed the M834 feeds that much short, so a sheet should come out true to size both ways.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.180

**2026-10-08**, commit `592d2ce`. Nightly.

**What you will notice**

- On Windows, Targets can now print a sheet straight to a Phomemo M834 paired over Bluetooth, sending the same page the phone sends; it is built and not yet tried on a real M834 from a computer, and on macOS and Linux the choice says it is not available there yet.
- The second of two M220 scale labels printed from the phone could come out shifted to the left with its left codes cut off; GroupLab now lets each label finish before sending the next.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.179

**2026-10-08**, commit `0600f1f`. Nightly.

**What you will notice**

- On the phone, the Counted and Left out switch on the Shots page is now as tall as a fingertip, so it is easier to tap.
- A file claiming to be larger than 400 megapixels is refused before it is read, with its size and the limit in the message.
- Clicking an empty part of the marking screen with the hand tool no longer reports an error. (Error report 25).
- GroupLab's speed now has a measured starting point on the computer and the phone, so later changes can be held to it.
- The phone's screenshots and speed measurements on the Android emulator now reach every screen they picture.
- Opening a very large picture no longer stops the window answering while it loads, and GroupLab stops waiting after a minute and says why.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.178

**2026-10-08**, commit `e4d7f71`. Nightly.

**What you will notice**

- You can now have several targets open at once, each in its own tab across the top of the window, with its name, whether it is marking or analysis, and a dot that turns amber when it is not saved; Ctrl+Tab moves between them, and closing one with unsaved marks asks first.
- On the phone, several targets can now be open at once: tap the target's name at the top of its screen to see them with a small picture of each, switch to one or close one, and closing one with marks not saved asks first. (Concept A, several targets open at once).
- Naming one bull as holding two shots no longer moves the shots in the bulls below it on to the wrong bulls.
- The session report now gives the zero correction in the words the screen uses: the clicks and their size, the distance, and what rounding leaves, in one sentence.

**Under the hood**

- A scope set in NATO mil is now named in NATO mil where the zero correction says what a click is, instead of being called MOA. (Proof checklist, 2026-10-08).

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.177

**2026-10-07**, commit `4cbf3f0`. Nightly.

**What you will notice**

- On Android, Targets, Scale markers can now print two scale labels straight to the Phomemo M220 over Bluetooth, with no Phomemo app; it has not yet been tried on a real M220.
- A label printer such as the Phomemo M220 now has its own printer check label: scan it at 600 dpi and GroupLab measures the printer and remembers the label size with it.
- On the phone, Settings, About now has Send to GroupLab, which sends your logs with a note straight to the project; until the server is updated it may say only the logs went.
- When you import shots from several sheets at once, GroupLab now gives the group's size with each sheet measured from its own center, beside the size from one center and how far the sheets moved.
- The plain Android APK from the download page now keeps itself up to date as GroupLab Dev does; if yours is older than this build, install this one by hand once.
- Opening a photo with no GroupLab codes or markers in it, such as a store-bought target, now takes a few seconds instead of half a minute.
- Testers who installed GroupLab from Google Play now receive every nightly build there automatically, starting with nightly 176.

**Under the hood**

- A measurement checked whether a shot-up store-bought target could be recognized more readily; it could not be done without naming the wrong target, so recognition stays as it was and asks you instead.

**Known issues**

- Publishing this build stopped after its downloads were up, before the newest-build download moved to it, so GroupLab Dev's updates, the update check and Google Play still offer nightly 176 until the next build; download this one from the link below.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.176

**2026-10-07**, commit `a8d7079`. Nightly.

**What you will notice**

- The analysis drawing now runs under its key instead of stopping in a blank strip beside it, and Add readings takes you straight to the chronograph import, outlined, with what to do.
- A saved marking now names its photo by file name only, never your folders, and a marking and photo moved together to another folder reopen; if the photo is missing, GroupLab says so and asks for it.
- On Android the button for printing straight to the Phomemo M834 now says its true size is still being checked, rather than that it has never been tried.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.175

**2026-10-07**, commit `7aeeb5a`. Nightly.

**What you will notice**

- Shot coordinates from several CSV files can now be imported together as one group, and every exported row names its sheet, its session and the distance.
- Two marks closer than half a hole's width are now raised for you to check, and One shot turns them into a single shot at the middle of the two.
- On the phone, Scale markers now has the Label size loaded choice, so the scale labels you share match the roll in your printer instead of always being 70 by 80 mm.
- Printing straight to the Phomemo M834 from Android now feeds the sheet 15.5 mm further on a roll, so all of it clears the tear bar; choose a roll or fanfold sheets once under the print button.
- An answered review question can now be asked again: on the computer click it in the review queue, on the phone show the answered marks, then press Ask again or pick another answer.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.174

**2026-10-06**, commit `ce1a7de`. Nightly.

**What you will notice**

- Printing straight to the Phomemo M834 from Android now prints the whole page: GroupLab keeps the connection open until the printer says it has finished, instead of stopping after a few millimeters.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.173

**2026-10-06**, commit `5df6575`. Nightly.

**What you will notice**

- On the phone, the report now opens as the page itself inside GroupLab on Android, with Share, Save on the phone and Print.
- On Android and the iPhone, Send everything I open is now offered in Settings, automatic error reports can carry GroupLab's log, and a finished target can be sent to the project, over Wi-Fi unless you allow mobile data.
- A line now runs from each bull to the holes given to it, on the computer and the phone, and tapping or clicking a bull, a hole, a line or a row of Bull by bull lights all three.
- On Android, the back button now goes back one screen, closing an open question first, and no longer leaves GroupLab from an inner screen.
- On Android, printing straight to the Phomemo M834 no longer waits for ever on Connecting: it tries four ways of connecting for 12 seconds each, has a Cancel button, and says in the middle of the screen what stopped it.
- On Android, sharing a sheet or the darkness test page for a printer app no longer closes GroupLab, and neither does sharing your data or a store-bought target's reference file.
- Holes are now matched to the bulls as one sheet, read as aimed first and then in the order a sheet is shot, so a hole you add by hand no longer sends the whole sheet to the wrong bulls; when two sets of bulls fit equally well, GroupLab asks which you fired at.
- On a tablet, every page now uses the whole width of the screen, and the combined group picture can be dragged once you zoom in.
- On the phone, the caliber now starts empty for every new target, so it is never left over from the last one, and the four you used most recently are one tap away.
- Marks to check are now listed in bull order, and a tap anywhere in a figure's box switches its units, not only a tap on the number.
- On the phone, the GroupLab logo on Capture now fills the screen's width where it fits, the top buttons read Capture and Result, and Targets lists your own targets first.
- Shots are now named by their bull, Bull 7 or Bull 7, shot 2, in bull order on the Shots page, in the shared table and on the plot's key, and the phone asks which bull a hole you add or move belongs to.

**Under the hood**

- An Android update installing itself is no longer recorded as GroupLab closing unexpectedly, and a camera closing mid-picture is no longer logged as an error.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.172

**2026-10-05**, commit `7dfc369`. Nightly.

**What you will notice**

- Corner brackets no longer need a neat cut or to touch the target: their printed codes give the scale, and GroupLab finds the target's corners from its own edges.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.171

**2026-10-05**, commit `5da68d8`. Nightly.

**What you will notice**

- A load sheet shot one bull off in every shot, as when the rifle is not yet zeroed, now has each shot given to the bull it was fired at, reading the sheet from bull 1 in the order sheets are shot.
- GroupLab on Android now looks for updates each time you come back to it and tries again when the network was not ready, and says on screen when a newer build is waiting for Wi-Fi, so it no longer stays days behind.
- On the phone, panning a zoomed target moves the picture instead of the whole screen, and the Updated note closes by itself after a few seconds.
- A selected shot now says how far it is from its own bull, right or left and high or low, in your unit and in MOA, instead of its place on the sheet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.170

**2026-10-05**, commit `bbb5a03`. Nightly.

**What you will notice**

- On Android, Targets can now print a sheet straight to a Phomemo M834 over Bluetooth at its true size, without the Phomemo app, which turned out to print a Letter sheet about 5 percent small; no real M834 has printed from it yet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.169

**2026-10-04**, commit `13d882d`. Nightly.

This build has no change to the application; it behaves exactly as nightly 168 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.168

**2026-10-04**, commit `13d882d`. Nightly.

**What you will notice**

- Targets, Scale markers now makes scale labels for a label printer such as the Phomemo M220, at the label size loaded, each with its own codes; stuck on a target, they give it its scale.
- The scale markers' instructions now say to tuck the corner brackets against the target's corners, touching, and that a scale bar may touch the target or lie a little apart.
- Add a store-bought target now calls the corners found only when two ways of looking at the photo agree on them, so a wrong outline is almost never presented as found; when unsure it says so and starts the corners at its best guess.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.167

**2026-10-04**, commit `18d6bb7`. Nightly.

**What you will notice**

- GroupLab can now take a target's scale from markers laid beside it in the photo: corner brackets, scale bars or board stickers printed from Targets, or a bank card, which is blanked out of the picture at once and never kept or sent.
- GroupLab now recognizes nine store-bought targets, with four added from Alan's photographs: the Birchwood Casey Shoot-N-C 12 in 5-bull sight-in, the Eze-Scorer 12 in sight-in grid, the Rigid crosshair, and the National Target Company ST-4.
- Settings on the computer now offers Send everything I open, which sends every picture you open, read or not, and an automatic error report can now carry GroupLab's log with anything typed replaced by its length; GroupLab asks before either.
- A light bank card lying on white paper is now found, by its magnetic stripe, so it can give a target its scale.
- Add a store-bought target now says when it is not sure of the corners it found, as on a grained wooden floor, instead of presenting a wrong outline as found.
- Add a store-bought target no longer takes a scale bar lying along the target's edge for part of the target.
- Add a store-bought target now finds the aiming marks of sight-in grids and bullseyes drawn as diamonds, rings and dots, such as the Allen EZ Aim's and the National Target ST-4's, so fewer have to be tapped in by hand.
- On the phone, Next on the bar above the keyboard now moves to the next box; a tap on it used to close the keyboard instead. (Issue 19).
- On the analysis, the switches for the group, the whole target, the outlines, the circles and the velocity band now sit in their own row under the plot, so they no longer hide the last lines of the plot's key.
- On the phone, a failure that stops the work, such as a photo that cannot be used, a file that cannot be read or a report that cannot be made, now appears in the middle of the screen with what to do next, instead of a line on the page.
- Opening a photo of a target that is not a GroupLab sheet is faster: the check for a GroupLab sheet's marks no longer searches the picture a second time, which took up to eight seconds.
- Add a store-bought target now warns before saving when its scale is worse than about 2 percent, and asks for the two points to be far apart.

**Under the hood**

- The phone can now send targets to the project as the computer does, over Wi-Fi unless you allow mobile data; it stays switched off until the app stores' privacy answers are updated, so nothing changes in this build.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.166

**2026-10-04**, commit `080a6d8`. Nightly.

**What you will notice**

- Targets can now save or share any sheet for a thermal label printer's own app, such as the Phomemo M834's: a black and white picture at 300 dpi and a PDF at the page's true size, with a darkness test page.
- On the Targets screen, Save for a printer app sits on its own line under the print buttons, where it is never cut off.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.165

**2026-10-04**, commit `d417e36`. Nightly.

**What you will notice**

- Six-bull label targets for thermal label printers are in the Targets library on 4x6, A6 and 100 x 150 mm labels, in sets of five that pool into one group, with a printer check label that measures a label printer on its own paper across and along the feed.
- The Targets screen can now print for a thermal label printer: the preview shows every dot as the printer will make it, codes and markers land on whole dots, and anything a narrow printer would cut off is named before you print.
- Targets can now be laid out on 4x6, A6 and 100 x 150 mm labels as well as Letter and A4, and the sheet designer offers the three label sizes.
- While placing the corners you can zoom in, a magnifier shows the point under your finger, and a corner you let go settles on the nearest clear corner, with Undo.
- Add a store-bought target no longer takes the edge of the counter beside a target for one of the target's sides.
- Photos in Add a store-bought target now show the right way up, and Rotate left and Rotate right turn a target photographed sideways.
- Add a store-bought target now finds the corners of white paper on a light counter from the paper's edges and color, and says why when it cannot.
- When printing for a thermal printer, GroupLab now warns that thermal paper darkens in heat and fades in sunlight, so a thermal target is best photographed the day it is shot.

**Under the hood**

- Groundwork for printing straight to label printers over Bluetooth: descriptions of several printers and the languages they speak, not yet reachable from any screen.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.164

**2026-10-03**, commit `2cce12a`. Nightly.

**Under the hood**

- The window that says a picture's codes could not be read keeps the picture back, as the sending question promises, until sending every picture is switched on.
- Error reports that carry GroupLab's log are built but switched off, waiting for the store privacy answers to be confirmed; a report holds what it held before.
- Sending every picture you open is built but switched off, waiting for the store privacy answers to be confirmed; nothing GroupLab sends has changed.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.163

**2026-10-03**, commit `0a815d2`. Nightly.

**What you will notice**

- Try again, reading harder, in the window that says a GroupLab sheet's codes could not be read, now reads each corner code on its own, lit evenly and turned square on, and looks for the sheet's printed name, naming each step with Cancel beside it.
- Saying a picture is not a GroupLab sheet is remembered for that picture, so opening it again asks which target it is straight away.
- On the computer, a problem that stops your work, such as a file that could not be opened or saved, now opens a window in the middle of the screen with what to do next, where Enter takes the first choice and Escape closes it.
- When a picture has a GroupLab sheet's corner squares but its codes cannot be read, GroupLab now says so in the middle of the window with Choose the sheet first, and an amber bar keeps the way back after you close it.
- Opening a picture of a target GroupLab did not print is no longer treated as an error: GroupLab asks which target it is in the middle of the window, with marking it by hand first.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.162

**2026-10-03**, commit `e586e5b`. Nightly.

**What you will notice**

- A sheet made with GroupLab's target generator and printed without saving it now opens and reads: GroupLab takes the sheet's design from its own square codes, where before it refused the sheet.
- When a sheet's codes name a sheet GroupLab cannot use, it now says so in plain words instead of saying the codes could not be read, and your own saved sheets are recognized from their codes as well.
- On a photograph of a crinkled, curled or torn sheet, GroupLab no longer marks the torn corners, the curled edges, the board showing behind the paper or a bull's printed number as shots.
- A hole beside one of the sheet's small square markers is no longer counted twice, once for the hole and once for the edge of the marker.
- The review count now counts shots, so it never says more need review than there are, and when more marks are found than rounds fired the review starts with the marks on the sheet's own printing.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.161

**2026-10-03**, commit `3fe07c3`. Nightly.

**What you will notice**

- The question about sending targets now says plainly that a target goes once you press Accept and analyze, and that a picture GroupLab could not read is never sent.

**Under the hood**

- The test build's real-tap check on the iPhone simulator now makes sure the photo picker is closed before tapping on, and says so plainly when it is not.
- The test build's real-tap check on the iPhone simulator now closes the photo picker that stands in for the missing camera before tapping on.
- The test build's real-tap check on the iPhone simulator now waits until the screen has caught up with the keyboard before tapping, as a person's eye does.
- GroupLab Dev, the test build, now lets the nightly checks on the iPhone simulator and the Android emulator tap the screen as a finger does, so a button that ignores a real tap is caught before a build reaches testers.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.160

**2026-10-03**, commit `6b3eb5b`. Nightly.

**What you will notice**

- On the iPhone, buttons work again while a box is being typed in: Continue on the caliber question, Done, Take a picture, Choose a photo and a suggested caliber each do their job on the first tap.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.159

**2026-10-02**, commit `e424c70`. Nightly.

This build has no change to the application; it behaves exactly as nightly 158 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.158

**2026-10-02**, commit `e424c70`. Nightly.

**What you will notice**

- A damaged or very large chronograph file is now refused with a sentence saying why, where a damaged workbook could close GroupLab before, and a workbook built to fill memory is refused before it is opened.
- On a store-bought target, Find holes no longer marks bold printed ring numbers, such as the 6s and 7s of a scoring bullseye, as holes.
- Reading a target is faster: on the desktop a sheet goes from file to figures in about half the time, and on a phone a photograph is read about a quarter sooner, with every measurement exactly as before.

**Under the hood**

- The automatic Android screen check no longer finds every screen covered by the first-run questions.
- Each nightly that changes the application now also walks every phone screen on an Android emulator, as it already did on the iPhone simulator, so a page that stops opening on Android is caught before anybody installs the build.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.157

**2026-10-02**, commit `6fbe044`. Nightly.

**What you will notice**

- The iPhone and iPad build works again; builds 154 to 156 did not reach Apple's test service, so this one carries their changes, among them the keyboard fix.
- On the phone, every box, switch and button now has a name a screen reader reads out, and on a small phone the bull picker's numbers 10 to 25 are no longer cut off.
- On an iPad held upright, typing in a box on a result no longer flips the result to its side-by-side layout and hides the box under the keyboard.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.156

**2026-10-02**, commit `3df5d04`. Nightly.

**What you will notice**

- Add a store-bought target, on the Targets screen of the computer and the phone, turns a photo of a target GroupLab does not know into a small file of its fingerprint, name, size and bulls, never the photo, in five steps, to send so a later build recognizes it.
- On the phone, going back to the targets list after opening a sheet no longer fails.
- Changing what a chronograph reading goes with is now a row per reading in the order fired, with one mark to tap or click, teal when paired and amber when it needs a look, and the same four choices on the phone and the computer; giving a reading a shot another reading has swaps the two and says so.
- A chronograph string imported in meters a second now shows its readings in meters a second while you pair them.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.155

**2026-10-02**, commit `3124036`. Nightly.

**What you will notice**

- Store-bought targets added after your build now reach GroupLab without a new build: it looks for a newer signed list when it starts, and on a phone only on Wi-Fi with the battery and storage not low.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.154

**2026-10-02**, commit `a81e61f`. Nightly.

**What you will notice**

- On the iPhone, the bar with Done no longer stays floating over the screen after the keyboard closes, Done always closes the keyboard, and a tap outside a box closes it.
- Correction: a Garmin Xero file with several strings holds the strings you selected when exporting, not a whole month; earlier notes called it a monthly export.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.153

**2026-10-01**, commit `828858f`. Nightly.

**What you will notice**

- Every box and choice on the computer now has a name a screen reader reads out, and a button reached with Tab works with Space or Enter on every screen.
- The Targets screen now fits a window 1060 wide, where its zoom buttons ran past the edge.
- The phone reads a GroupLab sheet's codes in about half the time it took, so a photograph is measured sooner.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.152

**2026-10-01**, commit `9590358`. Nightly.

**What you will notice**

- GroupLab now recognizes five Birchwood Casey targets on the computer and the phone: it names the target, places its bulls and sets the scale from its printed size, with a warning that printed sheets can vary and a button to check the scale.
- When a picture of the Shoot-N-C bullseye cannot show whether it is the 6 inch or the 8 inch, GroupLab asks which target it is, with a small drawing of each, and offers your last answer first.

**Under the hood**

- GroupLab can now make the fingerprint of a store-bought target from a photograph, so new targets can be added to the library; nothing on screen uses it yet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.151

**2026-10-01**, commit `663a29c`. Nightly.

**What you will notice**

- Find holes no longer proposes the solid black diamonds printed in a store-bought target's aim discs as holes, and no longer mistakes a printed ring cut off by the edge of a partial scan for a hole.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.150

**2026-10-01**, commit `fdffbfb`. Nightly.

**What you will notice**

- When you import a Garmin Xero file, GroupLab now proposes which readings belong to your group from the chronograph's own pauses, left-out shots and deleted shots, and says why; change any mark before accepting.
- Garmin Xero exports in metric units are now read in meters per second, where before their speeds were taken as feet per second.
- GroupLab Dev for Android now checks for updates only when the battery and the storage are not low, as well as on Wi-Fi; Update now in Settings still works any time.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.149

**2026-10-01**, commit `b5a2b00`. Nightly.

**What you will notice**

- Chronograph files now include Garmin Xero exports as Excel files, a monthly export choosing its string by name, with deleted shots kept missing and the chronograph’s own figures checked.
- Chronograph readings can now come from a file: a spreadsheet CSV, or, still experimental, a Labradar report or a Garmin Xero export, on the computer and the phone.

**Under the hood**

- A trial of recognizing store-bought targets from a small stored fingerprint was measured from the command line; nothing on screen changes.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.148

**2026-10-01**, commit `c9c698a`. Nightly.

**What you will notice**

- On a store-bought target, Find holes no longer marks the printed black diamonds or some of the white ring numbers as holes.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.147

**2026-10-01**, commit `a11f667`. Nightly.

**What you will notice**

- On the phone, the keyboard no longer covers what you are typing: the page moves up, a bar on the keyboard says Next or Done, and tapping outside a box closes the keyboard.
- After a picture, the note about a curled sheet no longer shows the same number twice; it now appears only when the curl costs the score, and says in plain words that the sheet looks slightly curled.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.146

**2026-10-01**, commit `ba72c69`. Nightly.

**What you will notice**

- Velocity and the vertical now works out velocity's share in the air temperature, altitude and shot angle entered on the Ballistics screen for the session's rifle and load, and says when it assumed a standard day instead.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.145

**2026-10-01**, commit `fb08836`. Nightly.

**What you will notice**

- A new block, Velocity and the vertical, shows how much of a group's up-and-down spread comes from velocity alone, from its chronograph readings, with a band on the group picture you can switch off; on the phone it is a card above All figures.
- Photographs taken at an angle where the far edge of the sheet has lifted off the table now place the holes beside that edge correctly, instead of up to 0.08 in off.
- Accepting a chronograph string no longer fails when its first reading belongs to a shot, and each reading is now kept beside its own shot rather than the next one's.
- On the phone, the chips under the group picture that turn the circles on and off are now remembered, as they are on the computer.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.144

**2026-10-01**, commit `05ed5bd`. Nightly.

**What you will notice**

- A target photographed from about 3 ft away is now read too, by looking again at each corner marker enlarged, where before none could be read.
- A target photographed from about 2 ft away is now read, where before GroupLab found none of its corner markers and asked you to move closer.
- On a photograph taken through a lens that bends the picture hard, markers near the edge of the frame are no longer left out of lining up the sheet when the lens explains where they are.

**Under the hood**

- GroupLab can now work out how much of a group's up and down spread the load's velocity spread explains at the distance shot, with an honest range, though no screen shows it yet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.143

**2026-09-30**, commit `2c25c28`. Nightly.

**What you will notice**

- On the phone, the camera's level works upright at a target still on its backer as well as flat over a table, says which under the crosshair, and follows the sheet itself once its corner squares are read; Guided takes the picture either way.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.142

**2026-09-30**, commit `6d5884c`. Nightly.

**What you will notice**

- On a target GroupLab did not print, Find holes (Experimental) now proposes the holes once you set the scale, on the computer and in GroupLab Dev on the phone; check every one, and those it is unsure of wait in the review with the reason.

**Under the hood**

- The experimental hole finder for targets GroupLab did not print now also sees holes in black bulls and hits on fluorescent targets, and every build measures it on four kinds of drawn target.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.141

**2026-09-30**, commit `70a098e`. Nightly.

**What you will notice**

- A mark much bigger than your bullet is now ringed in amber on the result, on the phone as well as the desktop, with a sentence saying how many times your bullet across it is, until you confirm the shot is on the hole or move it.
- On a target photographed well off square, a sliver of printed ring beside a bull on the far side is no longer counted as an extra shot.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.140

**2026-09-30**, commit `90ee7ff`. Nightly.

**Under the hood**

- The developer copy for Android can now be run by Google's phone testing service on real Samsung, Pixel and other phones, once the free account is set up.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.139

**2026-09-30**, commit `10259c6`. Nightly.

**What you will notice**

- A picture of a sheet that shares its layout with others no longer fails to read on the phone when one of your own saved sheets cannot be drawn. (Error report 9).

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.138

**2026-09-30**, commit `366ff9b`. Nightly.

**Under the hood**

- The developer copy can now play a recorded camera clip or a saved picture through the capture screen in place of the camera, and record the camera's last few seconds on the device, so the guidance and the automatic shutter can be tested again on every build; the published app is unchanged.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.137

**2026-09-30**, commit `b8e500c`. Nightly.

**What you will notice**

- Settings, About has a new switch, Show diagnostics on the camera, off until you turn it on: it shows a few numbers over the camera and while a picture is read, such as the frame rate, what the guidance is waiting for, the tilt, the step being read, memory and how warm the phone is, so a screenshot shows where GroupLab was.
- The caliber box can now find any of more than six hundred cartridges by name as you type, even written loosely such as 65 creed or 308, and a new setting chooses whether it lists calibers, cartridges or both.
- Settings, About now has Send diagnostics, which puts GroupLab's logs and any kept pictures in one file and opens the share sheet, so you choose where it goes.
- On iPhone and iPad, GroupLab's own folder now appears in the Files app, and Settings, About can keep every picture of a sitting there until you turn it off.
- The line on Capture asking you to allow the camera now goes away once you have allowed it, instead of staying under the buttons.
- On Compare, two loads with the same extreme spread now sit at the same place on the chart, instead of at opposite ends of it.
- Pressing Calculate again on Shots Needed to Zero no longer closes GroupLab on the iPhone and iPad, and pressing Work it out twice on Ballistics is safe too. (Build 134 error report).
- A picture whose codes are hard to read is now read in about half the time on the phone, using much less memory.
- On iPhone and iPad the level on the camera screen now turns its whole crosshair green when the device is flat, as it does on Android, so level is plain at a glance.
- On iPhone and iPad the camera's instruction panel now sits above the preview instead of over it, so the preview shows the whole picture, and the stray dash beside the quality bar is gone.
- Cancel now works at once while a picture is being read, keeps the picture so you can read it again or choose its sheet, and a reading that takes over a minute stops and says why instead of spinning.
- Choosing a caliber now leaves a short name such as 6.5 Creedmoor, 0.264 in, a tap on the box selects it all so you can type a new one straight away, and a clear button empties it, on the phone and the desktop.
- Distance, click value, velocity and the other number boxes on the iPhone, iPad and Android now open the number pad with a decimal point instead of the full keyboard.
- Compare's verdict on the phone now says in plain words how far apart the loads' spreads could be and how many shots would tell them apart, with the exact figures under Details.
- On an iPad, an Android tablet or the open Fold, Compare now draws each load's group large across the whole screen, and a Back to Sessions button sits at the top.
- In Guided mode the camera now takes the picture about a second after the sheet is framed well, instead of making you hold still for several seconds; what counts as well framed is unchanged.

**Under the hood**

- Fixes to today's changes before they reach a build: the camera diagnostics text wraps on a narrow screen, and the caliber box's clear button follows the theme.
- The developer copy of GroupLab can now be driven by a script over the USB cable, pressing buttons by name, reading a picture, taking screenshots and starting over, and only the developer copy has it.
- A separate development build for iPhone and iPad, GroupLab Dev, is now made every night beside GroupLab, for testing only; GroupLab itself carries none of its tools.
- GroupLab Dev can now run a written list of steps by itself and save what happened, with pictures of each screen, for testing without anyone's hands.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.136

**2026-09-30**, commit `4cd9a2a`. Nightly.

**What you will notice**

- With a large iPhone turned on its side, a result now shows the target beside the numbers, as on a tablet, instead of one long column.
- With an iPhone turned on its side, the bar of places along the bottom now runs to both edges of the screen instead of stopping short.
- The version at the foot of the Capture page and in Settings now shows a short build code instead of a long one that wrapped across the screen.

**Under the hood**

- The automatic iPad check now photographs every screen with the iPad turned on its side as well as upright.
- The automatic iPhone and iPad check now also photographs every screen on an iPad and on an iPhone turned on its side.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.135

**2026-09-30**, commit `417694c`. Nightly.

**What you will notice**

- The Ballistics screen on phones now reads "The solver needs a rifle and a load" instead of a broken list when nothing is chosen yet.
- On phones and tablets the Key button above the group plot is now easy to tap with a thumb; the whole strip around it opens the key.
- When you tap an underlined word for its meaning, the explanation now appears in the same lettering and size as the rest of GroupLab on iPhone, iPad and Android.
- On iPhone and iPad the bar of places along the bottom now reaches the bottom edge of the screen, behind the home indicator, instead of leaving a pale strip beneath it.
- The Mac download is signed and approved by Apple from the next nightly, so it opens without the Terminal command.

**Under the hood**

- A slow answer from Apple no longer stops the Mac download from being signed and approved.
- The iPhone and iPad test run now checks that Compare draws each load's group with its holes.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.134

**2026-09-30**, commit `b26bcb9`. Nightly.

**What you will notice**

- An error report that could appear after comparing sessions and running the benchmark, when GroupLab was opened again over another screen, no longer happens. (Crash reports 9 and 10).

**Under the hood**

- When Apple refuses to approve a Mac build, the build log now lists Apple's reasons so the problem can be fixed the same day.
- On iPhone and iPad, ahead of the first test build for Apple devices, Export all my data no longer stops partway when rifles, barrels or loads are saved.
- On iPhone and iPad a GroupLab data file opened from Files now shows in Settings what importing it would add.
- On iPhone and iPad the torch on Auto now comes on gently, steps up only while the paper is dim, and dims or goes off on glare.
- The iPhone and iPad test run follows the new Capture start with Choose a photo and its links.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.133

**2026-09-30**, commit `33bcca2`. Nightly.

**What you will notice**

- The target designer now takes a bull size in mil, MOA or inches, read at the sheet's distance, with no new built-in sheets.
- Every app can now export all of your data to one file that any GroupLab imports, without overwriting or duplicating anything.
- Any sheet can now print its bulls in black, blue or red, with large solid areas as a lighter tint, and GroupLab finds the color from the photograph.
- On the phone, a figure withheld for too few shots now wraps its words instead of being cut off, and the choices in Settings show their circle beside their words. (Shared phone screens).
- The Targets preview is now drawn live from the same shapes as the printed PDF, so it is exactly what prints and stays sharp at any zoom, with Open as PDF beside it.
- On the phone, Capture is now the first screen with your caliber row and Choose a photo beside Print a target, Compare can stack each load's group on one center with a tap, and every hole's circle matches your bullet.

**Under the hood**

- Importing a data file now copes with two sessions read from the same picture in the same second.
- The detection scoreboard can now score store-bought targets, from a scan before and after shooting.
- The Mac build is ready to be signed and notarized as soon as the Apple certificate is in place, so it will open without a Terminal command.
- The iPhone and iPad test run's hand-marked aim points now measure in true inches.
- The iPhone and iPad test run marks ten aim points by hand and shows each Settings section from its heading.
- The iPhone and iPad test run's tour of the shared screens builds again.
- The iPhone and iPad test run shows hand-marked aim points and each Settings section from its heading.
- The iPhone and iPad test run's tour of the shared screens builds without warnings.
- The iPhone and iPad test run now opens and photographs every screen the phone shares with Android.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.132

**2026-09-30**, commit `d66fa51`. Nightly.

**What you will notice**

- Every split between panes can now be dragged by a visible grip and is remembered, and Settings has Reset layout to put them all back.
- In Settings, the three sharing sections now show their choice and one short line, with the full explanation one tap away under More.
- On the phone, the torch on Auto now starts low, brightens only while the paper is too dim, and dims or turns off on glare or in bright light.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.131

**2026-09-30**, commit `dfb6bc5`. Nightly.

**Under the hood**

- The iPhone and iPad build loads its project files again after the signing change.
- When the Apple secrets are set, the iPhone and iPad test build will be signed with its share sheet entry included.
- The black idle screen now reaches every edge of an iPhone or iPad, behind the clock and the home bar too.
- The iPhone and iPad test run answers the scope question first and reports what shows behind the idle screen.
- The iPhone and iPad test run now checks sharing, printing, pasting a picture and the black idle screen.
- The iPhone and iPad test run now opens GroupLab's share address the way the share sheet does.
- The iPhone and iPad test run now checks that a picture opened in GroupLab is read to the end.
- The iPhone and iPad application now carries its share sheet entry inside it, ready for the first test build.
- The guide explains that on iPhone and iPad a Google Photos picture is shared into GroupLab.
- On iPhone and iPad a photograph can be chosen from Photos or Files, or shared into GroupLab from Google Photos and any other app.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.130

**2026-09-30**, commit `1bafd04`. Nightly.

**What you will notice**

- GroupLab now asks whether your scope is in mil or MOA, and the zero correction, clicks, dope and hit chance then read in that unit alone, with each rifle keeping its own scope unit.
- If GroupLab Dev cannot install an update without your tap, it now asks for it next time you open it instead of waiting silently.
- While GroupLab reads a target, a picture taken at an angle is now named from its square codes in about a second rather than up to half a minute.
- On the phone, holes are fixed on a page of their own with zoom, a crosshair and undo, the result's picture stands upright, and the camera now guides by what the picture will read.

**Under the hood**

- The black resting screen for overnight testing now covers the whole screen, edges included, on every phone.
- The iPhone and iPad test run now checks the camera's fallback before anything else changes the screen.
- The iPhone and iPad application gains its own camera screen, which still has to be checked on a real iPad before it is relied on.
- The iPhone and iPad self-test reads its picture the way a picture chosen from Files is read.
- On iPhone and iPad a picture is now analyzed instead of stopping with "Operation is not supported on this platform".
- GroupLab for iPhone and iPad can now start its image analysis, which failed on its first call before.
- The iPhone and iPad self-test now explains a failure of the image analysis in words, so it can be fixed.
- The iPhone and iPad self-test now starts on the simulator, so every screen and the image analysis are checked there.
- GroupLab for iPhone and iPad keeps the image analysis it needs when the application is linked, ahead of the first test build for Apple devices.
- On iPhone and iPad a test sitting can show the black idle screen, and the screen is kept on only while it does.
- On iPhone and iPad, a photograph saved as HEIC can be chosen or pasted and is read like any other picture.
- GroupLab for iPhone and iPad keeps its settings and records working in the release build, ahead of the first test build for Apple devices.
- GroupLab for iPhone and iPad now builds with the Xcode 26 tools, ahead of the first test build for Apple devices.
- GroupLab for iPhone and iPad now builds and is tested on the simulator, ahead of the first test build for Apple devices.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.129

**2026-09-29**, commit `6cf5d40`. Nightly.

This build has no change to the application; it behaves exactly as nightly 128 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.128

**2026-09-29**, commit `6cf5d40`. Nightly.

**What you will notice**

- On Android you can now choose a target photo from any photo app, including Google Photos, Samsung Gallery, your phone maker's own gallery and cloud-only photos, or share one or several into GroupLab, with the download shown and a smaller copy called out.
- On the phone, Sessions can compare loads with each load's name on its own line above its range, every session named by its load, date and time, and long values in All figures moved under their names.
- GroupLab Dev can now install its own updates without asking you to tap, once it has updated itself the first time.
- A hole in a photograph taken off square that GroupLab read together with the printed rings beside it is now marked on the hole itself and listed for you to check, instead of being missed, counted twice or marked beside it.

**Under the hood**

- Every build now measures how well hole finding holds up under shadows, glare, curled paper, blur and poor light, and fails if it gets worse.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.127

**2026-09-29**, commit `f7298aa`. Nightly.

**What you will notice**

- After GroupLab Dev updates itself with your tap, it now says which nightly it updated to, with a link to what changed.
- Each photo corrected to real inches with your printer's scale now says which day's printer check it used, and after you calibrate or service the printer GroupLab offers a new check.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.126

**2026-09-29**, commit `2ed5801`. Nightly.

**What you will notice**

- On the computer and the phone, a result now makes a one-page report and a picture to share with its results box and mean radius circle, and the computer gains the phone's Shots and clicks, Zero from this group window and aim point colors.
- The 2 MOA sheets Unholy asked for are in the Targets library: nine 2.00 in bulls on a Letter or A4 page, as one page or a set of three, with the plain, C or E bull.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.125

**2026-09-29**, commit `0011246`. Nightly.

**What you will notice**

- GroupLab Dev now updates itself on Android: it looks for a newer nightly, downloads it on Wi-Fi, checks its signature and signing key, and installs it when you leave the app, with Update now and a switch for automatic installs in Settings under About.
- The list of other people's software GroupLab is built with now names what the phone version uses, including the camera and update libraries.
- Tap any number to switch its units now works in the full CEP table too: each number there shows its own unit and switches alone.

**Under the hood**

- Work toward the iPhone and iPad version: a black resting screen for overnight testing on screens that can burn in.
- Work toward the iPhone and iPad version: the phone's screens are now checked on every build on computers of all three kinds.
- The phone's screens are now shared with the iPhone and iPad version being built, with nothing changed in what you see on Android.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.124

**2026-09-29**, commit `b856d1f`. Nightly.

**What you will notice**

- On the phone, a target with several aim points shows each in its own color with its own figures, and another can be added from the result.
- On the phone, Zero from this group can hand the group's offset to Ballistics, whose dope then includes it at every range.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.123

**2026-09-29**, commit `612dd50`. Nightly.

**What you will notice**

- Fudd buster mode, Unholy's idea, shows with your own shots why a few shots mislead: the tightest and widest three-shot groups among them, what averaging small groups would have said, and the zero chased five shots at a time.
- On the phone, a result now lists every shot with its offset and clicks and a Counted switch to leave one out, and Zero from this group says where the group sits and whether to dial.
- On the phone, a target GroupLab did not print can now be marked by hand: set a known length and the aim point, then add each hole under a crosshair that stays in the middle.
- The status bar now says when the target was saved and where, with Show in folder, and it saves by itself once you change or accept it; Settings can switch to a Save button instead.
- A tap on a number now switches that number alone, and GroupLab remembers the unit for that figure; the others follow Settings as before.
- GroupLab's license now allows it to be distributed through Apple's App Store and its test service, as work on an iPhone and iPad version begins.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.122

**2026-09-29**, commit `78ee351`. Nightly.

**What you will notice**

- A shot you leave out of the figures is now left out of every figure shown, the report, the saved session and what is sent, with the figure for every shot still beside each one, as Unholy reported.
- On the phone, the camera's words no longer flip between move closer and move back, the torch goes off after the picture, the camera starts again when you come back to GroupLab, and what you frame is what is saved.
- Photographs whose square codes are small in the picture are now named by reading each code enlarged where the sheet's markers put it, instead of being refused.
- On the phone, the picture on the result keeps its shape and stands upright, a picture check's notes wrap, the zero's windage shows its amount, and a picture with notes no longer scores 100.
- Importing shots from a CSV file now starts from GroupLab's guesses at which column is across, the unit, which way is up and whether the numbers are measured from the aim point or the group's center; on the phone it is under Sessions.
- The glossary now says exactly how mean radius, standard deviation and extreme spread are worked out, and the full figures no longer claim their 95% ellipse holds 95% of later shots.
- On the phone, the camera has a bubble level, Camera and Result buttons stay in view, and the shutter answers at once with a sound and a flash.

**Under the hood**

- Each aim point's own figures and each shot's offset and clicks are worked out, ready for the screens being drawn, and the test build times the shutter step by step.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.121

**2026-09-28**, commit `23325ec`. Nightly.

**What you will notice**

- On the phone, a line that names a word from the glossary now explains it when you tap it, as the computer does.
- On the phone, a picture copied in another app can be pasted on the Capture screen and read like a chosen photograph.
- On the phone, a set of tiled sheets can be shared as one large page with cut lines between them, for a plotter.
- Every picture is still checked, but its score now counts how well the sheet's markers agree and no longer marks down a tilt GroupLab has corrected, so it follows how well a picture measures.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.120

**2026-09-28**, commit `fc8a902`. Nightly.

**What you will notice**

- Photos can now be corrected to real inches with your printer's scale measured once, across and down, from the new printer check page (a card and one photo, a caliper, a ruler or a scanner), and every photo's paper edge is checked for a sheet printed with Fit to page.
- Tap any number to switch its units: angles between MOA and mil, sizes between inches and centimeters, distances between yards and meters, everywhere at once and remembered; right-click or press and hold for every unit.
- Photographs of GroupLab sheets can now be corrected to real inches with your printer's scale: scan one sheet, or measure one distance between two bulls with a ruler, and GroupLab remembers it for that printer.
- A photograph of a sheet that is not lying flat, curled or bowed across its width, is now measured through every printed marker instead of being refused.
- On the phone, a picture shared into GroupLab from another app now opens like a chosen photograph, a result can share its shots as a CSV file, and a large sheet says how to photograph it.
- The printed volunteer pack's ruler check now spells center the American way, as the rest of GroupLab does.
- The volunteer pack's page of instructions now suits the sheet: a zeroing grid is checked by its printed bar and shot as one group at its diamond, and the photographs follow the phone's Guided and Manual camera.

**Under the hood**

- The phone's camera screen now records which of its words and buttons are showing, so the build can be checked on a phone with nobody holding it.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.119

**2026-09-28**, commit `9046087`. Nightly.

**What you will notice**

- On the phone, Ballistics is a tab of its own: the dope for your rifle and load, the trajectory, and the chance of a hit with the group from a result.
- On the phone, Sessions can compare loads: tick two or more, then see one figure at a time with the range each could really be and whether the shots can tell them apart.
- On the phone, the result now opens into every figure the desktop shows, each with a tap to say what it means and what your number of shots can tell; Shots Needed to Zero has a page of its own.
- On the phone, you tap the bulls you fired at on the sheet itself, so each shot is measured from its own bull.
- Every picture on the phone is now checked, taken or chosen: a score on a red, amber and green bar, with numbered notes on the picture saying what GroupLab corrected and what would help next time.
- On the phone, the camera's words, shutter and Back now show over the live picture, and you choose Guided or Manual: it takes the picture itself when everything is right, or when you press.
- In Shots Needed to Zero, within one click is now amber and the closest click teal, on the chart and in the phone's table alike.
- On the phone, a set of sheets is a checklist of what is read and what is still to read, pooled into one group as you go.
- On the phone, a scan says how it was printed, and every size is corrected to real inches.

*The last two lines were added on 2026-09-28: this build carried both, and its notes left them out because a change to the Android application alone was not yet counted as one that ships.*

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.118

**2026-09-28**, commit `401a978`. Nightly.

**What you will notice**

- The four zeroing grids are redrawn as design C3, chosen by Alan with Jylee and Unholy: squares the size of a scope's own clicks, a tick at one click, the numbers outside the grid and a diamond to aim at.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.117

**2026-09-28**, commit `6b80b4e`. Nightly.

**What you will notice**

- The analysis screen's Advanced figures now say how many shots a zeroing group needs to land on the closest click, or within one click, 90, 95 and 99 times in 100; suggested by Jylee.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.116

**2026-09-28**, commit `d211abd`. Nightly.

**What you will notice**

- The preview on the Targets screen now shows every word the sheet prints, its legend, labels, load block and identifier, on the desktop and the phone.
- In the Targets list, Letter sheets now come before A4 in every group, or A4 first where your system is set to a country that uses it.

**Under the hood**

- The target format can now draw the new C3 zeroing grid, with bold legends and its numbers outside the grid; the sheets wait for a detection question before they are offered.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.115

**2026-09-28**, commit `f0a8bbb`. Nightly.

**What you will notice**

- On a phone the result is back in its usual order, with Share and Another target below the sheet, and a tablet or unfolded phone puts the sheet beside its numbers only when held in landscape.
- The phone's Targets screen now starts on Letter paper in the United States and the other countries that use it, where it offered A4.
- Opening GroupLab from another application while it is already running no longer risks an error on a tablet.
- The Ballistics screen is laid out in three columns like the analysis: the settings fold on the left, the chart and a fuller table sit in the middle, and the hold for the range you pick is on the right, with the chance of a hit as a second view of the middle.
- The large format and 300 yard sets now say on the Targets screen that their sheets carry no load block and the load is entered on the session in GroupLab.
- The phone now looks like the desktop: its colors and type, related things on rounded cards, choices you tap as cards, the group's figures as tiles, and a bottom bar with icons.
- GroupLab on Android now has its own icon, the desktop's GroupLab mark, instead of Android's generic one.

**Under the hood**

- The development build can now be given a picture to read by a test, and the phone's log records the most memory an analysis held and how long each step took.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.114

**2026-09-27**, commit `08dca80`. Nightly.

**What you will notice**

- Three more sheets carry the C bull, a black diamond standing on a point with a white center and a small dot, and Design your own sheet and Made for your optic can now draw it too.
- On Android, GroupLab no longer reports that it closed without shutting down when the phone simply closed it in the background, which Android does all the time; a close while you are using it is still reported. (Error report 6).
- A sheet whose printed code happened to hold certain bytes could fail to identify itself when scanned; GroupLab now reads those codes correctly.
- The three large format sheets now print as sets of four Letter or A4 sheets, with the same bulls and spacing, so a home printer can print them; a tabloid or A3 sheet you printed before still reads.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.113

**2026-09-27**, commit `70419ed`. Nightly.

**What you will notice**

- While GroupLab reads a target it now says which step it is on, from loading the picture to measuring the group; on the phone a Cancel button stops it and keeps nothing, and on the desktop a sheet you named by hand can now be canceled too.
- The sheets of a set made for your optic can now be pooled into one group: analyze each sheet in any order, tick them in Session records and choose Pool the chosen, and GroupLab says which sheets of the set are still missing.
- The target library now offers three sheets with a new bull, a black disc with a white center and a small dot, which the aim point test showed can be centered on through a scope at 10x; they sit beside the usual sheets.
- On a group of two to four shots, a mark much larger than the others is now pointed out as possibly two shots, marked as judged from too few marks to be sure.
- A separate development build, GroupLab Dev, now comes with each nightly for testers: it installs beside GroupLab from Google Play, so both can be on one phone, and it says in Settings what it is.
- On the phone, the Capture screen now says to shade the whole sheet or none of it, and to hold the sheet down outside the printed area, because torn tape can look like a hole.
- Settings, under Sharing, now lists every benchmark run with its date, version and time, and every run goes with your next survey report; the published figures count each computer once, by the middle of its runs rather than its best.
- Opening a second target and analyzing it no longer replaces the first target's saved session; each target now keeps its own record.
- On a narrow window or a screen set to 200 percent, the analysis now fits: the side panels narrow, and on the narrowest the figures move under the picture instead of running off the edge.
- On Android, a photo or scan chosen from the phone is now read at the size GroupLab works at instead of at full size first, so a large scan needs far less memory.
- Photographs taken under uneven light are read better: a shadow across part of the sheet no longer hides a hole or turns plain paper into one, and paper near the sheet's edge is no longer mistaken for a hole.
- A session report whose cards are long now keeps them all on its first page, with the plot a little smaller, instead of spilling onto a page of their own.
- GroupLab now checks how much memory a phone or computer has before it reads a large picture, and says so plainly when an image is too big for this machine instead of running out part way through.
- GroupLab now refuses a photograph taken more than 37 degrees off square to the sheet, rather than 40, because tests at the desk showed that is where it starts reading marks that are not shots; it says the angle and the limit when it does.
- The survey question now says plainly what the random number is, and Settings has two new buttons: Reset my survey number, and Delete my survey reports. If you said yes before, GroupLab asks once more before sending anything.

**Under the hood**

- Internal: a one page plan for the hole size test at the range, printed from the same tool as the guides.
- On Android, what GroupLab records while it works now also goes to the phone's system log, without file names or locations, so a problem on a tester's phone can be diagnosed.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.112

**2026-09-27**, commit `a3ac11d`. Nightly.

**What you will notice**

- A sheet can now be given a label of your own, such as the letter written in its serial box, and GroupLab says when you open another copy of a sheet design you have analyzed before; each stays its own session.
- When every shot on a sheet of one shot per bull landed off by the same amount, as an unzeroed rifle does, GroupLab now gives each shot to the bull it was fired at instead of the nearest one, says how far off they all were, and lets you undo it.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.111

**2026-09-27**, commit `3ae5c4b`. Nightly.

**What you will notice**

- On a target GroupLab did not print, you can now place each bull by hand, move several shots onto a bull with a lasso, draw a scale at each bull so an angled photograph is measured right, and keep the bulls as a template for the next sheet; suggested by Unholy (also TNA).
- The analysis screen can now draw and list CEP 99, and under Advanced a circle for any percent you type, each with its range and a plain note when your shots are too few to reach that far out.
- The four zeroing grids are redrawn to be read through a scope: the 100 yard mil grid now reaches a full 1.0 mil each side of the aim in 0.25 mil squares, with heavier lines at every half and whole mil, every heavier line labeled, and each sheet says what its squares are and carries a ruler to check the print, while sheets printed before still read on the computer and the phone.
- Design your own sheet can now make a sheet for your optic: give the distance, the lowest magnification or a red dot's size and the number of shots, and GroupLab sizes a bull you can center on through it and makes as many sheets as the shots need.
- For a target larger than a scanner takes, the Targets screen now says whether a phone photograph of the whole sheet has enough detail, and a tiled target can be printed on one large page with cut lines between its sheets.
- On the phone, units now follow the phone's region, so a US phone asks for yards and gives inches rather than meters and centimeters, and Settings shows the full nightly version.
- When you say yes to the hardware survey, GroupLab now asks whether to run the benchmark now or later, shows how far it has got with a Cancel button, and says when it finished and what it found; Settings shows when it last ran, on the computer and the phone.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.110

**2026-09-26**, commit `51a2058`. Nightly.

**Under the hood**

- A Microsoft Store version of GroupLab can now be built; in it, updates come from the Store and GroupLab's own updater is switched off. Nothing changes in the version you download.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.109

**2026-09-26**, commit `54e06ef`. Nightly.

**What you will notice**

- GroupLab now asks once whether you would like to take part in the hardware survey, a weekly report of what your computer is and how fast GroupLab runs on it; nothing is sent unless you say yes, and you can change your answer in Settings, under Sharing.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.108

**2026-09-25**, commit `5ddd790`. Nightly.

**What you will notice**

- You can share a session with the new Share a session file in the menu, and open one from the phone or another computer with Open a session file; the picture in it carries no location or other photo details.
- Settings now gathers what GroupLab may share (targets, error reports and a coming hardware survey) in one section called Sharing.

**Under the hood**

- Nothing changes on the desktop: the settings file can now also remember the caliber and distance of the last target, which the coming Android app offers again for the next one.
- Nothing changes on the desktop: the code that draws the group plot and saves a session is now shared with the coming Android app, which can photograph a target and show its result.
- A hardware survey and a built-in benchmark are ready but switched off; GroupLab will ask once, and send nothing unless you say yes, when the project's side is installed.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.107

**2026-09-25**, commit `27bd109`. Nightly.

**What you will notice**

- The command line analyzer can now work on a smaller copy of a very large image with --working-megapixels, which the phone application will always do; on the sample it moves each shot by about a thousandth of an inch.

**Under the hood**

- Error reports and the questions about what may be shared now come from code the desktop and the coming Android app share, so both ask in the same words and send in the same way.
- Nothing in the desktop application changes; the Android test build now has a camera screen that says how to hold the phone and takes the picture itself.
- Under the hood: the rules that will tell a phone user how to hold the camera, one instruction at a time, and when to take the picture, are built and tested; nothing on the desktop uses them yet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.106

**2026-09-25**, commit `e7ef504`. Nightly.

**What you will notice**

- The composite plot's key now sits beside or below the plot instead of over the shots, and on a small plot it folds into a Key button.
- The bull's rings on the composite plot sit further back, darker on the dark theme and lighter on the light one, so the shot outlines stand out in front of them.

**Under the hood**

- Nothing in the application changes; photographs sent to the project now leave the web server once they are safely copied, and the upload page says where they are kept and for how long.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.105

**2026-09-25**, commit `1d92d96`. Nightly.

**What you will notice**

- The bull's rings on the composite plot are wider and darker, and a Group or Whole target switch beside it shows either the group alone or the entire bull; the mouse wheel or a pinch zooms, dragging moves the view, and a double click fits it again.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.104

**2026-09-25**, commit `f377168`. Nightly.

**What you will notice**

- Toggles beside the plot turn the CEP 50, CEP 90 and CEP 95 circles and the extreme spread line on and off, GroupLab remembers them, and the saved report draws the same marks.
- The composite group plot is easier to read: the bull's rings are pale, the shot outlines lighter, the CEP circles green and bolder with CEP 95 added, and the group center and your point of aim are green and blue lines across the whole plot.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.103

**2026-09-25**, commit `bcda1c8`. Nightly.

**What you will notice**

- GroupLab can now send a report when it hits an error, so the problem can be fixed; the first time, it asks whether to send automatically, ask each time, or never, and Settings can change it.
- The two consent choices on the first screen, and the other long choices in the sending question and Settings, now wrap onto several lines instead of running off the edge, so you can read everything you are agreeing to.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.102

**2026-09-25**, commit `5a1e769`. Nightly.

**What you will notice**

- When a mark is large enough to hold three or more shots of the caliber you named, the review now says so and how to mark the rest.
- After you analyze a target, GroupLab now offers to send it to the project to improve detection, asking first unless you choose otherwise; the first time it opens, one screen asks how you want it, and Settings can change that at any time.
- A very large scan, such as a roll sheet, now has its printed codes read at full detail, so it can name itself on Linux and macOS as well as Windows.
- On a target with a single bull, every shot now counts toward that one group, however far out, and the review no longer asks about each shot or says the sheet takes one.
- The codes printed on the roll sheets are searched for in smaller pieces of the image when a first look finds none, so these sheets can name themselves on Linux and macOS.
- A scanned GroupLab sheet whose printed codes could not be found in the whole page now reads them from its corners, so a zeroing grid scanned at 600 dpi names itself instead of asking which sheet it is.
- The zeroing grids now say in the library that they are for sighting in by eye at the bench, and that a zero from a group is shot on a 5x5 sheet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.101

**2026-09-24**, commit `98da32d`. Nightly.

**What you will notice**

- Settings has a new Error reports section; sending reports of errors to the project is built but not switched on yet, so for now the section says so and nothing is sent.
- A problem report written by hand now keeps its description to 500 characters.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.100

**2026-09-24**, commit `5f08633`. Nightly.

**What you will notice**

- Where a sheet has more bulls than shots and you have not said which you fired at, a short hint beside that choice suggests it; it holds nothing back, and Put this away hides it for that target.
- When GroupLab finds your sheet but no holes on it, it now says so, gives the likely reason, and tells you how to mark the shots by hand, instead of showing an empty result.
- Pressing Set for a caliber while its list of suggestions is open now sets it the first time, instead of failing quietly.
- The zeroing grids now find your shots: before this build GroupLab found the sheet and then refused every hole on it as out of place.
- Choosing a caliber from the suggestions now sets it in one click or with Enter, instead of needing Set pressed twice.
- A scale you set by hand can be set again by tapping the same marks, or changed from the length or rectangle tool, and every figure follows.
- Caliber is spelled caliber everywhere on screen now, including the setup label and the list of cartridges it suggests.
- When GroupLab hits an error and keeps running it now says so, rather than saying it closed unexpectedly, and a report counts repeated errors together.
- With the shot distance entered, each group size now leads with its angle in MOA or your chosen unit, with the size on the paper beneath; a setting puts the size first.

**Under the hood**

- A zeroing grid scanned at 600 dpi now registers and finds its shot once you say which sheet it is; its printed codes can still fail to read on a scan.
- The consent record shipped with the sample now covers what Alan passes on from his testers, and names Unholy for the scan he gave.
- A target sent to the project now carries every part of the photograph's quality score, so the scoring can be tuned from real photographs; sending itself is still switched off.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.99

**2026-09-24**, commit `e84c949`. Nightly.

**What you will notice**

- Settings has a new Sending targets section; sending a target you have analyzed to the project is built but not switched on yet, so for now the section says so and nothing is sent.
- The upload page on grouplab.org now asks whether your photographs are for testing only or may also be published, and a testing only target is never published.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.98

**2026-09-24**, commit `099c270`. Nightly.

**Under the hood**

- The article on why a photo cannot tell you your bullet's size now says what a .22 hole's smaller size could be down to, and the test that would tell.
- GroupLab can now find the printed grid on a commercial gridded target and correct the photograph's perspective and lens from it; it is measured, not yet on a screen.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.97

**2026-09-24**, commit `88dbc25`. Nightly.

**What you will notice**

- A photograph taken more than 40 degrees off square to the sheet is now refused with the angle named, and every photograph keeps how far off square it was and whether it is good, usable or poor.
- With the rectangle scale, Find the paper's edges places the four corners on the paper itself when the sheet stands out from what is behind it.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.96

**2026-09-24**, commit `a70338a`. Nightly.

**What you will notice**

- The Ballistics screen now works out your chance of a hit on a circle, rectangle or IPSC target from your own measured group, first shot and follow-up side by side, with how sure it is and which error is costing you the most hits.
- Words like sigma, CEP, MOA and bull are underlined with dots in GroupLab and on the website; point at one, or tab to it, for a plain explanation, and click for the whole glossary entry.
- The user guide no longer says GroupLab can read several sheets of one load as one group, which it cannot yet; the guides and project page now match what each build does.
- The target library and printing are now one screen, Targets: choose a sheet and everything it takes to print it is beside the list, with no second window.
- The cartridge list shows .22 centerfire, and the target library's families are spelled the same American way as everything else.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.95

**2026-09-24**, commit `dbdb3a3`. Nightly.

**What you will notice**

- Shot coordinates can be exported as a CSV file for a spreadsheet, and imported from other target software's CSV by choosing which columns hold the shots.
- Pinch to zoom now works on a trackpad or touch screen; a touchpad's two finger drag moves the sheet, and Ctrl or Command with a scroll zooms.
- The bulls you fired at can be chosen a whole row or column at a time from one bull.
- Target photographs can now be sent from grouplab.org/targets, and the website's top bar says Send a target. The printed volunteer pack gives the new address.
- Typing a cartridge name in the calibre box now works, so 6.5 Creedmoor gives 0.264 in and GroupLab warns you it is not the .25 calibre; only cartridges two published sources agree on are offered.
- You can now record the paper a target was printed on and what was behind it, two optional choices on the marking screen, because how big a bullet hole looks depends on both.
- On a Mac, Command Z, Shift Command Z and the other shortcuts now use the Command key, and the undo button says what it will undo.
- Naming the bulls you fired at and excluding a shot no longer freeze the window for seconds, and the zero correction now says the distance it is for and what it means for your rifle's own zero distance.
- A build's notes now say only what changed in the application, in whole sentences, and a build that changed nothing in the application is no longer made.
- Naming the right calibre no longer makes GroupLab call good holes possibly two; it judges one hole from two against the other holes on your sheet, and tells you when they are a different size from what the calibre suggests.
- A sheet printed smaller than it should be makes every group read larger, and GroupLab now says so and by how much, instead of wrongly saying the figures were corrected.
- The analysis screen shows the six figures you read off a target and the zero correction in inches, MOA and mil with the clicks to dial; everything else is under Advanced, and the plot is high contrast.
- Every word in the application and on the website now uses American spelling: center, caliber, analyze, color.
- A diagnostics report no longer contains the names of the files you opened, only their type and an anonymous identifier, so a report can be shared without showing what your files are called.
- A scanned target now reports real inches: if the sheet was printed smaller or larger than it should be, the scan measures that and corrects every size, and a photograph says its figures are in the sheet's own inches.
- The Equipment button in the left rail now shows a cartridge instead of a rifle that was too thin to read at that size.
- The calibre, shot distance and rounds fired now sit at the top of the marking panel, marked needed until you answer them or say you do not know.
- The pan tool, which is the one you start with, now also selects a mark you click, and C switches to it next to V for select.
- The analysis screen opens with each judgement as one line, and the reasoning behind it is one click away instead of in the way.
- GroupLab no longer guesses a cartridge from the size of the holes, which can be wrong by a whole calibre; it tells you what the holes measure and asks what you fired.

**Under the hood**

- GroupLab's hole centres on scans are now measured against each hole's edge, and a change that moves them further off fails its checks; which centre to report is waiting on a hand-marked comparison.
- The website's community page now lists the Discord channels and the server's rules, and an article shows a photographed bullet hole whose shadow makes it measure half again the bullet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.94

**2026-09-24**, commit `227917a`. Nightly.

This build has no change to the application; it behaves exactly as nightly 93 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.93

**2026-09-23**, commit `aa8c559`. Nightly.

**What you will notice**

- A sheet your printer shrank still measures correctly, and GroupLab no longer tells you otherwise on the sheet itself or on the print screen. Printing at actual size still matters, for the reason that is actually true.
- The calibre list now offers 0.222 for a rimfire 22, which was missing: the nearest thing it had was the centrefire 0.224, almost one percent too wide.
- A target GroupLab did not print can be measured once you set the scale yourself, and the tour now says so on every screen instead of claiming otherwise.

**Under the hood**

- Every research article on the website now ends with what the numbers mean for you, and none of them names the developer.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.92

**2026-09-23**, commit `57f5a3f`. Nightly.

**What you will notice**

- When the holes on a sheet come out in two clear sizes, GroupLab now measures a hole from the smaller ones and flags the larger ones, instead of measuring nothing and flagging nothing. It still asks you for the calibre.

**Under the hood**

- Anything GroupLab needs from you is written down in a file now rather than asked for in passing, so nothing is lost and nothing waits on an answer.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.91

**2026-09-23**, commit `2d8f229`. Nightly.

**What you will notice**

- GroupLab now publishes Mac builds, one for Apple silicon and one for Intel. Nobody has run either on a real Mac, the download page says so beside each one, and it gives the Terminal command macOS needs before it will open unsigned software.
- A broken or hostile image file that claims to be hundreds of megapixels is now refused with its measured size, instead of being decoded until GroupLab runs out of memory. Real scans are unaffected: the limit is twelve times a 600 dpi letter scan.
- When you run detection again on a sheet, the marks you had already moved or reassigned are kept where you put them instead of being thrown away, and the button tells you how many it will keep.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.84

**2026-09-23**, commit `fcdebac`. Nightly.

**What you will notice**

- The screenshots on grouplab.org now show the current version of GroupLab rather than one from several days ago, and the release notes page keeps itself up to date as each nightly build is published.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.81

**2026-09-23**, commit `2c51788`. Nightly.

This build has no change to the application; it behaves exactly as nightly 78 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.78

**2026-09-22**, commit `aae67d8`. Nightly.

This build has no change to the application; it behaves exactly as nightly 77 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.77

**2026-09-22**, commit `ad41ea1`. Nightly.

This build has no change to the application; it behaves exactly as nightly 76 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.76

**2026-09-22**, commit `f935ab2`. Nightly.

This build has no change to the application; it behaves exactly as nightly 75 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---
## 0.2.0-nightly.75

**2026-09-22**, commit `a82d7f5`. Nightly.

This build has no change to the application; it behaves exactly as nightly 74 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---
## 0.2.0-nightly.74

**2026-09-22**, commit `1ab0b86`. Nightly.

**What you will notice**

- Telling GroupLab which bulls you aimed at now works from the command line too, with the same words the application takes.

**Under the hood**

- The bent sheet fits the markers, not the sheet.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---
## 0.2.0-nightly.73

**2026-09-22**, commit `5f1be30`. Nightly.

**What you will notice**

- Opening a photograph or scan is faster: GroupLab used to read and decode the same file three times before showing it to you, and now reads it once.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---
## 0.2.0-nightly.72

**2026-09-22**, commit `f40260a`. Nightly.

This build has no change to the application; it behaves exactly as nightly 71 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---
## 0.2.0-nightly.71

**2026-09-22**, commit `72afe73`. Nightly.

**What you will notice**

- You can now open a target by dropping the image on the GroupLab window, or by pasting it with Ctrl+V, including a screenshot or an image copied from a browser. A file that turns out not to be an image now says so instead of ending the session.
- You can now say which bull a shot belongs to straight from the shots list, and tick several shots to move them all to one bull in a single step that undoes in one go. Selecting a shot also highlights every review item that is about it.
- Where you have entered a string of velocities, GroupLab now draws them with the mean and spread marked, gives the SD with the range that many shots really pins it to, and says that an extreme spread can only be compared with another string of the same length.
- The Session records screen now draws one load's sessions over time, each with its uncertainty, and says whether the sessions can really tell that the load is getting better or worse.
- When a photograph has more than one target sheet in it, GroupLab now says how many it can see and which one the figures are about, instead of quietly measuring whichever it found first.
- An image that another program has open for a moment, such as a scan your scanner has only just finished writing, now opens after a short wait instead of being refused.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---
## 0.2.0-nightly.66

**2026-09-22**, commit `398f987`. Nightly.

**What you will notice**

- Where you have recorded the velocities for a group, GroupLab now draws each shot's distance from the centre in the order you fired them, and says whether the group really opened up or whether that is what a group of that size looks like anyway.
- The analysis now draws how far your shots spread across and up and down, on one scale, and says plainly whether the shots can tell the two apart or whether the group is only lopsided the way small groups usually are.
- You can now tell GroupLab which bulls you aimed at, by rows, by the same columns of every row, or as a list, and it reads the sheet that way instead of giving each shot to whichever bull it landed nearest. It says back what you told it.
- On a sheet with enough holes, GroupLab now works out what one hole looks like from the sheet itself rather than from the calibre you entered, so a photograph no longer reports most of its holes as possibly two shots. Entering the calibre still helps it find small holes.
- When GroupLab guesses the calibre from the holes, it now offers one of the diameters people actually shoot rather than a raw measurement, with any it cannot tell apart listed beside it, and it picks from a pistol list when your record says pistol. It no longer guesses at all from a photograph, where holes read far wider than they measure.

**Under the hood**

- Saying which bulls were aimed at, and a red I caused.
- The scales held by a test, and a measurement instead of a squint.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.49

**2026-09-22**, commit `b5ea04c`. Nightly.

**What you will notice**

- The ballistics page has an imperial and metric switch, and the numbers in its boxes are converted rather than just relabelled. Compare loads now shows each load's velocity and its spread beside the group.
- New target, on Ctrl+N or from the menu, clears the sheet and starts again, and a sheet with edits you have not saved now asks whether to save or discard them before it goes.
- An update published by a newer build can no longer stop older builds from updating themselves, and the update bar now lists every build you skipped, newest first, with what each one changed.
- GroupLab no longer flags every hole on a sheet as possibly two shots when the calibre does not fit what you were shooting; it asks once whether the calibre is right. It also no longer tells you that you fired a number of rounds you never entered.

**Under the hood**

- Question 38 answered by measuring: a photograph has no hole size factor.

### Known issues

- On a photograph, a stated calibre can still read the holes as larger than they are, because holes photographed in low light measure wider than the same holes scanned. This build asks once rather than flagging every hole, which is the nightly.44 problem fixed; the sizes themselves are addressed in a later build. Leaving the calibre empty on a photograph still gives the best result.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.44

**2026-09-22**, commit `75ff2e8`. Nightly.

**What you will notice**

- Opening a new target no longer carries the last one's calibre, rounds fired or distance over to it, which was flagging every hole on the new sheet as possibly two. There is a button to copy that setup across when you do want it.

### Known issues

- On a photograph, a stated calibre can still flag most of the holes as possibly two shots, because holes photographed in low light read larger than the same holes scanned. Leave the calibre empty on a photograph until this is settled, and GroupLab judges the holes against each other instead.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.43

**2026-09-22**, commit `6545cf2`. Nightly.

**What you will notice**

- Fixed an update that older builds refused as unsigned, which had left them unable to update themselves at all.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.42

**2026-09-22**, commit `6616330`. Nightly.

**What you will notice**

- Compare loads now draws each load's mean radius and sigma with the range it could really be, so you can see at a glance whether the shots can tell two loads apart at all.
- Fixed an update that installed and then did not reopen GroupLab. The installer was bringing it back before it had finished, and it closed again immediately.
- Each build's release notes now list only what changed since the previous build, instead of repeating the whole history every time.

**Under the hood**

- The update bar is the one place that combines versions.

### Known issues

- **This build cannot update older builds.** It carried a field in its update information that builds up to nightly 41 do not know, and those builds refuse it as unsigned. Fixed in nightly 43; anybody stuck on an older build can install the newest by hand from the downloads below.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.37

**2026-09-22**, commit `e551dbb`. Nightly.

**What you will notice**

- The ballistics page now draws the trajectory as a curve against range, with drop, wind drift, velocity and energy each on their own, and your zero marked on it.
- Rifles, barrels and loads now have their own Equipment screen, with a full form for each and earlier values offered as you type, instead of the cramped box with one field that meant two different things.

### Known issues

- **Installs and does not reopen.** Pressing Install and restart updates GroupLab and then leaves it closed, and starting it again by hand reports a crash. The installer was bringing GroupLab back before it had finished writing its files. Fixed in the next build.
- The notes on the release itself still open with the whole history since nightly 18. Fixed in the next build.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.35

**2026-09-22**, commit `5690ded`. Nightly.

**What you will notice**

- The zero correction can now show you where your group landed against where you aimed, with the uncertainty around it, so you can see whether it is worth dialling.
- There is now a Release notes page on grouplab.org listing every build and what changed in it, and the update bar can open it at the version being offered.
- The zero correction no longer has its direction cut off at the edge of the panel on a smaller window.
- Every hole on all six test sheets is now found. A hole the paper tore rather than punched was being refused, and a torn hole was being counted as two shots.
- The installer now shows the GroupLab icon instead of a generic one, in your downloads and on the taskbar while it runs.

### Known issues

- **Installs and does not reopen**, as nightly 37 does. Fixed after 37.
- The notes on the release itself open with the whole history since nightly 18.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.31

**2026-09-21**, commit `85a4ac4`. Nightly.

**What you will notice**

- Where you have not said what you were shooting, GroupLab now reads a likely calibre from the holes and asks you to confirm it before accepting, because knowing it finds holes that would otherwise be refused.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.30

**2026-09-21**, commit `3c6db96`. Nightly.

This build has no change to the application; it behaves exactly as nightly 29 does.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.29

**2026-09-21**, commit `dd57b31`. Nightly.

**What you will notice**

- GroupLab now reads the likely calibre from your holes and asks you to confirm or correct it, because knowing it lets GroupLab find holes it would otherwise refuse.
- The shot distance now has its own yards or metres choice beside it, so you can type it in the unit you think in without changing a setting.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.28

**2026-09-21**, commit `37686b9`. Nightly.

**What you will notice**

- You can now click a hole to edit it, move it with the arrow keys, call it a flyer without dropping it from the group, set its size by hand and leave a note on it.
- Every figure on the analysis page now has a ? beside it explaining what it means and what the number of shots does to it.
- The analysis page can now be switched between inches with MOA and centimetres with mil, and remembers which you chose. Your saved sessions are unchanged either way.
- The analysis page can now show your group's mean radius per 100 yards on a scale, against rules of thumb quoted on a Hornady podcast, with a plain note on how much weight your shot count can carry.
- The zero correction is now shown in MOA, mil, inches and centimetres at once, with the number of clicks to turn where your rifle's scope details are recorded.
- Every figure on the analysis page can now tell you what it means in two or three plain sentences, including what having only a few shots does to it.
- Every edit now shows a short line at the bottom right saying what changed, with an Undo button beside it, instead of changing the sheet silently.
- A sheet where the whole group landed away from where it was aimed is now measured against the bulls you actually shot at, once you tell GroupLab which those were.
- Rifles and loads now keep everything you type about them. Sight height, zero distance, muzzle velocity, ballistic coefficient and the rest were being lost when the records were saved.
- The download is about a third smaller, and the installed application about 128 MB smaller, with no change to what it does.

**Under the hood**

- Native libraries only for the platforms anything runs on.

### Known issues

- This build's notes said GroupLab "now works out where your group actually landed before deciding which bull each shot belongs to". That was not true of this build: the working part was there and nothing on any screen could reach it. Corrected from nightly 30 onwards.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.27

**2026-09-21**, commit `e5887a8`. Nightly.

**Under the hood**

- Holes off the grid are kept, and question 35 says what that costs.
- The real update ran, and found one more defect.
- A hole cut by the scan edge is still a hole.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.26

**2026-09-21**, commit `b089122`. Nightly.

**Under the hood**

- Doubt travels with the number.
- The scan's stated resolution, offered and never applied.
- Where the group actually landed.
- A shortfall is never silent, and the size gate follows the calibre.

### Known issues

- The notes on the release itself are commit subjects and say nothing useful. Fixed from nightly 27.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.25

**2026-09-21**, commit `03c5821`. Nightly.

### Fixed

- **GroupLab can update itself at last.** Every build before this one refused its own update as unsigned, whichever version it was, so it could never install anything.

**If you are on nightly 18 or earlier you have to install this one, or a later one, by hand, once.** After that it updates itself.

### Known issues

- The notes on the release itself are commit subjects and say nothing useful. Fixed from nightly 27.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.18

**2026-09-21**, commit `a5e90de`. Nightly.

**Under the hood**

- Entries 126 and 127: the support address, and saying plainly when work is done.

### Known issues

- **Cannot update itself.** It refuses its own update as unsigned. Install a later build by hand once.
- The notes on the release itself are commit subjects and say nothing useful.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.16

**2026-09-21**, commit `b39b7af`. Nightly.

**Under the hood**

- The published nightly called itself a development build.
- The write-up, question 33, and two states nothing reached.
- GroupLab installs its own updates.

### Known issues

- **Cannot update itself.** It refuses its own update as unsigned. Install a later build by hand once.

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.14

**2026-09-21**, commit `9db6500`. Nightly.

This build has no change to the application; it behaves exactly as nightly 12 does.

### Known issues

- **Calls itself a development build** in Settings, and never looks for an update.
- **Cannot update itself.**

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.2.0-nightly.12

**2026-09-21**, commit `862aab2`. Nightly. The first automatic nightly.

**What you will notice**

- This is the first build GroupLab published for itself. From here on a build appears after every change that passes its tests, and one download link always points at the newest one.
- The target library now fills the window instead of sitting in a corner of it.
- A real scanned sheet is included in the download, so there is something to try GroupLab on straight away.

**Under the hood**

- Everything that reaches outside GroupLab now goes through one door, so a test can never open a browser or start an installer on somebody's machine.
- The key that proves an update really came from GroupLab, and each build checking an update against the key built into itself.

### Known issues

- **Calls itself a development build** in Settings, and never looks for an update.
- **Cannot update itself.**

**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record of what the build was.

---

## 0.1.0

**2026-09-21**, commit `5a4cd07`. The first build anyone could download.

### New

- The Windows installer and zip, and the Linux tarball. Each carries its own .NET runtime, so nothing else has to be installed.

### Known issues

- **Published as a release by mistake.** GroupLab is unreleased, and this is marked a pre-release now.
- **Cannot update itself.** Install a nightly by hand.

This build is deliberately not linked for download. It was published as a release when it should not have been, it cannot update itself, and sending anybody to it now would be sending them to the one build that is a dead end. It is listed here because it happened, not because it is worth installing.
