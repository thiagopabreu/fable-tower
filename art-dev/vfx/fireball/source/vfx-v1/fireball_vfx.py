"""Bola de Fogo, VFX v1 (Gate 2). Python 3, somente biblioteca padrao.

Gera os sprites de runtime, os manifestos `animation.json`, o arquivo de
parametros procedurais `fireball.vfx.json`, a previa (GIF e prancha) e executa
as checagens tecnicas.

    python fireball_vfx.py build     # art/vfx/fireball/...
    python fireball_vfx.py preview   # art-dev/vfx/fireball/previews/...
    python fireball_vfx.py check     # dimensoes, alfa, paleta, duracoes, regra aditiva
    python fireball_vfx.py all

Formas derivadas do estudo aprovado no Gate 1 (fireball-concept-v1-mock.cs).
Cores: somente a rampa de chama do Master fire-mage-master-v1.
"""
import argparse
import hashlib
import json
import math
import struct
import sys
import zlib
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
RUNTIME = ROOT / "art/vfx/fireball"
PREVIEWS = ROOT / "art-dev/vfx/fireball/previews"
MASTER = ROOT / "art-dev/characters/fire-mage/master/fire-mage-master-v1.png"
MASTER_SHA = "e9179657f56b35ff1acfb3d4d3c5e2c0eeb8253818fd515c371b6d04b973890b"
CLIP_DIR = ROOT / "art/characters/fire-mage/special-attack"
N = 1.25  # 64 px nativos -> 80 unidades locais

HEX = {"W": "FFF2A1", "Y": "FFCD44", "O": "FF9C29", "R": "FA6724", "D": "CC4129",
       "K": "76282B", "S": "613831", "T": "624043"}
ROLE = {"W": "core", "Y": "hot", "O": "mid", "R": "edge", "D": "deep", "K": "outline",
        "S": "smoke_1", "T": "smoke_2"}
SHADOW_HEX = "201A26"


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


COL = {k: rgb(v) for k, v in HEX.items()}


# ---------------------------------------------------------------- PNG / GIF I/O
def read_png(path):
    """8-bit RGBA, nao entrelacado. Devolve (w, h, pixels[(r,g,b,a)])."""
    data = Path(path).read_bytes()
    off, idat = 8, bytearray()
    while off < len(data):
        n, tag = struct.unpack_from(">I4s", data, off)
        body = data[off + 8:off + 8 + n]
        if tag == b"IHDR":
            w, h, bd, ct, _, _, il = struct.unpack(">2I5B", body)
            if (bd, ct, il) != (8, 6, 0):
                raise ValueError(f"{path}: esperado RGBA 8 bits")
        elif tag == b"IDAT":
            idat += body
        off += n + 12
    raw = zlib.decompress(bytes(idat))
    stride, prev, pos, out = w * 4, bytearray(w * 4), 0, []
    for _ in range(h):
        f = raw[pos]
        row = bytearray(raw[pos + 1:pos + 1 + stride])
        pos += 1 + stride
        for i in range(stride):
            a = row[i - 4] if i >= 4 else 0
            b = prev[i]
            c = prev[i - 4] if i >= 4 else 0
            if f == 1:
                row[i] = (row[i] + a) & 255
            elif f == 2:
                row[i] = (row[i] + b) & 255
            elif f == 3:
                row[i] = (row[i] + ((a + b) >> 1)) & 255
            elif f == 4:
                pa, pb, pc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                row[i] = (row[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        out.extend(tuple(row[x * 4:x * 4 + 4]) for x in range(w))
        prev = row
    return w, h, out


def _chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))


def write_png(path, w, h, pixels, alpha=True):
    ch = 4 if alpha else 3
    raw = b"".join(b"\0" + bytes(v for p in pixels[y * w:(y + 1) * w] for v in p[:ch]) for y in range(h))
    hdr = struct.pack(">2I5B", w, h, 8, 6 if alpha else 2, 0, 0, 0)
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_bytes(b"\x89PNG\r\n\x1a\n" + _chunk(b"IHDR", hdr) +
                           _chunk(b"IDAT", zlib.compress(raw, 9)) + _chunk(b"IEND", b""))


def lzw(indices, min_size):
    clear, end = 1 << min_size, (1 << min_size) + 1
    out, buf, nbits = bytearray(), 0, 0
    size, nxt, table = min_size + 1, end + 1, {}

    def emit(code):
        nonlocal buf, nbits
        buf |= code << nbits
        nbits += size
        while nbits >= 8:
            out.append(buf & 255)
            buf >>= 8
            nbits -= 8
    emit(clear)
    cur = indices[0]
    for s in indices[1:]:
        key = (cur, s)
        if key in table:
            cur = table[key]
            continue
        emit(cur)
        if nxt < 4096:
            table[key] = nxt
            nxt += 1
            if nxt > (1 << size) and size < 12:
                size += 1
        else:
            emit(clear)
            table, size, nxt = {}, min_size + 1, end + 1
        cur = s
    emit(cur)
    emit(end)
    if nbits:
        out.append(buf & 255)
    return out


def write_gif(path, w, h, palette, frames):
    """frames: [(delay_cs, indices bytes)]; palette <= 256 RGB."""
    bits = 8
    pal = bytes(c for p in palette for c in p).ljust(3 * 256, b"\0")
    with open(path, "wb") as f:
        f.write(b"GIF89a" + struct.pack("<HHBBB", w, h, 0xF7, 0, 0) + pal)
        f.write(b"!\xff\x0bNETSCAPE2.0\x03\x01\x00\x00\x00")
        for delay, idx in frames:
            f.write(b"!\xf9\x04\x04" + struct.pack("<H", delay) + b"\0\0")
            f.write(b"," + struct.pack("<4HB", 0, 0, w, h, 0) + bytes([bits]))
            data = lzw(idx, bits)
            for p in range(0, len(data), 255):
                blk = data[p:p + 255]
                f.write(bytes([len(blk)]) + blk)
            f.write(b"\0")
        f.write(b";")


# ---------------------------------------------------------------- sprites nativos
class Sprite:
    """Quadro com alfa binario: dicionario (x, y) -> chave de paleta."""

    def __init__(self, w, h):
        self.w, self.h, self.px = w, h, {}

    def set(self, x, y, k):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = k

    def rgba(self):
        return [COL[self.px[x, y]] + (255,) if (x, y) in self.px else (0, 0, 0, 0)
                for y in range(self.h) for x in range(self.w)]


def ell(rx, ry):
    return lambda x, y: math.sqrt(x * x / (rx * rx) + y * y / (ry * ry))


def star(rx, ry, p):
    return lambda x, y: ((abs(x) / rx) ** p + (abs(y) / ry) ** p) ** (1 / p)


def field(sp, cx, cy, f, stops):
    for y in range(sp.h):
        for x in range(sp.w):
            v = f(x + .5 - cx, y + .5 - cy)
            for thr, k in stops:
                if v <= thr:
                    sp.set(x, y, k)
                    break


def puff(sp, cx, cy, r, k):
    for y in range(sp.h):
        for x in range(sp.w):
            if (x + .5 - cx) ** 2 + (y + .5 - cy) ** 2 <= r * r:
                sp.set(x, y, k)


def charge(stage, phase_b):
    """Fagulhas convergentes (Y com rabo O) e, no estagio G, estalos R. O nucleo e a chama do Master."""
    sp = Sprite(15, 15)
    if stage == 2:
        for k in range(4):
            a = k * math.pi / 2 + math.pi / 4
            sp.set(math.floor(7.5 + math.cos(a) * 5), math.floor(7.5 + math.sin(a) * 5), "R")
    n = stage + 2
    for i in range(n):
        a = i * 2 * math.pi / n + .3 + (.5 if phase_b else 0)
        d = 6.2 - stage * .6
        sp.set(math.floor(7.5 + math.cos(a) * (d + 1)), math.floor(7.5 + math.sin(a) * (d + 1)), "O")
        sp.set(math.floor(7.5 + math.cos(a) * d), math.floor(7.5 + math.sin(a) * d), "Y")
    return sp


