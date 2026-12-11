"""Native pixel cutouts for the Tower Archer, derived from the approved Master v1."""
from pathlib import Path
import hashlib
import math
import sys

sys.dont_write_bytecode = True
CHARACTERS = Path(__file__).resolve().parents[3]
sys.path[:0] = [str(CHARACTERS / "fire-mage/source/animations-v1"),
                str(CHARACTERS / "tower-recruit/source/animations-v1")]
from poses import mesh, rigid, local, lerp
from master_pose import project, read_master

ROOT = CHARACTERS / "tower-archer"
MASTER = ROOT / "master/tower-archer-master-v1.png"
SHA = "777e5ac07557bbe5bd9ffeaea40164d441314b0923a36363c23e3607395ed871"
if hashlib.sha256(MASTER.read_bytes()).hexdigest() != SHA:
    raise ValueError("Wrong canonical master")
ORIGINAL = read_master(MASTER)
PALETTE = set(ORIGINAL.values())
def ink(rgb):
    value = tuple(bytes.fromhex(rgb)) + (255,)
    assert value in PALETTE
    return value

def line(image, a, b, color):
    dx, dy = b[0]-a[0], b[1]-a[1]
    steps = max(1, math.ceil(max(abs(dx), abs(dy))*2))
    for i in range(steps+1):
        image[round(a[0]+dx*i/steps),round(a[1]+dy*i/steps)] = color

def names(x,y):
    if x <= 22 and (y <= 26 or y >= 33):
        if y >= 33 and x <= 16 and y <= 35:
            return 'hand'
        return 'bow'
    if y <= 18:
        return 'head'
    if 19 <= y <= 24 and (26,27,28,29,31,33)[y-19] <= x <= (44,43,42,40,39,37)[y-19]:
        return 'head'
    if y <= 31 and x <= (30 if y <= 26 else 29):
        return 'hand' if x <= 18 else ('bracer' if x <= 25 else 'sleeve')
    if y == 32 and x <= 21:
        return 'hand'
    if y <= 35 and x >= (43 if y <= 24 else 46 if y <= 29 else 45 if y <= 32 else 43):
        return 'draw_upper' if y <= 27 else 'draw_lower'
    if 32 <= y <= 43 and x <= (31 if y <= 35 else 30 if y <= 38 else 29):
        return 'quiver'
    if 22 <= y <= 40 and (30 if y <= 27 else 32) <= x <= (35 if y <= 28 else 36):
        return 'braid'
    if y >= 39 and x >= 38:
        return 'far_leg'
    if y >= 41:
        return 'near_leg'
    return 'body'

PART = {}
for point,color in ORIGINAL.items():
    PART.setdefault(names(*point),{})[point] = color

# Paint only surfaces covered in the neutral pose: jacket behind the braid,
# seams at the hips, forearm under the bracer, and the grip behind the fingers.
body = PART['body']
for y in range(20,40):
    left = 29 if y < 27 else 32
    right = 44 if y < 34 else 43
    for x in range(left,right+1):
        if (x,y) in ORIGINAL and (x,y) not in body:
            sample = ORIGINAL.get((min(42,max(37,x+4)),y))
            body[x,y] = sample if sample else ink("693C2D")
for y in range(38,43):
    for x in range(31,44):
        if (x,y) in ORIGINAL:
            body[x,y] = ORIGINAL[x,y]
for part,p0,p1,col in [('sleeve',(29,25),(24,28),'48605B'),
                       ('bracer',(25,28),(17,31),'855039'),
                       ('draw_upper',(44,23),(50,27),'48605B'),
                       ('draw_lower',(50,27),(44,33),'A16540')]:
    surface={}
    line(surface,p0,p1,ink(col))
    for p,c in surface.items():
        PART[part].setdefault(p,c)
bow=PART['bow']
# Remove string and the stray quiver-adjacent pixels before rotating the stave.
for p in list(bow):
    x,y=p
    if 15 <= y <= 45 and x >= (20 if y <= 26 else 18 if y >= 36 else 17):
        del bow[p]
for y in range(27,39):
    x = 13 if y < 36 else 12
    for dx,c in ((-1,'4D2E2B'),(0,'774B38'),(1,'A16540')):
        bow[x+dx,y]=ink(c)

REST = dict(hip=(37,39,0), chest=(37,23,0), head=(35,19,0), 
            near_k=(29,49),near_a=(27,55),near_angle=0,
            far_k=(42,43),far_a=(42,48),far_angle=0,
            elbow=(25,28), grip=(14,32,0), free_elbow=(50,27),free_hand=(44,34),
            braid=0, string=0, turn=0)
