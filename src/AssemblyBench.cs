// Nuclear device assembly bench (docs/NUCLEAR_DEVICE_DESIGN.md section 3): a 4x6 machine (art/assembly_bench)
// with three top tabs (Gun-type, Implosion-Boosted, Teller-Ulam), built-in shaped recessed liquid container wells
// (drag a filled container onto a well to pour in, drag an empty container onto a well to pour out; tamper wells
// also accept dragged metal ingots), a live bottom K / confinement time / yield readout, a Calculator button
// (AssemblyCalculator.cs), an Assemble button, and a 4x5 output bay.
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace VanillaChemExt
{
    public static class AssemblyBench
    {
        public const string ITEM_ID = "vce_assembly_bench";
        public const string SPRITE = "vce_assembly_bench";
        public const long VALUE = 2500;

        public const int TAB_GUN = 0;
        public const int TAB_IMPLOSION = 1;
        public const int TAB_THERMO = 2;

        // Finished device item IDs (each picks _metal or _du sprite depending on tamper).
        public const string DEV_GUN_ID = "vce_device_gun";
        public const string DEV_IMPLOSION_ID = "vce_device_implosion";
        public const string DEV_THERMO_ID = "vce_device_thermo";

        // Built-in recessed well item IDs (bolted into their slots, never removable).
        public const string WELL_SLUG = "vce_well_slug";
        public const string WELL_TARGET = "vce_well_target";
        public const string WELL_TAMPER_TOP = "vce_well_tamper_top";
        public const string WELL_TAMPER_BOT = "vce_well_tamper_bot";
        public const string WELL_TAMPER_RING = "vce_well_tamper_ring";
        public const string WELL_LENS = "vce_well_lens";
        public const string WELL_CORE = "vce_well_core";
        public const string WELL_INITIATOR = "vce_well_initiator";
        public const string WELL_TAMPER_SEC = "vce_well_tamper_sec";
        public const string WELL_FUSION = "vce_well_fusion";
        public const string WELL_SPARKPLUG = "vce_well_sparkplug";

        // Cutaway blueprint background sprites (268x148 each, matching art/assembly_bench/draw_blueprints.cs).
        public const string BP_GUN = "vce_bp_gun";
        public const string BP_IMPLOSION = "vce_bp_implosion";
        public const string BP_THERMO = "vce_bp_thermo";
        public const int BP_W = 268;
        public const int BP_H = 148;

        // Tags on bench, wells, and finished devices.
        public const string STOCKED_TAG = "VCE_BENCH_STOCKED_TAG";
        public const string WELL_INGOTS_TAG = "VCE_WELL_INGOTS_INT";
        public const string WELL_INGOT_PURITIES_TAG = "VCE_WELL_INGOT_PURITIES_STR";
        public const string DEV_K_TAG = "VCE_DEV_K_STR";
        public const string DEV_YIELD_TAG = "VCE_DEV_YIELD_STR";
        public const string DEV_T_TAG = "VCE_DEV_T_STR";
        public const string DEV_DU_TAG = "VCE_DEV_DU_TAG";
        public const string DEV_BOOST_TAG = "VCE_DEV_BOOST_TAG";
        public const string PERFECT_TU_FLAG_KEY = "perfect_tu_kit";

        // ---- physics constants (docs/NUCLEAR_DEVICE_DESIGN.md sections 3.0-3.5) ------------------------------------------

        // Mass-volume conversions (uL per kg).
        public const double U_UL_PER_KG = 52000.0; // 1 kg uranium ≈ 52 mL
        public const double PU_UL_PER_KG = 50000.0; // 1 kg plutonium (alpha) ≈ 50 mL
        public const double LID_UL_PER_KG = 10000.0; // 1 kg compressed LiD = 10 mL

        // Bare critical masses (kg) and tamper reduction constants.
        public const double CRIT_U_KG = 52.0;
        public const double CRIT_PU_KG = 10.0;
        public const double TAMPER_METAL_REDUCE = 0.10;
        public const double TAMPER_DU_REDUCE_U = 1.0 - 20.0 / 52.0; // 52 -> 20 kg
        public const double TAMPER_DU_REDUCE_PU = 1.0 - 6.0 / 10.0; // 10 -> 6 kg
        public const double TAMPER_DU_FULL_KG = 100.0; // Y = 100 kg DU fills the tamper (5,200 mL)
        public const int TAMPER_MAX_INGOTS = 20; // 20 metal ingots total (10 per slot in gun-type)
        public const double INGOT_MASS_KG = 1.0; // each metal ingot counts as 1 kg for T
        public const double DU_MAX_U235_SHARE = 0.005; // < 0.5% U-235 qualifies as depleted uranium

        // k_mass(x) curve parameters.
        public const double K0 = 0.6;
        public const double K_SLOPE = (1.0 - K0) / 0.6; // 2/3
        public const double K_QUAD_A = 2.0 * K0 / 0.4 - K_SLOPE; // 7/3 ≈ 2.3333
        public const double K_QUAD_B = (K_SLOPE - K0 / 0.4) / 0.4; // -25/12 ≈ -2.0833
        public const double K_LOG_C = 0.079; // calibrated from 15 kt gun & 40 kt Pu implosion

        // Standards & limits.
        public const double U_STD_ENRICH = 0.50;
        public const double PU_STD_PURITY = 0.90;
        public const double FUSION_STD_PURITY = 0.90;
        public const double GUN_MAX_FUEL_KG = 60.0;
        public const double IMPLOSION_MAX_FUEL_KG = 20.0;
        public const double INITIATOR_MAX_KG = 2.0;
        public const double SPARKPLUG_MAX_KG = 20.0;
        public const double FUSION_MAX_KG = 1500.0;

        // Propellant & explosive lens constants (Z = 35 mL pure TNT per kg slug, W = 100 nitrocellulose value per bundle).
        public const double GUN_Z_ML_PER_KG = 35.0;
        public const double GUN_W_NITRO_PER_BUNDLE = 100.0;
        public const double IMPLOSION_Z_ML_PER_KG = GUN_Z_ML_PER_KG * 1.25; // 43.75 mL/kg
        public const int DETONATOR_MIN_KJ = 100;

        // Confinement time & yield scaling (calibrated: reference 30 kg gun = 15 kt; 1.5 T ideal TU = 100 Mt).
        public const double YIELD_EXP_A = 8.0;
        public const double T_FUEL_COEFF = 0.01;
        public const double T_TAMPER_COEFF = 0.05;
        public const double C_FISSION = 0.99607; // kt / us
        public const double C_FUSION = 0.0975; // kt / (kg * us)

        // ---- well metadata ----------------------------------------------------------------------------------------------

        public class WellSpec
        {
            public string Id;
            public string NameKey;
            public string HintKey;
            public int GridW;
            public int GridH;
            public int CapacityMl;
            public bool IsTamper;
            public int MaxIngots;
            public double MaxMassKg;

            public WellSpec(string id, string nameKey, string hintKey, int gridW, int gridH, int capacityMl,
                bool isTamper, int maxIngots, double maxMassKg)
            {
                Id = id;
                NameKey = nameKey;
                HintKey = hintKey;
                GridW = gridW;
                GridH = gridH;
                CapacityMl = capacityMl;
                IsTamper = isTamper;
                MaxIngots = maxIngots;
                MaxMassKg = maxMassKg;
            }
        }

        public static readonly WellSpec[] WellSpecs = new WellSpec[]
        {
            new WellSpec(WELL_SLUG, "well_slug_name", "well_hint_fissile", 2, 2, 3120, false, 0, 60.0),
            new WellSpec(WELL_TARGET, "well_target_name", "well_hint_fissile", 2, 2, 3120, false, 0, 60.0),
            new WellSpec(WELL_TAMPER_TOP, "well_tamper_top_name", "well_hint_tamper", 2, 1, 2600, true, 10, 50.0),
            new WellSpec(WELL_TAMPER_BOT, "well_tamper_bot_name", "well_hint_tamper", 2, 1, 2600, true, 10, 50.0),
            new WellSpec(WELL_TAMPER_RING, "well_tamper_ring_name", "well_hint_tamper", 2, 2, 5200, true, 20, 100.0),
            new WellSpec(WELL_LENS, "well_lens_name", "well_hint_lens", 2, 2, 2000, false, 0, 0.0),
            new WellSpec(WELL_CORE, "well_core_name", "well_hint_core", 2, 2, 1200, false, 0, 20.0),
            new WellSpec(WELL_INITIATOR, "well_initiator_name", "well_hint_initiator", 1, 1, 150, false, 0, 2.0),
            new WellSpec(WELL_TAMPER_SEC, "well_tamper_sec_name", "well_hint_tamper", 2, 2, 5200, true, 20, 100.0),
            new WellSpec(WELL_FUSION, "well_fusion_name", "well_hint_fusion", 2, 3, 15000, false, 0, 1500.0),
            new WellSpec(WELL_SPARKPLUG, "well_sparkplug_name", "well_hint_sparkplug", 1, 3, 1100, false, 0, 20.0),
        };

        private static Dictionary<string, WellSpec> wellSpecMap;

        public static WellSpec SpecOf(string id)
        {
            if (id == null)
            {
                return null;
            }

            if (wellSpecMap == null)
            {
                Dictionary<string, WellSpec> map = new Dictionary<string, WellSpec>();
                foreach (WellSpec spec in WellSpecs)
                {
                    map[spec.Id] = spec;
                }

                wellSpecMap = map;
            }

            WellSpec found;
            return wellSpecMap.TryGetValue(id, out found) ? found : null;
        }

        public static bool IsWell(GameItem item)
        {
            return item != null && SpecOf(item.identifier) != null;
        }

        public static bool IsTamperWell(GameItem item)
        {
            WellSpec spec = item != null ? SpecOf(item.identifier) : null;
            return spec != null && spec.IsTamper;
        }

        public static bool IsBench(GameItem item)
        {
            return item != null && item.identifier == ITEM_ID;
        }

        public static bool IsDevice(GameItem item)
        {
            return item != null && (item.identifier == DEV_GUN_ID || item.identifier == DEV_IMPLOSION_ID ||
                                    item.identifier == DEV_THERMO_ID);
        }

        // ---- UI state per machine instance ------------------------------------------------------------------------------

        private class Ui
        {
            public MachineryTabs Tabs;

            // Gun-type tab
            public GameGridInventory GunPropellant;
            public GameSlotInventory GunSlug;
            public GameSlotInventory GunTarget;
            public GameSlotInventory GunTamperTop;
            public GameSlotInventory GunTamperBot;
            public MachineryButton GunEjectTop;

            public MachineryButton GunEjectBot;

            // Implosion-Boosted tab
            public GameSlotInventory ImpTamper;
            public MachineryButton ImpEjectTamper;
            public GameSlotInventory[] ImpDetonators = new GameSlotInventory[4]; // 0=N, 1=S, 2=W, 3=E
            public GameSlotInventory ImpLens;
            public GameSlotInventory ImpCore;

            public GameSlotInventory ImpInitiator;

            // Teller-Ulam tab
            public GameSlotInventory TuPrimary;
            public GameSlotInventory TuTamper;
            public MachineryButton TuEjectTamper;
            public GameSlotInventory TuFusion;

            public GameSlotInventory TuSparkplug;

            // Common bottom readouts & actions + right output
            public MachineryText ReadoutMain;
            public MachineryText ReadoutDetail;
            public MachineryText ReadoutStatus;
            public MachineryProgressBar KBar;
            public MachineryButton CalcBtn;
            public MachineryButton AssembleBtn;

            public GameGridInventory Output;

            // Cached UI state to avoid redundant SetText/SetValue/SetDisabled calls that trigger full PixelWindow.Validate().
            public string LastMain;
            public string LastDetail;
            public string LastStatus;
            public float LastKBarVal = -1f;
            public Color32 LastKBarColor;
            public int LastAssembleDisabled = -1;
            public int LastEjectTop = -1;
            public int LastEjectBot = -1;
            public int LastEjectImp = -1;
            public int LastEjectTu = -1;
        }

        private static readonly ConditionalWeakTable<GameItem, Ui> uis = new ConditionalWeakTable<GameItem, Ui>();

        // Well sprite overlay cache & per-well key so sprites only rebuild when contents change.
        private class WellLook
        {
            public string Key;
            public Sprite Sprite;
        }

        private static readonly ConditionalWeakTable<GameItem, WellLook> wellLooks =
            new ConditionalWeakTable<GameItem, WellLook>();

        private static readonly Dictionary<string, Sprite> wellSpriteCache = new Dictionary<string, Sprite>();
        private static bool placingOutput;
        private static bool stockingWell;
        private static bool assembling;

        // ---- lifecycle --------------------------------------------------------------------------------------------------

        public static void Enable()
        {
            ModHook.OnCreateTooltipLate += OnCreateTooltip;
            ModHook.OnGameLoadedLate += FixLoadedDevices;
            try
            {
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Assembly bench: spawn one", SpawnOne,
                    false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Assembly bench: full test kit",
                    SpawnTestKit, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Assembly bench: perfect Teller-Ulam kit",
                    SpawnPerfectTellerUlamKit, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Assembly bench: 3 process notes",
                    SpawnProcessNotes, false);
            }
            catch (Exception e)
            {
                Log.Error("assembly bench debug registration failed", e);
            }
        }

        public static void Disable()
        {
            ModHook.OnCreateTooltipLate -= OnCreateTooltip;
            ModHook.OnGameLoadedLate -= FixLoadedDevices;
        }

        private static void FixLoadedDevices()
        {
            try
            {
                if (EmporiumEntry.Instance == null)
                {
                    return;
                }

                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    if (IsDevice(item))
                    {
                        ApplyDeviceLookAndText(item);
                    }
                }

                if (ModHelper.GetModData(DreamToxinMod.MOD_ID, PERFECT_TU_FLAG_KEY, null) ==
                    AntibioticTestKit.FLAG_PENDING)
                {
                    ModHelper.SetModData(DreamToxinMod.MOD_ID, PERFECT_TU_FLAG_KEY, AntibioticTestKit.FLAG_GIVEN);
                    Log.Info("this save asked for the perfect Teller-Ulam materials kit");
                    SpawnPerfectTellerUlamKit();
                }
            }
            catch (Exception e)
            {
                Log.Error("refreshing loaded nuclear devices failed", e);
            }
        }

        public static void AddItems(ModItemDirectory directory)
        {
            directory.Add(ITEM_ID, CreateBench);
            directory.Add(DEV_GUN_ID, () => CreateDevice(DEV_GUN_ID));
            directory.Add(DEV_IMPLOSION_ID, () => CreateDevice(DEV_IMPLOSION_ID));
            directory.Add(DEV_THERMO_ID, () => CreateDevice(DEV_THERMO_ID));
            foreach (WellSpec spec in WellSpecs)
            {
                WellSpec s = spec;
                directory.Add(s.Id, () => CreateWell(s));
            }
        }

        // ---- physics & reading structures -------------------------------------------------------------------------------

        public class Reading
        {
            public int Tab;
            public double K;
            public double ConfinementUs;
            public double YieldKt;
            public double PrimaryYieldKt;
            public double SecondaryYieldKt;
            public double MassRatioX;
            public double CritMassKg;
            public double FuelKg;
            public double TamperKg;
            public double CompressionRho;
            public double BoostDeltaK;
            public bool IsBoosted;
            public bool IsDuCasing;
            public bool CanAssemble;
            public string Blocker; // localized warning or null
            public string Breakdown; // concise factor summary
        }

        public static double KMass(double x)
        {
            if (x <= 0.0)
            {
                return 0.0;
            }

            if (x < 0.4)
            {
                return K_QUAD_A * x + K_QUAD_B * x * x;
            }

            if (x <= 1.0)
            {
                return 1.0 - K_SLOPE * (1.0 - x);
            }

            return 1.0 + K_LOG_C * Math.Log(1.0 + K_SLOPE * (x - 1.0) / K_LOG_C);
        }

        private static double Cube(double v)
        {
            return v * v * v;
        }

        private static double Clamp01(double v)
        {
            return v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v);
        }

        public struct FissileSample
        {
            public double UKg;
            public double PuKg;
            public double U235Share; // U-235 / (U-235 + U-238)
            public double Pu240Share; // Pu-240 / (Pu-239 + Pu-240)
            public double FissilePurity; // (U + Pu) / total non-LiD liquid
            public double LidVolumeShare; // LiD / total liquid (for boosting)

            public double TotalKg
            {
                get { return UKg + PuKg; }
            }
        }

        private static FissileSample SampleWell(GameItem well, bool excludeLidFromFissile)
        {
            FissileSample s = new FissileSample();
            if (well == null)
            {
                return s;
            }

            long u235 = IaLiquids.Get(well, IsotopeSeparator.U235);
            long u238 = IaLiquids.Get(well, IsotopeSeparator.U238);
            long pu239 = IaLiquids.Get(well, IsotopeSeparator.PU239);
            long pu240 = IaLiquids.Get(well, IsotopeSeparator.PU240);
            long lid = IaLiquids.Get(well, IsotopeSeparator.LID);
            long total = WaterHelper.GetTotalVolume(well);
            long uTotal = u235 + u238;
            long puTotal = pu239 + pu240;
            s.UKg = uTotal / U_UL_PER_KG;
            s.PuKg = puTotal / PU_UL_PER_KG;
            s.U235Share = uTotal > 0 ? (double)u235 / uTotal : 0.0;
            s.Pu240Share = puTotal > 0 ? (double)pu240 / puTotal : 0.0;
            long denom = excludeLidFromFissile ? Math.Max(0L, total - lid) : total;
            s.FissilePurity = denom > 0 ? Math.Min(1.0, (double)(uTotal + puTotal) / denom) : 0.0;
            s.LidVolumeShare = total > 0 ? (double)lid / total : 0.0;
            return s;
        }

        private static FissileSample CombineSamples(FissileSample a, FissileSample b)
        {
            FissileSample c = new FissileSample();
            c.UKg = a.UKg + b.UKg;
            c.PuKg = a.PuKg + b.PuKg;
            c.U235Share = c.UKg > 0 ? (a.UKg * a.U235Share + b.UKg * b.U235Share) / c.UKg : 0.0;
            c.Pu240Share = c.PuKg > 0 ? (a.PuKg * a.Pu240Share + b.PuKg * b.Pu240Share) / c.PuKg : 0.0;
            double tot = a.TotalKg + b.TotalKg;
            c.FissilePurity = tot > 0 ? (a.TotalKg * a.FissilePurity + b.TotalKg * b.FissilePurity) / tot : 0.0;
            return c;
        }

        private static void TamperOf(GameItem well, out double duKg, out int ingots)
        {
            duKg = 0.0;
            ingots = 0;
            if (well == null)
            {
                return;
            }

            ingots = GetWellIngots(well);
            if (ingots > 0)
            {
                return;
            }

            long u235 = IaLiquids.Get(well, IsotopeSeparator.U235);
            long u238 = IaLiquids.Get(well, IsotopeSeparator.U238);
            long uTotal = u235 + u238;
            if (uTotal > 0 && (double)u235 / uTotal < DU_MAX_U235_SHARE)
            {
                duKg = uTotal / U_UL_PER_KG;
            }
        }

        private static double ConcFactor(FissileSample f)
        {
            double tot = f.TotalKg;
            if (tot <= 0.0)
            {
                return 0.0;
            }

            double wU = f.UKg / tot;
            double wPu = f.PuKg / tot;
            // For uranium: standard is 50% U-235, also penalized if diluted by non-uranium impurities.
            double gU = Cube(Clamp01(f.U235Share / U_STD_ENRICH)) * Cube(Clamp01(f.FissilePurity / PU_STD_PURITY));
            // For plutonium: standard is 90% Pu of liquid.
            double gPu = Cube(Clamp01(f.FissilePurity / PU_STD_PURITY));
            return wU * gU + wPu * gPu;
        }

        private static double MixFactor(double uKg, double puKg)
        {
            double tot = uKg + puKg;
            if (tot <= 0.0)
            {
                return 1.0;
            }

            double wU = uKg / tot;
            double wPu = puKg / tot;
            return 1.0 - 0.2 * wU * wPu;
        }

        private static double TamperedCritMass(double uKg, double puKg, double duKg, int ingots)
        {
            double tot = uKg + puKg;
            if (tot <= 0.0)
            {
                return CRIT_U_KG;
            }

            double wU = uKg / tot;
            double wPu = puKg / tot;
            double phiMetal = Clamp01(ingots / (double)TAMPER_MAX_INGOTS);
            double phiDu = Clamp01(duKg / TAMPER_DU_FULL_KG);
            double critU = CRIT_U_KG *
                           Math.Max(0.05, 1.0 - TAMPER_METAL_REDUCE * phiMetal - TAMPER_DU_REDUCE_U * phiDu);
            double critPu = CRIT_PU_KG *
                            Math.Max(0.05, 1.0 - TAMPER_METAL_REDUCE * phiMetal - TAMPER_DU_REDUCE_PU * phiDu);
            return wU * critU + wPu * critPu;
        }

        private static double InitiatorMatFactor(FissileSample init)
        {
            double tot = init.TotalKg;
            if (tot <= 0.0)
            {
                return 0.0;
            }

            double wU = init.UKg / tot;
            double wPu = init.PuKg / tot;
            double matPu = Math.Max(0.0, 1.0 - 3.0 * init.Pu240Share);
            return wU * 0.7 + wPu * matPu;
        }

        // ---- public pure calculators (shared with AssemblyCalculator) ---------------------------------------------------

        public static Reading CalcGun(FissileSample slug, FissileSample target, double duKg, int ingots, double tntMl,
            int bundles, double nitroValue)
        {
            Reading r = new Reading();
            r.Tab = TAB_GUN;
            r.CompressionRho = 1.0;
            FissileSample fuel = CombineSamples(slug, target);
            r.FuelKg = fuel.TotalKg;
            r.TamperKg = Math.Min(TAMPER_DU_FULL_KG, duKg) + Math.Min(TAMPER_MAX_INGOTS, ingots) * INGOT_MASS_KG;
            r.IsDuCasing = duKg > 0.0;

            if (r.FuelKg <= 0.0)
            {
                r.Blocker = Text.Get("bench_warn_no_fuel");
                return r;
            }

            double cappedFuelKg = Math.Min(GUN_MAX_FUEL_KG, r.FuelKg);
            r.CritMassKg = TamperedCritMass(fuel.UKg, fuel.PuKg, duKg, ingots);
            r.MassRatioX = cappedFuelKg / r.CritMassKg;
            double km = KMass(r.MassRatioX);
            double g = ConcFactor(fuel);
            double h = MixFactor(fuel.UKg, fuel.PuKg);

            // Propellant: TNT score a & nitrocellulose score b.
            double a = slug.TotalKg > 0.0 ? tntMl / (GUN_Z_ML_PER_KG * slug.TotalKg) : 0.0;
            double b = bundles > 0 ? nitroValue / (GUN_W_NITRO_PER_BUNDLE * bundles) : 0.0;
            double yProp = Math.Min(a, b);
            double pProp = yProp < 1.0 ? Cube(Math.Max(0.0, yProp)) : 1.0 + 0.05 * Math.Min(1.0, yProp - 1.0);

            // Pu-240 pre-detonation penalty.
            double wU = fuel.UKg / r.FuelKg;
            double wPu = fuel.PuKg / r.FuelKg;
            double qPu240 = wU + wPu * Math.Exp(-fuel.Pu240Share / 0.03);

            // Slug / Target ratio (ideal >= 0.5).
            double ratio = target.TotalKg > 0.0 ? slug.TotalKg / target.TotalKg : 0.0;
            double mRatio = ratio >= 0.5 ? 1.0 : Clamp01(ratio / 0.5);

            r.K = km * g * h * pProp * qPu240 * mRatio;
            r.ConfinementUs = T_FUEL_COEFF * cappedFuelKg + T_TAMPER_COEFF * r.TamperKg;
            r.YieldKt = r.K < 1.0 ? 0.0 : C_FISSION * Math.Exp(YIELD_EXP_A * (r.K - 1.0)) * r.ConfinementUs;

            if (r.FuelKg > GUN_MAX_FUEL_KG + 0.05)
            {
                r.Blocker = Text.Get("bench_warn_over_cap", Num(GUN_MAX_FUEL_KG, 0));
            }
            else if (slug.TotalKg <= 0.0 || target.TotalKg <= 0.0)
            {
                r.Blocker = Text.Get("bench_warn_gun_parts");
            }
            else if (bundles <= 0 || nitroValue <= 0.0)
            {
                r.Blocker = Text.Get("bench_warn_gun_prop");
            }
            else
            {
                r.CanAssemble = true;
                if (qPu240 < 0.7)
                {
                    r.Blocker = Text.Get("bench_hint_pu240");
                }
                else if (yProp < 1.0)
                {
                    r.Blocker = Text.Get("bench_hint_low_prop", Num(yProp * 100.0, 0));
                }
                else if (mRatio < 1.0)
                {
                    r.Blocker = Text.Get("bench_hint_slug_ratio", Num(ratio * 100.0, 0));
                }
            }

            r.Breakdown = Text.Get("bench_bd_gun", Num(km, 2), Num(g, 2), Num(pProp, 2), Num(mRatio, 2),
                Num(qPu240, 2));
            return r;
        }

        public static Reading CalcImplosion(FissileSample core, FissileSample init, double duKg, int ingots,
            double hmxMl, double tntMl, double totalLensMl, bool detonatorsReady)
        {
            Reading r = new Reading();
            r.Tab = TAB_IMPLOSION;
            FissileSample fuel = CombineSamples(core, init);
            r.FuelKg = fuel.TotalKg;
            r.TamperKg = Math.Min(TAMPER_DU_FULL_KG, duKg) + Math.Min(TAMPER_MAX_INGOTS, ingots) * INGOT_MASS_KG;
            r.IsDuCasing = duKg > 0.0;

            double expMl = hmxMl + tntMl;
            double lensPurity = totalLensMl > 0.0 ? Math.Min(1.0, expMl / totalLensMl) : 0.0;
            double sFast = expMl > 0.0 ? hmxMl / expMl : 0.0;
            double focus = expMl <= 0.0 ? 0.0 : (sFast <= 0.4 ? sFast / 0.4 : (1.0 - sFast) / 0.6);
            focus = Clamp01(focus);
            double L = focus * lensPurity;
            r.CompressionRho = (detonatorsReady && L >= 0.8) ? 1.0 + (L - 0.8) / 0.2 : 1.0;

            if (r.FuelKg <= 0.0)
            {
                r.Blocker = Text.Get("bench_warn_no_fuel");
                return r;
            }

            // Initiator effective mass multiplier A.
            double rInit = core.TotalKg > 0.0 ? init.TotalKg / core.TotalKg : 0.0;
            double initMatch = rInit <= 0.1 ? (rInit / 0.1) : (rInit <= 0.3 ? (0.3 - rInit) / 0.2 : 0.0);
            initMatch = Clamp01(initMatch);
            double matFactor = InitiatorMatFactor(init);
            double A = 1.0 + 2.0 * initMatch * matFactor;
            double effMass = core.TotalKg + Math.Min(INITIATOR_MAX_KG, init.TotalKg) * A;

            double baseCrit = TamperedCritMass(fuel.UKg, fuel.PuKg, duKg, ingots);
            r.CritMassKg = baseCrit / (r.CompressionRho * r.CompressionRho);
            r.MassRatioX = effMass / r.CritMassKg;
            double km = KMass(r.MassRatioX);
            double g = ConcFactor(fuel);
            double h = MixFactor(fuel.UKg, fuel.PuKg);

            double lensNeedMl = IMPLOSION_Z_ML_PER_KG * r.FuelKg;
            double yLens = lensNeedMl > 0.0 ? expMl / lensNeedMl : 0.0;
            double pLens = yLens < 1.0 ? Cube(Math.Max(0.0, yLens)) : 1.0 + 0.05 * Math.Min(1.0, yLens - 1.0);

            // Boosting via compressed LiD mixed into core (ideal 2% by volume, fades 2%-5%).
            double d = core.LidVolumeShare;
            double boostMatch = d <= 0.0 ? 0.0 : (d <= 0.02 ? d / 0.02 : (d <= 0.05 ? (0.05 - d) / 0.03 : 0.0));
            boostMatch = Clamp01(boostMatch);
            r.BoostDeltaK = 0.137 * boostMatch;
            r.IsBoosted = d > 0.001;

            r.K = km * g * h * focus * pLens + r.BoostDeltaK;
            r.ConfinementUs = T_FUEL_COEFF * Math.Min(IMPLOSION_MAX_FUEL_KG, r.FuelKg) + T_TAMPER_COEFF * r.TamperKg;
            r.YieldKt = r.K < 1.0 ? 0.0 : C_FISSION * Math.Exp(YIELD_EXP_A * (r.K - 1.0)) * r.ConfinementUs;

            if (!detonatorsReady)
            {
                r.Blocker = Text.Get("bench_warn_detonators", DETONATOR_MIN_KJ);
            }
            else if (r.FuelKg > IMPLOSION_MAX_FUEL_KG + 0.05)
            {
                r.Blocker = Text.Get("bench_warn_over_cap", Num(IMPLOSION_MAX_FUEL_KG, 0));
            }
            else if (init.TotalKg > INITIATOR_MAX_KG + 0.05)
            {
                r.Blocker = Text.Get("bench_warn_init_cap", Num(INITIATOR_MAX_KG, 0));
            }
            else if (core.TotalKg <= 0.0)
            {
                r.Blocker = Text.Get("bench_warn_no_core");
            }
            else if (expMl <= 0.0)
            {
                r.Blocker = Text.Get("bench_warn_no_lens");
            }
            else
            {
                r.CanAssemble = true;
                if (L < 0.8)
                {
                    r.Blocker = Text.Get("bench_hint_lens_quality", Num(L * 100.0, 0));
                }
                else if (yLens < 1.0)
                {
                    r.Blocker = Text.Get("bench_hint_lens_short", Num(yLens * 100.0, 0));
                }
                else if (r.BoostDeltaK > 0.005)
                {
                    r.Blocker = Text.Get("bench_hint_boosted", Num(r.BoostDeltaK, 3));
                }
            }

            r.Breakdown = Text.Get("bench_bd_imp", Num(r.CompressionRho, 2), Num(focus, 2), Num(pLens, 2), Num(A, 2));
            return r;
        }

        public static Reading CalcThermo(bool hasPrimary, double priK, double priYieldKt,
            double duKg, int ingots, double fusionKg, double fusionPurity, FissileSample spark)
        {
            Reading r = new Reading();
            r.Tab = TAB_THERMO;
            r.CompressionRho = 2.0; // Radiation implosion always gives full compression
            r.PrimaryYieldKt = hasPrimary ? priYieldKt : 0.0;
            r.FuelKg = fusionKg + spark.TotalKg;
            r.TamperKg = Math.Min(TAMPER_DU_FULL_KG, duKg) + Math.Min(TAMPER_MAX_INGOTS, ingots) * INGOT_MASS_KG;
            r.IsDuCasing = duKg > 0.0;

            if (!hasPrimary)
            {
                r.Blocker = Text.Get("bench_warn_no_primary");
                return r;
            }

            if (fusionKg <= 0.0 || spark.TotalKg <= 0.0)
            {
                r.YieldKt = r.PrimaryYieldKt;
                r.Blocker = Text.Get("bench_warn_tu_parts");
                return r;
            }

            // Primary adequacy p_primary (benchmark: K >= 1.2, Yield >= 25 kt).
            double aPri = Math.Max(0.0, (priK - 1.0) / 0.2);
            double bPri = priYieldKt / 25.0;
            double yPri = Math.Min(aPri, bPri);
            double pPri = yPri < 1.0 ? Cube(Math.Max(0.0, yPri)) : 1.0 + 0.01 * Math.Min(1.0, (yPri - 1.0) / 2.0);

            double gFusion = Cube(Clamp01(fusionPurity / FUSION_STD_PURITY));

            // Sparkplug effective mass (ideal 1% of fusion fuel mass).
            double rSpark = fusionKg > 0.0 ? spark.TotalKg / fusionKg : 0.0;
            double sparkMatch = rSpark <= 0.01 ? (rSpark / 0.01) : (rSpark <= 0.03 ? (0.03 - rSpark) / 0.02 : 0.0);
            sparkMatch = Clamp01(sparkMatch);
            double matFactor = InitiatorMatFactor(spark);
            double A = 1.0 + 2.0 * sparkMatch * matFactor;

            double baseCrit = TamperedCritMass(spark.UKg, spark.PuKg, duKg, ingots);
            r.CritMassKg = baseCrit / 4.0;
            r.MassRatioX = (Math.Min(SPARKPLUG_MAX_KG, spark.TotalKg) * A) / r.CritMassKg;
            double km = KMass(r.MassRatioX);
            double gSpark = ConcFactor(spark);
            double hSpark = MixFactor(spark.UKg, spark.PuKg);

            r.K = km * gSpark * hSpark * gFusion * pPri;
            double cappedFusion = Math.Min(FUSION_MAX_KG, fusionKg);
            r.ConfinementUs = T_FUEL_COEFF * (cappedFusion + spark.TotalKg) + T_TAMPER_COEFF * r.TamperKg;
            r.SecondaryYieldKt = r.K < 1.0
                ? 0.0
                : C_FUSION * cappedFusion * Math.Exp(YIELD_EXP_A * (r.K - 1.0)) * r.ConfinementUs;
            r.YieldKt = r.PrimaryYieldKt + r.SecondaryYieldKt;

            if (spark.TotalKg > SPARKPLUG_MAX_KG + 0.05)
            {
                r.Blocker = Text.Get("bench_warn_spark_cap", Num(SPARKPLUG_MAX_KG, 0));
            }
            else if (fusionKg > FUSION_MAX_KG + 0.5)
            {
                r.Blocker = Text.Get("bench_warn_fusion_cap", Num(FUSION_MAX_KG, 0));
            }
            else
            {
                r.CanAssemble = true;
                if (yPri < 1.0)
                {
                    r.Blocker = Text.Get("bench_hint_pri_weak", Num(yPri * 100.0, 0));
                }
                else if (gFusion < 0.99)
                {
                    r.Blocker = Text.Get("bench_hint_fusion_impure", Num(fusionPurity * 100.0, 0));
                }
            }

            r.Breakdown = Text.Get("bench_bd_tu", Num(pPri, 3), Num(gFusion, 2), Num(A, 2),
                Num(r.SecondaryYieldKt / 1000.0, 2));
            return r;
        }

        // ---- reading live bench slots -----------------------------------------------------------------------------------

        private static Reading ReadActiveTab(Ui ui)
        {
            int tab = ui.Tabs != null ? ui.Tabs.selected : TAB_GUN;
            if (tab == TAB_GUN)
            {
                return ReadGun(ui);
            }

            if (tab == TAB_IMPLOSION)
            {
                return ReadImplosion(ui);
            }

            return ReadThermo(ui);
        }

        private static Reading ReadGun(Ui ui)
        {
            FissileSample slug = SampleWell(ui.GunSlug.childItem, false);
            FissileSample target = SampleWell(ui.GunTarget.childItem, false);
            double duTop, duBot;
            int ingTop, ingBot;
            TamperOf(ui.GunTamperTop.childItem, out duTop, out ingTop);
            TamperOf(ui.GunTamperBot.childItem, out duBot, out ingBot);
            double tntMl = 0.0;
            int bundles = 0;
            double nitro = 0.0;
            foreach (GameItem item in ui.GunPropellant.childItems)
            {
                if (item == null)
                {
                    continue;
                }

                if (item.identifier == Dynamite.ITEM_ID)
                {
                    bundles++;
                    tntMl += (IaLiquids.Get(item, FlavorChemistry.TNT) + IaLiquids.Get(item, FlavorChemistry.HMX)) /
                             1000.0;
                }
                else if (Nitrocellulose.IsNitrocellulose(item))
                {
                    nitro += Nitrocellulose.PowderOf(item);
                }
            }

            return CalcGun(slug, target, duTop + duBot, ingTop + ingBot, tntMl, bundles, nitro);
        }

        private static Reading ReadImplosion(Ui ui)
        {
            FissileSample core = SampleWell(ui.ImpCore.childItem, true);
            FissileSample init = SampleWell(ui.ImpInitiator.childItem, false);
            double du;
            int ingots;
            TamperOf(ui.ImpTamper.childItem, out du, out ingots);
            GameItem lens = ui.ImpLens.childItem;
            double hmxMl = lens != null ? IaLiquids.Get(lens, FlavorChemistry.HMX) / 1000.0 : 0.0;
            double tntMl = lens != null ? IaLiquids.Get(lens, FlavorChemistry.TNT) / 1000.0 : 0.0;
            double totalLensMl = lens != null ? WaterHelper.GetTotalVolume(lens) / 1000.0 : 0.0;
            bool detReady = true;
            for (int i = 0; i < 4; i++)
            {
                GameItem batt = ui.ImpDetonators[i].childItem;
                if (batt == null || PowerHelper.GetAvailableEnergyFromItem(batt, false) < DETONATOR_MIN_KJ)
                {
                    detReady = false;
                    break;
                }
            }

            return CalcImplosion(core, init, du, ingots, hmxMl, tntMl, totalLensMl, detReady);
        }

        private static Reading ReadThermo(Ui ui)
        {
            GameItem pri = ui.TuPrimary.childItem;
            bool hasPri = pri != null && pri.identifier == DEV_IMPLOSION_ID;
            double priK = hasPri ? ReadDoubleTag(pri, DEV_K_TAG) : 0.0;
            double priYield = hasPri ? ReadDoubleTag(pri, DEV_YIELD_TAG) : 0.0;
            double du;
            int ingots;
            TamperOf(ui.TuTamper.childItem, out du, out ingots);
            GameItem fus = ui.TuFusion.childItem;
            long lidUl = fus != null ? IaLiquids.Get(fus, IsotopeSeparator.LID) : 0;
            long totalFusUl = fus != null ? WaterHelper.GetTotalVolume(fus) : 0;
            double fusionKg = lidUl / LID_UL_PER_KG;
            double fusionPurity = totalFusUl > 0 ? (double)lidUl / totalFusUl : 0.0;
            FissileSample spark = SampleWell(ui.TuSparkplug.childItem, false);
            return CalcThermo(hasPri, priK, priYield, du, ingots, fusionKg, fusionPurity, spark);
        }

        // Snapshot for AssemblyCalculator so it opens pre-filled with the bench's active tab and contents.
        public class CalcSnapshot
        {
            public int Tab;
            public bool UsePu;
            public double FuelAKg; // Gun: slug; Implosion: core; TU: fusion fuel kg
            public double FuelBKg; // Gun: target; Implosion: initiator; TU: sparkplug kg
            public double EnrichPct; // U-235 % or Pu purity %
            public double Pu240Pct; // Pu-240 %
            public bool DuTamper;
            public double TamperPct; // 0..100%
            public double PropOrLensPct; // Gun: propellant adequacy %; Implosion: lens HMX share %
            public double LensSupplyPct; // Implosion: lens volume adequacy %
            public double BoostLidPct; // Implosion: core LiD % (0..5%)
            public double PrimaryK; // TU: primary K
            public double PrimaryYieldKt; // TU: primary yield kt
        }

        public static CalcSnapshot SnapshotOf(GameItem machine)
        {
            CalcSnapshot s = new CalcSnapshot();
            s.Tab = TAB_GUN;
            s.UsePu = false;
            s.FuelAKg = 10.0;
            s.FuelBKg = 20.0;
            s.EnrichPct = 55.0;
            s.Pu240Pct = 5.0;
            s.DuTamper = true;
            s.TamperPct = 100.0;
            s.PropOrLensPct = 100.0;
            s.LensSupplyPct = 100.0;
            s.BoostLidPct = 0.0;
            s.PrimaryK = 1.26;
            s.PrimaryYieldKt = 40.0;

            Ui ui;
            if (machine == null || !uis.TryGetValue(machine, out ui))
            {
                return s;
            }

            s.Tab = ui.Tabs != null ? ui.Tabs.selected : TAB_GUN;
            if (s.Tab == TAB_GUN)
            {
                FissileSample slug = SampleWell(ui.GunSlug.childItem, false);
                FissileSample target = SampleWell(ui.GunTarget.childItem, false);
                FissileSample fuel = CombineSamples(slug, target);
                if (fuel.TotalKg > 0.01)
                {
                    s.UsePu = fuel.PuKg > fuel.UKg;
                    s.FuelAKg = Math.Min(GUN_MAX_FUEL_KG, slug.TotalKg);
                    s.FuelBKg = Math.Min(GUN_MAX_FUEL_KG, target.TotalKg);
                    s.EnrichPct = s.UsePu ? fuel.FissilePurity * 100.0 : fuel.U235Share * 100.0;
                    s.Pu240Pct = fuel.Pu240Share * 100.0;
                }

                double duTop, duBot;
                int ingTop, ingBot;
                TamperOf(ui.GunTamperTop.childItem, out duTop, out ingTop);
                TamperOf(ui.GunTamperBot.childItem, out duBot, out ingBot);
                if (duTop + duBot > 0.01)
                {
                    s.DuTamper = true;
                    s.TamperPct = Math.Min(100.0, (duTop + duBot) / TAMPER_DU_FULL_KG * 100.0);
                }
                else if (ingTop + ingBot > 0)
                {
                    s.DuTamper = false;
                    s.TamperPct = Math.Min(100.0, (ingTop + ingBot) / (double)TAMPER_MAX_INGOTS * 100.0);
                }
            }
            else if (s.Tab == TAB_IMPLOSION)
            {
                s.UsePu = true;
                s.FuelAKg = 6.0;
                s.FuelBKg = 0.6;
                s.EnrichPct = 95.0;
                s.PropOrLensPct = 40.0;
                FissileSample core = SampleWell(ui.ImpCore.childItem, true);
                FissileSample init = SampleWell(ui.ImpInitiator.childItem, false);
                FissileSample fuel = CombineSamples(core, init);
                if (fuel.TotalKg > 0.01)
                {
                    s.UsePu = fuel.PuKg >= fuel.UKg;
                    s.FuelAKg = Math.Min(IMPLOSION_MAX_FUEL_KG, core.TotalKg);
                    s.FuelBKg = Math.Min(INITIATOR_MAX_KG, init.TotalKg);
                    s.EnrichPct = s.UsePu ? fuel.FissilePurity * 100.0 : fuel.U235Share * 100.0;
                    s.Pu240Pct = fuel.Pu240Share * 100.0;
                    s.BoostLidPct = Math.Min(5.0, core.LidVolumeShare * 100.0);
                }

                double du;
                int ingots;
                TamperOf(ui.ImpTamper.childItem, out du, out ingots);
                if (du > 0.01)
                {
                    s.DuTamper = true;
                    s.TamperPct = Math.Min(100.0, du / TAMPER_DU_FULL_KG * 100.0);
                }
                else if (ingots > 0)
                {
                    s.DuTamper = false;
                    s.TamperPct = Math.Min(100.0, ingots / (double)TAMPER_MAX_INGOTS * 100.0);
                }

                GameItem lens = ui.ImpLens.childItem;
                if (lens != null)
                {
                    long hmx = IaLiquids.Get(lens, FlavorChemistry.HMX);
                    long tnt = IaLiquids.Get(lens, FlavorChemistry.TNT);
                    if (hmx + tnt > 0)
                    {
                        s.PropOrLensPct = 100.0 * hmx / (hmx + tnt);
                    }
                }
            }
            else
            {
                s.UsePu = true;
                s.FuelAKg = 500.0;
                s.FuelBKg = 5.0;
                s.EnrichPct = 95.0;
                GameItem pri = ui.TuPrimary.childItem;
                if (pri != null && pri.identifier == DEV_IMPLOSION_ID)
                {
                    s.PrimaryK = ReadDoubleTag(pri, DEV_K_TAG);
                    s.PrimaryYieldKt = ReadDoubleTag(pri, DEV_YIELD_TAG);
                }

                GameItem fus = ui.TuFusion.childItem;
                long lidUl = fus != null ? IaLiquids.Get(fus, IsotopeSeparator.LID) : 0;
                if (lidUl > 0)
                {
                    s.FuelAKg = Math.Min(FUSION_MAX_KG, lidUl / LID_UL_PER_KG);
                }

                FissileSample spark = SampleWell(ui.TuSparkplug.childItem, false);
                if (spark.TotalKg > 0.01)
                {
                    s.UsePu = spark.PuKg >= spark.UKg;
                    s.FuelBKg = Math.Min(SPARKPLUG_MAX_KG, spark.TotalKg);
                    s.EnrichPct = s.UsePu ? spark.FissilePurity * 100.0 : spark.U235Share * 100.0;
                    s.Pu240Pct = spark.Pu240Share * 100.0;
                }

                double du;
                int ingots;
                TamperOf(ui.TuTamper.childItem, out du, out ingots);
                if (du > 0.01)
                {
                    s.DuTamper = true;
                    s.TamperPct = Math.Min(100.0, du / TAMPER_DU_FULL_KG * 100.0);
                }
                else if (ingots > 0)
                {
                    s.DuTamper = false;
                    s.TamperPct = Math.Min(100.0, ingots / (double)TAMPER_MAX_INGOTS * 100.0);
                }
            }

            return s;
        }

        // ---- bench creation & UI layout ---------------------------------------------------------------------------------

        public static GameItem CreateBench()
        {
            Ui ui = new Ui();
            ui.Tabs = new MachineryTabs();

            // ==== Tab 0: Gun-type (horizontal cutaway blueprint, 268x148) ====
            ui.GunPropellant = new GameGridInventory(6, 5);
            ui.GunSlug = WellSlot(WELL_SLUG);
            ui.GunTarget = WellSlot(WELL_TARGET);
            ui.GunTamperTop = WellSlot(WELL_TAMPER_TOP);
            ui.GunTamperBot = WellSlot(WELL_TAMPER_BOT);
            ui.GunEjectTop = new MachineryButton(Text.Get("bench_btn_eject_ingot"), null, 30, 12);
            ui.GunEjectBot = new MachineryButton(Text.Get("bench_btn_eject_ingot"), null, 30, 12);

            BlueprintCanvas gunPage = new BlueprintCanvas(BP_W, BP_H, BP_GUN);
            gunPage.Place(LabelLeft("bench_slot_propellant"), 16, 20);
            gunPage.Place(ui.GunPropellant, 16, 34);
            gunPage.Place(LabelLeft("bench_slot_slug"), 124, 45);
            gunPage.Place(ui.GunSlug, 120, 58);
            gunPage.Place(LabelLeft("bench_slot_tamper_top"), 192, 18);
            gunPage.Place(ui.GunTamperTop, 192, 30);
            gunPage.Place(ui.GunEjectTop, 226, 32);
            gunPage.Place(ui.GunTarget, 192, 58);
            gunPage.Place(LabelLeft("bench_slot_target"), 228, 69);
            gunPage.Place(ui.GunTamperBot, 192, 102);
            gunPage.Place(ui.GunEjectBot, 226, 104);
            gunPage.Place(LabelLeft("bench_slot_tamper_bot"), 192, 120);
            ui.Tabs.AddTab(Text.Get("bench_tab_gun"), gunPage);

            // ==== Tab 1: Implosion-Boosted (concentric cutaway blueprint, 268x148) ====
            ui.ImpTamper = WellSlot(WELL_TAMPER_RING);
            ui.ImpEjectTamper = new MachineryButton(Text.Get("bench_btn_eject_ingot"), null, 36, 12);
            for (int i = 0; i < 4; i++)
            {
                ui.ImpDetonators[i] = new GameSlotInventory(1, 1, false, false);
                ui.ImpDetonators[i].SetMachineryStyle();
            }

            ui.ImpLens = WellSlot(WELL_LENS);
            ui.ImpCore = WellSlot(WELL_CORE);
            ui.ImpInitiator = WellSlot(WELL_INITIATOR);

            BlueprintCanvas impPage = new BlueprintCanvas(BP_W, BP_H, BP_IMPLOSION);
            impPage.Place(LabelLeft("bench_slot_tamper"), 16, 31);
            impPage.Place(ui.ImpTamper, 17, 46);
            impPage.Place(ui.ImpEjectTamper, 15, 83);
            // 4 compact square detonator battery slots at N, S, W, E
            impPage.Place(LabelLeft("bench_slot_det_n"), 120, 12);
            impPage.Place(ui.ImpDetonators[0], 152, 8);
            impPage.Place(LabelLeft("bench_slot_det_s"), 120, 127);
            impPage.Place(ui.ImpDetonators[1], 152, 124);
            impPage.Place(LabelLeft("bench_slot_det_w"), 68, 53);
            impPage.Place(ui.ImpDetonators[2], 74, 66);
            impPage.Place(LabelLeft("bench_slot_det_e"), 224, 53);
            impPage.Place(ui.ImpDetonators[3], 230, 66);
            // Concentric cutaway wells: Lens -> Core -> Initiator
            impPage.Place(LabelLeft("bench_slot_lens"), 102, 43);
            impPage.Place(ui.ImpLens, 106, 58);
            impPage.Place(LabelLeft("bench_slot_core"), 150, 43);
            impPage.Place(ui.ImpCore, 144, 58);
            impPage.Place(LabelLeft("bench_slot_initiator"), 180, 52);
            impPage.Place(ui.ImpInitiator, 184, 66);
            ui.Tabs.AddTab(Text.Get("bench_tab_implosion"), impPage);

            // ==== Tab 2: Teller-Ulam (vertical nested cutaway blueprint, 268x148) ====
            ui.TuPrimary = new GameSlotInventory(2, 2, false, false);
            ui.TuPrimary.SetMachineryStyle();
            ui.TuTamper = WellSlot(WELL_TAMPER_SEC);
            ui.TuEjectTamper = new MachineryButton(Text.Get("bench_btn_eject_ingot"), null, 34, 12);
            ui.TuFusion = WellSlot(WELL_FUSION);
            ui.TuSparkplug = WellSlot(WELL_SPARKPLUG);

            BlueprintCanvas tuPage = new BlueprintCanvas(BP_W, BP_H, BP_THERMO);
            // Top: Primary circular chamber
            tuPage.Place(ui.TuPrimary, 118, 12);
            tuPage.Place(LabelLeft("bench_slot_primary"), 158, 22);
            // Bottom: Triple-nested Secondary (Outer Tamper -> Middle Fusion Fuel -> Inner Sparkplug)
            tuPage.Place(LabelLeft("bench_slot_tamper"), 26, 65);
            tuPage.Place(ui.TuTamper, 34, 80);
            tuPage.Place(ui.TuEjectTamper, 33, 116);
            tuPage.Place(LabelLeft("bench_slot_fusion"), 88, 72);
            tuPage.Place(ui.TuFusion, 96, 84);
            tuPage.Place(LabelLeft("bench_slot_sparkplug"), 182, 98);
            tuPage.Place(ui.TuSparkplug, 160, 80);
            ui.Tabs.AddTab(Text.Get("bench_tab_thermo"), tuPage);

            // ==== Bottom live readout strip ====
            ui.ReadoutMain = new MachineryText("", 7, HorizontalAlignmentOptions.Left, false);
            ui.KBar = new MachineryProgressBar(0f, 220);
            ui.ReadoutDetail = new MachineryText("", 6, HorizontalAlignmentOptions.Left, false);
            ui.ReadoutStatus = new MachineryText("", 6, HorizontalAlignmentOptions.Left, false);
            ui.CalcBtn = new MachineryButton(Text.Get("bench_btn_calculator"), null, 72);
            ui.AssembleBtn = new MachineryButton(Text.Get("bench_btn_assemble"), null, 72);

            MachineryStack actionRow = new MachineryStack(false, 6).SetMainAlign(MachineryStack.Align.Start);
            actionRow.Add(ui.CalcBtn);
            actionRow.Add(ui.AssembleBtn);

            MachineryStack bottomBar = new MachineryStack(true, 2).SetAlign(MachineryStack.Align.Start);
            bottomBar.Add(ui.ReadoutMain);
            bottomBar.Add(ui.KBar);
            bottomBar.Add(ui.ReadoutDetail);
            bottomBar.Add(ui.ReadoutStatus);
            bottomBar.Add(actionRow);

            MachineryStack mainStack = new MachineryStack(true, 4).SetAlign(MachineryStack.Align.Start);
            mainStack.Add(ui.Tabs);
            mainStack.Add(bottomBar);

            ui.Output = new GameGridInventory(4, 5);

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(Text.Get("bench_panel_assembly"), mainStack, "assembly", true),
                MachineHelper.Panel(Text.Get("bench_panel_output"), ui.Output, "output", true));

            GameItem machine = ItemDirectory.CreateEmptyItem(ITEM_ID).SetContentWindow(window);
            uis.Remove(machine);
            uis.Add(machine, ui);
            try
            {
                ApplyBenchText(machine);
                machine.onLoaded =
                    (Action<GameItem>)Delegate.Combine(machine.onLoaded, (Action<GameItem>)ApplyBenchText);
                machine.unitValue = VALUE;
                machine.SetGameItemType("MACHINE");
                machine.EnableTag("CONTAINER_TAG", false);
                AudioHelper.InitMetalMachine(machine);
                BeerSprites.Apply(machine, SPRITE);

                // Slot rules.
                ui.GunPropellant.mayInventoryAddItemFunc = (GameItem it, GameInventory _) =>
                    GeneralHelper.IsItemOwned(it) &&
                    (it.identifier == Dynamite.ITEM_ID || Nitrocellulose.IsNitrocellulose(it));
                ui.GunPropellant.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 3;

                for (int i = 0; i < 4; i++)
                {
                    GameSlotInventory det = ui.ImpDetonators[i];
                    det.mayInventoryAddItemFunc = (GameItem it, GameInventory _) =>
                        GeneralHelper.IsItemOwned(it) && PowerHelper.GetAvailableEnergyFromItem(it, false) > 0;
                    det.SetBackgroundFadeSprite("Items/items_tool", "battery100");
                    det.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 2;
                }

                ui.TuPrimary.mayInventoryAddItemFunc = (GameItem it, GameInventory _) =>
                    GeneralHelper.IsItemOwned(it) && it.identifier == DEV_IMPLOSION_ID;
                ui.TuPrimary.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 3;

                ui.Output.mayInventoryAddItemFunc = (GameItem _, GameInventory __) => placingOutput;

                // Button callbacks.
                ui.Tabs.onChanged += delegate { ShowWindow(machine, ui); };
                ui.CalcBtn.SetCallback(delegate { AssemblyCalculator.Open(machine); });
                ui.AssembleBtn.SetCallback(delegate
                {
                    Assemble(machine, ui);
                    ShowWindow(machine, ui);
                });
                ui.GunEjectTop.SetCallback(delegate
                {
                    EjectIngots(ui.GunTamperTop.childItem);
                    ShowWindow(machine, ui);
                });
                ui.GunEjectBot.SetCallback(delegate
                {
                    EjectIngots(ui.GunTamperBot.childItem);
                    ShowWindow(machine, ui);
                });
                ui.ImpEjectTamper.SetCallback(delegate
                {
                    EjectIngots(ui.ImpTamper.childItem);
                    ShowWindow(machine, ui);
                });
                ui.TuEjectTamper.SetCallback(delegate
                {
                    EjectIngots(ui.TuTamper.childItem);
                    ShowWindow(machine, ui);
                });

                // Every second: ensure all built-in recessed wells are stocked & owned, refresh visuals if window is open.
                machine.onOneSecondItemFunc = delegate(GameItem item, GameInventory inv, SlotMarker marker)
                {
                    try
                    {
                        StockWells(item, ui);
                        if (UiGuard.Shown(item))
                        {
                            ShowWindow(item, ui);
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Error("assembly bench tick failed", e);
                    }
                };
                UiGuard.Register(machine, delegate
                {
                    StockWells(machine, ui);
                    ShowWindow(machine, ui);
                });
                ModHelper.SetSource(machine, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + ITEM_ID + " failed", e);
            }

            return machine;
        }

        private static MachineryText LabelLeft(string locKey)
        {
            return new MachineryText(Text.Get(locKey), 5, HorizontalAlignmentOptions.Left, false);
        }

        private static GameSlotInventory WellSlot(string wellId)
        {
            WellSpec spec = SpecOf(wellId);
            GameSlotInventory slot = new GameSlotInventory(spec.GridW, spec.GridH, false, false);
            slot.SetMachineryStyle();
            slot.mayInventoryAddItemFunc = (GameItem it, GameInventory _) =>
                stockingWell && it != null && it.identifier == wellId;
            slot.mayInventoryRemoveItemFunc = (GameItem _, GameInventory __) => false;
            slot.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 1;
            return slot;
        }

        private static void ApplyBenchText(GameItem machine)
        {
            if (machine == null)
            {
                return;
            }

            machine.name = Text.Get("assembly_bench_name");
            machine.shortDescription = Text.Get("assembly_bench_desc");
            machine.flavorText = "";
        }

        private static void StockWells(GameItem machine, Ui ui)
        {
            bool owned = GeneralHelper.IsItemOwned(machine);
            EnsureWell(ui.GunSlug, WELL_SLUG, owned);
            EnsureWell(ui.GunTarget, WELL_TARGET, owned);
            EnsureWell(ui.GunTamperTop, WELL_TAMPER_TOP, owned);
            EnsureWell(ui.GunTamperBot, WELL_TAMPER_BOT, owned);
            EnsureWell(ui.ImpTamper, WELL_TAMPER_RING, owned);
            EnsureWell(ui.ImpLens, WELL_LENS, owned);
            EnsureWell(ui.ImpCore, WELL_CORE, owned);
            EnsureWell(ui.ImpInitiator, WELL_INITIATOR, owned);
            EnsureWell(ui.TuTamper, WELL_TAMPER_SEC, owned);
            EnsureWell(ui.TuFusion, WELL_FUSION, owned);
            EnsureWell(ui.TuSparkplug, WELL_SPARKPLUG, owned);
        }

        private static void EnsureWell(GameSlotInventory slot, string wellId, bool owned)
        {
            if (slot == null)
            {
                return;
            }

            if (slot.childItem == null)
            {
                GameItem well = DirectoryMaster.Item(wellId, true);
                if (well == null)
                {
                    return;
                }

                if (owned)
                {
                    ModHelper.SetItemOwnerShip(well, true);
                }

                stockingWell = true;
                try
                {
                    GraphUtils.TryAcceptAll(slot, well);
                }
                finally
                {
                    stockingWell = false;
                }

                UpdateWellLook(well);
            }
            else if (GeneralHelper.IsItemOwned(slot.childItem) != owned)
            {
                GeneralHelper.SetItemOwned(slot.childItem, owned);
            }
        }

        public static void SyncWellOwnership(GameItem machine, bool own)
        {
            Ui ui;
            if (machine == null || !uis.TryGetValue(machine, out ui))
            {
                return;
            }

            foreach (GameSlotInventory slot in AllWellSlots(ui))
            {
                if (slot != null && slot.childItem != null)
                {
                    GeneralHelper.SetItemOwned(slot.childItem, own);
                }
            }
        }

        private static GameSlotInventory[] AllWellSlots(Ui ui)
        {
            return new GameSlotInventory[]
            {
                ui.GunSlug, ui.GunTarget, ui.GunTamperTop, ui.GunTamperBot,
                ui.ImpTamper, ui.ImpLens, ui.ImpCore, ui.ImpInitiator,
                ui.TuTamper, ui.TuFusion, ui.TuSparkplug,
            };
        }

        // ---- built-in recessed well items -------------------------------------------------------------------------------

        public static GameItem CreateWell(WellSpec spec)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(spec.Id);
            try
            {
                ApplyWellText(item, spec);
                item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded,
                    (Action<GameItem>)delegate(GameItem loaded)
                    {
                        ApplyWellText(loaded, spec);
                        UpdateWellLook(loaded);
                    });
                item.SetGameItemType("TOOL");
                WaterHelper.InitLiquidContainerItem(item, spec.CapacityMl, 0, false, true);
                item.unitValue = 0;
                AudioHelper.InitSolidMetal(item);
                BeerSprites.Apply(item, spec.Id);
                item.getItemSpriteModifierForItemFunc = (GameItem self) => WellSpriteLayers(self);
                Action<GameItem, GameInventory, SlotMarker> tick = item.onOneSecondItemFunc;
                item.onOneSecondItemFunc = delegate(GameItem self, GameInventory inv, SlotMarker marker)
                {
                    if (tick != null)
                    {
                        tick(self, inv, marker);
                    }

                    UpdateWellLook(self);
                };
                ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create well " + spec.Id + " failed", e);
            }

            return item;
        }

        private static void ApplyWellText(GameItem item, WellSpec spec)
        {
            if (item == null || spec == null)
            {
                return;
            }

            item.name = Text.Get(spec.NameKey);
            item.shortDescription = Text.Get(spec.HintKey);
            item.flavorText = "";
        }

        public static int GetWellIngots(GameItem well)
        {
            return well != null && well.IsTag(WELL_INGOTS_TAG)
                ? Math.Max(0, well.GetTagReadonly(WELL_INGOTS_TAG).GetInt())
                : 0;
        }

        public static void SetWellIngots(GameItem well, int count)
        {
            if (well == null)
            {
                return;
            }

            int clamped = Math.Max(0, count);
            well.ModifyTag(WELL_INGOTS_TAG, delegate(TagState state) { state.Enable().SetInt(clamped); }, true);
            if (clamped == 0)
            {
                SetWellIngotPurities(well, null);
            }

            UpdateWellLook(well);
        }

        private static List<string> GetWellIngotPurities(GameItem well)
        {
            List<string> list = new List<string>();
            if (well == null || !well.IsTag(WELL_INGOT_PURITIES_TAG))
            {
                return list;
            }

            string raw = well.GetTagReadonly(WELL_INGOT_PURITIES_TAG).GetString();
            if (string.IsNullOrEmpty(raw))
            {
                return list;
            }

            foreach (string part in raw.Split(','))
            {
                list.Add(part);
            }

            return list;
        }

        private static void SetWellIngotPurities(GameItem well, List<string> purities)
        {
            if (well == null)
            {
                return;
            }

            string joined = (purities != null && purities.Count > 0) ? string.Join(",", purities.ToArray()) : "";
            well.ModifyTag(WELL_INGOT_PURITIES_TAG, delegate(TagState state) { state.Enable().SetString(joined); },
                true);
        }

        public static bool CanLoadIngotIntoWell(GameItem ingot, GameItem well)
        {
            if (ingot == null || well == null || !ingot.IsTag("INGOT_PURITY_TAG") || !GeneralHelper.IsItemOwned(ingot))
            {
                return false;
            }

            WellSpec spec = SpecOf(well.identifier);
            if (spec == null || !spec.IsTamper)
            {
                return false;
            }

            if (WaterHelper.GetTotalVolume(well) > 0)
            {
                return false;
            }

            return GetWellIngots(well) < spec.MaxIngots;
        }

        public static void LoadIngotIntoWell(GameItem ingot, GameItem well)
        {
            try
            {
                if (!CanLoadIngotIntoWell(ingot, well))
                {
                    return;
                }

                string purity = IngotPurityHelper.GetPurity(ingot) ?? "";
                if (ingot.parentInventory != null)
                {
                    ingot.parentInventory.Expel(ingot);
                }

                ingot.Destroy();
                int prevCount = GetWellIngots(well);
                List<string> purities = GetWellIngotPurities(well);
                while (purities.Count < prevCount)
                {
                    purities.Add("");
                }

                purities.Add(purity);
                SetWellIngotPurities(well, purities);
                SetWellIngots(well, prevCount + 1);
                PlaySound("modding1");
                RefreshAllShownBenches();
            }
            catch (Exception e)
            {
                Log.Error("loading metal ingot into tamper well failed", e);
            }
        }

        private static void EjectIngots(GameItem well)
        {
            try
            {
                int count = GetWellIngots(well);
                if (count <= 0)
                {
                    return;
                }

                List<string> purities = GetWellIngotPurities(well);
                int ejected = 0;
                for (int i = 0; i < count; i++)
                {
                    GameItem ingot = DirectoryMaster.Item("metal_ingot", true);
                    if (ingot == null)
                    {
                        break;
                    }

                    string purity = null;
                    if (purities.Count > 0)
                    {
                        purity = purities[purities.Count - 1];
                    }

                    if (!string.IsNullOrEmpty(purity))
                    {
                        IngotPurityHelper.SetPurity(ingot, purity);
                    }

                    ModHelper.SetItemOwnerShip(ingot, true);
                    if (!PlaceInPlayerInventory(ingot))
                    {
                        ingot.Destroy();
                        break;
                    }

                    if (purities.Count > 0)
                    {
                        purities.RemoveAt(purities.Count - 1);
                    }

                    ejected++;
                }

                if (ejected > 0)
                {
                    SetWellIngotPurities(well, purities);
                    SetWellIngots(well, count - ejected);
                    PlaySound("modding2");
                }

                if (ejected < count)
                {
                    Notify(Text.Get("bench_notify_inv_full"));
                }
            }
            catch (Exception e)
            {
                Log.Error("ejecting metal ingots from tamper well failed", e);
            }
        }

        // ---- dynamic recessed well fill rendering -----------------------------------------------------------------------

        private static bool CavityPixel(string id, int x, int y)
        {
            if (id == WELL_SLUG)
            {
                if (x < 6 || x > 25 || y < 9 || y > 22) return false;
                if (x >= 22)
                {
                    int dx = x - 22;
                    int dy = Math.Abs(y * 2 - 31);
                    return dy <= 13 - dx * 2;
                }

                return true;
            }

            if (id == WELL_TARGET)
            {
                if (x < 6 || x > 25 || y < 7 || y > 24) return false;
                if (x >= 10 && x <= 21 && y >= 13 && y <= 18) return false;
                return true;
            }

            if (id == WELL_TAMPER_TOP)
            {
                return x >= 5 && x <= 26 && y >= 5 && y <= 11;
            }

            if (id == WELL_TAMPER_BOT)
            {
                return x >= 5 && x <= 26 && y >= 4 && y <= 10;
            }

            if (id == WELL_TAMPER_RING)
            {
                double dx = x - 15.5, dy = y - 15.5;
                double r2 = dx * dx + dy * dy;
                return r2 <= 11.4 * 11.4 && r2 >= 5.6 * 5.6;
            }

            if (id == WELL_LENS)
            {
                double dx = Math.Abs(x - 15.5), dy = Math.Abs(y - 15.5);
                bool inOct = dx <= 11.2 && dy <= 11.2 && (dx + dy) <= 16.5;
                bool outInner = dx * dx + dy * dy >= 4.6 * 4.6;
                return inOct && outInner;
            }

            if (id == WELL_CORE)
            {
                double dx = x - 15.5, dy = y - 15.5;
                return dx * dx + dy * dy <= 10.0 * 10.0;
            }

            if (id == WELL_INITIATOR)
            {
                double dx = x - 7.5, dy = y - 7.5;
                return dx * dx + dy * dy <= 4.0 * 4.0;
            }

            if (id == WELL_TAMPER_SEC)
            {
                return x >= 6 && x <= 25 && y >= 6 && y <= 25 && !(x >= 11 && x <= 20 && y >= 10 && y <= 21);
            }

            if (id == WELL_FUSION)
            {
                if (x < 7 || x > 24 || y < 6 || y > 41) return false;
                if (y < 9)
                {
                    double dx = (x - 15.5) / 9.2, dy = (9 - y) / 3.8;
                    return dx * dx + dy * dy <= 1.0;
                }

                if (y > 38)
                {
                    double dx = (x - 15.5) / 9.2, dy = (y - 38) / 3.8;
                    return dx * dx + dy * dy <= 1.0;
                }

                return true;
            }

            if (id == WELL_SPARKPLUG)
            {
                return x >= 6 && x <= 9 && y >= 6 && y <= 41;
            }

            return false;
        }

        public static void UpdateWellLook(GameItem well)
        {
            try
            {
                WellSpec spec = well != null ? SpecOf(well.identifier) : null;
                if (spec == null)
                {
                    return;
                }

                WellLook look = wellLooks.GetValue(well, k => new WellLook());
                int ingots = spec.IsTamper ? GetWellIngots(well) : 0;
                long vol = WaterHelper.GetTotalVolume(well);
                double fill;
                string hex;
                bool metalMode = ingots > 0;
                if (metalMode)
                {
                    fill = Math.Min(1.0, (double)ingots / Math.Max(1, spec.MaxIngots));
                    hex = "a8b4bc";
                }
                else if (vol > 0)
                {
                    fill = Math.Min(1.0, (double)vol / (spec.CapacityMl * 1000.0));
                    hex = WaterHelper.GetLiquidContainerColor(well);
                    if (string.IsNullOrEmpty(hex) || hex.Length < 6)
                    {
                        hex = "7ad4e0";
                    }
                }
                else
                {
                    fill = 0.0;
                    hex = "";
                }

                int step = fill <= 0.0 ? 0 : Math.Max(1, (int)Math.Round(fill * 20.0));
                string key = spec.Id + "|" + step + "|" + hex + "|" + (metalMode ? "M" : "L");
                if (key == look.Key)
                {
                    return;
                }

                look.Key = key;
                Sprite baseSprite = PortraitPreview.Find(spec.Id);
                look.Sprite = step > 0 ? BuildWellFillSprite(key, spec, step / 20.0, hex, metalMode, baseSprite) : null;
                GameItemElement element = well as GameItemElement;
                if (element != null)
                {
                    element.HandleInnateModSprite();
                }
            }
            catch (Exception e)
            {
                Log.Error("updating well fill sprite failed", e);
            }
        }

        private static List<ItemSpriteModifier> WellSpriteLayers(GameItem item)
        {
            WellLook look;
            if (item == null || !wellLooks.TryGetValue(item, out look) || look.Sprite == null)
            {
                return null;
            }

            return new List<ItemSpriteModifier>
            {
                new ItemSpriteModifier(look.Sprite, Vector2.zero, 0, false, 0, false, Color.white)
            };
        }

        private static Sprite BuildWellFillSprite(string key, WellSpec spec, double fill, string hex, bool metalMode,
            Sprite baseSprite)
        {
            Sprite cached;
            if (wellSpriteCache.TryGetValue(key, out cached))
            {
                return cached;
            }

            int w = spec.GridW * 16;
            int h = spec.GridH * 16;
            // Count cavity rows (y=0 is top in draw_wells.cs, Unity Texture2D y=0 is bottom -> flip y when writing!).
            List<int> rows = new List<int>();
            for (int y = h - 1; y >= 0; y--)
            {
                bool any = false;
                for (int x = 0; x < w; x++)
                {
                    if (CavityPixel(spec.Id, x, y))
                    {
                        any = true;
                        break;
                    }
                }

                if (any)
                {
                    rows.Add(y);
                }
            }

            int fillRows = Math.Max(1, (int)Math.Round(rows.Count * fill));
            int topImageY = rows[Math.Min(rows.Count - 1, fillRows - 1)];

            Color baseCol = MetaHelper.HexToColor(hex, 1f);
            Color hiCol = Color.Lerp(baseCol, Color.white, metalMode ? 0.35f : 0.45f);
            Color dkCol = Color.Lerp(baseCol, Color.black, 0.28f);

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < fillRows && i < rows.Count; i++)
            {
                int imgY = rows[i];
                int texY = h - 1 - imgY;
                for (int x = 0; x < w; x++)
                {
                    if (!CavityPixel(spec.Id, x, imgY))
                    {
                        continue;
                    }

                    Color c = baseCol;
                    if (imgY == topImageY)
                    {
                        c = hiCol;
                    }
                    else if (metalMode && (i % 3 == 0))
                    {
                        c = dkCol; // stacked ingot seam line
                    }
                    else if (x > w * 2 / 3)
                    {
                        c = Color.Lerp(baseCol, dkCol, 0.45f);
                    }
                    else if (x < w / 3)
                    {
                        c = Color.Lerp(baseCol, hiCol, 0.25f);
                    }

                    px[texY * w + x] = (Color32)c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            Vector2 pivot = baseSprite != null
                ? new Vector2(baseSprite.pivot.x / baseSprite.rect.width, baseSprite.pivot.y / baseSprite.rect.height)
                : new Vector2(0.5f, 0.5f);
            float ppu = baseSprite != null ? baseSprite.pixelsPerUnit : 100f;
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, ppu);
            wellSpriteCache[key] = sprite;
            return sprite;
        }

        // ---- finished devices -------------------------------------------------------------------------------------------

        public static GameItem CreateDevice(string id)
        {
            GameItem item = ItemDirectory.CreateEmptyItem(id);
            try
            {
                ApplyDeviceLookAndText(item);
                item.onLoaded =
                    (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)ApplyDeviceLookAndText);
                item.SetGameItemType("WEAPON");
                ContrabandHelper.InitContrabandItem(item, 3);
                AudioHelper.InitSolidMetal(item);
                item.mayActivateSlotItemFunc =
                    (GameItem a, GameInventory b, SlotMarker c) => GeneralHelper.IsItemOwned(a);
                item.canActivateSlotItemFunc =
                    (GameItem a, GameInventory b, SlotMarker c) => GeneralHelper.IsItemOwned(a);
                item.onActivateSlotItemFunc = OnDeviceNuclearTest;
                item.mayToggleSlotItemFunc =
                    (GameItem a, GameInventory b, SlotMarker c) => GeneralHelper.IsItemOwned(a);
                item.canToggleSlotItemFunc =
                    (GameItem a, GameInventory b, SlotMarker c) => GeneralHelper.IsItemOwned(a);
                item.onToggleSlotItemFunc = OnDeviceIgnite;
                ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create device " + id + " failed", e);
            }

            return item;
        }

        private static void ApplyDeviceLookAndText(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            bool du = item.IsTag(DEV_DU_TAG);
            bool boosted = item.IsTag(DEV_BOOST_TAG);
            string baseSprite;
            string nameKey;
            string descKey;
            if (item.identifier == DEV_GUN_ID)
            {
                baseSprite = "vce_device_gun";
                nameKey = "dev_gun_name";
                descKey = "dev_gun_desc";
            }
            else if (item.identifier == DEV_IMPLOSION_ID)
            {
                baseSprite = "vce_device_implosion";
                nameKey = boosted ? "dev_boosted_name" : "dev_implosion_name";
                descKey = "dev_implosion_desc";
            }
            else
            {
                baseSprite = "vce_device_thermo";
                nameKey = "dev_thermo_name";
                descKey = "dev_thermo_desc";
            }

            item.name = Text.Get(nameKey);
            item.shortDescription = Text.Get(descKey);
            item.flavorText = "";
            BeerSprites.Apply(item, baseSprite + (du ? "_du" : "_metal"));
            double yieldKt = ReadDoubleTag(item, DEV_YIELD_TAG);
            item.unitValue = yieldKt <= 0.0 ? 0L : Math.Max(1L, (long)Math.Round(yieldKt * 200.0));
        }

        private static void OnDeviceNuclearTest(GameItem item, GameInventory inv, SlotMarker marker)
        {
            if (item == null)
            {
                return;
            }

            try
            {
                double yieldKt = ReadDoubleTag(item, DEV_YIELD_TAG);
                long baseValue = yieldKt > 0.0 ? Math.Max(1L, (long)Math.Round(yieldKt * 200.0)) : 0L;
                if (baseValue > item.unitValue)
                {
                    item.unitValue = baseValue;
                }

                long effectiveValue = Math.Max(item.unitValue, baseValue);
                int reward = effectiveValue <= 0L
                    ? 0
                    : (int)Math.Min((long)int.MaxValue, Math.Max(1L, (long)Math.Round(effectiveValue / 10.0)));
                PlaySound(AudioHelper.GRENADE_EXPLOSION);
                try
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.Play2(AudioHelper.EXPLOSION_DEBRIS);
                    }
                }
                catch
                {
                }

                if (yieldKt > 0.0)
                {
                    NuclearPanic.TriggerFromTest(yieldKt);
                }

                if (PlayerStore.Instance != null)
                {
                    if (reward > 0)
                    {
                        PlayerStore.Instance.ModCash(reward, true);
                    }

                    if (PlayerStore.Instance.storeReputations != null)
                    {
                        foreach (StoreReputation rep in PlayerStore.Instance.storeReputations)
                        {
                            if (rep != null)
                            {
                                rep.ModReputation(-20.0);
                            }
                        }

                        StoreReputation.UpdateReputation();
                    }
                }

                Notify(Text.Get("dev_notify_nuclear_test"));
            }
            catch (Exception e)
            {
                Log.Error("device nuclear test failed", e);
            }
        }

        private static void OnDeviceIgnite(GameItem item, GameInventory inv, SlotMarker marker)
        {
            try
            {
                if (PlayerStore.Instance != null)
                {
                    PlayerStore.Instance.ExecuteGameOver(RevRadical.ENDING_VIVE_LA_REV);
                }
            }
            catch (Exception e)
            {
                Log.Error("device ignite ending failed", e);
            }
        }

        // ---- assembly action --------------------------------------------------------------------------------------------

        private static void Assemble(GameItem machine, Ui ui)
        {
            try
            {
                Reading r = ReadActiveTab(ui);
                if (!r.CanAssemble)
                {
                    if (!string.IsNullOrEmpty(r.Blocker))
                    {
                        Notify(r.Blocker);
                    }

                    return;
                }

                string devId = r.Tab == TAB_GUN
                    ? DEV_GUN_ID
                    : (r.Tab == TAB_IMPLOSION ? DEV_IMPLOSION_ID : DEV_THERMO_ID);
                GameItem dev = DirectoryMaster.Item(devId, true);
                if (dev == null)
                {
                    return;
                }

                ModHelper.SetItemOwnerShip(dev, true);
                WriteDoubleTag(dev, DEV_K_TAG, r.K);
                WriteDoubleTag(dev, DEV_YIELD_TAG, r.YieldKt);
                WriteDoubleTag(dev, DEV_T_TAG, r.ConfinementUs);
                if (r.IsDuCasing)
                {
                    dev.EnableTag(DEV_DU_TAG, true);
                }

                if (r.IsBoosted)
                {
                    dev.EnableTag(DEV_BOOST_TAG, true);
                }

                ApplyDeviceLookAndText(dev);

                placingOutput = true;
                bool placed;
                try
                {
                    placed = ItemPlacement.TryPut(ui.Output, dev);
                }
                finally
                {
                    placingOutput = false;
                }

                if (!placed)
                {
                    dev.Destroy();
                    Notify(Text.Get("bench_notify_output_full"));
                    return;
                }

                // Consume materials for the active tab only (suppress intermediate UI redraws until done).
                assembling = true;
                try
                {
                    if (r.Tab == TAB_GUN)
                    {
                        ClearWell(ui.GunSlug.childItem);
                        ClearWell(ui.GunTarget.childItem);
                        ClearWell(ui.GunTamperTop.childItem);
                        ClearWell(ui.GunTamperBot.childItem);
                        foreach (GameItem item in new List<GameItem>(ui.GunPropellant.childItems))
                        {
                            if (item != null)
                            {
                                ui.GunPropellant.Expel(item);
                                item.Destroy();
                            }
                        }
                    }
                    else if (r.Tab == TAB_IMPLOSION)
                    {
                        ClearWell(ui.ImpTamper.childItem);
                        ClearWell(ui.ImpLens.childItem);
                        ClearWell(ui.ImpCore.childItem);
                        ClearWell(ui.ImpInitiator.childItem);
                        for (int i = 0; i < 4; i++)
                        {
                            GameItem batt = ui.ImpDetonators[i].childItem;
                            if (batt != null)
                            {
                                ui.ImpDetonators[i].Expel(batt);
                                batt.Destroy();
                            }
                        }
                    }
                    else
                    {
                        GameItem pri = ui.TuPrimary.childItem;
                        if (pri != null)
                        {
                            ui.TuPrimary.Expel(pri);
                            pri.Destroy();
                        }

                        ClearWell(ui.TuTamper.childItem);
                        ClearWell(ui.TuFusion.childItem);
                        ClearWell(ui.TuSparkplug.childItem);
                    }
                }
                finally
                {
                    assembling = false;
                }

                ShowWindow(machine, ui);
                PlaySound("pistol_reload");
                Notify(Text.Get("bench_notify_assembled", dev.name, FormatYield(r.YieldKt)));
                if (r.Tab == TAB_GUN && r.K > 1.0)
                {
                    RevRadical.OnGunDeviceAssembled();
                }
                else if (r.Tab == TAB_IMPLOSION && r.K > 1.0)
                {
                    RevRadical.OnImplosionDeviceAssembled();
                }
                else if (r.Tab == TAB_THERMO && r.K > 1.0 && r.YieldKt > 1000.0)
                {
                    RevRadical.OnThermoDeviceAssembled();
                }
            }
            catch (Exception e)
            {
                Log.Error("assembly bench assemble failed", e);
            }
        }

        private static void ClearWell(GameItem well)
        {
            if (well == null)
            {
                return;
            }

            WaterHelper.EmptyContainer(well);
            SetWellIngots(well, 0);
            WaterFeatureHelper.OnLiquidContainerPourOutOf(well);
            UpdateWellLook(well);
        }

        // ---- window refresh ---------------------------------------------------------------------------------------------

        public static void RefreshAllShownBenches()
        {
            try
            {
                if (EmporiumEntry.Instance == null)
                {
                    return;
                }

                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    Ui ui;
                    if (IsBench(item) && uis.TryGetValue(item, out ui) && UiGuard.Shown(item))
                    {
                        ShowWindow(item, ui);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("refreshing shown assembly benches failed", e);
            }
        }

        private static void ShowWindow(GameItem machine, Ui ui)
        {
            if (assembling)
            {
                return;
            }

            try
            {
                if (!UiGuard.Alive(ui.ReadoutMain) || !UiGuard.Alive(ui.ReadoutStatus))
                {
                    return;
                }

                Reading r = ReadActiveTab(ui);
                string kColor = r.K >= 1.2 ? "#67C8D0" : (r.K >= 1.0 ? "#9ED870" : (r.K > 0.0 ? "#E2B04B" : "#9AA2A8"));
                string mainText = Text.Get("bench_readout_main",
                    "<color=" + kColor + ">" + Num(r.K, 3) + "</color>",
                    "<color=" + kColor + ">" + FormatYield(r.YieldKt) + "</color>");
                if (mainText != ui.LastMain)
                {
                    ui.LastMain = mainText;
                    ui.ReadoutMain.SetText(mainText);
                }

                float kVal = (float)Math.Min(1.0, r.K / 1.5);
                if (Math.Abs(kVal - ui.LastKBarVal) > 0.0005f)
                {
                    ui.LastKBarVal = kVal;
                    ui.KBar.SetValue(kVal);
                }

                Color32 barCol = r.K >= 1.2 ? new Color32(0x67, 0xc8, 0xd0, 0xff)
                    : r.K >= 1.0 ? new Color32(0x88, 0xd4, 0x6c, 0xff)
                    : new Color32(0xe2, 0xb0, 0x4b, 0xff);
                if (barCol.r != ui.LastKBarColor.r || barCol.g != ui.LastKBarColor.g
                                                   || barCol.b != ui.LastKBarColor.b || barCol.a != ui.LastKBarColor.a)
                {
                    ui.LastKBarColor = barCol;
                    ui.KBar.SetColor(barCol);
                }

                string detail = Text.Get("bench_readout_detail", Num(r.MassRatioX, 2), Num(r.CritMassKg, 1),
                    Num(r.ConfinementUs, 2));
                if (!string.IsNullOrEmpty(r.Breakdown))
                {
                    detail += "  " + r.Breakdown;
                }

                if (detail != ui.LastDetail)
                {
                    ui.LastDetail = detail;
                    ui.ReadoutDetail.SetText(detail);
                }

                string statusText;
                if (!string.IsNullOrEmpty(r.Blocker))
                {
                    string col = r.CanAssemble ? "#E2B04B" : "#E07070";
                    statusText = "<color=" + col + ">" + r.Blocker + "</color>";
                }
                else if (r.K < 1.0)
                {
                    statusText = "<color=#E2B04B>" + Text.Get("bench_status_fizzle") + "</color>";
                }
                else
                {
                    statusText = "<color=#9ED870>" + Text.Get("bench_status_ready") + "</color>";
                }

                if (statusText != ui.LastStatus)
                {
                    ui.LastStatus = statusText;
                    ui.ReadoutStatus.SetText(statusText);
                }

                int disInt = r.CanAssemble ? 0 : 1;
                if (disInt != ui.LastAssembleDisabled)
                {
                    ui.LastAssembleDisabled = disInt;
                    ui.AssembleBtn.SetDisabled(!r.CanAssemble);
                }

                SyncEjectButton(ui.GunEjectTop, ui.GunTamperTop.childItem, ref ui.LastEjectTop);
                SyncEjectButton(ui.GunEjectBot, ui.GunTamperBot.childItem, ref ui.LastEjectBot);
                SyncEjectButton(ui.ImpEjectTamper, ui.ImpTamper.childItem, ref ui.LastEjectImp);
                SyncEjectButton(ui.TuEjectTamper, ui.TuTamper.childItem, ref ui.LastEjectTu);
            }
            catch (Exception e)
            {
                UiGuard.Fail(machine, "assembly bench window refresh failed", e);
            }
        }

        private static void SyncEjectButton(MachineryButton btn, GameItem well, ref int lastIngots)
        {
            if (btn == null)
            {
                return;
            }

            int ingots = GetWellIngots(well);
            if (ingots == lastIngots)
            {
                return;
            }

            lastIngots = ingots;
            btn.SetDisabled(ingots <= 0);
            btn.SetText(ingots > 0 ? Text.Get("bench_btn_eject_count", ingots) : Text.Get("bench_btn_eject_ingot"));
        }

        // ---- tooltips ---------------------------------------------------------------------------------------------------

        public static void OnCreateTooltip(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || item == null)
                {
                    return;
                }

                WellSpec spec = SpecOf(item.identifier);
                if (spec != null)
                {
                    AddWellTooltip(builder, item, spec);
                    return;
                }

                if (IsDevice(item))
                {
                    AddDeviceTooltip(builder, item);
                }
            }
            catch (Exception e)
            {
                Log.Error("assembly bench tooltip failed", e);
            }
        }

        private static void AddWellTooltip(RichTextBuilder builder, GameItem well, WellSpec spec)
        {
            int ingots = spec.IsTamper ? GetWellIngots(well) : 0;
            long vol = WaterHelper.GetTotalVolume(well);
            if (ingots > 0)
            {
                builder.AddLine(Text.Get("well_tip_ingots", ingots, spec.MaxIngots), true,
                    RenderHandler.ColorPalette.LightCyan);
            }
            else if (vol > 0)
            {
                if (spec.Id == WELL_FUSION)
                {
                    long lid = IaLiquids.Get(well, IsotopeSeparator.LID);
                    builder.AddLine(Text.Get("well_tip_fusion_mass", Num(lid / LID_UL_PER_KG, 1), Num(FUSION_MAX_KG, 0),
                        Num(100.0 * lid / vol, 1)), true, RenderHandler.ColorPalette.LightCyan);
                }
                else if (spec.Id == WELL_LENS)
                {
                    long hmx = IaLiquids.Get(well, FlavorChemistry.HMX);
                    long tnt = IaLiquids.Get(well, FlavorChemistry.TNT);
                    double share = (hmx + tnt) > 0 ? 100.0 * hmx / (hmx + tnt) : 0.0;
                    double purity = 100.0 * (hmx + tnt) / vol;
                    builder.AddLine(Text.Get("well_tip_lens", Num(share, 1), Num(purity, 1)), true,
                        RenderHandler.ColorPalette.LightCyan);
                }
                else if (spec.IsTamper)
                {
                    double du;
                    int ig;
                    TamperOf(well, out du, out ig);
                    builder.AddLine(du > 0.0
                            ? Text.Get("well_tip_du_mass", Num(du, 1), Num(spec.MaxMassKg, 0))
                            : Text.Get("well_tip_du_invalid"),
                        true, du > 0.0 ? RenderHandler.ColorPalette.LightCyan : RenderHandler.ColorPalette.LightYellow);
                }
                else
                {
                    FissileSample s = SampleWell(well, spec.Id == WELL_CORE);
                    builder.AddLine(Text.Get("well_tip_fissile_mass", Num(s.TotalKg, 2), Num(spec.MaxMassKg, 0)),
                        true, RenderHandler.ColorPalette.LightCyan);
                    if (s.UKg > 0.001)
                    {
                        builder.AddLine(Text.Get("well_tip_u_share", Num(s.UKg, 2), Num(s.U235Share * 100.0, 1)),
                            true, RenderHandler.ColorPalette.White);
                    }

                    if (s.PuKg > 0.001)
                    {
                        builder.AddLine(Text.Get("well_tip_pu_share", Num(s.PuKg, 2), Num(s.Pu240Share * 100.0, 1)),
                            true, RenderHandler.ColorPalette.White);
                    }

                    if (spec.Id == WELL_CORE && s.LidVolumeShare > 0.0005)
                    {
                        builder.AddLine(Text.Get("well_tip_lid_boost", Num(s.LidVolumeShare * 100.0, 2)),
                            true, RenderHandler.ColorPalette.LightCyan);
                    }
                }
            }

            builder.AddLine(Text.Get(spec.IsTamper ? "well_tip_controls_tamper" : "well_tip_controls"),
                true, RenderHandler.ColorPalette.LightYellow);
        }

        private static void AddDeviceTooltip(RichTextBuilder builder, GameItem dev)
        {
            double k = ReadDoubleTag(dev, DEV_K_TAG);
            double yieldKt = ReadDoubleTag(dev, DEV_YIELD_TAG);
            double t = ReadDoubleTag(dev, DEV_T_TAG);
            bool du = dev.IsTag(DEV_DU_TAG);
            builder.AddLine(Text.Get(du ? "dev_tip_casing_du" : "dev_tip_casing_metal"), true,
                RenderHandler.ColorPalette.White);
            builder.AddLine(Text.Get("dev_tip_stats", Num(k, 3), Num(t, 2), FormatYield(yieldKt)),
                true, yieldKt > 0.0 ? RenderHandler.ColorPalette.LightCyan : RenderHandler.ColorPalette.LightYellow);
        }

        // ---- helpers ----------------------------------------------------------------------------------------------------

        public static string Num(double value, int decimals)
        {
            return value.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        public static string FormatYield(double kt)
        {
            if (kt <= 0.0001)
            {
                return Text.Get("bench_yield_fizzle");
            }

            if (kt >= 1000.0)
            {
                return Num(kt / 1000.0, 2) + " Mt";
            }

            if (kt >= 100.0)
            {
                return Num(kt, 0) + " kt";
            }

            return Num(kt, 1) + " kt";
        }

        public static double ReadDoubleTag(GameItem item, string tag)
        {
            if (item == null || !item.IsTag(tag))
            {
                return 0.0;
            }

            string raw = item.GetTagReadonly(tag).GetString();
            double val;
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out val) ? val : 0.0;
        }

        private static void WriteDoubleTag(GameItem item, string tag, double value)
        {
            string text = value.ToString("G9", CultureInfo.InvariantCulture);
            item.ModifyTag(tag, delegate(TagState state) { state.Enable().SetString(text); }, true);
        }

        private static void PlaySound(string sound)
        {
            try
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.Play2(sound);
                }
            }
            catch
            {
            }
        }

        private static void Notify(string text)
        {
            if (StoreUIManager.Instance != null)
            {
                StoreUIManager.Instance.Notify(text, "default");
            }
        }

        private static bool PlaceInPlayerInventory(GameItem item)
        {
            EmporiumEntry shop = EmporiumEntry.Instance;
            if (shop == null)
            {
                return false;
            }

            foreach (GameInventory inv in new GameInventory[]
                         { shop.invElement, shop.showcaseElement, shop.frontInvinvElement, shop.backInvinvElement })
            {
                if (inv != null && ItemPlacement.TryPut(inv, item))
                {
                    return true;
                }
            }

            return false;
        }

        // ---- debug spawns -----------------------------------------------------------------------------------------------

        public static void SpawnOne()
        {
            try
            {
                GameItem bench = DirectoryMaster.Item(ITEM_ID, true);
                ModHelper.MoveItemToInventory(bench);
            }
            catch (Exception e)
            {
                Log.Error("assembly bench spawn failed", e);
            }
        }

        public static void SpawnProcessNotes()
        {
            try
            {
                foreach (HandNote note in Notes.DeviceNotes)
                {
                    GameItem item = DirectoryMaster.Item(note.ItemId, true);
                    if (item != null)
                    {
                        ModHelper.SetItemOwnerShip(item, true);
                        ModHelper.MoveItemToInventory(item);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("assembly bench notes spawn failed", e);
            }
        }

        // Spawns the bench plus ready-to-use ingredients for all three tabs (HEU, Pu-239/240, DU, HMX+TNT lens,
        // compressed LiD, dynamite, large nitrocellulose, 4x 100 kJ batteries, metal ingots, empty bottles).
        public static void SpawnTestKit()
        {
            try
            {
                ModHelper.MoveItemToInventory(DirectoryMaster.Item(ITEM_ID, true));
                // 1. Reference Gun-type kit: 2x 1L 55% HEU (30+ kg = 1,560 mL), 2x 3L DU (5,200 mL = 100 kg), 2x dynamite, 3x large nitrocellulose
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 2000,
                    new string[] { IsotopeSeparator.U235, IsotopeSeparator.U238 }, new int[] { 858000, 702000 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 6000, new string[] { IsotopeSeparator.U238 },
                    new int[] { 5200000 }));
                for (int i = 0; i < 2; i++)
                {
                    GameItem dyn = DirectoryMaster.Item(Dynamite.ITEM_ID, true);
                    ChemFinisherRecipe.SetCompositionByPurity(dyn, 95, 100, Dynamite.REQUIRED_VOLUME,
                        FlavorChemistry.TNT);
                    ChemicalProductHelper.GradeProduct(dyn);
                    ModHelper.MoveItemToInventory(dyn);
                }

                for (int i = 0; i < 3; i++)
                {
                    ModHelper.MoveItemToInventory(DirectoryMaster.Item("vce_nitrocellulose_l", true));
                }

                // 2. Implosion-Boosted kit: 500 mL Pu (5% Pu-240 = 10 kg), 500 mL 40:60 HMX/TNT lens, 4x 100 kJ batteries
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 500,
                    new string[] { IsotopeSeparator.PU239, IsotopeSeparator.PU240 }, new int[] { 475000, 25000 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 500,
                    new string[] { FlavorChemistry.HMX, FlavorChemistry.TNT }, new int[] { 200000, 300000 }));
                for (int i = 0; i < 4; i++)
                {
                    ModHelper.MoveItemToInventory(PreBuiltItemHelper.EnergyCredit(100));
                }

                // 3. Teller-Ulam / Boosting kit: 5 L Compressed LiD (500 kg) + 1 empty bottle for extraction test + 5 metal ingots
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 5000, new string[] { IsotopeSeparator.LID },
                    new int[] { 5000000 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 1000, new string[0], new int[0]));
                for (int i = 0; i < 5; i++)
                {
                    ModHelper.MoveItemToInventory(DirectoryMaster.Item("metal_ingot", true));
                }
            }
            catch (Exception e)
            {
                Log.Error("assembly bench test kit failed", e);
            }
        }

        // Spawns the bench plus mathematically optimal materials for a theoretical-maximum Teller-Ulam device:
        // Primary (Implosion-Boosted): 909 mL Pu-239 + 18.55 mL LiD (2.0% boost) core, 91 mL Pu-239 initiator (10% mass ratio,
        // 20 kg total cap), 5,200 mL pure U-238 (100 kg DU tamper), 800 mL HMX + 1,200 mL TNT lens (40:60, yLens >= 2.0),
        // 4x 100 kJ batteries.
        // Secondary (Teller-Ulam): 15,000 mL pure LiD (1,500 kg fusion cap), 1,000 mL Pu-239 sparkplug (20 kg cap),
        // 5,200 mL pure U-238 (100 kg DU tamper).
        public static void SpawnPerfectTellerUlamKit()
        {
            try
            {
                ModHelper.MoveItemToInventory(DirectoryMaster.Item(ITEM_ID, true));
                // Primary (Implosion-Boosted)
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 1000,
                    new string[] { IsotopeSeparator.PU239, IsotopeSeparator.LID }, new int[] { 909000, 18550 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 500,
                    new string[] { IsotopeSeparator.PU239 }, new int[] { 91000 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 5200,
                    new string[] { IsotopeSeparator.U238 }, new int[] { 5200000 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 2000,
                    new string[] { FlavorChemistry.HMX, FlavorChemistry.TNT }, new int[] { 800000, 1200000 }));
                for (int i = 0; i < 4; i++)
                {
                    ModHelper.MoveItemToInventory(PreBuiltItemHelper.EnergyCredit(100));
                }

                // Secondary (Teller-Ulam)
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 15000,
                    new string[] { IsotopeSeparator.LID }, new int[] { 15000000 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 1000,
                    new string[] { IsotopeSeparator.PU239 }, new int[] { 1000000 }));
                ModHelper.MoveItemToInventory(MakeTank("bottled_water", 5200,
                    new string[] { IsotopeSeparator.U238 }, new int[] { 5200000 }));
            }
            catch (Exception e)
            {
                Log.Error("perfect Teller-Ulam kit failed", e);
            }
        }

        private static GameItem MakeTank(string baseId, int capMl, string[] liquids, int[] amounts)
        {
            GameItem item = DirectoryMaster.Item(baseId, true);
            if (item == null)
            {
                item = DirectoryMaster.Item("bottled_water", true);
            }

            if (WaterHelper.GetTotalCapacityML(item) < capMl)
            {
                item.ModifyTag(WaterHelper.LIQUID_CONTAINER_CAPACITY,
                    delegate(TagState state) { state.Enable().SetInt(capMl * 1000); }, true);
            }

            WaterHelper.EmptyContainer(item);
            for (int i = 0; i < liquids.Length && i < amounts.Length; i++)
            {
                if (amounts[i] > 0)
                {
                    WaterHelper.AddLiquid(item, liquids[i], amounts[i]);
                }
            }

            SpriteHelper.UpdateWaterContainerSprite(item);
            return item;
        }
    }

