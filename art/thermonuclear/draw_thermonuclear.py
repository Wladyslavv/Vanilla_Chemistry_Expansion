# Thermonuclear Device (AN602 / Tsar Bomba inspired) — 3x4 cells (48x64), upright
# Slight top-down 3/4 perspective matching vce_fermenter, vce_hplc, vce_isotope_separator,
# and vce_assembly_bench:
#   - Smooth glossy dark charcoal hemispherical nose dome with blunt sensor cap & curved specular highlight
#   - Plump teardrop brushed-silver/steel casing swelling cleanly at mid-body and tapering to a slim tail neck
#   - Smooth downward-curving 3/4 circumferential seam bands, subtle brass lifting lugs, and clean tactical
#     yellow/dark warning stripe
#   - Sharp flared dark-charcoal cruciform bomb tail fins with distinct notches, lit top leading bevels,
#     and a central forward-pointing fin blade
#   - Universal #292234 single-pixel outer silhouette and solid 3x4 grid occupancy
# usage: python draw_thermonuclear.py OUT_PNG PREVIEW_PNG [REFERENCE_PNG ...]
import math
import sys
from PIL import Image, ImageDraw

W, H = 48, 64

# Harmonized mod palette
OUT = (0x29, 0x22, 0x34)  # universal dark purple-black outline

# Brushed aluminum / silver-steel casing ramp
HI  = (0xdf, 0xdc, 0xc8)  # warm metallic specular
C0  = (0xc8, 0xc9, 0xba)  # bright silver highlight
S1  = (0xa8, 0xae, 0xa5)  # light steel
S2  = (0x88, 0x94, 0x8a)  # mid steel
S3  = (0x5f, 0x68, 0x68)  # shaded steel
S4  = (0x44, 0x46, 0x4c)  # dark steel
S5  = (0x2d, 0x2c, 0x35)  # deep charcoal

# Cool blue-slate ramp for glossy black nose cone, fins, and metal shadows
B0  = (0x98, 0xaa, 0xb6)  # glossy dark-metal specular
B1  = (0x80, 0x92, 0x9b)  # cool steel highlight
B15 = (0x5c, 0x70, 0x80)  # cool shaded steel
B4  = (0x44, 0x50, 0x56)  # charcoal-blue lit face
B5  = (0x34, 0x3b, 0x46)  # charcoal mid
B6  = (0x26, 0x29, 0x34)  # darkest charcoal shadow

# Brass lugs & hazard yellow accent
YEL_LT = (0xf2, 0xdb, 0x68)
YEL    = (0xe2, 0xb0, 0x4b)
YEL_DK = (0x9c, 0x6f, 0x2e)
RED_LT = (0xd9, 0x57, 0x63)