def release(f):
    sp = Sprite(19, 15)
    if f == 0:
        field(sp, 9.5, 7.5, star(9, 6.5, .55), ((.28, "W"), (.55, "Y"), (1, "O")))
    else:
        e = ell(8.5, 6.5)
        for y in range(15):
            for x in range(19):
                dx, dy = x + .5 - 9.5, y + .5 - 7.5
                v = e(dx, dy)
                if .82 <= v <= 1 and math.cos(8 * math.atan2(dy, dx)) > -.2:
                    sp.set(x, y, "R")
                elif v < .18:
                    sp.set(x, y, "O")
    return sp


HEAD = (
    ("..RRRRR..", ".ROOYOOR.", "ROYYWYYOR", "ROYWWWYOR", "ROYYWYYOR", "DROOYOORD", ".DRROORD.", "..KDDDK..", "...KKK..."),
    ("..RRORR..", ".ROYYYOR.", "ROYWWYYOR", "ROYWWWYOR", "ROOYWYYOR", "DROOYYORD", ".DRROORD.", "..KDDDK..", "...KKK..."),
    ("...RRRR..", ".RROYOOR.", "ROYYWYYOR", "ROYWWWWOR", "ROYYWYOOR", "DROYYOORD", ".DRORORD.", "..KDDDK..", "...KKK..."),
)


def head(f):
    sp = Sprite(13, 13)
    for y, row in enumerate(HEAD[f]):
        for x, k in enumerate(row):
            if k != ".":
                sp.set(2 + x, 2 + y, k)
    return sp


def impact(f):
    sp, cx, cy = Sprite(31, 23), 15.5, 11.5
    if f == 0:
        st = star(10, 7.5, .75)
        for y in range(23):
            for x in range(31):
                dx, dy = x + .5 - cx, y + .5 - cy
                v = st(dx, dy)
                k = "W" if v <= .35 else "Y" if v <= .6 else "O" if v <= .85 else "R" if v <= 1 else \
                    "K" if v <= 1.13 and dy > 0 else None
                if k:
                    sp.set(x, y, k)
    elif f == 1:
        e = ell(12, 9)
        for y in range(23):
            for x in range(31):
                dx, dy = x + .5 - cx, y + .5 - cy
                v = e(dx, dy)
                opened = math.cos(6 * math.atan2(dy, dx) + .3) > -.35
                if v < .25:
                    sp.set(x, y, "O")
                elif opened and .6 <= v <= 1:
                    sp.set(x, y, "Y" if v < .8 else "R")
                elif opened and 1 < v <= 1.1 and dy > 0:
                    sp.set(x, y, "K")
    elif f == 2:
        e = ell(14, 10.5)
        for y in range(23):
            for x in range(31):
                dx, dy = x + .5 - cx, y + .5 - cy
                v = e(dx, dy)
                if .75 <= v <= 1 and math.cos(5 * math.atan2(dy, dx)) > .35:
                    sp.set(x, y, "O" if v < .88 else "D")
        sp.set(8, 2, "Y"), sp.set(21, 1, "O"), sp.set(16, 0, "Y")
    else:
        sp.set(9, 1, "R"), sp.set(20, 0, "O"), sp.set(15, 2, "D")
    return sp


def impact_smoke(f):
    sp, cx, cy = Sprite(31, 23), 15.5, 11.5
    if f == 0:
        puff(sp, cx - 4, cy - 5, 3, "S"), puff(sp, cx + 3, cy - 6, 2.5, "S")
    else:
        puff(sp, cx - 3, cy - 8, 2.5, "T"), puff(sp, cx + 3, cy - 9, 2, "T")
    return sp


def charge_reduced_ring(r):
    """Movimento reduzido: anel opaco partido de 1 px na borda do estagio (M r=5, G r=6.5). Estatico."""
    sp = Sprite(15, 15)
    for y in range(15):
        for x in range(15):
            dx, dy = x + .5 - 7.5, y + .5 - 7.5
            d = math.hypot(dx, dy)
            if abs(d - r) <= .5 and math.cos(6 * math.atan2(dy, dx) + .4) > -.45:
                sp.set(x, y, "O" if dy < -r * .5 else "R")
    return sp


def impact_reduced():
    sp, cx, cy = Sprite(23, 17), 11.5, 8.5
    st = star(7, 5, .75)
    for y in range(17):
        for x in range(23):
            dx, dy = x + .5 - cx, y + .5 - cy
            v = st(dx, dy)
            k = "W" if v <= .25 else "Y" if v <= .5 else "O" if v <= .75 else "R" if v <= 1 else \
                "K" if v <= 1.16 else None
            if k:
                sp.set(x, y, k)
    return sp


# ---------------------------------------------------------------- partes e manifestos
# Ancoras da chama da mao (px nativos do quadro do conjurador). 02-05 aprovados no Gate 1;
# 01 medido por script (centroide dos pixels W/Y/O da chama no quadro 01 do clipe).
CHARGE_ANCHOR = {1: [42, 18], 2: [44, 16], 3: [43, 13], 4: [44, 13]}
RELEASE_ANCHOR = [58, 18]
IMPACT_ANCHOR = [32, 38]


def parts():
    """Cada parte: quadros unicos + sequencia de reproducao (indice, ms, alfa, quadro do clipe)."""
    c = [charge(0, False), charge(0, True), charge(1, False), charge(1, True), charge(2, False),
         charge_reduced_ring(5), charge_reduced_ring(6.5)]
    # Relogio de cintilacao de 70 ms continuo a partir de 80 ms; fragmentos < 20 ms fundidos.
    charge_seq = [(0, 70, .5, 1), (1, 20, .5, 1), (1, 50, 1, 2), (0, 60, 1, 2),
                  (3, 80, 1, 3), (2, 70, 1, 3), (4, 50, 1, 4)]
    return {
        "charge": dict(
            display="Bola de Fogo: carga", frames=c, pivot=[7, 7], seq=charge_seq, loop=False,
            blend="normal", layer="attach_caster",
            trigger={"event": "caster_clip_start", "offset_ms": 80},
            anchor={"space": "caster_native",
                    "points": [CHARGE_ANCHOR[s[3]] for s in charge_seq]},
            notes="Estagios: pre-brilho (C0 a 50%, 80-170 ms), C0 170-280, C1 280-430, C2 430-480. "
                  "Halo aditivo procedural em fireball.vfx.json#charge_halo. Colunas 05 e 06 do sheet sao "
                  "da variante reduzida (fora de frame_files): 05 no estagio C1 (280-430 ms, ancora do quadro 03), "
                  "06 no C2 (430-480 ms, ancora do quadro 04), opacas e estaticas. Ancora por entrada "
                  "da sequencia, vinda do quadro do clipe special_attack."),
        "release": dict(
            display="Bola de Fogo: soltura", frames=[release(0), release(1)], pivot=[9, 7],
            seq=[(0, 60, 1, None), (1, 60, 1, None)], loop=False, blend="normal",
            layer="attach_caster", trigger={"event": "visual_fireball_release", "offset_ms": 0},
            anchor={"space": "caster_native", "point": RELEASE_ANCHOR},
            notes="S0 pico, S1 decay. Halo aditivo em fireball.vfx.json#release_halo."),
        "flight": dict(
            display="Bola de Fogo: cabeca do projetil", frames=[head(0), head(1), head(2)],
            pivot=[6, 6], seq=[(0, 60, 1, None), (1, 60, 1, None), (2, 60, 1, None)], loop=True,
            blend="normal", layer="air", trigger={"event": "visual_fireball_release", "offset_ms": 0},
            anchor={"space": "projectile", "point": [0, 0]},
            notes="Loop V0-V2 ate o acerto; sem rotacao. Trajetoria, rastro, sombra e halo em "
                  "fireball.vfx.json#flight. Movimento reduzido: fixo em V0 (sem sprite proprio)."),
        "impact": dict(
            display="Bola de Fogo: impacto", frames=[impact(f) for f in range(4)], pivot=[15, 11],
            seq=[(0, 50, 1, None), (1, 60, 1, None), (2, 70, 1, None), (3, 80, 1, None)], loop=False,
            blend="normal", layer="attach_target", trigger={"event": "projectile_hit", "offset_ms": 0},
            anchor={"space": "target_native", "point": IMPACT_ANCHOR},
            notes="Disparado so pelo acerto real. Fumaca em impact-smoke; halo e anel de chao "
                  "procedurais em fireball.vfx.json#impact_halo e #ground_ring."),
        "impact-smoke": dict(
            display="Bola de Fogo: fumaca do impacto", frames=[impact_smoke(0), impact_smoke(1)],
            pivot=[15, 11], seq=[(0, 70, .70, None), (1, 80, .45, None)], loop=False,
            blend="translucent", layer="attach_target",
            trigger={"event": "projectile_hit", "offset_ms": 110},
            anchor={"space": "target_native", "point": IMPACT_ANCHOR},
            notes="Sincronizada com I2 e I3. Desenhada logo apos o corpo do impacto."),
        "impact-reduced": dict(
            display="Bola de Fogo: impacto (movimento reduzido)", frames=[impact_reduced()],
            pivot=[11, 8], seq=[(0, 120, 1, None), (0, 60, .66, None), (0, 60, .33, None)],
            loop=False, blend="normal", layer="attach_target",
            trigger={"event": "projectile_hit", "offset_ms": 0},
            anchor={"space": "target_native", "point": IMPACT_ANCHOR},
            notes="Substitui impact e impact-smoke quando reduced_motion = true. Fade em 2 degraus."),
    }


