"""Bola de Fogo (special_attack) for the approved Fire Mage. Python 3, standard library.

Reuses the cutout articulation of poses.py without rebuilding the approved clips.
The sphere is a separate layer composited over the hand: it follows the palm
while it condenses and detaches on the release frame. Projectile flight belongs
to the external effect layer and is not drawn here.
"""
import argparse
import hashlib
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from poses import FLAME_COLORS, MASTER, SHA, local, pose, read_master, render, segments, write_frame  # noqa: E402

SLUG = "special-attack"
DURATIONS = [80, 90, 110, 150, 50, 60, 70, 90, 100, 100]
RELEASE = 5

# Sphere patterns use the four approved palm-flame colours. Rows run top to
# bottom; the centre of each pattern sits on the palm anchor plus an offset.
ORBS = {
    "seed": (".r.", "aoy", ".o."),
    "gather": (".ra.", "raoa", "aoyo", ".oo."),
    "orb": (".rar.", "raooa", "aoyyo", "aoyyo", ".aoa."),
    "full": ("..r...", ".rara.", "raooar", "aoyyoa", "aoyyyo", ".aoyo.", "..oo.."),
    "pulse": ("...r..", ".rara.", "raoooa", "aoyyoa", "aoyyyo", ".ayyo.", "..oo.."),
    "loose": ("r.rar.", ".raooa", "raoyyo", ".aoyyo", "..aoa."),
}


def sphere(dst, s):
    kind = s.get("orb")
    if not kind:
        return
    dx, dy = s.get("orb_offset", (0, 0))
    hx, hy = local((48, 18), (45, 22), s["wrist"][:2], s["wrist"][2])
    pattern = ORBS[kind]
    top = round(hy + dy) - len(pattern) + 1
    left = round(hx + dx) - len(pattern[0]) // 2
    for row, line in enumerate(pattern):
        for col, k in enumerate(line):
            if k != ".":
                pos = (left + col, top + row)
                if not all(0 <= v < 64 for v in pos):
                    raise ValueError(("cropped sphere", pos))
                dst[pos] = FLAME_COLORS[k]


def cast(orb=None, orb_offset=(0, 0), **kw):
    s = pose(**kw)
    s.update(orb=orb, orb_offset=orb_offset)
    return s


# 00-02 the palm circles in front of the chest while the weight rests on the
# back leg; 03-04 sustain and aim; 05 release at 480 ms; 06-09 reuse the basic
# attack follow-through and settle on the Master pose.
# The cutout forearm stays continuous only while the wrist keeps about 5-6 px
# above the elbow and tilts by 30 degrees or less, as in the approved attack
# wind-up. The circle therefore stays in the chest band (wrist y 22-25), and
# the sphere is pushed forward to read apart from the face.
SEQUENCE = [
    cast(chest=(30, 24, -4), hip=(31, 40, -2), head=(30, 19, -3), grip=(17, 31, 3),
         elbow=(42, 29), wrist=(43, 25, -12), fire="off", orb="seed"),
    cast(chest=(29, 24, -6), hip=(30, 40, -3), head=(29, 19, -5), grip=(17, 31, 5),
         elbow=(41, 29), wrist=(41, 24, -30), fire="off", orb="gather"),
    cast(chest=(29, 24, -6), hip=(30, 40, -3), head=(29, 18, -4), grip=(17, 31, 5),
         elbow=(41, 28), wrist=(41, 22, -28), fire="off", orb="orb", orb_offset=(2, 0)),
    cast(chest=(30, 23, -2), hip=(31, 40, -2), head=(31, 18, 2), grip=(17, 31, 3),
         elbow=(41, 27), wrist=(42, 20, -25), fire="off", orb="full"),
    cast(chest=(31, 23, 0), hip=(31, 40, -1), head=(32, 18, 4), grip=(17, 31, 2),
         elbow=(42, 27), wrist=(43, 20, -20), fire="off", orb="pulse"),
    cast(chest=(34, 24, 9), hip=(32, 39, 3), head=(35, 19, 7), grip=(18, 31, 1),
         elbow=(46, 26), wrist=(52, 22, 10), fire="off", orb="loose", orb_offset=(2, 0)),
    cast(chest=(33, 24, 6), hip=(32, 39, 2), head=(34, 19, 5), grip=(18, 32, -3),
         elbow=(45, 27), wrist=(50, 23, 12), fire="off"),
    cast(chest=(32, 24, 3), hip=(31, 39, 1), head=(32, 19, 2), grip=(17, 31, -2),
         elbow=(43, 29), wrist=(47, 24, 3), fire="ember"),
    cast(chest=(31, 23, 1), hip=(31, 39, 0), head=(31, 18, 1), grip=(17, 31, -1),
         elbow=(42, 28), wrist=(46, 23, 1), fire="short"),
    None,
]


def build(output):
    if hashlib.sha256(MASTER.read_bytes()).hexdigest() != SHA:
        raise ValueError("Unexpected master hash")
    master = read_master(MASTER)
    layers = segments(master)
    dest = output / SLUG
    (dest / "frames").mkdir(parents=True, exist_ok=True)
    for index, state in enumerate(SEQUENCE):
        target = dest / "frames" / f"{index:02}.png"
        if state is None:
            target.write_bytes(MASTER.read_bytes())
            continue
        pixels = render(master, layers, state)
        sphere(pixels, state)
        if not set(pixels.values()) <= set(master.values()):
            raise ValueError(("Foreign colour", SLUG, index))
        write_frame(target, pixels)
    manifest = dict(
        name="special_attack", display_name="Bola de Fogo", master_sha256=SHA,
        frame_size=[64, 64], pivot=[32, 60], loop=False, hold_final_pose=False, preview_loop=False,
        frame_files=[f"frames/{i:02}.png" for i in range(len(SEQUENCE))],
        durations_ms=DURATIONS, duration_ms=sum(DURATIONS),
        sheet=dict(file="sheet.png", columns=len(SEQUENCE), rows=1, margin=0, spacing=0, order="row_major"),
        events=[dict(name="visual_fireball_release", frame_index=RELEASE,
                     time_ms=sum(DURATIONS[:RELEASE]), vfx="external")],
        texture_filter="nearest", mipmaps=False)
    (dest / "animation.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    build(parser.parse_args().output)
