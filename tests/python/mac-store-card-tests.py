"""Entry 530 finding 1: the download page's Mac App Store card, for each line external-status.md has really held since the Mac copy went in.

Run with: python tests/python/mac-store-card-tests.py
"""

import importlib.util
import sys
import tempfile
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]


def load(name: str, path: Path):
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


BUILD = load("site_build", REPO / "website" / "build.py")
CONSISTENCY = load("consistency", REPO / "scripts" / "consistency.py")

RELEASED = "- App Store, Mac: nothing newer to submit; on the App Store: version 1.0.275."
SUBMITTED = "- App Store, Mac: build 276 submitted for App Review as version 1.0.276, released by itself once approved."
WAITING = "- App Store, Mac: version 1.0.276 (build 276) is waiting for review; build 277 waits until the review ends."


class MacStoreCard(unittest.TestCase):
    def card(self, line: str) -> tuple[str, str]:
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "docs" / "notes").mkdir(parents=True)
            (root / "website").mkdir()
            (root / "docs" / "notes" / "external-status.md").write_text(line + "\n", encoding="utf-8")
            kept, BUILD.__file__ = BUILD.__file__, str(root / "website" / "build.py")
            try:
                return BUILD.mac_store_card()
            finally:
                BUILD.__file__ = kept

    def test_the_released_version_is_named(self):
        heading, words = self.card(RELEASED)
        self.assertEqual("In the Mac App Store", heading)
        self.assertIn("version 1.0.275", words)

    def test_a_newer_version_with_apple_never_takes_it_out_of_the_store(self):
        for line in (SUBMITTED, WAITING, ""):
            heading, words = self.card(line)
            self.assertEqual("In the Mac App Store", heading, line)
            self.assertNotIn("not in the Mac App Store", words)
        self.assertIn("Version 1.0.276 is waiting for review at Apple.", self.card(WAITING)[1])

    def test_the_weekly_check_sees_a_page_a_release_never_reached(self):
        words = self.card(RELEASED)[1]
        self.assertEqual([], CONSISTENCY.mac_card(f"<p>{words}</p>", RELEASED))
        self.assertEqual(1, len(CONSISTENCY.mac_card("<p>GroupLab is not in the Mac App Store yet</p>", RELEASED)))
        self.assertEqual([], CONSISTENCY.mac_card("<p>anything</p>", WAITING))


if __name__ == "__main__":
    unittest.main()