def manifest(name, p):
    seq = p["seq"]
    fw, fh = p["frames"][0].w, p["frames"][0].h
    m = {
        "name": name.replace("-", "_"),
        "effect": "fireball",
        "display_name": p["display"],
        "version": 1,
        "master_sha256": MASTER_SHA,
        "frame_size": [fw, fh],
        "pivot": p["pivot"],
        "loop": p["loop"],
        "hold_final_pose": False,
        "preview_loop": p["loop"],
        "frame_files": [f"frames/{s[0]:02d}.png" for s in seq],
        "durations_ms": [s[1] for s in seq],
        "duration_ms": sum(s[1] for s in seq),
        "modulate_alpha": [s[2] for s in seq],
        "blend": p["blend"],
        "layer": p["layer"],
        "trigger": p["trigger"],
        "anchor": p["anchor"],
        "palette": sorted({"#" + HEX[k] for f in p["frames"] for k in f.px.values()}),
        "sheet": {"file": "sheet.png", "columns": len(p["frames"]), "rows": 1, "margin": 0,
                  "spacing": 0, "order": "row_major"},
        "params": "res://art/vfx/fireball/fireball.vfx.json",
        "texture_filter": "nearest",
        "mipmaps": False,
        "notes": p["notes"],
    }
    return m


