"""The notes for one build, in plain words, from the commits since the last build on the same train.

NOTES-FROM-PLANNING.md entry 132 section 1 stopped the notes being commit subjects, because Alan read
"Entry 130 item 3.3: doubt travels with the number" and it told him nothing. Entry 145 fixes what that left
behind. Six published builds said:

    Nothing in this build changes what you see or do. It carries internal work only.

Alan, on reading them: "No matter what is done, it should be stated plainly what changed." He is right, and
the sentence was not even true. Something changed in every build or there would have been no build. One of
those six carried the mounted photograph gate measured on 59 real frames for the first time; another carried
eight research articles. Saying "internal work only" about those teaches a reader that the page is filler.

**So no build ever says nothing changed.** Every build lists what is in it under at most two headings:

    **What you will notice**   something on screen, something that behaves differently, a new or removed
                               feature, a fix, a change to what is installed or downloaded
    **Under the hood**         everything else, still in plain words: tests, documentation, the website,
                               the build, refactoring, performance nobody can perceive yet

A commit says which it belongs under:

    Release-note: When GroupLab finds fewer holes than the shots you fired, it now says so and lists the
    bulls with nothing on them, instead of reporting a clean result. (Entry 130, 2b.2)
    Release-note-kind: fixed

``new``, ``fixed`` and ``changed`` all mean the first heading and are kept, because every commit in the
history uses them and they still say something useful. ``user`` is a synonym of ``changed``. ``internal``
means the second.

**A commit with no trailer is not a count any more.** It gets a line of its own, written from its subject
with the entry reference taken off, under the second heading. That is a floor, not a target: ``--missing``
lists every commit since the previous build that made the generator do it, so the build's own report names
them and a missing trailer is noticed on the day rather than months later on the website.

**Only what ships goes in an application release**, NOTES-FROM-PLANNING.md entry 168 section 4. A commit is
included only where it touched a path `scripts/shipping-gate.py` classes as ships. A research article, a page
or a guide is not in the executable, so it is not in the executable's notes: the site publishes it and the site
says it changed. A nightly's own `[notes]` commit is never a change. A build with nothing that ships says so,
once and plainly, and does not list content changes to fill the space; the gate should have stopped it, and
every past build like that keeps its release because a bug report may name it.

**A trailer continues onto following lines**, entry 168 section 3, until a blank line or the next trailer. The
example above wraps, and until entry 168 this script kept only its first line, which is how nightly 94's notes
were cut off mid sentence.

Every line, written or generated, is then checked, and the build fails rather than publishing notes a
shooter cannot read: a line that is only a reference, that begins with "Entry", that is too short to be a
sentence, that uses a word meaning nothing outside this repository, or that carries a file path, a commit
hash or a class name. And the rules the public repository has always had: no em dashes, nothing from the
private range folder or a submission, no coordinates, no server address.
"""
import importlib.util
import json
import re
import subprocess
import sys
from pathlib import Path

# The gate's own classifier, so the notes and the gate cannot disagree about what ships.
_spec = importlib.util.spec_from_file_location("shipping_gate", Path(__file__).resolve().parent / "shipping-gate.py")
_gate = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_gate)

# Entry 168 section 4.3: a note in an application release that says the application did not change contradicts the
# release it is in, because a build like that should not exist. Entry 145 banned one phrasing; this bans the meaning.
NO_CHANGE = re.compile(
    r"\bnothing in (?:this|it)\b[^.]*\bchange|\bno change to the application\b|\bdoes not change the application\b"
    r"|\bchanges? nothing in the application\b|\binternal work only\b",
    re.IGNORECASE)

# What a build with nothing that ships says, once. Entry 168 section 6.4.
NOTHING_SHIPS = "This build has no change to the application; it behaves exactly as {previous} does."

NOTE = re.compile(r"^Release-note:\s*(?P<note>.+)$", re.IGNORECASE)
KIND = re.compile(r"^Release-note-kind:\s*(?P<kind>new|fixed|changed|user|internal)\s*$", re.IGNORECASE)

# A note that begins with one of the two headings says it twice: the kind already puts it under that heading. Nightly 107's
# notes carried "Under the hood: the rules that will tell a phone user..." under Under the hood.
HEADING = re.compile(r"^(under the hood|what you will notice)\s*[:,-]\s*", re.IGNORECASE)


def unheaded(note):
    """The note without a heading written into its start, its first letter raised where the heading took the capital."""
    rest = HEADING.sub("", note, count=1)
    return rest if rest == note or not rest else rest[0].upper() + rest[1:]

# Entry 145 section 2. Two headings, and a build shows only the ones it has. The three older kinds are kept because every
# commit in the history uses them and "New" and "Fixed" still tell a reader something "changed" does not; they are simply
# all under the first heading now. "user" is a synonym of "changed" for anybody writing a trailer from entry 145 alone.
KINDS = ["new", "fixed", "changed", "internal"]
SAME = {"user": "changed"}
NOTICED = ["new", "fixed", "changed"]
NOTICE_HEADING = "**What you will notice**"
HOOD_HEADING = "**Under the hood**"

# The fewest words that can be a sentence about what changed. A trailer shorter than this is a label, not a note.
LEAST_WORDS = 8

# How many builds of notes the second manifest format carries, entry 139 section 3. Ten is far more than anybody skips
# between updates, and the whole list is a few kilobytes.
VERSIONS_CARRIED = 10

# Words that mean something inside this project and nothing to somebody who shoots. A note may use one only if it explains it in the same
# sentence, which is why the check looks for the word without an explanation beside it.
JARGON = {
    "folded": "it describes what happened to a planning note, not to the application",
    "gate record": "it is this project's own measurement file",
    "recorder": "it is a test double",
    "harness": "it is test machinery",
    "manifest": "say what it is for, such as the small file GroupLab reads to see whether a newer build exists",
    "trailer": "it is a line in a commit message",
    "fixture": "it is test material",
    "regression": "say what broke and what now works",
    "refactor": "nothing about it is visible to a person using GroupLab",
    "stub": "it is unfinished code",
}

# The few repository files whose names turn up in a commit subject, and what they are to somebody who has never read this
# repository. Entry 145 section 1 asks that a build carrying one documentation commit says which document and what it now says, so
# these are translated rather than refused. Anything not here still fails, which is what keeps this list from becoming a way of
# publishing a line nobody outside can read.
SPELL = {
    "docs/RELEASE-NOTES.md": "the release notes",
    "RELEASE-NOTES.md": "the release notes",
    "docs/USER-GUIDE.md": "the user guide",
    "docs/TESTING-GUIDE.md": "the guide for testers",
    "docs/GLOSSARY.md": "the glossary",
    "docs/WEBSITE.md": "the notes on how the website is built and served",
    "docs/RESEARCH.md": "the notes on how the research articles are made",
    "CLAUDE.md": "the rules this project works to",
    "README.md": "the front page of the project",
}


