# Atomic Vapour Laser Isotope Separator (AVLIS) — 5x3 cells (80x48)
# Steep ~42-deg 1-point top-down perspective matching vce_still_water, vce_fermenter,
# vce_hplc, and vce_electrolyzer: clean constant-slope perspective lines, smooth pixel-art
# anti-aliasing (no downscale noise or jaggies), soft tonal internal shading, and a crisp
# #292234 outer silhouette.
# usage: python draw_avlis.py OUT_PNG PREVIEW_PNG [REFERENCE_PNG ...]
import math
import sys
from PIL import Image, ImageDraw

W, H = 80, 48

# Palette harmonized directly with the mod's redrawn machines
OUT = (0x29, 0x22, 0x34)  # universal dark purple-black silhouette

# Warm steel / light deck ramp (fermenter + hplc)
HI  = (0xd5, 0xd2, 0xb8)  # warm cream specular
C0  = (0xc4, 0xc4, 0xb0)  # lit top surface
S1  = (0xa8, 0xae, 0xa5)  # light steel / bench deck
S2  = (0x88, 0x94, 0x8a)  # mid steel / deck shadow
S3  = (0x5f, 0x68, 0x68)  # shaded steel
S4  = (0x44, 0x46, 0x4c)  # deep steel shadow
S5  = (0x2d, 0x2c, 0x35)  # deepest recess / feet

# Cool blue-slate & lavender-plum chassis ramp (hplc + electrolyzer + still)
B0  = (0x92, 0xa4, 0xae)  # bright cool steel highlight
B1  = (0x80, 0x92, 0x9b)  # cool blue-slate light
B15 = (0x5c, 0x7b, 0x91)  # rich blue-steel mid (chamber & laser body)
B16 = (0x45, 0x60, 0x78)  # deep blue-steel shadow
B2  = (0x77, 0x70, 0x81)  # lavender-slate lower chassis
B3  = (0x6b, 0x52, 0x69)  # warm plum pipe / shadow
B3L = (0x87, 0x6f, 0x86)  # warm plum pipe highlight
B3D = (0x4e, 0x3b, 0x52)  # warm plum pipe underside
B4  = (0x44, 0x50, 0x56)  # dark blue-slate bevel
B5  = (0x36, 0x3f, 0x4a)  # deep bezel / panel recess

# Teal / cyan optical glass & displays
SCR = (0x22, 0x2e, 0x38)
T0  = (0x1b, 0x4e, 0x61)
T1  = (0x31, 0x66, 0x69)
T2  = (0x45, 0x91, 0x8b)
T3  = (0x67, 0xaa, 0xa5)
T4  = (0x8a, 0xbf, 0xbb)
T5  = (0xcb, 0xdb, 0xfc)

# Accents, glowing plasma & laser beam
RED_DK  = (0x64, 0x26, 0x33)
RED     = (0xac, 0x32, 0x32)
RED_LT  = (0xd9, 0x57, 0x63)
BLUE_DK = (0x30, 0x3f, 0x7a)
BLUE    = (0x4b, 0x69, 0xbd)
BLUE_LT = (0x63, 0x9b, 0xff)
YEL_DK  = (0x9c, 0x6f, 0x2e)
YEL     = (0xe2, 0xb0, 0x4b)
YEL_LT  = (0xf2, 0xdb, 0x68)
GREEN   = (0x6a, 0xbe, 0x30)

BEAM_CORE = (0xfc, 0xf2, 0xc8)
BEAM_HOT  = (0xf5, 0xa8, 0x52)
BEAM_MID  = (0xd9, 0x66, 0x4a)
VAPOR_HI  = (0xe8, 0x72, 0x4a)
VAPOR_MID = (0xc2, 0x46, 0x58)
VAPOR_LO  = (0x75, 0x32, 0x56)


