#!/usr/bin/env python3
"""Every new build to the App Store, iPhone and iPad and the Mac, NOTES-FROM-PLANNING.md entry 513.

Alan, 2026-11-23: "All new builds should be submitted to all of the app stores including the apple app store, play store, and microsoft
store." An Apple-approved build is released by itself, with no word from him each time, and the Mac App Store copy joins now too. Each
run of the testflight workflow (after every nightly and every half hour) moves each platform on by what Apple allows at that moment, and
can be run again at any time without doing anything twice:

1. A version Apple approved and holds for release (PENDING_DEVELOPER_RELEASE) is released.
2. While a version is waiting for review, in review or being released, or any review submission on the platform is with Apple (whatever
   the version's own state reads, 2026-12-06), nothing is changed or submitted on that platform: the newer build waits, and the newest
   waiting build goes in once the review ends. A version counts as turned down only when its review submission shows it rejected. A review in progress is never cancelled by a step; only --withdraw, run by
   hand on Alan's word for one version he names (request 122), takes one out.
3. Otherwise the newest build Apple has processed, from a nightly whose release notes are published (a nightly whose checks fail never
   publishes them), newer than the one live and than any turned down, is put on an App Store version, released automatically once
   approved: the version being prepared or turned down is reused, or a new one is made, named by the build's own version (1.0.N).
4. Its English (U.S.) listing is made complete first: for iPhone and iPad the description carries the sentence about iOS 18 to 25 (entry
   505); a first Mac version takes the iPhone listing's keywords and links, the description in docs/store/apple/mac-description.txt, the
   screenshots in docs/store/apple/mac/ and the review contact of the iPhone version, which is never printed. What's New is the nightly's
   "What you will notice" lines, cut to Apple's limit, on every version after a platform's first.
5. Then it is submitted for App Review. Anything still missing is named and nothing is submitted.

Request 126, 2026-12-10: Apple turned down iPhone 1.0.259 under Guideline 2.3.10 only because its description named Android and other
platforms, and offered to approve it as a bug fix on a reply; the step had already put build 261 into the same submission, and the offer
was lost. So:

6. No text this step sends Apple (the description, keywords, promotional text and What's New, on every platform) names a platform other
   than Apple's: a description that does is replaced by the committed one (docs/store/apple/ios-description.txt or
   mac-description.txt), a keyword that does is dropped, a What's New line that does is left out, and promotional text that does is
   replaced; anything still naming one is named as missing and nothing is submitted.
7. A version Apple's App Review turned down stops its platform: nothing is changed or submitted there, and a line for
   docs/notes/for-alan.md says so, because only Apple's message (which the API does not give) says whether it was the listing alone and
   whether Apple offers to approve it on a reply. Alan replies to Apple first; a newer build goes in only on his word, by
   APP_STORE_REJECTION_READ naming the version ("iPhone 1.0.259"), the testflight workflow's rejection_read.

Age rating, category, privacy answers and export compliance are the app's and its builds' own, set for 1.0 and reused. A version turned
down is said in a line for docs/notes/for-alan.md; Apple's words are in App Store Connect, which the API does not give.

STORE_SUBMISSIONS_PAUSED (a repository variable set to true, or a file of that name at the top of the repository) stops everything here.
Question 121 (b), 2026-12-14: an iPhone and iPad build that compiles GroupLab's own code ahead of time (docs/store/apple/compile-all.json
says which) is never submitted until Alan has tried one from TestFlight on a real device; the newest build without it can still go in.

    python3 scripts/app-store.py --run [--dry-run]   one step for each platform; --dry-run reads only and says what it would do
    python3 scripts/app-store.py --inspect           what App Store Connect holds for each platform, read only, no words of the listing
    python3 scripts/app-store.py --withdraw Mac 1.0.247   Alan's word only: take that one version out of App Review; its build is never
                                                     sent again and the next newer one goes in by the next --run (request 122)
    python3 scripts/app-store.py --self-test         every case against a made-up App Store Connect, no network

The key is the one the nightly uploads with: APPLE_API_ISSUER_ID, APPLE_API_KEY_ID, APPLE_API_KEY_P8. No key, email, phone number or
token is ever printed. The lines are printed and appended to $GITHUB_STEP_SUMMARY when that is set.
"""
from __future__ import annotations

import hashlib
import importlib.util
import json
import os
import re
import sys
import urllib.request
from dataclasses import dataclass, field
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]
STORE_FILES = REPO / "docs" / "store" / "apple"
NOTES = REPO / "docs" / "RELEASE-NOTES.md"
PAUSE = "STORE_SUBMISSIONS_PAUSED"

_spec = importlib.util.spec_from_file_location("testflight", REPO / "scripts" / "testflight.py")
testflight = importlib.util.module_from_spec(_spec)
sys.modules["testflight"] = testflight  # its dataclasses look their module up by name
_spec.loader.exec_module(testflight)
BUNDLE_ID, Refused, VERSION_WORDS = testflight.BUNDLE_ID, testflight.Refused, testflight.VERSION_WORDS

PLATFORMS = {"IOS": "iPhone and iPad", "MAC_OS": "Mac"}
# A platform's review in Apple's hands: nothing more is submitted there until it ends.
BUSY = {"WAITING_FOR_REVIEW", "IN_REVIEW", "WAITING_FOR_EXPORT_COMPLIANCE", "ACCEPTED", "PENDING_APPLE_RELEASE",
        "PROCESSING_FOR_APP_STORE", "PROCESSING_FOR_DISTRIBUTION"}
TURNED_DOWN = {"REJECTED", "METADATA_REJECTED", "INVALID_BINARY"}
# The one version a platform may have that can still be changed and submitted.
EDITABLE = {"PREPARE_FOR_SUBMISSION", "READY_FOR_REVIEW", "DEVELOPER_REJECTED"} | TURNED_DOWN
RELEASED = {"READY_FOR_SALE", "READY_FOR_DISTRIBUTION"}
# A review submission Apple holds: while one exists on a platform, nothing there is changed or submitted, whatever a version's own
# state says (2026-12-06, Mac 1.0.248; requests 121 and 122).
WITH_APPLE = {"WAITING_FOR_REVIEW", "IN_REVIEW", "CANCELING", "COMPLETING"}
# The screenshot sets App Review needs on each platform, and the committed pictures that fill an empty one.
SETS = {"IOS": {"APP_IPHONE_67": "iphone", "APP_IPAD_PRO_3GEN_129": "ipad"}, "MAC_OS": {"APP_DESKTOP": "mac"}}
NEEDED = ("description", "keywords", "supportUrl")
COPIED = ("description", "keywords", "supportUrl", "marketingUrl", "promotionalText")
IOS_FLOOR = "Requires iOS 26 or later. It also installs on iOS 18 to 25, without support."
WHATS_NEW_LIMIT = 4000
COPYRIGHT = "2026 Alan Hayes"
# Request 126: Guideline 2.3.10, "Revise the app's description to remove Android references and non-Apple platform references."
OTHER_PLATFORMS = re.compile(r"\b(android|windows|linux|ubuntu|debian|fedora|flathub|chromebook|chrome ?os|google|play store|microsoft|"
                             r"samsung|huawei|xiaomi|oneplus|motorola|kindle|cross[- ]platform|pcs?)\b", re.I)