# Entry 145 section 4: write for a shooter who has never read this repository. Name the thing on screen, not the class.
# "GroupLab" and "GitHub", a source entry 458 names, are the only words shaped like a class name that belong in a note.
CODE_SHAPED = [
    # Entry 185 section 3: an address on grouplab.org is somewhere a shooter can go, not a path in this repository. Nightly 95 was refused
    # for "grouplab.org/targets", the upload page's own address, which the note was right to name.
    ("a file path", re.compile(r"(?<![\w.])(?!grouplab\.org/)[\w.-]+/[\w./-]+|\b[\w-]+\.(?:md|py|cs|json|ya?ml|html|css|js|txt|pdf|png)\b", re.IGNORECASE)),
    ("a commit hash", re.compile(r"\b(?=[0-9a-f]{7,40}\b)(?=[^\s]*\d)[0-9a-f]{7,40}\b")),
    ("a class or method name", re.compile(r"\b(?!(?:GroupLab|GitHub)\b)[A-Z][a-z0-9]+(?:[A-Z][A-Za-z0-9]*)+\b")),
    ("a name in code style", re.compile(r"`[^`]+`")),
]

FORBIDDEN = [
    ("an em dash", re.compile("[—–]")),
    ("the private range folder", re.compile(r"grouplab-range-2026|\d{8}_\d{6}\.jpg", re.IGNORECASE)),
    ("a submission", re.compile(r"grouplab-submissions|\b\d{4}-\d{2}-\d{2}_[0-9a-f]{8}\b")),
    ("coordinates", re.compile(r"\b-?\d{1,3}\.\d{4,}\s*,\s*-?\d{1,3}\.\d{4,}\b")),
    ("a server address", re.compile(r"\bpissinhot\b|\b\d{1,3}(\.\d{1,3}){3}\b")),
]



def nightly_number(tag):
    """The run number in a per-build nightly tag, or None where the tag is not one."""
    m = re.fullmatch(r"v\d+\.\d+\.\d+-nightly\.(\d+)", tag.strip())
    return int(m.group(1)) if m else None


def previous_published(version):
    """The tag of the newest published build on this train below this one, or "" where this is the first.

    NOTES-FROM-PLANNING.md entry 138 section 2. The rolling ``nightly`` tag moves, so a run that reads it can
    see itself or an older build depending on when it looks; the per-build ``v<version>-nightly.N`` tags do not
    move, and the newest one below this build is exactly the version a person could have been on before it.

    A nightly that was cancelled or skipped before publishing never got a tag, so its changes roll into the next
    published build on their own, which is what entry 138 section 1 asks for.
    """
    mine = nightly_number(version if version.startswith("v") else "v" + version)
    if mine is None:
        return ""

    out = subprocess.run(
        ["git", "tag", "--list", "v*-nightly.*"], capture_output=True, text=True, check=True
    ).stdout.split()
    below = [(n, t) for t in out if (n := nightly_number(t)) is not None and n < mine]
    return max(below)[1] if below else ""


# A pushed commit's trailer cannot be rewritten, since main is never force pushed. Where one was wrong, its replacement is
# kept in docs/release-note-corrections.json by the commit's full hash and read in the trailer's place: entry 266's README
# commit said the application did not change while changing one word of the volunteer pack, and nightly 120 refused it.
CORRECTIONS = Path(__file__).resolve().parent.parent / "docs" / "release-note-corrections.json"


def corrected(sha):
    """The notes that replace a commit's own trailer, or None where it has none."""
    try:
        data = json.loads(CORRECTIONS.read_text(encoding="utf-8"))
    except FileNotFoundError:
        return None
    for full, entry in data.get("corrections", {}).items():
        if full.startswith(sha) and "notes" in entry:
            return [(n["note"], n["kind"].lower()) for n in entry["notes"]]
    return None


def corrected_reported(sha):
    """Request 126 and suggestions 73 to 80 (2026-12-11): where a pushed commit left out its Reported-via trailer, the value it should have
    carried, kept in docs/release-note-corrections.json as "reported_via" and read as if the trailer were there; None where none is kept."""
    try:
        data = json.loads(CORRECTIONS.read_text(encoding="utf-8"))
    except FileNotFoundError:
        return None
    return next((entry["reported_via"] for full, entry in data.get("corrections", {}).items()
                 if full.startswith(sha) and "reported_via" in entry), None)


def fixes_no_report(sha):
    """Entry 480: a commit whose message names an error report it did not fix from (an answer recorded, an assessment), marked in
    docs/release-note-corrections.json with "reported": "none" and why, since its message cannot be rewritten."""
    try:
        data = json.loads(CORRECTIONS.read_text(encoding="utf-8"))
    except FileNotFoundError:
        return False
    return any(full.startswith(sha) and entry.get("reported") == "none" for full, entry in data.get("corrections", {}).items())


def commits(previous, head):
    """Every commit's full message since the previous build, newest last."""
    span = (previous + ".." + head) if previous else ("-n 40 " + head)
    out = subprocess.run(
        ["git", "log", "--no-merges", "--format=%H%x00%B%x01"] + span.split(),
        capture_output=True, text=True, check=True).stdout
    for block in out.split("\x01"):
        block = block.strip()
        if not block:
            continue
        sha, _, body = block.partition("\x00")
        yield sha.strip()[:7], body


TRAILER = re.compile(r"^[A-Z][A-Za-z-]*:\s")


def reads(body):
    """Every note in a commit, each with its kind, in the order they appear.

    Entry 168 section 3: a trailer's value continues onto every following line until a blank line or the next
    ``Key:`` trailer, indented or not, joined with single spaces. A commit may carry several notes, each followed by
    its own kind; a note with no kind after it is ``changed``.
    """
    found = []
    note = None
    for raw in body.splitlines() + [""]:
        line = raw.strip()
        if (m := NOTE.match(line)) is not None:
            if note is not None:
                found.append([" ".join(note), "changed"])
            note = [m.group("note").strip()]
        elif (k := KIND.match(line)) is not None:
            if note is not None:
                found.append([" ".join(note), SAME.get(k.group("kind").lower(), k.group("kind").lower())])
                note = None
            elif found:
                found[-1][1] = SAME.get(k.group("kind").lower(), k.group("kind").lower())
        elif note is not None and line and not TRAILER.match(line):
            note.append(line)
        elif note is not None:
            found.append([" ".join(note), "changed"])
            note = None
    return [(unheaded(n), k) for n, k in found]


def read(body):
    """The first note and its kind, or None where the commit carries none. Kept for callers that need one."""
    notes = reads(body)
    return notes[0] if notes else None


def ships(sha):
    """Whether this commit touched anything that ships inside the executable or its package."""
    files = subprocess.run(["git", "show", "--name-only", "--format=", sha], capture_output=True, text=True,
                           check=True).stdout.splitlines()
    return any(_gate.side(f) == "ships" for f in files if f)


