# Cyberpunk Assembly Bench — 4x6 cells (64x96)
# Steep 1-point top-down perspective matching vce_isotope_separator, vce_hplc,
# vce_fermenter, and vce_still_water: converging trapezoidal roof & deep worktop,
# recessed backboard with angled inner side walls, perspective cutting-mat grid,
# glowing cyan hologram, yellow robotic arm, bold 2px hazard stripe, drawers,
# dual-fan cyberpunk PC tower, and crisp #292234 outer silhouette.
# usage: python draw_assembly_bench.py OUT_PNG PREVIEW_PNG [REFERENCE_PNG ...]
import math
import sys
from PIL import Image, ImageDraw

W, H = 64, 96

# Harmonized mod palette + cyberpunk neon magenta & cyan
OUT = (0x29, 0x22, 0x34)  # universal dark purple-black outline

# Warm steel / light worktop ramp
HI  = (0xd5, 0xd2, 0xb8)
C0  = (0xc4, 0xc4, 0xb0)
S1  = (0xa8, 0xae, 0xa5)
S2  = (0x88, 0x94, 0x8a)
S3  = (0x5f, 0x68, 0x68)
S4  = (0x44, 0x46, 0x4c)
S5  = (0x2d, 0x2c, 0x35)

# Cool blue-slate & lavender-plum chassis ramp
B0  = (0x92, 0xa4, 0xae)
B1  = (0x80, 0x92, 0x9b)
B15 = (0x5c, 0x7b, 0x91)
B16 = (0x45, 0x60, 0x78)
B2  = (0x77, 0x70, 0x81)
B3  = (0x6b, 0x52, 0x69)
B3D = (0x4e, 0x3b, 0x52)
B4  = (0x44, 0x50, 0x56)
B5  = (0x36, 0x3f, 0x4a)
B6  = (0x27, 0x2b, 0x38)

# Screens & illuminated mat
SCR  = (0x1b, 0x26, 0x32)
GRID = (0x25, 0x38, 0x46)
MAT  = (0x24, 0x44, 0x4c)
MATL = (0x34, 0x64, 0x6c)
MATH = (0x48, 0x85, 0x8c)

# Neon cyan, neon pink, yellow-gold & status accents
CYAN_DK = (0x2e, 0x7d, 0x8c)
CYAN    = (0x58, 0xc8, 0xd8)
CYAN_LT = (0xa8, 0xf2, 0xf6)
CYAN_HI = (0xe8, 0xff, 0xff)

PINK_DK = (0x6e, 0x2c, 0x5c)
PINK    = (0xd9, 0x4a, 0x96)
PINK_LT = (0xf7, 0xa2, 0xd2)

YEL_DK  = (0x9c, 0x6f, 0x2e)
YEL     = (0xe2, 0xb0, 0x4b)
YEL_LT  = (0xf2, 0xdb, 0x68)

GREEN   = (0x76, 0xc8, 0x48)
RED_LT  = (0xd9, 0x57, 0x63)


