"""Render the comparison board from the six delivered manifests and native frames."""
import argparse
from bisect import bisect_right
from itertools import accumulate
import json
from pathlib import Path
import struct
import zlib

from master_pose import read_master

W, H = 714, 556
ROOT = Path(__file__).resolve().parents[5] / "art/characters/tower-recruit"
# Label, directory, key pose for the contact sheet.
CLIPS = (
    ("IDLE", "idle", 0), ("RUN", "run", 3), ("BASIC ATTACK", "basic-attack", 5),
    ("GOLPE CERTEIRO", "special-attack", 3), ("HIT", "hit", 0), ("DEATH", "death", 6),
)
# Five-column pixel capitals keep type and artwork aligned to the review grid.
FONT = {
    "A":(14,17,17,31,17,17,17), "B":(30,17,17,30,17,17,30), "C":(14,17,16,16,16,17,14),
    "D":(30,17,17,17,17,17,30), "E":(31,16,16,30,16,16,31), "F":(31,16,16,30,16,16,16),
    "G":(14,17,16,23,17,17,15), "H":(17,17,17,31,17,17,17), "I":(14,4,4,4,4,4,14),
    "K":(17,18,20,24,20,18,17), "L":(16,16,16,16,16,16,31), "M":(17,27,21,21,17,17,17),
    "N":(17,25,25,21,19,19,17), "O":(14,17,17,17,17,17,14), "P":(30,17,17,30,16,16,16),
    "R":(30,17,17,30,20,18,17), "S":(15,16,16,14,1,1,30), "T":(31,4,4,4,4,4,4),
    "U":(17,17,17,17,17,17,14), "V":(17,17,17,17,17,10,4), "X":(17,17,10,4,10,17,17),
    "0":(14,17,19,21,25,17,14), "1":(4,12,4,4,4,4,14), "2":(14,17,1,2,4,8,31),
    "3":(30,1,1,14,1,1,30), "4":(2,6,10,18,31,2,2), "5":(31,16,16,30,1,1,30),
    "6":(14,16,16,30,17,17,14), "7":(31,1,2,4,8,8,8), "8":(14,17,17,14,17,17,14),
    "9":(14,17,17,15,1,1,14), "/":(1,1,2,4,8,16,16), " ":(0,)*7,
}
COLORS = [(22,29,37), (33,42,53), (85,96,108), (242,237,225), (167,183,190), (220,173,124)]


def rect(canvas, x, y, w, h, color):
    line = bytes([color]) * w
    for yy in range(y, y+h):
        p = yy*W+x
        canvas[p:p+w] = line


def text(canvas, x, y, message, color, size=1):
    for char in message:
        for yy, bits in enumerate(FONT[char]):
            for xx in range(5):
                if bits & (16 >> xx):
                    rect(canvas, x+xx*size, y+yy*size, size,size,color)
        x += 6*size


