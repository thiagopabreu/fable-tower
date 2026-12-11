"""Mira do Disparo do Caçador: Marca de Garra v1. Python 3, somente biblioteca padrao.

    python hunter_aim_mark.py build     # art/vfx/hunter-shot/hunter-aim-mark.png + .json
    python hunter_aim_mark.py preview   # art-dev/vfx/hunter-aim/previews/
    python hunter_aim_mark.py check     # limites, paleta, regioes, manifesto
    python hunter_aim_mark.py all

Conceito: docs/art/vfx/hunter-aim-concept-v1.md. Timing: docs/art/vfx/hunter-aim-timing-v1.md.
Tudo em pixels nativos. Nenhuma escala continua: a escala `s` do Animator vira deslocamento inteiro
dos rasgos externos ao longo do eixo iso perpendicular (offset()).
"""
import importlib.util
import json
import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
RUNTIME = ROOT / "art/vfx/hunter-shot"
SHEET = RUNTIME / "hunter-aim-mark.png"
MANIFEST = RUNTIME / "hunter-aim-mark.json"
PREVIEWS = ROOT / "art-dev/vfx/hunter-aim/previews"
STANDIN = ROOT / "art/characters/tower-recruit/idle/frames/00.png"

# Reusa o I/O PNG e a fonte bitmap do gerador aprovado da Bola de Fogo (sem dependencias).
_spec = importlib.util.spec_from_file_location("fbvfx", ROOT / "art-dev/vfx/fireball/source/vfx-v1/fireball_vfx.py")
fb = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(fb)

HEX = {"G": "2E2430", "R": "5C4B4D", "L": "E8DCC4", "H": "F4D8AB", "W": "A0643C", "U": "94795D", "C": "C1A480"}
ROLE = {"G": "gash", "R": "grit", "L": "lip", "H": "hot", "W": "raw", "U": "dust", "C": "chip_b"}
ALPHA = {"G": 166}  # 0,65
DESAT = {"L": "U", "H": "U", "W": "R", "C": "U"}
BAYER = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))

# Classes: caixa nativa, comprimentos (dx) dos rasgos e deslocamento de repouso (s = 1) dos externos.
CLASSES = {
    "S": {"box": (32, 16), "central": 20, "outer": 16, "x": 10, "rest_dx": 7, "silhouette_w": [0, 27]},
    "M": {"box": (40, 20), "central": 26, "outer": 20, "x": 12, "rest_dx": 10, "silhouette_w": [28, 44]},
    "L": {"box": (48, 24), "central": 30, "outer": 24, "x": 14, "rest_dx": 12, "silhouette_w": [45, 64]},
}
BASE_PARTS = ["outer", "central", "central_over", "central_hot", "central_rip", "x",
              "outer_desat", "central_desat", "rip_desat", "x_desat"]
DITHERED = ["outer_desat", "central_desat", "rip_desat", "x_desat"]
PARTS = BASE_PARTS + [f"{p}_d{k}" for p in DITHERED for k in (1, 2, 3)]
GUTTER = 1
S_MAX = 1.0  # teto do deslocamento: a marca nunca abre alem do repouso (42% da celula)
CELL_CAP = int(0.42 * 144 / 1.25)  # 48 px nativos


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


# ------------------------------------------------------------------ geometria
def gash(length, kind="normal"):
    """Rasgo no eixo iso A (sobe para a direita, 2:1). Pivo = canto superior-esquerdo do pixel (0,0)."""
    px = {}
    for i in range(length):
        x = i - length // 2
        y = -(x >> 1)
        c = 1 - abs(2 * (i + 0.5) / length - 1)
        hot = kind in ("over", "hot", "rip")
        lip = "H" if hot else "L"
        if c < 0.3:
            px[(x, y)] = "G"
            continue
        px[(x, y - 1)] = lip
        px[(x, y)] = "G"
        if kind == "rip":
            if c >= 0.65:
                px[(x, y + 1)] = "G"
                px[(x, y + 2)] = "G"
                px[(x, y + 3)] = "C"
            else:
                px[(x, y + 1)] = "G"
                px[(x, y + 2)] = "R"
        elif c >= 0.65:
            px[(x, y + 1)] = "G"
            px[(x, y + 2)] = "R"
            if kind == "hot":
                px[(x, y - 2)] = "H"
        else:
            px[(x, y + 1)] = "R"
    # terra crua no fundo do corte: o par de colunas central
    for x in (-1, 0):
        y = -(x >> 1)
        if px.get((x, y + 1)) == "G":
            px[(x, y + 1)] = "W"
        if kind == "rip" and px.get((x, y + 2)) == "G":
            px[(x, y + 2)] = "W"
    return px