def pose(**changes):
    return dict(REST,**changes)

def offset(p,x,y):
    return p[0]+x,p[1]+y

def chain_leg(out,part,anatomy,goals,foot_angle):
    hip,knee,ankle = anatomy
    dsthip,dstknee,dstankle = goals
    thigh={p:c for p,c in PART[part].items() if p[1] <= knee[1]+2}
    shin={p:c for p,c in PART[part].items() if knee[1]-2 <= p[1] <= ankle[1]+1}
    shoe={p:c for p,c in PART[part].items() if p[1] >= ankle[1]-1}
    project(out,thigh,hip,knee,dsthip,dstknee)
    project(out,shin,knee,ankle,dstknee,dstankle)
    rigid(out,shoe,ankle,dstankle,foot_angle)

def render(s):
    if s is None:
        return ORIGINAL.copy()
    out={}
    chest,hip,head=s['chest'],s['hip'],s['head']
    def chest_at(p):
        return local(p,(37,23),chest[:2],chest[2])
    def hip_at(p):
        return local(p,(37,39),hip[:2],hip[2])
    def spine(p):
        t=max(0,min(1,(p[1]-23)/16))
        return lerp(chest_at(p),hip_at(p),t)
    chain_leg(out,'far_leg',((41,39),(42,43),(42,48)),
              (hip_at((41,39)),s['far_k'],s['far_a']),s['far_angle'])
    chain_leg(out,'near_leg',((34,40),(29,49),(27,55)),
              (hip_at((34,40)),s['near_k'],s['near_a']),s['near_angle'])
    rigid(out,PART['quiver'],(30,36),hip_at((30,36)),hip[2]*.55)
    mesh(out,body,spine,ys=(17,23,31,38,44))
    root=chest_at((32,22))
    def braid_at(p):
        t=max(0,min(1,(p[1]-22)/18))
        v=spine(p)
        return (v[0]+s['braid']*t*t,v[1]+abs(s['braid'])*.12*t)
    mesh(out,PART['braid'],braid_at,ys=(20,24,29,34,41))
    # Project both links, preserving the rolled sleeves and the leather guard.
    shoulder=chest_at((30,24))
    elbow,grip=s['elbow'],s['grip']
    project(out,PART['sleeve'],(30,24),(25,28),shoulder,elbow)
    project(out,PART['bracer'],(25,28),(15,32),elbow,grip[:2])
    face=PART['head']
    if s['turn'] >= .68:
        face={(70-x,y):c for (x,y),c in face.items()}
    elif s['turn'] >= .28:
        # The muzzle turns through a foreshortened front view on the return.
        front={(x,y):c for (x,y),c in face.items() if y<14 or x<=40}
        for (x,y),c in face.items():
            if 15<=y<=19 and x>=37:
                front[x-4,y+1]=c
        front[32,16]=ink('17151E')
        front[38,16]=ink('17151E')
        front[35,19]=ink('32222A')
        face=front
    rigid(out,face,(35,19),head[:2],head[2])
    fs=chest_at((44,23))
    elbow2,hand2=s['free_elbow'],s['free_hand']
    project(out,PART['draw_upper'],(44,23),(50,27),fs,elbow2)
    project(out,PART['draw_lower'],(50,27),(44,34),elbow2,hand2)
    # A one-pixel connection between sleeve and forearm uses the teal cuff.
    for seam,c in [(elbow2,'94795D'),(hand2,'855039'),(elbow,'B88669')]:
        out.setdefault((round(seam[0]),round(seam[1])),ink(c))
    # Each end of the bowstring attaches to the corresponding transformed tip.
    def wood(p):
        return local(p,(14,32),grip[:2],grip[2])
    top,bot=wood((21,10)),wood((18,52))
    mid=wood((19+s['string'],31))
    line(out,top,mid,ink('C1A480'))
    line(out,mid,bot,ink('C1A480'))
    rigid(out,bow,(14,32),grip[:2],grip[2])
    # Fill one-pixel diagonal gaps in the stave caused by nearest rotation.
    centerline=[(21,10),(20,13),(17,17),(14,20),(12,24),(12,27),
                (14,31),(13,35),(12,39),(12,42),(14,46),(17,50),(18,53)]
    wire={}
    for a,b in zip(centerline,centerline[1:]):
        line(wire,wood(a),wood(b),ink('A16540'))
    for p,c in wire.items():
        out.setdefault(p,c)
    rigid(out,PART['hand'],(14,32),grip[:2],grip[2]*.25)
    return {p:c for p,c in out.items() if 0<=p[0]<64 and 0<=p[1]<64}