def draw_avlis():
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    p = img.load()

    def put(x, y, c):
        if 0 <= x < W and 0 <= y < H:
            p[x, y] = c + (255,)

    def get(x, y):
        if 0 <= x < W and 0 <= y < H:
            return p[x, y]
        return (0, 0, 0, 0)

    def rect(x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                put(x, y, c)

    def in_ell(x, y, cx, cy, rx, ry):
        return ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1.0

    # =========================================================================
    # 1. STEEP 1-POINT TOP-DOWN TRAPEZOIDAL BENCH PLATFORM (y = 24..46)
    # =========================================================================
    # Constant-slope 1:2 perspective taper on BOTH sides:
    #   Back edge y=24: x = 10..69
    #   Front edge y=40: x = 2..77  (exact 0.5 px horizontal per 1 px vertical -> silky smooth!)
    for y in range(24, 41):
        inset = (40 - y) // 2
        lx = 2 + inset
        rx = 77 - inset
        for x in range(lx, rx + 1):
            # Smooth front-to-back tonal lighting across the deep top deck
            if y == 24:
                c = HI if x < 50 else C0
            elif y == 40:
                c = HI if x < 24 else C0 if x < 64 else S1
            elif y >= 38:
                c = C0 if x < 34 else S1
            else:
                c = S1 if x < 60 else S2
            put(x, y, c)
        # Clean tonal inner anti-aliasing on the 1:2 slanted side edges (no jaggies!)
        if (40 - y) % 2 == 1:
            put(lx, y, C0)
            put(rx, y, S3)
        else:
            put(lx, y, HI)
            put(rx, y, S2)

    # Front lip bevel & dark recess line (y = 41)
    rect(2, 41, 77, 41, S3)
    rect(3, 41, 24, 41, S2)
    put(2, 41, S4); put(77, 41, S4)

    # Bold 2px uniform 3px-wide diagonal hazard stripes on left & right (y = 42..43)
    for y in (42, 43):
        for x in range(3, 77):
            stripe = ((x + (y - 42)) // 3) % 2 == 0
            if stripe:
                put(x, y, YEL_LT if (y == 42 and x < 72) else YEL if x < 74 else YEL_DK)
            else:
                put(x, y, OUT)
    put(2, 42, S4); put(77, 42, S4)
    put(2, 43, OUT); put(77, 43, OUT)

    # Dark underside beam (y = 44) & two crisp recessed rubber feet (y = 45..46)
    rect(4, 44, 75, 44, OUT)
    for fx0, fx1 in ((7, 13), (66, 72)):
        rect(fx0, 45, fx1, 46, S5)
        rect(fx0 + 1, 45, fx1 - 1, 45, S4)
        put(fx0 + 1, 45, S3)

    # Center recessed oscilloscope console cut cleanly into the bench front (x = 31..48, y = 38..44)
    # Beveled trapezoidal frame integrating smoothly with the deck
    for y in range(38, 45):
        ins = 1 if y == 38 else 0
        for x in range(31 + ins, 49 - ins):
            if y == 38:
                put(x, y, HI if x < 44 else C0)
            elif y == 44:
                put(x, y, S4)
            else:
                put(x, y, C0 if x < 43 else S1 if x < 47 else S2)
        if y >= 39:
            put(31, y, S3)
            put(48, y, S3)
    # Soft deck bezel AA at top corners of console housing
    put(31, 38, S2); put(48, 38, S2)
    # Recessed oscilloscope screen (x = 33..42, y = 39..43)
    rect(33, 39, 42, 43, B5)
    rect(34, 40, 41, 42, SCR)
    # Crisp 1px baseline + twin cyan & orange-gold spectrum peaks
    for x in range(34, 42):
        put(x, 42, T0)
    for wx, wy, wc in (
        (34, 42, T2), (35, 41, T3), (36, 40, T4), (37, 41, T2),
        (38, 42, BEAM_MID), (39, 41, BEAM_HOT), (40, 40, BEAM_CORE), (41, 41, BEAM_HOT),
    ):
        put(wx, wy, wc)
    # Clean status LEDs & micro-switch to right of oscilloscope (x = 44..47)
    put(44, 40, GREEN); put(46, 40, RED_LT)
    put(44, 41, B5);    put(46, 41, T4)
    rect(44, 43, 46, 43, B5)

    # =========================================================================
    # 2. OVERHEAD ARCHED INDUSTRIAL PIPE (silky-smooth 3px arc, zero jaggies!)
    # =========================================================================
    # Smooth centerline curve from laser top (x=24, y=13) up to arch (y=5) over to chamber (x=47, y=16)
    arch_samples = []
    # Vertical rise from (23.5, 13) to (23.5, 8)
    for t in range(16):
        arch_samples.append((23.5, 13.0 - 5.0 * t / 15.0))
    # Top-left quarter arc: center (27.5, 8.0), r = 4.0, angle pi -> pi/2
    for t in range(20):
        ang = math.pi - (math.pi / 2.0) * (t / 19.0)
        arch_samples.append((27.5 + 4.0 * math.cos(ang), 8.5 - 3.5 * math.sin(ang)))
    # Horizontal top run: x = 27.5 .. 38.5, y = 5.0
    for t in range(25):
        arch_samples.append((27.5 + 11.0 * t / 24.0, 5.0))
    # Top-right smooth curve down into chamber back: center (38.5, 9.5) -> (44.0, 14.5)
    for t in range(24):
        ang = math.pi / 2.0 - (math.pi / 2.0) * (t / 23.0)
        arch_samples.append((38.5 + 5.5 * math.cos(ang), 9.5 - 4.5 * math.sin(ang)))
    # Lower bend entering chamber side: (44.0, 9.5) -> (47.5, 16.5)
    for t in range(20):
        u = t / 19.0
        arch_samples.append((44.0 + 3.5 * (u ** 1.3), 9.5 + 7.0 * u))

    # Paint pipe with exact signed distance for smooth constant 3px width + clean top highlight!
    for y in range(2, 20):
        for x in range(20, 50):
            best_d = 99.0
            best_dy = 0.0
            for sx, sy in arch_samples:
                dx = (x + 0.5) - sx
                dy = (y + 0.5) - sy
                d = math.hypot(dx, dy)
                if d < best_d:
                    best_d = d
                    best_dy = dy
            if best_d <= 1.55:
                if best_dy < -0.35:
                    put(x, y, B1 if y <= 5 else B3L)
                elif best_dy < 0.55:
                    put(x, y, B3)
                else:
                    put(x, y, B3D)
            elif best_d <= 2.35:
                put(x, y, OUT)

    # Pipe mounting flange collar on back of laser roof
    rect(22, 11, 25, 11, S4)
    put(23, 11, S1); put(24, 11, S2)

    # =========================================================================
    # 3. LEFT UNIT: 1-POINT PERSPECTIVE LASER EMITTER BOX (x = 7..31, y = 11..35)
    # =========================================================================
    # Soft contact shadow on bench deck under laser housing
    rect(8, 35, 31, 36, S2)
    rect(9, 35, 29, 35, S3)

    # Top face (steep 1-point trapezoid, y = 12..19):
    #   Back edge y=12: x = 12..30 (exact 1:2 slant on left! right edge vertical/slightly slanted)
    #   Front edge y=19: x = 8..27
    for y in range(12, 20):
        lx = 8 + (19 - y) // 2
        rx = 27 + (19 - y) // 2 - (1 if y <= 14 else 0)
        for x in range(lx, rx + 1):
            if y == 12:
                c = HI if x < 24 else C0
            elif y == 19:
                c = HI if x < 22 else C0
            else:
                c = C0 if x < 24 else S1
            put(x, y, c)
        # Smooth tonal AA on left slanted edge
        if (19 - y) % 2 == 1:
            put(lx, y, C0)

    # Recessed top cooling louver on top face (follows perspective slant!)
    for y in range(14, 18):
        ins = (17 - y) // 2
        for x in range(12 + ins, 18 + ins):
            put(x, y, B4 if y % 2 == 0 else B5)
        put(11 + ins, y, S2)
        put(18 + ins, y, HI if y == 17 else S1)

    # Glowing amber warning beacon on top-right of laser roof (x = 22..25, y = 12..16)
    rect(22, 16, 25, 17, S4)
    put(23, 16, S2); put(24, 16, S3)
    rect(23, 13, 24, 15, YEL)
    put(23, 13, YEL_LT); put(23, 14, BEAM_CORE); put(24, 15, YEL_DK)
    put(22, 14, YEL_DK); put(25, 14, YEL_DK)
    put(22, 15, B4);     put(25, 15, S4)

    # Inner right receding side face of laser box (visible in 1-point perspective! x = 28..30, y = 13..34)
    for y in range(13, 35):
        # Top edge follows roof right edge, bottom edge recedes upward 1:2 from (28,34) to (30,30)
        rx_top = 27 + max(0, (19 - y) // 2)
        rx_bot = 30 if y <= 30 else 30 - (y - 30) // 2
        if y >= 20:
            for x in range(28, rx_bot + 1):
                put(x, y, B4 if x == 28 else B5 if x == 29 else S5)
        else:
            for x in range(rx_top + 1, 31):
                put(x, y, B4 if x == rx_top + 1 else B5)

    # Front face of laser housing (x = 8..27, y = 20..34)
    # Soft tonal top seam (NOT harsh black!)
    rect(8, 20, 27, 20, B1)
    # Upper blue-steel optical section (y = 21..28)
    for y in range(21, 29):
        for x in range(8, 28):
            c = B0 if x == 8 else B1 if x <= 10 else B15 if x <= 25 else B16
            if y == 28:
                c = B4 if x > 9 else B15
            put(x, y, c)
    # Left small cyan readout screen (x = 10..14, y = 23..26)
    rect(10, 23, 14, 26, B5)
    rect(11, 24, 13, 25, T1)
    put(11, 24, T4); put(12, 24, T3); put(13, 24, T2)
    put(11, 25, T2); put(12, 25, T2)

    # Glowing horizontal laser resonator window (x = 17..26, y = 23..26)
    rect(17, 23, 26, 26, B5)
    rect(18, 24, 25, 25, SCR)
    rect(18, 24, 25, 24, BEAM_CORE)
    rect(18, 25, 25, 25, BEAM_HOT)
    put(18, 24, BEAM_HOT); put(25, 25, BEAM_MID)

    # Lower lavender-slate power supply section (y = 29..34)
    for y in range(29, 35):
        for x in range(8, 28):
            c = S1 if x == 8 else B2 if x <= 25 else B3
            if y == 29:
                c = B1 if x <= 24 else B2
            elif y == 34:
                c = B3D if x > 9 else B3
            put(x, y, c)
    # Two clean recessed cooling slots on lower-right
    rect(19, 31, 25, 31, B5)
    rect(19, 33, 25, 33, B5)
    # Two tiny clean status LEDs on lower-left
    put(10, 32, GREEN); put(12, 32, RED_LT)
    # Subtle dark rubber feet under laser housing (sitting on top deck!)
    rect(9, 35, 12, 35, S5)
    rect(23, 35, 26, 35, S5)

    # =========================================================================
    # 4. ARMORED GLASS OPTICAL BEAM BRIDGE (x = 28..49, y = 21..27)
    # =========================================================================
    # Soft cast shadow of beam tube directly onto the top deck below!
    rect(31, 31, 46, 32, S2)

    # Continuous glass sleeve with glowing horizontal laser core
    for x in range(29, 49):
        put(x, 21, B5)
        put(x, 22, T2 if x < 45 else T1)
        put(x, 23, T4 if 33 <= x <= 43 else T3)     # smooth continuous glass highlight!
        put(x, 24, BEAM_CORE)                        # razor-sharp continuous laser beam!
        put(x, 25, BEAM_HOT)
        put(x, 26, T1 if x < 45 else T0)
        put(x, 27, B5)

    # Two chunky bolted steel coupling flanges (x = 31..32 and x = 44..45)
    for fx in (31, 44):
        rect(fx, 20, fx + 1, 28, B5)
        put(fx, 20, S2); put(fx + 1, 20, S3)
        put(fx, 21, HI); put(fx + 1, 21, S1)
        put(fx, 22, S1); put(fx + 1, 22, B1)
        put(fx, 23, B0); put(fx + 1, 23, S2)
        put(fx, 24, BEAM_CORE); put(fx + 1, 24, BEAM_HOT)
        put(fx, 25, S2); put(fx + 1, 25, S3)
        put(fx, 26, S3); put(fx + 1, 26, B4)
        put(fx, 27, S4); put(fx + 1, 27, B5)
        put(fx, 28, OUT); put(fx + 1, 28, OUT)

    # =========================================================================
    # 5. RIGHT UNIT: STEEP TOP-DOWN VACUUM IONIZATION CHAMBER (CX=58.5)
    # =========================================================================
    CX, RX = 58.5, 11.2
    TOP_Y, TOP_RY = 14.5, 5.4     # steep ~0.48 aspect ratio matching still_water!
    BOT_Y, BOT_RY = 31.0, 5.2
    x0, x1 = int(CX - RX), int(CX + RX)

    # Soft elliptical contact shadow on the deep bench deck around cylinder base
    for y in range(29, 38):
        for x in range(x0 - 2, x1 + 3):
            if in_ell(x, y, CX + 0.5, BOT_Y + 1.0, RX + 1.5, BOT_RY + 0.8):
                if get(x, y)[3] > 0:
                    put(x, y, S2 if y >= 35 else S3)

    # Smooth curved cylindrical body + base flange
    def chamber_shade(x):
        u = (x + 0.5 - (CX - RX)) / (2.0 * RX)
        if u < 0.08:   return B15
        elif u < 0.16: return B0
        elif u < 0.26: return HI
        elif u < 0.38: return S1
        elif u < 0.54: return B1
        elif u < 0.72: return B15
        elif u < 0.86: return B16
        elif u < 0.94: return B4
        else:          return B16

    for x in range(x0, x1 + 1):
        for y in range(13, 38):
            in_wall = TOP_Y <= y + 0.5 <= BOT_Y and abs(x + 0.5 - CX) <= RX - 0.8
            in_base = in_ell(x, y, CX, BOT_Y, RX, BOT_RY) and y + 0.5 > BOT_Y - 0.5
            if in_wall:
                put(x, y, chamber_shade(x))
            elif in_base:
                # Curved lower base collar ring (clean lip around bottom)
                inner_b = in_ell(x, y, CX, BOT_Y - 0.8, RX - 1.5, BOT_RY - 1.2)
                if inner_b:
                    put(x, y, chamber_shade(x))
                else:
                    # Grounded lower base collar + crisp bottom rim separating cylinder from deck
                    outer_edge = not in_ell(x, y + 1, CX, BOT_Y, RX, BOT_RY)
                    u = (x + 0.5 - (CX - RX)) / (2.0 * RX)
                    if outer_edge:
                        c = B5 if u > 0.25 else B4
                    else:
                        c = S1 if u < 0.28 else B1 if u < 0.52 else S3 if u < 0.80 else B5
                    put(x, y, c)

    # Subtle curved upper rim shadow right underneath overhanging top lid
    for x in range(x0 + 1, x1):
        dx = (x + 0.5 - CX) / (RX - 0.8)
        if abs(dx) <= 1.0:
            sy = int(round(TOP_Y + math.sqrt(max(0.0, 1.0 - dx * dx)) * TOP_RY)) + 1
            put(x, sy, B5)

    # Steep elliptical bolted top lid (wide 1:2 oval seen from above!)
    for y in range(8, 22):
        for x in range(x0 - 1, x1 + 2):
            if in_ell(x, y, CX, TOP_Y, RX + 0.4, TOP_RY):
                in_rim = in_ell(x, y, CX, TOP_Y + 0.2, RX - 1.8, TOP_RY - 1.2)
                in_dish = in_ell(x, y, CX, TOP_Y + 0.3, RX - 3.2, TOP_RY - 2.0)
                if not in_rim:
                    # Wide bright bolted flange rim
                    c = HI if (y + 0.5 < TOP_Y and x < CX + 3) else C0 if x < CX + 2 else S1 if y + 0.5 < TOP_Y + 2 else S2
                    put(x, y, c)
                elif not in_dish:
                    # Recessed inner bevel ring (creates unmistakable 3D depth!)
                    put(x, y, B4 if y + 0.5 < TOP_Y else S1)
                else:
                    # Smooth recessed cool steel lid center
                    put(x, y, B1 if x < CX + 1 else B15)
    # Smooth overhanging lid thickness (1px darker bevel under front curve of lid)
    for x in range(x0 - 1, x1 + 2):
        for y in range(int(TOP_Y), int(TOP_Y + TOP_RY) + 2):
            if in_ell(x, y, CX, TOP_Y, RX + 0.4, TOP_RY) and not in_ell(x, y + 1, CX, TOP_Y, RX + 0.4, TOP_RY):
                put(x, y + 1, S3 if x < CX else S4)

    # Symmetrical bolts around the wide elliptical top flange
    for ang_deg in range(0, 360, 45):
        rad = math.radians(ang_deg)
        bx = int(round(CX + (RX - 0.7) * math.cos(rad) - 0.5))
        by = int(round(TOP_Y + (TOP_RY - 0.6) * math.sin(rad) - 0.5))
        put(bx, by, S3 if ang_deg in (45, 90, 135) else S4 if ang_deg == 0 else S2)

    # =========================================================================
    # 6. CIRCULAR BOLTED OBSERVATION PORTHOLE (CX=58.5, PY=26.0, R=5.3)
    # =========================================================================
    PX, PY, R = 58.5, 26.0, 5.3
    for y in range(20, 33):
        for x in range(52, 66):
            d = math.hypot(x + 0.5 - PX, y + 0.5 - PY)
            if d > R + 0.7:
                continue
            if d > R - 0.15:
                ang = (x + 0.5 - PX) + (y + 0.5 - PY)
                put(x, y, B4 if ang < 0 else B5)
            elif d > R - 1.35:
                ang = (x + 0.5 - PX) + (y + 0.5 - PY)
                put(x, y, HI if ang < -3.8 else S1 if ang < -0.6 else B1 if ang < 2.2 else S3 if ang < 4.5 else S4)
            elif d > R - 2.0:
                put(x, y, SCR)
            else:
                dx = x + 0.5 - PX
                dy = y + 0.5 - PY
                # Dark vacuum edges with glowing violet-crimson-amber plasma & crisp laser beam at y=25
                if y == 25 and abs(dx) < 3.0:
                    put(x, y, BEAM_CORE if abs(dx) < 2.0 else BEAM_HOT)
                elif y == 26 and abs(dx) < 2.6:
                    put(x, y, BEAM_HOT if abs(dx) < 1.6 else VAPOR_HI)
                elif (dx * dx * 0.9 + (dy - 0.6) ** 2) < 5.2:
                    put(x, y, VAPOR_HI if dy > 0.2 and abs(dx) < 1.3 else VAPOR_MID)
                elif (dx * dx + dy * dy) < 8.5:
                    put(x, y, VAPOR_LO)
                else:
                    put(x, y, SCR)
    # Crisp 2px icy glass reflection in upper-left of porthole
    put(56, 23, T5); put(57, 23, T4)
    # 4 subtle symmetrical bezel bolts
    for bx, by in ((55, 22), (61, 22), (55, 29), (61, 29)):
        put(bx, by, C0 if by < 26 else B5)

    # =========================================================================
    # 7. SYMMETRICAL RED & BLUE HV COLLECTOR TERMINALS ON LID
    # =========================================================================
    for tx, c_lt, c_mid, c_dk in (
        (53, RED_LT, RED, RED_DK),
        (63, BLUE_LT, BLUE, BLUE_DK),
    ):
        # Elliptical mounting collar on lid (y = 13..14)
        rect(tx - 1, 13, tx + 2, 14, S3)
        put(tx, 13, HI); put(tx + 1, 13, S1)
        put(tx - 1, 14, B5); put(tx + 2, 14, B5)
        # Clean porcelain insulator shaft (y = 11..13)
        put(tx, 12, HI); put(tx + 1, 12, S1)
        put(tx, 11, S1); put(tx + 1, 11, S2)
        # Crisp rounded 3/4 colored terminal cap (y = 8..10)
        put(tx, 8, c_lt);  put(tx + 1, 8, c_mid)
        put(tx, 9, c_lt);  put(tx + 1, 9, c_mid)
        put(tx, 10, c_mid); put(tx + 1, 10, c_dk)
        # Soft dark base collar separating cap & shaft
        put(tx - 1, 9, OUT);  put(tx + 2, 9, OUT)
        put(tx - 1, 10, OUT); put(tx + 2, 10, OUT)
        put(tx, 7, OUT);      put(tx + 1, 7, OUT)

    # =========================================================================
    # 8. CRISP SINGLE-PIXEL #292234 OUTER SILHOUETTE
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
    # 9. SOLID 5x3 GRID OCCUPANCY (alpha=2 filler at any empty 16x16 cell center)
    # =========================================================================
    for cy in range(3):
        for cx in range(5):
            mx, my = cx * 16 + 8, cy * 16 + 8
            if p[mx, my][3] == 0:
                p[mx, my] = (0, 0, 0, 2)

    return img


def main():
    out, preview = sys.argv[1], sys.argv[2]
    refs = sys.argv[3:]
    img = draw_avlis()
    img.save(out)

    tiles = [('SMOOTH 5x3 (80x48)', img)]
    for r in refs:
        lbl = r.split('/')[-1].replace('vce_', '').replace('.png', '')
        tiles.append((lbl, Image.open(r).convert('RGBA')))

    S = 6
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
