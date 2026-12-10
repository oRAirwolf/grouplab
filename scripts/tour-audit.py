"""The guided demo's weekly audit, NOTES-FROM-PLANNING.md entry 526 section 2.

Reads a folder of step pictures and findings written by the tour tests (GROUPLAB_TOUR_PICTURES), each picture named
<platform>--<combination>--<step>.png, and the findings-<platform>.tsv files beside them, and:

  contact   one contact sheet per platform, a row for each combination and a column for each step, small enough to look at;
  compare   which pictures changed since last week's accepted set (a manifest of picture hashes), so a quiet week costs little;
  report    the text of the week's tour-audit issue: the counts, every finding that fails, the known ones, and what changed.

    python scripts/tour-audit.py contact <pictures> <out folder>
    python scripts/tour-audit.py compare <pictures> <last manifest.json or -> <out manifest.json> <out changed.txt>
    python scripts/tour-audit.py report <pictures> <changed.txt> <run url>
    python scripts/tour-audit.py --self-test
"""

import hashlib
import json
import re
import sys
from pathlib import Path

NAME = re.compile(r"^(?P<platform>[a-z]+)--(?P<combo>.+)--(?P<step>\d\d)\.png$")
THUMB = 180


def pictures(folder):
    """{platform: {combo: {step: path}}} from the folder's step pictures."""
    found = {}
    for path in sorted(Path(folder).glob("*.png")):
        m = NAME.match(path.name)
        if m:
            found.setdefault(m["platform"], {}).setdefault(m["combo"], {})[int(m["step"])] = path
    return found


def contact(folder, out):
    from PIL import Image, ImageDraw

    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    made = []
    for platform, combos in pictures(folder).items():
        steps = max(max(s) for s in combos.values())
        label = 260
        rows = []
        for combo, shots in combos.items():
            heights = []
            thumbs = {}
            for step, path in shots.items():
                with Image.open(path) as image:
                    image = image.convert("RGB")
                    scale = THUMB / max(image.width, image.height)
                    thumbs[step] = image.resize((max(1, int(image.width * scale)), max(1, int(image.height * scale))))
                    heights.append(thumbs[step].height)
            rows.append((combo, thumbs, max(heights)))
        width = label + steps * (THUMB + 6)
        height = sum(h + 8 for _, _, h in rows) + 24
        sheet = Image.new("RGB", (width, height), (250, 250, 250))
        draw = ImageDraw.Draw(sheet)
        for step in range(1, steps + 1):
            draw.text((label + (step - 1) * (THUMB + 6) + 4, 4), str(step), fill=(0, 0, 0))
        y = 24
        for combo, thumbs, h in rows:
            draw.text((4, y + 4), combo.replace("-", " ")[:40], fill=(0, 0, 0))
            for step, thumb in thumbs.items():
                sheet.paste(thumb, (label + (step - 1) * (THUMB + 6), y))
            y += h + 8
        target = out / f"contact-{platform}.png"
        sheet.save(target, optimize=True)
        made.append(target.name)
    print(f"contact sheets: {', '.join(made) or 'none, no pictures'}")
    return 0


def manifest(folder):
    return {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in sorted(Path(folder).glob("*.png")) if NAME.match(path.name)}


def compare(folder, last, out_manifest, out_changed):
    now = manifest(folder)
    before = json.loads(Path(last).read_text(encoding="utf-8")) if last != "-" and Path(last).is_file() else {}
    changed = sorted(name for name, digest in now.items() if before.get(name) != digest)
    Path(out_manifest).write_text(json.dumps(now, indent=1) + "\n", encoding="utf-8", newline="\n")
    Path(out_changed).write_text("".join(name + "\n" for name in changed), encoding="utf-8", newline="\n")
    print(f"{len(now)} pictures, {len(changed)} changed since {'last week' if before else 'nothing to compare with'}")
    return 0