def draw_bench():
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    p = img.load()

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H:
            p[x, y] = c + (255,)

    def blend(x, y, c, a):
        if 0 <= x < W and 0 <= y < H and p[x, y][3]:
            b = p[x, y]
            put(x, y, tuple(int(round(b[i] + (c[i] - b[i]) * a)) for i in range(3)))

    def rect(x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                put(x, y, c)

    def line(x0, y0, x1, y1, c, width=1):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1):
            x = int(round(x0 + (x1 - x0) * i / float(n)))
            y = int(round(y0 + (y1 - y0) * i / float(n)))
            for dx in range(width):
                put(x + dx, y, c)

    def in_ell(x, y, cx, cy, rx, ry):
        return ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1.0

    # =========================================================================
    # 1. TOP OVERHANGING CANOPY / NEON HOOD (steep top-down trapezoid, y = 2..11)
    # =========================================================================
    # Slanted 1:2 roof: y=2 (x=7..56) -> y=7 (x=4..59)
    for y in range(2, 8):
        ins = (7 - y + 1) // 2
        lx = 4 + ins
        rx = 59 - ins
        for x in range(lx, rx + 1):
            if y == 2:
                c = HI if x < 42 else C0
            elif y == 7:
                c = HI if x < 24 else C0 if x < 52 else S1
            else:
                c = C0 if x < 34 else S1 if x < 54 else S2
            put(x, y, c)
        # Clean inner AA on slanted roof edges
        if (7 - y) % 2 == 0:
            put(lx, y, HI); put(rx, y, S2)
        else:
            put(lx, y, C0); put(rx, y, S3)
    # Subtle recessed cooling louver slot on top roof
    rect(16, 4, 47, 5, B4)
    rect(17, 4, 46, 4, B5)

    # Canopy front fascia (y = 8..9)
    rect(4, 8, 59, 8, B1)
    rect(4, 8, 18, 8, B0)
    rect(4, 9, 59, 9, B4)
    put(4, 8, S1); put(59, 8, S3); put(59, 9, B5)

    # =========================================================================
    # 2. RECESSED BACKBOARD + ANGLED INNER SIDE WALLS (y = 10..44)
    # =========================================================================
    # Side frame pillars tucked cleanly to x=6..8 and x=55..57 so they land solidly on the worktop back!
    for y in range(10, 45):
        put(6, y, B1 if y < 40 else S2)
        put(7, y, B4)
        put(8, y, B6)
        put(55, y, B6)
        put(56, y, B4)
        put(57, y, S4)
    # Tapered outer side cheek brackets transitioning from canopy (x=4/59 at y=10) smoothly into pillars (x=6/57 at y=14)
    for y in range(10, 14):
        ins = (y - 10) // 2
        put(4 + ins, y, B1); put(5 + ins, y, B4)
        put(59 - ins, y, S4); put(58 - ins, y, B5)

    # Main recessed backboard wall (x = 9..54, y = 10..44)
    for y in range(10, 45):
        for x in range(9, 55):
            put(x, y, B5 if y < 14 else B4 if x < 48 else B5)
    # Subtle vertical panel seam behind pegboard
    for y in range(12, 44):
        put(36, y, B6)

    # Neon magenta light tube tucked cleanly under canopy overhang (y = 10..11)
    rect(8, 10, 55, 10, PINK_LT)
    rect(8, 11, 55, 11, PINK)
    put(7, 10, B5); put(7, 11, B5)
    put(56, 10, B5); put(56, 11, B5)
    # Smooth neon light falloff across upper backboard & inner side walls
    for x in range(8, 56):
        blend(x, 12, PINK, 0.42)
        blend(x, 13, PINK, 0.22)
        blend(x, 14, PINK, 0.10)

    # ---- Big CAD / Telemetry Monitor (left backboard: x = 9..34, y = 14..33) ----
    rect(9, 14, 34, 33, B6)
    rect(10, 14, 33, 14, B15)  # subtle top bevel highlight
    rect(10, 15, 33, 32, SCR)
    # Title bar
    rect(11, 16, 32, 16, CYAN_DK)
    rect(11, 16, 16, 16, CYAN)
    put(31, 16, PINK_LT)
    # Subtle telemetry dot grid
    for y in range(19, 31, 3):
        for x in range(11, 32, 3):
            put(x, y, GRID)
    # Smooth glowing pink-magenta waveform climbing across monitor
    trace = [28, 28, 27, 26, 26, 25, 24, 24, 23, 22, 23, 22, 21, 20, 20, 21, 19, 19, 18, 19, 18]
    for i, ty in enumerate(trace):
        c = PINK_LT if i >= len(trace) - 2 else PINK
        put(11 + i, ty, c)
        if i > 0 and abs(trace[i] - trace[i - 1]) > 1:
            put(11 + i, (ty + trace[i - 1]) // 2, PINK_DK)
    # Crisp cyan readout bars at bottom-left of screen
    rect(11, 30, 17, 30, CYAN)
    rect(11, 28, 14, 28, CYAN_DK)
    # Subtle icy glass reflection glint
    put(10, 15, CYAN_LT)
    # Monitor stand & base on back deck
    rect(20, 34, 23, 37, B5)
    put(20, 34, B4); put(21, 34, B15)
    rect(17, 38, 26, 39, B4)
    rect(18, 38, 25, 38, B1)
    # Drooping monitor cable curving cleanly down behind deck
    for cx, cy in ((30, 34), (31, 35), (31, 36), (32, 37), (32, 38), (33, 39), (33, 40), (33, 41), (34, 42)):
        put(cx, cy, B6)
        put(cx + 1, cy, B5)

    # ---- Secondary Telemetry Terminal (top-right: x = 38..54, y = 14..24) ----
    rect(38, 14, 54, 24, B6)
    rect(39, 14, 53, 14, B15)
    rect(39, 15, 53, 23, SCR)
    for y, w, c in ((16, 10, GREEN), (18, 7, CYAN), (20, 11, GREEN), (22, 5, CYAN)):
        rect(40, y, 40 + w, y, c)
    put(47, 22, CYAN_HI)

    # ---- Pegboard with Wrench & Neon Pink Cable Coil (lower-right: x = 38..54, y = 26..42) ----
    rect(38, 26, 54, 42, B2)
    rect(38, 26, 54, 26, B1)
    rect(38, 42, 54, 42, B4)
    for y in range(28, 41, 2):
        for x in range(39, 54, 2):
            put(x, y, B5)
    # Crisp steel wrench hanging on left of pegboard
    line(41, 29, 43, 38, S1)
    line(42, 29, 44, 38, S2)
    rect(40, 27, 43, 29, S1)
    put(41, 27, B5); put(42, 27, HI)
    # Smooth neon pink cable coil hanging on right of pegboard
    cx_c, cy_c = 49.5, 33.0
    for y in range(28, 38):
        for x in range(45, 54):
            d = math.hypot(x + 0.5 - cx_c, y + 0.5 - cy_c)
            if 2.0 < d <= 3.6:
                put(x, y, PINK_LT if (x + y < cx_c + cy_c - 1.5) else PINK if d < 3.2 else PINK_DK)
    rect(49, 27, 50, 28, S4)
    line(49, 37, 50, 42, PINK)

    # =========================================================================
    # 3. DEEP 1-POINT TOP-DOWN TRAPEZOIDAL WORKTOP DECK (y = 43..63)
    # =========================================================================
    # Smooth constant 1:3 perspective flare:
    #   Back edge y=43: x = 8..55  (meets backboard inner walls cleanly!)
    #   Front edge y=62: x = 2..61 (full 6px flare on EACH side -> unmistakable 3D top-down!)
    for y in range(43, 63):
        ins = (62 - y) // 3
        lx = 2 + ins
        rx = 61 - ins
        for x in range(lx, rx + 1):
            if y == 43:
                c = S3 if x > 14 else S2   # soft AO shadow along back wall!
            elif y == 44:
                c = S2 if x > 12 else S1
            elif y == 62:
                c = HI if x < 24 else C0 if x < 54 else S1
            elif y >= 59:
                c = C0 if x < 34 else S1
            else:
                c = S1 if x < 48 else S2
            put(x, y, c)
        # Smooth tonal AA along the 1:3 converging edges (zero jaggies!)
        rem = (62 - y) % 3
        put(lx, y, HI if rem == 0 else C0 if rem == 1 else S1)
        put(rx, y, S2 if rem == 0 else S3)

    # ---- Perspective-Projected Cutting / Assembly Mat (trapezoid y = 46..60) ----
    # Fill clean trapezoidal mat base first
    for y in range(46, 61):
        t = (y - 46) / 14.0
        mx0 = int(round(14 - 3.0 * t))
        mx1 = int(round(45 + 2.5 * t))
        for x in range(mx0, mx1 + 1):
            put(x, y, MATH if y == 46 else MATL if y in (49, 53, 57, 60) else MAT)
        put(mx0, y, B5); put(mx1, y, B5)
    # Crisp 1px unbroken converging perspective grid lines
    for k in range(1, 6):
        xt = int(round(14 + (45 - 14) * k / 6.0))
        xb = int(round(11 + (47.5 - 11) * k / 6.0))
        line(xt, 47, xb, 60, MATL)

    # ---- Elliptical Hologram Emitter Pad (steep top-down oval on mat) ----
    EX, EY = 29.0, 55.5
    for y in range(52, 60):
        for x in range(21, 38):
            d = ((x + 0.5 - EX) / 7.2) ** 2 + ((y + 0.5 - EY) / 2.8) ** 2
            if d <= 1.0:
                if d > 0.72:
                    put(x, y, B5)
                elif d > 0.45:
                    put(x, y, CYAN if y + 0.5 < EY + 0.8 else CYAN_DK)
                else:
                    put(x, y, SCR)
    # Bright emitter core center
    rect(28, 55, 29, 55, CYAN_LT)

    # ---- Floating Glowing Cyan 3D Wireframe Hologram (y = 33..54) ----
    # Soft translucent upward projection cone
    for y in range(36, 55):
        t = (55 - y) / 19.0
        half = 4.2 + t * 5.2
        for x in range(int(EX - half), int(EX + half) + 1):
            alpha = (0.16 - 0.07 * t) * (1.0 - 0.35 * abs(x + 0.5 - EX) / max(1.0, half))
            if alpha > 0.02:
                blend(x, y, CYAN, alpha)
    # Clean symmetrical 3D hexagonal/octagonal holo-part wireframe + inner core ring
    HCX, HCY = 29.0, 41.5
    for y in range(35, 49):
        for x in range(21, 38):
            dx = x + 0.5 - HCX
            dy = y + 0.5 - HCY
            # Outer crisp diamond-hexagon ring
            r_oct = max(abs(dx) * 0.92 + abs(dy) * 0.42, abs(dy) * 1.15)
            r_in  = math.hypot(dx * 0.9, dy * 1.05)
            if 5.2 <= r_oct <= 6.2:
                put(x, y, CYAN_LT if dy < 0 else CYAN)
            elif 2.0 <= r_in <= 3.0:
                put(x, y, CYAN_HI if (dx < 0 and dy < 0) else CYAN_LT if dy < 1 else CYAN)
    # Subtle horizontal holo scanline glints
    for sx, sy in ((26, 36), (32, 36), (35, 41), (23, 41)):
        put(sx, sy, CYAN_HI)

    # ---- Articulated Yellow-Gold Robotic Arm (mounted on back-right deck) ----
    # Steep top-down cylindrical turret base (cx=50.5, cy=48.5)
    for y in range(45, 53):
        for x in range(46, 56):
            in_top = in_ell(x, y, 50.5, 48.0, 4.4, 2.2)
            in_bot = in_ell(x, y, 50.5, 50.5, 4.4, 2.0)
            in_cyl = 48.0 <= y + 0.5 <= 50.5 and abs(x + 0.5 - 50.5) <= 4.4
            if in_top:
                put(x, y, HI if (x < 50 and y < 48) else S1 if x < 51 else S2)
            elif in_cyl or in_bot:
                put(x, y, B1 if x < 49 else S3 if x < 53 else B5)
    # Soft base shadow on deck
    rect(47, 53, 54, 53, S2)
    # Upper arm segment rising smoothly from turret to elbow (50,47 -> 52,38)
    for y in range(38, 48):
        u = (47 - y) / 9.0
        ax = int(round(50.0 + 2.0 * u))
        put(ax - 1, y, YEL_LT if y < 44 else YEL)
        put(ax, y, YEL)
        put(ax + 1, y, YEL_DK)
    # Cylindrical elbow joint with glowing pink indicator
    for y in range(36, 41):
        for x in range(50, 55):
            if math.hypot(x + 0.5 - 52.5, y + 0.5 - 38.5) <= 2.3:
                put(x, y, B4 if x < 52 else B5)
    put(52, 38, PINK_LT)
    # Smooth forearm reaching diagonally down-left over the hologram mat (51,38 -> 39,43)
    for i in range(13):
        u = i / 12.0
        fx = int(round(51 - 12 * u))
        fy = int(round(38 + 5 * u))
        put(fx, fy - 1, YEL_LT)
        put(fx, fy, YEL)
        put(fx, fy + 1, YEL_DK)
    # Wrist & precision gripper claws
    rect(37, 42, 40, 44, B5)
    put(38, 42, S1); put(39, 43, CYAN)
    put(37, 45, S1); put(36, 46, S2)
    put(40, 45, S2); put(41, 46, S3)

    # ---- Soldering Iron Station (left of mat: x = 5..10, y = 49..57) ----
    rect(5, 53, 9, 57, B5)
    rect(6, 53, 8, 54, B4)
    line(7, 53, 10, 50, B4)   # crisp dark handle contrasting against light steel deck
    put(9, 50, S3)
    put(10, 49, YEL_LT)
    put(6, 56, RED_LT)

    # ---- Small Parts Tray (front-right of deck: x = 48..58, y = 55..60) ----
    rect(48, 55, 58, 60, B5)
    rect(49, 56, 57, 59, B6)
    rect(49, 55, 57, 55, B4)
    for px_c, col in ((50, CYAN), (52, PINK_LT), (54, GREEN), (56, YEL_LT)):
        put(px_c, 57, col)
        put(px_c, 58, B4)

    # =========================================================================
    # 4. WORKTOP FRONT LIP + BOLD 2PX DIAGONAL HAZARD STRIPE (y = 63..66)
    # =========================================================================
    rect(2, 63, 61, 63, S3)
    rect(3, 63, 24, 63, S2)
    put(2, 63, S4); put(61, 63, S4)

    # Bold 2px uniform 3px-wide diagonal yellow-black hazard stripe (y = 64..65)
    for y in (64, 65):
        for x in range(3, 61):
            stripe = ((x + (y - 64)) // 3) % 2 == 0
            if stripe:
                put(x, y, YEL_LT if (y == 64 and x < 55) else YEL if x < 57 else YEL_DK)
            else:
                put(x, y, OUT)
    put(2, 64, S4); put(61, 64, S4)
    put(2, 65, OUT); put(61, 65, OUT)

    # =========================================================================
    # 5. LOWER WORKBENCH CABINET (tucked 1px under worktop overhang, y = 66..94)
    # =========================================================================
    # Cast shadow under worktop lip (y = 66..67)
    rect(3, 66, 60, 66, OUT)
    for y in range(67, 92):
        for x in range(3, 61):
            c = B1 if x == 3 else B2 if x < 54 else B3 if x < 60 else B4
            if y == 67:
                c = B4 if x < 56 else B5   # cast shadow from overhanging worktop!
            elif y == 91:
                c = B5
            put(x, y, c)

    # ---- Left Drawer Stack (x = 5..19, y = 69..90): 3 machined drawers ----
    for y0 in (69, 76, 83):
        rect(5, y0, 19, y0 + 6, B5)
        rect(6, y0 + 1, 18, y0 + 5, B15 if y0 == 69 else B2)
        rect(6, y0 + 1, 18, y0 + 1, B0 if y0 == 69 else B1)  # top bevel highlight
        rect(18, y0 + 1, 18, y0 + 5, B4)                     # right edge shade
        # Brushed steel recessed handle
        rect(10, y0 + 3, 14, y0 + 3, HI)
        rect(10, y0 + 4, 14, y0 + 4, B5)
    # Iconic neon pink sticker on top drawer
    rect(6, 71, 8, 73, PINK)
    put(6, 71, PINK_LT)

    # ---- Center Open Bay + Cyberpunk Dual-Fan PC Tower (x = 21..42, y = 69..90) ----
    rect(21, 69, 42, 90, B6)
    rect(21, 69, 42, 70, OUT)   # deep top bay shadow
    # Subtle perspective inner bay walls
    for y in range(70, 90):
        put(21, y, B5); put(42, y, B5)
    # Sleek PC tower chassis (x = 24..36, y = 71..90)
    rect(24, 71, 36, 90, B5)
    rect(25, 71, 35, 71, B15)   # subtle top lit edge of tower
    rect(25, 72, 35, 89, SCR)
    # Dual crisp symmetrical 7x7 illuminated cooling fans (top cyan, bottom pink)
    fan_ring = [
        (-1, -3), (0, -3), (1, -3),
        (-2, -2), (2, -2),
        (-3, -1), (3, -1),
        (-3, 0),  (3, 0),
        (-3, 1),  (3, 1),
        (-2, 2),  (2, 2),
        (-1, 3),  (0, 3),  (1, 3),
    ]
    for fcx, fcy, fc_mid, fc_lt in ((30, 76, CYAN, CYAN_LT), (30, 84, PINK, PINK_LT)):
        for dy in range(-2, 3):
            for dx in range(-2, 3):
                put(fcx + dx, fcy + dy, B6)
        for dx, dy in fan_ring:
            put(fcx + dx, fcy + dy, fc_lt if dy < 0 else fc_mid)
        put(fcx, fcy, S1)
        put(fcx - 1, fcy - 1, B5); put(fcx + 1, fcy + 1, B5)
    # Soft colored glow cast onto inner right bay wall + tidy cables
    for y in range(73, 81, 2):
        blend(37, y, CYAN, 0.30); blend(38, y, CYAN, 0.14)
    for y in range(81, 89, 2):
        blend(37, y, PINK, 0.30); blend(38, y, PINK, 0.14)
    line(36, 74, 41, 71, B4)
    line(36, 77, 41, 74, PINK_DK)

    # ---- Right Vented Power Module + Diagnostic Strip (x = 44..58, y = 69..90) ----
    rect(44, 69, 58, 90, B5)
    rect(45, 70, 57, 89, B2)
    rect(45, 70, 57, 70, B1)
    rect(57, 70, 57, 89, B4)
    for y in range(72, 83, 2):
        rect(46, y, 56, y, B5)
        rect(46, y + 1, 56, y + 1, B3)
    # Recessed diagnostic LED bar
    rect(46, 85, 56, 88, B6)
    rect(47, 86, 55, 87, SCR)
    for x, c in ((47, CYAN_LT), (49, CYAN), (51, CYAN), (53, YEL_LT), (55, RED_LT)):
        put(x, 86, c)

    # ---- Two Wide Recessed Rubber Feet (y = 92..94) ----
    for fx0, fx1 in ((5, 11), (52, 58)):
        rect(fx0, 92, fx1, 94, S5)
        rect(fx0 + 1, 92, fx1 - 1, 92, S4)
        put(fx0 + 1, 92, S3)

    # =========================================================================
    # 6. CRISP SINGLE-PIXEL #292234 OUTER SILHOUETTE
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
    # 7. SOLID 4x6 GRID OCCUPANCY CHECK (alpha=2 at any empty 16x16 cell center)
    # =========================================================================
    for cy in range(6):
        for cx in range(4):
            mx, my = cx * 16 + 8, cy * 16 + 8
            if p[mx, my][3] == 0:
                p[mx, my] = (0, 0, 0, 2)

    return img


def main():
    out, preview = sys.argv[1], sys.argv[2]
    refs = sys.argv[3:]
    img = draw_bench()
    img.save(out)

    tiles = [('NEW bench (4x6)', img)]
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
