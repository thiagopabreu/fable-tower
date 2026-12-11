"""Three static combat guards, native pixel grid, for the Director's Gate 2 review.

The only character art input is the official v1. The v1 rig supplies its indexed
material cutouts. All projected joints and occlusion choices below are new.
Use --write to export the three studies and the board to the fixed v2 folder.
"""
import argparse
import hashlib
import struct
import sys
import zlib
from dataclasses import dataclass
from pathlib import Path

sys.dont_write_bytecode = True
ARCHER = Path(__file__).resolve().parents[2]
ROOT = ARCHER.parents[2]
OUT = ARCHER / "master" / "combat-ready-v2"
MASTER = ARCHER / "master/tower-archer-master-v1.png"
MASTER_SHA256 = "777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871"


def verify_master():
    if hashlib.sha256(MASTER.read_bytes()).hexdigest() != MASTER_SHA256:
        raise ValueError("Master v1 differs from the approved identity reference")


verify_master()
sys.path[:0] = [str(ARCHER / "source/animations-v1"),
                str(ROOT / "art-dev/vfx/fireball/source/vfx-v1")]
from rig import PART, PALETTE, chain_leg, ink, line, local, lerp, mesh, project, rigid
from fireball_vfx import Canvas, blit, crop, load_rgba, _chunk


@dataclass(frozen=True)
class Guard:
    name: str
    chest: tuple
    hip: tuple
    face: tuple
    near_leg: tuple
    far_leg: tuple
    bow_elbow: tuple
    grip: tuple
    free_elbow: tuple
    hand: tuple
    bow_angle: int


GUARDS = (
    Guard("ESCALONADA", (30,24,-5), (31,40,2), (29,20,-4),
          ((23,48),(23,54),-9), ((40,44),(44,47),-9),
          (40,31),(47,32), (20,31),(31,34), 45),
    Guard("ANCORADA", (31,22,4), (34,39,-4), (30,18,-2),
          ((28,47),(29,54),-3), ((41,44),(38,48),5),
          (38,32),(42,35), (21,28),(29,29), 62),
    Guard("PASSO A FRENTE", (36,26,12), (29,41,0), (35,21,-6),
          ((23,48),(19,54),-12), ((43,44),(44,49),0),
          (46,33),(52,30), (25,32),(32,37), 32),
)
NAMES = tuple(f"proposal-{k}.png" for k in (1,2,3)) + ("combat-ready-study-v2-board.png",)


def path_for(name):
    target = OUT / name
    expected = ROOT / "art-dev/characters/tower-archer/master/combat-ready-v2"
    if name not in NAMES or target.resolve().parent != expected or target.is_symlink():
        raise ValueError(f"Unsafe output path: {target}")
    return target


def flipped(layer, axis):
    return {(2*axis-x, y):color for (x,y),color in layer.items()}


def joints(guard):
    def chest(p):
        return local(p, (37,23), guard.chest[:2], guard.chest[2])
    def hips(p):
        return local(p, (37,39), guard.hip[:2], guard.hip[2])
    def spine(p):
        return lerp(chest(p), hips(p), max(0,min(1,(p[1]-23)/16)))
    return chest, hips, spine


def bow(out, guard):
    # Side reversal concerns the object only. Its two nocks and the straight
    # undrawn chord follow the same transform as the native ash stave.
    def transform(p):
        return local(p,(14,32),guard.grip,guard.bow_angle,-1,1)
    line(out, transform((21,10)), transform((18,52)), ink("C1A480"))
    centerline = ((21,10),(20,13),(17,17),(14,20),(12,24),(12,27),(14,31),
                  (13,35),(12,39),(12,42),(14,46),(17,50),(18,53))
    for a,b in zip(centerline,centerline[1:]):
        line(out,transform(a),transform(b),ink("A16540"))
    mesh(out,PART["bow"],transform)


def joint_fill(out, center, rows):
    colors={"h":"693C2D","m":"A16540","o":"BE7A47","r":"DDA057","s":"F0B86C",
            "d":"4D2E2B","b":"855039","x":"32222A"}
    px,py=center
    for y,row in enumerate(rows):
        for x,c in enumerate(row):
            if c != ".":
                out[px+x-2,py+y-2]=ink(colors[c])


def quiver(out, center):
    # Native leather tube with individually readable arrow fletchings above
    # the mouth. Its overlap changes with the torso and bow arm.
    colors={"x":"32222A","d":"4D2E2B","b":"855039","m":"A16540","h":"693C2D",
            "l":"94795D","e":"DCAB84","t":"F4D8AB","p":"B88669"}
    rows=("....l.e.","...etlpl","...ptlp.","...lpp..","..xbbmd.","..dmmhx.",
          "..bbhdx.",".xbhdx..",".dbhdx..",".dhhx...","..xx....")
    cx,cy=center
    for y,row in enumerate(rows):
        for x,c in enumerate(row):
            if c!=".":
                out[cx+x-3,cy+y-4]=ink(colors[c])


def plant_boot(out,ankle):
    # A low toe cap, with a two-plane instep and an uninterrupted sole.
    x,y=ankle
    colors={"x":"32222A","d":"4D2E2B","b":"855039","m":"A16540","h":"693C2D"}
    rows=("..hhd...",".xbbhd..","dhbmbhd.","dhbhhhhd",".xddddd.")
    for j,row in enumerate(rows):
        for i,col in enumerate(row):
            if col!=".":
                out[x+i-2,y+j]=ink(colors[col])


