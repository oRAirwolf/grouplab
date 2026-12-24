#!/usr/bin/env python3
"""What App Store Connect's API lets this project's key do for GroupLab Dev on a cable, without Alan at developer.apple.com.

NOTES-FROM-PLANNING.md entry 531, request 61. The key is the one the nightly uploads with. Every line printed is a count, a name this
project chose, or Apple's own refusal: never a device's identifier, a certificate, a profile's contents or a tester.

    python3 scripts/apple-dev.py --look       reads only: what the key may see, and what GroupLab Dev still lacks
"""
from __future__ import annotations

import argparse
import importlib.util
import os
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
BUNDLE = "org.grouplab.app.dev"


def testflight():
    """scripts/testflight.py, whose signed calls these are."""
    spec = importlib.util.spec_from_file_location("testflight", HERE / "testflight.py")
    module = importlib.util.module_from_spec(spec)
    sys.modules["testflight"] = module
    spec.loader.exec_module(module)
    return module


def look(apple, refused) -> list[str]:
    said = []

    def read(what: str, path: str, words) -> None:
        try:
            said.append(f"{what}: {words(apple.call('GET', path).get('data', []))}")
        except refused as error:
            said.append(f"{what}: refused, {error}")

    def attributes(rows):
        return [r["attributes"] for r in rows]

    read("bundle identifiers", "/v1/bundleIds?limit=200", lambda rows: ", ".join(sorted(a["identifier"] for a in attributes(rows) if a["identifier"].startswith("org.grouplab"))) or "none of GroupLab's")
    read("certificates", "/v1/certificates?limit=200", lambda rows: ", ".join(sorted(a["certificateType"] for a in attributes(rows))) or "none")
    read("devices", "/v1/devices?limit=200", lambda rows: f"{len(rows)} registered" + "".join(f"; {a.get('deviceClass')} {a.get('status')}" for a in attributes(rows)))
    read("profiles", "/v1/profiles?limit=200", lambda rows: "; ".join(sorted(f"{a['profileType']} {a['profileState']}" for a in attributes(rows))) or "none")
    app = apple.app("org.grouplab.app")
    read("TestFlight groups", f"/v1/apps/{app}/betaGroups?limit=50", lambda rows: "; ".join(
        f"{a['name']}: {'internal' if a.get('isInternalGroup') else 'external'}, every build by itself {a.get('hasAccessToAllBuilds')}" for a in attributes(rows)))
    said.append(f"GroupLab Dev's application record: {'there' if apple.app(BUNDLE) else 'not there (the API cannot make one)'}")
    return said


def main() -> int:
    parser = argparse.ArgumentParser(description="What the App Store Connect key can do for GroupLab Dev.")
    parser.add_argument("--look", action="store_true", required=True)
    parser.parse_args()
    module = testflight()
    apple = module.Apple(os.environ["APPLE_API_ISSUER_ID"], os.environ["APPLE_API_KEY_ID"], module.key_text(os.environ["APPLE_API_KEY_P8"]))
    print("\n".join(look(apple, module.Refused)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
