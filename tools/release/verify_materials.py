"""Check the current game and store PNG/JPEGs against an existing Korean ledger.
Run from the repository root with output/08-권리와AI/이미지대장.csv and output/06-상점자료.
A matching hash proves only that the reviewed file has not changed.
"""
import argparse
import csv
import hashlib
import sys
from pathlib import Path


def check(ledger, store):
    with ledger.open(encoding="utf-8-sig", newline="") as handle:
        entries = list(csv.DictReader(handle))
    expected = {row["상대 경로"]: row["SHA256"] for row in entries}
    if not expected or len(expected) != len(entries):
        raise ValueError("Missing or repeated asset key")
    root = Path("game/Assets/_Project")
    assets = {p.relative_to(root).as_posix(): p for p in (root/"Resources").rglob("*")
              if p.is_file() and p.suffix.lower() in {".png", ".jpg", ".jpeg", ".psd", ".tga", ".webp"}}
    assets.update({p.relative_to(root).as_posix():p for p in (root/"Art").rglob("*.png")})
    assets.update({p.as_posix(): p for p in Path("art/store").glob("orbit-*.png")})
    assets.update({p.relative_to(store).as_posix(): p for p in store.rglob("*")
                   if p.is_file() and p.suffix.lower() in {".png", ".jpg", ".jpeg", ".webp"}})
    errors = 0
    for name in sorted(expected.keys() | assets.keys()):
        if name not in assets:
            print("MISSING", name)
        elif name not in expected:
            print("NEW", name)
        elif hashlib.sha256(assets[name].read_bytes()).hexdigest() != expected[name]:
            print("CHANGED", name)
        else:
            continue
        errors += 1
    print(f"{len(assets)} files, {errors} differences")
    return errors


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ledger", type=Path)
    parser.add_argument("store", type=Path)
    args = parser.parse_args()
    sys.exit(int(check(args.ledger, args.store) != 0))