def draw(guard):
    out = {}
    chest, hips, spine = joints(guard)
    far_k,far_a,far_angle = guard.far_leg
    near_k,near_a,near_angle = guard.near_leg
    chain_leg(out,"far_leg",((41,39),(42,43),(42,48)),
              (hips((41,39)),far_k,far_a),far_angle)
    plant_boot(out,far_a)
    chain_leg(out,"near_leg",((34,40),(29,49),(27,55)),
              (hips((34,40)),near_k,near_a),near_angle)
    q = tuple(round(v) for v in hips((48,40)))
    mesh(out,PART["body"],spine,ys=(16,23,32,39,46))
    mesh(out,PART["braid"],spine,ys=(19,24,32,42))
    rigid(out,PART["head"],(35,19),guard.face[:2],guard.face[2])
    quiver(out,q)

    # Project the cuff and separate bracer on the bow side. Move the hand to
    # the new elbow instead of mirroring the entire character or its lighting.
    bs = chest((43,24))
    project(out,flipped(PART["sleeve"],30),(30,24),(35,28),bs,guard.bow_elbow)
    project(out,flipped(PART["bracer"],25),(25,28),(35,32),guard.bow_elbow,guard.grip)
    # The other arm is nearer the camera. Its bright cuff and four visible
    # fingers allow the eye to find it against the dark vest.
    fs = chest((30,25))
    project(out,flipped(PART["draw_upper"],44),(44,23),(38,27),fs,guard.free_elbow)
    project(out,flipped(PART["draw_lower"],50),(50,27),(56,34),guard.free_elbow,guard.hand)
    joint_fill(out,guard.hand,("..oh.","msroh",".omob","..hhd"))
    bow(out,guard)
    joint_fill(out,guard.grip,(".hhd.", "bsrom","hrooh",".mohd","..dh."))
    assert set(out.values()) <= PALETTE
    assert all(0 < x < 63 and 0 < y < 63 for (x,y) in out), "Clipped pose"
    return out


def sprite(cv, native, x, y, scale=1):
    for (a,b),rgba in native.items():
        cv.rect(x+a*scale,y+b*scale,scale,scale,rgba[:3])


def arena(img, tile):
    cv=Canvas(320,108)
    cx,cy=157,78
    for _,x,y in sorted((i+j,cx+(i-j)*72,cy+(i+j)*34)
                         for i in range(-3,4) for j in range(-3,4)):
        blit(cv,144,84,tile,x-72,y-34,scale=1)
    sprite(cv,img,cx-35,cy-56)
    return cv


def board(images):
    cv=Canvas(1024,602,fill=(22,27,35))
    fg=(238,224,199)
    muted=(164,188,183)
    cv.text(16,15,"ARQUEIRO DA TORRE",fg,3)
    cv.text(16,42,"ESTUDO DE POSTURA   /   COMBAT READY IDLE",muted,1)
    tile=crop(load_rgba(ROOT/"art/prototype/floor-tiles.png"),0,0,144,84)[2]
    for i,(guard,img) in enumerate(zip(GUARDS,images)):
        x=16+336*i
        cv.text(x,66,f"{i+1}  {guard.name}",fg,2)
        cv.rect(x,87,320,320,(56,65,78))
        sprite(cv,img,x,87,5)
        cv.text(x+8,95,"5X",muted)
        cv.rect(x,409,320,72,(38,46,56))
        sprite(cv,img,x+238,413)
        cv.text(x+9,426,"TAMANHO NATIVO  1X",muted)
        cv.text(x+9,442,"PISO DA ARENA ABAIXO",muted)
        cv.paste(arena(img,tile),x,484)
    return cv


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--write",action="store_true")
    args=parser.parse_args()
    if args.write:
        destinations=[path_for(n) for n in NAMES]
        if any(p.exists() for p in destinations):
            raise FileExistsError("A study output already exists. These PNGs are preserved.")
    images=[draw(g) for g in GUARDS]
    if args.write:
        payloads=[]
        for img in images:
            rows=(b"".join(bytes(img.get((x,y),(0,0,0,0))) for x in range(64)) for y in range(64))
            payloads.append(encode_png(64,64,rows))
        cv=board(images)
        rows=(b"".join(bytes((*map(int,p),255)) for p in cv.px[y*cv.w:(y+1)*cv.w]) for y in range(cv.h))
        payloads.append(encode_png(cv.w,cv.h,rows))
        verify_master()
        OUT.mkdir(exist_ok=True)
        created=[]
        try:
            for path,data in zip(destinations,payloads):
                with path.open("xb") as handle:
                    created.append(path)
                    handle.write(data)
        except OSError:
            for path in created:
                path.unlink()
            raise
    print([(g.name,len(img),len(set(img.values()))) for g,img in zip(GUARDS,images)])


def encode_png(width,height,rows):
    header=struct.pack(">2I5B",width,height,8,6,0,0,0)
    scanlines=b"".join(b"\0"+row for row in rows)
    return (b"\x89PNG\r\n\x1a\n"+_chunk(b"IHDR",header)
            +_chunk(b"IDAT",zlib.compress(scanlines,9))+_chunk(b"IEND",b""))


if __name__ == "__main__":
    main()