def findings(folder):
    """[(platform, combo, steps, failing [..], known [..])] from the findings files."""
    rows = []
    for tsv in sorted(Path(folder).glob("findings-*.tsv")):
        for line in tsv.read_text(encoding="utf-8").splitlines():
            parts = line.split("\t")
            if parts[0]:
                rows.append([parts[0], parts[1], int(parts[2]), [], []])
            elif rows and len(parts) > 3:
                text = parts[3]
                (rows[-1][4] if text.startswith("(known) ") else rows[-1][3]).append(text.removeprefix("(known) "))
    return rows


def report(folder, changed_file, url):
    rows = findings(folder)
    changed = [n for n in Path(changed_file).read_text(encoding="utf-8").splitlines() if n] if Path(changed_file).is_file() else []
    steps = sum(r[2] for r in rows)
    failing = [f for r in rows for f in r[3]]
    known = [f for r in rows for f in r[4]]
    platforms = sorted({r[0] for r in rows})
    lines = [
        "The guided demo's weekly audit (NOTES-FROM-PLANNING.md entry 526): every step at every size, scale, text size and look in "
        "tests/tour-matrix.json, checked by machine, with a picture of each.",
        "",
        f"- {len(rows)} combinations on {', '.join(platforms) or 'no platform'}, {steps} steps checked.",
        f"- {len(failing)} finding{'s' if len(failing) != 1 else ''} failing, {len(known)} known and accepted.",
        f"- {len(changed)} picture{'s' if len(changed) != 1 else ''} changed since last week's accepted set.",
        f"- The contact sheets and every picture: {url}",
        "",
        "Code's part (CLAUDE.md): look at the pictures that changed or failed a check, fix what is wrong, then close this issue with "
        "the commit, or close it saying \"looked at, nothing to fix\".",
    ]
    if failing:
        lines += ["", "## Failing", ""] + [f"- {f}" for f in failing[:80]]
    if known:
        lines += ["", "## Known and accepted", ""] + [f"- {f}" for f in known[:40]]
    if changed:
        lines += ["", "## Changed pictures", ""] + [f"- {n}" for n in changed[:120]]
    print("\n".join(lines))
    return 0


def self_test():
    import tempfile

    failed = 0

    def check(what, ok):
        nonlocal failed
        print(("ok   " if ok else "FAIL ") + what)
        failed += 0 if ok else 1

    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        (root / "phone--small-android--01.png").write_bytes(b"a")
        (root / "phone--small-android--02.png").write_bytes(b"b")
        (root / "notes.png").write_bytes(b"c")
        (root / "findings-phone.tsv").write_text("phone\tsmall Android\t13\t2\n\t\t\tphone, x, step 1: d: one\n\t\t\t(known) phone, x, step 2: d: two\n", encoding="utf-8")
        found = pictures(root)
        check("pictures are read by platform, combination and step, and other files left out", found == {"phone": {"small-android": {1: root / "phone--small-android--01.png", 2: root / "phone--small-android--02.png"}}})
        rows = findings(root)
        check("findings split into failing and known", rows == [["phone", "small Android", 13, ["phone, x, step 1: d: one"], ["phone, x, step 2: d: two"]]])
        last = root / "last.json"
        last.write_text(json.dumps({"phone--small-android--01.png": hashlib.sha256(b"a").hexdigest()}), encoding="utf-8")
        compare(root, str(last), root / "now.json", root / "changed.txt")
        check("only a changed or new picture is listed", (root / "changed.txt").read_text(encoding="utf-8").split() == ["phone--small-android--02.png"])
    print("tour-audit self-test: " + ("passed" if not failed else f"{failed} failed"))
    return 1 if failed else 0


def main(argv):
    if argv[1:2] == ["--self-test"]:
        return self_test()
    if argv[1:2] == ["contact"] and len(argv) == 4:
        return contact(argv[2], argv[3])
    if argv[1:2] == ["compare"] and len(argv) == 6:
        return compare(*argv[2:6])
    if argv[1:2] == ["report"] and len(argv) == 5:
        return report(*argv[2:5])
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
