#!/usr/bin/env python3
"""Fable Tower - placeholder creature generator (track AD-005).

Standard library only. Deterministic: same spec + same generator version
produce byte-identical files. Output follows the current runtime contract
(64x64 RGBA PNG, pivot [32, 62], animation.json + sheet.png per clip).
Status of every output is PLACEHOLDER, never READY.

Usage:
  python placeholder.py build  <spec.json> <out_dir>
  python placeholder.py verify <spec.json> <out_dir>   # rebuild x2, compare, validate
  python placeholder.py smoke                          # all 3 body models, temp dirs
"""
import argparse, hashlib, json, math, shutil, struct, sys, tempfile, zlib
from pathlib import Path

GENERATOR_VERSION = "1.0.0"
SIZE = 64
GROUND_Y = 62
PIVOT = [32, 62]
SPEC_MAX_BYTES = 2048
RUNTIME_CLIPS = ["idle", "run", "basic_attack", "special_attack", "hit", "death"]
LOOP_CLIPS = {"idle", "run"}

# ---------------------------------------------------------------- palette (fixed, global)
OUTLINE = (24, 20, 32, 255)
SHADOW = (12, 10, 20, 112)
GLOW = (246, 240, 214, 255)
RAMPS = {  # dark, mid, light
    "teal":   [(32, 84, 92, 255), (58, 144, 138, 255), (128, 208, 188, 255)],
    "moss":   [(46, 66, 40, 255), (88, 118, 58, 255), (150, 176, 96, 255)],
    "rust":   [(96, 44, 36, 255), (160, 82, 52, 255), (220, 142, 92, 255)],
    "steel":  [(66, 70, 88, 255), (120, 126, 146, 255), (184, 190, 204, 255)],
    "violet": [(66, 46, 96, 255), (112, 82, 150, 255), (170, 142, 208, 255)],
    "bone":   [(120, 100, 78, 255), (184, 164, 130, 255), (232, 220, 190, 255)],
    "gold":   [(120, 86, 30, 255), (192, 148, 58, 255), (238, 206, 110, 255)],
}
PALETTE = {OUTLINE, SHADOW, GLOW} | {c for r in RAMPS.values() for c in r}


def q(v):  # quantize to 1/4 px: keeps geometry exact and platform independent
    return round(v * 4) / 4


def P(x, y):
    return (q(x), q(y))


def add(a, b, k=1.0):
    return P(a[0] + b[0] * k, a[1] + b[1] * k)