// Fixed-size cutaway blueprint canvas that renders a background schematic sprite and places child slots,
// recessed wells, labels, and buttons at exact (x, y) pixel coordinates while forwarding storage collection.
    public class BlueprintCanvas : PixelElement, MachineryContainer
    {
        private class Entry
        {
            public PixelElement Element;
            public int X;
            public int Y;

            public Entry(PixelElement element, int x, int y)
            {
                Element = element;
                X = x;
                Y = y;
            }
        }

        private readonly int fixedW;
        private readonly int fixedH;
        private readonly List<Entry> entries = new List<Entry>();
        private readonly TreeNodeRender bg;
        private MachineryStorageOwner _owner;
        private bool validateLock;
        private bool layoutDirty = true;

        public bool canResize
        {
            get { return false; }
        }

        public int widthPixels
        {
            get { return fixedW; }
        }

        public int heightPixels
        {
            get { return fixedH; }
        }

        public TreeNodeRender handler { get; private set; }

        public RectTransform rectTransform
        {
            get { return handler.rectTransform; }
        }

        public TreeNodeRender inner { get; private set; }

        public MachineryStorageOwner owner
        {
            get { return _owner; }
            set
            {
                _owner = value;
                foreach (Entry e in entries)
                {
                    MachineryContainerUtils.SetOwner(e.Element, value);
                }
            }
        }

        public BlueprintCanvas(int width, int height, string bgSpriteKey)
        {
            fixedW = width;
            fixedH = height;
            handler = TreeNodeRender.Instantiate(this, "BlueprintCanvas");
            handler.image.enabled = false;

            bg = TreeNodeRender.Instantiate();
            bg.SetParent(handler);
            Sprite sprite = Xinke.ModSprite(bgSpriteKey);
            if (sprite != null)
            {
                MachineryStyle.SetSimple(bg, sprite, Color.white);
            }
            else
            {
                MachineryStyle.SetFlat(bg, new Color32(0x18, 0x1e, 0x26, 0xff));
            }

            bg.image.raycastTarget = false;

            inner = TreeNodeRender.Instantiate();
            inner.SetParent(handler);
            inner.image.enabled = false;
            Validate();
        }

        public void Place(PixelElement element, int x, int y)
        {
            if (element == null)
            {
                return;
            }

            MachineryStyle.ApplyInventoryStyle(element);
            entries.Add(new Entry(element, x, y));
            element.handler.SetParent(inner);
            if (_owner != null)
            {
                MachineryContainerUtils.SetOwner(element, _owner);
            }

            layoutDirty = true;
            Validate();
        }

        public void CollectStorage(List<GraphNodeStorage> list)
        {
            foreach (Entry e in entries)
            {
                MachineryContainerUtils.Collect(e.Element, list);
            }
        }

        public void Validate()
        {
            if (validateLock)
            {
                return;
            }

            if (!layoutDirty)
            {
                Vector2 sd = handler.rectTransform.sizeDelta;
                if ((int)sd.x == fixedW && (int)sd.y == fixedH)
                {
                    return;
                }
            }

            validateLock = true;
            try
            {
                handler.rectTransform.sizeDelta = new Vector2(fixedW, fixedH);
                MachineryStyle.Place(bg, 0, 0, fixedW, fixedH);
                MachineryStyle.Place(inner, 0, 0, fixedW, fixedH);
                foreach (Entry e in entries)
                {
                    e.Element.Validate();
                    e.Element.handler.rectTransform.anchoredPosition = new Vector2(e.X, -e.Y);
                }

                layoutDirty = false;
            }
            finally
            {
                validateLock = false;
            }
        }

        public void ResizePixels(int width, int height)
        {
            Validate();
        }

        public int WidthPixelsClamp(int width)
        {
            return fixedW;
        }

        public int HeightPixelsClamp(int height)
        {
            return fixedH;
        }

        public int XClamp(int x)
        {
            return x;
        }

        public int YClamp(int y)
        {
            return y;
        }

        public int SetXClamp(int x)
        {
            return x;
        }

        public int SetYClamp(int y)
        {
            return y;
        }

        public int SetWidthPixelsClamp(int width)
        {
            return fixedW;
        }

        public int SetHeightPixelsClamp(int height)
        {
            return fixedH;
        }

        public bool Attach(PixelElement element)
        {
            return false;
        }

        public bool Detach(PixelElement element)
        {
            return false;
        }

        public bool SetRenderingParent(PixelElement parent)
        {
            return handler.SetParent(parent != null ? parent.inner : null) != null;
        }

        public bool IsRenderingChildOf(PixelElement parent)
        {
            return parent != null && handler.parent == parent.inner;
        }

        public bool RemoveRenderingParent(PixelElement parent)
        {
            if (IsRenderingChildOf(parent))
            {
                handler.SetParent(null);
                return true;
            }

            return false;
        }

        public void ToFront()
        {
            handler.rectTransform.SetAsLastSibling();
        }

        public void ToBack()
        {
            handler.rectTransform.SetAsFirstSibling();
        }
    }