def plain(subject):
    """A commit subject turned into a sentence, for a commit that carries no trailer.

    Entry 145 section 3.2: where a commit has no trailer this must not fall back to a count. The subject is what
    the repository already has, and most of a subject here is already a sentence with a reference bolted to the
    front of it. So the reference comes off, the first letter goes up, and a full stop goes on.

    It is a floor and not a target. A subject written for the log will often fail the checks below, which is the
    point: the line names the commit that needs a trailer instead of hiding it in a number.
    """
    text = subject.strip()

    # "Entry 144 section 3: ", "Entry 130 item 2b.6: ", "Entry 142, research batch 3: " and the bare "CLAUDE.md: ".
    text = re.sub(r"^Entry\s+\d+[^:]*:\s*", "", text, flags=re.IGNORECASE)
    text = re.sub(r"^[\w.-]+\.(?:md|py|cs|json|ya?ml):\s*", "", text, flags=re.IGNORECASE)
    for name, words in SPELL.items():
        text = re.sub(re.escape(name), words, text, flags=re.IGNORECASE)

    text = text.strip().rstrip(".")

    if not text:
        return ""
    return text[0].upper() + text[1:] + "."


# Entry 187 section 8: the notes are text a shooter reads on the releases page, in Discord and in the update bar, so they are held to
# the same American spelling as the site, from the same word list, rather than a second copy of it that could drift.
_spelling = importlib.util.spec_from_file_location("american_spelling", Path(__file__).resolve().parent / "american-spelling.py")
AMERICAN = importlib.util.module_from_spec(_spelling)
_spelling.loader.exec_module(AMERICAN)

# The reference a trailer ends with, "(Entry 130, 2b.2)" or "(Entries 126 and 127)". It stays in the commit, where it is useful, and comes
# off the text a reader sees, entry 187 section 8.2: an entry number means nothing to anybody outside this project.
# Entry 373 section 10: a request or question number is as internal as an entry number; an issue number is public and stays.
# Entry 529 finding 8: so is one of Alan's direct queues, "(Alan's queue of 14 December, 4)", and a phase of the plan, "(Phase 9)".
REFERENCE = re.compile(r"\s*\((?:[Ee]ntr(?:y|ies)|[Rr]equests?|[Qq]uestions?|Phases?|Alan's queue)\b[^)]*\)(?=\.?\s*$)")


# NOTES-FROM-PLANNING.md entry 458: where a fix's report came from, and how many targets people sent went into a change, so the notes show
# people that what they send makes a difference. Each source is one of these, with a count when more than one; a name never appears here.
REPORTED = re.compile(r"^Reported-via:\s*(?P<value>.+)$", re.IGNORECASE)
# Entry 536 finding 1: where one commit has a fix and a new or changed thing, which of them Reported-via speaks for.
REPORTED_FOR = re.compile(r"^Reported-for:\s*(?P<value>.+?)\s*$", re.IGNORECASE)
REPORTED_FOR_VALUES = ("fix", "change", "both")
SUBMISSIONS = re.compile(r"^From-submissions:\s*(?P<value>.+)$", re.IGNORECASE)
REPORT_SOURCES = {
    "automatic error report": ("automatic error report", "automatic error reports"),
    "error report sent from grouplab": ("error report sent from GroupLab", "error reports sent from GroupLab"),
    "github issue": ("GitHub issue", "GitHub issues"),
    "email": ("email", "emails"),
    "discord": ("Discord post", "Discord posts"),
}
SUBMISSION_SOURCES = ("from grouplab", "from grouplab.org", "from discord", "sent from grouplab automatically", "sent from grouplab by hand",
                      "uploaded on grouplab.org", "people sent")

# Entry 458 section 1: a person is named only where they agreed to be (STATE and the consents: Quack, Jylee, Unholy, Fenix and Justin, by
# first name); nothing else that looks like a name may follow a source.
CONSENTED = ("Quack", "Jylee", "Unholy", "Fenix", "Justin")

# A commit that closes a crash report issue says where it came from; CI fails it otherwise.
CLOSES_REPORT = re.compile(r"\b(?:crash reports?|error reports?|grouplab-crash-reports#)\s*#?(\d+)", re.IGNORECASE)
# Entry 520 finding 1: a note ending "(Suggestion N)" is a change somebody asked for, so it says where it was asked, like a report does.
NAMES_SUGGESTION = re.compile(r"\(Suggestions?\s+\d+", re.IGNORECASE)
# Entry 522 finding 2: a fixed note naming its own error report, "(Error report 65)".
NAMES_ERROR_REPORT = re.compile(r"\(Error report (\d+)\)", re.IGNORECASE)

# Entry 533: a note's own reference to a section of an entry, "(Entry 532, 3a)", and a person's report named in that section's heading.
NAMES_SECTION = re.compile(r"\(Entry (\d+)(?:,? (?:section )?(\d+)[a-z]?(?:\.\d+)*)?\)", re.IGNORECASE)
NAMES_A_REPORT = re.compile(r"\b(?:issues?|error reports?|suggestions?|grouplab-crash-reports#)\s*#?(\d+)", re.IGNORECASE)
PLANNING_LOG = Path(__file__).resolve().parent.parent / "docs" / "NOTES-FROM-PLANNING.md"


def planning_log():
    """The planning session's log, or nothing where it is not there to read."""
    try:
        return PLANNING_LOG.read_text(encoding="utf-8")
    except FileNotFoundError:
        return ""


def section_heading(log, entry, section):
    """The heading of one numbered section of one entry in the planning log, or the entry's own heading where the note names no section;
    "" where the log has neither."""
    block = re.search(rf"(?ms)^## [^\n]*\bentry {entry}\b.*?(?=^## |\Z)", log)
    if block is None:
        return ""
    if not section:
        return block.group(0).split("\n", 1)[0]
    found = re.search(rf"(?m)^### {section}[.] .*$", block.group(0))
    return found.group(0) if found else ""


def built_from_report(read_notes, log):
    """Entry 533: nightly 281 shipped two changes a person had asked for in a report, and nothing said so, because the commit named only
    the entry that queued them. The reference of the first noticed note whose entry section is headed with a person's report, or None.
    Only headings are read: an entry's text mentions reports for many other reasons."""
    for note, kind in read_notes:
        if kind not in NOTICED:
            continue
        for m in NAMES_SECTION.finditer(note):
            if named := NAMES_A_REPORT.search(section_heading(log, m.group(1), m.group(2))):
                return f"{m.group(0).strip('()')}, headed with {named.group(0)}"
    return None


