# Three-tier Nuclear Device Sprites (Metal casing vs Depleted Uranium casing variants)
#   1. Gun-type (Little Boy inspired)         : 2x3 cells (32x48), upright slim cylinder + box tail
#   2. Implosion-boosted (Fat Man inspired)   : 3x3 cells (48x48), upright plump ovoid + wide box tail
#   3. Thermonuclear (AN602 Tsar Bomba)       : 3x4 cells (48x64), upright teardrop + flared cruciform fins
#
# All sprites use slight top-down 3/4 perspective (downward-curving circumferential seams,
# lit top bevels on box tails & fins, top-left lighting), universal #292234 outer silhouette,
# and solid 16x16 cell occupancy (alpha=2 at empty cell centers).
# usage: python draw_devices.py OUT_DIR PREVIEW_PNG [EXTRA_REF_PNG ...]
import math
import os
import sys
from PIL import Image, ImageDraw

OUT = (0x29, 0x22, 0x34)  # universal dark purple-black outline

# ---- Standard brushed steel / silver-cream metal ramp ----
M_HI  = (0xdf, 0xdc, 0xc8)
M_C0  = (0xc8, 0xc9, 0xba)
M_S1  = (0xa8, 0xae, 0xa5)
M_S2  = (0x88, 0x94, 0x8a)
M_S3  = (0x5f, 0x68, 0x68)
M_S4  = (0x44, 0x46, 0x4c)
M_B0  = (0x98, 0xaa, 0xb6)
M_B1  = (0x80, 0x92, 0x9b)
M_B15 = (0x5c, 0x70, 0x80)

# ---- Classic Fat-Man ochre-yellow / olive-gold painted metal ramp ----
O_HI  = (0xf5, 0xe4, 0x8c)
O_C0  = (0xe5, 0xc2, 0x5c)
O_S1  = (0xc8, 0x9e, 0x42)
O_S2  = (0xa4, 0x7b, 0x34)
O_S3  = (0x78, 0x58, 0x2b)
O_S4  = (0x52, 0x3c, 0x26)

# ---- Brushed warm-khaki steel ramp (Little Boy gun-type metal, contrasts clearly with DU) ----
G_HI  = (0xd8, 0xd4, 0xbc)
G_C0  = (0xb8, 0xb6, 0xa2)
G_S1  = (0x92, 0x95, 0x89)
G_S2  = (0x6d, 0x73, 0x6d)
G_S3  = (0x4e, 0x54, 0x56)
G_S4  = (0x38, 0x3d, 0x44)

# ---- Heavy Depleted Uranium (DU) oxidized dark green-gunmetal ramp ----
# Distinctively denser, darker, cool blue-green gunmetal sheen with crisp sage-silver specular!
DU_HI  = (0x9c, 0xb8, 0xa6)
DU_C0  = (0x74, 0x8f, 0x80)
DU_S1  = (0x54, 0x6b, 0x62)
DU_S2  = (0x40, 0x52, 0x4e)
DU_S3  = (0x30, 0x3e, 0x3f)
DU_S4  = (0x24, 0x2d, 0x33)
DU_RIM = (0x49, 0x63, 0x61)

# ---- Dark charcoal nose / fins / recessed hardware ----
B4 = (0x44, 0x50, 0x56)
B5 = (0x34, 0x3b, 0x46)
B6 = (0x26, 0x29, 0x34)

# ---- Hazard yellow, brass lugs & accents ----
YEL_LT = (0xf2, 0xdb, 0x68)
YEL    = (0xe2, 0xb0, 0x4b)
YEL_DK = (0x9c, 0x6f, 0x2e)
CYAN   = (0x67, 0xc8, 0xd0)
RED    = (0xac, 0x32, 0x32)
RED_LT = (0xd9, 0x57, 0x63)