def mirror(px):
    return {(-1 - x, y): k for (x, y), k in px.items()}


def desat(px):
    return {p: DESAT.get(k, k) for p, k in px.items()}


def dither(px, level):
    return {(x, y): k for (x, y), k in px.items() if BAYER[y % 4][x % 4] >= 4 * level}


def class_parts(c):
    d = CLASSES[c]
    out = {
        "outer": gash(d["outer"]),
        "central": gash(d["central"]),
        "central_over": gash(d["central"] + 4, "over"),
        "central_hot": gash(d["central"], "hot"),
        "central_rip": gash(d["central"], "rip"),
        "x": mirror(gash(d["x"])),
    }
    out["outer_desat"] = desat(out["outer"])
    out["central_desat"] = desat(out["central"])
    out["rip_desat"] = desat(out["central_rip"])
    out["x_desat"] = desat(out["x"])
    for p in DITHERED:
        for k in (1, 2, 3):
            out[f"{p}_d{k}"] = dither(out[p], k)
    return out


BODY_V = ["AD....", ".AD...", "..AAD.", "..AAD.", ".AD...", "AD...."]
BODY_PIVOT = [4, 3]


def body_v():
    return {(x, y): ("L" if ch == "A" else "G") for y, row in enumerate(BODY_V) for x, ch in enumerate(row) if ch != "."}


def offset(s, rest_dx):
    """Escala do Animator -> deslocamento inteiro (dx, dy) do externo 'proximo do centro' no eixo iso B."""
    dx = int(math.floor(rest_dx * min(s, S_MAX) + 0.5))
    return dx, (dx + 1) // 2


# ------------------------------------------------------------------ atlas
def layout():
    regions, y = {}, 0
    width = 0
    for c in "SML":
        w, h = CLASSES[c]["box"]
        for i, p in enumerate(PARTS):
            regions[f"{c}/{p}"] = [i * (w + GUTTER), y, w, h]
        width = max(width, len(PARTS) * (w + GUTTER) - GUTTER)
        y += h + GUTTER
    regions["body_v"] = [0, y, 6, 6]
    return regions, width, y + 6


def build_sheet():
    regions, W, H = layout()
    pix = [(0, 0, 0, 0)] * (W * H)
    for c in "SML":
        parts = class_parts(c)
        w, h = CLASSES[c]["box"]
        for p in PARTS:
            rx, ry, _, _ = regions[f"{c}/{p}"]
            for (x, y), k in parts[p].items():
                X, Y = rx + w // 2 + x, ry + h // 2 + y
                assert 0 <= X - rx < w and 0 <= Y - ry < h, (c, p, x, y)
                pix[Y * W + X] = rgb(HEX[k]) + (ALPHA.get(k, 255),)
    rx, ry, _, _ = regions["body_v"]
    for (x, y), k in body_v().items():
        pix[(ry + y) * W + rx + x] = rgb(HEX[k]) + (ALPHA.get(k, 255),)
    return W, H, pix, regions