CHECKED = ("description", "keywords", "promotionalText", "whatsNew")
PROMOTIONAL = "Measure your shot groups from a photo or scan of a printed target. Free and open source."
DESCRIPTIONS = {"IOS": "ios-description.txt", "MAC_OS": "mac-description.txt"}
REJECTION_READ = "APP_STORE_REJECTION_READ"
# Question 121, answered (b) by Alan on 2026-12-14: iPhone and iPad builds that compile GroupLab's own code ahead of time stay on TestFlight,
# kept from App Review, until he has tried one on a real device and said it is fine (the file says which builds, and his word).
COMPILE_ALL = STORE_FILES / "compile-all.json"


@dataclass
class Build:
    id: str
    number: int
    version: str             # the build's own short version, such as 1.0.242, which the App Store version must carry
    processing: str
    expired: bool = False
    encryption: bool | None = None


@dataclass
class Version:
    id: str
    number: str
    state: str
    created: str = ""
    build: int | None = None
    release_type: str = ""
    copyright: str = ""


@dataclass
class ReviewItem:
    """One version in a review submission that is not complete: the submission's state, the item's, and the version's id."""
    submission: str          # WAITING_FOR_REVIEW, IN_REVIEW, UNRESOLVED_ISSUES, READY_FOR_REVIEW, CANCELING, COMPLETING
    item: str                # READY_FOR_REVIEW, ACCEPTED, APPROVED, REJECTED, REMOVED, or "" for a submission with no items yet
    version: str             # the App Store version's id, or "" for an item that is not a version


class Connect:
    """What a step needs from App Store Connect. The real one talks to Apple; the self-test's keeps everything in memory."""

    def app(self, bundle: str) -> str | None: raise NotImplementedError
    def builds(self, app: str, platform: str) -> list[Build]: raise NotImplementedError
    def versions(self, app: str, platform: str) -> list[Version]: raise NotImplementedError
    def make_version(self, app: str, platform: str, number: str, build: str, copyright: str) -> str: raise NotImplementedError
    def change_version(self, version: str, number: str, build: str) -> None: raise NotImplementedError
    def localization(self, version: str, make: bool = True) -> tuple[str, dict]: raise NotImplementedError
    def change_localization(self, localization: str, fields: dict) -> None: raise NotImplementedError
    def screenshot_counts(self, localization: str) -> dict[str, int]: raise NotImplementedError
    def upload_screenshots(self, localization: str, display: str, files: list[Path]) -> int: raise NotImplementedError
    def review_detail(self, version: str) -> dict | None: raise NotImplementedError
    def make_review_detail(self, version: str, fields: dict) -> None: raise NotImplementedError
    def no_encryption(self, build: str) -> None: raise NotImplementedError
    def submit(self, app: str, platform: str, version: str) -> None: raise NotImplementedError
    def submissions(self, app: str, platform: str) -> list[str]: return []
    def review_items(self, app: str, platform: str) -> list[ReviewItem]: raise NotImplementedError
    def cancel_review(self, app: str, platform: str, version: str) -> bool: raise NotImplementedError
    def release(self, version: str) -> None: raise NotImplementedError


def published(notes: str) -> set[int]:
    """The nightlies whose release notes are published: only a nightly that passed its checks writes them."""
    return {int(n) for n in re.findall(r"^## [^\n]*nightly\.(\d+)\s*$", notes, re.M)}


def whats_new(number: int, notes: str) -> str:
    return apple_only("IOS", "whatsNew", testflight.whats_new(number, notes))[:WHATS_NEW_LIMIT]


def names_other(text: str | None) -> bool:
    """Request 126: whether a text names a platform other than Apple's."""
    return bool(text and OTHER_PLATFORMS.search(text))


def apple_only(platform: str, field: str, text: str) -> str:
    """Request 126: the text with every mention of another platform taken out, by the means that fits the field."""
    if not names_other(text):
        return text
    if field == "keywords":
        return ",".join(k for k in text.split(",") if not names_other(k))
    if field == "whatsNew":
        kept = [line for line in text.split("\n") if not names_other(line)]
        if not any(line.startswith("- ") for line in kept):
            kept.insert(0, "- Fixes and improvements.")
        return "\n".join(kept)
    if field == "description":
        committed = STORE_FILES / DESCRIPTIONS[platform]
        return committed.read_text(encoding="utf-8").strip() if committed.is_file() else text
    return PROMOTIONAL


def read_word(said: str | None) -> tuple[str, str] | None:
    """Alan's word that a rejection was read and a newer build may go in: "iPhone 1.0.259" as (platform, version), or None."""
    parts = (said or "").split()
    platform = WORDS.get(parts[0].lower()) if len(parts) == 2 else None
    return (platform, parts[1]) if platform else None


def paused() -> bool:
    return os.environ.get(PAUSE, "").strip().lower() in ("true", "1", "yes") or (REPO / PAUSE).exists()


def compile_all_hold() -> dict:
    """Question 121: which iPhone and iPad builds compile GroupLab's own code ahead of time, and whether Alan has tried one yet."""
    return json.loads(COMPILE_ALL.read_text(encoding="utf-8")) if COMPILE_ALL.is_file() else {}


def kept_for_a_try(platform: str, number: int, hold: dict) -> bool:
    """Question 121: whether this build waits on TestFlight for Alan's try on a real iPhone or iPad before it may go to App Review."""
    start, through = hold.get("compiled_from"), hold.get("compiled_through")
    return (platform == "IOS" and start is not None and hold.get("tried") is None and number >= start
            and (through is None or number <= through))


def newest(versions: list[Version], states: set[str]) -> Version | None:
    return next((v for v in sorted(versions, key=lambda v: v.created, reverse=True) if v.state in states), None)


def step(store: Connect, platform: str, notes: str, dry_run: bool = False, read: tuple[str, str] | None = None,
         hold: dict | None = None) -> tuple[list[str], str | None]:
    """One step for one platform. Returns the lines for the summary and, where Alan should know, the line for docs/notes/for-alan.md."""
    kept: list[int] = []
    lines, alan = _step(store, platform, notes, dry_run, read, compile_all_hold() if hold is None else hold, kept)
    if kept:
        lines.append(f"App Store, {PLATFORMS[platform]}: build {kept[0]}{f' and {len(kept) - 1} older' if len(kept) > 1 else ''} stay on "
                     "TestFlight only: they compile GroupLab's own code ahead of time, and none goes to App Review until Alan has tried one "
                     f"on a real iPhone or iPad and said it is fine (question 121, {COMPILE_ALL.name}).")
    return lines, alan


