#!/usr/bin/env python3
"""Entry 532 section 5: the words for the day Google Play opens still fit the files they go into, without contacting Google."""
import subprocess
import sys
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "play-launch.py"
failed = [a for a in ("--self-test", "--check") if subprocess.run([sys.executable, str(SCRIPT), a]).returncode]
if failed:
    print("FAILED: " + ", ".join(failed) + ". A sentence docs/play-launch.json replaces was edited: put its new words there under \"old\" too.")
sys.exit(1 if failed else 0)