def origins(i):
    return 18+(i%3)*230, 64+(i//3)*240


def template(manifests):
    page = bytearray(W*H)
    text(page,18,18,"RECRUTA DA TORRE",3,3)
    text(page,491,23,"MASTER V1 / 64 X 64",4,1)
    rect(page,18,48,678,1,1)
    for i, ((title,_,_), meta) in enumerate(zip(CLIPS, manifests)):
        x,y = origins(i)
        rect(page,x,y,218,230,1)
        rect(page,x,y,218,195,2)
        text(page,x+9,y+199,title,3,2)
        duration = str(meta["duration_ms"])+" MS"
        text(page,x+9,y+218,duration,4,1)
    return page


def png(path, colors, canvas):
    def chunk(tag, data):
        return struct.pack(">I", len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    raster = b"".join(b"\0"+canvas[y*W:(y+1)*W] for y in range(H))
    ihdr = struct.pack(">2I5B",W,H,8,3,0,0,0)
    palette = bytes(c for rgb in colors for c in rgb)
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",ihdr)+chunk(b"PLTE",palette)+chunk(b"IDAT",zlib.compress(raster,9))+chunk(b"IEND",b""))


def lzw(data, minimum):
    clear = 1 << minimum
    end = clear + 1
    codes, out = {}, bytearray()
    width, available = minimum + 1, end + 1
    buffer = bits = 0
    def emit(code):
        nonlocal buffer, bits
        buffer |= code << bits
        bits += width
        while bits >= 8:
            out.append(buffer & 255)
            buffer >>= 8
            bits -= 8
    emit(clear)
    previous = data[0]
    for symbol in data[1:]:
        pair = previous << 8 | symbol
        if pair in codes:
            previous = codes[pair]
            continue
        emit(previous)
        if available == 4096:
            emit(clear)
            codes.clear()
            width, available = minimum + 1, end + 1
        else:
            codes[pair] = available
            available += 1
            if available > 1 << width:
                width += 1
        previous = symbol
    emit(previous)
    if available == 1 << width and width < 12:
        width += 1
    emit(end)
    if bits:
        out.append(buffer & 255)
    return out


def gif(path, colors, frames):
    bits = max(2,(len(colors)-1).bit_length())
    palette = bytes(c for rgb in colors for c in rgb).ljust(3*(1<<bits),b"\0")
    with path.open("xb") as f:
        f.write(b"GIF89a"+struct.pack("<HHBBB",W,H,0xf0|(bits-1),0,0)+palette)
        for delay, canvas in frames:
            f.write(b"!\xf9\x04\x04"+struct.pack("<H",delay)+b"\0\0")
            f.write(b","+struct.pack("<4HB",0,0,W,H,0)+bytes([bits]))
            encoded = lzw(canvas,bits)
            for p in range(0,len(encoded),255):
                block = encoded[p:p+255]
                f.write(bytes([len(block)])+block)
            f.write(b"\0")
        f.write(b";")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output",type=Path)
    output = parser.parse_args().output
    output.mkdir(parents=True,exist_ok=True)
    basename = "recruta-da-torre-animacoes-master-v1"
    still, moving = output/(basename+".png"), output/(basename+".gif")
    if still.exists() or moving.exists():
        raise FileExistsError("Choose an output directory without an existing comparison")
    manifests = [json.loads((ROOT/d/"animation.json").read_text(encoding="utf8")) for _,d,_ in CLIPS]
    colors = list(COLORS)
    panels = []
    for i, ((_,d,_),meta) in enumerate(zip(CLIPS, manifests)):
        x,y=origins(i)
        drawings=[]
        for file in meta["frame_files"]:
            frame=read_master(ROOT/d/file)
            crop=bytearray([2])*(192*192)
            for (px,py),rgba in frame.items():
                rgb=rgba[:3]
                if rgb not in colors:
                    colors.append(rgb)
                index=colors.index(rgb)
                for k in range(3):
                    p=(py*3+k)*192+px*3
                    crop[p:p+3]=bytes([index])*3
            drawings.append(crop)
        panels.append((x+13,y+1,drawings))
    base=template(manifests)
    def compose(indices):
        canvas=bytearray(base)
        for ix,(x,y,drawings) in zip(indices,panels):
            patch=drawings[ix]
            for row in range(192):
                left=(y+row)*W+x
                canvas[left:left+192]=patch[row*192:(row+1)*192]
        return canvas
    png(still,colors,compose([key for _,_,key in CLIPS]))
    ends=[list(accumulate(meta["durations_ms"])) for meta in manifests]
    sequence=[]
    for tick in range(100):
        indices=[]
        for meta,bounds in zip(manifests,ends):
            duration = bounds[-1]
            # Sample mid-bin so boundaries are rounded to centiseconds, half-up.
            t = tick*10 + 4
            if meta["loop"]:
                t %= duration
            indices.append(min(len(bounds)-1,bisect_right(bounds,t)))
        if sequence and sequence[-1][1] == indices:
            sequence[-1][0]+=1
        else:
            sequence.append([1,indices])
    gif(moving,colors,((ticks,compose(indices)) for ticks,indices in sequence))


if __name__ == "__main__":
    main()
