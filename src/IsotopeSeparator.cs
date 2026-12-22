// Laser isotope separator (docs/NUCLEAR_DEVICE_DESIGN.md section 2): a 5x3 machine (art/avlis) that turns metal
// ingots into the vapour its lasers work on. Its window, left to right:
//   battery | four ingot slots | uranium container | power draw slider and live readouts | enriched, tails, plutonium
//
// Thermal power P (MW), from the ingots and the power draw (the slider: 0 to the battery's charge, at most 100):
//   score S = the real purity levels of the ingots (vanilla's PurityLevel, 5 to 10; four ingots, 40 at most), their
//   average Q = S / count; draw threshold T = 20 + 16 (Q - 5): draw up to T counts in full, above it only DRAW_SLIP of
//   it; s = S / 40, e = counted draw / 100; P = P_MAX sqrt(s e) (1 - 0.5 |s - e|): highest with both high and close.
// Every night it runs (P >= 500), it draws the set power and uses up the ingots, then, with c the U-235 share in the
// uranium container:
//   500-2000 MW  enrichment: efficiency E = 1 - exp(-(P - 500) / (600 (1 - c))); the product is uranium at share
//                p = MAX_ENRICH x E (60% at full efficiency), the tails keep t = c (1 - E). Of up to PROCESS_UL of
//                uranium, F (c - t) / (p - t) goes to the enriched container at p, the rest to the tails container (or
//                stays, without one). Nothing happens if p is not above c: the heat cannot enrich that uranium further.
//   2000+ MW     breeding: BREED_BASE_ML f(P, 2600, 900) f(c, 20%, 20%) mL of plutonium (consuming BREED_FEED_RATIO mL
//                of uranium per mL of plutonium), PU240_MIN to PU240_MAX of it Pu-240 as P rises from 2000 to 3000;
// All constants are first values, to be balanced. Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace VanillaChemExt
{
    public static class IsotopeSeparator
    {
        public const string ITEM_ID = "vce_isotope_separator";
        public const string SPRITE = "vce_isotope_separator";
        public const long VALUE = 1500;

        public const string U235 = "vce_u235";
        public const string U238 = "vce_u238";
        public const string PU239 = "vce_pu239";
        public const string PU240 = "vce_pu240";
        public const string LID = "vce_lid";

        public const int INGOT_SLOTS = 4;
        public const int MAX_SCORE = 40;
        public const int MAX_DRAW = 100;
        public const double DRAW_SLIP = 0.2;
        public const double P_MAX = 3000.0;
        public const double P_ENRICH = 500.0;
        public const double P_BREED = 2000.0;
        public const double P_LID = 2600.0;
        public const double LID_MAX_ML = 500.0; // compressed LiD output at 3000 MW (250 mL at 2600 MW)
        public const double LID_WATER_RATIO = 4.0; // mL of pure water consumed per mL of compressed LiD
        public const double LID_MIN_WATER_SHARE = 0.99;
        public const double ENRICH_WORK = 600.0;
        public const double MAX_ENRICH = 0.60; // the product's U-235 share at 100% efficiency
        public const int PROCESS_UL = 1500000; // uranium enrichment handles a night (1,500 mL)
        public const double BREED_BASE_ML = 30.0;
        public const double BREED_FEED_RATIO = 1.5; // mL of uranium consumed per mL of plutonium bred
        public const double BREED_PEAK_P = 2600.0, BREED_WIDTH_P = 900.0;
        public const double BREED_PEAK_C = 0.2, BREED_WIDTH_C = 0.2;
        public const double PU240_MIN = 0.05, PU240_MAX = 0.40;

        // The power draw the slider is set to, kept on the machine.
        public const string DRAW_TAG = "VCE_SEPARATOR_DRAW_INT";
        public const string MANUAL_TAG = "VCE_SEPARATOR_MANUAL_TAG";
        public const string TEST_FLAG_KEY = "isotope_separator_test_kit";

        private class Ui
        {
            public GameSlotInventory Battery;
            public GameGridInventory Modules;
            public GameSlotInventory[] Ingots = new GameSlotInventory[INGOT_SLOTS];
            public GameSlotInventory Uranium;
            public GameSlotInventory OutU235;
            public GameSlotInventory OutTails;
            public GameSlotInventory OutPu;
            public GameSlotInventory Note;
            public MachinerySlider Draw;
            public MachineryText DrawLabel;
            public MachineryText Score;
            public MachineryText Threshold;
            public MachineryText Heat;
            public MachineryProgressBar HeatBar;
            public MachineryText Zone;
            public MachineryText Share;
            public MachineryButton Calculator;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, Ui> uis =
            new System.Runtime.CompilerServices.ConditionalWeakTable<GameItem, Ui>();

        public static void Enable()
        {
            ModHook.OnGameLoadedLate += OnGameLoaded;
            try
            {
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Isotope separator: test kit", SpawnKit,
                    false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Isotope separator: run one night",
                    RunAllNight, false);
            }
            catch (Exception e)
            {
                Log.Error("isotope separator debug function registration failed", e);
            }
        }

        public static void Disable()
        {
            ModHook.OnGameLoadedLate -= OnGameLoaded;
        }

        public static void AddItems(ModItemDirectory directory)
        {
            directory.Add(ITEM_ID, Create);
        }

        // From Content.EnsureRegistered, once the game language is set.
        public static void Register()
        {
            foreach (string[] l in new string[][]
                     {
                         new string[] { U235, "liquid_u235", "8fae6a" },
                         new string[] { U238, "liquid_u238", "6f7a62" },
                         new string[] { PU239, "liquid_pu239", "c9b04a" },
                         new string[] { PU240, "liquid_pu240", "a8803a" },
                         new string[] { LID, "liquid_lid", "7ad4e0" },
                     })
            {
                // Uranium and plutonium isotopes are coarse particles (size 100 > water filter pore 22) so the HPLC
                // naturally rejects them as particles; compressed LiD stays fine (size 5).
                int particleSize = l[0] == LID ? 5 : 100;
                Liquid liquid = IaLiquids.AddLiquid(l[0], l[1], particleSize, l[2], 2);
                if (liquid != null)
                {
                    liquid.canBeRemovedByPurifier = false;
                    liquid.basePurifierRemoveAmount = 0;
                    liquid.isEvaporative = false;
                }
            }

            Log.Info("registered the isotope separator's liquids");
        }

        public static void RefreshNames()
        {
            Rename(U235, "liquid_u235");
            Rename(U238, "liquid_u238");
            Rename(PU239, "liquid_pu239");
            Rename(PU240, "liquid_pu240");
            Rename(LID, "liquid_lid");
        }

        private static void Rename(string id, string key)
        {
            Liquid liquid;
            if (Liquid.LiquidDict.TryGetValue(id, out liquid))
            {
                liquid.displayName = Text.Get(key);
            }
        }

        public static bool IsSeparator(GameItem item)
        {
            return item != null && item.identifier == ITEM_ID;
        }

        // ---- the machine ------------------------------------------------------------------------------------------------

        public static GameItem Create()
        {
            Ui ui = new Ui();
            ui.Battery = new GameSlotInventory();
            ui.Modules = new GameGridInventory(Electrolyzer.MODULE_BAY_SHAPE, Electrolyzer.MODULE_BAY_WIDTH);
            MachineryStack ingots = new MachineryStack(true, 2);
            for (int row = 0; row < 2; row++)
            {
                MachineryStack r = new MachineryStack(false, 2);
                for (int col = 0; col < 2; col++)
                {
                    GameSlotInventory slot = new GameSlotInventory();
                    ui.Ingots[row * 2 + col] = slot;
                    r.Add(MachineHelper.WrapInIntake(slot, true));
                }

                ingots.Add(r);
            }

            ui.Uranium = new GameSlotInventory();
            ui.OutU235 = new GameSlotInventory();
            ui.OutTails = new GameSlotInventory();
            ui.OutPu = new GameSlotInventory();
            ui.Note = new GameSlotInventory();

            ui.DrawLabel = Line(HorizontalAlignmentOptions.Left);
            ui.Draw = new MachinerySlider(0f, 140).SetRange(0f, MAX_DRAW, 1f);
            ui.Score = Line(HorizontalAlignmentOptions.Left);
            ui.Threshold = Line(HorizontalAlignmentOptions.Left);
            ui.Heat = Line(HorizontalAlignmentOptions.Left);
            ui.HeatBar = new MachineryProgressBar(0f, 140);
            ui.Zone = Line(HorizontalAlignmentOptions.Left);
            ui.Share = Line(HorizontalAlignmentOptions.Left);
            MachineryStack control = new MachineryStack(true, 2).SetAlign(MachineryStack.Align.Start);
            control.Add(ui.DrawLabel);
            control.Add(ui.Draw);
            control.Add(ui.Score);
            control.Add(ui.Threshold);
            control.Add(ui.Heat);
            control.Add(ui.HeatBar);
            control.Add(ui.Zone);
            control.Add(ui.Share);
            ui.Calculator = new MachineryButton(Text.Get("sep_calculator"), null, 140);
            control.Add(ui.Calculator);

            MachineryStack outputs = new MachineryStack(true, 2);
            foreach (object[] o in new object[][]
                     {
                         new object[] { "sep_out_u235", ui.OutU235 },
                         new object[] { "sep_out_tails", ui.OutTails },
                         new object[] { "sep_out_pu", ui.OutPu },
                     })
            {
                MachineryText label = Line(HorizontalAlignmentOptions.Center);
                label.SetText(Text.Get((string)o[0]));
                outputs.Add(label);
                outputs.Add(MachineHelper.WrapInIntake((GameSlotInventory)o[1], true));
            }

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(ui.Battery),
                MachineHelper.Panel(Text.Get("sep_label_module"), ui.Modules, "module", true),
                MachineHelper.Panel(Text.Get("sep_label_ingots"), ingots, "ingots", true),
                MachineHelper.Panel(Text.Get("sep_label_uranium"), ui.Uranium, "uranium", true),
                MachineHelper.Panel(Text.Get("sep_label_control"), control, "control", true),
                MachineHelper.Panel(Text.Get("sep_label_output"), outputs, "output", true),
                MachineHelper.NotePanel(ui.Note));

            GameItem machine = ItemDirectory.CreateEmptyItem(ITEM_ID).SetContentWindow(window);
            uis.Remove(machine);
            uis.Add(machine, ui);
            try
            {
                ApplyText(machine);
                machine.onLoaded = (Action<GameItem>)Delegate.Combine(machine.onLoaded, (Action<GameItem>)ApplyText);
                machine.unitValue = VALUE;
                machine.SetGameItemType("MACHINE");
                machine.EnableTag("CONTAINER_TAG", false);
                AudioHelper.InitMetalMachine(machine);
                BeerSprites.Apply(machine, SPRITE);

                MachineHelper.SetupBatterySlot(ui.Battery, machine);
                MachineHelper.SetupModuleBay(ui.Modules, machine, delegate { ShowWindow(machine, ui); },
                    new string[] { "MODULE_TYPE_UNIVERSAL" });
                MachineHelper.SetupManualSlot(ui.Note);
                foreach (GameSlotInventory slot in ui.Ingots)
                {
                    slot.mayInventoryAddItemFunc = (GameItem item, GameInventory _) =>
                        GeneralHelper.IsItemOwned(item) && item.IsTag("INGOT_PURITY_TAG");
                    slot.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 3;
                }

                Func<GameItem, GameInventory, bool> container =
                    (GameItem item, GameInventory _) =>
                        GeneralHelper.IsItemOwned(item) && item.IsTag("LIQUID_CONTAINER_TAG");
                foreach (GameSlotInventory slot in new GameSlotInventory[]
                             { ui.Uranium, ui.OutU235, ui.OutTails, ui.OutPu })
                {
                    slot.mayInventoryAddItemFunc = container;
                    slot.SetBackgroundFadeSprite("Items/water_container4", "xl");
                }

                ui.Uranium.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 4;

                ui.Calculator.SetCallback(delegate { SeparatorCalculator.Open(machine); });
                ui.Draw.SetInt(Draw(machine));
                ui.Draw.onChanged = delegate(float value)
                {
                    SetDraw(machine, Mathf.RoundToInt(value));
                    ShowWindow(machine, ui);
                };

                MachineryHelper.InitMachinery(machine, Draw(machine), false);
                machine.EnableTag(Electrolyzer.TURBO_ELIGIBLE_TAG, false);
                machine.EnableTag(MachineHelper.STANDARD_MACHINE_TAG, false);
                machine.onOneSecondItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker marker)
                {
                    try
                    {
                        if (!item.IsTag(MANUAL_TAG) && GeneralHelper.IsItemOwned(item))
                        {
                            if (ui.Note.childItem == null)
                            {
                                GraphUtils.TryAcceptAll(ui.Note, CreateManual(true));
                            }

                            item.EnableTag(MANUAL_TAG, true);
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Error("isotope separator manual failed", e);
                    }

                    if (UiGuard.Shown(item))
                    {
                        ShowWindow(item, ui);
                    }
                };
                machine.onCycleEndSlotItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker marker)
                {
                    try
                    {
                        RunNight(item, ui);
                    }
                    catch (Exception e)
                    {
                        Log.Error("isotope separator night failed", e);
                    }
                };
                UiGuard.Register(machine, delegate { ShowWindow(machine, ui); });
                ModHelper.SetSource(machine, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + ITEM_ID + " failed", e);
            }

            return machine;
        }

        private static MachineryText Line(HorizontalAlignmentOptions align)
        {
            return new MachineryText("", 6, align, false);
        }

        private static void ApplyText(GameItem machine)
        {
            if (machine == null)
            {
                return;
            }

            machine.name = Text.Get("isotope_separator_name");
            machine.shortDescription = Text.Get("isotope_separator_desc");
            machine.flavorText = "";
        }

        private static GameItem CreateManual(bool owned)
        {
            GameItem note = DirectoryMaster.Item("postit", owned);
            note.name = Text.Get("sep_manual_name");
            note.shortDescription = Text.Get("sep_manual_short");
            note.flavorText = Text.Get("sep_manual_flavor");
            note.SetGameItemType("DOCUMENT");
            note.EnableTag("IMPORTANT_TAG", false);
            note.EnableTag("MACHINE_MANUAL_TAG", false);
            note.unitValue = 0L;
            return note;
        }

        public static int Draw(GameItem machine)
        {
            return machine != null && machine.IsTag(DRAW_TAG)
                ? Math.Max(0, machine.GetTagReadonly(DRAW_TAG).GetInt())
                : 0;
        }

        private static void SetDraw(GameItem machine, int draw)
        {
            int value = Math.Max(0, Math.Min(MAX_DRAW, draw));
            if (Draw(machine) == value)
            {
                return;
            }

            machine.ModifyTag(DRAW_TAG, delegate(TagState state) { state.Enable().SetInt(value); }, true);
            // What vanilla shows as the machine's power need in its tooltip.
            machine.ModifyTag("machinery_drawn_power", delegate(TagState state) { state.Enable().SetInt(value); },
                true);
        }

        public static double PerfMult(GameItem machine)
        {
            if (machine == null)
            {
                return 1.0;
            }

            return Math.Max(0.1, 1.0 + 0.25 * (MachineryHelper.GetCurrentPerformanceBonus(machine) / 100.0));
        }

        public static double PowerMult(GameItem machine)
        {
            if (machine == null)
            {
                return 1.0;
            }

            int eff = machine.GetTagReadonly("TOTAL_PERCENTAGE_POWER_BONUS_INT").GetInt();
            return Math.Max(0.1, 1.0 - 0.25 * (eff / 100.0));
        }

        public static double QualityMult(GameItem machine)
        {
            if (machine == null)
            {
                return 1.0;
            }

            return Math.Max(0.1, 1.0 + 0.10 * (MachineryHelper.GetCurrentQualityBonus(machine) / 100.0));
        }

        public static int ActualDraw(GameItem machine, int setting)
        {
            if (setting <= 0)
            {
                return 0;
            }

            return Math.Max(1, (int)Math.Round(setting * PowerMult(machine)));
        }

        private static int BatteryCharge(Ui ui)
        {
            GameItem battery = ui.Battery.childItem;
            if (battery == null)
            {
                return 0;
            }

            if (CurrentConverterHelper.IsCurrentConverter(battery))
            {
                return CurrentConverterHelper.IsOn(battery)
                       && CurrentConverterHelper.IsServiceActive()
                       && !CurrentConverterHelper.IsBlackedOut()
                    ? MAX_DRAW
                    : 0;
            }

            return Math.Max(0, PowerHelper.GetAvailableEnergyFromItem(battery, false));
        }

        // ---- the numbers ------------------------------------------------------------------------------------------------

        public class Reading
        {
            public int Score;
            public int Ingots;
            public double Average;
            public double Threshold;
            public int Draw;
            public double Heat;
            public double Share; // U-235 share of the uranium container, -1 without uranium
            public long Uranium; // uL of uranium in the container
            public double Efficiency; // enrichment
            public double Target; // enrichment: the product's U-235 share, MAX_ENRICH x Efficiency
            public bool CanEnrich; // enrichment: Target above the uranium's share
            public double BreedMl; // breeding, plutonium a night
            public double Pu240; // breeding, Pu-240 share
            public bool PureWater; // uranium slot holds pure water (no uranium)
            public double LidMl; // compressed LiD a night (>= 2600 MW with pure water)
        }

        private static int PurityLevel(GameItem ingot)
        {
            IngotPurityHelper.IngotPurity purity;
            string tag = IngotPurityHelper.GetPurity(ingot);
            return tag != null && IngotPurityHelper.ingotPurities.TryGetValue(tag, out purity) ? purity.PurityLevel : 0;
        }

        private static double Inverted(double x, double peak, double width)
        {
            double d = (x - peak) / width;
            return Math.Max(0.0, 1.0 - d * d);
        }

        // What the machine reads from its own slots.
        private static Reading Read(GameItem machine, Ui ui)
        {
            int[] levels = new int[INGOT_SLOTS];
            for (int i = 0; i < INGOT_SLOTS; i++)
            {
                levels[i] = ui.Ingots[i].childItem != null ? PurityLevel(ui.Ingots[i].childItem) : 0;
            }

            GameItem uranium = ui.Uranium.childItem;
            long u235 = uranium != null ? IaLiquids.Get(uranium, U235) : 0;
            long u238 = uranium != null ? IaLiquids.Get(uranium, U238) : 0;
            double share = u235 + u238 > 0 ? (double)u235 / (u235 + u238) : -1.0;
            Reading r = Calc(levels, Draw(machine), BatteryCharge(ui), share);
            r.Uranium = u235 + u238;
            double pm = PerfMult(machine);
            double qm = QualityMult(machine);
            r.BreedMl *= pm * qm;
            if (uranium != null && r.Uranium == 0)
            {
                long total = WaterHelper.GetTotalVolume(uranium);
                long water = IaLiquids.Get(uranium, "water");
                r.PureWater = total > 0 && water >= total * LID_MIN_WATER_SHARE;
                if (r.PureWater && r.Heat >= P_LID)
                {
                    r.LidMl = LID_MAX_ML * (0.5 + 0.5 * Math.Min(1.0, (r.Heat - P_LID) / (P_MAX - P_LID))) * pm * qm;
                }
            }

            return r;
        }

        // The formulas, from given inputs (the machine's slots, or the calculator's choices): ingot purity levels (0 for
        // an empty slot), the draw set, the battery's charge, and the U-235 share (below 0: no uranium).
        public static Reading Calc(int[] levels, int drawSetting, int battery, double share)
        {
            Reading r = new Reading();
            foreach (int level in levels)
            {
                if (level > 0)
                {
                    r.Score += level;
                    r.Ingots++;
                }
            }

            r.Draw = Math.Max(0, Math.Min(drawSetting, Math.Min(MAX_DRAW, battery)));
            if (r.Ingots > 0)
            {
                r.Average = (double)r.Score / r.Ingots;
                r.Threshold = 20.0 + 16.0 * (r.Average - 5.0);
                double counted = r.Draw <= r.Threshold ? r.Draw : r.Threshold + (r.Draw - r.Threshold) * DRAW_SLIP;
                double s = (double)r.Score / MAX_SCORE;
                double e = counted / MAX_DRAW;
                r.Heat = Math.Max(0.0, P_MAX * Math.Sqrt(s * e) * (1.0 - 0.5 * Math.Abs(s - e)));
            }

            r.Share = share;
            double c = Math.Max(0.0, share);
            if (r.Heat >= P_BREED)
            {
                r.BreedMl = BREED_BASE_ML * Inverted(r.Heat, BREED_PEAK_P, BREED_WIDTH_P) *
                            Inverted(c, BREED_PEAK_C, BREED_WIDTH_C);
                r.Pu240 = PU240_MIN + (PU240_MAX - PU240_MIN) * Math.Min(1.0, (r.Heat - P_BREED) / (P_MAX - P_BREED));
            }
            else if (r.Heat >= P_ENRICH)
            {
                r.Efficiency = 1.0 - Math.Exp(-(r.Heat - P_ENRICH) / (ENRICH_WORK * Math.Max(0.05, 1.0 - c)));
                r.Target = MAX_ENRICH * r.Efficiency;
                r.CanEnrich = r.Target > c;
            }

            return r;
        }

        // What the calculator starts from: this machine's ingots, battery, draw and uranium.
        public static void CurrentInputs(GameItem machine, out int[] levels, out int battery, out int draw,
            out int sharePct)
        {
            levels = new int[INGOT_SLOTS];
            battery = MAX_DRAW;
            draw = Draw(machine);
            sharePct = 1;
            Ui ui;
            if (machine == null || !uis.TryGetValue(machine, out ui))
            {
                return;
            }

            for (int i = 0; i < INGOT_SLOTS; i++)
            {
                levels[i] = ui.Ingots[i].childItem != null ? PurityLevel(ui.Ingots[i].childItem) : 0;
            }

            if (ui.Battery.childItem != null)
            {
                battery = Math.Min(MAX_DRAW, BatteryCharge(ui));
            }

            GameItem uranium = ui.Uranium.childItem;
            long u235 = uranium != null ? IaLiquids.Get(uranium, U235) : 0;
            long u238 = uranium != null ? IaLiquids.Get(uranium, U238) : 0;
            if (u235 + u238 > 0)
            {
                sharePct = (int)Math.Round(100.0 * u235 / (u235 + u238));
            }
        }

        // ---- the window ---------------------------------------------------------------------------------------------------

        private static string Num(double value, int decimals)
        {
            return value.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        private static void ShowWindow(GameItem machine, Ui ui)
        {
            try
            {
                if (!UiGuard.Alive(ui.Zone) || !UiGuard.Alive(ui.Heat))
                {
                    return;
                }

                // The slider reaches as far as the battery's charge, at most 100.
                int cap = Math.Min(MAX_DRAW, BatteryCharge(ui));
                if (!Mathf.Approximately(ui.Draw.max, cap))
                {
                    ui.Draw.SetRange(0f, cap, 1f);
                }

                if (ui.Draw.GetInt() != Math.Min(Draw(machine), cap))
                {
                    ui.Draw.SetInt(Math.Min(Draw(machine), cap));
                }

                Reading r = Read(machine, ui);
                int actualDraw = ActualDraw(machine, r.Draw);
                ui.DrawLabel.SetText(actualDraw != r.Draw
                    ? Text.Get("sep_draw_eff", r.Draw, actualDraw, cap)
                    : Text.Get("sep_draw", r.Draw, cap));
                ui.Score.SetText(Text.Get("sep_score", r.Score, MAX_SCORE, r.Ingots > 0 ? Num(r.Average, 1) : "-"));
                string threshold = r.Ingots > 0 ? Num(r.Threshold, 0) : "-";
                ui.Threshold.SetText(r.Ingots > 0 && r.Draw > r.Threshold
                    ? "<color=#E2B04B>" + Text.Get("sep_threshold_over", threshold) + "</color>"
                    : Text.Get("sep_threshold", threshold));
                ui.Heat.SetText(Text.Get("sep_heat", Num(r.Heat, 0)));
                ui.HeatBar.SetValue((float)Math.Min(1.0, r.Heat / P_MAX));
                if (r.PureWater && r.Heat >= P_LID)
                {
                    ui.HeatBar.SetColor(new Color32(0x7a, 0xd4, 0xe0, 0xff));
                    ui.Zone.SetText(Text.Get("sep_zone_lid", Num(r.LidMl, 0)));
                }
                else if (r.Heat >= P_BREED)
                {
                    ui.HeatBar.SetColor(new Color32(0xf2, 0xa0, 0x5a, 0xff));
                    ui.Zone.SetText(Text.Get("sep_zone_breed", Num(r.BreedMl, 1), Num(r.Pu240 * 100.0, 0)));
                }
                else if (r.Heat >= P_ENRICH)
                {
                    ui.HeatBar.SetColor(new Color32(0x67, 0xc8, 0xd0, 0xff));
                    ui.Zone.SetText(r.Share >= 0 && !r.CanEnrich
                        ? "<color=#E2B04B>" + Text.Get("sep_zone_enrich_none", Num(r.Target * 100.0, 1)) + "</color>"
                        : Text.Get("sep_zone_enrich", Num(r.Efficiency * 100.0, 0), Num(r.Target * 100.0, 1)));
                }
                else
                {
                    ui.HeatBar.SetColor(new Color32(0x88, 0x94, 0x8a, 0xff));
                    ui.Zone.SetText(Text.Get("sep_zone_idle"));
                }

                ui.Share.SetText(r.PureWater ? Text.Get("sep_pure_water")
                    : r.Share < 0 ? Text.Get("sep_no_uranium")
                    : Text.Get("sep_share", Num(r.Share * 100.0, 1), Num(r.Uranium / 1000.0, 1)));
            }
            catch (Exception e)
            {
                UiGuard.Fail(machine, "isotope separator window refresh failed", e);
            }
        }

        // ---- the night ---------------------------------------------------------------------------------------------------

        private static void RunNight(GameItem machine, Ui ui)
        {
            GameItem battery = ui.Battery.childItem;
            if (battery == null)
            {
                return;
            }

            Reading r = Read(machine, ui);
            if (r.Heat < P_ENRICH || r.Draw <= 0)
            {
                Log.Info("isotope separator idle: " + Num(r.Heat, 0) + " MW");
                return;
            }

            int actualDraw = ActualDraw(machine, r.Draw);
            Func<bool> consume = delegate
            {
                if (actualDraw > 0)
                {
                    bool powered = CurrentConverterHelper.IsCurrentConverter(battery)
                        ? CurrentConverterHelper.Supply(battery, actualDraw)
                        : PowerHelper.DrawPowerSource(battery, actualDraw);
                    if (!powered)
                    {
                        Log.Info("isotope separator: the power source could not give " + actualDraw);
                        return false;
                    }
                }

                // The ingots are the vapour: used up only when a night's run actually produces output.
                foreach (GameSlotInventory slot in ui.Ingots)
                {
                    GameItem ingot = slot.childItem;
                    if (ingot != null)
                    {
                        slot.Expel(ingot);
                        ingot.Destroy();
                    }
                }

                return true;
            };
            string done = (r.PureWater && r.Heat >= P_LID) ? SynthesizeLid(machine, ui, r, consume)
                : r.Heat >= P_BREED ? Breed(machine, ui, r, consume) : Enrich(machine, ui, r, consume);
            Log.Info("isotope separator night: " + Num(r.Heat, 0) + " MW, draw " + actualDraw + " (set " + r.Draw +
                     "), " + done);
        }

        private static string Enrich(GameItem machine, Ui ui, Reading r, Func<bool> consume)
        {
            GameItem source = ui.Uranium.childItem;
            GameItem product = ui.OutU235.childItem;
            if (source == null || r.Uranium <= 0 || product == null)
            {
                return "nothing to enrich (no uranium or no enriched-uranium container)";
            }

            if (!r.CanEnrich)
            {
                return "the heat enriches only to " + Num(r.Target * 100.0, 1) + "%, the uranium is already at "
                       + Num(r.Share * 100.0, 1) + "%";
            }

            int u235 = IaLiquids.Get(source, U235);
            int u238 = IaLiquids.Get(source, U238);
            double c = (double)u235 / (u235 + u238);
            // Feed F at share c splits into product at p and tails at t = c (1 - E):
            // product P = F (c - t) / (p - t), the rest is tails.
            double p = r.Target;
            double t = c * (1.0 - r.Efficiency);
            double cut = (c - t) / (p - t); // share of the feed that leaves as product
            double qm = QualityMult(machine);
            // How much uranium this night handles: the nightly limit (scaled by performance), what there is, and room.
            double feed = Math.Min(PROCESS_UL * PerfMult(machine), (double)u235 + u238);
            feed = Math.Min(feed, WaterHelper.GetFreeCapacity(product) / (cut * qm));
            GameItem tails = ui.OutTails.childItem;
            if (tails != null && cut < 1.0)
            {
                feed = Math.Min(feed, WaterHelper.GetFreeCapacity(tails) / (1.0 - cut));
            }

            double made = feed * cut;
            if (made < 1)
            {
                return "no room in the output containers";
            }

            if (!consume())
            {
                return "aborted (power source insufficient)";
            }

            int take235 = Math.Min(u235, (int)Math.Floor(made * p));
            int take238 = Math.Min(u238, (int)Math.Floor(made) - take235);
            IaLiquids.Set(source, U235, u235 - take235);
            IaLiquids.Set(source, U238, u238 - take238);
            int out235 = (int)Math.Round(take235 * qm);
            int out238 = (int)Math.Round(take238 * qm);
            int room = WaterHelper.GetFreeCapacity(product);
            if (out235 + out238 > room && out235 + out238 > 0)
            {
                double s = (double)room / (out235 + out238);
                out235 = (int)Math.Floor(out235 * s);
                out238 = Math.Max(0, room - out235);
            }

            WaterHelper.AddLiquid(product, U235, out235);
            WaterHelper.AddLiquid(product, U238, out238);
            string tailsNote = "the tails stay in the source";
            if (tails != null)
            {
                // The rest of the feed, now leaner in U-235, goes to the tails container.
                int tails235 = Math.Max(0, Math.Min(u235 - take235, (int)Math.Floor(feed * c) - take235));
                int tails238 = Math.Max(0, Math.Min(u238 - take238, (int)Math.Floor(feed * (1.0 - c)) - take238));
                IaLiquids.Set(source, U235, IaLiquids.Get(source, U235) - tails235);
                IaLiquids.Set(source, U238, IaLiquids.Get(source, U238) - tails238);
                WaterHelper.AddLiquid(tails, U235, tails235);
                WaterHelper.AddLiquid(tails, U238, tails238);
                SpriteHelper.UpdateWaterContainerSprite(tails);
                tailsNote = (tails235 + tails238) + " uL tails";
            }

            WaterFeatureHelper.OnLiquidContainerPourOutOf(source);
            SpriteHelper.UpdateWaterContainerSprite(source);
            SpriteHelper.UpdateWaterContainerSprite(product);
            if (out235 > 0)
            {
                RevRadical.OnUraniumEnriched((out235 + out238) / 1000.0);
            }

            return "enriched " + Num(feed, 0) + " uL at " + Num(c * 100.0, 2) + "% into " + (out235 + out238) +
                   " uL at "
                   + Num(p * 100.0, 1) + "% (efficiency " + Num(r.Efficiency * 100.0, 0) + "%), " + tailsNote;
        }

        private static string Breed(GameItem machine, Ui ui, Reading r, Func<bool> consume)
        {
            GameItem source = ui.Uranium.childItem;
            GameItem product = ui.OutPu.childItem;
            if (source == null || r.Uranium <= 0 || product == null)
            {
                return "nothing to breed (no uranium or no plutonium container)";
            }

            int u235 = IaLiquids.Get(source, U235);
            int u238 = IaLiquids.Get(source, U238);
            int totalU = u235 + u238;
            double qm = QualityMult(machine);
            // Feed consumed scales with base output (before quality bonus); quality scales output quantity.
            double maxByFeed = (totalU / BREED_FEED_RATIO) * qm;
            double made = Math.Min(r.BreedMl * 1000.0, maxByFeed);
            made = Math.Min(made, WaterHelper.GetFreeCapacity(product));
            if (made < 1)
            {
                return "no plutonium (" + Num(r.BreedMl, 2) + " mL predicted, or no room)";
            }

            if (!consume())
            {
                return "aborted (power source insufficient)";
            }

            int madeUl = (int)Math.Floor(made);
            int feedUl = Math.Min(totalU, (int)Math.Round((madeUl / qm) * BREED_FEED_RATIO));
            double c = (double)u235 / totalU;
            int use235 = Math.Min(u235, (int)Math.Round(feedUl * c));
            int use238 = Math.Min(u238, feedUl - use235);
            int pu240 = (int)Math.Floor(madeUl * r.Pu240);
            int pu239 = madeUl - pu240;
            IaLiquids.Set(source, U235, u235 - use235);
            IaLiquids.Set(source, U238, u238 - use238);
            WaterHelper.AddLiquid(product, PU239, pu239);
            WaterHelper.AddLiquid(product, PU240, pu240);
            WaterFeatureHelper.OnLiquidContainerPourOutOf(source);
            SpriteHelper.UpdateWaterContainerSprite(source);
            SpriteHelper.UpdateWaterContainerSprite(product);
            if (madeUl > 0)
            {
                RevRadical.OnPlutoniumBred(madeUl / 1000.0);
            }

            return "bred " + pu239 + " uL Pu-239 and " + pu240 + " uL Pu-240 from " + feedUl + " uL uranium";
        }

        private static string SynthesizeLid(GameItem machine, Ui ui, Reading r, Func<bool> consume)
        {
            GameItem source = ui.Uranium.childItem;
            GameItem product = ui.OutPu.childItem;
            if (source == null || !r.PureWater || product == null || r.LidMl <= 0)
            {
                return "nothing to synthesize (no pure water or no output container)";
            }

            int water = IaLiquids.Get(source, "water");
            double qm = QualityMult(machine);
            double made = Math.Min(r.LidMl * 1000.0, (water / LID_WATER_RATIO) * qm);
            made = Math.Min(made, WaterHelper.GetFreeCapacity(product));
            if (made < 1)
            {
                return "no room or not enough water for compressed LiD";
            }

            if (!consume())
            {
                return "aborted (power source insufficient)";
            }

            int madeUl = (int)Math.Floor(made);
            int waterUsed = Math.Min(water, (int)Math.Round((madeUl / qm) * LID_WATER_RATIO));
            IaLiquids.Set(source, "water", water - waterUsed);
            WaterHelper.AddLiquid(product, LID, madeUl);
            WaterFeatureHelper.OnLiquidContainerPourOutOf(source);
            SpriteHelper.UpdateWaterContainerSprite(source);
            SpriteHelper.UpdateWaterContainerSprite(product);
            return "synthesized " + madeUl + " uL compressed LiD from " + waterUsed + " uL water";
        }

        // Waste-line plutonium (nc_plutonium) gradually converts into Pu-239 when mixed into a container
        // that already holds Pu-239 (5% per tick, at least 50 uL so small batches finish cleanly).
        public static int ConvertWastePlutonium(GameItem container)
        {
            if (container == null)
            {
                return 0;
            }

            int wastePu = IaLiquids.Get(container, NcLiquids.PLUTONIUM);
            if (wastePu <= 0 || IaLiquids.Get(container, PU239) <= 0)
            {
                return 0;
            }

            int amount = Math.Min(wastePu, Math.Max(50, (int)Math.Ceiling(wastePu * 0.05)));
            IaLiquids.Set(container, NcLiquids.PLUTONIUM, wastePu - amount);
            IaLiquids.Set(container, PU239, IaLiquids.Get(container, PU239) + amount);
            return 1;
        }

        // ---- debug --------------------------------------------------------------------------------------------------------

        private static void OnGameLoaded()
        {
            try
            {
                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    if (IsSeparator(item))
                    {
                        item.EnableTag(Electrolyzer.TURBO_ELIGIBLE_TAG, false);
                        item.EnableTag(MachineHelper.STANDARD_MACHINE_TAG, false);
                        MachineHelper.LoadUpgrade(item);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("fixing loaded isotope separators failed", e);
            }

            try
            {
                if (ModHelper.GetModData(DreamToxinMod.MOD_ID, TEST_FLAG_KEY, null) == AntibioticTestKit.FLAG_PENDING)
                {
                    ModHelper.SetModData(DreamToxinMod.MOD_ID, TEST_FLAG_KEY, AntibioticTestKit.FLAG_GIVEN);
                    Log.Info("this save asked for the isotope separator test kit");
                    SpawnKit();
                }
            }
            catch (Exception e)
            {
                Log.Error("giving the isotope separator test kit on load failed", e);
            }
        }

        // The machine with a charged battery, ingots of every purity, natural (1%) and 20% uranium, and empty bottles.
        public static void SpawnKit()
        {
            try
            {
                GameItem machine = DirectoryMaster.Item(ITEM_ID, true);
                Ui ui;
                if (uis.TryGetValue(machine, out ui))
                {
                    GraphUtils.TryAcceptAll(ui.Battery, PreBuiltItemHelper.EnergyCredit(100));
                }

                ModHelper.MoveItemToInventory(machine);
                foreach (string purity in new string[]
                         {
                             "INGOT_PURITY_VERY_LOW", "INGOT_PURITY_LOW", "INGOT_PURITY_FAIR",
                             "INGOT_PURITY_FAIR", "INGOT_PURITY_HIGH", "INGOT_PURITY_HIGH", "INGOT_PURITY_VERY_HIGH",
                             "INGOT_PURITY_VERY_HIGH", "INGOT_PURITY_PERFECT", "INGOT_PURITY_PERFECT",
                             "INGOT_PURITY_PERFECT",
                             "INGOT_PURITY_PERFECT"
                         })
                {
                    GameItem ingot = DirectoryMaster.Item("metal_ingot", true);
                    IngotPurityHelper.SetPurity(ingot, purity);
                    ModHelper.MoveItemToInventory(ingot);
                }

                ModHelper.MoveItemToInventory(Uranium(1000, 99000));
                ModHelper.MoveItemToInventory(Uranium(20000, 80000));
                for (int i = 0; i < 3; i++)
                {
                    ModHelper.MoveItemToInventory(Uranium(0, 0));
                }

                ModHelper.MoveItemToInventory(PreBuiltItemHelper.EnergyCredit(100));
            }
            catch (Exception e)
            {
                Log.Error("isotope separator debug kit failed", e);
            }
        }

        private static GameItem Uranium(int u235, int u238)
        {
            GameItem bottle = DirectoryMaster.Item("bottled_water", true);
            WaterHelper.EmptyContainer(bottle);
            if (u235 > 0)
            {
                WaterHelper.AddLiquid(bottle, U235, u235);
            }

            if (u238 > 0)
            {
                WaterHelper.AddLiquid(bottle, U238, u238);
            }

            return bottle;
        }

        public static void RunAllNight()
        {
            try
            {
                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    Ui ui;
                    if (IsSeparator(item) && uis.TryGetValue(item, out ui))
                    {
                        RunNight(item, ui);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("isotope separator debug night failed", e);
            }
        }
    }
}