def _step(store: Connect, platform: str, notes: str, dry_run: bool, read: tuple[str, str] | None, hold: dict, kept: list[int]
          ) -> tuple[list[str], str | None]:
    name = f"App Store, {PLATFORMS[platform]}"
    would = "would be " if dry_run else ""
    app = store.app(BUNDLE_ID)
    if app is None:
        return [f"{name}: App Store Connect has no app {BUNDLE_ID}; nothing was submitted."], None
    versions = store.versions(app, platform)
    held = newest(versions, {"PENDING_DEVELOPER_RELEASE"})
    if held:
        if not dry_run:
            store.release(held.id)
        return [f"{name}: version {held.number} (build {held.build}) was approved and {would}released now (entry 513: an approved build "
                "is released by itself)."], None
    busy = newest(versions, BUSY)
    ready = sorted((b for b in store.builds(app, platform) if b.processing == "VALID" and not b.expired and b.number in published(notes)),
                   key=lambda b: b.number, reverse=True)
    kept += [b.number for b in ready if kept_for_a_try(platform, b.number, hold)]
    ready = [b for b in ready if b.number not in kept]
    candidate = ready[0] if ready else None
    if busy:
        waiting = f"; build {candidate.number} waits until the review ends" if candidate and candidate.number != busy.build else ""
        return [f"{name}: version {busy.number} (build {busy.build}) is {VERSION_WORDS.get(busy.state, busy.state.lower())}{waiting}."], None
    # 2026-12-06, Alan: Mac 1.0.248 was never turned down. At 15:20 UTC on 5 December this step read its version in a turned-down state
    # while its 26 November submission was still Apple's, moved the version to build 252, submitted it, and the 248 submission shows
    # "Removed" with no message from Apple. So a version's state alone decides nothing: while a review submission on the platform is
    # with Apple, nothing is changed or submitted, and a rejection counts only when a submission Apple answered shows its item
    # REJECTED. A submission in review is removed or replaced only on Alan's word (requests 121 and 122: --withdraw).
    items = store.review_items(app, platform)
    named = {v.id: v for v in versions}
    pending = next((i for i in items if i.submission in WITH_APPLE and i.item != "REMOVED"), None)
    if pending:
        v = named.get(pending.version)
        held_by = f"version {v.number} (build {v.build})" if v else "a review submission"
        read = f"; App Store Connect reads the version itself as {v.state}" if v and v.state not in BUSY else ""
        waiting = f"; build {candidate.number} waits until the review ends" if candidate and (not v or candidate.number != v.build) else ""
        return [f"{name}: {held_by} is with App Review (its submission is {pending.submission.replace('_', ' ').lower()}){read}{waiting}; "
                "nothing is changed or submitted while it is."], None
    live = newest(versions, RELEASED)
    editable = newest(versions, EDITABLE)
    down = editable if editable and editable.state in TURNED_DOWN else None
    if down and not any(i.version == down.id and i.item == "REJECTED" and i.submission == "UNRESOLVED_ISSUES" for i in items):
        alan = (f"App Store Connect reads GroupLab for {PLATFORMS[platform]} {down.number} (build {down.build}) as {down.state}, but no "
                "review submission shows App Review turned it down, so nothing was changed or submitted; it waits for Alan's word "
                "(requests 121 and 122).")
        return [f"{name}: {alan}"], alan
    # Request 121: a submission taken back from review (DEVELOPER_REJECTED) was taken back for a reason, as Mac 1.0.247 was for crashing
    # inside the sandbox, so its build is not sent again either; the next newer build goes in its place.
    withdrawn = editable if editable and editable.state == "DEVELOPER_REJECTED" else None
    floor = max((live.build or 0) if live else 0, (down.build or 0) if down else 0, (withdrawn.build or 0) if withdrawn else 0)
    # Entry 516 section 2: a rejection is said for Alan whether or not a newer build is ready to go in its place; before, a newer build
    # went straight in and the rejection was said nowhere.
    turned = (f"Apple's App Review turned down GroupLab for {PLATFORMS[platform]} {down.number} (build {down.build}); its review "
              f"submission shows it rejected ({down.state}). Apple's words "
              "are under App Review in App Store Connect; ") if down else None
    # Request 126: a rejection stops the platform until Alan has read Apple's message and, where Apple offers it, replied: a new build
    # put into the same submission loses Apple's offer to approve a listing-only issue as a bug fix, as 1.0.259's was lost.
    if down and read != (platform, down.number):
        word = "Mac" if platform == "MAC_OS" else "iPhone"
        alan = (f"Apple's App Review turned down GroupLab for {PLATFORMS[platform]} {down.number} (build {down.build}) ({down.state}). "
                "Nothing was changed or submitted, so it can still be answered: read Apple's message under App Review in App Store Connect "
                "and, if Apple offers to approve it as a bug fix or the issue is only the listing, reply to Apple there first. A newer build "
                f"goes in only on your word: \"put the next build in for {word} {down.number}\" (request 126).")
        return [f"{name}: {alan}"], alan
    if candidate is None or candidate.number <= floor:
        lines = [f"{name}: nothing newer to submit; on the App Store: {'version ' + live.number if live else 'nothing yet'}."]
        alan = turned + "the next nightly's build is submitted in its place." if turned else None
        if alan:
            lines.append(alan)
        return lines, alan
    build = candidate
    if dry_run:
        how = f"version {editable.number} ({editable.state.lower()}) reused" if editable else "a new version made"
        return [f"{name}: build {build.number} would be submitted as version {build.version}, released once approved; {how}."], None
    if editable:
        store.change_version(editable.id, build.version, build.id)
        version = editable.id
    else:
        source = newest(store.versions(app, "IOS"), RELEASED)
        version = store.make_version(app, platform, build.version, build.id, (source.copyright if source else "") or COPYRIGHT)
    missing = complete(store, app, platform, version, build, notes, first=live is None)
    if missing:
        alan = (f"GroupLab for {PLATFORMS[platform]} build {build.number} is on App Store version {build.version} but was not submitted: "
                f"{'; '.join(missing)}.")
        return [f"{name}: {alan}"], alan
    if build.encryption is None:
        store.no_encryption(build.id)
    store.submit(app, platform, version)
    alan = turned + f"build {build.number} was submitted in its place." if turned else None
    return ([f"{name}: build {build.number} submitted for App Review as version {build.version}, released by itself once approved."]
            + ([alan] if alan else [])), alan


WORDS = {"mac": "MAC_OS", "macos": "MAC_OS", "mac_os": "MAC_OS", "iphone": "IOS", "ipad": "IOS", "ios": "IOS"}


def withdraw(store: Connect, said: str, number: str) -> tuple[list[str], bool]:
    """Request 122: one version, named by Alan, taken out of App Review. Returns the lines and whether it was taken out.

    Only the exact version number on the platform named, and only while it waits for or is in review; anything else changes nothing."""
    platform = WORDS.get(said.strip().lower())
    if platform is None or not re.fullmatch(r"\d+\.\d+(\.\d+)?", number.strip()):
        return [f"App Store: '{said} {number}' names no platform and version (say 'Mac 1.0.247' or 'iPhone 1.0.250'); nothing was changed."], False
    name = f"App Store, {PLATFORMS[platform]}"
    app = store.app(BUNDLE_ID)
    version = next((v for v in store.versions(app, platform) if v.number == number.strip()), None) if app else None
    if version is None:
        return [f"{name}: there is no version {number}; nothing was changed."], False
    if version.state not in {"WAITING_FOR_REVIEW", "IN_REVIEW"}:
        return [f"{name}: version {number} (build {version.build}) is {VERSION_WORDS.get(version.state, version.state.lower())}, not in "
                "review, so nothing was taken out."], False
    if not store.cancel_review(app, platform, version.id):
        return [f"{name}: no review submission holding version {number} was found; nothing was changed."], False
    return [f"{name}: version {number} (build {version.build}) was taken out of App Review on Alan's word (request 122); its build is "
            "not sent again, and the next newer build goes in by the next run."], True


