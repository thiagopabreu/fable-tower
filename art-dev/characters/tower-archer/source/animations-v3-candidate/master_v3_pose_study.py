"""Pose-only study of the Tower Archer's relaxed bow carry.

Each variant articulates the approved v1 pixel layers with the shared rig;
the user-supplied references are used only to guide the posture, never to copy
their art style, character, clothing, palette, or camera.
"""
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[5]
CHARACTERS = ROOT / "art-dev/characters"
sys.path.insert(0, str(CHARACTERS / "tower-archer/source/animations-v1"))
from rig import pose, render  # noqa: E402
from master_pose import write_frame  # noqa: E402

OUT = CHARACTERS / "tower-archer/master/v3-candidate"
STUDIES_DIR = CHARACTERS / "tower-archer/source/animations-v3-candidate"
STUDIES = {
    "variant-a": pose(elbow=(22, 31), grip=(14, 39, 0)),
    "variant-b": pose(elbow=(22, 30), grip=(15, 38, -3)),
    "variant-c": pose(elbow=(23, 31), grip=(16, 39, 0)),
}

for name, state in STUDIES.items():
    write_frame(STUDIES_DIR / f"{name}.png", render(state))

# Variant A keeps the complete lower stave and string outside the front leg.
write_frame(OUT / "tower-archer-master-v3.png", render(STUDIES["variant-a"]))
