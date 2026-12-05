using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

class DrawBlueprints {
    const int W = 268;
    const int H = 148;

    static Color C(int r, int g, int b, int a = 255) { return Color.FromArgb(a, r, g, b); }

    static readonly Color BG       = C(0x18, 0x1e, 0x26);
    static readonly Color GRID     = C(0x20, 0x28, 0x33);
    static readonly Color GRID_MAJ = C(0x28, 0x33, 0x40);
    static readonly Color BORDER   = C(0x3a, 0x46, 0x54);
    static readonly Color BORDER_DK= C(0x10, 0x14, 0x1a);

    static readonly Color SHELL_BG = C(0x25, 0x2e, 0x38);
    static readonly Color SHELL_HI = C(0x52, 0x62, 0x72);
    static readonly Color SHELL_LN = C(0x41, 0x4f, 0x5d);
    static readonly Color SHELL_DK = C(0x14, 0x19, 0x20);

    static readonly Color LAYER1   = C(0x2a, 0x34, 0x38); // tamper olive-slate
    static readonly Color LAYER1_LN= C(0x63, 0x7c, 0x70);
    static readonly Color LAYER2   = C(0x1e, 0x30, 0x3a); // fusion / lens tint
    static readonly Color LAYER2_LN= C(0x4d, 0x9c, 0xa8);
    static readonly Color LAYER3   = C(0x2c, 0x29, 0x20); // core / sparkplug gold-slate
    static readonly Color LAYER3_LN= C(0xc8, 0xa2, 0x4c);

    static readonly Color CYAN     = C(0x67, 0xc8, 0xd0);
    static readonly Color CYAN_DIM = C(0x35, 0x6c, 0x76);
    static readonly Color GOLD     = C(0xe2, 0xb0, 0x4b);
    static readonly Color GOLD_DIM = C(0x88, 0x68, 0x2c);
    static readonly Color MAG      = C(0xd9, 0x5b, 0x96);
    static readonly Color MAG_DIM  = C(0x78, 0x36, 0x58);

    static void SetPx(Bitmap b, int x, int y, Color c) {
        if (x >= 0 && x < b.Width && y >= 0 && y < b.Height) b.SetPixel(x, y, c);
    }

    static void HLine(Bitmap b, int x0, int x1, int y, Color c, int dash = 0) {
        if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
        for (int x = x0; x <= x1; x++) {
            if (dash > 0 && ((x / dash) % 2 == 1)) continue;
            SetPx(b, x, y, c);
        }
    }

    static void VLine(Bitmap b, int x, int y0, int y1, Color c, int dash = 0) {
        if (y0 > y1) { int t = y0; y0 = y1; y1 = t; }
        for (int y = y0; y <= y1; y++) {
            if (dash > 0 && ((y / dash) % 2 == 1)) continue;
            SetPx(b, x, y, c);
        }
    }

    static void FillRect(Bitmap b, int x0, int y0, int w, int h, Color c) {
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                SetPx(b, x, y, c);
    }

    static void StrokeRect(Bitmap b, int x0, int y0, int w, int h, Color c, int dash = 0) {
        HLine(b, x0, x0 + w - 1, y0, c, dash);
        HLine(b, x0, x0 + w - 1, y0 + h - 1, c, dash);
        VLine(b, x0, y0, y0 + h - 1, c, dash);
        VLine(b, x0 + w - 1, y0, y0 + h - 1, c, dash);
    }

