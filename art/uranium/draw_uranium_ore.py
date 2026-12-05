# Uranium ore, 3x2 cells (48x32): vanilla's metal ore heap ("ore1", the same shape and lighting, so it sits with the
# vanilla ores) recoloured as pitchblende, near-black stone with a pitchy, slightly bluish sheen on its edges, and
# dotted with crusts of bright yellow-green secondary uranium minerals (autunite / torbernite) on its faces.
# usage: python draw_uranium_ore.py VANILLA_ORE1_PNG OUT_PNG PREVIEW_PNG [REFERENCE_PNG ...]
import sys
from PIL import Image

OUTLINE = (0x29, 0x22, 0x34)
# vanilla ore1 ramp -> pitchblende ramp
RECOLOUR = {
    (0x37, 0x35, 0x41): (0x24, 0x22, 0x2b),   # darkest side
    (0x44, 0x46, 0x4c): (0x30, 0x2f, 0x39),
    (0x5f, 0x68, 0x68): (0x40, 0x3f, 0x4b),
    (0x88, 0x94, 0x8a): (0x57, 0x57, 0x66),   # lit top faces
    (0xa8, 0xae, 0xa5): (0x73, 0x74, 0x8a),
    (0xd5, 0xd2, 0xb8): (0xa0, 0xa3, 0xb6),   # edge highlights: a cool pitchy lustre
}
FACE = {(0x57, 0x57, 0x66), (0x73, 0x74, 0x8a), (0x40, 0x3f, 0x4b), (0x30, 0x2f, 0x39), (0x24, 0x22, 0x2b)}
# yellow-green crusts: lit, mid, shaded; on a dark side face one step darker
GREEN = [(0xdc, 0xec, 0x6c), (0xa6, 0xc4, 0x3a), (0x6c, 0x88, 0x22), (0x47, 0x5c, 0x1a)]

# (x, y, shade index) blobs, placed only on stone (never on the outline or an edge highlight)
BLOB_LIT = [(0, -1, 0), (1, -1, 0), (-1, 0, 0), (0, 0, 0), (1, 0, 1), (2, 0, 1), (-1, 1, 1), (0, 1, 1), (1, 1, 2), (2, 1, 2), (0, 2, 2), (1, 2, 3)]
BLOB_SMALL = [(0, 0, 0), (1, 0, 1), (0, 1, 1), (1, 1, 2), (-1, 1, 2)]
BLOB_SIDE = [(0, 0, 1), (1, 0, 2), (0, 1, 3)]
CRUSTS = [
    (24, 5, BLOB_LIT),     # top stone
    (10, 12, BLOB_LIT),    # big stone, left
    (36, 11, BLOB_SMALL),  # stone, right
    (23, 18, BLOB_LIT),    # middle stone
    (40, 22, BLOB_SMALL),  # front right stone
    (6, 23, BLOB_SMALL),   # front left stone
    (14, 20, BLOB_SIDE),   # in the shade between stones
    (29, 24, BLOB_SIDE),
]


def draw(base):
    img = base.copy()
    p = img.load()
    for y in range(img.height):
        for x in range(img.width):
            c = p[x, y]
            if c[3] > 8 and c[:3] in RECOLOUR:
                p[x, y] = RECOLOUR[c[:3]] + (c[3],)
    for cx, cy, blob in CRUSTS:
        for dx, dy, shade in blob:
            x, y = cx + dx, cy + dy
            if 0 <= x < img.width and 0 <= y < img.height and p[x, y][3] > 8 and p[x, y][:3] in FACE:
                p[x, y] = GREEN[shade] + (255,)
    return img


def main():
    base = Image.open(sys.argv[1]).convert("RGBA")
    out, preview = sys.argv[2], sys.argv[3]
    img = draw(base)
    img.save(out)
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