def complete(store: Connect, app: str, platform: str, version: str, build: Build, notes: str, first: bool) -> list[str]:
    """The version's English listing, screenshots and review contact made whole where they can be; returns what is still missing."""
    localization, fields = store.localization(version)
    reference = newest(store.versions(app, "IOS"), RELEASED)
    ref_fields = store.localization(reference.id)[1] if reference and reference.id != version else {}
    change = {k: ref_fields[k] for k in COPIED if not fields.get(k) and ref_fields.get(k)}
    if platform == "MAC_OS":
        mac = STORE_FILES / "mac-description.txt"
        if not fields.get("description") and mac.is_file():
            change["description"] = mac.read_text(encoding="utf-8").strip()
    # Request 126: nothing sent names another platform, whether carried over, committed or already on the version.
    for key in CHECKED:
        value = change.get(key, fields.get(key) or "")
        if names_other(value):
            change[key] = apple_only(platform, key, value)
    description = change.get("description", fields.get("description") or "")
    if platform == "IOS" and description and "installs on iOS 18 to 25" not in description:
        change["description"] = description.rstrip() + "\n\n" + IOS_FLOOR
    if not first:
        change["whatsNew"] = whats_new(build.number, notes)
    if change:
        store.change_localization(localization, change)
        fields = {**fields, **change}
    missing = [f"no {k} in its English listing" for k in NEEDED if not fields.get(k)]
    missing += [f"its {k} names a platform other than Apple's (Guideline 2.3.10, request 126)" for k in CHECKED if names_other(fields.get(k))]
    counts = store.screenshot_counts(localization)
    for display, folder in SETS[platform].items():
        if counts.get(display):
            continue
        files = sorted((STORE_FILES / folder).glob("[0-9][0-9]-*.png"))
        if not files or not store.upload_screenshots(localization, display, files):
            missing.append(f"no {display} screenshots")
    if store.review_detail(version) is None:
        source = store.review_detail(reference.id) if reference and reference.id != version else None
        if source:
            store.make_review_detail(version, source)
        else:
            missing.append("no App Review contact")
    return missing


def inspect(store: Connect, notes: str) -> list[str]:
    """What App Store Connect holds, read only: states, builds, which listing fields are filled (never their words), screenshot counts."""
    app = store.app(BUNDLE_ID)
    if app is None:
        return [f"App Store Connect has no app {BUNDLE_ID}."]
    lines = []
    ready = published(notes)
    for platform, called in PLATFORMS.items():
        builds = store.builds(app, platform)
        good = [b for b in builds if b.processing == "VALID" and not b.expired]
        lines.append(f"{called}: {len(builds)} builds, newest processed {good[0].number if good else 'none'} (version "
                     f"{good[0].version if good else '-'}, export answer {good[0].encryption if good else '-'}), newest with published notes "
                     f"{next((b.number for b in good if b.number in ready), 'none')}")
        for v in sorted(store.versions(app, platform), key=lambda v: v.created, reverse=True)[:4]:
            localization, fields = store.localization(v.id, make=False)
            filled = ", ".join(k for k in COPIED + ("whatsNew",) if fields.get(k)) or "nothing"
            counts = store.screenshot_counts(localization) if localization else {}
            lines.append(f"  version {v.number} {v.state} build {v.build} release {v.release_type or '-'}; English listing: {filled}; "
                         f"screenshots: {', '.join(f'{k} {n}' for k, n in sorted(counts.items())) or 'none'}; review contact: "
                         f"{'yes' if store.review_detail(v.id) else 'no'}")
        for s in store.submissions(app, platform):
            lines.append(f"  review submission {s}")
    return lines


