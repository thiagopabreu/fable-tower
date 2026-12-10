"""Articulate the approved Fire Mage on the native pixel grid. Python 3, standard library."""
import argparse
import hashlib
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CHARACTERS = ROOT.parent
MASTER = ROOT / "master/fire-mage-master-v1.png"
SHA = "e9179657f56b35ff1acfb3d4d3c5e2c0eeb8253818fd515c371b6d04b973890b"
sys.dont_write_bytecode = True
# The Recruta's native PNG reader and writer preserve each opaque RGB exactly.
sys.path.insert(0, str(CHARACTERS / "tower-recruit/source/animations-v1"))
from master_pose import read_master, write_frame


def part(x, y):
    if x >= 45 and y < 19:
        return "fire"
    if y <= 17 and x >= 24 and x <= (36 if y >= 14 else 40):
        return "head"
    if 18 <= y <= 22 and (27, 28, 29, 30, 32)[y-18] <= x <= (36, 35, 35, 34, 33)[y-18]:
        return "head"
    if y <= 22 and x <= (22 if y < 21 else 21 if y == 21 else 20):
        return "staff"
    if 23 <= y <= 28 and x <= (18 if y < 27 else 17):
        return "staff"
    if 39 <= y <= 59 and x <= (18 if y < 41 else 19 if y < 54 else 20 if y < 58 else 21):
        return "staff"
    if 28 <= y <= 41 and x <= (18 if y == 28 else 21 if y <= 38 else 20):
        return "grip"
    if 19 <= y <= 32 and x >= (45 if y <= 20 else 43 if y == 21 else 41 if y < 24 else 40):
        return "casting"
    if y >= 54 and x >= 23:
        return "near_boot"
    if 48 <= y <= 53 and x >= (37 if y == 48 else 35):
        return "far_boot"
    return "cloth"


def segments(master):
    layers = {name:{} for name in ("fire","head","staff","grip","casting","near_boot","far_boot","cloth")}
    for (x,y), color in master.items():
        layers[part(x,y)][x,y] = color
    # Hidden pixels of the wooden shaft, revealed when the staff tilts through the hand.
    for y in range(28,41):
        for x in (17,18):
            layers["staff"][x,y] = master[18,44] if x == 18 else master[17,41]
    # Overlapping seams inside shoulder, hood and skirt. Source samples are taken
    # from the adjoining fabric. The visible perimeter remains source artwork.
    cloth = layers["cloth"]
    for y in range(18,24):
        for x in range(27,35):
            if (x,y) not in cloth:
                cloth[x,y] = master.get((x,23), master[28,23])
    for y in range(22,30):
        for x in range(38,43):
            if (x,y) not in cloth:
                cloth[x,y] = master.get((38,y),master[37,26])
    for y in range(28,40):
        for x in range(19,23):
            cloth.setdefault((x,y),master[22,y])
    return layers


def rotated(v, degrees):
    a = math.radians(degrees)
    return (v[0]*math.cos(a)-v[1]*math.sin(a), v[0]*math.sin(a)+v[1]*math.cos(a))


def lerp(a,b,t):
    return a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t


def local(p, origin, to, angle, sx=1, sy=1):
    x,y = rotated(((p[0]-origin[0])*sx, (p[1]-origin[1])*sy),angle)
    return x+to[0], y+to[1]


def triangle(dst, layer, src, out):
    """Inverse nearest sampling on one triangle of the fabric or limb mesh."""
    (ax,ay),(bx,by),(cx,cy) = out
    det = (by-cy)*(ax-cx)+(cx-bx)*(ay-cy)
    if abs(det)<0.001:
        return
    xs,ys = zip(*out)
    for y in range(max(0,math.ceil(min(ys)-.0001)),min(63,math.floor(max(ys)+.0001))+1):
        for x in range(max(0,math.ceil(min(xs)-.0001)),min(63,math.floor(max(xs)+.0001))+1):
            u = ((by-cy)*(x-cx)+(cx-bx)*(y-cy))/det
            v = ((cy-ay)*(x-cx)+(ax-cx)*(y-cy))/det
            w = 1-u-v
            if min(u,v,w)<-.00001:
                continue
            sx = math.floor(.5+u*src[0][0]+v*src[1][0]+w*src[2][0])
            sy = math.floor(.5+u*src[0][1]+v*src[1][1]+w*src[2][1])
            if (sx,sy) in layer:
                dst[x,y] = layer[sx,sy]


