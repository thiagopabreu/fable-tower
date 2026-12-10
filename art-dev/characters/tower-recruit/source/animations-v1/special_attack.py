"""Generate the Golpe Certeiro poses in a new or empty frames directory."""
import argparse
import hashlib
import math
from pathlib import Path
import shutil

from master_pose import hinge, place, project, read_master, split, torso_and_legs, write_frame

# Body offset, hands (sword / support), blade tip, and elbow bend direction.
# Facing is the master view. A negative x moves screen-left.
POSES = {
    1: ((-1, 2), (18, 39), (46, 30), (4, 55), (1, 1)),
    2: ((0, 2), (28, 22), (31, 24), (10, 11), (-1, 1)),
    3: ((0, 3), (29, 13), (33, 14), (10, 4), (-1, 1)),
    4: ((1, 1), (36, 22), (38, 25), (42, 2), (-1, 1)),
    5: ((3, 4), (41, 34), (38, 32), (51, 53), (1, -1)),
    6: ((3, 5), (41, 38), (38, 35), (49, 58), (1, -1)),
    7: ((1, 2), (26, 39), (43, 31), (17, 58), (-1, 1)),
}


def sleeve_overlap(image, a, b, width, pixels):
    """Expose the dark sleeve under a joint when the source's near edge rotates away."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    length = max(.01, dx * dx + dy * dy)
    for y in range(math.floor(min(a[1], b[1]) - width), math.ceil(max(a[1], b[1]) + width) + 1):
        for x in range(math.floor(min(a[0], b[0]) - width), math.ceil(max(a[0], b[0]) + width) + 1):
            t = max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / length))
            distance = math.hypot(x - a[0] - t * dx, y - a[1] - t * dy)
            if distance < width:
                image[x, y] = pixels[0 if distance > width - .8 else 1]


def trim_cutout_edges(image, center):
    """A held sword and the whole body form one silhouette; drop isolated mask flecks."""
    joined = {center}
    pending = [center]
    while pending:
        x, y = pending.pop()
        for ox in (-1, 0, 1):
            for oy in (-1, 0, 1):
                point = (x + ox, y + oy)
                if point in image and point not in joined:
                    joined.add(point)
                    pending.append(point)
    if len(image) - len(joined) > 4:
        raise ValueError("A body component lost its connection to the pose")
    return {point: image[point] for point in joined}


def draw_pose(layers, pose):
    (dx, dip), right, left, tip, bends = pose
    shoulder_r = (25 + dx, 25 + dip)
    shoulder_l = (40 + dx, 26 + dip)
    elbow_r = hinge(shoulder_r, right, 8, 8, bends[0])
    elbow_l = hinge(shoulder_l, left, 8, 7, bends[1])
    image = {}
    torso_and_legs(image, layers["body"], dx, dip)
    fabric = (layers["rupper"][23, 29], layers["rupper"][24, 27])
    for shoulder, elbow, hand in ((shoulder_l, elbow_l, left), (shoulder_r, elbow_r, right)):
        sleeve_overlap(image, shoulder, elbow, 2.45, fabric)
        sleeve_overlap(image, elbow, hand, 1.85, fabric)
    project(image, layers["lupper"], (40, 26), (44, 33), shoulder_l, elbow_l)
    project(image, layers["rupper"], (25, 25), (21, 32), shoulder_r, elbow_r)
    # The pauldron stays seated on the shoulder as the sleeve turns underneath.
    for name, last_row in (("rupper", 26), ("lupper", 27)):
        place(image, {p: c for p, c in layers[name].items() if p[1] <= last_row}, dx, dip)
    place(image, layers["head"], dx, dip)
    project(image, layers["lfore"], (44, 33), (47, 28), elbow_l, left)
    project(image, layers["rfore"], (21, 32), (18, 39), elbow_r, right)
    project(image, layers["blade"], (18, 39), (5, 56), right, tip)
    place(image, layers["lhand"], left[0] - 47, left[1] - 28)
    place(image, layers["rhand"], right[0] - 18, right[1] - 39)
    return trim_cutout_edges(image, (32 + dx, 36 + dip))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    master = Path(__file__).resolve().parents[2] / "master" / "tower-recruit-master-v1.png"
    if hashlib.sha256(master.read_bytes()).hexdigest() != "f4ceb8fd74cd4fc2d4ab3b1c7dd12dfff9fab19d57830c3121916a01b1308314":
        raise ValueError("Expected the official Master Sprite v1")
    args.output.mkdir(exist_ok=True, parents=True)
    if any(args.output.glob("*.png")):
        raise FileExistsError("Choose an empty PNG output directory")
    layers = split(read_master(master))
    for index in range(9):
        path = args.output / f"{index:02d}.png"
        if index in POSES:
            write_frame(path, draw_pose(layers, POSES[index]))
        else:
            shutil.copyfile(master, path)


if __name__ == "__main__":
    main()