    static void FillCircle(Bitmap b, float cx, float cy, float r, Color c) {
        int x0 = (int)Math.Floor(cx - r), x1 = (int)Math.Ceiling(cx + r);
        int y0 = (int)Math.Floor(cy - r), y1 = (int)Math.Ceiling(cy + r);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++) {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy <= r * r) SetPx(b, x, y, c);
            }
    }

    static void StrokeCircle(Bitmap b, float cx, float cy, float r, Color c, bool dashed = false) {
        int x0 = (int)Math.Floor(cx - r - 1), x1 = (int)Math.Ceiling(cx + r + 1);
        int y0 = (int)Math.Floor(cy - r - 1), y1 = (int)Math.Ceiling(cy + r + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++) {
                float dx = x - cx, dy = y - cy;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (Math.Abs(d - r) <= 0.65f) {
                    if (dashed) {
                        double ang = Math.Atan2(dy, dx);
                        if (((int)Math.Floor((ang + Math.PI) * 10.0) % 2) == 1) continue;
                    }
                    SetPx(b, x, y, c);
                }
            }
    }

    static void DrawArrowRight(Bitmap b, int x, int y, Color c) {
        SetPx(b, x, y - 2, c);
        SetPx(b, x + 1, y - 1, c);
        SetPx(b, x + 2, y, c);
        SetPx(b, x + 1, y + 1, c);
        SetPx(b, x, y + 2, c);
    }

    static void DrawArrowDown(Bitmap b, int x, int y, Color c) {
        SetPx(b, x - 2, y, c);
        SetPx(b, x - 1, y + 1, c);
        SetPx(b, x, y + 2, c);
        SetPx(b, x + 1, y + 1, c);
        SetPx(b, x + 2, y, c);
    }

    static Bitmap MakeBase() {
        var b = new Bitmap(W, H, PixelFormat.Format32bppArgb);
        for (int y = 0; y < H; y++) {
            for (int x = 0; x < W; x++) {
                if (x == 0 || y == 0 || x == W - 1 || y == H - 1) {
                    b.SetPixel(x, y, BORDER_DK);
                } else if (x == 1 || y == 1 || x == W - 2 || y == H - 2) {
                    b.SetPixel(x, y, BORDER);
                } else if (x % 32 == 0 || y % 32 == 0) {
                    b.SetPixel(x, y, GRID_MAJ);
                } else if (x % 16 == 0 || y % 16 == 0) {
                    b.SetPixel(x, y, GRID);
                } else {
                    b.SetPixel(x, y, BG);
                }
            }
        }
        // Subtle corner blueprint ticks
        HLine(b, 4, 9, 4, CYAN_DIM); VLine(b, 4, 4, 9, CYAN_DIM);
        HLine(b, W - 10, W - 5, 4, CYAN_DIM); VLine(b, W - 5, 4, 9, CYAN_DIM);
        HLine(b, 4, 9, H - 5, CYAN_DIM); VLine(b, 4, H - 10, H - 5, CYAN_DIM);
        HLine(b, W - 10, W - 5, H - 5, CYAN_DIM); VLine(b, W - 5, H - 10, H - 5, CYAN_DIM);
        return b;
    }

    // 1. Gun-type cutaway blueprint (268x148)
    static Bitmap DrawGun() {
        var b = MakeBase();
        // Outer horizontal cylindrical bomb casing (x=10..256, y=14..134)
        for (int y = 16; y <= 132; y++) {
            int xStart = 10;
            int xEnd = 236;
            // Rounded nosecone on right
            if (y >= 16 && y <= 132) {
                double dy = (y - 74.0) / 58.0;
                if (Math.Abs(dy) <= 1.0) {
                    xEnd = 234 + (int)Math.Round(26.0 * Math.Sqrt(1.0 - dy * dy));
                }
            }
            for (int x = xStart; x <= xEnd; x++) {
                bool edge = (y == 16 || y == 132 || x == xStart || x >= xEnd - 1);
                if (edge) SetPx(b, x, y, SHELL_HI);
                else if (y == 17 || y == 131 || x == xStart + 1) SetPx(b, x, y, SHELL_LN);
                else SetPx(b, x, y, SHELL_BG);
            }
        }
        // Tail fin stubs on left
        StrokeRect(b, 4, 18, 7, 22, SHELL_HI);
        StrokeRect(b, 4, 108, 7, 22, SHELL_HI);

        // Propellant bay inner frame (around grid at 16,34 size 96x80)
        FillRect(b, 14, 32, 100, 84, C(0x1d, 0x22, 0x2a));
        StrokeRect(b, 14, 32, 100, 84, GOLD_DIM);

        // Heavy gun barrel tube connecting Propellant -> Slug (122,58) -> Target (192,58)
        FillRect(b, 114, 62, 78, 24, C(0x2e, 0x38, 0x44));
        HLine(b, 114, 192, 62, SHELL_HI);
        HLine(b, 114, 192, 63, CYAN_DIM);
        HLine(b, 114, 192, 84, CYAN_DIM);
        HLine(b, 114, 192, 85, SHELL_HI);
        // Barrel flanges
        FillRect(b, 158, 58, 4, 32, SHELL_HI);
        FillRect(b, 182, 58, 4, 32, SHELL_HI);
        // Firing chevrons inside barrel (x=164..180)
        DrawArrowRight(b, 165, 74, GOLD);
        DrawArrowRight(b, 171, 74, GOLD);
        DrawArrowRight(b, 177, 74, GOLD);

        // Target + Upper/Lower Tamper armored housing (x=188..232, y=28..120)
        FillRect(b, 188, 28, 40, 92, LAYER1);
        StrokeRect(b, 188, 28, 40, 92, LAYER1_LN);
        // Centerline dashed axis
        HLine(b, 114, 250, 74, CYAN_DIM, 3);
        return b;
    }

    // 2. Implosion-Boosted concentric cutaway blueprint (268x148)
    static Bitmap DrawImplosion() {
        var b = MakeBase();
        float cx = 160f, cy = 74f;

        // Concentric cutaway rings centered at (160, 74)
        FillCircle(b, cx, cy, 66f, SHELL_BG);
        StrokeCircle(b, cx, cy, 66f, SHELL_HI);
        FillCircle(b, cx, cy, 60f, LAYER1);
        StrokeCircle(b, cx, cy, 60f, LAYER1_LN);
        // Detonator harness dashed ring
        StrokeCircle(b, cx, cy, 52f, MAG_DIM, true);
        // Explosive lens implosion zone
        FillCircle(b, cx, cy, 44f, LAYER2);
        StrokeCircle(b, cx, cy, 44f, LAYER2_LN);
        // Inner core pit zone
        FillCircle(b, cx, cy, 24f, LAYER3);
        StrokeCircle(b, cx, cy, 24f, LAYER3_LN);

        // High-voltage detonator wires from N/S/W/E batteries toward center
        VLine(b, 160, 26, 46, MAG);
        VLine(b, 160, 102, 122, MAG);
        HLine(b, 92, 114, 74, MAG);
        HLine(b, 206, 228, 74, MAG);
        // Inward implosion arrows
        DrawArrowDown(b, 160, 34, CYAN);
        SetPx(b, 160, 112, CYAN); SetPx(b, 159, 113, CYAN); SetPx(b, 161, 113, CYAN); SetPx(b, 158, 114, CYAN); SetPx(b, 162, 114, CYAN);

        // Left Tamper mounting bracket & leader line to outer tamper ring
        FillRect(b, 12, 42, 42, 58, LAYER1);
        StrokeRect(b, 12, 42, 42, 58, LAYER1_LN);
        HLine(b, 54, 96, 54, LAYER1_LN, 2);
        FillCircle(b, 97, 54, 2f, LAYER1_LN);

        // Subtle horizontal cutaway band framing Lens (106,58), Core (144,58), Initiator (184,66)
        StrokeRect(b, 102, 54, 102, 40, CYAN_DIM, 2);
        return b;
    }

    // 3. Teller-Ulam vertical nested cutaway blueprint (268x148)
    static Bitmap DrawThermo() {
        var b = MakeBase();

        // Outer peanut/cylindrical radiation casing (x=22..246, y=6..142)
        // Top Primary dome (x=78..190, y=6..50)
        FillRect(b, 80, 8, 108, 42, SHELL_BG);
        StrokeRect(b, 80, 8, 108, 42, SHELL_HI);
        FillCircle(b, 134, 28, 19f, LAYER2);
        StrokeCircle(b, 134, 28, 19f, CYAN_DIM);

        // Radiation implosion waist / channel (x=114..154, y=50..62)
        FillRect(b, 114, 50, 40, 13, C(0x14, 0x24, 0x2e));
        VLine(b, 114, 50, 62, SHELL_HI);
        VLine(b, 154, 50, 62, SHELL_HI);
        // Glowing cyan X-ray waves flowing down into secondary
        VLine(b, 124, 51, 60, CYAN_DIM);
        VLine(b, 134, 51, 60, CYAN);
        VLine(b, 144, 51, 60, CYAN_DIM);
        DrawArrowDown(b, 134, 55, CYAN);

        // Bottom Nested Secondary Chamber (3 nested boxes just like user's diagram!)
        // Level 1: Secondary Outer Tamper box (x=20..248, y=62..142)
        FillRect(b, 20, 62, 228, 80, LAYER1);
        StrokeRect(b, 20, 62, 228, 80, LAYER1_LN);
        StrokeRect(b, 21, 63, 226, 78, C(0x3a, 0x4a, 0x45));

        // Level 2: Middle Fusion Fuel box (x=82..236, y=69..136)
        FillRect(b, 82, 69, 154, 67, LAYER2);
        StrokeRect(b, 82, 69, 154, 67, LAYER2_LN);

        // Level 3: Inner Sparkplug Core box (x=148..224, y=76..130)
        FillRect(b, 148, 76, 76, 54, LAYER3);
        StrokeRect(b, 148, 76, 76, 54, LAYER3_LN);

        // Radiation compression arrows pushing inward from casing onto secondary
        DrawArrowRight(b, 12, 92, CYAN_DIM);
        DrawArrowRight(b, 12, 112, CYAN_DIM);
        SetPx(b, 256, 90, CYAN_DIM); SetPx(b, 255, 91, CYAN_DIM); SetPx(b, 254, 92, CYAN_DIM); SetPx(b, 255, 93, CYAN_DIM); SetPx(b, 256, 94, CYAN_DIM);
        SetPx(b, 256, 110, CYAN_DIM); SetPx(b, 255, 111, CYAN_DIM); SetPx(b, 254, 112, CYAN_DIM); SetPx(b, 255, 113, CYAN_DIM); SetPx(b, 256, 114, CYAN_DIM);

        return b;
    }

    static void Main(string[] args) {
        string outDir = args[0];
        string previewPath = args[1];
        Directory.CreateDirectory(outDir);

        var gun = DrawGun();
        var imp = DrawImplosion();
        var tu  = DrawThermo();

        gun.Save(Path.Combine(outDir, "vce_bp_gun.png"), ImageFormat.Png);
        imp.Save(Path.Combine(outDir, "vce_bp_implosion.png"), ImageFormat.Png);
        tu.Save(Path.Combine(outDir, "vce_bp_thermo.png"), ImageFormat.Png);

        var prev = new Bitmap(W * 3 + 24, H + 16, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(prev)) {
            g.Clear(C(0x10, 0x12, 0x16));
            g.DrawImage(gun, 6, 8);
            g.DrawImage(imp, W + 12, 8);
            g.DrawImage(tu, W * 2 + 18, 8);
        }
        prev.Save(previewPath, ImageFormat.Png);
        Console.WriteLine("Generated 3 blueprint backgrounds.");
    }
}