def lerp(a, b, t):
    return P(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


def joint(a, c, length, pref):
    """Two-bone IK with equal segments; bends toward `pref`. sqrt is IEEE exact."""
    dx, dy = c[0] - a[0], c[1] - a[1]
    d = math.sqrt(dx * dx + dy * dy)
    mid = ((a[0] + c[0]) / 2, (a[1] + c[1]) / 2)
    if d == 0 or d >= length:
        return P(*mid)
    h = math.sqrt((length / 2) ** 2 - (d / 2) ** 2)
    nx, ny = -dy / d, dx / d
    if nx * pref[0] + ny * pref[1] < 0:
        nx, ny = -nx, -ny
    return P(mid[0] + nx * h, mid[1] + ny * h)


# ---------------------------------------------------------------- canvas + shapes
class Canvas:
    def __init__(self):
        n = SIZE * SIZE
        self.col = [None] * n
        self.part = [None] * n
        self.ramp = [None] * n
        self.kind = [None] * n  # "shadow" | "body" | "fx"
        self.svg = []

    def paint(self, inside, bbox, color, part, ramp=None, kind="body", clip=None, svg=None):
        x0, y0, x1, y1 = bbox
        for y in range(max(0, int(math.floor(y0)) - 1), min(SIZE, int(math.ceil(y1)) + 1)):
            for x in range(max(0, int(math.floor(x0)) - 1), min(SIZE, int(math.ceil(x1)) + 1)):
                i = y * SIZE + x
                if clip is not None and self.part[i] != clip:
                    continue
                if kind != "shadow" and y > GROUND_Y:  # ground plane occludes everything below the base
                    continue
                if inside(x + 0.5, y + 0.5):
                    self.col[i], self.part[i], self.ramp[i], self.kind[i] = color, part, ramp, kind
        if svg and clip is None:
            self.svg.append(svg.replace("FILL", hexa(color)))

    def ellipse(self, c, rx, ry, color, part, **kw):
        cx, cy = c
        f = lambda px, py: ((px - cx) / rx) ** 2 + ((py - cy) / ry) ** 2 <= 1.0
        svg = f'<ellipse cx="{cx}" cy="{cy}" rx="{rx}" ry="{ry}" FILL/>'
        self.paint(f, (cx - rx, cy - ry, cx + rx, cy + ry), color, part, svg=svg, **kw)

    def capsule(self, pts, r, color, part, **kw):
        for a, b in zip(pts, pts[1:]):
            dx, dy = b[0] - a[0], b[1] - a[1]
            l2 = dx * dx + dy * dy

            def f(px, py, a=a, dx=dx, dy=dy, l2=l2):
                t = 0.0 if l2 == 0 else max(0.0, min(1.0, ((px - a[0]) * dx + (py - a[1]) * dy) / l2))
                ex, ey = a[0] + t * dx - px, a[1] + t * dy - py
                return ex * ex + ey * ey <= r * r
            bb = (min(a[0], b[0]) - r, min(a[1], b[1]) - r, max(a[0], b[0]) + r, max(a[1], b[1]) + r)
            self.paint(f, bb, color, part, **kw)
            if kw.get("clip") is None:
                self.svg.append(f'<line x1="{a[0]}" y1="{a[1]}" x2="{b[0]}" y2="{b[1]}" stroke-width="{2 * r}" '
                                f'stroke-linecap="round" stroke="#{color[0]:02x}{color[1]:02x}{color[2]:02x}"/>')

    def poly(self, pts, color, part, **kw):
        def f(px, py):
            inside, j = False, len(pts) - 1
            for i in range(len(pts)):
                xi, yi = pts[i]
                xj, yj = pts[j]
                if (yi > py) != (yj > py) and px < (xj - xi) * (py - yi) / (yj - yi) + xi:
                    inside = not inside
                j = i
            return inside
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        svg = '<polygon points="' + " ".join(f"{x},{y}" for x, y in pts) + '" FILL/>'
        self.paint(f, (min(xs), min(ys), max(xs), max(ys)), color, part, svg=svg, **kw)

    def pixel(self, x, y, color, part="eye"):
        x, y = int(x), int(y)
        if 0 <= x < SIZE and 0 <= y < SIZE:
            i = y * SIZE + x
            self.col[i], self.part[i], self.kind[i] = color, part, "body"

    def outline(self):
        """Selective outline: silhouette only; top edges take the ramp's dark tone."""
        body = [k == "body" for k in self.kind]
        out = {}
        for y in range(SIZE):
            if y > GROUND_Y:
                continue
            for x in range(SIZE):
                i = y * SIZE + x
                if body[i]:
                    continue
                nb = [(x, y + 1), (x, y - 1), (x - 1, y), (x + 1, y)]
                hits = [(nx, ny) for nx, ny in nb if 0 <= nx < SIZE and 0 <= ny < SIZE and body[ny * SIZE + nx]]
                if not hits:
                    continue
                below = (x, y + 1) in hits
                if below and len(hits) == 1 and self.ramp[(y + 1) * SIZE + x]:
                    out[i] = RAMPS[self.ramp[(y + 1) * SIZE + x]][0]
                else:
                    out[i] = OUTLINE
        for i, c in out.items():
            self.col[i], self.kind[i], self.part[i] = c, "outline", "outline"

    def rgba(self):
        return bytes(b for c in self.col for b in (c if c else (0, 0, 0, 0)))


def hexa(c):
    op = "" if c[3] == 255 else f' fill-opacity="{c[3] / 255:.3f}"'
    return f'fill="#{c[0]:02x}{c[1]:02x}{c[2]:02x}"{op}'


# ---------------------------------------------------------------- motion library (shared by all models)
# Each frame: (channels, duration_ms). Channels are interpreted per body model.
def motions(t):
    bc, bd = t["basic_contact_ms"], t["basic_duration_ms"]
    ac, ad = t["ability_contact_ms"], t["ability_duration_ms"]
    hs, aim = t["hunter_shot_ms"], t["hunter_aim_ms"]
    M = {
        "idle": dict(loop=True, frames=[
            ({}, 300), ({"crouch": 1, "wisp": 1, "cape": 1}, 200),
            ({"crouch": 1, "wisp": 2, "cape": 2}, 220), ({"wisp": 3, "cape": 1}, 280)],
            events=[]),
        "run": dict(loop=True, frames=[
            ({"stride": 1, "lean": 2, "cape": 2}, 100),
            ({"stride": 0.33, "lift_b": 2, "lean": 2, "dy": -1, "cape": 3, "wisp": 1}, 100),
            ({"stride": -0.33, "lift_b": 1, "lean": 2, "cape": 3, "wisp": 2}, 100),
            ({"stride": -1, "lean": 2, "cape": 2, "wisp": 3}, 100),
            ({"stride": -0.33, "lift_f": 2, "lean": 2, "dy": -1, "cape": 3}, 100),
            ({"stride": 0.33, "lift_f": 1, "lean": 2, "cape": 3, "wisp": 1}, 100)],
            events=[("foot_contact_front", 0), ("foot_contact_back", 3)]),
        "basic_attack": dict(loop=False, frames=[
            ({"crouch": 1, "lean": -1, "hand_f": (-6, -6), "blade": (0, -1), "cape": 1}, None),
            ({"crouch": 2, "lean": -2, "hand_f": (-8, -9), "blade": (-1, -1), "stride": 0.5, "cape": 1}, None),
            ({"crouch": 1, "lean": 3, "hand_f": (7, -3), "blade": (1, 0), "stride": 1, "cape": 3}, None),
            ({"crouch": 2, "lean": 3, "hand_f": (5, 3), "blade": (1, 1), "stride": 1, "cape": 2}, None),
            ({"crouch": 1, "lean": 1, "hand_f": (1, 1), "blade": (1, -1), "stride": 0.5, "cape": 1}, None)],
            split=(bc, bd, 2, [0.45, 0.55], [0.3, 0.3, 0.4]), events=[("contact", 2)]),
        "special_attack": dict(loop=False, frames=[  # Hunter shot: aim, release, resolve
            ({"lean": -1, "hand_f": (-3, -8), "blade": (1, -1), "hand_b": (10, -6)}, None),
            ({"lean": -2, "crouch": 1, "hand_f": (-7, -10), "blade": (1, 0), "hand_b": (13, -7), "wisp": 1}, None),
            ({"lean": -2, "crouch": 1, "hand_f": (-8, -10), "blade": (1, 0), "hand_b": (13, -7), "wisp": 2}, None),
            ({"lean": 3, "hand_f": (9, -6), "blade": None, "hand_b": (-2, 0), "stride": 0.5, "cape": 3}, None),
            ({"lean": 2, "hand_f": (7, -2), "blade": None, "stride": 0.5, "cape": 2}, None),
            ({"lean": 0, "hand_f": (1, 0), "cape": 1}, None)],
            split=(aim, hs, 3, [0.3, 0.37, 0.33], [0.23, 0.35, 0.42]),
            events=[("release_target_lock", 0), ("resolve_or_dissipate", 3)]),
        "ability": dict(loop=False, frames=[
            ({"crouch": 3, "lean": 1, "hand_f": (-4, 2), "blade": (-1, 1), "cape": 1}, None),
            ({"crouch": 1, "dy": -2, "lean": 3, "hand_f": (-2, -10), "blade": (0, -1), "stride": 1, "cape": 3}, None),
            ({"crouch": 2, "lean": 4, "hand_f": (8, 3), "blade": (1, 1), "stride": 1, "cape": 3, "wisp": 2}, None),
            ({"crouch": 1, "lean": 1, "hand_f": (2, 1), "stride": 0.5, "cape": 1}, None)],
            split=(ac, ad, 2, [0.45, 0.55], [0.45, 0.55]), events=[("contact", 2)]),
        "hit": dict(loop=False, frames=[
            ({"dx": -2, "lean": -3, "hand_f": (-2, -3), "cape": 3}, 50),
            ({"dx": -2, "lean": -2, "crouch": 2, "cape": 2}, 70),
            ({"dx": -1, "lean": -1, "crouch": 1, "cape": 1}, 90),
            ({"cape": 1}, 60)],
            events=[("hit_reaction", 0)]),
        "death": dict(loop=False, frames=[
            ({"dx": -1, "lean": -3, "hand_f": (-3, -4), "cape": 3}, 60),
            ({"crouch": 5, "lean": -1, "cape": 2}, 90),
            ({"crouch": 6, "fall": 0.35, "cape": 1}, 110),
            ({"fall": 0.7, "wisp": 1}, 130),
            ({"fall": 0.9, "wisp": 2}, 100),
            ({"fall": 1.0, "blade": None, "wisp": -1}, 250)],
            events=[("knee_contact", 1), ("body_contact", 4), ("rest", 5)], final_hold=250),
    }
    for name, m in M.items():  # resolve durations from the timing contract
        if "split" in m:
            contact, total, at, pre, post = m.pop("split")
            pre_d = _split(contact, pre)
            post_d = _split(total - contact, post)
            assert len(pre_d) == at and len(pre_d) + len(post_d) == len(m["frames"]), name
            m["frames"] = [(ch, d) for (ch, _), d in zip(m["frames"], pre_d + post_d)]
    return M


def _split(total, weights):
    parts = [int(round(total * w / 10)) * 10 for w in weights[:-1]]
    return parts + [total - sum(parts)]


# ---------------------------------------------------------------- body models
def model_biped(cv, ch, R, feat):
    dx, dy, c, l = ch.get("dx", 0), ch.get("dy", 0), ch.get("crouch", 0), ch.get("lean", 0)
    s, f = ch.get("stride", 0), ch.get("fall", 0)
    up = {
        "hip": P(31 + dx + 0.25 * l, 50 + dy + c), "neck": P(31 + dx + l, 38 + dy + c),
        "head": P(32 + dx + 1.25 * l, 31 + dy + c),
        "hand_f": add(P(38 + dx + l, 48 + dy + c), ch.get("hand_f", (0, 0))),
        "hand_b": add(P(25 + dx + l, 48 + dy + c), ch.get("hand_b", (0, 0))),
        "foot_f": P(35 + 4 * s, GROUND_Y - ch.get("lift_f", 0)),
        "foot_b": P(28 - 4 * s, GROUND_Y - ch.get("lift_b", 0)),
        "o_sh": (3, 1), "o_hip": (2, 0),
    }
    down = {"hip": P(28, 58), "neck": P(40, 57.5), "head": P(46.5, 56.5), "hand_f": P(44, 60.5),
            "hand_b": P(35, 60.5), "foot_f": P(16, 61), "foot_b": P(18, GROUND_Y), "o_sh": (0, -2), "o_hip": (0, -2)}
    p = {k: (lerp(up[k], down[k], f) if f else up[k]) for k in up}
    sh_f, sh_b = add(p["neck"], p["o_sh"]), add(p["neck"], (-p["o_sh"][0], -p["o_sh"][1] + 2 * (f == 0)))
    hip_f, hip_b = add(p["hip"], p["o_hip"]), add(p["hip"], p["o_hip"], -1)
    if f:
        sh_b, hip_b = add(p["neck"], (0, 1.5)), add(p["hip"], (0, 1.5))
    body, cloak, legs, weap = (RAMPS[R["body"]], RAMPS[R.get("cloak", R["body"])],
                               RAMPS[R.get("legs", R["body"])], RAMPS[R.get("weapon", "bone")])
    rb, rc, rl = R["body"], R.get("cloak", R["body"]), R.get("legs", R["body"])
    fwd = (1, 0) if f < 0.5 else (0, -1)

    def leg(hip, foot, tone, part):
        ankle = P(foot[0], foot[1] - 1.75)
        knee = joint(hip, ankle, 11.5, fwd)
        cv.capsule([hip, knee, ankle], 1.9, legs[tone], part, ramp=rl)
        cv.ellipse(P(foot[0] + 1, foot[1] - 0.75), 2.5, 1.25, legs[0] if tone == 0 else legs[1], part, ramp=rl)

    def arm(sh, hand, tone, part):
        elbow = joint(sh, hand, 12, (-0.4, 1))
        cv.capsule([sh, elbow, hand], 1.6, body[tone], part, ramp=rb)
        cv.ellipse(hand, 1.75, 1.75, body[min(2, tone + 1)], part, ramp=rb)
        return elbow

    if "cape" in feat and f < 0.6:
        w = ch.get("cape", 0)
        n, h = p["neck"], p["hip"]
        cv.poly([add(n, (-1, -1)), add(n, (-6 - w, 4)), add(h, (-7 - w, 7 - w * 0.5)), add(h, (-1, 5))],
                cloak[0], "cape", ramp=rc)
    leg(hip_b, p["foot_b"], 0, "leg_b")
    arm(sh_b, p["hand_b"], 0, "arm_b")
    cv.capsule([add(p["neck"], (0, 1.5)), p["hip"]], 4.75, cloak[1] if "hood" in feat else body[1], "torso", ramp=rc)
    cv.ellipse(add(p["neck"], (-2.5, 1)), 3.5, 3, cloak[2], "torso_l", clip="torso")
    cv.ellipse(add(p["hip"], (3, 3)), 4, 3, cloak[0], "torso_d", clip="torso")
    cv.capsule([add(p["hip"], (-3, 2)), add(p["hip"], (3, 2))], 1, weap[0], "belt", clip="torso")
    leg(hip_f, p["foot_f"], 1, "leg_f")
    hd = p["head"]
    if "hood" in feat:
        if f < 0.6:
            cv.poly([add(hd, (-4, -4.5)), add(hd, (-9, -0.5)), add(hd, (-4, 1.5))], cloak[1], "hood", ramp=rc)
        cv.ellipse(add(hd, (-0.5, -0.5)), 6.5, 6.25, cloak[1], "hood", ramp=rc)
        cv.ellipse(add(hd, (-1.5, -4)), 4, 2, cloak[2], "hood_l", clip="hood")
        cv.ellipse(add(hd, (2.75, 1)), 3.5, 3.5, body[1], "face", ramp=rb, clip="hood")
        cv.ellipse(add(hd, (2, -1.5)), 3.5, 1.5, body[0], "face_d", clip="face")
    else:
        cv.ellipse(hd, 6, 5.5, body[1], "head", ramp=rb)
        cv.ellipse(add(hd, (-1, -3)), 3.5, 2, body[2], "head_l", clip="head")
    elbow = arm(sh_f, p["hand_f"], 1, "arm_f")
    blade = ch.get("blade", (1, -1))
    if "blade" in feat and blade is not None and f < 0.6:
        bx, by = blade
        n = math.sqrt(bx * bx + by * by)
        u, v = (bx / n, by / n), (-by / n, bx / n)
        hnd = p["hand_f"]
        cv.poly([add(hnd, v, 1.25), add(add(hnd, u, 4.5), v, 2), add(hnd, u, 9), add(hnd, v, -0.75)],
                weap[2], "blade", ramp=R.get("weapon", "bone"))
        cv.capsule([add(hnd, u, 1), add(add(hnd, u, 6), v, 0.75)], 0.5, weap[1], "blade_d", clip="blade")
        cv.ellipse(hnd, 1.75, 1.75, body[2], "arm_f", ramp=rb)
    eye = add(hd, (4.25, 0.25)) if f < 0.6 else add(hd, (0.5, -2))
    cv.outline()
    cv.pixel(eye[0], eye[1], GLOW)
    if f < 0.6:
        cv.pixel(eye[0] - 2, eye[1], body[2])
    return elbow


def model_quadruped(cv, ch, R, feat):
    dx, dy, c, l, s, f = (ch.get(k, 0) for k in ("dx", "dy", "crouch", "lean", "stride", "fall"))
    hf = ch.get("hand_f", (0, 0))
    up = {"body": P(31 + dx, 49 + dy + c), "head": P(44 + dx + l + 0.5 * hf[0], 41 + dy + c + 0.25 * hf[1]),
          "tail": P(17 + dx - 0.5 * l, 43 + dy + c - ch.get("cape", 0))}
    down = {"body": P(31, 57), "head": P(45, 58), "tail": P(16, 59)}
    p = {k: (lerp(up[k], down[k], f) if f else up[k]) for k in up}
    b = p["body"]
    B, rb = RAMPS[R["body"]], R["body"]
    A = RAMPS[R.get("cloak", R["body"])]
    # far-back, far-front, near-back, near-front; diagonal pairs (0,3) and (1,2) move together
    feet = [(24 - 3 * s, "lift_b", 0), (37 + 3 * s, "lift_f", 0), (27 + 3 * s, "lift_f", 1), (40 - 3 * s, "lift_b", 1)]
    for i, (fx, lk, tone) in enumerate(feet):
        top = add(b, (fx - 31, 2))
        foot = P(fx, GROUND_Y - ch.get(lk, 0)) if not f else P(fx + 4 * f, GROUND_Y)
        ank = P(foot[0], foot[1] - 1.5)
        cv.capsule([top, joint(top, ank, 12, (1, 0)), ank], 1.75, B[tone], f"leg{i}", ramp=rb)
        cv.ellipse(P(foot[0] + 0.5, foot[1] - 0.75), 2, 1.25, B[tone], f"leg{i}", ramp=rb)
        if i == 1:
            cv.capsule([add(b, (-6, -1)), add(b, (-10, 0)), p["tail"]], 1.5, A[1], "tail", ramp=R.get("cloak", rb))
            cv.ellipse(b, 11, 6, B[1], "body", ramp=rb)
            cv.ellipse(add(b, (-2, -3)), 7, 2.5, B[2], "body_l", clip="body")
            cv.ellipse(add(b, (2, 4)), 8, 2.5, B[0], "body_d", clip="body")
            if "mane" in feat:
                cv.ellipse(add(b, (7, -3)), 4.5, 4, A[1], "mane", ramp=R.get("cloak", rb))
    h = p["head"]
    cv.capsule([add(b, (7, -2)), h], 3, B[1], "neck", ramp=rb)
    cv.ellipse(h, 5, 4.25, B[1], "head", ramp=rb)
    cv.ellipse(add(h, (4, 1.5)), 3, 2, B[1], "snout", ramp=rb)
    cv.ellipse(add(h, (-1, -2.5)), 3, 1.5, B[2], "head_l", clip="head")
    if "horn" in feat or "ears" in feat:
        cv.poly([add(h, (-3, -3)), add(h, (-5, -8)), add(h, (-0.5, -4))], A[2 if "horn" in feat else 1], "ear",
                ramp=R.get("cloak", rb))
    cv.outline()
    cv.pixel(h[0] + 2, h[1] - 1, GLOW)


def model_floater(cv, ch, R, feat):
    dx, dy, c, l, f = (ch.get(k, 0) for k in ("dx", "dy", "crouch", "lean", "fall"))
    hf, hb = ch.get("hand_f", (0, 0)), ch.get("hand_b", (0, 0))
    up = {"core": P(32 + dx + l, 38 + dy + c * 0.5), "hand_f": P(42 + dx + l + hf[0], 43 + dy + hf[1]),
          "hand_b": P(21 + dx + l + hb[0], 42 + dy + hb[1])}
    down = {"core": P(32, 57), "hand_f": P(42, 60), "hand_b": P(23, 60)}
    p = {k: (lerp(up[k], down[k], f) if f else up[k]) for k in up}
    B, A, rb = RAMPS[R["body"]], RAMPS[R.get("cloak", R["body"])], R["body"]
    k = p["core"]
    ry = 10 - c * 0.5 - 5 * f
    cv.ellipse(p["hand_b"], 2, 2, B[0], "hand_b", ramp=rb)
    cv.poly([add(k, (-7, 2)), add(k, (7, 2)), add(k, (2 + ch.get("cape", 0), ry + 7 - 4 * f)),
             add(k, (-1, ry + 5 - 4 * f))], A[1], "robe", ramp=R.get("cloak", rb))
    cv.ellipse(k, 8, ry, A[1], "core", ramp=R.get("cloak", rb))
    cv.ellipse(add(k, (-2, -ry * 0.5)), 4.5, max(1.5, ry * 0.3), A[2], "core_l", clip="core")
    cv.ellipse(add(k, (2.5, -1)), 4, 3.5, B[0], "face", ramp=rb, clip="core")
    cv.ellipse(p["hand_f"], 2, 2, B[1], "hand_f", ramp=rb)
    cv.outline()
    cv.pixel(k[0] + 3, k[1] - 1, GLOW)
    cv.pixel(k[0] + 1, k[1] - 1, GLOW)


MODELS = {"biped": (model_biped, True, 12), "quadruped": (model_quadruped, True, 15),
          "floater": (model_floater, False, 8)}
WISPS = [[(-12, -6), (-14, 1)], [(-13, -8), (-15, -1)], [(-14, -10), (-12, -3)], [(-12, -7), (-14, 0)]]


def render(spec, ch):
    cv = Canvas()
    draw, _, shadow_rx = MODELS[spec["body"]]
    rx = shadow_rx - (1 if ch.get("dy", 0) < 0 else 0)
    cv.ellipse((32, 61), rx, 1.6, SHADOW, "shadow", kind="shadow")
    w = ch.get("wisp", 0)
    if "aura" in spec["features"] and w >= 0 and ch.get("fall", 0) < 0.6:
        light = RAMPS[spec["ramps"]["body"]][2]
        for ox, oy in WISPS[w % 4]:
            a = P(32 + ox + ch.get("dx", 0), 44 + oy + ch.get("crouch", 0))
            cv.capsule([a, add(a, (3, 0))], 0.5, light, "wisp", kind="fx")
    draw(cv, ch, spec["ramps"], spec["features"])
    return cv


# ---------------------------------------------------------------- PNG io (deterministic, no ancillary chunks)
def png_bytes(w, h, rgba):
    raw = b"".join(b"\x00" + rgba[y * w * 4:(y + 1) * w * 4] for y in range(h))
    chunk = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def png_read(data):
    assert data[:8] == b"\x89PNG\r\n\x1a\n", "not a PNG"
    pos, idat, ihdr = 8, b"", None
    while pos < len(data):
        n = struct.unpack(">I", data[pos:pos + 4])[0]
        t, d = data[pos + 4:pos + 8], data[pos + 8:pos + 8 + n]
        if t == b"IHDR":
            ihdr = struct.unpack(">IIBBBBB", d)
        elif t == b"IDAT":
            idat += d
        pos += 12 + n
    w, h, depth, ctype, _, _, interlace = ihdr
    raw, bpp, stride = zlib.decompress(idat), 4, w * 4
    out, prev = bytearray(), bytearray(stride)
    for y in range(h):
        ft, line = raw[y * (stride + 1)], bytearray(raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)])
        for i in range(stride):
            a = line[i - bpp] if i >= bpp else 0
            b, cc = prev[i], prev[i - bpp] if i >= bpp else 0
            if ft == 1: line[i] = (line[i] + a) & 255
            elif ft == 2: line[i] = (line[i] + b) & 255
            elif ft == 3: line[i] = (line[i] + (a + b) // 2) & 255
            elif ft == 4:
                pa, pb, pc = abs(b - cc), abs(a - cc), abs(a + b - 2 * cc)
                line[i] = (line[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else cc)) & 255
        out += line
        prev = line
    return dict(w=w, h=h, depth=depth, ctype=ctype, interlace=interlace, px=bytes(out))


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(data if isinstance(data, bytes) else data.encode("utf-8"))


# ---------------------------------------------------------------- build
def load_spec(path):
    raw = Path(path).read_bytes()
    spec = json.loads(raw)
    assert spec["status"] == "PLACEHOLDER", "status must be PLACEHOLDER"
    assert spec["body"] in MODELS, f"unknown body model {spec['body']}"
    for r in spec["ramps"].values():
        assert r in RAMPS, f"ramp {r} not in fixed palette"
    return spec, raw


def build(spec_path, out):
    spec, raw = load_spec(spec_path)
    out = Path(out)
    if out.exists():
        shutil.rmtree(out)
    clips = motions(spec["timing"])
    abil = spec["timing"]["ability_clip"]
    clips[abil] = clips.pop("ability")
    review_rows = []
    for name, m in clips.items():
        folder = out / name.replace("_", "-")
        frames = [render(spec, ch) for ch, _ in m["frames"]]
        durs = [d for _, d in m["frames"]]
        n = len(frames)
        sheet = bytearray(SIZE * n * SIZE * 4)
        for i, cv in enumerate(frames):
            px = cv.rgba()
            write(folder / "frames" / f"{i:02d}.png", png_bytes(SIZE, SIZE, px))
            for y in range(SIZE):
                o = (y * SIZE * n + i * SIZE) * 4
                sheet[o:o + SIZE * 4] = px[y * SIZE * 4:(y + 1) * SIZE * 4]
        write(folder / "sheet.png", png_bytes(SIZE * n, SIZE, bytes(sheet)))
        starts = [sum(durs[:i]) for i in range(n)]
        anim = {"name": name, "status": "PLACEHOLDER",
                "generator": f"placeholder-generator {GENERATOR_VERSION}",
                "spec_sha256": hashlib.sha256(raw).hexdigest(),
                "frame_size": [SIZE, SIZE], "pivot": PIVOT, "loop": m["loop"]}
        if "final_hold" in m:
            anim["final_hold"] = m["final_hold"]
        anim.update({"frame_files": [f"frames/{i:02d}.png" for i in range(n)], "durations_ms": durs,
                     "duration_ms": sum(durs),
                     "sheet": {"file": "sheet.png", "columns": n, "rows": 1, "margin": 0, "spacing": 0,
                               "order": "row_major"},
                     "events": [{"name": e, "frame_index": i, "time_ms": starts[i]} for e, i in m["events"]],
                     "texture_filter": "nearest", "mipmaps": False})
        write(folder / "animation.json", json.dumps(anim, indent=2, ensure_ascii=False) + "\n")
        svg = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{SIZE * n}" height="{SIZE}" '
               f'viewBox="0 0 {SIZE * n} {SIZE}" shape-rendering="crispEdges">',
               "<!-- base masses only; outline, clipped shading and eye pixels exist only in the PNG raster -->"]
        for i, cv in enumerate(frames):
            svg.append(f'<g transform="translate({SIZE * i},0)">' + "".join(cv.svg) + "</g>")
        write(folder / "source.svg", "\n".join(svg + ["</svg>"]) + "\n")
        review_rows.append([cv.rgba() for cv in frames])
    write(out / "review.png", review_sheet(review_rows))
    manifest = sorted((p.relative_to(out).as_posix(), hashlib.sha256(p.read_bytes()).hexdigest())
                      for p in out.rglob("*") if p.is_file())
    write(out / "manifest.sha256", "".join(f"{h}  {f}\n" for f, h in manifest))
    return out


