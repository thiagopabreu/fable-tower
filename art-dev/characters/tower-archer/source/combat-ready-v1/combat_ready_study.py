"""Arqueiro da Torre - estudo de postura "Combat Ready Idle" v1 (PROPOSED, Gate 2).

Etapa 3 de docs/art/characters/tower-archer-neutral-idle-continuity.md (secao
"Direcao vigente: Combat Ready Idle"). Estudo para a revisao do Animator e a
escolha do Game Director; nao e a Master consolidada e nao substitui o v1.

Python 3, somente biblioteca padrao (sem PIL). Identidade: Master v1 aprovado,
SHA-256 conferido antes e depois. Cabeca, rosto, orelhas, tranca, laco, colete
com remendo e quadril sao recompostos pixel a pixel a partir do v1, so com
translacao inteira (sem rotacao). Bracos, maos, aljava, pernas, botas e arco sao
redesenhados a mao na grade nativa, com as 31 cores do v1 e luz do v1 (alta, a
esquerda). Arco no lado DIREITO da imagem, aljava no quadril do mesmo lado, mao
do disparo a esquerda; o sprite nao e espelhado.

    python combat_ready_study.py           # mede e valida em memoria; nao grava
    python combat_ready_study.py --write   # grava proposal-1..3.png e a prancha

So grava em art-dev/characters/tower-archer/master/combat-ready-v1/ e recusa
qualquer outro destino, arquivos somente leitura e nomes fora da lista.
"""
import argparse
import hashlib
import math
import os
import sys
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
from fireball_vfx import FONT                                         # noqa: E402

MASTER = ARCHER / "master/tower-archer-master-v1.png"
MASTER_SHA = "777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871"
OUT = ARCHER / "master/combat-ready-v1"
ALLOWED = {"proposal-1.png", "proposal-2.png", "proposal-3.png", "combat-ready-study-v1-board.png"}
FLOOR = REPO / "art/prototype/floor-tiles.png"
RECRUIT = ARTDEV / "characters/tower-recruit/master/tower-recruit-master-v1.png"
MAGE = ARTDEV / "characters/fire-mage/master/fire-mage-master-v1.png"
PIVOT = (35, 56)
RECRUIT_PIVOT = (32, 62)
MAGE_PIVOT = (32, 60)

# Arquivos historicos protegidos (somente leitura desde 2026-12-10) e referencias.
PROTECTED = {
    "art-dev/characters/tower-archer/master/tower-archer-master-v1.png": MASTER_SHA,
    "art-dev/characters/tower-archer/master/v2-candidate/tower-archer-master-v2.png":
        "67a676f3a032117fb3da4c1516f350e9edea5905ef2777dc452bde25bbafb107",
    "art-dev/characters/tower-archer/master/v2-candidate/tower-archer-master-v2-review.png":
        "a9a2b0386649e4b264229ba3f4d5852ccc1e151a2e6c35c9415a1f95d4ddcc04",
    "art-dev/characters/tower-archer/master/v3-candidate/tower-archer-master-v3.png":
        "463df2ba502ce999c06c4cd042a051950c53febe853d20840e416de1d7e3177d",
    "art-dev/characters/tower-archer/master/v3-candidate/tower-archer-master-v3-review.png":
        "1512bf61afe8d16de83087409e9527953b9573b3a9c5be03b766eb29bd80952b",
    "art-dev/characters/tower-archer/master/pose-study-v1/pose-a.png":
        "166519a0af1b7c2e0ed78b41fb48ed0d71e60fdc9b1ca65b6b58347250136ac1",
    "art-dev/characters/tower-archer/master/pose-study-v1/pose-b.png":
        "dcf66ae42e337ae8a074cbb9bcd574f5174052d21d972c6575e397f32d3df081",
    "art-dev/characters/tower-archer/master/pose-study-v1/pose-c.png":
        "c098c6470ffd031e1f8c5eb2a8b27613c888067e7b6856b81529fdb2e34de05e",
    "art-dev/characters/tower-archer/master/pose-study-v1/README.md":
        "9d5342362a13d982400c9fba19b774d5a36c19a57ac939d07a7d1346c6479f5b",
    "art-dev/characters/tower-archer/master/pose-study-v1/arqueiro-estudo-de-postura.png":
        "cb30c8d396a0a6f706f48dd338b6e5730b647e2c4a86c8002ebca929f8cc0891",
    "art-dev/characters/tower-archer/master/neutral-idle-v1/study-a.png":
        "68164d61d1a1178593b7bb325287166efa7dbf450ae0d1df8a592b38da38d8c7",
    "art-dev/characters/tower-archer/master/neutral-idle-v1/study-b.png":
        "a458a7dbb86ab4163f1fa3fe4c9e7d2477cb103385da9fade1ebe659d5091000",
    "art-dev/characters/tower-archer/master/neutral-idle-v1/neutral-idle-study-v1-board.png":
        "acae53638aae037bf8cb37cccc9934df99b744bb617ee164db1aa7198a387132",
    "art-dev/characters/tower-archer/master/neutral-idle-v1/README.md":
        "8243154ce896ea03c57ecc06682e15bb02f261d51bc37debba0d45299f49da14",
    "art-dev/characters/tower-archer/master/neutral-idle-v1/references/reference-board-v1.jpg":
        "a5fe874cc1788fca258702d208bb2161f047731a14f93da4916b0ef28bfbe3b0",
    "art-dev/characters/tower-archer/source/neutral-idle-v1/neutral_idle_study.py":
        "068a8450b668988a346fd5cab5a35609cd105a41c08b48b2d0df8db4b01af153",
    "art/prototype/floor-tiles.png":
        "de65e5102e41c43a37c5872b4dab4a2595d6e94bd602164cda4093e75d99feb0",
    "art-dev/characters/tower-recruit/master/tower-recruit-master-v1.png":
        "f4ceb8fd74cd4fc2d4ab3b1c7dd12dfff9fab19d57830c3121916a01b1308314",
    "art-dev/characters/fire-mage/master/fire-mage-master-v1.png":
        "e9179657f56b35ff1acfb3d4d3c5e2c0eeb8253818fd515c371b6d04b973890b",
}