def split_reports(read_notes, reported):
    """Entry 522 finding 2: nightly 253 shipped two fixes, error reports 65 and 66, from one commit with "Reported-via: Discord x2", and
    the notes counted one fix and hung both posts on the first note. Where a commit's fixed notes name two or more different error reports
    and its Reported-via gives one source with exactly that many, each note is a fix of its own with one report of that source: the
    result is each note's own [(source, 1)], or None for a note that names none. Where the counts do not match it is a problem, said
    plainly, and the commit counts as one fix as before. Returns (per-note sources or None, problem or None)."""
    named = [NAMES_ERROR_REPORT.search(note) if kind == "fixed" else None for note, kind in read_notes]
    numbers = [m.group(1) for m in named if m]
    if len(numbers) < 2 or not reported:
        return None, None
    total = sum(c for _, c in reported)
    if len(set(numbers)) != len(numbers) or len(reported) != 1 or total != len(numbers):
        return None, (f"its notes name {len(numbers)} error reports but its Reported-via gives {total} from {len(reported)} "
                      f"source{'s' if len(reported) > 1 else ''}; give each fix its own commit, or one source with x{len(numbers)} "
                      "(entry 522 finding 2)")
    return [[(reported[0][0], 1)] if m else None for m in named], None


def speaks_for(message, read_notes, reported):
    """Entry 536 finding 1: nightly 284's line under Fix holes was suggested in the Discord post that also gave its commit's fix, and the
    notes credited the fix only. A commit with a fixed note and a new or changed one, and a Reported-via trailer, now says which of them
    people's reports gave: "Reported-for: fix", "change" or "both". Returns (each note's own sources, or None to credit the commit's
    first note as before, and a problem or None)."""
    said = next((m.group("value").lower() for line in message.splitlines() if (m := REPORTED_FOR.match(line.strip()))), None)
    fix = next((i for i, (_, kind) in enumerate(read_notes) if kind == "fixed"), None)
    change = next((i for i, (_, kind) in enumerate(read_notes) if kind in NOTICED and kind != "fixed"), None)
    if said is None:
        if reported and fix is not None and change is not None:
            return None, ("it has a fixed note and a new or changed one, and Reported-via does not say which of them came from people; add "
                          '"Reported-for: fix", "Reported-for: change" or "Reported-for: both" (entry 536)')
        return None, None
    if said not in REPORTED_FOR_VALUES:
        return None, f"Reported-for says {said!r}, which is not one of: {', '.join(REPORTED_FOR_VALUES)} (entry 536)"
    wanted = {"fix": [fix], "change": [change], "both": [fix, change]}[said]
    if not reported or None in wanted:
        return None, f"Reported-for says {said}, and the commit has no Reported-via trailer or no such note (entry 536)"
    return [reported if i in wanted else None for i in range(len(read_notes))], None


# Entry 520 finding 2: one label for a report in a note, "(Error report N)", never "(Report N)".
BARE_REPORT = re.compile(r"\((?:Reports?)\s+\d+", re.IGNORECASE)


def parts(value):
    """A trailer's sources as (words, count): "automatic error report x3, Discord" is [("automatic error report", 3), ("discord", 1)]."""
    found = []
    for piece in value.split(","):
        piece = piece.strip()
        if not piece:
            continue
        m = re.fullmatch(r"(?:(\d+)\s+)?(.*?)(?:\s*x(\d+))?", piece, re.IGNORECASE)
        count = int(m.group(1) or m.group(3) or 1)
        found.append((m.group(2).strip().lower(), count))
    return found


def sources(message):
    """The commit's Reported-via and From-submissions trailers, each as (words, count) pairs, and what is wrong with them."""
    reported, submitted, wrong = [], [], []
    for raw in message.splitlines():
        line = raw.strip()
        if (m := REPORTED.match(line)) is not None:
            for words, count in parts(m.group("value")):
                if words not in REPORT_SOURCES:
                    wrong.append(f"Reported-via names {words!r}, which is not one of: {', '.join(REPORT_SOURCES)} (a person is never named there)")
                else:
                    reported.append((words, count))
        elif (m := SUBMISSIONS.match(line)) is not None:
            for words, count in parts(m.group("value")):
                if words not in SUBMISSION_SOURCES:
                    wrong.append(f"From-submissions names {words!r}, which is not one of: {', '.join(SUBMISSION_SOURCES)}")
                else:
                    submitted.append((words, count))
    return reported, submitted, wrong


def found_from(reported, how="found from"):
    """ "found from 2 automatic error reports and a Discord post", or "suggested in an email" for a change somebody asked for """
    said = []
    for words, count in reported:
        one, many = REPORT_SOURCES[words]
        said.append(f"{count} {many}" if count > 1 else ("an " if one[0] in "aeiou" else "a ") + one)
    return how + " " + (said[0] if len(said) == 1 else ", ".join(said[:-1]) + " and " + said[-1])


# Entry 497 section 4: the words in a note that already name a source, so the note and its trailer never say it twice.
SOURCE_WORDS = {
    "automatic error report": ("error report",),
    "error report sent from grouplab": ("error report",),
    "github issue": ("github",),
    "email": ("email",),
    "discord": ("discord",),
}


def names_source(text, reported):
    """The sources a note's own words already name, of those its Reported-via trailer gives."""
    low = text.lower()
    return [words for words, _ in reported if any(w in low for w in SOURCE_WORDS[words])]


def said_already(text, reported):
    """Entry 483 section 4: a note that already says where it came from ("a person suggested it in an error report sent from
    GroupLab") is not given the same words again in brackets."""
    low = text.lower()
    return all(REPORT_SOURCES[words][0].lower() in low for words, _ in reported)


def with_source(text, reported, submitted, fix=True):
    """A note with where it came from on its own line, in brackets before its full stop. A note whose kind is not `fixed` was
    a change somebody suggested, and says so instead of "found from" (entry 483 section 4)."""
    tail = []
    if reported and not said_already(text, reported):
        tail.append(found_from(reported, "found from" if fix else "suggested in"))
    if submitted and "targets people sent" not in text:
        tail.append(f"made with {sum(c for _, c in submitted)} targets people sent")
    if not tail:
        return text
    return text[:-1].rstrip() + " (" + "; ".join(tail) + ")" + text[-1]


def total_line(fixes, reports, updates, targets, suggested=0, asked=0, asked_by=None):
    """The line a build's notes end with when people's reports or targets went into it, entry 458 section 3. A change somebody
    suggested in a report is counted as a suggestion, not a fix (entry 483 section 4), and is counted in what it was asked in, a Discord
    post or an email, not as an error report it was not (entry 497 section 4); ``asked_by`` is [(source, count)]."""
    said = []
    if fixes:
        said.append(f"{fixes} fix{'es' if fixes > 1 else ''} from {reports} error report{'s' if reports > 1 else ''}")
    if suggested:
        where = found_from(asked_by, "suggested in") if asked_by else f"suggested in {asked} error report{'s' if asked > 1 else ''}"
        said.append(f"{suggested} change{'s' if suggested > 1 else ''} {where}")
    if updates:
        said.append(f"{updates} detection update{'s' if updates > 1 else ''} from {targets} targets people sent")
    return "From your reports and targets in this build: " + ", ".join(said) + "." if said else ""


def reader_text(note):
    """A note as a reader sees it: the reference in brackets at its end taken off, the full stop kept."""
    text = re.sub(r"\.\.$", ".", REFERENCE.sub("", note.strip()).rstrip())
    return text if text.endswith((".", "!", "?")) else text + "."


