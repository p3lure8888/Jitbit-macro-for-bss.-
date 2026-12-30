"""Check the package and recompute the documented counts from archived decisions."""
import csv
from hashlib import sha256
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
subprocess.run([sys.executable, str(ROOT / "tools/build.py"), "--check"], check=True)
sums = (ROOT / "SHA256SUMS").read_text().splitlines()
for line in sums:
    digest, filename = line.split("  ")
    if sha256((ROOT / filename).read_bytes()).hexdigest() != digest:
        raise SystemExit(f"Checksum mismatch for {filename}")
print(f"Verified {len(sums)} macro checksums")

with (ROOT / "tests/decisions.csv").open(newline="") as stream:
    rows = list(csv.DictReader(stream))
a = [r for r in rows if r["clip"] == "A"]
b = [r for r in rows if r["clip"] == "B"]


def check(label, actual, expected):
    if actual != expected:
        raise SystemExit(f"{label} mismatch, got {actual}, expected {expected}")
    print(label, actual)


for clip, size in [(a, 909), (b, 1205)]:
    if len(clip) != size or any(int(r["frame"]) != i for i, r in enumerate(clip)):
        raise SystemExit("Unexpected clip length or frame order")
    for row in clip:
        if row["plus_pan"] == "1" and row["plus_keys"] != "-":
            raise SystemExit("VistaPlus moved while panning")


def left(clip, builds):
    return [sum("A" in row[build + "_keys"] for row in clip) for build in builds]


pair = ("vista", "plus")
check("A 340–403 left", left(a[340:404], ("radar", *pair)), [44, 63, 63])
check("B 681–705 Haste", [sum(r[k + "_target"] == "haste" for r in b[681:706])
                           for k in pair], [0, 11])
check("B 681–705 left", left(b[681:706], pair), [0, 25])
check("B 706 target", [b[706][k + "_target"] for k in pair], ["coconut", "coconut"])
check("B camera drag", [sum(int(r[k + "_pan"]) for r in b) for k in pair], [533, 402])
