"""Articulate eight in-place running poses from the official master. Python 3."""
import argparse
import hashlib
from pathlib import Path

from master_pose import hinge, place, project, read_master, split, write_frame
from special_attack import sleeve_overlap, trim_cutout_edges

# Dip, right and left knee/ankle/toe, sword hand, free hand, sword tip.
# Right is on the far side of the camera. The near foot lands lower in screen space.
POSES = [
    (0,  ((33,46),(32,52),(35,56)), ((40,46),(34,49),(31,48)), (18,36),(49,27),(3,51)),
    (2,  ((33,48),(30,52),(33,56)), ((41,47),(33,45),(30,43)), (19,37),(49,28),(4,52)),
    (0,  ((27,48),(26,52),(28,56)), ((44,44),(40,50),(42,54)), (21,37),(47,29),(7,53)),
    (-2, ((25,45),(22,48),(21,51)), ((44,43),(42,50),(45,55)), (23,37),(45,30),(10,54)),
    (0,  ((28,45),(24,46),(21,46)), ((41,48),(41,56),(45,61)), (24,38),(43,31),(11,55)),
    (2,  ((29,46),(22,44),(20,43)), ((41,50),(38,56),(42,61)), (24,39),(44,32),(11,56)),
    (0,  ((33,44),(32,48),(34,51)), ((35,49),(33,55),(35,60)), (21,38),(46,30),(7,54)),
    (-2, ((35,43),(33,49),(36,53)), ((30,46),(26,49),(24,52)), (19,36),(48,28),(4,51)),
]

REST = {
    "r": ((28,39),(25,46),(23,50),(21,53)),
    "l": ((36,39),(40,48),(41,55),(44,61)),
}


def leg_segments(body):
    legs = {"r":[{}, {}, {}], "l":[{}, {}, {}]}
    pelvis = {}
    for (x, y), color in body.items():
        if y <= 37 or (y <= 39 and 30 <= x <= 34):
            pelvis[x, y] = color
            continue
        side = "r" if x < 32 else "l"
        _, knee, ankle, _ = REST[side]
        part = 0 if y <= knee[1] else (1 if y < ankle[1] else 2)
        legs[side][part][x, y] = color
    return pelvis, legs


def draw_leg(image, legs, side, dip, joints):
    source = REST[side]
    hip = (source[0][0], source[0][1] + dip)
    target = (hip, *joints)
    colors = legs[side][0]
    fabric = ((colors[24,44], colors[25,42]) if side == "r" else (colors[40,47], colors[38,45]))
    for i, radius in enumerate((2.6 if side == "r" else 3.4, 1.6 if side == "r" else 2.2)):
        sleeve_overlap(image, target[i], target[i + 1], radius, fabric)
    for i in range(3):
        project(image, legs[side][i], source[i], source[i + 1], target[i], target[i + 1])


def draw_pose(layers, pelvis, legs, pose):
    dip, right_leg, left_leg, right, left, tip = pose
    image = {}
    draw_leg(image, legs, "r", dip, right_leg)
    draw_leg(image, legs, "l", dip, left_leg)
    # A small forward lean keeps the face looking along the direction of travel.
    for (x, y), color in pelvis.items():
        image[x + max(0, round((38 - y) * .09)), y + dip] = color
    shoulder_r, shoulder_l = (26,25 + dip), (41,26 + dip)
    elbow_r = hinge(shoulder_r, right, 7.5, 7.5, 1)
    elbow_l = hinge(shoulder_l, left, 7, 7, 1)
    sleeve = (layers["rupper"][23,29], layers["rupper"][24,27])
    for shoulder, elbow, hand in ((shoulder_r, elbow_r, right), (shoulder_l, elbow_l, left)):
        sleeve_overlap(image, shoulder, elbow, 2.3, sleeve)
        sleeve_overlap(image, elbow, hand, 1.8, sleeve)
    project(image, layers["rupper"], (25,25), (21,32), shoulder_r, elbow_r)
    project(image, layers["lupper"], (40,26), (44,33), shoulder_l, elbow_l)
    for part, last in (("rupper",26),("lupper",27)):
        place(image, {p: c for p,c in layers[part].items() if p[1] <= last}, 1, dip)
    place(image, layers["head"], 2, dip)
    project(image, layers["rfore"], (21,32), (18,39), elbow_r, right)
    project(image, layers["lfore"], (44,33), (47,28), elbow_l, left)
    project(image, layers["blade"], (18,39), (5,56), right, tip)
    place(image, layers["rhand"], right[0] - 18, right[1] - 39)
    place(image, layers["lhand"], left[0] - 47, left[1] - 28)
    return trim_cutout_edges(image, (32,36 + dip))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    output = parser.parse_args().output
    master = Path(__file__).resolve().parents[2] / "master/tower-recruit-master-v1.png"
    if hashlib.sha256(master.read_bytes()).hexdigest() != "f4ceb8fd74cd4fc2d4ab3b1c7dd12dfff9fab19d57830c3121916a01b1308314":
        raise ValueError("Expected the official Master Sprite v1")
    output.mkdir(exist_ok=True, parents=True)
    if any(output.glob("*.png")):
        raise FileExistsError("Choose an empty PNG output directory")
    layers = split(read_master(master))
    pelvis, legs = leg_segments(layers["body"])
    for i, pose in enumerate(POSES):
        write_frame(output / f"{i:02d}.png", draw_pose(layers, pelvis, legs, pose))


if __name__ == "__main__":
    main()