class Apple(testflight.Apple, Connect):
    """App Store Connect's own API, signed with the key the nightly already uses to upload."""

    def builds(self, app, platform):
        answer = self.call("GET", f"/v1/builds?filter[app]={app}&filter[preReleaseVersion.platform]={platform}"
                                  "&sort=-uploadedDate&limit=50&include=preReleaseVersion")
        short = {p["id"]: p["attributes"].get("version", "") for p in answer.get("included", []) if p.get("type") == "preReleaseVersions"}
        found = []
        for b in answer.get("data", []):
            a = b["attributes"]
            pre = ((b.get("relationships") or {}).get("preReleaseVersion") or {}).get("data") or {}
            found.append(Build(b["id"], int(re.sub(r"\D", "", a.get("version", "0")) or 0), short.get(pre.get("id", ""), ""),
                               a.get("processingState", ""), a.get("expired", False), a.get("usesNonExemptEncryption")))
        return sorted(found, key=lambda b: b.number, reverse=True)

    def versions(self, app, platform):
        answer = self.call("GET", f"/v1/apps/{app}/appStoreVersions?filter[platform]={platform}&include=build&limit=20")
        builds = {b["id"]: b["attributes"].get("version", "") for b in answer.get("included", []) if b.get("type") == "builds"}
        found = []
        for v in answer.get("data", []):
            a = v["attributes"]
            link = ((v.get("relationships") or {}).get("build") or {}).get("data") or {}
            number = re.sub(r"\D", "", builds.get(link.get("id", ""), ""))
            found.append(Version(v["id"], a.get("versionString", ""), a.get("appVersionState") or a.get("appStoreState") or "",
                                 a.get("createdDate", ""), int(number) if number else None, a.get("releaseType") or "", a.get("copyright") or ""))
        return found

    def make_version(self, app, platform, number, build, copyright):
        made = self.call("POST", "/v1/appStoreVersions", {"data": {
            "type": "appStoreVersions",
            "attributes": {"platform": platform, "versionString": number, "releaseType": "AFTER_APPROVAL", "copyright": copyright},
            "relationships": {"app": {"data": {"type": "apps", "id": app}}, "build": {"data": {"type": "builds", "id": build}}}}})
        return made["data"]["id"]

    def change_version(self, version, number, build):
        self.call("PATCH", f"/v1/appStoreVersions/{version}", {"data": {"type": "appStoreVersions", "id": version,
                  "attributes": {"versionString": number, "releaseType": "AFTER_APPROVAL"}}})
        self.call("PATCH", f"/v1/appStoreVersions/{version}/relationships/build", {"data": {"type": "builds", "id": build}})

    def localization(self, version, make=True):
        found = self.call("GET", f"/v1/appStoreVersions/{version}/appStoreVersionLocalizations").get("data", [])
        english = next((l for l in found if l["attributes"].get("locale") == "en-US"), None)
        if english is None and not make:
            return "", {}
        if english is None:
            made = self.call("POST", "/v1/appStoreVersionLocalizations", {"data": {"type": "appStoreVersionLocalizations",
                             "attributes": {"locale": "en-US"},
                             "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": version}}}}})
            english = made["data"]
        return english["id"], dict(english.get("attributes") or {})

    def change_localization(self, localization, fields):
        self.call("PATCH", f"/v1/appStoreVersionLocalizations/{localization}",
                  {"data": {"type": "appStoreVersionLocalizations", "id": localization, "attributes": fields}})

    def screenshot_counts(self, localization):
        sets = self.call("GET", f"/v1/appStoreVersionLocalizations/{localization}/appScreenshotSets?include=appScreenshots&limit=50")
        return {s["attributes"]["screenshotDisplayType"]: len(((s.get("relationships") or {}).get("appScreenshots") or {}).get("data") or [])
                for s in sets.get("data", [])}

    def upload_screenshots(self, localization, display, files):
        sets = self.call("GET", f"/v1/appStoreVersionLocalizations/{localization}/appScreenshotSets?limit=50").get("data", [])
        chosen = next((s["id"] for s in sets if s["attributes"]["screenshotDisplayType"] == display), None)
        if chosen is None:
            chosen = self.call("POST", "/v1/appScreenshotSets", {"data": {"type": "appScreenshotSets",
                               "attributes": {"screenshotDisplayType": display},
                               "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations",
                                                                                          "id": localization}}}}})["data"]["id"]
        ids = []
        for path in files:
            data = path.read_bytes()
            made = self.call("POST", "/v1/appScreenshots", {"data": {"type": "appScreenshots",
                             "attributes": {"fileName": path.name, "fileSize": len(data)},
                             "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": chosen}}}}})["data"]
            for part in made["attributes"]["uploadOperations"]:
                headers = {h["name"]: h["value"] for h in part.get("requestHeaders", [])}
                put = urllib.request.Request(part["url"], method="PUT", data=data[part["offset"]:part["offset"] + part["length"]], headers=headers)
                with urllib.request.urlopen(put, timeout=300) as answer:
                    answer.read()
            self.call("PATCH", f"/v1/appScreenshots/{made['id']}", {"data": {"type": "appScreenshots", "id": made["id"],
                      "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})
            ids.append(made["id"])
        self.call("PATCH", f"/v1/appScreenshotSets/{chosen}/relationships/appScreenshots",
                  {"data": [{"type": "appScreenshots", "id": i} for i in ids]})
        return len(ids)

    def review_detail(self, version):
        try:
            data = self.call("GET", f"/v1/appStoreVersions/{version}/appStoreReviewDetail").get("data")
        except Refused as said:
            if str(said).startswith("404"):
                return None
            raise
        if not data:
            return None
        keep = ("contactFirstName", "contactLastName", "contactPhone", "contactEmail", "demoAccountRequired", "notes")
        return {k: v for k, v in (data.get("attributes") or {}).items() if k in keep and v is not None}

    def make_review_detail(self, version, fields):
        self.call("POST", "/v1/appStoreReviewDetails", {"data": {"type": "appStoreReviewDetails", "attributes": fields,
                  "relationships": {"appStoreVersion": {"data": {"type": "appStoreVersions", "id": version}}}}})

    def submissions(self, app, platform):
        """Entry 516 section 2: the platform's newest review submissions, each with its state and its items' states and versions."""
        said = []
        for s in self.call("GET", f"/v1/reviewSubmissions?filter[app]={app}&filter[platform]={platform}&limit=5").get("data", []):
            a = s.get("attributes") or {}
            answer = self.call("GET", f"/v1/reviewSubmissions/{s['id']}/items?include=appStoreVersion&limit=20")
            numbers = {v["id"]: (v.get("attributes") or {}).get("versionString", "") for v in answer.get("included", [])}
            items = [f"{(i.get('attributes') or {}).get('state', '?')} "
                     f"{numbers.get((((i.get('relationships') or {}).get('appStoreVersion') or {}).get('data') or {}).get('id'), 'not a version')}"
                     for i in answer.get("data", [])]
            said.append(f"{a.get('state', '?')} {(a.get('submittedDate') or '')[:10] or 'not submitted'}: {', '.join(items) or 'no items'}")
        return said

    def review_items(self, app, platform):
        """Every review submission on the platform that is not complete, one line per version in it (an empty one as one line)."""
        found = []
        for s in self.call("GET", f"/v1/reviewSubmissions?filter[app]={app}&filter[platform]={platform}&filter[state]="
                                  "READY_FOR_REVIEW,WAITING_FOR_REVIEW,IN_REVIEW,UNRESOLVED_ISSUES,CANCELING,COMPLETING&limit=20").get("data", []):
            state = (s.get("attributes") or {}).get("state", "")
            items = self.call("GET", f"/v1/reviewSubmissions/{s['id']}/items?include=appStoreVersion&limit=50").get("data", [])
            for i in items:
                linked = (((i.get("relationships") or {}).get("appStoreVersion") or {}).get("data") or {}).get("id") or ""
                found.append(ReviewItem(state, (i.get("attributes") or {}).get("state", ""), linked))
            if not items:
                found.append(ReviewItem(state, "", ""))
        return found

    def cancel_review(self, app, platform, version):
        """Request 122: the review submission holding this version, while Apple has it, is cancelled. Nothing else is touched."""
        for s in self.call("GET", f"/v1/reviewSubmissions?filter[app]={app}&filter[platform]={platform}"
                                  "&filter[state]=WAITING_FOR_REVIEW,IN_REVIEW&limit=10").get("data", []):
            items = self.call("GET", f"/v1/reviewSubmissions/{s['id']}/items?include=appStoreVersion&limit=50").get("data", [])
            if any((((i.get("relationships") or {}).get("appStoreVersion") or {}).get("data") or {}).get("id") == version for i in items):
                self.call("PATCH", f"/v1/reviewSubmissions/{s['id']}",
                          {"data": {"type": "reviewSubmissions", "id": s["id"], "attributes": {"canceled": True}}})
                return True
        return False

    def submit(self, app, platform, version):
        open_ = self.call("GET", f"/v1/reviewSubmissions?filter[app]={app}&filter[platform]={platform}"
                                 "&filter[state]=READY_FOR_REVIEW,UNRESOLVED_ISSUES&limit=10").get("data", [])
        if open_:
            submission = open_[0]["id"]
            items = self.call("GET", f"/v1/reviewSubmissions/{submission}/items?include=appStoreVersion&limit=50").get("data", [])
            held = {((i.get("relationships") or {}).get("appStoreVersion") or {}).get("data", {}).get("id") for i in items}
            # Entry 516 section 2: after a rejection the submission waits with "unresolved issues" and its item for the version stays
            # REJECTED, and Apple refuses to take that submission for review again ("409 This resource cannot be reviewed") until the
            # item is marked resolved, which is what "Resubmit to App Review" does in App Store Connect. If Apple will not take it as
            # resolved, the refusal goes up and the submission is left as it is: since 2026-12-06 (Mac 1.0.248) nothing here cancels
            # or replaces a submission; only --withdraw does, on Alan's word (requests 121 and 122).
            for i in items:
                linked = (((i.get("relationships") or {}).get("appStoreVersion") or {}).get("data") or {}).get("id")
                if linked == version and (i.get("attributes") or {}).get("state") == "REJECTED":
                    self.call("PATCH", f"/v1/reviewSubmissionItems/{i['id']}",
                              {"data": {"type": "reviewSubmissionItems", "id": i["id"], "attributes": {"resolved": True}}})
                    break
        if not open_:
            submission = self.call("POST", "/v1/reviewSubmissions", {"data": {"type": "reviewSubmissions", "attributes": {"platform": platform},
                                   "relationships": {"app": {"data": {"type": "apps", "id": app}}}}})["data"]["id"]
            held = set()
        if version not in held:
            self.call("POST", "/v1/reviewSubmissionItems", {"data": {"type": "reviewSubmissionItems", "relationships": {
                "reviewSubmission": {"data": {"type": "reviewSubmissions", "id": submission}},
                "appStoreVersion": {"data": {"type": "appStoreVersions", "id": version}}}}})
        self.call("PATCH", f"/v1/reviewSubmissions/{submission}",
                  {"data": {"type": "reviewSubmissions", "id": submission, "attributes": {"submitted": True}}})


@dataclass
class Pretend(Connect):
    """A made-up App Store Connect for the self-test."""
    builds_: dict[str, list[Build]] = field(default_factory=dict)
    versions_: dict[str, list[Version]] = field(default_factory=dict)
    texts: dict[str, dict] = field(default_factory=dict)
    shots: dict[str, dict[str, int]] = field(default_factory=dict)
    details: dict[str, dict] = field(default_factory=dict)
    submitted: list[str] = field(default_factory=list)
    released: list[str] = field(default_factory=list)
    uploaded: list[tuple[str, int]] = field(default_factory=list)
    writes: int = 0
    review_: dict[str, tuple[str, str]] = field(default_factory=dict)   # a version's submission and item states, set by a case

    def review_items(self, app, platform):
        found = []
        for v in self.versions_.get(platform, []):
            if v.id in self.review_:
                submission, item = self.review_[v.id]
            elif v.id in self.submitted:
                submission, item = {"WAITING_FOR_REVIEW": ("WAITING_FOR_REVIEW", "READY_FOR_REVIEW"),
                                    "IN_REVIEW": ("IN_REVIEW", "READY_FOR_REVIEW"),
                                    "REJECTED": ("UNRESOLVED_ISSUES", "REJECTED"),
                                    "METADATA_REJECTED": ("UNRESOLVED_ISSUES", "REJECTED")}.get(v.state, ("COMPLETE", "APPROVED"))
            else:
                continue
            if submission != "COMPLETE":
                found.append(ReviewItem(submission, item, v.id))
        return found

    def app(self, bundle): return "app" if bundle == BUNDLE_ID else None
    def builds(self, app, platform): return list(self.builds_.get(platform, []))
    def versions(self, app, platform): return list(self.versions_.get(platform, []))

    def make_version(self, app, platform, number, build, copyright):
        self.writes += 1
        made = Version(f"v{platform}{number}", number, "PREPARE_FOR_SUBMISSION", "9999", self.number_of(build), "AFTER_APPROVAL", copyright)
        self.versions_.setdefault(platform, []).append(made)
        return made.id

    def number_of(self, build):
        return next(b.number for bs in self.builds_.values() for b in bs if b.id == build)

    def change_version(self, version, number, build):
        self.writes += 1
        v = self.find(version)
        v.number, v.build, v.release_type = number, self.number_of(build), "AFTER_APPROVAL"

    def find(self, version):
        return next(v for vs in self.versions_.values() for v in vs if v.id == version)

    def localization(self, version, make=True): return "l" + version, dict(self.texts.get("l" + version, {}))

    def change_localization(self, localization, fields):
        self.writes += 1
        self.texts.setdefault(localization, {}).update(fields)

    def screenshot_counts(self, localization): return dict(self.shots.get(localization, {}))

    def upload_screenshots(self, localization, display, files):
        self.writes += 1
        self.shots.setdefault(localization, {})[display] = len(files)
        self.uploaded.append((display, len(files)))
        return len(files)

    def review_detail(self, version): return self.details.get(version)

    def make_review_detail(self, version, fields):
        self.writes += 1
        self.details[version] = dict(fields)

    def no_encryption(self, build): self.writes += 1

    def submit(self, app, platform, version):
        self.writes += 1
        self.review_.pop(version, None)
        self.find(version).state = "WAITING_FOR_REVIEW"
        self.submitted.append(version)

    def release(self, version):
        self.writes += 1
        self.find(version).state = "PROCESSING_FOR_DISTRIBUTION"
        self.released.append(version)

    def cancel_review(self, app, platform, version):
        self.writes += 1
        self.find(version).state = "DEVELOPER_REJECTED"
        return True


def self_test() -> int:
    failures: list[str] = []

    def expect(what: str, ok: bool, detail: object = "") -> None:
        if not ok:
            failures.append(f"{what}: {detail}")

    notes = ("## 1.0.0-nightly.243\n\n**What you will notice**\n\n- The square prints a set's place.\n\n"
             "## 1.0.0-nightly.242\n\n**What you will notice**\n\n- Something you can see.\n\n## 1.0.0-nightly.226\n")
    listing = {"description": "GroupLab measures a group.", "keywords": "group size", "supportUrl": "https://grouplab.org/support/",
               "marketingUrl": "https://grouplab.org/", "promotionalText": "Free."}
    contact = {"contactFirstName": "A", "contactLastName": "H", "contactPhone": "+1 000", "contactEmail": "x@example.org", "notes": "demo"}

    def world() -> Pretend:
        p = Pretend()
        p.builds_ = {"IOS": [Build("b244", 244, "1.0.244", "VALID"), Build("b242", 242, "1.0.242", "VALID", encryption=False),
                             Build("b226", 226, "1.0", "VALID")],
                     "MAC_OS": [Build("m242", 242, "1.0.242", "VALID")]}
        p.versions_ = {"IOS": [Version("v1", "1.0", "READY_FOR_DISTRIBUTION", "2026-11-15", 226, "MANUAL", "2026 Alan Hayes")], "MAC_OS": []}
        p.texts = {"lv1": dict(listing)}
        p.shots = {"lv1": {"APP_IPHONE_67": 7, "APP_IPAD_PRO_3GEN_129": 7}}
        p.details = {"v1": dict(contact)}
        return p

    # iPhone and iPad: a new version for the newest build with published notes (244 has none: its nightly did not publish).
    p = world()
    before = p.writes
    lines, _ = step(p, "IOS", notes, dry_run=True)
    expect("a dry run changes nothing", p.writes == before and "would be submitted as version 1.0.242" in lines[0], lines)
    lines, alan = step(p, "IOS", notes)
    made = p.versions_["IOS"][-1]
    expect("the newest build from a published nightly is submitted", p.submitted == [made.id] and made.build == 242
           and made.number == "1.0.242" and made.release_type == "AFTER_APPROVAL", (lines, made))
    expect("a build whose nightly published no notes is never submitted", all(v.build != 244 for v in p.versions_["IOS"]))
    text = p.texts["l" + made.id]
    expect("the listing is carried over, with the iOS 18 sentence", text["description"].endswith(IOS_FLOOR) and text["keywords"] == "group size")
    expect("What's New is the nightly's noticed lines", "Something you can see." in text.get("whatsNew", ""), text)
    expect("the review contact is carried over", p.details.get(made.id) == contact)
    expect("the copyright is the released version's", made.copyright == "2026 Alan Hayes")
    # A version in review holds the newer build back, and nothing is cancelled.
    notes2 = "## 1.0.0-nightly.244\n\n**What you will notice**\n\n- Newer.\n\n" + notes
    lines, _ = step(p, "IOS", notes2)
    expect("a review in progress makes the newer build wait", "build 244 waits until the review ends" in lines[0]
           and len(p.submitted) == 1, lines)
    # Approved and held for release: released by itself.
    made.state = "PENDING_DEVELOPER_RELEASE"
    lines, _ = step(p, "IOS", notes2)
    expect("an approved version is released by itself", p.released == [made.id], lines)
    made.state = "READY_FOR_DISTRIBUTION"
    lines, _ = step(p, "IOS", notes2)
    newer = p.versions_["IOS"][-1]
    expect("after the release, the waiting build goes in on a new version", newer.build == 244 and newer.state == "WAITING_FOR_REVIEW"
           and p.texts["l" + newer.id]["description"].count(IOS_FLOOR) == 1, lines)
    # Turned down: said for Alan; the same build is not sent again, and the next build reuses the version.
    newer.state = "REJECTED"
    lines, alan = step(p, "IOS", notes2)
    expect("a rejection is said for Alan and nothing is resubmitted with the same build", alan and "turned down" in alan
           and p.submitted.count(newer.id) == 1, lines)
    p.builds_["IOS"].insert(0, Build("b245", 245, "1.0.245", "VALID"))
    notes3 = "## 1.0.0-nightly.245\n\n**What you will notice**\n\n- Fixed.\n\n" + notes2
    # Request 126: with a newer build ready, a rejection still stops the platform until Alan's word, so Apple can be answered first.
    before = p.writes
    lines, alan = step(p, "IOS", notes3)
    expect("a rejection stops the platform, changing nothing", p.writes == before and newer.build == 244 and alan
           and "turned down" in alan and "reply to Apple" in alan and "iPhone 1.0.244" in alan, (lines, alan))
    lines, _ = step(p, "IOS", notes3, read=("IOS", "1.0.243"))
    expect("a word for another version moves nothing", p.writes == before and newer.build == 244, lines)
    lines, _ = step(p, "IOS", notes3, read=read_word("iPhone 1.0.244"))
    expect("the next build reuses the turned-down version", newer.build == 245 and newer.number == "1.0.245"
           and newer.state == "WAITING_FOR_REVIEW" and p.submitted.count(newer.id) == 2, (lines, newer))
    # Entry 516 section 2: turned down with a newer build already waiting: the rejection is still said, and the newer build goes in.
    newer.state = "REJECTED"
    p.builds_["IOS"].insert(0, Build("b246", 246, "1.0.246", "VALID"))
    notes4 = "## 1.0.0-nightly.246\n\n**What you will notice**\n\n- Fixed.\n\n" + notes3
    lines, alan = step(p, "IOS", notes4, read=read_word("ipad 1.0.245"))
    expect("a rejection is said even when a newer build replaces it", alan and "turned down" in alan and "build 246 was submitted" in alan
           and newer.build == 246 and newer.state == "WAITING_FOR_REVIEW", (lines, alan))
    expect("a refusal says where the newest version stands", "is waiting for review" in standing(p, "IOS"), standing(p, "IOS"))
    # Request 121: a review taken back is not resubmitted with the same build; the next build goes in its place.
    newer.state = "DEVELOPER_REJECTED"
    lines, _ = step(p, "IOS", notes4)
    expect("a withdrawn build is not sent again", newer.build == 246 and newer.state == "DEVELOPER_REJECTED", lines)
    p.builds_["IOS"].insert(0, Build("b247", 247, "1.0.247", "VALID"))
    notes5 = "## 1.0.0-nightly.247\n\n**What you will notice**\n\n- Fixed.\n\n" + notes4
    lines, _ = step(p, "IOS", notes5)
    expect("the next build replaces a withdrawn one", newer.build == 247 and newer.state == "WAITING_FOR_REVIEW", lines)
    # Request 122: Alan's named version taken out of review; nothing else is, and the next build goes in its place.
    lines, done = withdraw(p, "iPhone", "1.0.246")
    expect("a version not in review is not taken out", not done and newer.state == "WAITING_FOR_REVIEW", lines)
    lines, done = withdraw(p, "Pear", "1.0.247")
    expect("an unknown platform changes nothing", not done and newer.state == "WAITING_FOR_REVIEW", lines)
    lines, done = withdraw(p, "iPhone", "1.0.247")
    expect("the named version in review is taken out", done and newer.state == "DEVELOPER_REJECTED", lines)
    p.builds_["IOS"].insert(0, Build("b248", 248, "1.0.248", "VALID"))
    notes6 = "## 1.0.0-nightly.248\n\n**What you will notice**\n\n- Fixed.\n\n" + notes5
    lines, _ = step(p, "IOS", notes6)
    expect("after a withdrawal the newer build goes in", newer.build == 248 and newer.state == "WAITING_FOR_REVIEW", lines)
    # The Mac's first version: the listing from the iPhone's, its own description and screenshots, no What's New.
    p = world()
    lines, alan = step(p, "MAC_OS", notes)
    mac = p.versions_["MAC_OS"][-1] if p.versions_["MAC_OS"] else None
    has_mac_files = (STORE_FILES / "mac-description.txt").is_file() and any((STORE_FILES / "mac").glob("[0-9][0-9]-*.png"))
    expect("the committed Mac description and screenshots exist", has_mac_files)
    if mac:
        t = p.texts["l" + mac.id]
        expect("the first Mac version is submitted", p.submitted == [mac.id] and mac.number == "1.0.242", (lines, alan))
        expect("its description is the Mac's own, without the iOS sentence", IOS_FLOOR not in t["description"]
               and t["description"] != listing["description"] and t["keywords"] == "group size", t)
        expect("a platform's first version has no What's New", "whatsNew" not in t, t)
        expect("its screenshots are uploaded to the desktop set", p.uploaded == [("APP_DESKTOP", len(list((STORE_FILES / "mac").glob("[0-9][0-9]-*.png"))))],
               p.uploaded)
        expect("it takes the iPhone version's review contact", p.details.get(mac.id) == contact)
    # 2026-12-06, Mac 1.0.248: the version read as turned down while its submission was still Apple's, with a newer build ready. Nothing
    # may change: not the version's build, not its number, no new submission (requests 121 and 122).
    p = world()
    step(p, "MAC_OS", notes)
    mac = p.versions_["MAC_OS"][-1]
    p.builds_["MAC_OS"].insert(0, Build("m243", 243, "1.0.243", "VALID"))
    mac.state = "REJECTED"
    p.review_[mac.id] = ("WAITING_FOR_REVIEW", "READY_FOR_REVIEW")
    before = p.writes
    lines, alan = step(p, "MAC_OS", notes)
    expect("a submission still with Apple is never replaced, whatever the version's state", p.writes == before and mac.build == 242
           and mac.number == "1.0.242" and p.submitted == [mac.id] and alan is None and "is with App Review" in lines[0]
           and "REJECTED" in lines[0] and "build 243 waits" in lines[0], (lines, alan))
    p.review_[mac.id] = ("IN_REVIEW", "READY_FOR_REVIEW")
    lines, alan = step(p, "MAC_OS", notes)
    expect("nor while it is in review", p.writes == before and mac.build == 242, lines)
    # A turned-down state that no answered submission backs (the submission removed, or an old rejection on the same version) is said
    # for Alan, never called a rejection, and changes nothing.
    p.review_[mac.id] = ("COMPLETE", "REMOVED")
    lines, alan = step(p, "MAC_OS", notes)
    expect("an unbacked turned-down state changes nothing and is not called a rejection", p.writes == before and mac.build == 242
           and alan and "turned it down" in alan and "turned down GroupLab" not in alan, (lines, alan))
    # A rejection Apple answered (the submission has unresolved issues, the item rejected): the newer build goes in, as before.
    p.review_[mac.id] = ("UNRESOLVED_ISSUES", "REJECTED")
    lines, alan = step(p, "MAC_OS", notes)
    expect("a rejection on the Mac stops it too", mac.build == 242 and alan and "Mac 1.0.242" in alan, (lines, alan))
    lines, alan = step(p, "MAC_OS", notes, read=read_word("Mac 1.0.242"))
    expect("a rejection the submission shows is said and the newer build goes in", alan and "turned down GroupLab for Mac 1.0.242" in alan
           and mac.build == 243 and mac.state == "WAITING_FOR_REVIEW", (lines, alan))
    # Request 126: no text sent to Apple names another platform; what does is replaced, dropped or left out.
    p = world()
    p.texts["lv1"] = dict(listing, description="Reads the same on Android and Windows.", keywords="group size,android,MOA",
                          promotionalText="Now on Google Play too.")
    android_notes = ("## 1.0.0-nightly.242\n\n**What you will notice**\n\n- On Android, the camera opens faster.\n"
                     "- Something you can see.\n\n## 1.0.0-nightly.226\n")
    step(p, "IOS", android_notes)
    made = p.versions_["IOS"][-1]
    t = p.texts["l" + made.id]
    expect("a description naming another platform is the committed one", t["description"].startswith(
        (STORE_FILES / "ios-description.txt").read_text(encoding="utf-8").strip()) and t["description"].endswith(IOS_FLOOR), t)
    expect("keywords naming another platform are dropped", t["keywords"] == "group size,MOA", t)
    expect("promotional text naming another platform is replaced", t["promotionalText"] == PROMOTIONAL, t)
    expect("a What's New line naming another platform is left out", "Android" not in t["whatsNew"]
           and "Something you can see." in t["whatsNew"], t)
    expect("nothing sent names another platform", not any(names_other(t.get(k)) for k in CHECKED) and p.submitted == [made.id], t)
    expect("the committed descriptions name no other platform",
           all(not names_other((STORE_FILES / n).read_text(encoding="utf-8")) for n in DESCRIPTIONS.values()))
    expect("a What's New with every line about another platform still says something",
           apple_only("IOS", "whatsNew", "- On Windows, a fix.\n\nEverything: https://grouplab.org/releases/").startswith("- Fixes"))
    # Missing pieces are named and nothing is submitted.
    p = world()
    p.details = {}
    lines, alan = step(p, "IOS", notes)
    expect("a version with something missing is not submitted, and says what", not p.submitted and alan and "no App Review contact" in alan,
           lines)
    # Nothing new: nothing happens.
    p = world()
    p.builds_["IOS"] = [Build("b226", 226, "1.0", "VALID")]
    before = p.writes
    lines, alan = step(p, "IOS", notes)
    expect("nothing newer than the live build: nothing written", p.writes == before and alan is None and "nothing newer" in lines[0], lines)
    expect("inspect prints no listing words or contact", not any("GroupLab measures" in l or "+1 000" in l for l in inspect(world(), notes)))
    # Question 121 (b): a build that compiles GroupLab's own code ahead of time waits on TestFlight for Alan's try on a real device.
    real = compile_all_hold()
    expect("the committed hold names where the compiled builds start", isinstance(real.get("compiled_from"), int)
           and "tried" in real and "compiled_through" in real, real)
    hold = {"compiled_from": 244, "compiled_through": None, "tried": None}
    p = world()
    lines, _ = step(p, "IOS", notes2, hold=hold)
    made = p.versions_["IOS"][-1]
    expect("a compiled build is kept from App Review and the older one goes in", made.build == 242 and p.submitted == [made.id]
           and any("build 244 stay on TestFlight only" in l for l in lines), lines)
    made.state = "READY_FOR_DISTRIBUTION"
    before = p.writes
    lines, _ = step(p, "IOS", notes2, hold=hold)
    expect("with only compiled builds newer, nothing is submitted", p.writes == before and "nothing newer" in lines[0]
           and "question 121" in lines[-1], lines)
    lines, _ = step(p, "IOS", notes2, hold=dict(hold, tried=244))
    expect("Alan's try lifts the hold", p.versions_["IOS"][-1].build == 244 and "question 121" not in " ".join(lines), lines)
    p = world()
    p.builds_["MAC_OS"].insert(0, Build("m244", 244, "1.0.244", "VALID"))
    lines, _ = step(p, "MAC_OS", notes2, hold=hold)
    expect("the Mac is not held", p.versions_["MAC_OS"][-1].build == 244, lines)
    p = world()
    p.builds_["IOS"].insert(0, Build("b245", 245, "1.0.245", "VALID"))
    lines, _ = step(p, "IOS", notes3, hold=dict(hold, compiled_through=244))
    expect("a build after the switch went off again is not held", p.versions_["IOS"][-1].build == 245, lines)

    for f in failures:
        print("FAIL " + f)
    print(f"app-store self-test: {'all passed' if not failures else f'{len(failures)} failed'}")
    return 1 if failures else 0


def standing(store: Connect, platform: str) -> str:
    """Entry 516 section 2: with a refusal, where the platform's newest version stands, so the status line says more than the refusal."""
    try:
        app = store.app(BUNDLE_ID)
        versions = sorted(store.versions(app, platform), key=lambda v: v.created) if app else []
    except Refused:
        return ""
    if not versions:
        return ""
    v = versions[-1]
    return f"; its newest version, {v.number} (build {v.build}), is {VERSION_WORDS.get(v.state, v.state.replace('_', ' ').lower())}"


def store_from_env() -> Apple | None:
    names = ("APPLE_API_ISSUER_ID", "APPLE_API_KEY_ID", "APPLE_API_KEY_P8")
    if not all(os.environ.get(n) for n in names):
        return None
    return Apple(os.environ["APPLE_API_ISSUER_ID"], os.environ["APPLE_API_KEY_ID"], testflight.key_text(os.environ["APPLE_API_KEY_P8"]))


def main(argv: list[str]) -> int:
    if argv[1:2] == ["--self-test"]:
        return self_test()
    if argv[1:2] not in (["--run"], ["--inspect"], ["--withdraw"]) or (argv[1:2] == ["--withdraw"] and len(argv) != 4):
        print(__doc__)
        return 2
    notes = NOTES.read_text(encoding="utf-8") if NOTES.is_file() else ""
    alans: list[str] = []
    store = store_from_env()
    if store is None:
        lines = ["App Store: the App Store Connect key is not set, so nothing was read or submitted."]
    elif argv[1] == "--withdraw":
        try:
            lines, done = withdraw(store, argv[2], argv[3])
        except Refused as said:
            lines, done = [f"App Store: App Store Connect refused taking {argv[2]} {argv[3]} out of review ({said})."], False
        for line in lines:
            print(line)
        return 0 if done else 1
    elif argv[1] == "--inspect":
        try:
            lines = inspect(store, notes)
        except Refused as said:
            lines = [f"App Store: App Store Connect refused a read ({said})."]
    elif paused():
        lines = [f"App Store: {PAUSE} is set, so nothing was submitted or released."]
    else:
        lines = []
        for platform in PLATFORMS:
            # Each platform on its own, so a refusal on one moves nothing on the other.
            try:
                said, alan = step(store, platform, notes, dry_run="--dry-run" in argv, read=read_word(os.environ.get(REJECTION_READ)))
            except Refused as refused:
                said, alan = [f"App Store, {PLATFORMS[platform]}: App Store Connect refused a request ({refused}){standing(store, platform)}; "
                              "the next run tries again."], None
            lines += said
            if alan:
                alans.append(alan)
    summary = os.environ.get("GITHUB_STEP_SUMMARY")
    with open(summary, "a", encoding="utf-8") if summary else open(os.devnull, "w") as out:
        out.write("### App Store submissions\n\n" + "".join(f"- {line}\n" for line in lines))
    for line in lines:
        print(line)
    for alan in alans:
        print(f"::warning::{alan}")
    return 1 if argv[1] == "--withdraw" else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