def problems(sha, note, generated=False, new=True):
    """Everything wrong with one note, said so it can be fixed.

    ``generated`` is on for a line written from a commit subject rather than from a trailer. Such a line is held to
    everything that could mislead a reader or leak something, and not to the length rule. The length rule is there to
    stop somebody writing a label where a note belongs; a commit subject is not a label chosen instead of a note, it
    is the repository's own summary of the change, and rejecting it would put the build back to saying nothing, which
    is the one thing entry 145 forbids. ``--missing`` names those commits instead, so the note gets better next time.
    """
    found = []
    words = [w for w in re.split(r"\s+", re.sub(r"\(.*?\)", "", note)) if w]

    if NO_CHANGE.search(note):
        found.append("it says the application did not change, and a build like that should not exist; "
                     "the commit behind it does not belong in an application release")

    if note.lower().startswith("entry"):
        found.append("it begins with an entry reference rather than saying what changed")

    if len(words) < LEAST_WORDS and not generated:
        found.append(f"it is {len(words)} words, and a note has to be a sentence a person can read")

    if new and BARE_REPORT.search(note):
        found.append('it says "(Report N)"; every other build says "(Error report N)" (entry 520 finding 2)')

    if re.fullmatch(r"\(?[Ee]ntry[^)]*\)?\.?", note.strip()):
        found.append("it is only a reference")

    low = note.lower()
    # Whole words: an unfolded phone is not a folded planning note, and a stubborn stain is not unfinished code.
    for word, why in JARGON.items():
        if re.search(rf"\b{re.escape(word)}\b", low):
            found.append(f"it uses {word!r}, which means nothing to somebody who shoots: {why}")

    for what, pattern in FORBIDDEN:
        if pattern.search(note):
            found.append(f"it contains {what}")

    # Entry 189 section 2.3: a published release's notes are never edited, so only a new build's notes are held to the spelling; the
    # older builds' notes the manifest carries are rebuilt from their commits as they were.
    _, british = AMERICAN.prose(note, False) if new else (note, [])
    for word in british:
        found.append(f"it spells {word!r} the British way; a shooter reading it is most likely American, so write {AMERICAN.american(word)!r}")

    # Entry 145 section 4. The reference in brackets at the end is the one place a note is allowed to name an entry,
    # so it is taken off before this runs; everything else is prose a shooter has to be able to read.
    for what, pattern in CODE_SHAPED:
        if (m := pattern.search(re.sub(r"\((?:Entry|entry)[^)]*\)\s*$", "", note))) is not None:
            found.append(f"it contains {what}, {m.group(0)!r}, which names something only this repository knows about")

    return [f"{sha}: {p}" for p in found]


def published_below(version):
    """Every published per-build tag below this version, newest first."""
    mine = nightly_number(version if version.startswith("v") else "v" + version)
    if mine is None:
        return []
    out = subprocess.run(
        ["git", "tag", "--list", "v*-nightly.*"], capture_output=True, text=True, check=True
    ).stdout.split()
    below = [(n, t) for t in out if (n := nightly_number(t)) is not None and n < mine]
    return [t for _, t in sorted(below, reverse=True)]


def versions_file(out, version, head, count):
    """The notes of this build and the ones before it, as the second manifest format carries them.

    NOTES-FROM-PLANNING.md entry 139 section 3. Somebody on nightly 31 offered nightly 40 has not seen 32 to 39
    either, so the update bar shows all of them; the notes were written once when each build was published, and
    this writes them out again rather than asking the application to work anything out.

    Only the second manifest format carries this. The first cannot gain a field without stopping every installed
    build from updating itself, which is what entry 138 section 5 found the hard way.
    """
    builds = []
    tags = published_below(version)
    for tag, older in zip([None] + tags, tags + [""]):
        this = version if tag is None else tag.lstrip("v")
        text, wrong = build_notes(this, head if tag is None else tag, older, heading=False, new=tag is None)
        if wrong:
            print("The notes for " + this + " cannot be published:", file=sys.stderr)
            for line in wrong:
                print("  " + line, file=sys.stderr)
            return 1
        builds.append({"version": this, "notes": text})
        if len(builds) >= count:
            break

    with open(out, "w", encoding="utf-8", newline="\n") as f:
        json.dump(builds, f, indent=2)
        f.write("\n")
    print("Wrote " + out + ": " + str(len(builds)) + " versions of notes, newest first.")
    return 0


