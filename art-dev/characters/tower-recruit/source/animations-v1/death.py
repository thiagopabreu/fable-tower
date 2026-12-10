"""Seven individually posed drawings for the Recruta's fall. Python 3."""
import argparse
import math
from pathlib import Path

from master_pose import project, read_master, split, write_frame
from run import leg_segments, REST
from special_attack import sleeve_overlap, trim_cutout_edges

# Pelvis, neck, head tilt (degrees); knees, ankles, toes; elbows, hands and blade tip.
# Drawings 04–06 settle on the same ground plane. The blade and fingertips finish last.
POSES = (
    ((31,38),(31,25),-4,  ((24,46),(23,50),(21,53)),((40,48),(41,55),(44,61)),
     (21,32),(17,40),(45,34),(47,32),(5,57)),
    ((30,43),(29,30),-10, ((24,49),(25,52),(22,54)),((38,52),(41,56),(44,61)),
     (19,36),(17,43),(43,34),(45,37),(5,60)),
    ((30,48),(25,36),-24, ((25,55),(31,55),(34,54)),((39,53),(42,57),(44,61)),
     (16,42),(17,47),(39,37),(42,41),(3,61)),
    ((32,50),(22,41),-46, ((30,55),(36,52),(39,50)),((42,54),(46,56),(48,61)),
     (17,49),(21,52),(33,38),(38,41),(3,62)),
    ((35,50),(23,46),-62, ((42,47),(45,44),(48,44)),((45,52),(51,55),(54,59)),
     (20,58),(25,55),(29,37),(33,40),(6,62)),
    ((35,51),(23,47),-66, ((42,48),(46,45),(49,45)),((45,53),(51,56),(55,59)),
     (21,59),(25,56),(29,38),(33,41),(5,61)),
    ((35,51),(23,47),-67, ((42,48),(46,45),(49,45)),((45,53),(51,56),(55,59)),
     (22,59),(25,56),(29,38),(34,42),(4,60)),
)


def locate(point, a, b, target_a, target_b):
    """Map a landmark through the same joint transform as its original pixels."""
    ux, uy = b[0] - a[0], b[1] - a[1]
    vx, vy = target_b[0] - target_a[0], target_b[1] - target_a[1]
    s, t = math.hypot(ux, uy), math.hypot(vx, vy)
    ux, uy = ux/s, uy/s
    x, y = point[0] - a[0], point[1] - a[1]
    along, across = (x*ux + y*uy)/s, -x*uy + y*ux
    return (target_a[0] + along*vx - across*vy/t,
            target_a[1] + along*vy + across*vx/t)


def leg(image, segments, side, pelvis, joints):
    src = REST[side]
    near = side == "l"
    hip = (pelvis[0] + (3 if near else -3), pelvis[1] + (1 if near else 0))
    target = (hip, *joints)
    samples = ((40,47),(38,45)) if near else ((24,44),(25,42))
    fabric = tuple(segments[side][0][p] for p in samples)
    for i, radius in enumerate((3.1 if near else 2.8, 2 if near else 1.7)):
        sleeve_overlap(image, target[i], target[i+1], radius, fabric)
    for i in range(3):
        project(image, segments[side][i], src[i], src[i+1], target[i], target[i+1])


def arm(image, layers, side, target_shoulder, elbow, palm):
    shoulder, joint, hand = (((25,25),(21,32),(18,39)) if side == "r" else ((40,26),(44,33),(47,28)))
    sleeve = (layers["rupper"][23,29], layers["rupper"][24,27])
    sleeve_overlap(image, target_shoulder, elbow, 2.35, sleeve)
    sleeve_overlap(image, elbow, palm, 1.75, sleeve)
    project(image, layers[side+"upper"], shoulder, joint, target_shoulder, elbow)
    project(image, layers[side+"fore"], joint, hand, elbow, palm)
    # Rotate each fist with its forearm, maintaining original glove/skin volume.
    dx, dy = palm[0]-elbow[0], palm[1]-elbow[1]
    scale = math.dist(joint, hand) / max(1, math.hypot(dx,dy))
    back = (palm[0]-dx*scale, palm[1]-dy*scale)
    project(image, layers[side+"hand"], joint, hand, back, palm)


def render(layers, torso, legs, pose):
    pelvis, neck, tilt, rleg, lleg, re, rh, le, lh, tip = pose
    anchor, joint = (32,37),(33,24)
    rs = locate((25,25), anchor, joint, pelvis, neck)
    ls = locate((40,26), anchor, joint, pelvis, neck)
    image = {}
    leg(image, legs, "r", pelvis, rleg)
    leg(image, legs, "l", pelvis, lleg)
    arm(image, layers, "l", ls, le, lh)
    project(image, torso, anchor, joint, pelvis, neck)
    arm(image, layers, "r", rs, re, rh)
    # Armor follows the upper trunk. The head turns separately into the floor.
    for name, edge in (("rupper",26),("lupper",27)):
        caps = {p:c for p,c in layers[name].items() if p[1] <= edge}
        project(image, caps, anchor, joint, pelvis, neck)
    angle = math.radians(tilt)
    crown = (neck[0] + 13*math.sin(angle), neck[1] - 13*math.cos(angle))
    project(image, layers["head"], joint,(33,11), neck,crown)
    project(image, layers["blade"], (18,39),(5,56), rh,tip)
    # At rest the declining grip still overlaps the hilt with no free-floating blade.
    return trim_cutout_edges(image, pelvis)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    output = parser.parse_args().output
    output.mkdir(parents=True, exist_ok=True)
    if any(output.glob("*.png")):
        raise FileExistsError("Choose an empty PNG output directory")
    master = Path(__file__).resolve().parents[2] / "master/tower-recruit-master-v1.png"
    layers = split(read_master(master))
    torso, legs = leg_segments(layers["body"])
    for i, pose in enumerate(POSES):
        write_frame(output/f"{i:02}.png", render(layers, torso, legs, pose))


if __name__ == "__main__":
    main()