def draw_thermonuclear():
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    p = img.load()

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H:
            p[x, y] = c + (255,)

    def rect(x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                put(x, y, c)

    CX = 24.0  # exact horizontal symmetry center

    # True AN602 teardrop/blimp profile half-width R(y), y = 4..48
    def body_radius(y):
        yc = y + 0.5
        if yc < 4.5 or yc > 49.0:
            return 0.0
        if yc < 18.0:
            # Smooth rounded hemispherical-ogive nose (4.5 -> 18.0, swells smoothly to r=12.8)
            t = (yc - 4.5) / 13.5
            return 12.8 * math.sqrt(max(0.0, 1.0 - (1.0 - t) ** 2))
        elif yc <= 30.0:
            # Plump barrel mid-body (r = 12.8 -> 13.4 -> 12.8)
            t = (yc - 18.0) / 12.0
            return 12.8 + 0.6 * math.sin(t * math.pi)
        else:
            # Clean aerodynamic boat-tail taper down to slim rear neck (30.0 -> 49.0, r = 12.8 -> 5.6)
            t = (yc - 30.0) / 19.0
            return 12.8 - 7.2 * (t ** 1.25)

    def seam_dy(x, r, depth=3.0):
        if r <= 0.5:
            return 0.0
        u = max(-1.0, min(1.0, (x + 0.5 - CX) / r))
        return depth * math.sqrt(max(0.0, 1.0 - u * u))

    # =========================================================================
    # 1. SHARP FLARED DARK CRUCIFORM TAIL FINS (100% mirror-symmetric, y = 43..59)
    # =========================================================================
    for y in range(43, 59):
        t = (y - 43) / 15.0
        inner_w = int(round(max(4.5, body_radius(min(y, 48)) - 1.0)))
        outer_w = int(round(8.0 + 10.0 * (t ** 0.82)))
        if y >= 57:
            inner_w += (y - 56) * 2
        for side in (-1, 1):
            if side == -1:
                x0, x1 = 23 - outer_w, 23 - inner_w
            else:
                x0, x1 = 24 + inner_w, 24 + outer_w
            for x in range(x0, x1 + 1):
                dist_lead = abs((23 - x) - outer_w) if side == -1 else abs((x - 24) - outer_w)
                is_lead = dist_lead <= 1
                is_trail = (y == 58)
                if side == -1:
                    if is_lead:
                        c = B1 if y < 50 else B15 if y < 56 else B4
                    elif is_trail:
                        c = B6
                    elif y in (50, 54):
                        c = B4
                    else:
                        c = B5 if x > x0 + 1 else B4
                else:
                    if is_lead:
                        c = B15 if y < 50 else B4
                    elif is_trail:
                        c = OUT
                    elif y in (50, 54):
                        c = B6
                    else:
                        c = B5 if y < 52 else B6
                put(x, y, c)

    # Slim dark tail-cone housing & rear parachute pack shroud between the fins (y = 47..58)
    for y in range(47, 59):
        t = (y - 47) / 11.0
        r = 6.2 + 1.4 * t
        if y >= 57:
            r -= (y - 56) * 0.9
        x0 = int(round(CX - r))
        x1 = int(round(CX + r)) - 1
        for x in range(x0, x1 + 1):
            u = (x + 0.5 - (CX - r)) / max(1.0, 2.0 * r)
            if y == 55:
                c = S3 if u < 0.35 else B4 if u < 0.65 else B6
            else:
                c = B4 if u < 0.25 else B5 if u < 0.65 else B6
            put(x, y, c)

    # =========================================================================
    # 2. MAIN AN602 TEARDROP BODY + GLOSSY BLACK NOSE DOME (y = 4..49)
    # =========================================================================
    # Subtle tiny blunt top sensor cap (y = 3, just 2px wide — authentic Tsar Bomba tip!)
    put(23, 3, B1); put(24, 3, B4)

    for y in range(4, 50):
        r = body_radius(y)
        if r <= 0.5:
            continue
        x0 = int(math.floor(CX - r))
        x1 = int(math.ceil(CX + r)) - 1
        for x in range(x0, x1 + 1):
            dx = (x + 0.5) - CX
            if abs(dx) > r:
                continue
            nx = dx / r
            u = (nx + 1.0) * 0.5

            # Curved 3/4 seam between glossy black nose dome and brushed silver main body
            nose_y = 12.2 + seam_dy(x, r, depth=2.8)
            is_nose = (y + 0.5) < nose_y

            # Curved 3/4 rear dark tail-assembly collar
            tail_y = 46.2 + seam_dy(x, r, depth=1.6)
            is_tail = (y + 0.5) >= tail_y

            if is_nose:
                # Smooth glossy charcoal hemispherical nose cone with curved top-left highlight crescent!
                if y <= 7 and -0.50 <= nx <= 0.10:
                    c = B0 if (-0.38 <= nx <= -0.05 and y <= 6) else B1
                elif -0.62 <= nx <= -0.26 and y <= 13:
                    c = B0 if (-0.52 <= nx <= -0.34 and y <= 11) else B15
                elif nx < -0.10:
                    c = B4
                elif nx < 0.55:
                    c = B5
                else:
                    c = B6
                # Subtle dark bevel line right along the nose joint
                if abs((y + 0.5) - nose_y) < 0.8:
                    c = OUT if u > 0.45 else B6
                put(x, y, c)
            elif is_tail:
                c = B15 if u < 0.25 else B4 if u < 0.50 else B5 if u < 0.80 else B6
                put(x, y, c)
            else:
                # Smooth brushed-silver cylindrical shading (warm specular band on left, cool rim bounce on right!)
                taper_shade = 0.07 * max(0.0, (y - 34) / 14.0)
                uu = min(1.0, u + taper_shade)
                if uu < 0.08:
                    c = S2
                elif uu < 0.17:
                    c = B0
                elif uu < 0.30:
                    c = HI if y < 37 else C0
                elif uu < 0.45:
                    c = C0 if y < 35 else S1
                elif uu < 0.61:
                    c = S1 if y < 36 else S2
                elif uu < 0.75:
                    c = B1 if y < 37 else S3
                elif uu < 0.87:
                    c = S3
                elif uu < 0.94:
                    c = S4
                else:
                    c = B15 if y < 38 else S4   # subtle metallic rim bounce on far right
                put(x, y, c)

    # =========================================================================
    # 3. 3/4 CURVED CIRCUMFERENTIAL PANEL SEAMS, TACTICAL BAND & BRASS LUGS
    # =========================================================================
    # Clean downward-curving circumferential panel seams (authentic AN602 segmented shell)
    for base_y in (20.5, 36.0):
        r_m = body_radius(int(base_y))
        for x in range(int(CX - r_m), int(CX + r_m)):
            if abs(x + 0.5 - CX) > r_m - 0.4:
                continue
            sy = int(round(base_y + seam_dy(x, r_m, depth=2.8)))
            u = (x + 0.5 - (CX - r_m)) / max(1.0, 2.0 * r_m)
            put(x, sy, S3 if u < 0.38 else B4 if u < 0.72 else B5)
            # Crisp 1px top-lit lower panel lip
            if sy + 1 < 46 and 0.14 <= u <= 0.52:
                put(x, sy + 1, HI if u < 0.32 else C0)

    # Bold 2px-tall curved tactical yellow-black identification band around mid-belly (y ≈ 27.5..29.5)
    r_b = body_radius(28)
    for x in range(int(CX - r_b), int(CX + r_b)):
        if abs(x + 0.5 - CX) > r_b - 0.3:
            continue
        by = int(round(27.0 + seam_dy(x, r_b, depth=2.9)))
        u = (x + 0.5 - (CX - r_b)) / max(1.0, 2.0 * r_b)
        # Clean dark top & bottom hairline border + sleek continuous yellow-amber band!
        put(x, by - 1, B4 if u < 0.4 else B5)
        put(x, by,     YEL_LT if u < 0.36 else YEL if u < 0.72 else YEL_DK)
        put(x, by + 1, YEL if u < 0.36 else YEL_DK if u < 0.78 else B5)
        put(x, by + 2, S3 if u < 0.35 else B4 if u < 0.72 else B5)

    # Subtle symmetric rivet ticks right along the upper & lower panel seams
    for rx_r in (15, 20, 27, 32):
        r_u = body_radius(20)
        if abs(rx_r + 0.5 - CX) < r_u - 1.5:
            sy_u = int(round(20.5 + seam_dy(rx_r, r_u, depth=2.8)))
            put(rx_r, sy_u, B5 if rx_r > 24 else B4)

    # Compact brass/amber lifting lugs protruding symmetrically on the flanks (like the AN602 photo)
    for ly in (18, 32):
        r_l = body_radius(ly)
        lx = int(round(CX - r_l)) - 1
        rx = int(round(CX + r_l))
        put(lx, ly, YEL_LT); put(lx, ly + 1, YEL_DK)
        put(rx, ly, YEL);    put(rx, ly + 1, YEL_DK)

    # =========================================================================
    # 4. CENTRAL FORWARD-POINTING FIN BLADE (3/4 cruciform symmetry, y = 44..60)
    # =========================================================================
    # Extends 2px lower than the side wingtips (y=60 vs y=58) for unmistakable top-down 3/4 depth!
    for y in range(44, 61):
        if y < 47:
            put(23, y, B1 if y == 44 else B15)
            put(24, y, B5)
        else:
            put(22, y, B5 if y < 58 else B6)
            put(23, y, B1 if y == 47 else B15 if y < 56 else B4)  # crisp lit leading ridge!
            put(24, y, B5 if y < 57 else B6)
            put(25, y, B6)
    put(23, 60, B4); put(24, 60, B6)

    # =========================================================================
    # 5. CRISP SINGLE-PIXEL #292234 OUTER SILHOUETTE
    # =========================================================================
    src = img.copy().load()
    for y in range(H):
        for x in range(W):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < W and 0 <= ny < H and src[nx, ny][3] and src[nx, ny][:3] != OUT:
                    put(x, y, OUT)
                    break

    # =========================================================================
    # 6. SOLID 3x4 GRID OCCUPANCY (alpha=2 at any empty 16x16 cell center)
    # =========================================================================
    for cy in range(4):
        for cx in range(3):
            mx, my = cx * 16 + 8, cy * 16 + 8
            if p[mx, my][3] == 0:
                p[mx, my] = (0, 0, 0, 2)

    return img


def main():
    out, preview = sys.argv[1], sys.argv[2]
    refs = sys.argv[3:]
    img = draw_thermonuclear()
    img.save(out)

    tiles = [('thermonuclear (3x4)', img)]
    for r in refs:
        lbl = r.split('/')[-1].replace('vce_', '').replace('.png', '')
        tiles.append((lbl, Image.open(r).convert('RGBA')))

    S = 5
    pad = 16
    sw = sum(im.width * S + pad for _, im in tiles) + pad
    sh = max(im.height * S for _, im in tiles) + 40
    sheet = Image.new('RGBA', (sw, sh), (0x36, 0x39, 0x42, 255))
    draw = ImageDraw.Draw(sheet)
    x = pad
    for lbl, im in tiles:
        up = im.resize((im.width * S, im.height * S), Image.NEAREST)
        sheet.alpha_composite(up, (x, sh - up.height - 10))
        draw.text((x, 6), lbl, fill=(235, 235, 235, 255))
        x += up.width + pad
    sheet.save(preview)


if __name__ == '__main__':
    main()
