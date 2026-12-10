"""Four body-reaction poses drawn from the original Master's pixels."""
import argparse
import math
from pathlib import Path
import shutil

from master_pose import place, project, read_master, split, write_frame
from special_attack import trim_cutout_edges

# Head, high chest, pelvis, free hand, sword wrist and blade tip: offsets in pixels.
# The initial recoil is upstream of the bearing foot; its compression arrives later.
POSES = (
    ((-4,-2), (-3,-1), (-1,0), (-5,-2), (-2,-1), (0,0)),
    ((-3,3),  (-2,2),  (-1,2), (-5,0),  (-2,1),  (-1,1)),
    ((-1,1),  (0,0),   (0,1),  (-1,-1), (-1,0),  (0,0)),
)


def blend(a, b, t):
    t = min(1.0, max(0.0, t))
    return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t


def displacement(x, y, pose, arm):
    head, chest, hips, free, wrist, _ = pose
    if y < 26:
        offset = blend(head, chest, (y - 21) / 5)
    elif y < 38:
        offset = blend(chest, hips, (y - 26) / 12)
    else:
        # Different depths in the oblique camera. Each sole stays in its native row.
        sole = 52 if x < 31 else 60
        offset = blend(hips, (0,0), (y - 38) / (sole - 38))
    if arm == "l":
        offset = blend(offset, free, (x - 39) / 7)
    elif arm == "r":
        offset = blend(offset, wrist, min((26 - x) / 7, (y - 24) / 10))
    return offset


def render(layers, pose):
    head, _, _, _, wrist, blade = pose
    image = {}
    # Inverse lookup samples skin, leather and armor directly on the master grid.
    for arm, names in (("",("body",)), ("l",("lupper","lfore","lhand")), ("r",("rupper","rfore","rhand"))):
        region = {p: c for name in names for p,c in layers[name].items()}
        for y in range(64):
            for x in range(64):
                sx, sy = x, y
                for _ in range(5):
                    dx, dy = displacement(sx, sy, pose, arm)
                    sx, sy = x - dx, y - dy
                source = math.floor(sx + .5), math.floor(sy + .5)
                if source in region:
                    image[x, y] = region[source]
    place(image, layers["head"], *head)
    project(image, layers["blade"], (18,39), (5,56),
            (18 + wrist[0],39 + wrist[1]), (5 + blade[0],56 + blade[1]))
    return trim_cutout_edges(image, (32,36))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    output = parser.parse_args().output
    master = Path(__file__).resolve().parents[2] / "master/tower-recruit-master-v1.png"
    output.mkdir(parents=True, exist_ok=True)
    if any(output.glob("*.png")):
        raise FileExistsError("Choose an empty PNG output directory")
    layers = split(read_master(master))
    for index, pose in enumerate(POSES):
        write_frame(output / f"{index:02}.png", render(layers, pose))
    shutil.copyfile(master, output / "03.png")


if __name__ == "__main__":
    main()