def build_notes(version, head, previous, heading=True, new=True):
    """One build's notes as text, and everything wrong with the trailers behind them.

    ``heading`` is off for the per-version notes the second manifest carries, where the update bar writes the
    version heading itself and a second one inside the text would read as a stutter.
    """
    notes = {k: [] for k in KINDS}
    generated = []
    wrong = []
    counted = {"fixes": 0, "reports": 0, "updates": 0, "targets": 0, "suggested": 0, "asked": 0}
    asked_by: dict[str, int] = {}

    for sha, message in commits(previous, head):
        # Entry 168 sections 3.3 and 4.1: a nightly writing its own notes is not a change, and a commit that touched
        # nothing that ships is not in the executable, so neither is in the executable's notes.
        subject = message.splitlines()[0] if message.splitlines() else ""
        if subject.startswith("[notes]") or subject.startswith("[screens]") or not ships(sha):
            continue
        # Entry 469 section 2: a correction with no notes takes the commit out of the notes, for a trailer that named a fault no
        # build had or work that is not in the application.
        replaced = corrected(sha)
        if replaced == []:
            continue
        read_notes = replaced or reads(message)
        if not read_notes:
            # Entry 145 section 1: no build ever says nothing changed. A commit with no trailer still did something,
            # so its subject becomes a line rather than a number.
            first = message.splitlines()[0] if message.splitlines() else ""
            line = plain(first)
            if not line:
                continue
            wrong += problems(sha, line, generated=True, new=new)
            notes["internal"].append(line)
            generated.append(sha)
            continue
        extra = corrected_reported(sha)
        reported, submitted, bad = sources(message + (f"\nReported-via: {extra}" if extra else ""))
        wrong += [f"{sha}: {b}" for b in bad]
        if new and CLOSES_REPORT.search(message) and not reported and not fixes_no_report(sha):
            wrong.append(f"{sha}: it closes a crash or error report and has no Reported-via trailer saying where the report came from (entries 458 and 476)")
        if new and read_notes and NAMES_SUGGESTION.search(read_notes[0][0]) and not reported and not fixes_no_report(sha):
            wrong.append(f"{sha}: its note names a suggestion and it has no Reported-via trailer saying where it was asked (entry 520 finding 1)")
        if new and not reported and not fixes_no_report(sha) and (named := built_from_report(read_notes, planning_log())):
            wrong.append(f"{sha}: its note comes from {named}, a person's report, and it has no Reported-via trailer (entry 533)")
        fix = bool(read_notes) and read_notes[0][1] == "fixed"
        if new and read_notes and (twice := names_source(read_notes[0][0], reported)):
            wrong.append(f"{sha}: its note names {', '.join(twice)} in its own words and its Reported-via trailer gives it too, so the "
                         "notes would say it twice; say it in one place (entry 497 section 4)")
        each, split_wrong = split_reports(read_notes, reported) if fix else (None, None)
        if new and split_wrong:
            wrong.append(f"{sha}: {split_wrong}")
        # Where two fixes each name their own report, that already says which note each report gave.
        credited, credit_wrong = speaks_for(message, read_notes, reported) if not each else (None, None)
        if new and credit_wrong:
            wrong.append(f"{sha}: {credit_wrong}")
        if credited:
            for (_, kind), own in zip(read_notes, credited):
                if own:
                    counted["fixes" if kind == "fixed" else "suggested"] += 1
                    counted["reports" if kind == "fixed" else "asked"] += sum(c for _, c in own)
                    if kind != "fixed":
                        for words, c in own:
                            asked_by[words] = asked_by.get(words, 0) + c
        elif reported:
            counted["fixes" if fix else "suggested"] += sum(1 for e in each if e) if each else 1
            counted["reports" if fix else "asked"] += sum(c for _, c in reported)
            if not fix:
                for words, c in reported:
                    asked_by[words] = asked_by.get(words, 0) + c
        if submitted:
            counted["updates"] += 1
            counted["targets"] += sum(c for _, c in submitted)
        for i, (note, kind) in enumerate(read_notes):
            wrong += problems(sha, note, new=new)
            # The source goes on the commit's first note, which is the one that says what it fixed or changed.
            if credited:
                # Entry 536 finding 1: the note, or both of them, that Reported-for names.
                notes[kind].append(with_source(reader_text(note), credited[i] or [], submitted if i == 0 else [], kind == "fixed"))
            elif each:
                # Entry 522 finding 2: each fix names its own report, so each says where its own came from.
                notes[kind].append(with_source(reader_text(note), each[i] or [], submitted if i == 0 else [], fix))
            else:
                notes[kind].append(with_source(reader_text(note), reported, submitted, fix) if i == 0 else reader_text(note))

    if wrong:
        return "", wrong

    out = [f"GroupLab {version}.", ""] if heading else []

    # Entry 168 section 6.4: a build with nothing that ships says so, plainly and once, and names the build it is
    # the same as. It does not list content to fill the space. The gate should have stopped it; it keeps its release
    # because a bug report may name it.
    if not any(notes[k] for k in KINDS):
        before = f"nightly {nightly_number(previous)}" if previous and nightly_number(previous) else "the build before it"
        out.append(NOTHING_SHIPS.format(previous=before))
        return "\n".join(out).rstrip() + "\n", []

    if any(notes[k] for k in NOTICED):
        out.append(NOTICE_HEADING)
        out.append("")
        noticed = [note for kind in NOTICED for note in notes[kind]]
        # Entry 488 section 1: the build that makes GroupLab a new version opens its notes by saying so, whatever its kind.
        noticed.sort(key=lambda note: not note.startswith("GroupLab is now version"))
        for note in noticed:
            out.append("- " + note)
        out.append("")

    if notes["internal"]:
        out.append(HOOD_HEADING)
        out.append("")
        for note in notes["internal"]:
            out.append("- " + note)
        out.append("")

    if line := total_line(counted["fixes"], counted["reports"], counted["updates"], counted["targets"],
                           counted["suggested"], counted["asked"], [(w, c) for w, c in asked_by.items()]):
        out.append(line)
        out.append("")

    text = "\n".join(out)
    for what, pattern in FORBIDDEN:
        if pattern.search(text):
            return "", ["the notes contain " + what]

    return text.rstrip() + "\n", []


def missing(version, head, previous):
    """Every commit since the previous build that carries no Release-note trailer, named.

    Entry 145 section 3.3. The generator no longer hides these in a count, so they reach the notes as a line from
    the commit subject; this is the other half, which puts them in the build's own report by name. A trailer that
    was forgotten is then noticed on the day the build goes out, by the person who wrote the commit, rather than
    months later by somebody reading the website.

    It reports; it does not fail. A build is not worth stopping over a note that can be improved afterwards, and
    entry 144 section 2.4 says the generated entry is the floor and not the ceiling.
    """
    found = [(sha, message.splitlines()[0] if message.splitlines() else "")
             for sha, message in commits(previous, head)
             if not (message.splitlines() or [""])[0].startswith("[notes]") and ships(sha) and not reads(message)]

    if not found:
        print("Every commit in " + version + " carries a Release-note trailer.")
        return 0

    print(str(len(found)) + " of the commits in " + version + " carry no Release-note trailer, so their notes were "
          + "written from their subjects. Named here so they can be improved:")
    for sha, subject in found:
        print("  " + sha + "  " + subject)
    return 0


GONE = ("**This build's release no longer exists on GitHub**, so there is nothing to download from it. The entry stays as the record "
        "of what the build was.")


def mark_gone(path="docs/RELEASE-NOTES.md"):
    """
    Entry 185: the nightly keeps its newest thirty releases and deletes the rest with their tags, and a build whose release is gone kept a
    download link to a page that no longer exists, which ReleaseNotesTests caught as a version no tag names. Each such link becomes the
    sentence entry 168 wrote for nightlies 12 and 14. Where no tag can be seen at all, nothing is changed: that is a checkout without its
    tags, not thirty deletions.
    """
    tags = set(subprocess.run(["git", "tag", "-l", "v*"], capture_output=True, text=True).stdout.split())
    if not tags:
        print("no tags in this checkout, so no release is marked gone")
        return 0
    file = Path(path)
    text = file.read_text(encoding="utf-8")
    link = re.compile(r"^\[Downloads for this build\]\(https://github\.com/[^)]*/releases/tag/v([^)\s]+)\)$", re.M)
    gone = [m.group(1) for m in link.finditer(text) if "v" + m.group(1) not in tags]
    if gone:
        text = link.sub(lambda m: GONE if "v" + m.group(1) not in tags else m.group(0), text)
        file.write_bytes(text.encode("utf-8"))
    print("marked gone: " + (", ".join(gone) if gone else "none"))
    return 0


