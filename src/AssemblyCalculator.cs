// The assembly bench's calculator: a draggable window (the "计算器" button in AssemblyBench) where the player
// explores Gun-type, Implosion-Boosted, and Teller-Ulam configurations and sees K, critical mass, confinement
// time T, yield, and a live K-vs-mass curve with the K = 1.0 criticality threshold.
// Opens pre-filled from the bench's active tab and current wells. Uses the exact same formulas as AssemblyBench.
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VanillaChemExt
{
    public static class AssemblyCalculator
    {
        private const string WINDOW_ID = "vce_assembly_calc";
        private const float WINDOW_WIDTH = 380f;
        private const float WINDOW_HEIGHT = 580f;
        private const float CELL_W = 170f;
        private const int CURVE_W = 180, CURVE_H = 60;
        private const float CURVE_SHOW_W = 344f, CURVE_SHOW_H = 108f;

        private static readonly Color IDLE = new Color32(0xa8, 0xae, 0xa5, 0xff);
        private static readonly Color CRIT_OK = new Color32(0x88, 0xd4, 0x6c, 0xff);
        private static readonly Color CRIT_HIGH = new Color32(0x67, 0xc8, 0xd0, 0xff);
        private static readonly Color THERMO = new Color32(0xf2, 0xa0, 0x5a, 0xff);
        private static readonly Color WARN = new Color32(0xe2, 0xb0, 0x4b, 0xff);
        private static readonly Color PLAIN = new Color32(0xe8, 0xe4, 0xd8, 0xff);

        private static GameItem openMachine;
        private static int tab;
        private static bool usePu;
        private static double fuelAKg; // Gun: slug; Implosion: core; TU: fusion fuel
        private static double fuelBKg; // Gun: target; Implosion: initiator; TU: sparkplug
        private static double enrichPct; // U-235 % or Pu purity % (or TU fusion purity %)
        private static double pu240Pct;
        private static int tamperMode; // 0 = DU, 1 = Metal ingots, 2 = None
        private static double tamperPct; // 0..100
        private static double propOrLensPct; // Gun: propellant % (0..200); Implosion: HMX % (0..100)
        private static double lensSupplyPct; // Implosion: lens supply % (0..200)
        private static double boostLidPct; // Implosion: core LiD % (0..5)
        private static double primaryK; // TU: primary K (0.8..1.5)
        private static double primaryYieldKt; // TU: primary yield (0..120)

        private static Texture2D curveTexture;
        private static Sprite curveSprite;

        private static CustomUIWindow Window()
        {
            CustomUIWindow window =
                CustomUIManager.Instance != null ? CustomUIManager.Instance.GetWindow(WINDOW_ID) : null;
            return window != null && window.IsAlive ? window : null;
        }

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

                Vector2? pos = null;
                if (old != null)
                {
                    pos = old.Rect.anchoredPosition;
                    old.Close();
                }

                openMachine = machine;
                ApplySnapshot(AssemblyBench.SnapshotOf(machine));
                BuildWindow(pos);
            }
            catch (Exception e)
            {
                Log.Error("opening assembly calculator failed", e);
            }
        }

        private static void ApplySnapshot(AssemblyBench.CalcSnapshot s)
        {
            tab = s.Tab;
            usePu = s.UsePu;
            fuelAKg = s.FuelAKg;
            fuelBKg = s.FuelBKg;
            enrichPct = s.EnrichPct;
            pu240Pct = s.Pu240Pct;
            tamperMode = s.TamperPct <= 0.01 ? 2 : (s.DuTamper ? 0 : 1);
            tamperPct = s.TamperPct;
            propOrLensPct = s.PropOrLensPct;
            lensSupplyPct = s.LensSupplyPct;
            boostLidPct = s.BoostLidPct;
            primaryK = s.PrimaryK;
            primaryYieldKt = s.PrimaryYieldKt;
        }

        private static void SwitchTab(int newTab)
        {
            if (newTab == tab)
            {
                return;
            }

            CustomUIWindow old = Window();
            Vector2? pos = old != null ? (Vector2?)old.Rect.anchoredPosition : null;
            tab = newTab;
            // Pick sensible defaults for the newly chosen tab.
            if (tab == AssemblyBench.TAB_GUN)
            {
                usePu = false;
                fuelAKg = 10.0;
                fuelBKg = 20.0;
                enrichPct = 55.0;
                pu240Pct = 5.0;
                tamperMode = 0;
                tamperPct = 100.0;
                propOrLensPct = 100.0;
            }
            else if (tab == AssemblyBench.TAB_IMPLOSION)
            {
                usePu = true;
                fuelAKg = 6.0;
                fuelBKg = 0.6;
                enrichPct = 95.0;
                pu240Pct = 5.0;
                tamperMode = 0;
                tamperPct = 100.0;
                propOrLensPct = 40.0;
                lensSupplyPct = 100.0;
                boostLidPct = 0.0;
            }
            else
            {
                usePu = true;
                fuelAKg = 500.0;
                fuelBKg = 5.0;
                enrichPct = 95.0;
                pu240Pct = 5.0;
                tamperMode = 0;
                tamperPct = 100.0;
                primaryK = 1.26;
                primaryYieldKt = 40.0;
            }

            if (old != null)
            {
                GameItem keep = openMachine;
                old.Close();
                openMachine = keep;
            }

            BuildWindow(pos);
        }

        private static void BuildWindow(Vector2? position)
        {
            CustomUIBuilder b = CustomUIManager.Instance.CreateWindow(WINDOW_ID, Text.Get("acalc_title"), "paper", null,
                    CustomUIManager.Style.Machinery)
                .SetSize(WINDOW_WIDTH, WINDOW_HEIGHT)
                .SetDraggable(true)
                .SetCloseOnEscape(true)
                .OnClose(delegate { openMachine = null; });

            List<string> tabOpts = new List<string>
            {
                Text.Get("bench_tab_gun"),
                Text.Get("bench_tab_implosion"),
                Text.Get("bench_tab_thermo"),
            };
            List<string> matOpts = new List<string>
            {
                Text.Get("acalc_mat_u"),
                Text.Get("acalc_mat_pu"),
            };
            List<string> tamperOpts = new List<string>
            {
                Text.Get("acalc_tamper_du"),
                Text.Get("acalc_tamper_metal"),
                Text.Get("acalc_tamper_none"),
            };

            b.BeginGrid(2, CELL_W, 24f, 4f);
            b.AddDropdown(tabOpts, tab, delegate(int idx) { SwitchTab(idx); }, "ac_tab");
            b.AddDropdown(matOpts, usePu ? 1 : 0, delegate(int idx)
            {
                usePu = idx == 1;
                enrichPct = usePu ? 95.0 : 55.0;
                Refresh();
            }, "ac_mat");
            b.End();
            b.AddSpace(2f);

            if (tab == AssemblyBench.TAB_GUN)
            {
                b.AddLabel("", "ac_l_a");
                b.AddSlider(0f, 30f, (float)fuelAKg, delegate(float v)
                {
                    fuelAKg = Math.Round(v, 1);
                    Refresh();
                }, false, null);
                b.AddLabel("", "ac_l_b");
                b.AddSlider(0f, 45f, (float)fuelBKg, delegate(float v)
                {
                    fuelBKg = Math.Round(v, 1);
                    Refresh();
                }, false, null);
                b.AddLabel("", "ac_l_enrich");
                b.AddSlider(10f, 100f, (float)enrichPct, delegate(float v)
                {
                    enrichPct = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_pu240");
                b.AddSlider(0f, 40f, (float)pu240Pct, delegate(float v)
                {
                    pu240Pct = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_prop");
                b.AddSlider(0f, 200f, (float)propOrLensPct, delegate(float v)
                {
                    propOrLensPct = Math.Round(v);
                    Refresh();
                }, true, null);
            }
            else if (tab == AssemblyBench.TAB_IMPLOSION)
            {
                b.AddLabel("", "ac_l_a");
                b.AddSlider(0f, 20f, (float)fuelAKg, delegate(float v)
                {
                    fuelAKg = Math.Round(v * 2.0) / 2.0;
                    Refresh();
                }, false, null);
                b.AddLabel("", "ac_l_b");
                b.AddSlider(0f, 2f, (float)fuelBKg, delegate(float v)
                {
                    fuelBKg = Math.Round(v * 10.0) / 10.0;
                    Refresh();
                }, false, null);
                b.AddLabel("", "ac_l_enrich");
                b.AddSlider(10f, 100f, (float)enrichPct, delegate(float v)
                {
                    enrichPct = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_pu240");
                b.AddSlider(0f, 40f, (float)pu240Pct, delegate(float v)
                {
                    pu240Pct = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_lens_s");
                b.AddSlider(0f, 100f, (float)propOrLensPct, delegate(float v)
                {
                    propOrLensPct = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_lens_v");
                b.AddSlider(0f, 200f, (float)lensSupplyPct, delegate(float v)
                {
                    lensSupplyPct = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_boost");
                b.AddSlider(0f, 5f, (float)boostLidPct, delegate(float v)
                {
                    boostLidPct = Math.Round(v * 5.0) / 5.0;
                    Refresh();
                }, false, null);
            }
            else
            {
                b.AddLabel("", "ac_l_pri_k");
                b.AddSlider(0.8f, 1.5f, (float)primaryK, delegate(float v)
                {
                    primaryK = Math.Round(v * 50.0) / 50.0;
                    Refresh();
                }, false, null);
                b.AddLabel("", "ac_l_pri_y");
                b.AddSlider(0f, 120f, (float)primaryYieldKt, delegate(float v)
                {
                    primaryYieldKt = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_a");
                b.AddSlider(0f, 1500f, (float)fuelAKg, delegate(float v)
                {
                    fuelAKg = Math.Round(v / 25.0) * 25.0;
                    Refresh();
                }, false, null);
                b.AddLabel("", "ac_l_enrich");
                b.AddSlider(50f, 100f, (float)enrichPct, delegate(float v)
                {
                    enrichPct = Math.Round(v);
                    Refresh();
                }, true, null);
                b.AddLabel("", "ac_l_b");
                b.AddSlider(0f, 20f, (float)fuelBKg, delegate(float v)
                {
                    fuelBKg = Math.Round(v * 2.0) / 2.0;
                    Refresh();
                }, false, null);
                b.AddLabel("", "ac_l_pu240");
                b.AddSlider(0f, 40f, (float)pu240Pct, delegate(float v)
                {
                    pu240Pct = Math.Round(v);
                    Refresh();
                }, true, null);
            }

            b.BeginGrid(2, CELL_W, 24f, 4f);
            b.AddDropdown(tamperOpts, tamperMode, delegate(int idx)
            {
                tamperMode = idx;
                Refresh();
            }, "ac_tamper");
            b.AddLabel("", "ac_l_tamper");
            b.End();
            b.AddSlider(0f, 100f, (float)tamperPct, delegate(float v)
            {
                tamperPct = Math.Round(v);
                Refresh();
            }, true, null);

            // ---- forecast ----
            b.AddSeparator(null, 4);
            b.AddHeader(Text.Get("calc_results"));
            b.BeginGrid(2, CELL_W, 54f, 6f);
            foreach (string cell in new string[] { "k", "yield", "crit", "time" })
            {
                b.BeginColumn(2f);
                b.AddLabel(Text.Get("acalc_cell_" + cell), "ac_c_" + cell);
                b.AddHeader("", "ac_v_" + cell);
                b.End();
            }

            b.End();
            b.AddSpace(4f);
            b.AddProgressBar(0f, "ac_bar");
            b.AddLabel("", "ac_bd");
            b.AddImage(CurveSprite(), CURVE_SHOW_W, CURVE_SHOW_H, "ac_curve");
            b.BeginRow(0f);
            string[] axis = tab == AssemblyBench.TAB_GUN ? new string[] { "0 kg", "20 kg", "40 kg", "60 kg" }
                : tab == AssemblyBench.TAB_IMPLOSION ? new string[] { "0 kg", "7 kg", "13 kg", "20 kg" }
                : new string[] { "0 kg", "500 kg", "1000 kg", "1500 kg" };
            for (int i = 0; i < axis.Length; i++)
            {
                if (i > 0)
                {
                    b.AddFlexibleSpace();
                }

                b.AddLabel(axis[i]);
            }

            b.End();
            b.AddLabel(Text.Get("acalc_curve_note"), "ac_note");

            if (position.HasValue)
            {
                b.SetPosition(position.Value);
            }
            else
            {
                b.Center();
            }

            CustomUIWindow shown = b.Show();
            Refresh();
            FitHeight(shown);
        }

        private static AssemblyBench.Reading EvalAt(double overrideMainMassKg)
        {
            double duKg = tamperMode == 0 ? AssemblyBench.TAMPER_DU_FULL_KG * (tamperPct / 100.0) : 0.0;
            int ingots = tamperMode == 1 ? (int)Math.Round(AssemblyBench.TAMPER_MAX_INGOTS * (tamperPct / 100.0)) : 0;

            if (tab == AssemblyBench.TAB_GUN)
            {
                double slugKg = fuelAKg;
                double targetKg = fuelBKg;
                if (overrideMainMassKg >= 0.0)
                {
                    double sum = slugKg + targetKg;
                    double ratio = sum > 0.01 ? slugKg / sum : (1.0 / 3.0);
                    slugKg = overrideMainMassKg * ratio;
                    targetKg = overrideMainMassKg * (1.0 - ratio);
                }

                AssemblyBench.FissileSample slug = MakeSample(slugKg, usePu, enrichPct, pu240Pct, 0.0);
                AssemblyBench.FissileSample target = MakeSample(targetKg, usePu, enrichPct, pu240Pct, 0.0);
                double needTnt = AssemblyBench.GUN_Z_ML_PER_KG * slugKg;
                double factor = propOrLensPct / 100.0;
                int bundles = Math.Max(1, (int)Math.Ceiling(Math.Max(0.1, needTnt * factor) / 250.0));
                return AssemblyBench.CalcGun(slug, target, duKg, ingots, needTnt * factor, bundles,
                    AssemblyBench.GUN_W_NITRO_PER_BUNDLE * bundles * factor);
            }

            if (tab == AssemblyBench.TAB_IMPLOSION)
            {
                double coreKg = overrideMainMassKg >= 0.0 ? overrideMainMassKg : fuelAKg;
                double initKg = fuelBKg;
                AssemblyBench.FissileSample core = MakeSample(coreKg, usePu, enrichPct, pu240Pct, boostLidPct / 100.0);
                AssemblyBench.FissileSample init = MakeSample(initKg, usePu, enrichPct, pu240Pct, 0.0);
                double needLens = AssemblyBench.IMPLOSION_Z_ML_PER_KG * (coreKg + initKg);
                double totalLens = needLens * (lensSupplyPct / 100.0);
                double hmx = totalLens * (propOrLensPct / 100.0);
                double tnt = totalLens - hmx;
                return AssemblyBench.CalcImplosion(core, init, duKg, ingots, hmx, tnt, totalLens, true);
            }
            else
            {
                double fusKg = overrideMainMassKg >= 0.0 ? overrideMainMassKg : fuelAKg;
                double sparkKg = fuelBKg;
                AssemblyBench.FissileSample spark = MakeSample(sparkKg, usePu, usePu ? 95.0 : 55.0, pu240Pct, 0.0);
                return AssemblyBench.CalcThermo(true, primaryK, primaryYieldKt, duKg, ingots, fusKg, enrichPct / 100.0,
                    spark);
            }
        }

        private static AssemblyBench.FissileSample MakeSample(double kg, bool pu, double pct, double pu240,
            double lidShare)
        {
            AssemblyBench.FissileSample s = new AssemblyBench.FissileSample();
            if (pu)
            {
                s.PuKg = kg;
                s.FissilePurity = pct / 100.0;
                s.Pu240Share = pu240 / 100.0;
            }
            else
            {
                s.UKg = kg;
                s.U235Share = pct / 100.0;
                s.FissilePurity = 1.0;
            }

            s.LidVolumeShare = lidShare;
            return s;
        }

        private static void Refresh()
        {
            try
            {
                CustomUIWindow w = Window();
                if (w == null)
                {
                    return;
                }

                double fissileMlPerKg =
                    usePu ? (AssemblyBench.PU_UL_PER_KG / 1000.0) : (AssemblyBench.U_UL_PER_KG / 1000.0);
                if (tab == AssemblyBench.TAB_GUN)
                {
                    Set(w, "ac_l_a",
                        Text.Get("acalc_gun_slug", Num(fuelAKg, 1)) + " (" + Num(fuelAKg * fissileMlPerKg, 0) + " mL)");
                    Set(w, "ac_l_b",
                        Text.Get("acalc_gun_target", Num(fuelBKg, 1)) + " (" + Num(fuelBKg * fissileMlPerKg, 0) +
                        " mL)");
                    Set(w, "ac_l_enrich", Text.Get(usePu ? "acalc_pu_purity" : "acalc_u_enrich", Num(enrichPct, 0)));
                    Set(w, "ac_l_pu240", Text.Get("acalc_pu240", Num(pu240Pct, 0)));
                    Set(w, "ac_l_prop", Text.Get("acalc_gun_prop", Num(propOrLensPct, 0)));
                }
                else if (tab == AssemblyBench.TAB_IMPLOSION)
                {
                    Set(w, "ac_l_a",
                        Text.Get("acalc_imp_core", Num(fuelAKg, 1)) + " (" + Num(fuelAKg * fissileMlPerKg, 0) + " mL)");
                    Set(w, "ac_l_b",
                        Text.Get("acalc_imp_init", Num(fuelBKg, 1)) + " (" + Num(fuelBKg * fissileMlPerKg, 0) + " mL)");
                    Set(w, "ac_l_enrich", Text.Get(usePu ? "acalc_pu_purity" : "acalc_u_enrich", Num(enrichPct, 0)));
                    Set(w, "ac_l_pu240", Text.Get("acalc_pu240", Num(pu240Pct, 0)));
                    Set(w, "ac_l_lens_s", Text.Get("acalc_imp_lens_s", Num(propOrLensPct, 0)));
                    Set(w, "ac_l_lens_v", Text.Get("acalc_imp_lens_v", Num(lensSupplyPct, 0)));
                    Set(w, "ac_l_boost", Text.Get("acalc_imp_boost", Num(boostLidPct, 1)));
                }
                else
                {
                    double lidMlPerKg = AssemblyBench.LID_UL_PER_KG / 1000.0;
                    Set(w, "ac_l_pri_k", Text.Get("acalc_tu_pri_k", Num(primaryK, 2)));
                    Set(w, "ac_l_pri_y", Text.Get("acalc_tu_pri_y", Num(primaryYieldKt, 0)));
                    Set(w, "ac_l_a",
                        Text.Get("acalc_tu_fusion", Num(fuelAKg, 0)) + " (" + Num(fuelAKg * lidMlPerKg, 0) + " mL)");
                    Set(w, "ac_l_enrich", Text.Get("acalc_tu_fusion_purity", Num(enrichPct, 0)));
                    Set(w, "ac_l_b",
                        Text.Get("acalc_tu_spark", Num(fuelBKg, 1)) + " (" + Num(fuelBKg * fissileMlPerKg, 0) + " mL)");
                    Set(w, "ac_l_pu240", Text.Get("acalc_pu240", Num(pu240Pct, 0)));
                }

                double duKgVal = AssemblyBench.TAMPER_DU_FULL_KG * tamperPct / 100.0;
                string tamperDetail = tamperMode == 0
                    ? Text.Get("acalc_tamper_du_val", Num(duKgVal, 0)) + " (" +
                      Num(duKgVal * (AssemblyBench.U_UL_PER_KG / 1000.0), 0) + " mL)"
                    : tamperMode == 1
                        ? Text.Get("acalc_tamper_metal_val",
                            (int)Math.Round(AssemblyBench.TAMPER_MAX_INGOTS * tamperPct / 100.0))
                        : Text.Get("acalc_tamper_none");
                Set(w, "ac_l_tamper", tamperDetail);

                AssemblyBench.Reading r = EvalAt(-1.0);
                Color col = r.K >= 1.2 ? (tab == AssemblyBench.TAB_THERMO ? THERMO : CRIT_HIGH)
                    : r.K >= 1.0 ? CRIT_OK : (r.K > 0.0 ? WARN : IDLE);

                Paint(Set(w, "ac_v_k", Num(r.K, 3)), col);
                Paint(Set(w, "ac_v_yield", AssemblyBench.FormatYield(r.YieldKt)), col);
                Set(w, "ac_v_crit", Num(r.MassRatioX, 2) + "x (" + Num(r.CritMassKg, 1) + " kg)");
                Set(w, "ac_v_time", Num(r.ConfinementUs, 2) + " us");
                Set(w, "ac_bd", r.Breakdown ?? "");

                CustomUIElement bar = w.Get("ac_bar");
                if (bar != null)
                {
                    bar.SetProgress((float)Math.Min(1.0, r.K / 1.5), "K = " + Num(r.K, 3) + " / 1.500");
                }

                DrawCurve(r, col);
            }
            catch (Exception e)
            {
                Log.Error("assembly calculator refresh failed", e);
            }
        }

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

        private static void DrawCurve(AssemblyBench.Reading current, Color lineCol)
        {
            CurveSprite();
            Color32 back = new Color32(0x1d, 0x24, 0x2e, 0xff);
            Color32 grid = new Color32(0x2c, 0x36, 0x42, 0xff);
            Color32 majorGrid = new Color32(0x3a, 0x46, 0x54, 0xff);
            Color32 line = (Color32)lineCol;
            Color32 critLine = new Color32(0xe2, 0xb0, 0x4b, 0xff);
            Color32 dot = new Color32(0xf5, 0xf5, 0xf0, 0xff);
            Color32[] px = new Color32[CURVE_W * CURVE_H];

            for (int y = 0; y < CURVE_H; y++)
            {
                for (int x = 0; x < CURVE_W; x++)
                {
                    bool major = x % (CURVE_W / 3) == 0;
                    bool minor = x % (CURVE_W / 6) == 0 || y % (CURVE_H / 4) == 0;
                    px[y * CURVE_W + x] = major ? majorGrid : minor ? grid : back;
                }
            }

            // Dashed criticality threshold line at K = 1.0 (y range is 0..1.5)
            int yCrit = (int)Math.Round((1.0 / 1.5) * (CURVE_H - 3)) + 1;
            for (int x = 0; x < CURVE_W; x += 3)
            {
                px[yCrit * CURVE_W + x] = critLine;
                if (x + 1 < CURVE_W)
                {
                    px[yCrit * CURVE_W + x + 1] = critLine;
                }
            }

            double maxMass = tab == AssemblyBench.TAB_GUN ? 60.0 : (tab == AssemblyBench.TAB_IMPLOSION ? 20.0 : 1500.0);
            int lastY = -1;
            for (int x = 0; x < CURVE_W; x++)
            {
                double mass = maxMass * x / (CURVE_W - 1);
                double k = EvalAt(mass).K;
                int y = Math.Max(1, Math.Min(CURVE_H - 2, (int)Math.Round(Math.Min(1.5, k) / 1.5 * (CURVE_H - 3)) + 1));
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

            double curMass = tab == AssemblyBench.TAB_GUN ? (fuelAKg + fuelBKg) : fuelAKg;
            int cx = (int)Math.Round(Math.Min(curMass, maxMass) / maxMass * (CURVE_W - 1));
            int cy = Math.Max(1,
                Math.Min(CURVE_H - 2, (int)Math.Round(Math.Min(1.5, current.K) / 1.5 * (CURVE_H - 3)) + 1));
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    int xx = cx + dx, yy = cy + dy;
                    if (xx >= 0 && xx < CURVE_W && yy >= 0 && yy < CURVE_H && Math.Abs(dx) + Math.Abs(dy) <= 3)
                    {
                        px[yy * CURVE_W + xx] = dot;
                    }
                }
            }

            curveTexture.SetPixels32(px);
            curveTexture.Apply();
        }

        private static string Num(double value, int decimals)
        {
            return value.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        private static CustomUIElement Set(CustomUIWindow window, string id, string text)
        {
            CustomUIElement el = window.Get(id);
            if (el != null)
            {
                el.SetText(text);
            }

            return el;
        }

        private static void Paint(CustomUIElement el, Color color)
        {
            if (el != null)
            {
                el.SetTextColor(color);
            }
        }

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