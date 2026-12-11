"""Choreography in native pixel coordinates. All durations are milliseconds."""
from rig import REST, pose

def blend(target, weight):
    result={}
    for k,v in target.items():
        start=REST[k]
        if isinstance(v,tuple):
            result[k]=tuple(a+(b-a)*weight for a,b in zip(start,v))
        else:
            result[k]=start+(v-start)*weight
    return result

idle=[None,pose(chest=(37,22,0),head=(35,18,0),free_elbow=(50,26),braid=-.6),
      pose(chest=(37,22,0),head=(35,18,-2),elbow=(25,27),free_elbow=(50,26),braid=1),
      pose(head=(35,19,0),braid=1)]
run=[
    pose(hip=(37,40,-3),chest=(37,24,4),head=(35,20,2),near_k=(31,49),near_a=(29,55),far_k=(42,44),far_a=(39,48),far_angle=12,elbow=(26,30),grip=(16,35,-7),free_elbow=(49,27),free_hand=(43,32),braid=-1),
    pose(hip=(38,39,0),chest=(39,23,6),head=(37,19,1),near_k=(29,48),near_a=(27,55),far_k=(43,43),far_a=(40,45),far_angle=19,elbow=(28,28),grip=(18,33,-9),free_elbow=(50,27),free_hand=(46,34),braid=-2),
    pose(hip=(37,38,1),chest=(38,22,4),head=(36,18,0),near_k=(29,46),near_a=(25,52),near_angle=10,far_k=(43,42),far_a=(44,48),far_angle=-6,elbow=(26,27),grip=(17,31,-7),free_elbow=(51,26),free_hand=(47,32),braid=-1),
    pose(hip=(36,40,3),chest=(37,24,-3),head=(35,20,1),near_k=(28,48),near_a=(24,50),near_angle=18,far_k=(45,45),far_a=(45,49),far_angle=-6,elbow=(26,30),grip=(16,34,-5),free_elbow=(51,28),free_hand=(44,36),braid=1),
    pose(hip=(36,39,0),chest=(36,23,-4),head=(34,19,-1),near_k=(31,46),near_a=(28,50),near_angle=12,far_k=(42,44),far_a=(42,48),elbow=(26,28),grip=(16,32,-9),free_elbow=(50,27),free_hand=(44,35),braid=2),
    pose(hip=(37,38,-2),chest=(37,22,0),head=(35,18,0),near_k=(33,47),near_a=(31,53),near_angle=-4,far_k=(42,43),far_a=(40,47),far_angle=9,elbow=(25,27),grip=(16,31,-8),free_elbow=(50,25),free_hand=(43,33),braid=1)]

# The bow hand projects toward the near edge of the board. Shoulder / wrist
# separation and three distinct weapon angles give each release a silhouette.
low=pose(hip=(37,40,-2),chest=(35,25,-9),head=(33,22,-10),elbow=(23,29),grip=(12,32,-21),
         free_elbow=(49,29),free_hand=(41,26),braid=1,string=-1,turn=1)
high=pose(hip=(37,39,-2),chest=(37,23,-7),head=(35,19,1),elbow=(25,23),grip=(17,26,-6),
          free_elbow=(54,23),free_hand=(42,17),braid=1,string=-1,turn=1)
precise=pose(hip=(37,39,-1),chest=(37,23,3),head=(36,20,-7),elbow=(24,27),grip=(12,28,32),
             free_elbow=(50,22),free_hand=(39,19),braid=-1,string=-1,turn=1)
def adjust(base,**changes):
    return dict(base,**changes)
basic=[low,adjust(low,grip=(12,32,-15),free_elbow=(50,28),free_hand=(45,26),string=0,braid=2),
       adjust(blend(low,.78),grip=(13,30,-8),free_elbow=(52,24),free_hand=(46,24),braid=2),
       adjust(blend(low,.43),braid=-1),None]
hunter=[high,adjust(high,grip=(17,26,-4),free_elbow=(55,22),free_hand=(46,18),string=.5),
        adjust(high,head=(35,19,-5),free_hand=(48,20),braid=2,string=0),
        adjust(blend(high,.82),grip=(16,27,-6),free_hand=(47,23),braid=1),
        adjust(blend(high,.4),braid=-1),None]
quick=[precise,adjust(precise,grip=(13,28,25),free_hand=(46,19),free_elbow=(53,19),braid=-2,string=0),
       adjust(blend(precise,.48),grip=(16,29,14),braid=2),None]
recoil=pose(chest=(40,26,13),hip=(38,41,4),head=(41,22,14),near_k=(32,50),far_k=(44,45),
            elbow=(28,30),grip=(17,34,12),free_hand=(43,29),free_elbow=(52,29),braid=-3)
hit=[adjust(blend(recoil,.76),braid=-1),recoil,adjust(blend(recoil,.47),braid=2),None]
knee=pose(hip=(36,47,4),chest=(33,32,-12),head=(30,28,-11),
          near_k=(26,55),near_a=(29,55),near_angle=-64,far_k=(45,52),far_a=(44,50),far_angle=-24,
          elbow=(22,36),grip=(16,39,-28),free_elbow=(44,36),free_hand=(38,43),braid=-2)
ground=pose(hip=(38,50,-3),chest=(33,37,-17),head=(29,34,-25),
            near_k=(28,56),near_a=(33,57),near_angle=-74,far_k=(45,49),far_a=(45,54),far_angle=7,
            elbow=(23,43),grip=(25,53,-82),free_elbow=(44,43),free_hand=(43,49),braid=-2)
death=[blend(knee,.18),blend(knee,.54),knee,
       pose(hip=(38,49,-2),chest=(33,35,-15),head=(29,31,-19),near_k=(27,56),near_a=(32,55),near_angle=-68,
            far_k=(45,49),far_a=(45,53),far_angle=5,elbow=(22,40),grip=(21,47,-52),
            free_elbow=(43,40),free_hand=(40,47),braid=-3),
       adjust(ground,head=(29,33,-21),grip=(25,52,-80),braid=-4),ground]

CLIPS={
    'idle':(idle,[320,180,180,320],[]),
    'run':(run,[100,130,90,100,130,90],[('near_foot',0),('far_foot',3)]),
    'basic_attack':(basic,[80,120,50,100,130],[('visual_release',0),('contact_if_validated',2)]),
    'special_attack':(hunter,[90,110,100,60,90,110],[('release_target_lock',0),('resolve_or_dissipate',3)]),
    'precise_attack':(quick,[55,65,90,110],[('visual_release',0)]),
    'hit':(hit,[50,70,90,50],[('confirmed_damage',0)]),
    'death':(death,[60,90,110,130,100,190],[('defeated',0),('knee_contact',2),('hold_pose',5)])}
