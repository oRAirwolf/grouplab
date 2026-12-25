"""The weekly look at the server's Oracle boot volume backups, NOTES-FROM-PLANNING.md entry 462 section 5,
request 106, on since 2026-12-24.

This lists the server's boot volume backups with a key that can only read them, and says what is wrong in plain words: no backup in the
last twenty-six hours, or more than Oracle's free tier covers. It changes nothing and cannot delete anything; the key cannot either.

    python3 scripts/oracle-backups.py            reads OCI_USER, OCI_TENANCY, OCI_FINGERPRINT, OCI_REGION, OCI_KEY (and optionally
                                                 OCI_COMPARTMENT, the tenancy by default) from the environment
    python3 scripts/oracle-backups.py --self-test

Exit 0 when all is well or the key is not there yet (it says which), 1 when something is wrong, 2 when Oracle could not be asked.
"""

from __future__ import annotations

import os
import sys
import tempfile
from datetime import datetime, timedelta, timezone

MOST = 5
NEEDED = ["OCI_USER", "OCI_TENANCY", "OCI_FINGERPRINT", "OCI_REGION", "OCI_KEY"]


def judge(backups: list[dict], now: datetime) -> list[str]:
    """What is wrong with these backups, each {type, created, expires} with datetimes (expires may be None, kept until deleted).

    The schedule since 2026-10-09 (docs/RESTORE.md, entry 398): one a day at 09:00 UTC, kept four days, no weekly Full, so never more than
    the five Oracle's free tier covers. Oracle keeps the chain whole, so the newest restores everything whatever its type.
    """
    if not backups:
        return ["Oracle lists no boot volume backups at all."]
    wrong = []
    newest = max(b["created"] for b in backups)
    if now - newest > timedelta(hours=26):
        wrong.append(f"The newest backup is from {newest:%Y-%m-%d %H:%M} UTC, more than twenty-six hours ago; one is due every day at 09:00 UTC.")
    if len(backups) > MOST:
        wrong.append(f"There are {len(backups)} backups, more than the {MOST} Oracle's free tier covers, so it is keeping them longer than four days.")
    return wrong


def listed() -> list[dict]:
    import oci  # installed by the workflow only when the key is there

    with tempfile.NamedTemporaryFile("w", suffix=".pem", delete=False) as key:
        key.write(os.environ["OCI_KEY"])
    try:
        config = {"user": os.environ["OCI_USER"], "tenancy": os.environ["OCI_TENANCY"], "fingerprint": os.environ["OCI_FINGERPRINT"],
                  "region": os.environ["OCI_REGION"], "key_file": key.name}
        client = oci.core.BlockstorageClient(config)
        compartment = os.environ.get("OCI_COMPARTMENT") or os.environ["OCI_TENANCY"]
        items = oci.pagination.list_call_get_all_results(client.list_boot_volume_backups, compartment).data
    finally:
        os.unlink(key.name)
    return [{"type": b.type, "created": b.time_created, "expires": b.expiration_time} for b in items if b.lifecycle_state == "AVAILABLE"]


def refusal(error: Exception) -> str:
    """The error's kind with Oracle's status and one-word code; never its message, which can name the account."""
    said = [type(error).__name__] + [str(x) for x in (getattr(error, "status", None), getattr(error, "code", None)) if x]
    return " ".join(said)


def main() -> int:
    missing = [n for n in NEEDED if not os.environ.get(n)]
    if missing:
        print("Oracle backups: not checked; the read-only key is not set up yet (request 106 in docs/notes/for-alan.md).")
        return 0
    try:
        backups = listed()
    except Exception as error:  # the SDK raises its own kinds; the message is Oracle's and carries no secret
        print(f"Oracle backups: Oracle could not be asked ({refusal(error)}).")
        return 2
    now = datetime.now(timezone.utc)
    wrong = judge(backups, now)
    newest = max((b["created"] for b in backups), default=None)
    print(f"Oracle backups: {len(backups)} available" + (f", newest {newest:%Y-%m-%d %H:%M} UTC." if newest else "."))
    for line in wrong:
        print("- " + line)
    return 1 if wrong else 0


def self_test() -> int:
    now = datetime(2026, 10, 21, 13, 30, tzinfo=timezone.utc)
    day = timedelta(days=1)

    def daily(count: int, newest: datetime) -> list[dict]:
        return [{"type": "INCREMENTAL", "created": newest - i * day, "expires": newest + (4 - i) * day} for i in range(count)]

    today = now - timedelta(hours=4)
    checks = [
        ("four days of daily backups are well, with no Full", judge(daily(4, today), now) == []),
        ("five in the minutes between are well", judge(daily(5, today), now) == []),
        ("a day missed is said", any("twenty-six hours" in w for w in judge(daily(4, today - day), now))),
        ("more than the free tier covers is said", any("free tier" in w for w in judge(daily(6, today), now))),
        ("none at all is said", any("no boot volume backups" in w for w in judge([], now))),
    ]
    for name, ok in checks:
        print(("ok   " if ok else "FAIL ") + name)
    return 0 if all(ok for _, ok in checks) else 1


if __name__ == "__main__":
    sys.exit(self_test() if "--self-test" in sys.argv else main())