def apply_outline_and_cells(img):
    w, h = img.size
    p = img.load()
    src = img.copy().load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] and src[nx, ny][:3] != OUT:
                    p[x, y] = OUT + (255,)
                    break
    # Solid 16x16 cell occupancy
    for cy in range(h // 16):
        for cx in range(w // 16):
            mx, my = cx * 16 + 8, cy * 16 + 8
            if p[mx, my][3] == 0:
                p[mx, my] = (0, 0, 0, 2)
    return img


def seam_dy(x, cx, r, depth):
    if r <= 0.5:
        return 0.0
    u = max(-1.0, min(1.0, (x + 0.5 - cx) / r))
    return depth * math.sqrt(max(0.0, 1.0 - u * u))


# =============================================================================
# 1. GUN-TYPE (Little Boy inspired) — 2x3 cells (32x48)
# =============================================================================
def draw_gun(du=False):
    W, H = 32, 48
    CX = 16.0
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    p = img.load()

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H:
            p[x, y] = c + (255,)

    def rect(x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                put(x, y, c)

    def body_r(y):
        yc = y + 0.5
        if yc < 4.5 or yc > 39.5:
            return 0.0
        if yc < 11.5:
            t = (yc - 4.5) / 7.0
            return 7.4 * math.sqrt(max(0.0, 1.0 - (1.0 - t) ** 2))
        elif yc <= 33.0:
            return 7.4
        else:
            t = (yc - 33.0) / 6.5
            return 7.4 - 2.6 * (t ** 1.2)

    def body_shade(u, y):
        if du:
            if u < 0.12:   return DU_S2
            elif u < 0.28: return DU_HI if y < 32 else DU_C0
            elif u < 0.45: return DU_C0
            elif u < 0.65: return DU_S1
            elif u < 0.82: return DU_S2
            elif u < 0.92: return DU_S3
            else:          return DU_RIM
        else:
            if u < 0.12:   return G_S2
            elif u < 0.28: return G_HI if y < 32 else G_C0
            elif u < 0.46: return G_C0
            elif u < 0.66: return G_S1
            elif u < 0.82: return G_S2
            elif u < 0.92: return G_S3
            else:          return G_S2

    # --- Box-tail shroud (Little Boy's iconic square tail, y = 36..45) ---
    # Seen slightly from above: lit beveled top rim (y=36..37), recessed dark interior, sturdy front shroud!
    rect(7, 36, 24, 45, B5 if du else G_S3)
    # Lit top rim of box tail (3/4 top-down)
    rect(7, 36, 24, 37, DU_C0 if du else G_C0)
    rect(8, 36, 15, 36, DU_HI if du else G_HI)
    rect(21, 36, 24, 37, DU_S2 if du else G_S2)
    # Front face of box shroud (left lit, right shaded)
    for y in range(38, 45):
        put(7, y, DU_C0 if du else G_C0)
        put(8, y, DU_S1 if du else G_S1)
        put(23, y, DU_S3 if du else G_S3)
        put(24, y, B6)
        # Inner dark recessed fin bay
        for x in range(9, 23):
            put(x, y, B6 if y >= 43 else B5)
    # Bottom edge of box tail
    rect(7, 45, 24, 45, B6)
    rect(9, 44, 22, 44, B4)
    # Center vertical stabilizer fin blade inside box tail
    for y in range(37, 46):
        put(15, y, DU_C0 if (du and y < 44) else M_S2 if y < 44 else B4)
        put(16, y, B4 if y < 44 else B6)

    # --- Slim cylindrical barrel body (y = 4..39) ---
    # Blunt top nose cap nut
    put(15, 3, M_S1 if not du else DU_C0); put(16, 3, B4)

    for y in range(4, 40):
        r = body_r(y)
        if r <= 0.5:
            continue
        for x in range(int(CX - r) - 1, int(CX + r) + 1):
            dx = x + 0.5 - CX
            if abs(dx) > r:
                continue
            u = (dx / r + 1.0) * 0.5
            # Blunt dark steel nose ring / fuze cap at y < 8.5 + curve
            nose_y = 7.6 + seam_dy(x, CX, r, 1.5)
            if (y + 0.5) < nose_y:
                c = M_B0 if (0.18 <= u <= 0.42 and y <= 6) else B4 if u < 0.45 else B5 if u < 0.78 else B6
            else:
                c = body_shade(u, y)
            put(x, y, c)

    # Curved 3/4 circumferential seam rings
    for base_y in (14.5, 29.5):
        r_m = body_r(int(base_y))
        for x in range(int(CX - r_m), int(CX + r_m)):
            if abs(x + 0.5 - CX) > r_m - 0.3:
                continue
            sy = int(round(base_y + seam_dy(x, CX, r_m, 1.8)))
            u = (x + 0.5 - (CX - r_m)) / (2.0 * r_m)
            put(x, sy, B5 if u > 0.5 else B4)

    # Identification waist stripe (y ≈ 21..23):
    # Metal: clean muted white/steel military band; DU: bold yellow-black hazard ring!
    r_w = body_r(21)
    for x in range(int(CX - r_w), int(CX + r_w)):
        if abs(x + 0.5 - CX) > r_w - 0.3:
            continue
        wy = int(round(21.0 + seam_dy(x, CX, r_w, 1.8)))
        u = (x + 0.5 - (CX - r_w)) / (2.0 * r_w)
        if du:
            # Diagonal yellow-black DU hazard band
            put(x, wy - 1, B5)
            stripe = ((x - 9) // 2) % 2 == 0
            put(x, wy,     (YEL_LT if u < 0.4 else YEL if u < 0.75 else YEL_DK) if stripe else OUT)
            put(x, wy + 1, (YEL if u < 0.4 else YEL_DK) if not stripe else OUT)
            put(x, wy + 2, B5)
        else:
            put(x, wy,     M_HI if u < 0.38 else M_S1 if u < 0.72 else M_S3)
            put(x, wy + 1, M_S1 if u < 0.38 else M_S2 if u < 0.72 else M_S4)

    # Classic Little Boy side radar antenna stubs (left & right at y=16, 26)
    for ay in (16, 26):
        put(7, ay, M_S1 if not du else YEL_LT); put(8, ay, B4)
        put(24, ay, M_S3 if not du else YEL_DK); put(23, ay, B5)

    return apply_outline_and_cells(img)


# =============================================================================
# 2. IMPLOSION-BOOSTED (Fat Man inspired) — 3x3 cells (48x48)
# =============================================================================
def draw_implosion(du=False):
    W, H = 48, 48
    CX = 24.0
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    p = img.load()

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H:
            p[x, y] = c + (255,)

    def rect(x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                put(x, y, c)

    # Iconic plump Fat Man egg/pumpkin profile (y = 3..37, max r = 15.2!)
    def body_r(y):
        yc = y + 0.5
        if yc < 3.5 or yc > 37.5:
            return 0.0
        # Smooth super-ellipse ovoid: slightly fuller at upper-middle (y=19)
        t = (yc - 20.5) / 17.0  # -1 at top, +1 at bottom
        if t < 0:
            return 15.0 * (max(0.0, 1.0 - abs(t) ** 2.1) ** 0.52)
        else:
            return 15.0 * (max(0.0, 1.0 - abs(t) ** 1.85) ** 0.58)

    def body_shade(u, y):
        if du:
            if u < 0.09:   return DU_S2
            elif u < 0.19: return DU_C0
            elif u < 0.32: return DU_HI if y < 27 else DU_C0
            elif u < 0.48: return DU_C0 if y < 28 else DU_S1
            elif u < 0.65: return DU_S1 if y < 29 else DU_S2
            elif u < 0.80: return DU_S2
            elif u < 0.91: return DU_S3
            else:          return DU_RIM
        else:
            # Iconic Fat Man warm ochre-yellow painted steel casing!
            if u < 0.09:   return O_S2
            elif u < 0.19: return O_C0
            elif u < 0.32: return O_HI if y < 26 else O_C0
            elif u < 0.48: return O_C0 if y < 27 else O_S1
            elif u < 0.65: return O_S1 if y < 28 else O_S2
            elif u < 0.80: return O_S2
            elif u < 0.91: return O_S3
            else:          return O_S2

    # --- Wide Fat Man box-frame tail shroud (y = 33..45, x = 9..38) ---
    # Classic wide rectangular tail assembly with top-down beveled rim & recessed dark vanes
    for y in range(33, 46):
        ins = max(0, 35 - y)
        lx, rx = 9 + ins, 38 - ins
        for x in range(lx, rx + 1):
            if y <= 34:
                c = DU_HI if (du and x < 24) else DU_C0 if du else O_HI if x < 24 else O_C0
            elif y == 35:
                c = DU_S1 if du else O_S1
            elif y == 45:
                c = B6
            elif x <= lx + 1:
                c = DU_C0 if du else O_C0 if x == lx else O_S1
            elif x >= rx - 1:
                c = DU_S3 if du else O_S3 if x == rx - 1 else B6
            else:
                # Recessed interior tail bay
                c = B6 if y >= 43 else B5
            put(x, y, c)
    # Inner horizontal & vertical tail-shroud cross braces
    rect(11, 43, 36, 44, B4)
    rect(11, 44, 36, 44, B6)
    for y in range(35, 46):
        put(23, y, DU_C0 if (du and y < 44) else M_S1 if y < 44 else B4)
        put(24, y, B4 if y < 44 else B6)

    # --- Plump ovoid Fat Man casing (y = 3..37) ---
    # Blunt top nose fuze plate (y = 3..5)
    for y in range(3, 38):
        r = body_r(y)
        if r <= 0.5:
            continue
        for x in range(int(CX - r) - 1, int(CX + r) + 1):
            dx = x + 0.5 - CX
            if abs(dx) > r:
                continue
            u = (dx / r + 1.0) * 0.5
            nose_y = 6.2 + seam_dy(x, CX, r, 1.8)
            if (y + 0.5) < nose_y:
                # Dark bolted top cap
                c = M_B0 if (0.20 <= u <= 0.44) else B4 if u < 0.5 else B5 if u < 0.8 else B6
            else:
                c = body_shade(u, y)
            put(x, y, c)

    # Iconic Fat Man bolted dark equator flange band (curved 3/4 at y ≈ 17..20)
    r_eq = body_r(18)
    for x in range(int(CX - r_eq), int(CX + r_eq)):
        if abs(x + 0.5 - CX) > r_eq - 0.3:
            continue
        ey = int(round(17.5 + seam_dy(x, CX, r_eq, 3.2)))
        u = (x + 0.5 - (CX - r_eq)) / (2.0 * r_eq)
        if du:
            # Bold yellow-black DU hazard equator belt!
            put(x, ey - 1, B5)
            stripe = ((x - 9) // 3) % 2 == 0
            put(x, ey,     (YEL_LT if u < 0.4 else YEL if u < 0.72 else YEL_DK) if stripe else OUT)
            put(x, ey + 1, (YEL if u < 0.4 else YEL_DK) if ((x - 8) // 3) % 2 == 0 else OUT)
            put(x, ey + 2, B5)
        else:
            # Classic Fat Man dark riveted metal equator ring
            put(x, ey - 1, O_S3 if u < 0.5 else O_S4)
            put(x, ey,     B4 if u < 0.35 else B5 if u < 0.72 else B6)
            put(x, ey + 1, B5 if u < 0.45 else B6)
            if (x - 10) % 4 == 0:
                put(x, ey, M_S1 if u < 0.4 else M_S3)   # crisp bolts along equator!

    # Lower curved panel seam (y ≈ 28)
    r_lo = body_r(28)
    for x in range(int(CX - r_lo), int(CX + r_lo)):
        if abs(x + 0.5 - CX) > r_lo - 0.4:
            continue
        sy = int(round(27.5 + seam_dy(x, CX, r_lo, 2.8)))
        u = (x + 0.5 - (CX - r_lo)) / (2.0 * r_lo)
        put(x, sy, B4 if u < 0.5 else B5)

    # Classic Fat Man upper-shoulder radar probes (4 iconic little antennas sticking out)
    for sx, sy, col in ((10, 11, M_S1), (37, 11, M_S3), (8, 17, YEL_LT if du else M_S1), (39, 17, YEL_DK if du else M_S3)):
        put(sx, sy, col)
        put(sx + (1 if sx < 24 else -1), sy, B4)

    return apply_outline_and_cells(img)


# =============================================================================
# 3. THERMONUCLEAR (AN602 Tsar Bomba inspired) — 3x4 cells (48x64)
# =============================================================================
def draw_thermo(du=False):
    W, H = 48, 64
    CX = 24.0
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    p = img.load()

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H:
            p[x, y] = c + (255,)

    def body_r(y):
        yc = y + 0.5
        if yc < 4.5 or yc > 49.0:
            return 0.0
        if yc < 18.0:
            t = (yc - 4.5) / 13.5
            return 12.8 * math.sqrt(max(0.0, 1.0 - (1.0 - t) ** 2))
        elif yc <= 30.0:
            t = (yc - 18.0) / 12.0
            return 12.8 + 0.6 * math.sin(t * math.pi)
        else:
            t = (yc - 30.0) / 19.0
            return 12.8 - 7.2 * (t ** 1.25)

    # Sharp flared dark cruciform tail fins (100% mirror-symmetric, y = 43..59)
    for y in range(43, 59):
        t = (y - 43) / 15.0
        inner_w = int(round(max(4.5, body_r(min(y, 48)) - 1.0)))
        outer_w = int(round(8.0 + 10.0 * (t ** 0.82)))
        if y >= 57:
            inner_w += (y - 56) * 2
        for side in (-1, 1):
            x0, x1 = (23 - outer_w, 23 - inner_w) if side == -1 else (24 + inner_w, 24 + outer_w)
            for x in range(x0, x1 + 1):
                dist_lead = abs((23 - x) - outer_w) if side == -1 else abs((x - 24) - outer_w)
                is_lead = dist_lead <= 1
                is_trail = (y == 58)
                if side == -1:
                    if is_lead:
                        c = (DU_C0 if du else M_B1) if y < 50 else (DU_S1 if du else M_B15) if y < 56 else B4
                    elif is_trail:
                        c = B6
                    elif y in (50, 54):
                        c = B4
                    else:
                        c = B5 if x > x0 + 1 else B4
                else:
                    if is_lead:
                        c = (DU_S1 if du else M_B15) if y < 50 else B4
                    elif is_trail:
                        c = OUT
                    elif y in (50, 54):
                        c = B6
                    else:
                        c = B5 if y < 52 else B6
                put(x, y, c)

    # Slim dark tail-cone housing between fins (y = 47..58)
    for y in range(47, 59):
        t = (y - 47) / 11.0
        r = 6.2 + 1.4 * t - (max(0, y - 56) * 0.9)
        for x in range(int(round(CX - r)), int(round(CX + r))):
            u = (x + 0.5 - (CX - r)) / max(1.0, 2.0 * r)
            if y == 55:
                c = M_S3 if u < 0.35 else B4 if u < 0.65 else B6
            else:
                c = B4 if u < 0.25 else B5 if u < 0.65 else B6
            put(x, y, c)

    # Blunt top sensor cap
    put(23, 3, M_B1 if not du else DU_C0); put(24, 3, B4)

    # Main teardrop body + glossy black nose dome (y = 4..49)
    for y in range(4, 50):
        r = body_r(y)
        if r <= 0.5:
            continue
        for x in range(int(math.floor(CX - r)), int(math.ceil(CX + r))):
            dx = x + 0.5 - CX
            if abs(dx) > r:
                continue
            nx = dx / r
            u = (nx + 1.0) * 0.5
            nose_y = 12.2 + seam_dy(x, CX, r, 2.8)
            tail_y = 46.2 + seam_dy(x, CX, r, 1.6)
            if (y + 0.5) < nose_y:
                if y <= 7 and -0.50 <= nx <= 0.10:
                    c = M_B0 if (-0.38 <= nx <= -0.05 and y <= 6) else M_B1
                elif -0.62 <= nx <= -0.26 and y <= 13:
                    c = M_B0 if (-0.52 <= nx <= -0.34 and y <= 11) else M_B15
                elif nx < -0.10:
                    c = B4
                elif nx < 0.55:
                    c = B5
                else:
                    c = B6
                if abs((y + 0.5) - nose_y) < 0.8:
                    c = OUT if u > 0.45 else B6
            elif (y + 0.5) >= tail_y:
                c = M_B15 if u < 0.25 else B4 if u < 0.50 else B5 if u < 0.80 else B6
            else:
                taper_shade = 0.07 * max(0.0, (y - 34) / 14.0)
                uu = min(1.0, u + taper_shade)
                if du:
                    if uu < 0.08:   c = DU_S2
                    elif uu < 0.17: c = DU_C0
                    elif uu < 0.30: c = DU_HI if y < 37 else DU_C0
                    elif uu < 0.45: c = DU_C0 if y < 35 else DU_S1
                    elif uu < 0.61: c = DU_S1 if y < 36 else DU_S2
                    elif uu < 0.76: c = DU_S2
                    elif uu < 0.90: c = DU_S3
                    elif uu < 0.95: c = DU_S4
                    else:           c = DU_RIM
                else:
                    if uu < 0.08:   c = M_S2
                    elif uu < 0.17: c = M_B0
                    elif uu < 0.30: c = M_HI if y < 37 else M_C0
                    elif uu < 0.45: c = M_C0 if y < 35 else M_S1
                    elif uu < 0.61: c = M_S1 if y < 36 else M_S2
                    elif uu < 0.75: c = M_B1 if y < 37 else M_S3
                    elif uu < 0.87: c = M_S3
                    elif uu < 0.94: c = M_S4
                    else:           c = M_B15 if y < 38 else M_S4
            put(x, y, c)

    # Curved circumferential seams
    for base_y in (20.5, 36.0):
        r_m = body_r(int(base_y))
        for x in range(int(CX - r_m), int(CX + r_m)):
            if abs(x + 0.5 - CX) > r_m - 0.4:
                continue
            sy = int(round(base_y + seam_dy(x, CX, r_m, 2.8)))
            u = (x + 0.5 - (CX - r_m)) / max(1.0, 2.0 * r_m)
            put(x, sy, (DU_S3 if du else M_S3) if u < 0.38 else B4 if u < 0.72 else B5)
            if sy + 1 < 46 and 0.14 <= u <= 0.52:
                put(x, sy + 1, (DU_HI if u < 0.32 else DU_C0) if du else (M_HI if u < 0.32 else M_C0))

    # Waist band: Metal = solid yellow identification band; DU = bold diagonal yellow-black hazard band!
    r_b = body_r(28)
    for x in range(int(CX - r_b), int(CX + r_b)):
        if abs(x + 0.5 - CX) > r_b - 0.3:
            continue
        by = int(round(27.0 + seam_dy(x, CX, r_b, 2.9)))
        u = (x + 0.5 - (CX - r_b)) / max(1.0, 2.0 * r_b)
        put(x, by - 1, B4 if u < 0.4 else B5)
        if du:
            s0 = ((x - 10) // 3) % 2 == 0
            s1 = ((x - 9) // 3) % 2 == 0
            put(x, by,     (YEL_LT if u < 0.38 else YEL if u < 0.72 else YEL_DK) if s0 else OUT)
            put(x, by + 1, (YEL if u < 0.38 else YEL_DK) if s1 else OUT)
        else:
            put(x, by,     YEL_LT if u < 0.36 else YEL if u < 0.72 else YEL_DK)
            put(x, by + 1, YEL if u < 0.36 else YEL_DK if u < 0.78 else B5)
        put(x, by + 2, (DU_S3 if du else M_S3) if u < 0.35 else B4 if u < 0.72 else B5)

    # Brass lifting lugs
    for ly in (18, 32):
        r_l = body_r(ly)
        lx, rx = int(round(CX - r_l)) - 1, int(round(CX + r_l))
        put(lx, ly, YEL_LT); put(lx, ly + 1, YEL_DK)
        put(rx, ly, YEL);    put(rx, ly + 1, YEL_DK)

    # Central forward-pointing fin blade (y = 44..60)
    for y in range(44, 61):
        if y < 47:
            put(23, y, (DU_C0 if du else M_B1) if y == 44 else (DU_S1 if du else M_B15))
            put(24, y, B5)
        else:
            put(22, y, B5 if y < 58 else B6)
            put(23, y, (DU_C0 if du else M_B1) if y == 47 else (DU_S1 if du else M_B15) if y < 56 else B4)
            put(24, y, B5 if y < 57 else B6)
            put(25, y, B6)
    put(23, 60, B4); put(24, 60, B6)

    return apply_outline_and_cells(img)


def main():
    out_dir = sys.argv[1]
    preview = sys.argv[2]
    extra_refs = sys.argv[3:]
    os.makedirs(out_dir, exist_ok=True)

    sprites = {
        'vce_device_gun_metal':       draw_gun(du=False),
        'vce_device_gun_du':          draw_gun(du=True),
        'vce_device_implosion_metal': draw_implosion(du=False),
        'vce_device_implosion_du':    draw_implosion(du=True),
        'vce_device_thermo_metal':    draw_thermo(du=False),
        'vce_device_thermo_du':       draw_thermo(du=True),
    }
    for name, im in sprites.items():
        im.save(os.path.join(out_dir, name + '.png'))

    # Build a super-clear 2-row showcase (Row 1: Metal casing, Row 2: Depleted Uranium casing)
    S = 6
    pad = 24
    cols = [
        ('Gun-type (2x3)',       'vce_device_gun_metal',       'vce_device_gun_du'),
        ('Implosion (3x3)',      'vce_device_implosion_metal', 'vce_device_implosion_du'),
        ('Thermonuclear (3x4)',  'vce_device_thermo_metal',    'vce_device_thermo_du'),
    ]
    col_w = [max(sprites[m].width, sprites[d].width) * S for _, m, d in cols]
    row_h = 64 * S
    label_w = 130
    sw = label_w + sum(w + pad for w in col_w) + pad
    sh = 36 + row_h * 2 + pad * 2
    sheet = Image.new('RGBA', (sw, sh), (0x36, 0x39, 0x42, 255))
    draw = ImageDraw.Draw(sheet)

    draw.text((14, 36 + row_h // 2), 'Metal Casing', fill=(230, 230, 230, 255))
    draw.text((14, 36 + row_h + pad + row_h // 2), 'DU Casing', fill=(180, 235, 190, 255))

    x = label_w
    for idx, (title, m_key, d_key) in enumerate(cols):
        cw = col_w[idx]
        draw.text((x, 10), title, fill=(235, 235, 235, 255))
        im_m = sprites[m_key].resize((sprites[m_key].width * S, sprites[m_key].height * S), Image.NEAREST)
        im_d = sprites[d_key].resize((sprites[d_key].width * S, sprites[d_key].height * S), Image.NEAREST)
        sheet.alpha_composite(im_m, (x + (cw - im_m.width) // 2, 36 + row_h - im_m.height))
        sheet.alpha_composite(im_d, (x + (cw - im_d.width) // 2, 36 + row_h + pad + row_h - im_d.height))
        x += cw + pad
    sheet.save(preview)

    # Also build a single-row scale lineup next to assembly_bench and isotope_separator if refs given
    if extra_refs:
        lineup_tiles = [
            ('gun (metal)', sprites['vce_device_gun_metal']),
            ('gun (DU)', sprites['vce_device_gun_du']),
            ('implosion (metal)', sprites['vce_device_implosion_metal']),
            ('implosion (DU)', sprites['vce_device_implosion_du']),
            ('thermo (metal)', sprites['vce_device_thermo_metal']),
            ('thermo (DU)', sprites['vce_device_thermo_du']),
        ] + [(os.path.basename(r).replace('vce_', '').replace('.png', ''), Image.open(r).convert('RGBA')) for r in extra_refs]
        S2 = 5
        lw = sum(im.width * S2 + 14 for _, im in lineup_tiles) + 14
        lh = max(im.height * S2 for _, im in lineup_tiles) + 38
        limg = Image.new('RGBA', (lw, lh), (0x36, 0x39, 0x42, 255))
        ld = ImageDraw.Draw(limg)
        lx = 14
        for lbl, im in lineup_tiles:
            up = im.resize((im.width * S2, im.height * S2), Image.NEAREST)
            limg.alpha_composite(up, (lx, lh - up.height - 10))
            ld.text((lx, 6), lbl, fill=(235, 235, 235, 255))
            lx += up.width + 14
        limg.save(os.path.join(out_dir, 'devices_lineup.png'))


if __name__ == '__main__':
    main()
