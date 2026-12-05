# The cryovial of cell suspension, 1x2 cells (16x32), standing and seen from a little above like our gas canisters:
# the teal screw cap's top shows as an ellipse, the suspension's surface as a lighter ellipse inside the glass, and
# the tube ends in a cone. Graduation ticks on the glass. Light from the top left; outline and glass greys from
# vanilla, the suspension in raw meat's pinks and reds.
# Four fill levels of the 25 mL vial: empty, a fifth (the 5 mL it comes out of the Chem Finisher with), half, full.
# usage: python draw_meat_cells.py OUT_DIR PREVIEW_PNG [REFERENCE_PNG ...]
import os
import sys
from PIL import Image

C = {
    "A": (0x29, 0x22, 0x34),   # outline
    "W": (0xd5, 0xd2, 0xb8),   # glass highlight, ticks
    "T": (0x67, 0xaa, 0xa5),   # cap, lit
    "t": (0x45, 0x91, 0x8b),   # cap
    "m": (0x2f, 0x75, 0x6f),   # cap ridges
    "d": (0x27, 0x56, 0x54),   # cap, shaded
    "g": (0xa8, 0xae, 0xa5),   # glass
    "G": (0x88, 0x94, 0x8a),   # glass, shaded
    "s": (0x5f, 0x68, 0x68),   # glass, dark side
    "F": (0x44, 0x46, 0x4c),   # through the empty glass
    "b": (0xe6, 0xd4, 0xd0),   # surface, lit
    "P": (0xc0, 0xa0, 0xa4),   # suspension, lit
    "M": (0xad, 0x69, 0x6b),   # suspension
    "R": (0x9c, 0x37, 0x38),   # cell clumps
    "r": (0x74, 0x31, 0x3b),   # suspension, shaded
    "q": (0x64, 0x34, 0x3b),   # suspension, deepest
}

CAP = [
    ".....AAAAAA.....",
    "....AWTTTTTA....",
    "...AtTTTTTTtA...",
    "...ATtmtmtmdA...",
    "...ATtmtmtmdA...",
    "...ATtmtmtmdA...",
    "...ATtmtmtmdA...",
    "...AddddddddA...",
]
BODY_TOP, BODY_BOTTOM = 8, 27          # straight tube rows; interior x 4..11
CONE = [(28, 4, 11), (29, 5, 10), (30, 6, 9)]   # (row, first, last interior x)
GLASS = "gWssFFGs"                     # interior columns 4..11, empty: dark inside, a highlight streak, a back reflection
LIQUID = "PPMMMMrr"                    # interior columns 4..11, filled
TICKS = (12, 16, 20, 24)
TICK_X = 9
CLUMPS = [(6, 13), (8, 17), (5, 21), (9, 23), (7, 26), (8, 29)]

LEVELS = {                             # name: the suspension's surface row (None: empty)
    "empty": None,
    "low": 26,                         # 5 of 25 mL
    "half": 19,
    "full": 10,
}


def draw(surface):
    img = Image.new("RGBA", (16, 32), (0, 0, 0, 0))
    p = img.load()

    def put(x, y, ch):
        p[x, y] = C[ch] + (255,)

    for y, row in enumerate(CAP):
        for x, ch in enumerate(row):
            if ch != ".":
                put(x, y, ch)
    rows = [(y, 4, 11) for y in range(BODY_TOP, BODY_BOTTOM + 1)] + CONE
    for y, first, last in rows:
        put(first - 1, y, "A")
        put(last + 1, y, "A")
        for x in range(first, last + 1):
            filled = surface is not None and y >= surface
            ch = (LIQUID if filled else GLASS)[x - 4]
            if y in [r for r, _, _ in CONE]:
                # the cone: lit on its left edge, dark on its right
                ch = ("P" if filled else "W") if x == first else ("r" if filled else "G") if x == last else ch
                if filled and y == 30:
                    ch = "q" if x == last else "r"
            if surface is not None:
                if y == surface - 1 and 6 <= x <= 9:
                    ch = "M"                       # the far edge of the surface, seen through the glass
                elif y == surface:
                    ch = "b" if 5 <= x <= 9 else ch
            if x == TICK_X and y in TICKS and not (surface is not None and y in (surface - 1, surface)):
                ch = "b" if (surface is not None and y > surface) else "W"
            put(x, y, ch)
    for x, y in CLUMPS:
        if surface is not None and y > surface:
            put(x, y, "R")
    put(7, 31, "A")
    put(8, 31, "A")
    return img


def main():
    out_dir, preview = sys.argv[1], sys.argv[2]
    tiles = []
    for name, surface in LEVELS.items():
        img = draw(surface)
        img.save(os.path.join(out_dir, "vce_meat_cells_" + name + ".png"))
        tiles.append(img)
    tiles += [Image.open(q).convert("RGBA") for q in sys.argv[3:]]
    S = 10
    height = max(t.height for t in tiles)
    sheet = Image.new("RGBA", (sum(t.width * S + 16 for t in tiles) + 8, height * S + 16), (0x3c, 0x40, 0x48, 255))
    x = 8
    for t in tiles:
        sheet.alpha_composite(t.resize((t.width * S, t.height * S), Image.NEAREST), (x, 8 + (height - t.height) * S))
        x += t.width * S + 16
    sheet.save(preview)


if __name__ == "__main__":
    main()
