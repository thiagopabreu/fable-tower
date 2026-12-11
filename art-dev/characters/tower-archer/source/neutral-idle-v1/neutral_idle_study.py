"""Arqueiro da Torre - estudo de postura "Neutral Idle - Bow Lowered" v1 (PROPOSED).

Etapa 3 do workflow em docs/art/characters/tower-archer-neutral-idle-continuity.md.
Estudo para avaliacao conjunta Artist + Animator; nao e a Master consolidada.

Python 3, somente biblioteca padrao. Do Master v1 aprovado (fonte de identidade,
SHA-256 verificado antes e depois) reaproveita cabeca, tronco, tranca, mao livre,
aljava, pernas e botas, pixel a pixel. Braco do arco, mao do arco e arco sao
redesenhados a partir da nova anatomia: nenhum recorte do braco ou do arco antigos
e rotacionado. Somente as 31 cores do v1.

    python neutral_idle_study.py          # gera study-c.png e a prancha ABC; confere A/B
    python neutral_idle_study.py --check  # somente mede e valida, sem escrever

A, B e a prancha AB so sao gravados se nao existirem. Se existirem, o script os
regenera num diretorio temporario e confere que saem byte-identicos (EXPECTED).
"""
import argparse
import hashlib
import math
import sys
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ARCHER = HERE.parents[1]
ARTDEV = HERE.parents[3]
REPO = HERE.parents[4]
sys.path[:0] = [str(ARTDEV / "characters/tower-recruit/source/animations-v1"),
                str(ARTDEV / "vfx/fireball/source/vfx-v1")]
from master_pose import read_master, write_frame                      # noqa: E402
from fireball_vfx import Canvas, write_png, load_rgba, crop, blit     # noqa: E402

MASTER = ARCHER / "master/tower-archer-master-v1.png"
MASTER_SHA = "777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871"
OUT = ARCHER / "master/neutral-idle-v1"
FLOOR = REPO / "art/prototype/floor-tiles.png"
PIVOT = (35, 56)