// Dragging an empty container onto a recessed well pours OUT of the well into the container;
// pouring into a tamper well that currently holds metal ingots is blocked until the ingots are ejected.
    [HarmonyPatch(typeof(WaterHelper), "TransferLiquid")]
    public static class AssemblyWellTransferPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static bool Prefix(GameItem sourceContainer, GameItem targetContainer)
        {
            try
            {
                if (sourceContainer == null || targetContainer == null)
                {
                    return true;
                }

                if (!AssemblyBench.IsWell(targetContainer))
                {
                    return true;
                }

                // Block pouring liquid into a tamper well that holds metal ingots.
                if (AssemblyBench.GetWellIngots(targetContainer) > 0 && !WaterHelper.IsEmpty(sourceContainer))
                {
                    if (StoreUIManager.Instance != null)
                    {
                        StoreUIManager.Instance.Notify(Text.Get("bench_notify_tamper_has_ingots"), "default");
                    }

                    return false;
                }

                // Dragging an empty non-dropper container onto a filled well extracts liquid out into the container!
                if (WaterHelper.IsEmpty(sourceContainer) && !WaterHelper.IsEmpty(targetContainer)
                                                         && !sourceContainer.IsTag(WaterHelper
                                                             .LIQUID_CONTAINER_DROPPER_TAG))
                {
                    WaterHelper.TransferLiquid(targetContainer, sourceContainer);
                    AudioHelper.PourWater();
                    WaterHelper.UpdateWaterBottleSound(sourceContainer);
                    SpriteHelper.UpdateWaterContainerSprite(sourceContainer);
                    AssemblyBench.UpdateWellLook(targetContainer);
                    AssemblyBench.RefreshAllShownBenches();
                    return false;
                }
            }
            catch (Exception e)
            {
                Log.Error("assembly well transfer prefix failed", e);
            }

            return true;
        }

        private static void Postfix(GameItem sourceContainer, GameItem targetContainer)
        {
            try
            {
                bool touched = false;
                if (AssemblyBench.IsWell(targetContainer))
                {
                    AssemblyBench.UpdateWellLook(targetContainer);
                    touched = true;
                }

                if (AssemblyBench.IsWell(sourceContainer))
                {
                    AssemblyBench.UpdateWellLook(sourceContainer);
                    touched = true;
                }

                if (touched)
                {
                    AssemblyBench.RefreshAllShownBenches();
                }
            }
            catch (Exception e)
            {
                Log.Error("assembly well transfer postfix failed", e);
            }
        }
    }