def sha256(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def check_protected():
    bad = [rel for rel, h in PROTECTED.items() if sha256(REPO / rel) != h]
    ro = [rel for rel in PROTECTED if "tower-archer" in rel and os.access(REPO / rel, os.W_OK)]
    return bad, ro


if sha256(MASTER) != MASTER_SHA:
    raise SystemExit("Master v1 divergente do SHA-256 aprovado")
V1 = read_master(MASTER)
PALETTE = {c[:3] for c in V1.values()}

# Legenda: as 31 cores do v1 em ordem crescente de RGB (mesma do estudo anterior).
INK_HEX = {
    "0": "17151E", "1": "23353A", "2": "28232B", "3": "31353C", "4": "32222A",
    "5": "34464A", "6": "352D34", "7": "3D2D31", "8": "47434A", "9": "48605B",
    "A": "493B42", "B": "4D2E2B", "C": "503E42", "D": "555F43", "E": "5C4B4D",
    "F": "5F5660", "G": "638076", "H": "693C2D", "I": "774B38", "J": "7C8961",
    "K": "855039", "L": "94795D", "M": "A16540", "N": "B88669", "O": "BE7A47",
    "P": "C1A480", "Q": "DCAB84", "R": "DDA057", "S": "F0B86C", "T": "F4D8AB",
    "U": "FAE9C9"}
INK = {k: tuple(bytes.fromhex(v)) + (255,) for k, v in INK_HEX.items()}
CODE = {v[:3]: k for k, v in INK.items()}
assert {c[:3] for c in INK.values()} == PALETTE, "legenda difere da paleta do v1"


# ---------------------------------------------------------------- grade de trabalho
def v1_grid():
    return [[CODE[V1[(x, y)][:3]] if (x, y) in V1 else "." for x in range(64)] for y in range(64)]


# Regioes do v1 que NAO entram no nucleo reaproveitado (arco, bracos, aljava, pernas).
CORE_CUTS = ((0, 22, 0, 63), (17, 29, 24, 33), (44, 63, 21, 35), (25, 31, 31, 43), (0, 63, 44, 63))


def core(dx, dy):
    """Cabeca, tranca, laco, colete e quadril do v1, transladados (dx, dy) inteiros."""
    src = v1_grid()
    for x0, x1, y0, y1 in CORE_CUTS:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                src[y][x] = "."
    g = [["."] * 64 for _ in range(64)]
    for y in range(64):
        for x in range(64):
            if src[y][x] != ".":
                g[y + dy][x + dx] = src[y][x]
    return g


def v1copy(g, x0, x1, y0, y1, dx, dy):
    src = v1_grid()
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if src[y][x] != ".":
                g[y + dy][x + dx] = src[y][x]


def patch(g, x0, y0, rows):
    """Pinta uma peca desenhada a mao. ' ' e '.' preservam; '_' apaga."""
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch in " .":
                continue
            g[y0 + j][x0 + i] = "." if ch == "_" else ch


# ---------------------------------------------------------------- arco de freixo
def bow_geometry(G, theta, sag, hs, e, m=3.0, tip_d=0.8):
    """Linguagem do arco v1: miolo reto na empunhadura, membros retos ate os nocks e
    pontas prolongadas sobre a linha da corda. G = centro da empunhadura na madeira,
    theta = inclinacao do eixo do arco com a vertical (ponta superior para a direita),
    sag = vao madeira-corda na empunhadura. Madeira por fora (direita), corda do lado
    do corpo."""
    t = math.radians(theta)
    v = (math.sin(t), -math.cos(t))
    n = (math.cos(t), math.sin(t))
    S = (G[0] - sag * n[0], G[1] - sag * n[1])

    def d(s):
        a = abs(s)
        if a <= m:
            return sag
        if a <= hs:
            return sag + (tip_d - sag) * (a - m) / (hs - m)
        return tip_d * (1 - (a - hs) / e)

    def C(s):
        k = d(s)
        return (S[0] + s * v[0] + k * n[0], S[1] + s * v[1] + k * n[1])

    nock_u = (S[0] + hs * v[0] + .3 * n[0], S[1] + hs * v[1] + .3 * n[1])
    nock_l = (S[0] - hs * v[0] + .3 * n[0], S[1] - hs * v[1] + .3 * n[1])
    return C, nock_u, nock_l, hs + e


def rnd(p):
    return (math.floor(p[0] + .5), math.floor(p[1] + .5))


def line_px(a, b):
    (x0, y0), (x1, y1) = a, b
    k = max(abs(x1 - x0), abs(y1 - y0))
    return [(math.floor(x0 + (x1 - x0) * i / k + .5), math.floor(y0 + (y1 - y0) * i / k + .5))
            for i in range(k + 1)]


def paint_bow(g, spec):
    """Corda primeiro (fica atras da madeira e das maos), depois a madeira linha a linha:
    [luz][meio][sombra/contorno], luz do v1 vinda de cima e da esquerda."""
    C, nu, nl, half = bow_geometry(spec["G"], spec["theta"], spec["sag"], spec["hs"], spec["e"])
    string = line_px(rnd(nu), rnd(nl))
    for x, y in string:
        g[y][x] = "P"
    rows = {}
    steps = 3000
    for i in range(steps + 1):
        s = -half + 2 * half * i / steps
        x, y = C(s)
        rows.setdefault(math.floor(y + .5), []).append((x, s))
    wood = {}
    for y, samples in sorted(rows.items()):
        xs = [math.floor(x + .5) for x, _ in samples]
        s = sum(v for _, v in samples) / len(samples)
        lo, hi = min(xs), max(xs)
        a = abs(s)
        if a <= spec.get("grip", 2.5):
            pal = ("4", "B", "0")
        elif s > 0:
            pal = ("S", "O", "H") if a < spec["hs"] - 3 else ("R", "M", "H")
        else:
            pal = ("R", "M", "H") if a < spec["hs"] - 3 else ("O", "M", "H")
        if a > half - 1.6:                      # ponta: 2 px, sem luz
            cells = [(x, pal[1]) for x in range(lo, hi + 1)] + [(hi + 1, "H")]
        else:
            cells = [(lo - 1, pal[0])] + [(x, pal[1]) for x in range(lo, hi + 1)] + [(hi + 1, pal[2])]
        for x, c in cells:
            g[y][x] = c
            wood[(x, y)] = c
    top = min(wood, key=lambda p: (p[1], p[0]))
    bottom = max(wood, key=lambda p: (p[1], -p[0]))
    return dict(string=string, wood=wood, tip_top=top, tip_bottom=bottom,
                nock_top=rnd(nu), nock_bottom=rnd(nl), C=C, half=half)


# ---------------------------------------------------------------- pecas comuns
# Aljava curta do v1, refeita para o quadril direito da imagem: penas claras com
# sombra a direita, boca de couro com a luz na borda esquerda.
QUIVER = [
    "..0U.Q0",
    ".LUTLQ4",
    ".NQNTN4",
    ".0MKHB0",
    ".BMKKH4",
    ".4KKHB.",
    ".4KIH4.",
    "0MKHB..",
    "4KIH4..",
    "4KHB0..",
    "0HB4...",
    ".04....",
]
# Punho do arco: dedos sobre a empunhadura escura, nos dedos a luz do v1.
FIST = [
    ".0HMO4.",
    "0KORSO0",
    "4MOROK0",
    "4HMOMH4",
    ".4BHB0.",
]


# ---------------------------------------------------------------- propostas
def proposal_1():
    """Guarda escalonada: base escalonada do v1 com joelhos cedidos, braco do arco
    semiflexionado no ar, arco em diagonal ao lado e a frente, mao do disparo
    suspensa diante do ventre."""
    g = core(1, 1)
    patch(g, 26, 35, [            # quadril e barra do colete do lado proximo
        "_0HKKHB",
        "_0KMKH4",
        "_0BHB422",
        "__0ACA76",
        "__0AEA7",
        "__0ACAA",
    ])
    patch(g, 24, 41, [            # pernas: tras (proxima) e frente (distante)
        "....0ACA772C66A600227660",
        "....0AEAAA667A600226660.",
        "...0ACAA7AAAA60.0226420.",
        "...0AACA7AA760.022226A0.",
        "...06AACA7662..0267620..",
        "..02AAEA7762..0276220...",
        "..0A6AAA7620.04BHHB0....",
        "..06A6A7620..4BKHB4.....",
        "..027AA7620.0BKHHB0.....",
        "..027766620.0HMKHB0.....",
        "..00267220..4KMMK4......",
        "..440224_0...04440......",
        "...4HHHB0...............",
        "...4BHB0................",
        "...4BBB0................",
        "..0BHB40................",
        "..4HHH4.................",
        ".0HHHK0.................",
        ".4HKMM0.................",
        ".4BHB4..................",
        "..044...................",
    ])
    patch(g, 43, 33, QUIVER)
    v1copy(g, 44, 52, 21, 27, 1, 1)                 # ombro e manga distante do v1
    bow = paint_bow(g, BOWS[1])
    patch(g, 46, 29, [                              # antebraco com protetor
        ".CIIKORK....",
        "....0KORSMK.",
        ".....0HMKIH.",
        "......4BH...",
    ])
    patch(g, 55, 31, FIST)
    patch(g, 24, 25, [                              # braco do disparo
        "_.59GG95",
        "_5GGG995H",
        "_9G99955B",
        "_9G9955",
        "_59995",
        "_15951",
        "_0LPQQN0",
        "0NQTTQLKORROK",
        "_CLNNLEHOOMOOR",
        "__0CC0_0BHKKKM",
    ])
    patch(g, 37, 31, [                              # mao do disparo, solta
        "0HO4",
        "ORSO0",
        "OORM4",
        "KMOK0",
        "4BH4",
    ])
    return g, bow


def proposal_2():
    """Guarda ancorada baixa: base compacta e mais baixa, cotovelo do arco junto as
    costelas, antebraco para frente e para baixo, arco baixo diante da perna da
    frente; braco do disparo com o cotovelo a frente e a mao na boca da aljava."""
    g = core(0, 2)
    patch(g, 25, 36, [            # quadril e barra do colete do lado proximo
        "_0HKKHB",
        "_0KMKH4",
        "_0BHB422",
        "__0ACA76",
        "__0AEA7",
        "__0ACAA",
    ])
    patch(g, 23, 42, [            # pernas: base compacta, joelhos mais cedidos
        "....0ACA772C66A600227660",
        "....0AEAAA667A600226660.",
        "...0ACAA7AAAA60.0226420.",
        "...0AACA7AA760.022226A0.",
        "...06AACA7662..0267620..",
        "..02AAEA7762.02762200...",
        "..0A6AAA7720.0276220....",
        "..06A6A7620..4BHHB0.....",
        "..027AA7620..4BKHB4.....",
        "..027766620.0BKHHB0.....",
        "..00267220.0HMKKHB0.....",
        "..440224_0.4KMMK40......",
        "...4HHHB0...04440.......",
        "...4BHB0................",
        "..0BHHB4................",
        "..4HHHH4................",
        ".0HHHKK0................",
        ".4HKMMM0................",
        ".4BHBHB4................",
        "..04444.................",
    ])
    patch(g, 42, 35, QUIVER)
    v1copy(g, 44, 50, 21, 24, 0, 2)                  # ombro distante do v1
    patch(g, 43, 27, [                               # braco junto as costelas
        "M219953",
        "K019951",
        "B039551",
        ".035951",
        "..LNQQPNC",
        "..ELNNQL0",
    ])
    bow = paint_bow(g, BOWS[2])
    patch(g, 46, 33, [                               # antebraco com protetor
        "0CKORO4",
        "..0KORSMK",
        "....0HMKIH",
        ".....04BH",
    ])
    patch(g, 54, 35, FIST)
    patch(g, 24, 29, [                               # lateral do colete atras do braco
        "0",
        "0H",
        "0HK",
        "0BH",
        ".0B",
        ".0HB",
        "..0HB",
    ])
    patch(g, 24, 26, [                               # braco do disparo: cotovelo a frente
        ".59GG95",
        "5GGG995",
        "9G999551",
        ".9G99551",
        "..9G9951",
        "...999551",
        "...0LPQQN0",
        "...0NQTTQLKORO",
        "....CLNNLEHOOMO",
        ".....0CC0.0BHKK",
    ])
    patch(g, 37, 33, [                               # mao do disparo na boca da aljava
        ".0HO4",
        ".ORSO0",
        ".OORM4",
        ".KMOK0",
        ".4BH4",
    ])
    return g, bow


def core_lean(dx, dy, head_dx):
    """Nucleo com a cabeca (linhas 4-19 do v1) adiantada head_dx px: inclinacao."""
    g = core(dx, dy)
    src = v1_grid()
    for y in range(4, 20):
        for x in range(24, 48):
            if src[y][x] != ".":
                g[y + dy][x + dx] = "."
    for y in range(4, 20):
        for x in range(24, 48):
            if src[y][x] != ".":
                g[y + dy][x + dx + head_dx] = src[y][x]
    return g


def proposal_3():
    """Guarda de passo a frente: base longa (pe de tras recuado, pe da frente
    adiantado), cabeca e peso para o inimigo, braco do arco quase estendido com o
    arco alto e quase vertical; braco do disparo erguido diante do peito, cotovelo
    aberto (imagem 2)."""
    g = core_lean(1, 1, 1)
    patch(g, 26, 35, [            # quadril e barra do colete do lado proximo
        "_0HKKHB",
        "_0KMKH4",
        "_0BHB422",
        "__0ACA76",
        "__0AEA7",
        "__0ACAA",
    ])
    patch(g, 22, 41, [            # perna de tras longa, perna da frente adiantada
        "......0ACA772C66A600227660",
        "......0AEAAA667A600226660.",
        ".....0ACAA7AAAA60.0226420.",
        ".....0AACA7AA760.022226A0.",
        "....06AACA7662...0267620..",
        "....02AAEA7762...04BHHB4..",
        "...0A6AAA7620....4BKHHB0..",
        "...06AA6A7620...0BMKHB4...",
        "..0A6AA7620.....4KMMKH0...",
        "..02AC7A720......04440....",
        "..027A7620................",
        "..440224_0................",
        "...4HHHB0.................",
        "...4BHB0..................",
        "...4BBB0..................",
        "..0BHB40..................",
        "..4HHH4...................",
        ".0HHHK0...................",
        ".4HKMM0...................",
        ".4BHB4....................",
        "..044.....................",
    ])
    patch(g, 43, 33, QUIVER)
    v1copy(g, 44, 50, 21, 24, 1, 1)                  # ombro distante do v1
    patch(g, 45, 26, [                               # braco do arco quase estendido
        "M21399554",
        "K00139955",
        "B.0013LNQP",
        "....0CLNQTQ",
        ".....0ELNNL",
    ])
    bow = paint_bow(g, BOWS[3])
    patch(g, 53, 28, [                               # protetor
        "0KMK",
        ".4HB",
    ])
    patch(g, 55, 26, FIST)
    patch(g, 21, 25, [                               # braco do disparo erguido
        ".....59GG95",
        "....5GGG995",
        "...9GG99551",
        "..9G995511",
        "..59955110",
        ".0LPQQN0..",
        ".0NQTTQLKO",
        "..CLNNLEHO",
        "...0CC0.0B",
    ])
    patch(g, 30, 26, [                               # antebraco subindo ate o peito
        "......0HO4",
        ".....KORSO0",
        "....KORRORM4",
        "...KOOMKMOK0",
        "..ROMKH04BH4",
        "..OKH0......",
        "..H0........",
    ])
    return g, bow


BOWS = {
    1: dict(G=(58, 33.5), theta=20, sag=4.5, hs=15, e=4.5),
    2: dict(G=(57, 37.5), theta=19, sag=4.5, hs=14, e=3.5),
    3: dict(G=(58, 28), theta=15, sag=4.5, hs=14, e=4),
}

PROPOSALS = {1: proposal_1, 2: proposal_2, 3: proposal_3}


def pixels(g):
    return {(x, y): INK[g[y][x]] for y in range(64) for x in range(64) if g[y][x] != "."}


def build():
    out = {}
    for k, fn in PROPOSALS.items():
        g, bow = fn()
        out[k] = dict(grid=g, bow=bow, image=pixels(g))
    return out


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--write", action="store_true")
    args = ap.parse_args()
    res = build()
    print({k: len(v["image"]) for k, v in res.items()})