def manifest(W, H, regions):
    cls = {}
    for c, d in CLASSES.items():
        w, h = d["box"]
        cls[c] = {
            "box": [w, h], "pivot": [w // 2, h // 2],
            "silhouette_width_native": d["silhouette_w"],
            "lengths_dx": {"central": d["central"], "outer": d["outer"], "x": d["x"]},
            "outer_rest_offset": list(offset(1.0, d["rest_dx"])),
            "outer_offset_table": {f"{s:.2f}": list(offset(s, d["rest_dx"]))
                                   for s in (1.25, 1.12, 1.05, 1.0, 0.9, 0.8, 0.75, 0.7, 0.65, 0.58, 0.52)},
            "regions": {p: regions[f"{c}/{p}"] for p in PARTS},
        }
    return {
        "name": "hunter_aim_mark",
        "effect": "hunter-shot",
        "display_name": "Disparo do Caçador: mira (Marca de Garra)",
        "version": 1,
        "kind": "mark",
        "sheet": {"file": "hunter-aim-mark.png", "size": [W, H], "layout": "explicit_regions", "gutter": GUTTER},
        "texture_filter": "nearest",
        "mipmaps": False,
        "blend": "normal",
        "native_to_local": 1.25,
        "palette": {ROLE[k]: "#" + v for k, v in HEX.items()},
        "part_alpha": {"gash": 0.65, "others": 1.0},
        "classes": cls,
        "body_v": {"region": regions["body_v"], "pivot": BODY_PIVOT, "plane": "body",
                   "lift": 0.3, "drawn_for": "caster_left", "flip_h_when": "caster_right",
                   "rule": "apice no contorno da silhueta do lado do atirador; nunca no terco superior do sprite"},
        "geometry": {
            "plane": "ground",
            "draw_order": "acima do piso e da sombra eliptica, abaixo de todos os sprites; body_v acima do alvo e abaixo das barras",
            "pivot_rule": "o pivo de cada regiao (centro da caixa) vai no centro da marca. Centro da marca = ponto de chao do alvo + 2 px nativos em x na direcao do atirador, preso a grade de 1,25 px locais",
            "axis_A": "como desenhado: rasgos sobem para a direita (2:1)",
            "axis_B": "flip_h de todas as regioes; inverte o sinal de dx dos deslocamentos",
            "axis_choice": "o eixo cuja direcao de tela (2,-1) ou (2,1) tem menor |cos| com v; o eixo nao muda depois do primeiro travamento",
            "outer_layout": "a mesma regiao 'outer' e desenhada duas vezes: near em -(dx,dy) e far em +(dx,dy) no eixo A (lado de cima-esquerda = -). 'near' e o lado voltado ao atirador",
            "offset_formula": "dx = floor(rest_dx * min(s, 1.0) + 0.5); dy = (dx + 1) // 2. s vem da curva do Animator; o central e o X ficam sempre em (0,0)",
            "follow": "a marca segue o ponto de chao do alvo com 1 quadro de atraso; sem rotacao",
        },
        "phases": {
            "lock": {"window_ms": [0, 33], "frames": [
                {"at_ms": 0, "parts": ["outer@near", "central_over"], "s": 1.0, "alpha": 1.0},
                {"at_ms": 17, "parts": ["outer@near", "outer@far", "central"], "s": 0.9, "alpha": 1.0},
                {"at_ms": 33, "parts": ["outer@near", "outer@far", "central"], "s": 1.0, "alpha": 1.0}],
                "note": "overshoot = central_over (mais longo e quente) no Q0; undershoot do Animator = s 0,9 no Q1"},
            "tracking": {"window_ms": ["33", "T-50"], "parts": ["outer@near", "outer@far", "central"],
                         "s": "1 - 0.35 * p_hat; p_hat = (p(u) - p(0.11)) / (1 - p(0.11)); p(u) = u + 1.2*u*(1-u)^2",
                         "alpha": 1.0, "note": "omitido se T < 150 ms"},
            "latch": {"window_ms": ["T-50", "T"], "s": "0.65 -> 0.52 ease_in_quad", "alpha": 1.0,
                      "frames": [{"at_ms": "T-50", "parts": ["outer@near", "outer@far", "central"]},
                                 {"at_ms": "T-33", "parts": ["outer@near", "outer@far", "central_hot"],
                                  "note": "degrau: lip quente + 1 px de traco (variante hot)"}],
                      "condition": "so se o alvo estiver vivo em T-50"},
            "impact": {"frames": [
                {"at_ms": "T", "parts": ["outer@near", "outer@far", "central_rip"], "s": 0.70, "alpha": 1.0},
                {"at_ms": "T+17", "parts": ["outer@near", "outer@far", "central_rip"], "s": 0.80, "alpha": 0.8}],
                "hitstop": "congela a pose de T+17 durante o hitstop global (T+20 -> T+53), se houver",
                "note": "sem branco: o 'nucleo branco' do Animator vira o lip hot do central_rip"},
            "dissipation": {"window_ms": ["T+53", "T+153"], "s": "0.80 -> 1.05 ease_out_quad",
                            "steps": [{"at": 0.0, "parts": ["outer_desat", "rip_desat"], "alpha": 0.8},
                                      {"at": 0.25, "parts": ["outer_desat_d1", "rip_desat_d1"], "alpha": 0.8},
                                      {"at": 0.5, "parts": ["outer_desat_d2", "rip_desat_d2"], "alpha": 0.7},
                                      {"at": 0.75, "parts": ["outer_desat_d3", "rip_desat_d3"], "alpha": 0.6},
                                      {"at": 1.0, "parts": []}],
                            "target_died": "mesma sequencia comprimida em 66 ms",
                            "without_hitstop": "comeca em T+33"},
            "prey_lost": {"freeze_ms": 17, "window_ms": 117, "s": "s_atual -> s_atual + 0.25 ease_out_quad em 100 ms",
                          "position": "ultimo ponto de chao conhecido; sem flash, rip, hitstop ou tremor",
                          "steps_ms": [{"at": 17, "outer": "outer_desat", "central": "central_desat"},
                                       {"at": 33, "outer": "outer_desat_d1", "central": "central_desat"},
                                       {"at": 50, "outer": "outer_desat_d2", "central": "central_desat_d1"},
                                       {"at": 67, "outer": "outer_desat_d3", "central": "central_desat_d2"},
                                       {"at": 83, "outer": None, "central": "central_desat_d3"},
                                       {"at": 117, "outer": None, "central": None}],
                          "known_only_at_T": "mantem s 0,65 sem latch e abre em T"},
            "same_target": {"x": "regiao 'x' em (0,0) sobre o central enquanto houver 2+ disparos pendentes; dissolve com x_desat_d*",
                            "relock": "2 quadros: central_over + s * 1.12; um X no maximo",
                            "timing": "segue o disparo com menor tempo restante",
                            "non_last_impact": "mini-pop s 0.52 -> 0.65 -> 0.52 em 50 ms, sem rip",
                            "merged_impacts_lt_33ms": "um unico impact"},
            "many_targets": {"full_lock_max_per_50ms": 3, "beyond": "comeca no estado de 33 ms (sem overshoot)",
                             "latch_step_only_nearest_impact": True, "others_alpha": 0.8,
                             "draw_on_top": "a marca com impacto mais proximo"},
            "reduced_motion": {"s": 0.75, "alpha": 0.7, "parts": ["outer@near", "outer@far", "central"],
                               "latch": "em T-33: central_hot com alpha 0.9",
                               "end": "impacto e perda: *_desat e d1..d3 em 100 ms, sem rip nem deslocamento",
                               "alpha_max": 0.9, "body_v": "estatico 100 ms"},
            "body_v": {"window_ms": [0, 100], "alpha": 1.0},
        },
        "notes": "Gerado por art-dev/vfx/hunter-aim/source/hunter_aim_mark.py. Sem aditivo, sem glow, sem luz, sem branco. "
                 "Classe por largura opaca da silhueta do alvo (nativos). Status: aguardando validacao no jogo (GD).",
    }


def build():
    W, H, pix, regions = build_sheet()
    fb.write_png(SHEET, W, H, pix)
    MANIFEST.write_text(json.dumps(manifest(W, H, regions), ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"sheet {W}x{H} -> {SHEET}")
    print(f"manifest -> {MANIFEST}")


# ------------------------------------------------------------------ previa
def ease_in(u):
    return u * u


def ease_out(u):
    return 1 - (1 - u) ** 2


def p_hat(u):
    p = lambda v: v + 1.2 * v * (1 - v) ** 2
    return (p(u) - p(0.11)) / (1 - p(0.11))


LOST_S = 0.80 + 0.25 * ease_out(0.17)
COLUMNS = [  # (rotulo, s, {papel: parte}, alfa, body_v)
    ("Q0", 1.0, {"near": "outer", "central": "central_over"}, 1.0, True),
    ("Q1", 0.9, {"near": "outer", "far": "outer", "central": "central"}, 1.0, True),
    ("TRK", 1 - 0.35 * p_hat(0.5), {"near": "outer", "far": "outer", "central": "central"}, 1.0, False),
    ("T-50", 0.65, {"near": "outer", "far": "outer", "central": "central"}, 1.0, False),
    ("T-33", 0.65 - 0.13 * ease_in(0.34), {"near": "outer", "far": "outer", "central": "central_hot"}, 1.0, False),
    ("T", 0.70, {"near": "outer", "far": "outer", "central": "central_rip"}, 1.0, False),
    ("HIT", 0.80, {"near": "outer", "far": "outer", "central": "central_rip"}, 0.8, False),
    ("D1", 0.80 + 0.25 * ease_out(0.25), {"near": "outer_desat_d1", "far": "outer_desat_d1", "central": "rip_desat_d1"}, 0.8, False),
    ("D2", 0.80 + 0.25 * ease_out(0.5), {"near": "outer_desat_d2", "far": "outer_desat_d2", "central": "rip_desat_d2"}, 0.7, False),
    ("D3", 0.80 + 0.25 * ease_out(0.75), {"near": "outer_desat_d3", "far": "outer_desat_d3", "central": "rip_desat_d3"}, 0.6, False),
    ("P33", 0.80 + 0.25 * ease_out(0.33), {"near": "outer_desat_d1", "far": "outer_desat_d1", "central": "central_desat"}, 1.0, False),
    ("P50", 0.80 + 0.25 * ease_out(0.5), {"near": "outer_desat_d2", "far": "outer_desat_d2", "central": "central_desat_d1"}, 1.0, False),
    ("P83", 1.05, {"central": "central_desat_d3"}, 1.0, False),
    ("X2", 0.80, {"near": "outer", "far": "outer", "central": "central", "x": "x"}, 1.0, False),
    ("RM", 0.75, {"near": "outer", "far": "outer", "central": "central"}, 0.7, False),
]
ROWS = [("S", "S", False, True), ("M", "M", False, True), ("L", "L", False, True), ("LB", "L", True, True),
        ("S-", "S", False, False), ("M-", "M", False, False), ("L-", "L", False, False)]
PW, PH, LW, TH = 118, 84, 18, 11  # celula real: 144x68 locais = 115x54 nativos
BG, FLOOR, FLOOR_D, SHADOW = (18, 24, 39), rgb("2E4B55"), rgb("1C2931"), rgb("1C1620")


def put(img, W, x, y, c, a):
    if 0 <= x < W and 0 <= y < len(img) // W:
        o = img[y * W + x]
        img[y * W + x] = tuple(int(o[i] * (1 - a) + c[i] * a + 0.5) for i in range(3))


def panel(img, W, ox, oy, cls, flip, creature, standin, col):
    label, s, roles, alpha, bodyv = col
    cx, cy = ox + PW // 2, oy + 55
    for y in range(oy, oy + PH):
        for x in range(ox, ox + PW):
            d = abs(x - cx + 0.5) / 2 + abs(y - cy + 0.5)
            if d <= 27:
                put(img, W, x, y, FLOOR_D if d > 26 else FLOOR, 1.0)
    for y in range(-4, 5):
        for x in range(-12, 13):
            if (x / 12) ** 2 + (y / 4) ** 2 <= 1:
                put(img, W, cx + x, cy + y, SHADOW, 0.5)
    parts = class_parts(cls)
    dx, dy = offset(s, CLASSES[cls]["rest_dx"])
    place = {"near": (-dx, -dy), "far": (dx, dy), "central": (0, 0), "x": (0, 0)}
    for role in ("near", "far", "x", "central"):
        if role not in roles:
            continue
        px = parts[roles[role]]
        if flip:
            px = mirror(px)
        ex, ey = place[role]
        ex = -ex if flip else ex
        for (x, y), k in px.items():
            put(img, W, cx + ex + x, cy + ey + y, rgb(HEX[k]), alpha * ALPHA.get(k, 255) / 255)
    if creature:
        sw, sh, spx = standin
        bottom = max(y for y in range(sh) for x in range(sw) if spx[y * sw + x][3])
        for y in range(sh):
            for x in range(sw):
                r, g, b, a = spx[y * sw + x]
                if a:
                    put(img, W, cx - sw // 2 + x, cy + 3 - bottom + y, (r, g, b), a / 255)
        if bodyv:  # atirador a esquerda: apice no contorno esquerdo, na altura de contato (lift 0,3)
            top = cy + 3 - bottom
            ry = bottom - int(0.3 * 64)
            edge = min(x for x in range(sw) if spx[ry * sw + x][3])
            for (x, y), k in body_v().items():
                put(img, W, cx - sw // 2 + edge - 1 - BODY_PIVOT[0] + x, top + ry - BODY_PIVOT[1] + y, rgb(HEX[k]), 1.0)


def preview():
    standin = fb.read_png(STANDIN)
    W, H = LW + PW * len(COLUMNS), TH + PH * len(ROWS)
    img = [BG] * (W * H)

    class C:  # adaptador para a fonte do gerador da Bola de Fogo
        def rect(self, x, y, w, h, c):
            for yy in range(y, y + h):
                for xx in range(x, x + w):
                    put(img, W, xx, yy, c, 1.0)
    cv = C()
    text = lambda x, y, msg: fb.Canvas.text(cv, x, y, msg, (200, 190, 170)) if hasattr(fb, "Canvas") else None
    for i, col in enumerate(COLUMNS):
        text(LW + i * PW + 2, 2, col[0])
    for r, (label, cls, flip, creature) in enumerate(ROWS):
        text(1, TH + r * PH + 4, label)
        for i, col in enumerate(COLUMNS):
            panel(img, W, LW + i * PW, TH + r * PH, cls, flip, creature, standin, col)
    PREVIEWS.mkdir(parents=True, exist_ok=True)
    fb.write_png(PREVIEWS / "hunter-aim-phases-x1.png", W, H, [c + (255,) for c in img])
    big = [img[(y // 4) * W + x // 4] for y in range(H * 4) for x in range(W * 4)]
    fb.write_png(PREVIEWS / "hunter-aim-phases-x4.png", W * 4, H * 4, [c + (255,) for c in big])
    W2, H2, sheet, _ = build_sheet()
    flat = [BG if p[3] == 0 else p[:3] for p in sheet]
    big = [flat[(y // 4) * W2 + x // 4] for y in range(H2 * 4) for x in range(W2 * 4)]
    fb.write_png(PREVIEWS / "hunter-aim-mark-sheet-x4.png", W2 * 4, H2 * 4, [c + (255,) for c in big])
    print(f"preview {W}x{H} (x1), {W * 4}x{H * 4} (x4) -> {PREVIEWS}")


# ------------------------------------------------------------------ checagens
def check():
    errs = []
    W, H, pix, regions = build_sheet()
    w, h, disk = fb.read_png(SHEET)
    if (w, h) != (W, H) or disk != pix:
        errs.append("sheet em disco difere do gerado")
    allowed = {rgb(v) + (ALPHA.get(k, 255),) for k, v in HEX.items()} | {(0, 0, 0, 0)}
    bad = {p for p in disk if p not in allowed}
    if bad:
        errs.append(f"cores fora da paleta: {sorted(bad)[:4]}")
    if any(p[:3] == (255, 255, 255) and p[3] for p in disk):
        errs.append("branco puro presente")
    m = json.loads(MANIFEST.read_text(encoding="utf-8"))
    if m["sheet"]["size"] != [W, H]:
        errs.append("tamanho do sheet no manifesto")
    rects = [tuple(r) for c in m["classes"].values() for r in c["regions"].values()] + [tuple(m["body_v"]["region"])]
    for i, a in enumerate(rects):
        if a[0] + a[2] > W or a[1] + a[3] > H:
            errs.append(f"regiao fora do sheet {a}")
        for b in rects[i + 1:]:
            if a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]:
                errs.append(f"regioes sobrepostas {a} {b}")
    for c, d in CLASSES.items():
        bw, bh = d["box"]
        parts = class_parts(c)
        for s in (1.25, 1.12, 1.05, 1.0, 0.52):  # composicao completa: extensao real <= caixa nominal e <= 42% da celula
            dx, dy = offset(s, d["rest_dx"])
            pts = ([(x + dx, y + dy) for (x, y) in parts["outer"]] + [(x - dx, y - dy) for (x, y) in parts["outer"]]
                   + list(parts["central"]))
            cw = max(p[0] for p in pts) - min(p[0] for p in pts) + 1
            ch = max(p[1] for p in pts) - min(p[1] for p in pts) + 1
            if cw > bw or ch > bh or cw > CELL_CAP:
                errs.append(f"{c}: composicao em s={s} mede {cw}x{ch} (caixa {bw}x{bh}, teto {CELL_CAP})")
        if bw > CELL_CAP:
            errs.append(f"{c}: caixa acima de 42% da celula")
        for p in DITHERED:
            n = [len(parts[p])] + [len(parts[f"{p}_d{k}"]) for k in (1, 2, 3)]
            if not n[0] > n[1] > n[2] > n[3] > 0:
                errs.append(f"{c}/{p}: dither nao decresce {n}")
    print("\n".join(errs) if errs else f"OK: sheet {W}x{H}, {len(rects)} regioes, paleta {len(HEX)} cores, sem branco, sem sobreposicao")
    return 1 if errs else 0


def main():
    cmd = sys.argv[1] if len(sys.argv) > 1 else "all"
    if cmd in ("build", "all"):
        build()
    if cmd in ("preview", "all"):
        preview()
    if cmd in ("check", "all"):
        return check()
    return 0


if __name__ == "__main__":
    sys.exit(main())
