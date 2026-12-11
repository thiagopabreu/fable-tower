"""Export the v1 key poses or individual frames, sheets, manifests and GIFs."""
from pathlib import Path
import sys
import json
import argparse
import struct
from itertools import accumulate
sys.dont_write_bytecode=True
from rig import ROOT, CHARACTERS, SHA, PALETTE, ORIGINAL, render
from clips import CLIPS
from master_pose import write_frame
sys.path.insert(0,str(CHARACTERS.parent / 'vfx/fireball/source/vfx-v1'))
from fireball_vfx import write_png,write_gif
OUT=ROOT / 'animations/v1'
BACKGROUND=(68,80,90,255)
CLEAR=(0,0,0,0)
KEYS={'idle':2,'run':3,'basic_attack':0,'special_attack':0,'precise_attack':0,'hit':1,'death':5}

def enlarged(images,scale,background):
    return [images[x//(scale*64)].get(((x//scale)%64,y//scale),background)
            for y in range(64*scale) for x in range(64*scale*len(images))]

def rgba_sheet(path,images,scale=1,background=CLEAR):
    write_png(path,64*len(images)*scale,64*scale,enlarged(images,scale,background))

def key_sheet():
    views=[ORIGINAL]+[render(CLIPS[k][0][i]) for k,i in KEYS.items()]
    rgba_sheet(OUT/'key-poses.png',views,2,BACKGROUND)

def build():
    palette=[BACKGROUND[:3]]+[p[:3] for p in sorted(PALETTE)]
    ids={p:i for i,p in enumerate(palette)}
    for slug,(sequence,ms,cues) in CLIPS.items():
        dest=OUT/slug
        (dest/'frames').mkdir(parents=True,exist_ok=True)
        frames=[render(s) for s in sequence]
        files=[]
        for i,im in enumerate(frames):
            assert im and set(im.values())<=PALETTE
            files.append(f'frames/{i:02d}.png')
            write_frame(dest/files[-1],im)
        rgba_sheet(dest/'sheet.png',frames)
        ends=[0]+[int(t/10+.5) for t in accumulate(ms)]
        centiseconds=[b-a for a,b in zip(ends,ends[1:])]
        gif_frames=[(dt,bytes(ids[p[:3]] for p in enlarged([im],3,BACKGROUND))) for dt,im in zip(centiseconds,frames)]
        write_gif(dest/'preview.gif',192,192,palette,gif_frames)
        if slug not in ('idle','run'):
            # GIFs for one-shot actions finish on the same pose as the body clip.
            f=dest/'preview.gif'
            f.write_bytes(f.read_bytes().replace(b'!\xff\x0bNETSCAPE2.0\x03\x01\x00\x00\x00',b'',1))
        meta=dict(name=slug,master_sha256=SHA,frame_size=[64,64],pivot=[35,56],loop=slug in ('idle','run'),
                  hold_final_pose=(slug=='death'),frame_files=files,durations_ms=ms,duration_ms=sum(ms),
                  gif_delays_ms=[t*10 for t in centiseconds],
                  sheet=dict(file='sheet.png',columns=len(files),rows=1,spacing=0,margin=0,order='row_major'),
                  events=[dict(name=n,frame_index=i,time_ms=sum(ms[:i])) for n,i in cues],
                  texture_filter='nearest',mipmaps=False)
        (dest/'animation.json').write_text(json.dumps(meta,indent=2)+'\n',encoding='utf8')
    key_sheet()

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--keys',action='store_true')
    a=p.parse_args()
    if a.keys:
        key_sheet()
    else:
        build()
