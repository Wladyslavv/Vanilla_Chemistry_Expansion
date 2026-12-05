using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

class DrawWells {
    static Color C(int r, int g, int b, int a = 255) { return Color.FromArgb(a, r, g, b); }
    static readonly Color OUT    = C(0x29, 0x22, 0x34);
    static readonly Color FRAME  = C(0x52, 0x5c, 0x66);
    static readonly Color FRAME_HI = C(0x78, 0x84, 0x8f);
    static readonly Color FRAME_DK = C(0x36, 0x3d, 0x47);
    static readonly Color BEVEL_DK = C(0x1b, 0x1e, 0x26);
    static readonly Color BEVEL_LT = C(0x45, 0x4e, 0x59);
    static readonly Color CAVITY   = C(0x14, 0x18, 0x20);
    static readonly Color CAVITY2  = C(0x1c, 0x22, 0x2c);
    static readonly Color ACCENT_C = C(0x57, 0xb8, 0xc4);
    static readonly Color ACCENT_Y = C(0xd8, 0xa8, 0x48);
    static readonly Color ACCENT_M = C(0xd9, 0x5b, 0x96);

    static Bitmap Make(int w, int h) {
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) g.Clear(Color.Transparent);
        return b;
    }

    static void FillHousing(Bitmap b) {
        int w = b.Width, h = b.Height;
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                bool corner = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                if (corner) continue;
                bool border = x == 0 || x == w - 1 || y == 0 || y == h - 1;
                if (border) { b.SetPixel(x, y, OUT); continue; }
                bool hi = y == 1 || x == 1;
                bool dk = y == h - 2 || x == w - 2;
                b.SetPixel(x, y, dk ? FRAME_DK : (hi ? FRAME_HI : FRAME));
            }
        }
        // Subtle corner rivets on >= 24px dimensions
        if (w >= 24 && h >= 24) {
            b.SetPixel(2, 2, FRAME_DK); b.SetPixel(w - 3, 2, FRAME_DK);
            b.SetPixel(2, h - 3, FRAME_DK); b.SetPixel(w - 3, h - 3, FRAME_DK);
        }
    }

    static void CarveMask(Bitmap b, Func<int, int, bool> inside) {
        int w = b.Width, h = b.Height;
        for (int y = 1; y < h - 1; y++) {
            for (int x = 1; x < w - 1; x++) {
                if (inside(x, y)) {
                    // Inner recessed shadow on top & left edge of cavity
                    bool topEdge = !inside(x, y - 1);
                    bool leftEdge = !inside(x - 1, y);
                    bool botEdge = !inside(x, y + 1);
                    if (topEdge || leftEdge) b.SetPixel(x, y, BEVEL_DK);
                    else b.SetPixel(x, y, ((x + y) % 4 == 0 && !botEdge) ? CAVITY2 : CAVITY);
                } else {
                    // Bottom-right lit bevel right outside cavity
                    if (inside(x, y - 1) || inside(x - 1, y)) {
                        if (x > 1 && y > 1 && x < w - 2 && y < h - 2)
                            b.SetPixel(x, y, FRAME_HI);
                    } else if (inside(x, y + 1) || inside(x + 1, y)) {
                        if (x > 1 && y > 1 && x < w - 2 && y < h - 2)
                            b.SetPixel(x, y, FRAME_DK);
                    }
                }
            }
        }
    }

    static void EnsureCells(Bitmap b) {
        for (int cy = 0; cy < b.Height / 16; cy++)
            for (int cx = 0; cx < b.Width / 16; cx++) {
                int mx = cx * 16 + 8, my = cy * 16 + 8;
                if (b.GetPixel(mx, my).A == 0) b.SetPixel(mx, my, C(0, 0, 0, 2));
            }
    }

    static void Save(Bitmap b, string dir, string name) {
        EnsureCells(b);
        b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
    }

    static void Main(string[] args) {
        string outDir = args[0];
        string previewPath = args[1];
        Directory.CreateDirectory(outDir);

        // 1. Slug well (32x32): horizontal solid cylinder cavity with tapered nose on right
        var slug = Make(32, 32);
        FillHousing(slug);
        CarveMask(slug, (x, y) => {
            if (x < 5 || x > 26 || y < 8 || y > 23) return false;
            if (x >= 22) {
                int dx = x - 22;
                int dy = Math.Abs(y * 2 - 31);
                return dy <= 15 - dx * 2;
            }
            return true;
        });
        // Subtle cyan arrow indicator on left rim
        slug.SetPixel(3, 15, ACCENT_C); slug.SetPixel(3, 16, ACCENT_C);
        Save(slug, outDir, "vce_well_slug");

        // 2. Target well (32x32): cylinder with central hollow bore (recessed annular groove)
        var target = Make(32, 32);
        FillHousing(target);
        CarveMask(target, (x, y) => {
            if (x < 5 || x > 26 || y < 6 || y > 25) return false;
            // Central cylindrical pin / guide boss on left half to show hollow-core target
            if (x >= 10 && x <= 21 && y >= 13 && y <= 18) return false;
            return true;
        });
        // Guide pin metallic highlight
        for (int x = 11; x <= 20; x++) {
            target.SetPixel(x, 14, FRAME_HI);
            target.SetPixel(x, 15, FRAME);
            target.SetPixel(x, 16, FRAME);
            target.SetPixel(x, 17, FRAME_DK);
        }
        Save(target, outDir, "vce_well_target");

        // 3. Upper tamper slab (32x16): wide shallow armored trough
        var tTop = Make(32, 16);
        FillHousing(tTop);
        CarveMask(tTop, (x, y) => x >= 4 && x <= 27 && y >= 4 && y <= 12);
        tTop.SetPixel(15, 2, ACCENT_Y); tTop.SetPixel(16, 2, ACCENT_Y);
        Save(tTop, outDir, "vce_well_tamper_top");

        // 4. Lower tamper slab (32x16)
        var tBot = Make(32, 16);
        FillHousing(tBot);
        CarveMask(tBot, (x, y) => x >= 4 && x <= 27 && y >= 3 && y <= 11);
        tBot.SetPixel(15, 13, ACCENT_Y); tBot.SetPixel(16, 13, ACCENT_Y);
        Save(tBot, outDir, "vce_well_tamper_bot");

        // 5. Implosion outer tamper ring (32x32): circular annular ring recess
        var tRing = Make(32, 32);
        FillHousing(tRing);
        CarveMask(tRing, (x, y) => {
            double dx = x - 15.5, dy = y - 15.5;
            double r2 = dx * dx + dy * dy;
            return r2 <= 12.2 * 12.2 && r2 >= 5.2 * 5.2;
        });
        tRing.SetPixel(15, 15, ACCENT_Y); tRing.SetPixel(16, 16, ACCENT_Y);
        Save(tRing, outDir, "vce_well_tamper_ring");

        // 6. Explosive lens well (32x32): octagonal faceted ring recess
        var lens = Make(32, 32);
        FillHousing(lens);
        CarveMask(lens, (x, y) => {
            double dx = Math.Abs(x - 15.5), dy = Math.Abs(y - 15.5);
            bool inOct = dx <= 12.0 && dy <= 12.0 && (dx + dy) <= 17.5;
            bool outInner = dx * dx + dy * dy >= 4.2 * 4.2;
            return inOct && outInner;
        });
        // 4 detonator contact dots at N/S/E/W
        lens.SetPixel(15, 2, ACCENT_M); lens.SetPixel(16, 2, ACCENT_M);
        lens.SetPixel(15, 29, ACCENT_M); lens.SetPixel(16, 29, ACCENT_M);
        lens.SetPixel(2, 15, ACCENT_M); lens.SetPixel(2, 16, ACCENT_M);
        lens.SetPixel(29, 15, ACCENT_M); lens.SetPixel(29, 16, ACCENT_M);
        Save(lens, outDir, "vce_well_lens");

        // 7. Implosion spherical core pit (32x32): deep circular pit recess
        var core = Make(32, 32);
        FillHousing(core);
        CarveMask(core, (x, y) => {
            double dx = x - 15.5, dy = y - 15.5;
            return dx * dx + dy * dy <= 10.8 * 10.8;
        });
        core.SetPixel(15, 3, ACCENT_C); core.SetPixel(16, 3, ACCENT_C);
        core.SetPixel(15, 28, ACCENT_C); core.SetPixel(16, 28, ACCENT_C);
        Save(core, outDir, "vce_well_core");

        // 8. Initiator micro-cavity (16x16): small central circular socket
        var init = Make(16, 16);
        FillHousing(init);
        CarveMask(init, (x, y) => {
            double dx = x - 7.5, dy = y - 7.5;
            return dx * dx + dy * dy <= 4.6 * 4.6;
        });
        Save(init, outDir, "vce_well_initiator");

        // 9. Secondary tamper jacket (32x32): thick U-shaped cylindrical jacket recess
        var tSec = Make(32, 32);
        FillHousing(tSec);
        CarveMask(tSec, (x, y) => x >= 5 && x <= 26 && y >= 5 && y <= 26 && !(x >= 11 && x <= 20 && y >= 10 && y <= 21));
        Save(tSec, outDir, "vce_well_tamper_sec");

        // 10. Fusion fuel chamber (32x48): tall cylindrical recessed vessel
        var fus = Make(32, 48);
        FillHousing(fus);
        CarveMask(fus, (x, y) => {
            if (x < 6 || x > 25 || y < 5 || y > 42) return false;
            // Rounded top and bottom caps
            if (y < 9) {
                double dx = (x - 15.5) / 10.0, dy = (9 - y) / 4.5;
                return dx * dx + dy * dy <= 1.0;
            }
            if (y > 38) {
                double dx = (x - 15.5) / 10.0, dy = (y - 38) / 4.5;
                return dx * dx + dy * dy <= 1.0;
            }
            return true;
        });
        // Cyan thermal-channel pips along edges
        for (int yy = 12; yy <= 36; yy += 8) {
            fus.SetPixel(3, yy, ACCENT_C); fus.SetPixel(28, yy, ACCENT_C);
        }
        Save(fus, outDir, "vce_well_fusion");

        // 11. Sparkplug rod recess (16x48): slim vertical axial channel
        var spark = Make(16, 48);
        FillHousing(spark);
        CarveMask(spark, (x, y) => x >= 5 && x <= 10 && y >= 5 && y <= 42);
        Save(spark, outDir, "vce_well_sparkplug");

        // 12. Gun barrel connector sprite (28x24)
        var barrel = Make(28, 24);
        for (int y = 7; y <= 16; y++) {
            for (int x = 0; x < 28; x++) {
                if (y == 7 || y == 16) barrel.SetPixel(x, y, OUT);
                else if (y == 8) barrel.SetPixel(x, y, FRAME_HI);
                else if (y == 9 || y == 10) barrel.SetPixel(x, y, FRAME);
                else if (y == 14 || y == 15) barrel.SetPixel(x, y, FRAME_DK);
                else barrel.SetPixel(x, y, C(0x45, 0x4f, 0x58));
            }
        }
        // Barrel flange rings
        for (int y = 5; y <= 18; y++) {
            foreach (int fx in new[] { 2, 3, 24, 25 }) {
                if (y == 5 || y == 18) barrel.SetPixel(fx, y, OUT);
                else if (y == 6) barrel.SetPixel(fx, y, FRAME_HI);
                else if (y == 17) barrel.SetPixel(fx, y, FRAME_DK);
                else barrel.SetPixel(fx, y, FRAME);
            }
        }
        // Directional firing chevrons ->
        for (int c = 0; c < 3; c++) {
            int cx = 9 + c * 4;
            barrel.SetPixel(cx, 10, ACCENT_Y);
            barrel.SetPixel(cx + 1, 11, ACCENT_Y);
            barrel.SetPixel(cx + 1, 12, ACCENT_Y);
            barrel.SetPixel(cx, 13, ACCENT_Y);
        }
        barrel.Save(Path.Combine(outDir, "vce_bench_barrel.png"), ImageFormat.Png);

        // 13. Radiation channel connector sprite (24x32)
        var chan = Make(24, 32);
        for (int y = 8; y <= 23; y++) {
            for (int x = 0; x < 24; x++) {
                if (y == 8 || y == 23) chan.SetPixel(x, y, OUT);
                else if (y == 9 || y == 22) chan.SetPixel(x, y, FRAME_HI);
                else if (y == 10 || y == 21) chan.SetPixel(x, y, FRAME_DK);
                else chan.SetPixel(x, y, CAVITY);
            }
        }
        // Glowing cyan X-ray wave arrows ->
        for (int x = 3; x <= 20; x++) {
            if (x % 2 == 0) {
                chan.SetPixel(x, 13, ACCENT_C);
                chan.SetPixel(x, 18, ACCENT_C);
            }
            chan.SetPixel(x, 15, C(0x98, 0xe8, 0xf0));
            chan.SetPixel(x, 16, C(0x98, 0xe8, 0xf0));
        }
        chan.SetPixel(19, 14, C(0xd0, 0xf8, 0xff)); chan.SetPixel(19, 17, C(0xd0, 0xf8, 0xff));
        chan.SetPixel(20, 15, C(0xd0, 0xf8, 0xff)); chan.SetPixel(20, 16, C(0xd0, 0xf8, 0xff));
        chan.Save(Path.Combine(outDir, "vce_bench_channel.png"), ImageFormat.Png);

        // Build 3x scaled preview sheet
        var names = new[] {
            "vce_well_slug", "vce_well_target", "vce_well_tamper_top", "vce_well_tamper_bot",
            "vce_well_tamper_ring", "vce_well_lens", "vce_well_core", "vce_well_initiator",
            "vce_well_tamper_sec", "vce_well_fusion", "vce_well_sparkplug",
            "vce_bench_barrel", "vce_bench_channel"
        };
        var prev = new Bitmap(560, 180, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(prev)) {
            g.Clear(C(0x2d, 0x31, 0x3a));
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            int px = 10, py = 12;
            foreach (var n in names) {
                using (var img = new Bitmap(Path.Combine(outDir, n + ".png"))) {
                    if (px + img.Width * 2 + 12 > prev.Width) { px = 10; py += 76; }
                    g.DrawImage(img, px, py, img.Width * 2, img.Height * 2);
                    px += img.Width * 2 + 12;
                }
            }
        }
        prev.Save(previewPath, ImageFormat.Png);
        Console.WriteLine("Generated " + names.Length + " sprites.");
    }
}