def mesh(dst,layer,transform,xs=None,ys=None):
    xpix,ypix = zip(*layer)
    xs = xs or (min(xpix)-1, max(xpix)+1)
    ys = ys or (min(ypix)-1, max(ypix)+1)
    for top,bottom in zip(ys,ys[1:]):
        for left,right in zip(xs,xs[1:]):
            a,b,c,d=(left,top),(right,top),(right,bottom),(left,bottom)
            origin=(a,b,c,d)
            dest=tuple(transform(p) for p in origin)
            for i,j,k in ((0,1,2),(0,2,3)):
                triangle(dst,layer,(origin[i],origin[j],origin[k]),(dest[i],dest[j],dest[k]))


def rigid(dst,layer,origin,to,angle=0,sx=1,sy=1):
    mesh(dst,layer,lambda p:local(p,origin,to,angle,sx,sy))


# Each control records a position on the projected board, and the rotation of
# its horizontal cross-section. Independent hem controls uncover alternate boots.
def pose(chest=(31,23,0),hip=(31,39,0),near=(26,52,0),far=(37,48,0),
         head=(31,18,0),grip=(17,31,0),elbow=(42,28),wrist=(45,22,0),
         boot_n=(26,54,0),boot_f=(37,49,0),fire="rest",mantle_settle=0):
    return locals()


def cloth_point(p,s):
    x,y=p
    n,f=s["near"],s["far"]
    # Interior folds cross the two legs, which occupy different board depths.
    weight=max(0,min(1,(x-27)/9))
    hem_y=52-4*weight
    def section(src,dst):
        return local(p,src,dst[:2],dst[2])
    chest=section((31,23),s["chest"])
    pelvis=section((31,39),s["hip"])
    hem=lerp(section((26,52),n),section((37,48),f),weight)
    if y<=23:
        point=chest
    elif y<39:
        point=lerp(chest,pelvis,(y-23)/16)
    else:
        point=lerp(pelvis,hem,max(0,min(1,(y-39)/(hem_y-39))))
    # The low edge of the mantle folds back onto the near hip at rest on the floor.
    return point[0], point[1]-s["mantle_settle"]*max(0,point[1]-58)


def rigid_arm(dst,layers,s):
    # The near elbow is hidden by a loose cuff. The forearm rotates about the
    # wrist and has a second control at the palm so the opening remains visible.
    layer=layers["casting"]
    elbow=s["elbow"]
    hand=s["wrist"]
    shoulder=cloth_point((39,24),s)
    def arm_point(p):
        elbow_rest=(42,28)
        if p[0]>=44:
            t=min(1,(p[0]-43)/2)
        else:
            t=max(0,min(.9,(28-p[1])/6))
        handpoint=local(p,(45,22),hand[:2],hand[2])
        forepoint=local(p,elbow_rest,elbow,hand[2]*.45)
        result=lerp(forepoint,handpoint,t)
        upper=max(0,min(1,(42-p[0])/3))*max(0,min(1,(29-p[1])/5))
        shoulderpoint=local(p,(39,24),shoulder,s["chest"][2])
        return lerp(result,shoulderpoint,upper)
    mesh(dst,layer,arm_point,(38,40,42,44,46,53),(18,21,23,25,28,31,34))


FLAMES = {
    # Pixel patterns for the changing tip, core and silhouette. The outer
    # contour borrows colours used in the approved palm flame.
    "breathe": ("...r.","..ra.","..rao",".raao","raoy.",".oyy.","..y.."),
    "left": ("r....","ar...","arr..",".aor.",".ooyr","..yy.","...y."),
    "short": (".r..",".ar.","raor",".oyy","..y."),
    "ember": (".r.","aor",".y."),
    "draw": ("...r.","..ar.","raao.","aoyo.",".yy.."),
    "release": ("......r","...rra.",".raaoo.","aooyy..",".yy...."),
    "spark": (".r","oy"),
}
FLAME_COLORS = {k:tuple(bytes.fromhex(c))+(255,) for k,c in
                zip("raoy",("cc4129","fa6724","ff9c29","fff2a1"))}


def flame(dst,layers,s):
    kind=s["fire"]
    if kind=="off":
        return
    hx,hy=local((48,18),(45,22),s["wrist"][:2],s["wrist"][2])
    if kind=="rest":
        rigid(dst,layers["fire"],(48,18),(hx,hy))
        return
    pattern=FLAMES[kind]
    if kind=="release":
        hx+=3
        hy-=1
    if kind=="spark":
        hx+=6
        hy-=3
    for row,line in enumerate(pattern):
        for col,k in enumerate(line):
            if k!=".":
                pos=(round(hx)+col-2,round(hy)+row-len(pattern)+1)
                if not all(0<=v<64 for v in pos):
                    raise ValueError(("cropped flame",pos))
                dst[pos]=FLAME_COLORS[k]