def params():
    pal = {ROLE[k]: "#" + v for k, v in HEX.items()}
    pal["shadow"] = "#" + SHADOW_HEX
    return {
        "schema": "fable-tower/vfx-params@1",
        "effect": "fireball",
        "version": 1,
        "status": "READY",
        "units": "px nativos da criatura; 1 px = 1.25 unidade local (64 px -> 80). Tempos em ms.",
        "native_to_local": N,
        "pixel_grid": {"snap_to_native": True, "antialias": False,
                       "rule": "Arredondar posicoes a px nativo inteiro antes de multiplicar por 1.25."},
        "palette": pal,
        "blend_modes": {
            "additive": "Soma de cor (CanvasItemMaterial blend_mode ADD).",
            "normal": "Mistura normal; sprites com alfa binario. modulate_alpha < 1 so em fades.",
            "translucent": "Mistura normal com alfa constante < 1 (fumaca, sombra)."},
        "additive_rule": {"max_alpha": 0.30, "scope": "todo desenho aditivo (halos, rastro, anel)",
                          "readability": "A leitura vem sempre do nucleo opaco do sprite."},
        "parts": {k: f"res://art/vfx/fireball/{k}/animation.json" for k in parts()},
        "timeline": {"caster_clip": "res://art/characters/fire-mage/special-attack/animation.json",
                     "charge_start_ms": 80, "release_event": "visual_fireball_release",
                     "release_ms": 480, "flight_time_ms": 300, "impact_ms": 780,
                     "time_reference": "Tempos relativos ao inicio do clipe special_attack; "
                                       "escalam com a velocidade de reproducao do clipe."},
        "charge_halo": {
            "blend": "additive", "layer": "attach_caster", "anchor_space": "caster_native",
            "shape": "circle",
            "stops": [{"radius": 0.45, "color": "hot", "alpha": 0.30},
                      {"radius": 1.0, "color": "edge", "alpha": 0.21}],
            "stages": [
                {"id": "pre", "start_ms": 80, "end_ms": 170, "clip_frame": 1, "diameter_px": 7, "alpha_scale": 0.5},
                {"id": "C0", "start_ms": 170, "end_ms": 280, "clip_frame": 2, "diameter_px": 7, "alpha_scale": 1.0},
                {"id": "C1", "start_ms": 280, "end_ms": 430, "clip_frame": 3, "diameter_px": 10, "alpha_scale": 1.0},
                {"id": "C2", "start_ms": 430, "end_ms": 480, "clip_frame": 4, "diameter_px": 13, "alpha_scale": 1.0}],
            "anchor_by_clip_frame": {str(k): v for k, v in CHARGE_ANCHOR.items()},
            "draw_order": "abaixo do sprite charge"},
        "charge_cancel": {"when": "morte ou atordoamento antes de release_ms", "duration_ms": 60,
                          "halo_stage": "pre", "alpha_scale": 0.5, "sprite": "ocultar",
                          "spawn_release_and_flight": False},
        "release_halo": {
            "blend": "additive", "layer": "attach_caster", "anchor_space": "caster_native",
            "anchor": RELEASE_ANCHOR, "shape": "ellipse",
            "frames": [
                {"duration_ms": 60, "size_px": [15, 11], "stops": [{"radius": 0.6, "color": "hot", "alpha": 0.30},
                                                                   {"radius": 1.0, "color": "mid", "alpha": 0.15}]},
                {"duration_ms": 60, "size_px": [19, 15], "stops": [{"radius": 1.0, "color": "edge", "alpha": 0.15}]}]},
        "flight": {
            "trajectory": "straight", "flight_time_ms": 300, "release_ms": 480, "impact_ms": 780,
            "range_cells": 3, "targeting": "nearest_single",
            "launch_anchor": {"space": "caster_native", "point": [RELEASE_ANCHOR[0] + 4, RELEASE_ANCHOR[1]]},
            "impact_anchor": {"space": "target_native", "point": IMPACT_ANCHOR},
            "ground_track": "De (pivo do conjurador + (launch.x - 32, 0)) ate o pivo do alvo. "
                            "Altura = lerp(60 - launch.y, 60 - impact.y, p) + arc.",
            "arc_height_px": 0,
            "homing": "track_target_anchor",
            "ease_in_ms": 60, "ease_in_start_speed": 0.4,
            "progress_formula": "v = 1 / (T - e*(1 - s0)/2); p(t) = v*(s0*t + (1 - s0)*t^2/(2e)) se t < e, "
                                "senao v*(e*(1 + s0)/2 + t - e). T = flight_time_ms, e = ease_in_ms, s0 = ease_in_start_speed.",
            "head_sprite": "res://art/vfx/fireball/flight/animation.json",
            "dissipate_if_hit_voided": {"duration_ms": 80, "sprite": "impact frame 03 + impact-smoke frame 01",
                                        "at": "posicao atual da cabeca", "impact": False},
            "caster_death_after_release": "O projetil continua e acerta (G5)."},
        "trail": {
            "layer": "air", "draw_order": "abaixo da cabeca", "length_px_max": 28, "width_px": [7, 2],
            "clip_at_launch": True, "rasterize": "um valor por pixel nativo (menor u), sem acumular",
            "bands": [
                {"u_max": 0.20, "color": "hot", "blend": "normal", "alpha": 1.0},
                {"u_max": 0.45, "color": "mid", "blend": "normal", "alpha": 1.0},
                {"u_max": 0.70, "color": "edge", "blend": "normal", "alpha": 1.0},
                {"u_max": 1.00, "color": "deep", "blend": "translucent", "alpha": 0.75}],
            "additive_alpha": [0.30, 0.15],
            "u": "distancia a partir da cabeca / comprimento atual (0 na cabeca, 1 na cauda)"},
        "trail_embers": {
            "blend": "normal", "layer": "air", "count": 4,
            "at_u": [0.30, 0.55, 0.80, 0.95], "colors": ["hot", "mid", "edge", "deep"],
            "side_offset_px": "meia largura + 1.5, alternando lados", "max_simultaneous_global": 32},
        "head_halo": {
            "blend": "additive", "layer": "air", "draw_order": "abaixo da cabeca", "shape": "circle",
            "diameter_px": 13, "stops": [{"radius": 0.7, "color": "mid", "alpha": 0.30},
                                         {"radius": 1.0, "color": "edge", "alpha": 0.18}]},
        "projectile_shadow": {
            "blend": "translucent", "layer": "ground", "shape": "ellipse", "size_px": [9, 3],
            "radii_px": [4.5, 1.6], "color": "shadow", "alpha": 0.40, "position": "ground_track"},
        "impact_halo": {
            "blend": "additive", "layer": "attach_target", "anchor_space": "target_native",
            "anchor": IMPACT_ANCHOR, "draw_order": "abaixo do corpo do impacto", "shape": "ellipse",
            "frames": [
                {"duration_ms": 50, "radii_px": [13, 9.5], "stops": [{"radius": 0.6, "color": "hot", "alpha": 0.30},
                                                                     {"radius": 1.0, "color": "mid", "alpha": 0.15}]},
                {"duration_ms": 60, "radii_px": [13, 9.5], "stops": [{"radius": 0.6, "color": "hot", "alpha": 0.18},
                                                                     {"radius": 1.0, "color": "mid", "alpha": 0.08}]},
                {"duration_ms": 70, "radii_px": [14, 10], "stops": [{"radius": 1.0, "color": "mid", "alpha": 0.12}]},
                {"duration_ms": 80, "radii_px": [0, 0], "stops": []}]},
        "ground_ring": {
            "optional": True, "enabled": True, "blend": "additive", "layer": "ground",
            "anchor": "pivo do alvo", "shape": "ellipse_outline", "aspect": 2.1,
            "line": "0.9 <= v <= 1.0 no campo eliptico",
            "frames": [
                {"duration_ms": 50, "width_px": 40, "color": "edge", "alpha": 0.30,
                 "inner_fill": {"from_v": 0.6, "color": "mid", "alpha": 0.12}},
                {"duration_ms": 60, "width_px": 46, "color": "edge", "alpha": 0.20},
                {"duration_ms": 70, "width_px": 52, "color": "edge", "alpha": 0.10}],
            "note": "Alfas do conceito (60/35/18%) reduzidos pela regra aditiva A11. Remover se nao ganhar leitura em jogo."},
        "hit_flash": "Mantido o HitFlash procedural existente de Arena.cs; sem alteracao.",
        "generic_trace": "Suprimir a trilha generica de Arena.cs para este ataque (A5).",
        "layers": {
            "ground": "piso -> sombra do projetil e anel de chao, sob as criaturas",
            "attach_caster": "logo apos o conjurador na ordenacao por profundidade",
            "attach_target": "logo apos o alvo na ordenacao por profundidade",
            "air": "acima das criaturas e abaixo das barras de vida"},
        "reduced_motion": {
            "charge": {"sprite": "res://art/vfx/fireball/charge/animation.json", "halo": {"diameter_px": 10, "stops_from": "charge_halo",
                                                "steps": [{"start_ms": 170, "alpha_scale": 0.5},
                                                          {"start_ms": 280, "alpha_scale": 1.0}],
                                                "end_ms": 480, "flicker": False}},
            "release": {"sprite": None, "halo": {"duration_ms": 60, "diameter_px": 9,
                                                 "color": "hot", "alpha": 0.30}},
            "flight": {"head_frame": 0, "loop": False, "trail_length_px_max": 12, "embers": False,
                       "ease_in": False, "shadow": True, "head_halo_alpha_scale": 0.73},
            "impact": {"sprite": "res://art/vfx/fireball/impact-reduced/animation.json",
                       "smoke": False, "ground_ring": False,
                       "halo": {"from": "impact_halo.frames[0]", "alpha_scale": 1.0,
                                "duration_ms": 120, "fade_with_sprite": True}},
            "cancel": "remover na hora", "screen_shake": False, "screen_flash": False},
    }


