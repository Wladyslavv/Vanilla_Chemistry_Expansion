# Artificial meat, 3x2 cells (48x32), drawn over vanilla raw meat ("raw_meat": the same cut, outline, lighting and
# palette) so it reads as meat. What differs is what a grown steak would lack or overdo: no fat cap and no bone ring
# on the top face (the cream seams become flesh), and instead an even, fine marbling all over, as if designed.
# usage: python draw_artificial_meat.py VANILLA_RAW_MEAT_PNG OUT_DIR PREVIEW_PNG [REFERENCE_PNG ...]
import os
import sys
from PIL import Image

OUTLINE = (0x29, 0x22, 0x34)
RED = (0x9c, 0x37, 0x38)
RED_DARK = (0x74, 0x31, 0x3b)
MID = (0xad, 0x69, 0x6b)
PALE = (0xc0, 0xa0, 0xa4)
CREAM = (0xd5, 0xd2, 0xb8)

SIDE_TOP = 20   # vanilla's side face starts on this row; above it is the cut top face

# marbling: short thin flecks, evenly spread over the top face. (x, y) of the fleck's first pixel, then its shape.
FLECK_H = [(0, 0), (1, 0), (2, 1)]          # a short streak, dipping
FLECK_V = [(0, 0), (1, 1)]                  # a diagonal speck
FLECKS = [
    (22, 6, FLECK_H),
    (15, 9, FLECK_H), (29, 9, FLECK_V),
    (11, 12, FLECK_V), (21, 12, FLECK_H), (33, 11, FLECK_H),
    (16, 15, FLECK_V), (26, 15, FLECK_H),
    (11, 17, FLECK_H), (31, 16, FLECK_V),
]

def is_top(p, x, y):
    return y < SIDE_TOP and p[x, y][3] > 8 and p[x, y][:3] != OUTLINE


def steak(base):
    img = base.copy()
    p = img.load()
    w, h = img.size
    # 1. the fat cap and bone ring become flesh: cream on the top face turns red, edged with the mid tone where it
    #    meets the pale rim, so the old seam doesn't leave a hole in the shading
    src = base.load()
    for y in range(SIDE_TOP):
        for x in range(w):
            if not is_top(src, x, y) or src[x, y][:3] != CREAM:
                continue
            near_rim = any(0 <= x + dx < w and 0 <= y + dy < h and src[x + dx, y + dy][:3] == OUTLINE
                           for dx in (-2, -1, 1, 2) for dy in (-1, 0, 1))
            p[x, y] = (MID if near_rim or y >= SIDE_TOP - 2 else RED) + (255,)
    # the pale streaks that ran along the cap go with it, except the lit rim along the outline
    for y in range(6, SIDE_TOP):
        for x in range(w):
            if not is_top(src, x, y) or src[x, y][:3] != PALE:
                continue
            on_rim = any(src[x + dx, y + dy][:3] == OUTLINE for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                         if 0 <= x + dx < w and 0 <= y + dy < h)
            if not on_rim and y >= 9:
                p[x, y] = (MID if y >= SIDE_TOP - 2 else RED) + (255,)
    # 2. even marbling on the red flesh
    for fx, fy, shape in FLECKS:
        for i, (dx, dy) in enumerate(shape):
            x, y = fx + dx, fy + dy
            if is_top(p, x, y) and p[x, y][:3] in (RED, RED_DARK, MID):
                p[x, y] = (PALE if i == 0 else MID if p[x, y][:3] == RED_DARK else PALE) + (255,)
    return img


def main():
    base = Image.open(sys.argv[1]).convert("RGBA")
    out_dir, preview = sys.argv[2], sys.argv[3]
    img = steak(base)
    img.save(os.path.join(out_dir, "vce_artificial_meat.png"))
    tiles = [img] + [Image.open(q).convert("RGBA") for q in sys.argv[4:]]
    S = 8
    sheet = Image.new("RGBA", (sum(t.width * S + 16 for t in tiles) + 8, max(t.height for t in tiles) * S + 16),
                      (0x3a, 0x3f, 0x4a, 255))
    x = 8
    for t in tiles:
        sheet.alpha_composite(t.resize((t.width * S, t.height * S), Image.NEAREST), (x, 8))
        x += t.width * S + 16
    sheet.save(preview)


if __name__ == "__main__":
    main()