def self_test():
    """The trailer reader and the contradiction check against known cases, entry 168 section 3.2. Prints and exits 0 or 1."""
    docstring = [l for l in __doc__.splitlines() if l.startswith("    Release-note") or l.startswith("    bulls with")]
    two_line = "\n".join(l[4:] for l in docstring)
    cases = [
        ("the docstring's own example, which wraps",
         two_line,
         [("When GroupLab finds fewer holes than the shots you fired, it now says so and lists the bulls with nothing on "
           "them, instead of reporting a clean result. (Entry 130, 2b.2)", "fixed")]),
        ("three lines, not indented",
         "Subject\n\nRelease-note: One line of it,\nand a second line,\nand a third. (Entry 1, 1)\nRelease-note-kind: new\n",
         [("One line of it, and a second line, and a third. (Entry 1, 1)", "new")]),
        ("two notes in one commit, each with its kind",
         "Subject\n\nRelease-note: The first\nnote. (Entry 2, 1)\nRelease-note-kind: fixed\n\n"
         "Release-note: The second note. (Entry 2, 2)\nRelease-note-kind: internal\n\nCo-Authored-By: someone",
         [("The first note. (Entry 2, 1)", "fixed"), ("The second note. (Entry 2, 2)", "internal")]),
        ("a heading written into the note is taken off",
         "Subject\n\nRelease-note: Under the hood: the rules are built. (Entry 219, A2)\nRelease-note-kind: internal\n",
         [("The rules are built. (Entry 219, A2)", "internal")]),
        ("a trailer after the note ends it",
         "Subject\n\nRelease-note: A note that stops here. (Entry 3, 1)\nCo-Authored-By: someone\n",
         [("A note that stops here. (Entry 3, 1)", "changed")]),
    ]
    failed = 0
    if len(docstring) < 2:
        print("FAIL the docstring's example is no longer two lines, so the case it tests has gone")
        failed += 1
    for name, body, want in cases:
        got = reads(body)
        ok = got == want
        failed += not ok
        print(("ok   " if ok else "FAIL ") + name + ("" if ok else f": got {got!r}"))

    for note, path in [("Photographs can be sent from the page at grouplab.org/targets, which checks each one before it is kept.", False),
                       ("The notes now come from docs/RELEASE-NOTES.md on every build of the application.", True)]:
        said = [s for s in problems("0000000", note) if "a file path" in s]
        ok = bool(said) == path
        failed += not ok
        print(("ok   " if ok else "FAIL ") + ("refused as a path: " if path else "an address on grouplab.org is not a path: ") + note[:50])

    for note, want in [("When GroupLab finds fewer holes than you fired, it says so. (Entry 130, 2b.2)", "When GroupLab finds fewer holes than you fired, it says so."),
                       ("The support address is on every screen now (Entries 126 and 127).", "The support address is on every screen now."),
                       ("A sentence that names entry 12 inside itself keeps it.", "A sentence that names entry 12 inside itself keeps it.")]:
        ok = reader_text(note) == want
        failed += not ok
        print(("ok   " if ok else "FAIL ") + "a reader sees: " + want[:60] + ("" if ok else f", got {reader_text(note)!r}"))

    for note, british in [("Holes are measured from their centre for every calibre you enter.", True),
                          ("Holes are measured from their center for every caliber you enter.", False)]:
        said = [s for s in problems("0000000", note) if "British" in s]
        ok = bool(said) == british
        failed += not ok
        print(("ok   " if ok else "FAIL ") + ("refused for British spelling: " if british else "American spelling passes: ") + note[:50])

    for note in ["Nothing in this changes the application. The project's own records were split so reading them is cheaper.",
                 "Nothing in this nightly changes what you see or do, it carries internal work only.",
                 "This build has no change to the application at all, only the website was improved."]:
        said = problems("0000000", note)
        ok = any("did not change" in s for s in said)
        failed += not ok
        print(("ok   " if ok else "FAIL ") + "refused: " + note[:60])
    # Entry 458: where a fix's report came from, the targets a change was made with, the build's total, and never a name.
    def check(name, ok):
        nonlocal failed
        failed += not ok
        print(("ok   " if ok else "FAIL ") + name)

    reported, submitted, wrong = sources("\n".join(["Subject", "", "Release-note: x", "Reported-via: automatic error report x3, Discord",
                                                    "From-submissions: 31 from GroupLab, 15 from grouplab.org, 2 from Discord"]))
    check("the trailers are read with their counts", reported == [("automatic error report", 3), ("discord", 1)]
          and sum(c for _, c in submitted) == 48 and not wrong)
    check("a fix's line says where its report came from",
          with_source("Next unsure hole no longer raises an error.", reported, []) ==
          "Next unsure hole no longer raises an error (found from 3 automatic error reports and a Discord post).")
    check("a change made with targets says how many",
          with_source("Hole finding finds more holes.", [], submitted) == "Hole finding finds more holes (made with 48 targets people sent).")
    check("one report of each kind reads as one", found_from([("email", 1)]) == "found from an email")
    two = [("Holes are found again. (Error report 65)", "fixed"), ("Pool the chosen pools both. (Error report 66)", "fixed")]
    each, said = split_reports(two, [("discord", 2)])
    check("two fixes naming two reports from one commit count as two, each with its own post (entry 522 finding 2)",
          said is None and each == [[("discord", 1)], [("discord", 1)]]
          and with_source(reader_text(two[1][0]), each[1], []) == "Pool the chosen pools both. (Error report 66) (found from a Discord post).")
    check("two reports named with one in Reported-via is refused", split_reports(two, [("discord", 1)])[1] is not None)
    check("one report named keeps the commit's sources", split_reports(two[:1], [("discord", 2)]) == (None, None))
    check("the build's total line", total_line(2, 4, 1, 48) ==
          "From your reports and targets in this build: 2 fixes from 4 error reports, 1 detection update from 48 targets people sent.")
    check("a note that names its report is not given it twice (entry 483 section 4)",
          with_source("Settings has a new row; a person suggested it in an error report sent from GroupLab.",
                      [("error report sent from grouplab", 1)], [], fix=False) ==
          "Settings has a new row; a person suggested it in an error report sent from GroupLab.")
    check("a suggested change says suggested, not found",
          with_source("Settings has a new row.", [("error report sent from grouplab", 1)], [], fix=False) ==
          "Settings has a new row (suggested in an error report sent from GroupLab).")
    check("a suggestion is counted apart from fixes", total_line(0, 0, 0, 0, 1, 1) ==
          "From your reports and targets in this build: 1 change suggested in 1 error report.")
    check("a suggestion from Discord posts is not counted as an error report (entry 497 section 4)",
          total_line(0, 0, 0, 0, 1, 2, [("discord", 2)]) == "From your reports and targets in this build: 1 change suggested in 2 Discord posts.")
    check("a note that names the Discord and carries Reported-via: Discord is caught (entry 497 section 4)",
          names_source("Pooled sets are saved; asked for in two reports on the GroupLab Discord.", [("discord", 2)]) == ["discord"]
          and names_source("Pooled sets are saved.", [("discord", 2)]) == [])
    check("no total line when nobody's report or target went in", total_line(0, 0, 0, 0) == "")
    _, _, named = sources("\n".join(["Subject", "", "Reported-via: email from Bob"]))
    check("a name in Reported-via is refused", len(named) == 1 and "never named" in named[0])
    check("a fix naming an error report is recognized too (entry 476 finding 2)", CLOSES_REPORT.search("(Error reports 39 and 40)") is not None)
    check("a note naming a suggestion is recognized (entry 520 finding 1)", NAMES_SUGGESTION.search("Compare loads exports. (Suggestion 61)") is not None
          and NAMES_SUGGESTION.search("Compare loads exports. (Error report 61)") is None)
    check("a bare (Report N) is refused in a new note and not in an old one (entry 520 finding 2)",
          any("Error report" in p for p in problems("0000000", "On the phone, Cancel now brings the choices back instead of an error. (Report 64)"))
          and not any("Error report" in p for p in problems("0000000", "On the phone, Cancel now brings the choices back instead of an error. (Error report 64)"))
          and not any("Error report" in p for p in problems("0000000", "On the phone, Cancel now brings the choices back instead of an error. (Report 64)", new=False)))
    log = ("## 2026-12-25, entry 532: a queue\n\n### 2. The first log lines (issue 6)\n\ntext\n\n### 3. The two later parts of issues 95 and 96\n\n"
           "text\n\n### 4. An audit\n\nIt mentions issue 6.\n\n## 2026-12-24, entry 531: checks\n\n### 3. Build it (issue 7)\n")
    check("a note whose entry section is headed with a report is recognized (entry 533)",
          built_from_report([("You can set a bull aside. (Entry 532, 3a)", "new")], log) == "Entry 532, 3a, headed with issues 95")
    check("a section with no report in its heading, another entry and an internal note are left alone (entry 533)",
          all(built_from_report([n], log) is None for n in [("A thing. (Entry 532, 4)", "new"), ("A thing. (Entry 532)", "new"),
                                                           ("A thing. (Entry 530, 3)", "new"), ("A thing. (Entry 532, 3)", "internal")]))
    check("a fix that closes a crash report is recognized", CLOSES_REPORT.search("Crash report 37 (nightly 204)") is not None
          and CLOSES_REPORT.search("grouplab-crash-reports#36") is not None and CLOSES_REPORT.search("an error report") is None)
    pair = [("A bull keeps every hole nearest it.", "fixed"), ("The question opens from Fix holes.", "new")]
    post = [("discord", 1)]
    check("a fix and a new thing with one Reported-via is refused until it says which (entry 536)",
          "Reported-for" in (speaks_for("Reported-via: Discord", pair, post)[1] or ""))
    check("Reported-for: both credits each, and change credits the new one alone (entry 536)",
          speaks_for("Reported-for: both", pair, post) == ([post, post], None)
          and speaks_for("Reported-for: change", pair, post) == ([None, post], None))
    check("a wrong word, or no Reported-via beside it, is refused (entry 536)",
          speaks_for("Reported-for: them", pair, post)[1] is not None and speaks_for("Reported-for: fix", pair, [])[1] is not None)
    check("one kind of note, or an internal one beside a fix, needs no Reported-for (entry 536)",
          speaks_for("", pair[:1], post) == (None, None) and speaks_for("", [pair[0], ("Checks.", "internal")], post) == (None, None))
    print("release-notes self-test: " + ("passed" if not failed else f"{failed} failed"))
    return 1 if failed else 0