def sha256(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


if sha256(MASTER) != MASTER_SHA:
    raise SystemExit("Master v1 divergente do SHA-256 aprovado")
V1 = read_master(MASTER)
PALETTE = set(V1.values())

# Legenda: as 31 cores do v1 em ordem crescente de RGB.
INK_HEX = {
    "0": "17151E", "1": "23353A", "2": "28232B", "3": "31353C", "4": "32222A",
    "5": "34464A", "6": "352D34", "7": "3D2D31", "8": "47434A", "9": "48605B",
    "A": "493B42", "B": "4D2E2B", "C": "503E42", "D": "555F43", "E": "5C4B4D",
    "F": "5F5660", "G": "638076", "H": "693C2D", "I": "774B38", "J": "7C8961",
    "K": "855039", "L": "94795D", "M": "A16540", "N": "B88669", "O": "BE7A47",
    "P": "C1A480", "Q": "DCAB84", "R": "DDA057", "S": "F0B86C", "T": "F4D8AB",
    "U": "FAE9C9"}
INK = {k: tuple(bytes.fromhex(v)) + (255,) for k, v in INK_HEX.items()}
assert set(INK.values()) == PALETTE, "legenda deve reproduzir a paleta do v1"


# ---------------------------------------------------------------- corpo comum
def erased(x, y):
    """Braco do arco e arco do v1: tudo a esquerda de x 23 e o bloco do ombro."""
    return x <= 22 or (23 <= x <= 31 and 23 <= y <= 31)


def cells(spec):
    return {(x, y): ch for y, row in spec.items() for x, ch in row}


# Colete no ombro do arco: cava 1 px mais baixa e preenchimento atras do braco.
VEST = cells({
    22: [(27, "_"), (28, "4")],
    23: [(27, "0"), (28, "H"), (29, "K"), (30, "K"), (31, "4")],
    24: [(26, "0"), (27, "H"), (28, "K"), (29, "H"), (30, "B"), (31, "I")],
    25: [(28, "7"), (29, "B"), (30, "H"), (31, "H")],
    26: [(28, "4"), (29, "B"), (30, "H"), (31, "B")],
    27: [(28, "4"), (29, "H"), (30, "H"), (31, "B")],
    28: [(28, "4"), (29, "B"), (30, "H"), (31, "B")],
    29: [(28, "0"), (29, "B"), (30, "B"), (31, "4")],
    30: [(28, "0"), (29, "4"), (30, "4"), (31, "4")],
})
# Braco pendente: manga verde-petroleo, punho enrolado claro, cotovelo de pelagem.
UPPER = cells({
    25: [(25, "5"), (26, "G"), (27, "9")],
    26: [(24, "0"), (25, "9"), (26, "G"), (27, "5")],
    27: [(23, "0"), (24, "9"), (25, "G"), (26, "9"), (27, "5")],
    28: [(23, "0"), (24, "9"), (25, "G"), (26, "9"), (27, "1")],
    29: [(23, "0"), (24, "9"), (25, "9"), (26, "5"), (27, "1")],
    30: [(23, "0"), (24, "5"), (25, "9"), (26, "5"), (27, "1")],
    31: [(22, "4"), (23, "P"), (24, "T"), (25, "Q"), (26, "Q"), (27, "L")],
    32: [(23, "4"), (24, "L"), (25, "P"), (26, "Q"), (27, "4")],
    33: [(23, "0"), (24, "O"), (25, "M"), (26, "4")],
})
# Antebraco com protetor de couro (y 34-38) e pulso de pelagem (y 39).
FORE = cells({
    34: [(22, "0"), (23, "K"), (24, "M"), (25, "4")],
    35: [(22, "0"), (23, "K"), (24, "I"), (25, "4")],
    36: [(21, "0"), (22, "H"), (23, "B"), (24, "4")],
    37: [(21, "0"), (22, "M"), (23, "K"), (24, "4")],
    38: [(20, "0"), (21, "K"), (22, "I"), (23, "4")],
    39: [(20, "0"), (21, "O"), (22, "M"), (23, "4")],
})
# Mao fechada na empunhadura, no topo da coxa.
HAND = cells({
    40: [(18, "4"), (19, "R"), (20, "S"), (21, "O"), (22, "4")],
    41: [(18, "B"), (19, "O"), (20, "R"), (21, "O"), (22, "H")],
    42: [(18, "4"), (19, "M"), (20, "O"), (21, "M"), (22, "4")],
    43: [(18, "B"), (19, "O"), (20, "M"), (21, "H"), (22, "4")],
    44: [(19, "4"), (20, "H"), (21, "4")],
})
GRIP = (19, 42)      # centro da madeira dentro da mao
SAGITTA = 7.0        # distancia madeira-corda na empunhadura (D aberto para fora)
# Perfil do arco de freixo: distancia madeira-corda em funcao de |v|/H.
# Pontas recurvadas passam 0.8 px alem da linha da corda, como no v1.
PROFILE = [(0, 7.0), (0.2, 7.0), (0.4, 6.4), (0.55, 5.2), (0.7, 3.5),
           (0.82, 1.8), (0.92, 0.3), (0.95, 0.0), (1.0, -0.8)]
GRIP_WRAP = (3.4, -4.2)   # trecho escuro da empunhadura em v (acima, abaixo)
NOCK = 0.95

# Variantes: inclinacao no plano (graus, ponta superior para fora) e meia
# distancia aparente entre pontas (H). O giro em profundidade e derivado de H.
VARIANTS = {
    "a": dict(label="A", tilt=8.0, half=15.2,
              note="INCLINADO E FLUTUANDO"),
    "b": dict(label="B", tilt=3.0, half=18.6,
              note="PONTA APOIADA NO CHAO"),
}


def interp(r):
    r = abs(r)
    for (r0, s0), (r1, s1) in zip(PROFILE, PROFILE[1:]):
        if r0 <= r <= r1:
            return s0 + (s1 - s0) * (r - r0) / (r1 - r0)
    return PROFILE[-1][1]


def geometry(tilt, half):
    t = math.radians(tilt)
    u = (-math.sin(t), -math.cos(t))     # corda, de baixo para cima
    n = (math.cos(t), -math.sin(t))      # da corda para a madeira (lado do corpo)
    mx, my = GRIP[0] - SAGITTA * n[0], GRIP[1] - SAGITTA * n[1]

    def string(v):
        return (mx + v * u[0], my + v * u[1])

    def wood(v):
        s = interp(v / half)
        x, y = string(v)
        return (x + s * n[0], y + s * n[1])
    return string, wood


def draw_bow(tilt, half):
    """Rasteriza madeira (3 px, 2 px junto as pontas) e corda (1 px) por linha."""
    string, wood = geometry(tilt, half)
    steps = 4000
    rows = {}
    for i in range(steps + 1):
        v = -half + 2 * half * i / steps
        x, y = wood(v)
        rows.setdefault(round(y), []).append((x, v))
    stave = {}
    ys = sorted(rows)
    for yy in ys:
        samples = rows[yy]
        x = sum(a for a, _ in samples) / len(samples)
        v = sum(b for _, b in samples) / len(samples)
        r, xc, up = abs(v) / half, round(x), v > 0
        if GRIP_WRAP[1] <= v <= GRIP_WRAP[0]:
            cols = {xc - 1: "0", xc: "B", xc + 1: "4"}
        elif r < 0.74:
            core = "S" if (up and 0.3 < r < 0.62) else ("R" if (up or yy % 4) else "O")
            cols = {xc - 1: "M", xc: core, xc + 1: "H" if up else "B"}
        elif yy in (ys[0], ys[-1]):
            cols = {xc: "B"}
        else:
            cols = {xc: "R" if up else "O", xc + 1: "H" if up else "B"}
        for xx, ch in cols.items():
            stave[xx, yy] = ch
    top, bottom = string(NOCK * half), string(-NOCK * half)
    chord = {}
    for yy in range(round(top[1]), round(bottom[1]) + 1):
        f = (yy - top[1]) / (bottom[1] - top[1])
        # floor: degraus da corda sempre para fora, sem estreitar o vao
        chord[math.floor(top[0] + (bottom[0] - top[0]) * f), yy] = "P"
    return stave, chord


def build(tilt, half, **_):
    """Retorna a imagem e o rotulo de camada de cada pixel."""
    img, tag = {}, {}
    for p, c in V1.items():
        if not erased(*p):
            img[p], tag[p] = c, "body"
    stave, chord = draw_bow(tilt, half)
    for layer, name in ((chord, "string"), (stave, "wood"), (VEST, "vest"),
                        (UPPER, "upper"), (FORE, "fore"), (HAND, "hand")):
        for p, ch in layer.items():
            if ch == "_":
                img.pop(p, None)
                tag.pop(p, None)
            else:
                img[p], tag[p] = INK[ch], name
    return img, tag


# ---------------------------------------------------------------- medicoes
def v1_bow_tips():
    bow = [p for p in V1 if p[0] <= 22]
    top = min(bow, key=lambda p: (p[1], p[0]))
    ys = [p for p in bow if p[1] == top[1]]
    top = (sum(p[0] for p in ys) / len(ys), top[1])
    bottom = max(bow, key=lambda p: p[1])
    return top, bottom


def body_left(tag, y, kinds=("body",)):
    xs = [x for (x, yy), k in tag.items() if yy == y and k in kinds]
    return min(xs) if xs else None


def row_centroid(layer, y):
    xs = [x for (x, yy) in layer if yy == y]
    return sum(xs) / len(xs)


def measure(key):
    spec = VARIANTS[key]
    img, tag = build(**spec)
    wood = [p for p, k in tag.items() if k == "wood"]
    chord = [p for p, k in tag.items() if k == "string"]
    bow = wood + chord
    top_y, bot_y = min(p[1] for p in bow), max(p[1] for p in bow)
    top = sorted(p for p in bow if p[1] == top_y)[0]
    bot = sorted(p for p in bow if p[1] == bot_y)[0]
    apparent = math.dist(top, bot)
    v1_top, v1_bot = v1_bow_tips()
    real = math.dist(v1_top, v1_bot)
    ratio = apparent / real
    # giro em profundidade: alturas a 1:1 e profundidade a 1:2 (dimetrica 2:1)
    phi = next(d / 10 for d in range(0, 900) if math.cos(math.radians(d / 10)) -
               .5 * math.sin(math.radians(d / 10)) <= ratio)
    # comprimento da madeira no plano do arco (sem o encurtamento do giro)
    _, wood_fn = geometry(spec["tilt"], spec["half"])
    scale = real / apparent
    pts = [wood_fn(-spec["half"] + 2 * spec["half"] * i / 2000) for i in range(2001)]
    t = math.radians(spec["tilt"])
    u, n = (-math.sin(t), -math.cos(t)), (math.cos(t), -math.sin(t))
    local = [((x * u[0] + y * u[1]) * scale, x * n[0] + y * n[1]) for x, y in pts]
    arc = sum(math.dist(a, b) for a, b in zip(local, local[1:]))
    # vao madeira-corda por linha (px livres), fora das 4 linhas junto a cada ponta;
    # nas linhas em que a mao cobre a madeira, mede ate a mao
    gaps = {}
    for y in sorted({p[1] for p in chord}):
        sx = [x for (x, yy) in chord if yy == y]
        wx = [x for (x, yy), k in tag.items() if yy == y and k in ("wood", "hand")]
        if sx and wx and top_y + 4 <= y <= bot_y - 4:
            gaps[y] = min(wx) - max(sx) - 1
    # folga entre madeira e braco (manga, antebraco) na mesma linha
    arm_gap = {}
    for y in range(top_y, 40):
        wx = [x for (x, yy), k in tag.items() if yy == y and k == "wood"]
        ax = [x for (x, yy), k in tag.items() if yy == y and k in ("upper", "fore")]
        if wx and ax:
            arm_gap[y] = min(ax) - max(wx) - 1
    # distancias livres por linha entre arco/mao e o corpo do v1 (aljava, coxa, bota)
    def free(kinds, y0, y1):
        out = {}
        for y in range(y0, y1 + 1):
            xs = [x for (x, yy), k in tag.items() if yy == y and k in kinds]
            b = body_left(tag, y)
            if xs and b is not None:
                out[y] = b - max(xs) - 1
        return out
    wood_body = free(("wood", "string"), 32, 61)
    hand_body = free(("hand",), 40, 44)
    boot = [p for p, k in tag.items() if k == "body" and p[1] >= 53 and p[0] <= 31]
    tip_boot = min(math.dist(bot, b) for b in boot)
    upper = {p for p, k in tag.items() if k == "upper"}
    fore = {p for p, k in tag.items() if k == "fore"}
    shoulder = ((row_centroid(upper, 25) + row_centroid(upper, 26)) / 2, 25.5)
    elbow = (row_centroid(upper, 33), 33)
    wrist = (row_centroid(fore, 39), 39)
    hum = math.degrees(math.atan2(shoulder[0] - elbow[0], elbow[1] - shoulder[1]))
    frm = math.degrees(math.atan2(elbow[0] - wrist[0], wrist[1] - elbow[1]))
    hand = [p for p, k in tag.items() if k == "hand"]
    return dict(
        image=img, tag=tag,
        shoulder=shoulder, elbow=elbow, wrist=wrist, grip=GRIP,
        humerus_deg=hum, forearm_deg=frm, elbow_flexion_deg=frm - hum,
        hand_box=(min(p[0] for p in hand), min(p[1] for p in hand),
                  max(p[0] for p in hand), max(p[1] for p in hand)),
        top_tip=top, bottom_tip=bot, apparent=apparent, v1_tip_to_tip=real,
        tilt_measured=math.degrees(math.atan2(bot[0] - top[0], bot[1] - top[1])),
        depth_turn_deg=phi, wood_arc=arc,
        gap_max=max(gaps.values()), gap_min=min(gaps.values()),
        wood_arm_min=min(arm_gap.values()), wood_arm_rows=arm_gap,
        wood_body_min=min(wood_body.values()),
        wood_body_rows={y: wood_body[y] for y in (36, 40, 44, 48, 52, 56) if y in wood_body},
        hand_quiver_min=min(hand_body.values()), tip_boot=tip_boot,
        tip_above_sole=61 - bot[1])


# ---------------------------------------------------------------- validacao
def connected(img):
    pts = set(img)
    seen, stack = set(), [next(iter(pts))]
    while stack:
        x, y = stack.pop()
        if (x, y) in seen:
            continue
        seen.add((x, y))
        stack += [(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                  if (x + dx, y + dy) in pts and (x + dx, y + dy) not in seen]
    return len(seen) == len(pts)


def validate(img, tag):
    problems = []
    if not all(0 <= x < 64 and 0 <= y < 64 for x, y in img):
        problems.append("pixel fora da tela 64x64")
    if not all(c[3] == 255 for c in img.values()):
        problems.append("alfa nao binario")
    if not set(img.values()) <= PALETTE:
        problems.append("cor fora da paleta do v1")
    if not connected(img):
        problems.append("silhueta desconexa")
    body = {p for p, c in V1.items() if not erased(*p)}
    over = [p for p, k in tag.items() if k in ("wood", "string") and p in body]
    if over:
        problems.append(f"arco sobre o corpo em {sorted(over)[:5]}")
    changed = {p for p in set(V1) | set(img) if p[0] >= 23 and V1.get(p) != img.get(p)}
    box = (min(p[0] for p in changed), min(p[1] for p in changed),
           max(p[0] for p in changed), max(p[1] for p in changed))
    if not (box[0] >= 23 and box[2] <= 31 and box[1] >= 22 and box[3] <= 39):
        problems.append(f"alteracao fora do ombro/braco: {box}")
    feet = [p for p in V1 if p[1] >= 45 and p[0] >= 23]
    if any(img.get(p) != V1[p] for p in feet):
        problems.append("pernas ou botas alteradas (pivo)")
    return problems, len(changed), box


# ---------------------------------------------------------------- prancha
PANEL = (70, 80, 92)
TEXT = (226, 230, 236)
DIM = (150, 160, 175)


def sprite(cv, img, ox, oy, scale=1):
    for (x, y), c in img.items():
        cv.rect(ox + x * scale, oy + y * scale, scale, scale, c[:3])


def floor_scene(cv, img, ox, oy, w, h):
    floor = load_rgba(FLOOR)
    tile = crop(floor, 0, 0, 144, 84)[2]
    sub = Canvas(w, h)
    cx, cy = w // 2, h // 2 + 22
    for _, x, y in sorted((i + j, cx + (i - j) * 72, cy + (i + j) * 34)
                          for i in range(-3, 4) for j in range(-3, 4)):
        blit(sub, 144, 84, tile, x - 72, y - 34, scale=1)
    sprite(sub, img, cx - PIVOT[0], cy - PIVOT[1])
    cv.paste(sub, ox, oy)


def board(path, results):
    col, gap = 320, 24
    W, H = gap + 3 * (col + gap), 640
    cv = Canvas(W, H, fill=(24, 29, 38))
    cv.text(gap, 16, "ARQUEIRO DA TORRE - NEUTRAL IDLE BOW LOWERED - ESTUDO V1", TEXT, 2)
    cv.text(gap, 40, "PROPOSED - NAO APROVADO - ESTUDO DE POSTURA PARA AVALIACAO", DIM)
    columns = [("MASTER V1 - REFERENCIA DE IDENTIDADE", V1, None, None)]
    columns += [(f"VARIANTE {VARIANTS[k]['label']} - {VARIANTS[k]['note']}",
                 results[k]["image"], results[k], VARIANTS[k]) for k in ("a", "b")]
    for i, (title, img, res, spec) in enumerate(columns):
        x = gap + i * (col + gap)
        cv.text(x, 66, title, TEXT)
        cv.rect(x, 80, col, col, PANEL)
        sprite(cv, img, x, 80, 5)
        cv.text(x, 80 + col + 8, "5X NEAREST", DIM)
        cv.rect(x, 424, 64, 64, PANEL)
        sprite(cv, img, x, 424)
        cv.text(x, 494, "1X", DIM)
        if res is None:
            continue
        floor_scene(cv, img, x + 76, 424, col - 76, 130)
        cv.text(x + 76, 560, "PISO DA ARENA 1X", DIM)
        lines = [f"INCLINACAO {spec['tilt']:.0f} GRAUS - GIRO {res['depth_turn_deg']:.0f} GRAUS",
                 f"PONTAS ({res['top_tip'][0]} {res['top_tip'][1]}) E "
                 f"({res['bottom_tip'][0]} {res['bottom_tip'][1]}) - {res['apparent']:.1f} PX"]
        for j, line in enumerate(lines):
            cv.text(x, 584 + j * 14, line, TEXT)
    write_png(path, W, H, [tuple(int(v) for v in p) + (255,) for p in cv.px])


# ---------------------------------------------------------------- variante C (R2)
# Diagonal "/" da R2: membro inferior desce para fora ate perto do chao; membro
# superior passa por tras da mao, do antebraco, da aljava e do quadril. Corda do
# lado do corpo (como no v1): sobe da ponta inferior e some atras do quadril.
VARIANT_C = dict(label="C", chord=53.0, half=20.8, sagitta=5.0, note="DIAGONAL DA R2")
# Perfil com reflexo, como o arco do v1: membros abaulam alem da empunhadura.
PROFILE_C = [(0, 5.0), (0.2, 5.8), (0.4, 6.6), (0.55, 6.1), (0.7, 4.5),
             (0.82, 2.5), (0.92, 0.4), (0.95, 0.0), (1.0, -0.8)]
# Somente na C: protetor com coluna iluminada mais clara, para nao sumir sobre
# a aljava a 1x. Mesmo contorno e mesmas posicoes de A e B.
FORE_C = cells({
    34: [(22, "0"), (23, "M"), (24, "K"), (25, "4")],
    35: [(22, "0"), (23, "M"), (24, "I"), (25, "4")],
    36: [(21, "0"), (22, "H"), (23, "B"), (24, "4")],
    37: [(21, "0"), (22, "M"), (23, "K"), (24, "4")],
    38: [(20, "0"), (21, "M"), (22, "I"), (23, "4")],
    39: [(20, "0"), (21, "O"), (22, "M"), (23, "4")],
})
WAIST_Y = 33


def interp_c(r):
    r = abs(r)
    for (r0, s0), (r1, s1) in zip(PROFILE_C, PROFILE_C[1:]):
        if r0 <= r <= r1:
            return s0 + (s1 - s0) * (r - r0) / (r1 - r0)
    return PROFILE_C[-1][1]


def geometry_c(chord, half, sagitta, **_):
    a = math.radians(chord)
    u = (math.sin(a), -math.cos(a))      # corda, da ponta inferior para a superior
    n = (-math.cos(a), -math.sin(a))     # da corda para a madeira (para cima e para fora)
    mx, my = GRIP[0] - sagitta * n[0], GRIP[1] - sagitta * n[1]

    def string(v):
        return (mx + v * u[0], my + v * u[1])

    def wood(v):
        s = interp_c(v / half)
        x, y = string(v)
        return (x + s * n[0], y + s * n[1])
    return string, wood, n


def draw_bow_c(chord, half, sagitta, **_):
    """Linha central da madeira com borda de costas e de barriga; corda de 1 px."""
    string, wood, n = geometry_c(chord, half, sagitta)
    core = []
    for i in range(6001):
        v = -half + 2 * half * i / 6000
        x, y = wood(v)
        q = (round(x), round(y))
        if not core or core[-1][0] != q:
            core.append((q, v))
    stave = {}
    for idx, (q, v) in enumerate(core):
        a, b = wood(v - .3), wood(v + .3)
        horizontal = abs(b[0] - a[0]) > abs(b[1] - a[1])
        if horizontal:
            sy = 1 if n[1] > 0 else -1
            back, belly = (q[0], q[1] + sy), (q[0], q[1] - sy)
        else:
            sx = 1 if n[0] > 0 else -1
            back, belly = (q[0] + sx, q[1]), (q[0] - sx, q[1])
        r = abs(v) / half
        if GRIP_WRAP[1] <= v <= GRIP_WRAP[0]:
            cols = {back: "0", belly: "4", q: "B"}
        elif v > 0:   # membro superior: so aparece em frestas, na sombra do corpo
            cols = {back: "I", belly: "4", q: "H"} if r < 0.74 else {belly: "4", q: "H"}
        elif idx == 0:
            cols = {q: "B"}
        elif r < 0.74:
            cols = {back: "M", belly: "H", q: "S" if 0.28 < r < 0.6 else "R"}
        else:
            cols = {belly: "B", q: "O"}
        for p, ch in cols.items():
            if p == q or p not in stave:
                stave[p] = ch
    (x0, y0), (x1, y1) = string(-NOCK * half), string(NOCK * half)
    chord_px = {}
    for x in range(math.floor(x0 + .5), math.floor(x1 + .5) + 1):   # eixo maior: x
        y = y0 + (y1 - y0) * (x - x0) / (x1 - x0)
        chord_px[x, math.floor(y + .5)] = "P"
    return stave, chord_px


def build_c(fore=FORE_C, **spec):
    """Arco por tras do corpo do v1; braco e mao por cima, como em A e B."""
    img, tag = {}, {}
    for p, c in V1.items():
        if not erased(*p):
            img[p], tag[p] = c, "body"
    stave, chord = draw_bow_c(**spec)
    for layer, name in ((chord, "string"), (stave, "wood")):
        for p, ch in layer.items():
            if tag.get(p) != "body" and 0 <= p[0] < 64 and 0 <= p[1] < 64:
                img[p], tag[p] = INK[ch], name
    for layer, name in ((VEST, "vest"), (UPPER, "upper"), (fore, "fore"), (HAND, "hand")):
        for p, ch in layer.items():
            if ch == "_":
                img.pop(p, None)
                tag.pop(p, None)
            else:
                img[p], tag[p] = INK[ch], name
    return img, tag, stave, chord


def cheb(a, b):
    return max(abs(a[0] - b[0]), abs(a[1] - b[1]))


def measure_c():
    spec = VARIANT_C
    img, tag, stave, chord = build_c(**spec)
    string, wood, _ = geometry_c(**spec)
    vis_wood = [p for p, k in tag.items() if k == "wood"]
    vis_string = [p for p, k in tag.items() if k == "string"]
    vis = vis_wood + vis_string
    lower = [p for p in vis_wood if p[0] < GRIP[0] or p[1] > 44]
    slit = [p for p in vis_wood if p not in lower]
    bottom = max(lower, key=lambda p: (p[1], -p[0]))
    top_geo = wood(spec["half"])
    top_px = (round(top_geo[0]), round(top_geo[1]))
    entry = max(vis_string, key=lambda p: (p[0], -p[1]))
    hidden_wood = [p for p in stave if tag.get(p) != "wood"]
    hidden_string = [p for p in chord if tag.get(p) != "string"]
    apparent = math.dist(wood(spec["half"]), wood(-spec["half"]))
    v1_top, v1_bot = v1_bow_tips()
    real = math.dist(v1_top, v1_bot)
    ratio = apparent / real
    phi = next(d / 10 for d in range(0, 900) if math.cos(math.radians(d / 10)) -
               .5 * math.sin(math.radians(d / 10)) <= ratio)
    boot = [p for p, k in tag.items() if k == "body" and p[1] >= 53 and p[0] <= 31]
    pants = [p for p, k in tag.items() if k == "body" and 40 <= p[1] <= 52 and p[0] <= 34]
    quiver = [p for p, k in tag.items() if k == "body" and 26 <= p[0] <= 31 and 32 <= p[1] <= 42]
    hand = [p for p, k in tag.items() if k == "hand"]

    def free(group, targets):
        return min(cheb(a, b) for a in group for b in targets) - 1
    # vao madeira-corda: cada pixel visivel da corda ate o membro inferior,
    # exceto 4 px junto a ponta e 2 px junto a entrada atras do corpo
    gaps = [min(cheb(p, w) for w in lower) - 1 for p in vis_string
            if cheb(p, bottom) > 4 and cheb(p, entry) > 2]
    string_pants = [cheb(p, b) - 1 for p in vis_string for b in pants if cheb(p, entry) > 2]
    return dict(
        image=img, tag=tag, bottom_tip=bottom, top_tip_geo=top_geo, top_tip_px=top_px,
        top_hidden=tag.get(top_px) not in ("wood", "string"),
        limb_deg=math.degrees(math.atan2(GRIP[0] - bottom[0], bottom[1] - GRIP[1])),
        chord_deg=spec["chord"],
        string_deg=math.degrees(math.atan2(entry[0] - bottom[0], bottom[1] - entry[1])),
        entry=entry, slit=sorted(slit), apparent=apparent, depth_turn_deg=phi,
        hidden_wood=len(hidden_wood), total_wood=len(stave),
        hidden_string=len(hidden_string), total_string=len(chord),
        visible_min_y=min(p[1] for p in vis), margin=min(min(p[0], 63 - p[0], p[1], 63 - p[1]) for p in vis),
        tip_above_sole=61 - bottom[1],
        bow_boot=free(vis, boot), wood_pants=free(lower, pants), string_pants=min(string_pants),
        wood_quiver=free(lower, quiver), slit_quiver=free(slit, quiver) if slit else None,
        hand_quiver=free(hand, quiver), gap_min=min(gaps), gap_max=max(gaps))


def validate_c(img, tag):
    problems = []
    if not all(0 <= x < 64 and 0 <= y < 64 for x, y in img):
        problems.append("pixel fora da tela 64x64")
    if not all(c[3] == 255 for c in img.values()):
        problems.append("alfa nao binario")
    if not set(img.values()) <= PALETTE:
        problems.append("cor fora da paleta do v1")
    if not connected(img):
        problems.append("silhueta desconexa")
    kept = [p for p in V1 if not erased(*p) and p not in VEST]
    if any(img.get(p) != V1[p] for p in kept):
        problems.append("pixel do v1 alterado fora do bloco do braco")
    bow = [p for p, k in tag.items() if k in ("wood", "string")]
    for y in range(40, 62):
        left = body_left(tag, y)
        if left is not None and any(p[1] == y and p[0] >= left for p in bow):
            problems.append(f"arco cruza a calca/bota na linha {y}")
    if min(p[1] for p in bow) <= WAIST_Y:
        problems.append("arco visivel acima da cintura")
    if min(min(p[0], 63 - p[0], p[1], 63 - p[1]) for p in bow) < 2:
        problems.append("arco a menos de 2 px da borda")
    return problems


def board_abc(path, results, res_c):
    col, gap = 300, 20
    W, H = gap + 4 * (col + gap), 600
    cv = Canvas(W, H, fill=(24, 29, 38))
    cv.text(gap, 16, "ARQUEIRO DA TORRE - NEUTRAL IDLE BOW LOWERED - ESTUDO V1 - A B C", TEXT, 2)
    cv.text(gap, 40, "PROPOSED - NAO APROVADO - ESTUDO DE POSTURA PARA AVALIACAO", DIM)
    columns = [("MASTER V1 - REFERENCIA DE IDENTIDADE", V1, None)]
    for k in ("a", "b"):
        r = results[k]
        columns.append((f"VARIANTE {VARIANTS[k]['label']} - {VARIANTS[k]['note']}", r["image"], [
            f"INCLINACAO {VARIANTS[k]['tilt']:.0f} - GIRO {r['depth_turn_deg']:.0f} GRAUS",
            f"PONTAS ({r['top_tip'][0]} {r['top_tip'][1]}) ({r['bottom_tip'][0]} {r['bottom_tip'][1]})"]))
    columns.append((f"VARIANTE C - {VARIANT_C['note']}", res_c["image"], [
        f"MEMBRO INFERIOR {res_c['limb_deg']:.0f} GRAUS - CORDA {res_c['chord_deg']:.0f}",
        f"PONTA ({res_c['bottom_tip'][0]} {res_c['bottom_tip'][1]}) - SUPERIOR OCULTA"]))
    for i, (title, img, lines) in enumerate(columns):
        x = gap + i * (col + gap)
        cv.text(x, 66, title, TEXT)
        cv.rect(x, 80, col, col, PANEL)
        sprite(cv, img, x - 10, 80 - 10, 5)   # 320 px de sprite; 10 px de margem vazia cortados
        cv.rect(x - 10, 70, 10, col + 20, (24, 29, 38))
        cv.rect(x + col, 70, 10, col + 20, (24, 29, 38))
        cv.rect(x, 70, col, 10, (24, 29, 38))
        cv.rect(x, 80 + col, col, 10, (24, 29, 38))
        cv.text(x, 80 + col + 8, "5X NEAREST", DIM)
        cv.rect(x, 404, 64, 64, PANEL)
        sprite(cv, img, x, 404)
        cv.text(x, 474, "1X", DIM)
        if lines is None:
            continue
        floor_scene(cv, img, x + 72, 404, col - 72, 130)
        cv.text(x + 72, 540, "PISO DA ARENA 1X", DIM)
        for j, line in enumerate(lines):
            cv.text(x, 560 + j * 14, line, TEXT)
    write_png(path, W, H, [tuple(int(v) for v in p) + (255,) for p in cv.px])


EXPECTED = {
    "study-a.png": "68164d61d1a1178593b7bb325287166efa7dbf450ae0d1df8a592b38da38d8c7",
    "study-b.png": "a458a7dbb86ab4163f1fa3fe4c9e7d2477cb103385da9fade1ebe659d5091000",
    "neutral-idle-study-v1-board.png": "acae53638aae037bf8cb37cccc9934df99b744bb617ee164db1aa7198a387132",
}


# ---------------------------------------------------------------- execucao
def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--check", action="store_true", help="somente medir e validar")
    args = ap.parse_args()
    results, failed = {}, False
    for key in VARIANTS:
        res = measure(key)
        problems, changed, box = validate(res["image"], res["tag"])
        results[key] = res
        print(f"[{key}] pixels opacos {len(res['image'])}; alterados (x>=23) {changed} em {box}")
        print(f"    ombro {res['shoulder']} cotovelo {res['elbow']} punho {res['wrist']} "
              f"empunhadura {res['grip']} mao {res['hand_box']}")
        print(f"    umero {res['humerus_deg']:.1f} graus; antebraco {res['forearm_deg']:.1f}; "
              f"flexao {res['elbow_flexion_deg']:.1f}")
        print(f"    pontas {res['top_tip']} / {res['bottom_tip']}; aparente {res['apparent']:.1f} px "
              f"(v1 {res['v1_tip_to_tip']:.1f}); inclinacao medida {res['tilt_measured']:.1f}; "
              f"giro derivado {res['depth_turn_deg']:.1f}; madeira no plano {res['wood_arc']:.1f} px")
        print(f"    vao madeira-corda livre: max {res['gap_max']} min {res['gap_min']}; "
              f"madeira/corda-corpo min {res['wood_body_min']} {res['wood_body_rows']}")
        print(f"    mao-aljava min {res['hand_quiver_min']}; ponta-bota {res['tip_boot']:.1f}; "
              f"ponta acima da sola {res['tip_above_sole']}; madeira-braco {res['wood_arm_rows']}")
        for p in problems:
            failed = True
            print("    FALHA:", p)
    if not args.check and not failed:
        OUT.mkdir(parents=True, exist_ok=True)
        for key, res in results.items():
            write_frame(OUT / f"study-{key}.png", res["image"])
            back = read_master(OUT / f"study-{key}.png")
            assert back == res["image"], "releitura divergente"
        board(OUT / "neutral-idle-study-v1-board.png", results)
        for name in ("study-a.png", "study-b.png", "neutral-idle-study-v1-board.png"):
            print(f"sha256 {name} {sha256(OUT / name)}")
    print(f"sha256 master v1 {sha256(MASTER)} ({'inalterado' if sha256(MASTER) == MASTER_SHA else 'ALTERADO'})")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