// Allow dragging metal ingots directly onto tamper wells to load them.
    [HarmonyPatch(typeof(MaterialDirectory), "MetalIngot")]
    public static class AssemblyIngotWellPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem __result)
        {
            try
            {
                if (__result == null)
                {
                    return;
                }

                // Vanilla GameItem.MayTarget/CanTarget evaluate may/canThisTargetItemFunc via
                // InvokeFuncExtensions.InvokeAllReduce(..., BoolReduceOR), so Delegate.Combine is the native pattern.
                // Wrapping with a direct original(source, target) call breaks multicast delegates added by other mods
                // because C# direct invocation only returns the last delegate's bool.
                __result.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(
                    __result.mayThisTargetItemFunc,
                    (Func<GameItem, GameItem, bool>)((GameItem s, GameItem t) =>
                        AssemblyBench.CanLoadIngotIntoWell(s, t)));
                __result.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(
                    __result.canThisTargetItemFunc,
                    (Func<GameItem, GameItem, bool>)((GameItem s, GameItem t) =>
                        AssemblyBench.CanLoadIngotIntoWell(s, t)));
                __result.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(
                    __result.onThisTargetItemFunc,
                    (Action<GameItem, GameItem>)delegate(GameItem s, GameItem t)
                    {
                        if (AssemblyBench.CanLoadIngotIntoWell(s, t))
                        {
                            AssemblyBench.LoadIngotIntoWell(s, t);
                        }
                    });
            }
            catch (Exception e)
            {
                Log.Error("metal ingot tamper well hook failed", e);
            }
        }
    }

    [HarmonyPatch(typeof(GeneralHelper), "SetItemOwned", new Type[] { typeof(GameItem), typeof(bool) })]
    public static class AssemblyBenchOwnershipPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem item, bool own)
        {
            try
            {
                if (AssemblyBench.IsBench(item))
                {
                    AssemblyBench.SyncWellOwnership(item, own);
                }
            }
            catch (Exception e)
            {
                Log.Error("assembly bench ownership sync failed", e);
            }
        }
    }
}