def newest_published():
    """The newest nightly's tag, whatever its number, for checking the notes of everything pushed since it (entry 452)."""
    out = subprocess.run(["git", "tag", "--list", "v*-nightly.*"], capture_output=True, text=True, check=True).stdout.split()
    numbered = [(n, t) for t in out if (n := nightly_number(t)) is not None]
    return max(numbered)[1] if numbered else ""


def check(head):
    """NOTES-FROM-PLANNING.md entry 452 section 3. Seven nightlies were lost because a trailer was refused at "Write the notes", after
    every build had finished. CI runs this on every push instead, so a note that will be refused is red on the commit that wrote it,
    and is put right in docs/release-note-corrections.json by the next commit, long before a nightly needs it."""
    previous = newest_published()
    _, wrong = build_notes("the next nightly", head, previous)
    if wrong:
        print(f"These release notes, pushed since {previous or 'the first build'}, would stop the next nightly's notes:", file=sys.stderr)
        for line in wrong:
            print("  " + line, file=sys.stderr)
        print("\nPut each right in docs/release-note-corrections.json, by the commit's full hash. See NOTES-FROM-PLANNING.md entry 132.",
              file=sys.stderr)
        return 1
    print(f"every release note since {previous or 'the first build'} can be published")
    return 0


def fallback(version, sha):
    """Entry 452 section 3: the notes a nightly is published with when its own were refused, rather than no nightly at all. The
    version, the commit and the list of commits since the build before, in a shooter's words; the run carries a warning."""
    previous = previous_published(version)
    since = f"{previous}...{sha}" if previous else sha
    return "\n".join([
        f"GroupLab {version}.",
        "",
        "**What you will notice**",
        "",
        "- The notes for this build could not be written in time, so it was published with this short note instead of waiting for them. "
        "(Entry 452)",
        "",
        f"[Every change in this build](https://github.com/oRAirwolf/grouplab/compare/{since}), from commit `{sha[:7]}`.",
        "",
    ])


def main():
    if len(sys.argv) > 1 and sys.argv[1] == "--self-test":
        return self_test()

    if len(sys.argv) > 1 and sys.argv[1] == "--check":
        return check(sys.argv[2] if len(sys.argv) > 2 else "HEAD")

    if len(sys.argv) > 3 and sys.argv[1] == "--fallback":
        print(fallback(sys.argv[2], sys.argv[3]))
        return 0

    if len(sys.argv) > 1 and sys.argv[1] == "--mark-gone":
        return mark_gone()

    if len(sys.argv) > 1 and sys.argv[1] == "--missing":
        version = sys.argv[2] if len(sys.argv) > 2 else "this build"
        head = sys.argv[3] if len(sys.argv) > 3 else "HEAD"
        previous = sys.argv[4] if len(sys.argv) > 4 and sys.argv[4] else previous_published(version)
        return missing(version, head, previous)

    if len(sys.argv) > 2 and sys.argv[1] == "--versions":
        out = sys.argv[2]
        version = sys.argv[3] if len(sys.argv) > 3 else "this build"
        head = sys.argv[4] if len(sys.argv) > 4 else "HEAD"
        count = int(sys.argv[5]) if len(sys.argv) > 5 else VERSIONS_CARRIED
        return versions_file(out, version, head, count)

    version = sys.argv[1] if len(sys.argv) > 1 else "this build"
    head = sys.argv[2] if len(sys.argv) > 2 else "HEAD"
    previous = sys.argv[3] if len(sys.argv) > 3 and sys.argv[3] else previous_published(version)

    text, wrong = build_notes(version, head, previous)
    if wrong:
        print("These release notes cannot be published:", file=sys.stderr)
        for line in wrong:
            print("  " + line, file=sys.stderr)
        print("\nFix the Release-note trailer on those commits. See NOTES-FROM-PLANNING.md entry 132 section 1.", file=sys.stderr)
        return 1

    print(text)
    return 0


if __name__ == "__main__":
    sys.exit(main())