def render(master,layers,s):
    if s is None:
        return master.copy()
    im={}
    for name,src,param in (("far_boot",(37,49),"boot_f"),("near_boot",(26,54),"boot_n")):
        to=s[param]
        rigid(im,layers[name],src,to[:2],to[2])
    mesh(im,layers["cloth"],lambda p:cloth_point(p,s),
         (13,19,23,27,31,35,39,44),(14,19,23,27,32,36,39,43,48,52,56))
    head=s["head"]
    rigid(im,layers["head"],(31,18),head[:2],head[2])
    grip=s["grip"]
    rigid(im,layers["staff"],(17,31),grip[:2],grip[2])
    # Cuff blends the upper arm and wrist, then closes over the staff.
    upper=cloth_point((21,29),s)
    def cuff_point(p):
        o=local(p,(17,31),grip[:2],grip[2]*.5)
        t=min(.80,max(0,(p[0]-18)/4))*min(1,max(0,(40-p[1])/7))
        return lerp(o,local(p,(21,29),upper,s["chest"][2]),t)
    mesh(im,layers["grip"],cuff_point,(13,17,19,22),(27,31,35,42))
    rigid_arm(im,layers,s)
    flame(im,layers,s)
    return im


# Contact and settle positions are drawn before intermediate positions. A tilt
# is measured on screen, with positive values rotating clockwise.
IDLE = [
    None,
    pose(chest=(31,22,0),fire="breathe"),
    pose(chest=(31,22,0),head=(31,17,0),elbow=(42,27),wrist=(45,21,0),fire="left"),
    pose(elbow=(42,28),wrist=(45,22,-3),fire="short")
]
RUN = [
    pose(chest=(32,22,3),hip=(31,38,3),near=(31,52,-8),far=(34,46,7),
         head=(32,17,2),grip=(18,30,-4),elbow=(42,27),wrist=(44,22,-8),
         boot_n=(32,54,-11),boot_f=(34,47,18),fire="short"),
    pose(chest=(32,24,4),hip=(32,40,3),near=(29,52,0),far=(34,47,8),
         head=(32,19,2),grip=(19,31,-3),elbow=(42,29),wrist=(44,24,-8),
         boot_n=(29,54,0),boot_f=(33,47,29),fire="short"),
    pose(chest=(31,22,-2),hip=(30,38,-2),near=(25,50,5),far=(39,48,-4),
         head=(31,17,0),grip=(18,29,2),elbow=(42,28),wrist=(45,22,2),
         boot_n=(24,51,18),boot_f=(39,49,-9),fire="left"),
    pose(chest=(30,22,-4),hip=(30,38,-3),near=(23,49,9),far=(41,50,-4),
         head=(30,17,-2),grip=(16,29,5),elbow=(41,28),wrist=(44,22,4),
         boot_n=(23,50,30),boot_f=(41,51,-10),fire="short"),
    pose(chest=(30,24,-3),hip=(30,40,-2),near=(24,50,5),far=(40,50,0),
         head=(30,19,-2),grip=(17,31,3),elbow=(41,30),wrist=(44,24,2),
         boot_n=(23,50,20),boot_f=(39,51,0),fire="short"),
    pose(chest=(31,22,1),hip=(31,38,0),near=(29,51,-3),far=(37,48,4),
         head=(31,17,1),grip=(18,30,0),elbow=(42,27),wrist=(44,22,-5),
         boot_n=(30,53,-6),boot_f=(37,49,9),fire="left")
]
ATTACK = [
    pose(chest=(30,24,-4),hip=(31,40,-2),head=(30,19,-3),grip=(17,31,3),
         elbow=(41,28),wrist=(42,23,-30),fire="short"),
    pose(chest=(29,24,-6),hip=(30,40,-3),head=(29,18,-5),grip=(17,31,6),
         elbow=(39,28),wrist=(38,21,-62),fire="draw"),
    pose(chest=(34,24,9),hip=(32,39,3),head=(35,19,7),grip=(18,31,1),
         elbow=(46,26),wrist=(52,22,10),fire="release"),
    pose(chest=(33,24,6),hip=(32,39,2),head=(34,19,5),grip=(18,32,-3),
         elbow=(45,27),wrist=(50,23,12),fire="spark"),
    pose(chest=(32,24,3),hip=(31,39,1),head=(32,19,2),grip=(17,31,-2),
         elbow=(43,29),wrist=(47,24,3),fire="ember"),
    None
]
HIT = [
    pose(chest=(28,22,-9),hip=(30,39,-3),head=(27,16,-12),grip=(16,30,8),
         elbow=(40,27),wrist=(40,21,-41),fire="ember"),
    pose(chest=(28,26,-8),hip=(30,41,-4),head=(27,21,-9),grip=(16,32,10),
         elbow=(39,30),wrist=(40,24,-31),fire="short"),
    pose(chest=(30,24,-3),hip=(31,40,-1),head=(30,19,-3),grip=(17,31,4),
         elbow=(41,29),wrist=(43,23,-12),fire="left"),
    None
]
DEATH=[
    pose(chest=(31,25,3),hip=(31,40,0),head=(31,21,9),grip=(17,32,4),
         elbow=(42,30),wrist=(44,28,21),fire="ember"),
    pose(chest=(29,30,-7),hip=(31,44,3),near=(25,53,-12),far=(38,50,1),
         head=(28,26,3),grip=(17,34,-8),elbow=(40,35),wrist=(42,35,26),
         boot_n=(25,55,-12),boot_f=(38,50,12),fire="off"),
    pose(chest=(25,35,-27),hip=(31,46,-14),near=(27,54,-36),far=(39,51,-17),
         head=(22,31,-25),grip=(15,36,-22),elbow=(35,37),wrist=(39,40,37),
         boot_n=(27,55,-37),boot_f=(40,51,-29),fire="off"),
    pose(chest=(21,42,-53),hip=(32,49,-42),near=(32,54,-63),far=(42,52,-49),
         head=(17,39,-48),grip=(17,41,-40),elbow=(30,41),wrist=(35,45,52),
         boot_n=(34,55,-64),boot_f=(43,52,-54),fire="off"),
    pose(chest=(19,49,-72),hip=(33,52,-59),near=(39,55,-82),far=(46,52,-63),
         head=(13,46,-52),grip=(22,51,-66),elbow=(25,45),wrist=(30,48,57),
         boot_n=(40,55,-81),boot_f=(47,52,-63),fire="off"),
    pose(chest=(19,51,-76),hip=(34,53,-67),near=(41,56,-84),far=(48,52,-73),
         head=(13,48,-57),grip=(23,56,-93),elbow=(25,47),wrist=(30,50,63),
         boot_n=(43,56,-87),boot_f=(49,52,-74),fire="off",mantle_settle=.35)
]

