// The isotope separator's calculator: a small window (the "计算器" button in the machine's window) where the player
// tries ingots, battery charge, power draw and U-235 share without putting anything in, and reads what the machine
// would do with them. Layout, top to bottom:
//   inputs:   the four ingots (purity dropdowns, two by two), battery charge, power draw, U-235 share (sliders)
//   forecast: four figures (ingot score, draw threshold, thermal power, mode), the thermal power bar with its value,
//             the effect in the mode's colour, and a curve of that effect over U-235 shares 0-90% at the chosen heat
//             (efficiency when enriching, plutonium x10 when breeding), axis marks under it, a dot at the share chosen
// It opens filled in from the machine's own slots. The numbers come from IsotopeSeparator.Calc, the same formulas
// the machine runs on. Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VanillaChemExt
{
    public static class SeparatorCalculator
    {
        private const string WINDOW_ID = "vce_separator_calc";
        private const float WINDOW_WIDTH = 360f;
        private const float WINDOW_HEIGHT = 480f;
        private const float CELL_W = 160f;
        private const int MAX_SHARE_PCT = 90;
        private const int CURVE_W = 180, CURVE_H = 60;
        private const float CURVE_SHOW_W = 324f, CURVE_SHOW_H = 108f;

        private static readonly Color IDLE = new Color32(0xa8, 0xae, 0xa5, 0xff);
        private static readonly Color ENRICH = new Color32(0x67, 0xc8, 0xd0, 0xff);
        private static readonly Color BREED = new Color32(0xf2, 0xa0, 0x5a, 0xff);
        private static readonly Color WARN = new Color32(0xe2, 0xb0, 0x4b, 0xff);
        private static readonly Color PLAIN = new Color32(0xe8, 0xe4, 0xd8, 0xff);

        private static readonly int[] Levels = { 0, 5, 6, 7, 8, 9, 10 }; // dropdown index -> purity level
        private static int[] levels = new int[IsotopeSeparator.INGOT_SLOTS];
        private static int battery = IsotopeSeparator.MAX_DRAW;
        private static int draw;
        private static int sharePct = 1;
        private static GameItem openMachine;
        private static Texture2D curveTexture;
        private static Sprite curveSprite;

        private static CustomUIWindow Window()
        {
            CustomUIWindow window =
                CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(WINDOW_ID) : null;
            return window != null && window.IsAlive ? window : null;
        }

        // Opens the calculator filled in from this machine; for the machine it is already open for, closes it again.
        public static void Open(GameItem machine)
        {
            try
            {
                if (CustomUIManager.Instance == null)
                {
                    return;
                }

                CustomUIWindow old = Window();
                if (old != null && openMachine == machine)
                {
                    old.Close();
                    return;
                }

                Vector2? position = null;
                if (old != null)
                {
                    position = old.Rect.anchoredPosition;
                    old.Close();
                }

                openMachine = machine;
                IsotopeSeparator.CurrentInputs(machine, out levels, out battery, out draw, out sharePct);

                List<string> options = new List<string>();
                for (int i = 0; i < Levels.Length; i++)
                {
                    options.Add(Text.Get("calc_purity_" + i));
                }

                CustomUIBuilder builder = CustomUIManager.Instance.CreateWindow(WINDOW_ID, Text.Get("calc_title"),
                        "paper", null,
                        CustomUIManager.Style.Machinery)
                    .SetSize(WINDOW_WIDTH, WINDOW_HEIGHT)
                    .SetDraggable(true)
                    .SetCloseOnEscape(true)
                    .OnClose(delegate { openMachine = null; });

                // ---- inputs
                builder.AddHeader(Text.Get("calc_ingots"));
                builder.BeginGrid(2, CELL_W, 24f, 4f);
                for (int i = 0; i < IsotopeSeparator.INGOT_SLOTS; i++)
                {
                    int slot = i;
                    builder.AddDropdown(options, Math.Max(0, Array.IndexOf(Levels, levels[i])), delegate(int index)
                    {
                        levels[slot] = Levels[Math.Max(0, Math.Min(Levels.Length - 1, index))];
                        Refresh();
                    }, "calc_ingot_" + i);
                }

                builder.End();
                builder.AddSpace(4f);
                builder.AddLabel("", "calc_battery");
                builder.AddSlider(0, IsotopeSeparator.MAX_DRAW, battery, delegate(float value)
                {
                    battery = (int)Math.Round(value);
                    Refresh();
                }, true, null);
                builder.AddLabel("", "calc_draw");
                builder.AddSlider(0, IsotopeSeparator.MAX_DRAW, draw, delegate(float value)
                {
                    draw = (int)Math.Round(value);
                    Refresh();
                }, true, null);
                builder.AddLabel("", "calc_share");
                builder.AddSlider(0, MAX_SHARE_PCT, sharePct, delegate(float value)
                {
                    sharePct = (int)Math.Round(value);
                    Refresh();
                }, true, null);

                // ---- forecast
                builder.AddSeparator(null, 4);
                builder.AddHeader(Text.Get("calc_results"));
                builder.BeginGrid(2, CELL_W, 40f, 4f);
                foreach (string cell in new string[] { "score", "threshold", "heat", "mode" })
                {
                    builder.BeginColumn(0f);
                    builder.AddLabel(Text.Get("calc_cell_" + cell), "calc_c_" + cell);
                    builder.AddHeader("", "calc_v_" + cell);
                    builder.End();
                }

                builder.End();
                builder.AddProgressBar(0f, "calc_bar");
                builder.AddHeader("", "calc_effect");
                builder.AddImage(CurveSprite(), CURVE_SHOW_W, CURVE_SHOW_H, "calc_curve");
                builder.BeginRow(0f);
                builder.AddLabel("0%");
                builder.AddFlexibleSpace();
                builder.AddLabel("30%");
                builder.AddFlexibleSpace();
                builder.AddLabel("60%");
                builder.AddFlexibleSpace();
                builder.AddLabel("90%");
                builder.End();
                builder.AddLabel(Text.Get("calc_dot"), "calc_dot");
                if (position.HasValue)
                {
                    builder.SetPosition(position.Value);
                }
                else
                {
                    builder.Center();
                }

                CustomUIWindow shown = builder.Show();
                Refresh();
                FitHeight(shown);
            }
            catch (Exception e)
            {
                Log.Error("opening the separator calculator failed", e);
            }
        }

        private static string Num(double value, int decimals)
        {
            return value.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        private static CustomUIElement Set(CustomUIWindow window, string id, string text)
        {
            CustomUIElement element = window.Get(id);
            if (element != null)
            {
                element.SetText(text);
            }

            return element;
        }

        private static void Paint(CustomUIElement element, Color color)
        {
            if (element != null)
            {
                element.SetTextColor(color);
            }
        }

        private static void Refresh()
        {
            try
            {
                CustomUIWindow window = Window();
                if (window == null)
                {
                    return;
                }

                IsotopeSeparator.Reading r = IsotopeSeparator.Calc(levels, draw, battery, sharePct / 100.0);
                Set(window, "calc_battery", Text.Get("calc_battery", battery));
                Paint(Set(window, "calc_draw", draw > battery
                    ? Text.Get("calc_draw_capped", draw, battery)
                    : Text.Get("calc_draw", draw)), draw > battery ? WARN : PLAIN);
                Set(window, "calc_share", Text.Get("calc_share", sharePct));

                Set(window, "calc_v_score", r.Ingots > 0
                    ? Text.Get("calc_score_value", r.Score, IsotopeSeparator.MAX_SCORE, Num(r.Average, 1))
                    : "0 / " + IsotopeSeparator.MAX_SCORE);
                bool over = r.Ingots > 0 && r.Draw > r.Threshold;
                Paint(Set(window, "calc_v_threshold", r.Ingots > 0
                    ? (over ? Text.Get("calc_threshold_over", Num(r.Threshold, 0)) : Num(r.Threshold, 0))
                    : "-"), over ? WARN : PLAIN);
                Set(window, "calc_v_heat", Num(r.Heat, 0) + " MW");

                string mode, effect;
                Color color;
                if (r.Heat >= IsotopeSeparator.P_BREED)
                {
                    mode = Text.Get("calc_mode_breed");
                    effect = Text.Get("calc_eff_breed", Num(r.BreedMl, 1), Num(r.Pu240 * 100.0, 0));
                    color = BREED;
                }
                else if (r.Heat >= IsotopeSeparator.P_ENRICH)
                {
                    mode = Text.Get("calc_mode_enrich");
                    if (r.CanEnrich)
                    {
                        effect = Text.Get("calc_eff_enrich", Num(r.Efficiency * 100.0, 0), Num(r.Target * 100.0, 1));
                        color = ENRICH;
                    }
                    else
                    {
                        effect = Text.Get("calc_eff_enrich_none", Num(r.Target * 100.0, 1), Num(r.Share * 100.0, 0));
                        color = WARN;
                    }
                }
                else
                {
                    mode = Text.Get("calc_mode_idle");
                    effect = Text.Get("calc_eff_idle");
                    color = IDLE;
                }

                Paint(Set(window, "calc_v_mode", mode), color);
                Paint(Set(window, "calc_effect", effect), color);
                CustomUIElement bar = window.Get("calc_bar");
                if (bar != null)
                {
                    bar.SetProgress((float)Math.Min(1.0, r.Heat / IsotopeSeparator.P_MAX),
                        Text.Get("calc_heat_bar", Num(r.Heat, 0), Num(IsotopeSeparator.P_MAX, 0)));
                }

                DrawCurve(r);
            }
            catch (Exception e)
            {
                Log.Error("separator calculator refresh failed", e);
            }
        }

        // ---- the curve: the effect over U-235 shares 0-90% at the chosen ingots and draw ------------------------------

        private static Sprite CurveSprite()
        {
            if (curveTexture == null)
            {
                curveTexture = new Texture2D(CURVE_W, CURVE_H, TextureFormat.RGBA32, false);
                curveTexture.filterMode = FilterMode.Point;
                curveTexture.wrapMode = TextureWrapMode.Clamp;
                curveSprite = Sprite.Create(curveTexture, new Rect(0, 0, CURVE_W, CURVE_H), new Vector2(0.5f, 0.5f),
                    100f);
            }

            return curveSprite;
        }

        // 0-100: the U-235 share enrichment reaches, in %, or breeding output as % of BREED_BASE_ML.
        private static double Effect(IsotopeSeparator.Reading r)
        {
            if (r.Heat >= IsotopeSeparator.P_BREED)
            {
                return Math.Min(100.0, r.BreedMl / IsotopeSeparator.BREED_BASE_ML * 100.0);
            }

            return r.Heat >= IsotopeSeparator.P_ENRICH ? r.Target * 100.0 : 0.0;
        }

        private static void DrawCurve(IsotopeSeparator.Reading current)
        {
            CurveSprite();
            Color32 back = new Color32(0x1d, 0x24, 0x2e, 0xff);
            Color32 grid = new Color32(0x2c, 0x36, 0x42, 0xff);
            Color32 line = current.Heat >= IsotopeSeparator.P_BREED ? (Color32)BREED
                : current.Heat >= IsotopeSeparator.P_ENRICH ? (Color32)ENRICH : (Color32)IDLE;
            Color32 dot = new Color32(0xf5, 0xf5, 0xf0, 0xff);
            Color32[] px = new Color32[CURVE_W * CURVE_H];
            for (int y = 0; y < CURVE_H; y++)
            {
                for (int x = 0; x < CURVE_W; x++)
                {
                    // a grid line every 10% of share (and at 30% steps a little brighter), and every quarter of the height
                    bool major = x % (CURVE_W / 3) == 0;
                    bool minor = x % (CURVE_W / 9) == 0 || y % (CURVE_H / 4) == 0;
                    px[y * CURVE_W + x] = major ? new Color32(0x3a, 0x46, 0x54, 0xff) : minor ? grid : back;
                }
            }

            bool enriching = current.Heat >= IsotopeSeparator.P_ENRICH && current.Heat < IsotopeSeparator.P_BREED;
            if (enriching)
            {
                // The feed's own share, dotted: where the curve runs below it, the heat cannot enrich that uranium.
                Color32 diagonal = new Color32(0x8a, 0x96, 0xa4, 0xff);
                for (int x = 0; x < CURVE_W; x += 2)
                {
                    double feedPct = MAX_SHARE_PCT * (double)x / (CURVE_W - 1);
                    int y = (int)Math.Round(feedPct / 100.0 * (CURVE_H - 3)) + 1;
                    if (y < CURVE_H)
                    {
                        px[y * CURVE_W + x] = diagonal;
                    }
                }
            }

            int lastY = -1;
            for (int x = 0; x < CURVE_W; x++)
            {
                double share = MAX_SHARE_PCT / 100.0 * x / (CURVE_W - 1);
                double effect = Effect(IsotopeSeparator.Calc(levels, draw, battery, share));
                int y = (int)Math.Round(effect / 100.0 * (CURVE_H - 3)) + 1;
                int from = lastY < 0 ? y : Math.Min(y, lastY);
                int to = lastY < 0 ? y : Math.Max(y, lastY);
                for (int yy = from; yy <= to; yy++)
                {
                    px[yy * CURVE_W + x] = line;
                    if (yy + 1 < CURVE_H)
                    {
                        px[(yy + 1) * CURVE_W + x] = line;
                    }
                }

                lastY = y;
            }

            // Where the chosen share sits on it.
            int cx = (int)Math.Round((double)Math.Min(sharePct, MAX_SHARE_PCT) / MAX_SHARE_PCT * (CURVE_W - 1));
            int cy = (int)Math.Round(Effect(current) / 100.0 * (CURVE_H - 3)) + 1;
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    int x = cx + dx, y = cy + dy;
                    if (x >= 0 && x < CURVE_W && y >= 0 && y < CURVE_H && Math.Abs(dx) + Math.Abs(dy) <= 3)
                    {
                        px[y * CURVE_W + x] = dot;
                    }
                }
            }

            curveTexture.SetPixels32(px);
            curveTexture.Apply();
        }

        // Grow or shrink the window to its content, keeping its top edge where it is (as Hose.FitHeight).
        private static void FitHeight(CustomUIWindow window)
        {
            if (window == null || window.Rect == null || window.frame == null || window.frame.contentRoot == null)
            {
                return;
            }

            RectTransform content = window.frame.contentRoot;
            float height = window.Rect.rect.height;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float chrome = height - content.rect.height;
            float wanted = Mathf.Ceil(UnityEngine.UI.LayoutUtility.GetPreferredHeight(content) + chrome);
            if (Mathf.Approximately(wanted, height))
            {
                return;
            }

            window.SetSize(WINDOW_WIDTH, wanted);
            Vector2 position = window.Rect.anchoredPosition;
            position.y += (1f - window.Rect.pivot.y) * (height - wanted);
            window.Rect.anchoredPosition = position;
        }
    }
}