def review_sheet(rows, scale=2, bg=(72, 66, 88)):
    cols = max(len(r) for r in rows)
    W, H = cols * SIZE * scale, len(rows) * SIZE * scale
    img = bytearray(bytes(bg + (255,)) * (W * H))
    for ri, row in enumerate(rows):
        for fi, px in enumerate(row):
            for y in range(SIZE):
                for x in range(SIZE):
                    r, g, b, a = px[(y * SIZE + x) * 4:(y * SIZE + x) * 4 + 4]
                    if not a:
                        continue
                    c = tuple((v * a + w * (255 - a)) // 255 for v, w in zip((r, g, b), bg)) + (255,)
                    for sy in range(scale):
                        o = ((ri * SIZE + y) * scale + sy) * W + (fi * SIZE + x) * scale
                        img[o * 4:(o + scale) * 4] = bytes(c) * scale
    return png_bytes(W, H, bytes(img))


# ---------------------------------------------------------------- validation
def validate(spec_path, out):
    spec, raw = load_spec(spec_path)
    out, errs, info = Path(out), [], []
    t = spec["timing"]
    grounded = MODELS[spec["body"]][1]
    expected = RUNTIME_CLIPS + [t["ability_clip"]]
    found = sorted(p.parent.name.replace("-", "_") for p in out.glob("*/animation.json"))
    if found != sorted(expected):
        errs.append(f"clip set {found} != {sorted(expected)}")
    if len(raw) > SPEC_MAX_BYTES:
        errs.append(f"spec is {len(raw)} B > {SPEC_MAX_BYTES} B")
    info.append(f"spec size {len(raw)} B")
    ref_shadow = None
    srx = MODELS[spec["body"]][2]
    ideal_shadow = {y * SIZE + x for y in range(SIZE) for x in range(SIZE)
                    if ((x + 0.5 - PIVOT[0]) / srx) ** 2 + ((y + 0.5 - 61) / 1.6) ** 2 <= 1.0}
    for name in expected:
        folder = out / name.replace("_", "-")
        a = json.loads((folder / "animation.json").read_text("utf-8"))
        n, durs = len(a["frame_files"]), a["durations_ms"]
        E = lambda m: errs.append(f"{name}: {m}")
        if a["pivot"] != PIVOT: E(f"pivot {a['pivot']}")
        if a["frame_size"] != [SIZE, SIZE]: E("frame_size")
        if a["status"] != "PLACEHOLDER": E("status")
        if a["loop"] != (name in LOOP_CLIPS): E(f"loop flag {a['loop']}")
        if len(durs) != n or sum(durs) != a["duration_ms"] or min(durs) <= 0: E("durations")
        starts = [sum(durs[:i]) for i in range(n)]
        for ev in a["events"]:
            if starts[ev["frame_index"]] != ev["time_ms"]: E(f"event {ev['name']} off frame boundary")
        sheet = png_read((folder / "sheet.png").read_bytes())
        if (sheet["w"], sheet["h"], sheet["depth"], sheet["ctype"]) != (SIZE * n, SIZE, 8, 6): E("sheet format")
        frames = []
        for i, ff in enumerate(a["frame_files"]):
            img = png_read((folder / ff).read_bytes())
            if (img["w"], img["h"], img["depth"], img["ctype"], img["interlace"]) != (SIZE, SIZE, 8, 6, 0):
                E(f"frame {i} not 64x64 RGBA8")
                continue
            px = img["px"]
            frames.append(px)
            tile = b"".join(sheet["px"][(y * SIZE * n + i * SIZE) * 4:(y * SIZE * n + (i + 1) * SIZE) * 4]
                            for y in range(SIZE))
            if tile != px: E(f"frame {i} differs from sheet tile")
            cols = [tuple(px[j:j + 4]) for j in range(0, len(px), 4)]
            bad = {c for c in cols if c[3] and c not in PALETTE}
            if bad: E(f"frame {i}: {len(bad)} colours outside fixed palette")
            rows = [y for y in range(SIZE) if any(cols[y * SIZE + x][3] for x in range(SIZE))]
            if not rows or max(rows) != GROUND_Y: E(f"frame {i}: base row {max(rows) if rows else None} != {GROUND_Y}")
            edge = any(cols[y * SIZE + x][3] for y in range(SIZE) for x in (0, SIZE - 1)) or \
                any(cols[x][3] for x in range(SIZE))
            if edge: E(f"frame {i}: touches frame border (cut risk)")
            shadow = {j for j, c in enumerate(cols) if c == SHADOW}
            if ref_shadow is None:  # idle frame 0 is the unoccluded reference pose
                wide = max(([x for x in range(SIZE) if y * SIZE + x in shadow] for y in range(SIZE)), key=len)
                centre = (wide[0] + wide[-1] + 1) / 2 if wide else None
                if centre is None or abs(centre - PIVOT[0]) > 0.5: E(f"reference shadow centre {centre} != pivot x")
                ref_shadow = shadow
                info.append(f"reference shadow centre x={centre}, pivot {PIVOT}")
            if not shadow <= ideal_shadow: E(f"frame {i}: ground shadow leaves the pivot-centred ellipse")
            body62 = [x for x in range(SIZE) if cols[GROUND_Y * SIZE + x][3] == 255]
            if grounded and not body62: E(f"frame {i}: no body contact on y={GROUND_Y}")
        for i in range(1, len(frames)):
            if frames[i] == frames[i - 1]: E(f"frame {i} duplicates frame {i - 1}")
        if name in LOOP_CLIPS and len(frames) > 2:
            diff = lambda p, r: sum(p[j:j + 4] != r[j:j + 4] for j in range(0, len(p), 4))
            inner = max(diff(frames[i], frames[i - 1]) for i in range(1, len(frames)))
            seam = diff(frames[-1], frames[0])
            info.append(f"{name}: loop seam {seam} px changed (max inner step {inner})")
            if seam == 0 or seam > inner: E(f"loop seam {seam} px outside (0, {inner}]")
        if name == "basic_attack":
            check_timing(E, a, t["basic_contact_ms"], t["basic_duration_ms"], "contact")
        if name == t["ability_clip"]:
            check_timing(E, a, t["ability_contact_ms"], t["ability_duration_ms"], "contact")
        if name == "special_attack":
            check_timing(E, a, t["hunter_aim_ms"], t["hunter_shot_ms"], "resolve_or_dissipate")
        info.append(f"{name}: {n} frames, {a['duration_ms']} ms, loop={a['loop']}")
    return errs, info


def check_timing(E, a, contact, total, event):
    starts = [sum(a["durations_ms"][:i]) for i in range(len(a["durations_ms"]))]
    if a["duration_ms"] != total: E(f"duration {a['duration_ms']} != {total}")
    if contact not in starts: E(f"{event} {contact} ms not on a frame boundary")
    if not any(e["name"] == event and e["time_ms"] == contact for e in a["events"]): E(f"event {event}@{contact} missing")


def tree_hashes(root):
    root = Path(root)
    return {p.relative_to(root).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
            for p in sorted(root.rglob("*")) if p.is_file()}


def verify(spec_path, out):
    ok = True
    with tempfile.TemporaryDirectory() as tmp:
        a, b = build(spec_path, Path(tmp) / "a"), build(spec_path, Path(tmp) / "b")
        ha, hb = tree_hashes(a), tree_hashes(b)
        same = ha == hb
        print(f"[{'PASS' if same else 'FAIL'}] reproducible: two builds, {len(ha)} files, identical SHA-256")
        ok &= same
        if out and Path(out).exists():
            ho = tree_hashes(out)
            match = ho == ha
            print(f"[{'PASS' if match else 'FAIL'}] on-disk output matches fresh build ({len(ho)} files)")
            ok &= match
        errs, info = validate(spec_path, a)
    for line in info:
        print(f"  - {line}")
    for e in errs:
        print(f"[FAIL] {e}")
    print(f"[{'PASS' if not errs else 'FAIL'}] technical checks ({len(errs)} errors)")
    return ok and not errs


def smoke():
    here = Path(__file__).resolve().parent
    ok = True
    for spec in sorted((here / "specs").glob("*.json")) + sorted((here / "tests").glob("*.json")):
        print(f"== {spec.name}")
        ok &= verify(spec, None)
    return ok


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", choices=["build", "verify", "smoke"])
    ap.add_argument("spec", nargs="?")
    ap.add_argument("out", nargs="?")
    a = ap.parse_args()
    if a.cmd == "build":
        print(build(a.spec, a.out))
        errs, info = validate(a.spec, a.out)
        for e in errs:
            print(f"[FAIL] {e}")
        sys.exit(1 if errs else 0)
    ok = verify(a.spec, a.out) if a.cmd == "verify" else smoke()
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