CLIPS = {
    "idle": (IDLE,[320,160,200,320],[]),
    "run": (RUN,[120,150,110]*2,[("foot_contact_near",0),("foot_contact_far",3)]),
    "basic-attack": (ATTACK,[90,110,60,70,100,90],[("visual_flame_release",2)]),
    "hit": (HIT,[55,70,95,60],[("hit_reaction",0)]),
    "death": (DEATH,[60,100,120,140,100,200],[("defeat",0),("final_pose",5)])
}


def build(output,keys):
    if hashlib.sha256(MASTER.read_bytes()).hexdigest()!=SHA:
        raise ValueError("Unexpected master hash")
    master=read_master(MASTER)
    layers=segments(master)
    for slug,(sequence,timings,cues) in CLIPS.items():
        dest=output/slug
        (dest/"frames").mkdir(parents=True,exist_ok=True)
        for index,state in enumerate(sequence):
            if keys and index not in {"idle":(0,2),"run":(0,3),"basic-attack":(1,2),"hit":(0,1),"death":(2,5)}[slug]:
                continue
            target=dest/"frames"/f"{index:02}.png"
            pixels=render(master,layers,state)
            if not set(pixels.values()) <= set(master.values()):
                raise ValueError(("Foreign colour",slug,index))
            if state is None:
                target.write_bytes(MASTER.read_bytes())
            else:
                write_frame(target,pixels)
        if keys:
            continue
        loop=slug in ("idle","run")
        manifest=dict(name=slug.replace("-","_"),master_sha256=SHA,frame_size=[64,64],
            pivot=[32,60],loop=loop,hold_final_pose=(slug=="death"),preview_loop=loop,
            frame_files=[f"frames/{i:02}.png" for i in range(len(sequence))],
            durations_ms=timings,duration_ms=sum(timings),
            sheet=dict(file="sheet.png",columns=len(sequence),rows=1,margin=0,spacing=0,order="row_major"),
            events=[dict(name=name,frame_index=i,time_ms=sum(timings[:i])) for name,i in cues],
            texture_filter="nearest",mipmaps=False)
        (dest/"animation.json").write_text(json.dumps(manifest,indent=2)+"\n",encoding="utf-8")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output",type=Path)
    parser.add_argument("--keys",action="store_true")
    args=parser.parse_args()
    build(args.output,args.keys)