def sheet_pixels(frames):
    w, h = frames[0].w, frames[0].h
    rows = [f.rgba() for f in frames]
    return w * len(frames), h, [rows[x // w][y * w + x % w] for y in range(h) for x in range(w * len(frames))]


def build():
    for name, p in parts().items():
        d = RUNTIME / name
        for i, f in enumerate(p["frames"]):
            write_png(d / "frames" / f"{i:02d}.png", f.w, f.h, f.rgba())
        sw, sh, spx = sheet_pixels(p["frames"])
        write_png(d / "sheet.png", sw, sh, spx)
        (d / "animation.json").write_text(json.dumps(manifest(name, p), indent=2, ensure_ascii=False) + "\n",
                                          encoding="utf-8")
    (RUNTIME / "fireball.vfx.json").write_text(json.dumps(params(), indent=2, ensure_ascii=False) + "\n",
                                               encoding="utf-8")
    print("build ok:", RUNTIME)


# ---------------------------------------------------------------- checagens
def check():
    errors, report = [], []
    w, h, mpx = read_png(MASTER)
    sha = hashlib.sha256(MASTER.read_bytes()).hexdigest()
    if sha != MASTER_SHA:
        errors.append("hash do Master divergente")
    master_cols = {p[:3] for p in mpx if p[3] == 255}
    flame = {COL[k] for k in HEX}
    if not flame <= master_cols:
        errors.append("rampa fora da paleta do Master")
    for name in parts():
        d = RUNTIME / name
        m = json.loads((d / "animation.json").read_text(encoding="utf-8"))
        fw, fh = m["frame_size"]
        cols = m["sheet"]["columns"]
        sw, sh, spx = read_png(d / m["sheet"]["file"])
        n = len(m["frame_files"])
        ok_len = len(m["durations_ms"]) == n == len(m["modulate_alpha"])
        pts = m["anchor"].get("points")
        if pts is not None and len(pts) != n:
            errors.append(f"{name}: ancoras por entrada != frame_files")
        if not ok_len:
            errors.append(f"{name}: listas com tamanhos diferentes")
        if sum(m["durations_ms"]) != m["duration_ms"]:
            errors.append(f"{name}: soma das duracoes != duration_ms")
        if (sw, sh) != (fw * cols, fh):
            errors.append(f"{name}: sheet {sw}x{sh} != {fw * cols}x{fh}")
        alphas, colors, opaque = set(), set(), 0
        uniq = [f"frames/{i:02d}.png" for i in range(cols)]
        if not set(m["frame_files"]) <= set(uniq):
            errors.append(f"{name}: frame_files fora das colunas do sheet")
        for i, ff in enumerate(uniq):
            ww, hh, px = read_png(d / ff)
            if (ww, hh) != (fw, fh):
                errors.append(f"{name}/{ff}: {ww}x{hh}")
            idx = int(Path(ff).stem)
            cell = [spx[y * sw + idx * fw + x] for y in range(fh) for x in range(fw)]
            if cell != px:
                errors.append(f"{name}/{ff}: difere da celula {idx} do sheet")
            alphas |= {p[3] for p in px}
            colors |= {p[:3] for p in px if p[3]}
            opaque += sum(1 for p in px if p[3])
        if not alphas <= {0, 255}:
            errors.append(f"{name}: alfa nao binario {sorted(alphas)}")
        if not colors <= flame:
            errors.append(f"{name}: cores fora da rampa {colors - flame}")
        if not all(0 < a <= 1 for a in m["modulate_alpha"]):
            errors.append(f"{name}: modulate_alpha fora de (0, 1]")
        px0, py0 = m["pivot"]
        if not (0 <= px0 < fw and 0 <= py0 < fh):
            errors.append(f"{name}: pivo fora do quadro")
        report.append(f"{name}: {cols} quadro(s) {fw}x{fh}, sheet {sw}x{sh}, {n} entradas, "
                      f"{m['duration_ms']} ms, alfa {sorted(alphas)}, {len(colors)} cores, {opaque} px opacos")
    prm = json.loads((RUNTIME / "fireball.vfx.json").read_text(encoding="utf-8"))
    tl = prm["timeline"]
    charge = json.loads((RUNTIME / "charge/animation.json").read_text(encoding="utf-8"))
    if tl["charge_start_ms"] + charge["duration_ms"] != tl["release_ms"]:
        errors.append("carga nao termina na soltura")
    if tl["release_ms"] + tl["flight_time_ms"] != tl["impact_ms"]:
        errors.append("release + voo != impacto")
    clip = json.loads((CLIP_DIR / "animation.json").read_text(encoding="utf-8"))
    ev = [e for e in clip["events"] if e["name"] == tl["release_event"]]
    if not ev or ev[0]["time_ms"] != tl["release_ms"]:
        errors.append("evento de soltura do clipe divergente")
    starts = [sum(clip["durations_ms"][:i]) for i in range(len(clip["durations_ms"]))]
    for st in prm["charge_halo"]["stages"]:
        if starts[st["clip_frame"]] != st["start_ms"]:
            errors.append(f"estagio {st['id']} nao coincide com o quadro {st['clip_frame']} do clipe")
    smoke = json.loads((RUNTIME / "impact-smoke/animation.json").read_text(encoding="utf-8"))
    imp = json.loads((RUNTIME / "impact/animation.json").read_text(encoding="utf-8"))
    if smoke["trigger"]["offset_ms"] != sum(imp["durations_ms"][:2]) or \
            smoke["durations_ms"] != imp["durations_ms"][2:]:
        errors.append("fumaca fora de sincronia com I2-I3")
    max_add = []

    def walk(node, blend=None):
        if isinstance(node, dict):
            b = node.get("blend", blend)
            for k, v in node.items():
                if k in ("alpha", "additive_alpha") and b == "additive":
                    for a in (v if isinstance(v, list) else [v]):
                        max_add.append(a)
                walk(v, b)
        elif isinstance(node, list):
            for v in node:
                walk(v, blend)
    walk({k: v for k, v in prm.items() if k != "reduced_motion"})
    walk(prm["reduced_motion"], "additive")
    if max(max_add) > prm["additive_rule"]["max_alpha"]:
        errors.append(f"alfa aditivo acima de 30%: {max(max_add)}")
    used = set(prm["palette"].values())
    if not {c.upper() for c in used} <= {"#%02X%02X%02X" % c for c in master_cols}:
        errors.append("cor de parametro fora da paleta do Master")
    report.append(f"timeline: carga 80+{charge['duration_ms']}=480, voo 480+{tl['flight_time_ms']}={tl['impact_ms']}; "
                  f"aditivo max {max(max_add):.2f} em {len(max_add)} valores; Master sha ok={sha == MASTER_SHA}")
    print("\n".join(report))
    if errors:
        print("FALHAS:\n  " + "\n  ".join(errors))
        return 1
    print("check ok: 0 falhas")
    return 0


# ---------------------------------------------------------------- previa
FONT = {
    "A": (14, 17, 17, 31, 17, 17, 17), "B": (30, 17, 17, 30, 17, 17, 30), "C": (14, 17, 16, 16, 16, 17, 14),
    "D": (30, 17, 17, 17, 17, 17, 30), "E": (31, 16, 16, 30, 16, 16, 31), "F": (31, 16, 16, 30, 16, 16, 16),
    "G": (14, 17, 16, 23, 17, 17, 15), "H": (17, 17, 17, 31, 17, 17, 17), "I": (14, 4, 4, 4, 4, 4, 14),
    "J": (7, 2, 2, 2, 2, 18, 12), "K": (17, 18, 20, 24, 20, 18, 17), "L": (16, 16, 16, 16, 16, 16, 31),
    "M": (17, 27, 21, 21, 17, 17, 17), "N": (17, 25, 25, 21, 19, 19, 17), "O": (14, 17, 17, 17, 17, 17, 14),
    "P": (30, 17, 17, 30, 16, 16, 16), "Q": (14, 17, 17, 17, 21, 18, 13), "R": (30, 17, 17, 30, 20, 18, 17),
    "S": (15, 16, 16, 14, 1, 1, 30), "T": (31, 4, 4, 4, 4, 4, 4), "U": (17, 17, 17, 17, 17, 17, 14),
    "V": (17, 17, 17, 17, 17, 10, 4), "W": (17, 17, 17, 21, 21, 21, 10), "X": (17, 17, 10, 4, 10, 17, 17),
    "Y": (17, 17, 10, 4, 4, 4, 4), "Z": (31, 1, 2, 4, 8, 16, 31),
    "0": (14, 17, 19, 21, 25, 17, 14), "1": (4, 12, 4, 4, 4, 4, 14), "2": (14, 17, 1, 2, 4, 8, 31),
    "3": (30, 1, 1, 14, 1, 1, 30), "4": (2, 6, 10, 18, 31, 2, 2), "5": (31, 16, 16, 30, 1, 1, 30),
    "6": (14, 16, 16, 30, 17, 17, 14), "7": (31, 1, 2, 4, 8, 8, 8), "8": (14, 17, 17, 14, 17, 17, 14),
    "9": (14, 17, 17, 15, 1, 1, 14), "/": (1, 1, 2, 4, 8, 16, 16), " ": (0,) * 7, "-": (0, 0, 0, 31, 0, 0, 0),
    ".": (0, 0, 0, 0, 0, 12, 12), ":": (0, 12, 12, 0, 12, 12, 0), "%": (25, 25, 2, 4, 8, 19, 19),
    "+": (0, 4, 4, 31, 4, 4, 0), "(": (2, 4, 8, 8, 8, 4, 2), ")": (8, 4, 2, 2, 2, 4, 8),
}


class Canvas:
    def __init__(self, w, h, fill=(18, 24, 39)):
        self.w, self.h = w, h
        self.px = [list(fill) for _ in range(w * h)]

    def put(self, x, y, c, a=1.0, mode="normal"):
        if 0 <= x < self.w and 0 <= y < self.h and a > 0:
            p = self.px[y * self.w + x]
            if mode == "additive":
                for i in range(3):
                    p[i] = min(255.0, p[i] + c[i] * a)
            else:
                for i in range(3):
                    p[i] = p[i] * (1 - a) + c[i] * a

    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.put(xx, yy, c)

    def text(self, x, y, msg, c, size=1):
        for ch in msg.upper():
            for yy, bits in enumerate(FONT.get(ch, FONT[" "])):
                for xx in range(5):
                    if bits & (16 >> xx):
                        self.rect(x + xx * size, y + yy * size, size, size, c)
            x += 6 * size

    def paste(self, other, ox, oy):
        for y in range(other.h):
            for x in range(other.w):
                if 0 <= ox + x < self.w and 0 <= oy + y < self.h:
                    self.px[(oy + y) * self.w + ox + x] = list(other.px[y * other.w + x])


def rnd(v):
    return math.floor(v + .5)


def blit(cv, w, h, pix, ox, oy, scale=N, mode="normal", mul=1.0, tint=None):
    """pix: lista (r,g,b,a 0..1). Escala nearest de px nativos para unidades locais."""
    for sy in range(h):
        y0, y1 = rnd(oy + sy * scale), rnd(oy + (sy + 1) * scale)
        for sx in range(w):
            r, g, b, a = pix[sy * w + sx]
            if a <= 0:
                continue
            c = (r, g, b) if tint is None else tuple(min(255, v * t) for v, t in zip((r, g, b), tint))
            x0, x1 = rnd(ox + sx * scale), rnd(ox + (sx + 1) * scale)
            for yy in range(y0, y1):
                for xx in range(x0, x1):
                    cv.put(xx, yy, c, a * mul, mode)


def load_rgba(path):
    w, h, px = read_png(path)
    return w, h, [(r, g, b, a / 255) for r, g, b, a in px]


def crop(img, x0, y0, w, h):
    W, _, px = img
    return w, h, [px[(y0 + y) * W + x0 + x] for y in range(h) for x in range(w)]


def sprite_img(sp):
    return sp.w, sp.h, [(r, g, b, a / 255) for r, g, b, a in sp.rgba()]


def halo_img(rx, ry, stops, scale=1.0):
    """Campo eliptico na grade nativa; stops: [(raio, chave, alfa)]."""
    w, h = 2 * math.ceil(rx) + 1, 2 * math.ceil(ry) + 1
    cx, cy = w / 2, h / 2
    e = ell(max(rx, .01), max(ry, .01))
    px = []
    for y in range(h):
        for x in range(w):
            v = e(x + .5 - cx, y + .5 - cy)
            val = (0, 0, 0, 0)
            for thr, k, a in stops:
                if v <= thr:
                    val = COL[k] + (a * scale,)
                    break
            px.append(val)
    return w, h, px


ROLE_KEY = {v: k for k, v in ROLE.items()}


def stops_of(lst):
    return [(s["radius"], ROLE_KEY[s["color"]], s["alpha"]) for s in lst]


def at_seq(m, t):
    """Entrada ativa de um manifesto no instante t (ms desde o gatilho) ou None."""
    if t < 0:
        return None
    if m["loop"]:
        t %= m["duration_ms"]
    acc = 0
    for i, d in enumerate(m["durations_ms"]):
        if t < acc + d:
            return i
        acc += d
    return None


class Scene:
    PW, PH = 340, 190
    PM, PT = (70, 128), (286, 162)  # pivos locais do mago e do alvo (2 casas: i+2, j-1)

    def __init__(self):
        self.floor = load_rgba(ROOT / "art/prototype/floor-tiles.png")
        self.atlas = load_rgba(ROOT / "art/prototype/creature-atlas.png")
        clip = json.loads((CLIP_DIR / "animation.json").read_text(encoding="utf-8"))
        self.clip = clip
        self.mage = [load_rgba(CLIP_DIR / f) for f in clip["frame_files"]]
        self.idle = load_rgba(ROOT / "art/characters/fire-mage/idle/frames/00.png")
        self.target = crop(self.atlas, 2 * 64, 0, 64, 64)
        self.prm = json.loads((RUNTIME / "fireball.vfx.json").read_text(encoding="utf-8"))
        self.man, self.img = {}, {}
        for k in parts():
            m = json.loads((RUNTIME / k / "animation.json").read_text(encoding="utf-8"))
            self.man[k] = m
            sw, sh, spx = load_rgba(RUNTIME / k / "sheet.png")
            fw, fh = m["frame_size"]
            self.img[k] = [crop((sw, sh, spx), i * fw, 0, fw, fh) for i in range(m["sheet"]["columns"])]
        self.base = self.make_base()
        self.last_head = None

    def make_base(self):
        cv = Canvas(self.PW, self.PH)
        tiles = []
        for i in range(-6, 7):
            for j in range(-6, 7):
                tiles.append((i + j, self.PM[0] + (i - j) * 72, self.PM[1] + (i + j) * 34))
        tiles.sort()
        for _, x, y in tiles:
            if -80 < x < self.PW + 80 and -60 < y < self.PH + 60:
                row = 0 if x < 180 else 1
                blit(cv, 144, 84, crop(self.floor, 0, row * 84, 144, 84)[2], x - 72, y - 34, scale=1)
        return cv

    @staticmethod
    def shadow(cv, p):
        rx, ry = 23, 23 * .31
        for y in range(int(p[1] - ry - 1), int(p[1] + ry + 2)):
            for x in range(int(p[0] - rx - 1), int(p[0] + rx + 2)):
                if ((x + .5 - p[0]) / rx) ** 2 + ((y + .5 - p[1]) / ry) ** 2 <= 1:
                    cv.put(x, y, rgb("252736"))

    @staticmethod
    def bar(cv, p, enemy, frac):
        x, y = rnd(p[0] - 24), rnd(p[1] - 82)
        cv.rect(x, y, 48, 8, rgb("0D1020"))
        cv.rect(x + 2, y + 2, 44, 4, rgb("502B39" if enemy else "273E44"))
        cv.rect(x + 2, y + 2, max(1, rnd(44 * frac)), 4, rgb("FF655E" if enemy else "7BD6B2"))

    def mage_frame(self, t):
        if t >= self.clip["duration_ms"]:
            return self.idle, None
        acc = 0
        for i, d in enumerate(self.clip["durations_ms"]):
            if t < acc + d:
                return self.mage[i], i
            acc += d

    def progress(self, t, reduced):
        f = self.prm["flight"]
        T, e, s0 = f["flight_time_ms"], f["ease_in_ms"], f["ease_in_start_speed"]
        t = max(0, min(T, t))
        if reduced:
            return t / T
        v = 1 / (T - e * (1 - s0) / 2)
        return v * (s0 * t + (1 - s0) * t * t / (2 * e)) if t < e else v * (e * (1 + s0) / 2 + t - e)

    def put_attached(self, cv, origin, anchor, pivot, img, mode="normal", mul=1.0):
        w, h, px = img
        ox = origin[0] + (anchor[0] - pivot[0]) * N
        oy = origin[1] + (anchor[1] - pivot[1]) * N
        blit(cv, w, h, px, ox, oy, mode=mode, mul=mul)

    def put_centered(self, cv, origin, anchor, img, mode="additive", mul=1.0):
        w, h, px = img
        self.put_attached(cv, origin, anchor, (w // 2, h // 2), img, mode, mul)

    def render(self, t, reduced):
        P, R = self.prm, self.prm["reduced_motion"]
        cv = Canvas(self.PW, self.PH)
        cv.px = [list(p) for p in self.base.px]
        gm = (self.PM[0] - 40, self.PM[1] - 75)
        gt = (self.PT[0] - 40, self.PT[1] - 75)
        rel_ms, imp_ms = P["timeline"]["release_ms"], P["timeline"]["impact_ms"]
        la, ia = P["flight"]["launch_anchor"]["point"], P["flight"]["impact_anchor"]["point"]
        launch = (gm[0] + la[0] * N, gm[1] + la[1] * N)
        hit = (gt[0] + ia[0] * N, gt[1] + ia[1] * N)
        g0 = (self.PM[0] + (la[0] - 32) * N, self.PM[1])
        flying = rel_ms <= t < imp_ms
        p = self.progress(t - rel_ms, reduced)
        # --- chao: sombra do projetil e anel
        if flying:
            gx, gy = g0[0] + (self.PT[0] - g0[0]) * p, g0[1] + (self.PT[1] - g0[1]) * p
            sh = P["projectile_shadow"]
            w, h, pix = halo_img(sh["radii_px"][0], sh["radii_px"][1], [(1, "K", sh["alpha"])])
            img = (w, h, [rgb(SHADOW_HEX) + (q[3],) for q in pix])
            nx, ny = rnd(gx / N), rnd(gy / N)
            blit(cv, *img, (nx - img[0] // 2) * N, (ny - img[1] // 2) * N)
        ti = t - imp_ms
        gr = P["ground_ring"]
        if not reduced and gr["enabled"] and ti >= 0:
            acc = 0
            for fr in gr["frames"]:
                if ti < acc + fr["duration_ms"]:
                    rx = fr["width_px"] / 2
                    ry = rx / gr["aspect"]
                    w, h = 2 * math.ceil(rx) + 1, 2 * math.ceil(ry) + 1
                    e, pix = ell(rx, ry), []
                    for y in range(h):
                        for x in range(w):
                            v = e(x + .5 - w / 2, y + .5 - h / 2)
                            if .9 <= v <= 1:
                                pix.append(COL[ROLE_KEY[fr["color"]]] + (fr["alpha"],))
                            elif "inner_fill" in fr and fr["inner_fill"]["from_v"] < v < .9:
                                pix.append(COL[ROLE_KEY[fr["inner_fill"]["color"]]] + (fr["inner_fill"]["alpha"],))
                            else:
                                pix.append((0, 0, 0, 0))
                    self.put_centered(cv, gt, (32, 60), (w, h, pix))
                    break
                acc += fr["duration_ms"]
        # --- mago e anexos
        self.shadow(cv, self.PM)
        mimg, mf = self.mage_frame(t)
        blit(cv, *mimg, *gm)
        tc = t - 80
        if not reduced:
            i = at_seq(self.man["charge"], tc)
            if i is not None:
                cf = int(next(s["clip_frame"] for s in P["charge_halo"]["stages"] if s["start_ms"] <= t < s["end_ms"]))
                st = next(s for s in P["charge_halo"]["stages"] if s["clip_frame"] == cf)
                anchor = self.man["charge"]["anchor"]["points"][i]
                r = st["diameter_px"] / 2
                self.put_centered(cv, gm, anchor, halo_img(r, r, stops_of(P["charge_halo"]["stops"]), st["alpha_scale"]))
                idx = int(self.man["charge"]["frame_files"][i][7:9])
                self.put_attached(cv, gm, anchor, self.man["charge"]["pivot"], self.img["charge"][idx],
                                  mul=self.man["charge"]["modulate_alpha"][i])
            ri = at_seq(self.man["release"], t - rel_ms)
            if ri is not None:
                hf = P["release_halo"]["frames"][ri]
                self.put_centered(cv, gm, la, halo_img(hf["size_px"][0] / 2, hf["size_px"][1] / 2, stops_of(hf["stops"])))
                self.put_attached(cv, gm, la, self.man["release"]["pivot"], self.img["release"][ri])
        else:
            rc = R["charge"]["halo"]
            if 170 <= t < rc["end_ms"]:
                sc = [s["alpha_scale"] for s in rc["steps"] if s["start_ms"] <= t][-1]
                anchor = CHARGE_ANCHOR[mf]
                r = rc["diameter_px"] / 2
                self.put_centered(cv, gm, anchor, halo_img(r, r, stops_of(P["charge_halo"]["stops"]), sc))
                if t >= 280:
                    self.put_attached(cv, gm, anchor, self.man["charge"]["pivot"], self.img["charge"][5 if t < 430 else 6])
            rh = R["release"]["halo"]
            if rel_ms <= t < rel_ms + rh["duration_ms"]:
                r = rh["diameter_px"] / 2
                self.put_centered(cv, gm, la, halo_img(r, r, [(1, ROLE_KEY[rh["color"]], rh["alpha"])]))
        # --- alvo e anexos
        self.shadow(cv, self.PT)
        tint = (1.45, 1.32, 1.21) if 0 <= ti < 100 else None
        w, h, px = self.target
        blit(cv, w, h, px, *gt, tint=tint)
        if ti >= 0:
            if not reduced:
                ii = at_seq(self.man["impact"], ti)
                if ii is not None:
                    hf = P["impact_halo"]["frames"][ii]
                    if hf["stops"]:
                        self.put_centered(cv, gt, ia, halo_img(*hf["radii_px"], stops_of(hf["stops"])))
                    self.put_attached(cv, gt, ia, self.man["impact"]["pivot"], self.img["impact"][ii])
                si = at_seq(self.man["impact-smoke"], ti - self.man["impact-smoke"]["trigger"]["offset_ms"])
                if si is not None:
                    self.put_attached(cv, gt, ia, self.man["impact-smoke"]["pivot"], self.img["impact-smoke"][si],
                                      mul=self.man["impact-smoke"]["modulate_alpha"][si])
            else:
                m = self.man["impact-reduced"]
                ii = at_seq(m, ti)
                if ii is not None:
                    mul = m["modulate_alpha"][ii]
                    hf = P["impact_halo"]["frames"][0]
                    self.put_centered(cv, gt, ia, halo_img(*hf["radii_px"], stops_of(hf["stops"]), R["impact"]["halo"]["alpha_scale"] * mul))
                    self.put_attached(cv, gt, ia, m["pivot"], self.img["impact-reduced"][0], mul=mul)
        # --- ar: rastro, fagulhas, halo e cabeca (grade nativa global)
        if flying:
            hx = launch[0] + (hit[0] - launch[0]) * p
            hy = launch[1] + (hit[1] - launch[1]) * p
            nx, ny = rnd(hx / N), rnd(hy / N)
            self.last_head = (hx, hy)
            dx, dy = hit[0] - launch[0], hit[1] - launch[1]
            ln = math.hypot(dx, dy)
            dx, dy = dx / ln, dy / ln
            tr = P["trail"]
            tmax = R["flight"]["trail_length_px_max"] if reduced else tr["length_px_max"]
            tl = min(tmax, math.hypot(hx - launch[0], hy - launch[1]) / N)
            if tl > .5:
                w0, w1 = tr["width_px"]
                best = {}
                s = tl
                while s >= 0:
                    u = s / tl
                    r = (w0 + (w1 - w0) * u) / 2
                    px_, py_ = hx / N - dx * s, hy / N - dy * s
                    for yy in range(math.floor(py_ - r - 1), math.ceil(py_ + r + 1)):
                        for xx in range(math.floor(px_ - r - 1), math.ceil(px_ + r + 1)):
                            if (xx + .5 - px_) ** 2 + (yy + .5 - py_) ** 2 <= r * r:
                                best[xx, yy] = min(best.get((xx, yy), 9), u)
                    s -= .25
                a0, a1 = tr["additive_alpha"]
                for (xx, yy), u in best.items():
                    band = next(b for b in tr["bands"] if u <= b["u_max"])
                    c = COL[ROLE_KEY[band["color"]]]
                    if band["blend"] == "additive":
                        blit(cv, 1, 1, [c + (a0 + (a1 - a0) * u,)], xx * N, yy * N, mode="additive")
                    else:
                        blit(cv, 1, 1, [c + (band["alpha"],)], xx * N, yy * N)
                if not reduced:
                    em = P["trail_embers"]
                    for k, (uu, col) in enumerate(zip(em["at_u"], em["colors"])):
                        s = uu * tl
                        side = 1 if k % 2 == 0 else -1
                        off = (w0 + (w1 - w0) * uu) / 2 + 1.5
                        ex = math.floor(hx / N - dx * s - dy * off * side)
                        ey = math.floor(hy / N - dy * s + dx * off * side)
                        blit(cv, 1, 1, [COL[ROLE_KEY[col]] + (1,)], ex * N, ey * N)
            hh = P["head_halo"]
            r = hh["diameter_px"] / 2
            sc = R["flight"]["head_halo_alpha_scale"] if reduced else 1
            himg = halo_img(r, r, stops_of(hh["stops"]), sc)
            blit(cv, *himg, (nx - himg[0] // 2) * N, (ny - himg[1] // 2) * N, mode="additive")
            fi = 0 if reduced else at_seq(self.man["flight"], t - rel_ms)
            w, h, px = self.img["flight"][fi]
            pv = self.man["flight"]["pivot"]
            blit(cv, w, h, px, (nx - pv[0]) * N, (ny - pv[1]) * N)
        self.bar(cv, self.PM, False, 1)
        self.bar(cv, self.PT, True, .62 if ti >= 0 else 1)
        return cv


def phase(t):
    if t < 80:
        return "INICIO DO CLIPE"
    if t < 170:
        return "CARGA PRE-BRILHO 50%"
    if t < 280:
        return "CARGA C0"
    if t < 430:
        return "CARGA C1"
    if t < 480:
        return "CARGA C2"
    if t < 540:
        return "SOLTURA S0 + VOO"
    if t < 600:
        return "SOLTURA S1 + VOO"
    if t < 780:
        return "VOO 300 MS"
    if t < 1040:
        return "IMPACTO"
    return "FIM"


def quantize(frames_rgb):
    """Median cut simples sobre o histograma de cores de todos os quadros."""
    hist = {}
    for fr in frames_rgb:
        for c in fr:
            hist[c] = hist.get(c, 0) + 1
    if len(hist) <= 256:
        pal = list(hist)
        return pal, {c: i for i, c in enumerate(pal)}
    boxes = [list(hist)]
    while len(boxes) < 256:
        boxes.sort(key=lambda b: max(max(c[i] for c in b) - min(c[i] for c in b) for i in range(3)) * (len(b) > 1))
        b = boxes.pop()
        if len(b) < 2:
            boxes.append(b)
            break
        ch = max(range(3), key=lambda i: max(c[i] for c in b) - min(c[i] for c in b))
        b.sort(key=lambda c: c[ch])
        boxes += [b[:len(b) // 2], b[len(b) // 2:]]
    pal, lut = [], {}
    for b in boxes:
        tot = sum(hist[c] for c in b)
        pal.append(tuple(rnd(sum(c[i] * hist[c] for c in b) / tot) for i in range(3)))
        for c in b:
            lut[c] = len(pal) - 1
    return pal, lut


def preview():
    sc = Scene()
    PW, PH = Scene.PW, Scene.PH
    W, H = PW, 14 + (PH + 12) * 2
    ivory, warm = rgb("F1EEE3"), rgb("FF9C29")

    def header(t):
        hd = Canvas(W, 14)
        hd.text(4, 4, f"BOLA DE FOGO VFX V1 - T {t:4d} MS - {phase(t)}", ivory)
        return tuple(tuple(int(rnd(v)) for v in p) for p in hd.px)

    def frame(t):
        page = Canvas(W, H)
        for k, red in enumerate((False, True)):
            y = 14 + k * (PH + 12)
            page.text(4, y + 2, "MOVIMENTO REDUZIDO" if red else "NORMAL", warm)
            page.paste(sc.render(t, red), 0, y + 12)
        return page

    times = list(range(0, 1300, 20))  # GIF: delays < 20 ms nao sao confiaveis
    raw = []
    for t in times:
        page = frame(t)
        raw.append(tuple(tuple(int(rnd(v)) for v in p) for p in page.px))
    # agrupa quadros identicos; duracoes < 20 ms fundidas no anterior
    groups = []
    for t, fr in zip(times, raw):
        if groups and groups[-1][1] == fr:
            groups[-1][0] += 20
        else:
            groups.append([20, fr, t])
    merged = groups
    merged[-1][0] += 600
    merged = [[d, header(t) + fr[W * 14:]] for d, fr, t in merged]
    pal, lut = quantize([fr for _, fr in merged])
    S = 2
    out = []
    for d, fr in merged:
        idx = bytearray()
        for y in range(H):
            row = bytes(lut[fr[y * W + x]] for x in range(W) for _ in range(S))
            idx += row * S
        out.append((max(2, rnd(d / 10)), bytes(idx)))
    PREVIEWS.mkdir(parents=True, exist_ok=True)
    write_gif(PREVIEWS / "fireball-vfx-v1-preview.gif", W * S, H * S, pal, out)
    # prancha: momentos-chave + quadros nativos x4
    keys = [120, 220, 350, 450, 500, 560, 640, 720, 790, 840, 900, 980]
    cols, gap = 4, 6
    strip_h = 3 * 23 + 40
    zoom_h = 3 * 64 + 26
    BW = cols * PW + (cols + 1) * gap
    BH = 30 + 2 * (3 * (PH + 14) + 16) + zoom_h + strip_h + 20
    board = Canvas(BW, BH)
    board.text(gap, 8, "BOLA DE FOGO VFX V1 - PRANCHA DE PREVIA (GATE 2) - ESCALA DE JOGO 1:1", ivory, 2)
    y = 30
    for red in (False, True):
        board.text(gap, y, "MOVIMENTO REDUZIDO" if red else "NORMAL", warm)
        y += 10
        for i, t in enumerate(keys):
            x = gap + (i % cols) * (PW + gap)
            yy = y + (i // cols) * (PH + 14)
            board.paste(sc.render(t, red), x, yy)
            board.text(x + 2, yy + PH + 3, f"T {t} MS - {phase(t)}", ivory)
        y += 3 * (PH + 14) + 6
    board.text(gap, y, "RECORTES X3 (NORMAL): CARGA C2 450 MS - SOLTURA S0 500 MS - VOO 640 MS - IMPACTO I0 790 MS", ivory)
    y += 12
    zooms = [(450, (Scene.PM[0] - 40 + 44 * N, Scene.PM[1] - 75 + 13 * N)),
             (500, (Scene.PM[0] - 40 + 58 * N, Scene.PM[1] - 75 + 18 * N)), (640, None),
             (790, (Scene.PT[0] - 40 + 32 * N, Scene.PT[1] - 75 + 38 * N))]
    for i, (t, c) in enumerate(zooms):
        cvz = sc.render(t, False)
        if c is None:
            c = (sc.last_head or (170, 110))
        x0 = max(0, min(PW - 108, rnd(c[0]) - 54))
        y0 = max(0, min(PH - 64, rnd(c[1]) - 32))
        sub = (108, 64, [tuple(v for v in cvz.px[(y0 + yy) * PW + x0 + xx]) + (1,) for yy in range(64) for xx in range(108)])
        blit(board, *sub, gap + i * (3 * 108 + gap + 20), y, scale=3)
    y += 3 * 64 + 14
    board.text(gap, y, "QUADROS NATIVOS X3: CARGA C0A C0B C1A C1B C2 - SOLTURA S0 S1 - CABECA V0 V1 V2 - "
                       "IMPACTO I0-I3 - FUMACA - IMPACTO REDUZIDO", ivory)
    y += 12
    x = gap
    board.rect(gap, y, BW - 2 * gap, 3 * 23 + 8, rgb("2E4B55"))
    for k in parts():
        for w, h, px in sc.img[k]:
            blit(board, w, h, px, x, y + 4 + (23 - h) * 3 // 2, scale=3)
            x += w * 3 + 6
    write_png(PREVIEWS / "fireball-vfx-v1-board.png", BW, BH,
              [tuple(int(rnd(v)) for v in p) for p in board.px], alpha=False)
    print(f"preview ok: {len(out)} quadros GIF, {len(pal)} cores, {W * S}x{H * S}; prancha {BW}x{BH}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", choices=["build", "preview", "check", "all"])
    a = ap.parse_args()
    if a.cmd in ("build", "all"):
        build()
    rc = 0
    if a.cmd in ("check", "all"):
        rc = check()
    if a.cmd in ("preview", "all"):
        preview()
    return rc


if __name__ == "__main__":
    sys.exit(main())
