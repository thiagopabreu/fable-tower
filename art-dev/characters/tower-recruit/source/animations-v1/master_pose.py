"""Pixel-preserving cutout tools for the Recruta's 64x64 master (Python 3)."""
import math
from pathlib import Path
import struct
import zlib

SIZE = 64
CLEAR = (0, 0, 0, 0)


def read_master(path):
    """Read the canonical 8-bit, non-interlaced RGBA PNG using the standard library."""
    data = Path(path).read_bytes()
    offset, compressed = 8, bytearray()
    while offset < len(data):
        length, tag = struct.unpack_from(">I4s", data, offset)
        content = data[offset + 8:offset + 8 + length]
        if tag == b"IHDR" and struct.unpack(">2I5B", content) != (64, 64, 8, 6, 0, 0, 0):
            raise ValueError("Expected the canonical RGBA master")
        if tag == b"IDAT":
            compressed.extend(content)
        offset += length + 12
    raw = zlib.decompress(compressed)
    previous = bytearray(256)
    pixels = {}
    for y in range(64):
        position = y * 257
        kind = raw[position]
        row = bytearray(raw[position + 1:position + 257])
        for i, value in enumerate(row):
            left = row[i - 4] if i >= 4 else 0
            up = previous[i]
            diagonal = previous[i - 4] if i >= 4 else 0
            if kind == 4:
                prediction = left + up - diagonal
                predictor = min((left, up, diagonal), key=lambda n: abs(prediction - n))
            else:
                predictor = (0, left, up, (left + up) // 2)[kind]
            row[i] = (value + predictor) & 255
        for x in range(64):
            color = tuple(row[x * 4:x * 4 + 4])
            if color[3]:
                pixels[x, y] = color
        previous = row
    return pixels


def write_frame(path, image):
    def chunk(name, content):
        return struct.pack(">I", len(content)) + name + content + struct.pack(">I", zlib.crc32(name + content))
    raw = b"".join(b"\0" + bytes(v for x in range(SIZE) for v in image.get((x, y), CLEAR)) for y in range(SIZE))
    header = struct.pack(">2I5B", SIZE, SIZE, 8, 6, 0, 0, 0)
    Path(path).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def component(x, y):
    if y <= 20:
        return "head"
    head_edges = ((26, 40), (27, 40), (28, 39), (29, 38), (31, 37), (33, 35))
    if 21 <= y <= 26 and head_edges[y - 21][0] <= x <= head_edges[y - 21][1]:
        return "head"
    if (y == 40 and x <= 17) or (y >= 41 and x < 20):
        return "blade"
    outer = (26, 27, 28, 28, 27, 27, 27, 27, 26, 26, 25, 24, 23, 23, 22, 21, 21, 21, 20, 20)
    if 21 <= y <= 40 and x <= outer[y - 21]:
        if y >= 37:
            return "rhand"
        return "rupper" if y <= 31 else "rfore"
    if 22 <= y <= 35 and x >= (40 if y <= 26 else 39):
        if x >= 45 and 24 <= y <= 31:
            return "lhand"
        return "lfore" if x >= 44 else "lupper"
    return "body"


def split(pixels):
    layers = {}
    for (x, y), color in pixels.items():
        layers.setdefault(component(x, y), {})[x, y] = color
    return layers


def place(image, layer, dx=0, dy=0):
    image.update({(x + dx, y + dy): color for (x, y), color in layer.items()})


def project(image, layer, a, b, start, end, width=1.0):
    """Move a component between two bones. Inverse sampling keeps rotated areas filled."""
    sx, sy = b[0] - a[0], b[1] - a[1]
    tx, ty = end[0] - start[0], end[1] - start[1]
    sl, tl = math.hypot(sx, sy), math.hypot(tx, ty)
    sx, sy, tx, ty = sx / sl, sy / sl, tx / tl, ty / tl
    for y in range(SIZE):
        for x in range(SIZE):
            dx, dy = x - start[0], y - start[1]
            along = (dx * tx + dy * ty) * sl / tl
            across = (-dx * ty + dy * tx) / width
            src = (math.floor(a[0] + sx * along - sy * across + .5),
                   math.floor(a[1] + sy * along + sx * across + .5))
            if src in layer:
                image[x, y] = layer[src]


def hinge(shoulder, hand, upper, lower, bend):
    """Solve elbow location; shorten projected reach by bending the two arm segments."""
    dx, dy = hand[0] - shoulder[0], hand[1] - shoulder[1]
    reach = max(.01, math.hypot(dx, dy))
    along = min(reach, max(0, (upper * upper - lower * lower + reach * reach) / (2 * reach)))
    height = math.sqrt(max(0, upper * upper - along * along))
    return (shoulder[0] + (along * dx - bend * height * dy) / reach,
            shoulder[1] + (along * dy + bend * height * dx) / reach)


def torso_and_legs(image, body, dx, dip):
    """Move the torso into the pose with the two soles planted at different depths."""
    for y in range(SIZE):
        for x in range(SIZE):
            sole = 53 if x < 31 else 62
            weight = max(0, min(1, (sole - y) / (sole - 37)))
            src = (x - round(dx * weight), y - round(dip * weight))
            if src in body:
                image[x, y] = body[src]
