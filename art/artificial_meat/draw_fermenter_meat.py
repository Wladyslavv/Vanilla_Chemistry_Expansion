# The fermenter running a meat culture (48x64): the current running fermenter (Textures/Items/vce_fermenter_b.png)
# with the olive culture in its window recoloured as meat, the same strands in raw meat's reds. Only the window
# changes; the machine and its running lights stay as they are.
# usage: python draw_fermenter_meat.py FERMENTER_B_PNG FERMENTER_PNG MEAT_PNG OUT_PNG PREVIEW_PNG
import sys
from PIL import Image

WINDOW = (18, 31, 29, 44)   # the window, inclusive

# the culture's colours in vce_fermenter_b -> the meat culture's
CULTURE = {
    (0x57, 0x5c, 0x4d): (0x74, 0x31, 0x3b),   # body
    (0x71, 0x72, 0x50): (0xad, 0x69, 0x6b),   # the lighter strands
    (0x43, 0x4b, 0x3c): (0x64, 0x34, 0x3b),   # shade along the window's sides
}


def draw(base):
    img = base.copy()
    p = img.load()
    x0, y0, x1, y1 = WINDOW
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            c = p[x, y]
            if c[3] > 8 and c[:3] in CULTURE:
                p[x, y] = CULTURE[c[:3]] + (255,)
    return img


def main():
    running = Image.open(sys.argv[1]).convert("RGBA")
    idle = Image.open(sys.argv[2]).convert("RGBA")
    meat = Image.open(sys.argv[3]).convert("RGBA")
    out, preview = sys.argv[4], sys.argv[5]
    img = draw(running)
    img.save(out)
    tiles = [idle, running, img, meat]
    S = 6
    sheet = Image.new("RGBA", (sum(t.width * S + 16 for t in tiles) + 8, 64 * S + 16), (0x3c, 0x40, 0x48, 255))
    x = 8
    for t in tiles:
        sheet.alpha_composite(t.resize((t.width * S, t.height * S), Image.NEAREST), (x, 8 + (64 - t.height) * S))
        x += t.width * S + 16
    sheet.save(preview)


if __name__ == "__main__":
    main()
