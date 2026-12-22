// Mod settings (mod list -> this mod -> settings). Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace VanillaChemExt
{
    public static class IaSettings
    {
        // Section names are plain strings and mod localization is not loaded during OnEnable, so it is bilingual.
        public const string SECTION = "蒸发 / Evaporation";
        public const string REACTION_SECTION = "反应 / Reactions";
        public const string FRIDGE_SECTION = "冰箱 / Fridge";
        public const string FERMENT_SECTION = "发酵 / Fermentation";

        private static ConfigEntry<int> waterBoilPercent;
        private static ConfigEntry<int> reactionSpeedPercent;
        private static ConfigEntry<int> vanillaReactionSpeedPercent;
        private static ConfigEntry<int> fridgeCoolPercent;
        private static ConfigEntry<int> fermentPercent;

        public const string CARTEL_SECTION = "卡特尔 / Cartel";
        private static ConfigEntry<bool> cartelEnabled;
        private static ConfigEntry<bool> cartelPeerEnabled;

        public const string WINE_SECTION = "葡萄酒 / Wine";
        private static ConfigEntry<bool> blendedWineDefaultGenuine;

        // Blended wine pressed in the Chem Finisher comes out labelled genuine instead of blended (FakeWine.cs). Off by
        // default.
        public static bool BlendedWineDefaultGenuine
        {
            get { return blendedWineDefaultGenuine != null && blendedWineDefaultGenuine.Value; }
        }

        public const string HPLC_SECTION = "色谱仪 / HPLC";
        private static ConfigEntry<int> hplcMethanolPercent;

        // Methanol the HPLC uses up per mL of solute (Hplc.CostPerUl), as a percentage of the default (0..500). 0 makes it free.
        public static int HplcMethanolPercent
        {
            get
            {
                int value = hplcMethanolPercent != null ? hplcMethanolPercent.Value : 100;
                return Math.Max(0, Math.Min(500, value));
            }
        }

        public const string FILTER_SECTION = "过滤 / Filtering";
        private static ConfigEntry<bool> keepFilterResidue;
        private static ConfigEntry<int> advancedFabricRepair;

        // Filters (Kotton fabric, advanced Kotton fabric, the water filters, the hydroreed filter) keep what they catch,
        // to be poured out again (FilterResidue.cs). On by default; while off they catch nothing new, as in vanilla.
        public static bool KeepFilterResidue
        {
            get { return keepFilterResidue == null || keepFilterResidue.Value; }
        }

        // Durability the advanced Kotton fabric regains each night (AdvancedFabric.cs); 1000 is a full repair. Typed in,
        // so kept to 0..MAX_DURABILITY here.
        public static int AdvancedFabricRepair
        {
            get
            {
                int value = advancedFabricRepair != null ? advancedFabricRepair.Value : AdvancedFabric.DAILY_REPAIR;
                return Math.Max(0, Math.Min(AdvancedFabric.MAX_DURABILITY, value));
            }
        }

        // The cartel expansion (CartelNetwork.cs): the Cartel Network, the watching path, the boycott, Security's route
        // against the cartel and the cartel merchants. Off by default; while off none of it does anything.
        public static bool CartelEnabled
        {
            get { return cartelEnabled != null && cartelEnabled.Value; }
        }

        // Whether the Peer, one of the cartel merchants (CartelPeer in CartelNetwork.cs), still visits. On by default; it
        // only matters while the cartel expansion is on.
        public static bool CartelPeerEnabled
        {
            get { return cartelPeerEnabled == null || cartelPeerEnabled.Value; }
        }

        // Speed at which yeast turns sugar into alcohol overnight, as a percentage of the base rate (25..1000).
        public static int FermentPercent
        {
            get
            {
                int value = fermentPercent != null ? fermentPercent.Value : 100;
                return Math.Max(25, Math.Min(1000, value));
            }
        }

        // Speed at which a powered fridge moves its containers toward 3 C (chill) or -18 C (freezer), as a
        // percentage of vanilla (100..2000).
        public static int FridgeCoolPercent
        {
            get
            {
                int value = fridgeCoolPercent != null ? fridgeCoolPercent.Value : 400;
                return Math.Max(100, Math.Min(2000, value));
            }
        }

        // Speed of vanilla boiling (every evaporative liquid above its boiling point), as a percentage of vanilla (10..1000).
        // The config key is still "water_boil_percent" (up to 1.10 it only scaled water), so a saved setting carries over.
        public static int BoilPercent
        {
            get
            {
                int value = waterBoilPercent != null ? waterBoilPercent.Value : 100;
                return Math.Max(10, Math.Min(1000, value));
            }
        }

        // Speed of this mod's real-time chemical reactions (liquid reactions and gas canister synthesis), as a percentage
        // of the default rate (10%..1000%).
        public static int ReactionPercent
        {
            get
            {
                return reactionSpeedPercent != null ? Math.Max(10, Math.Min(1000, reactionSpeedPercent.Value)) : 100;
            }
        }

        // Speed of vanilla's 21 real-time non-boiling chemical reactions inside HandleTemperatureReaction (10%..1000%).
        // Boiling is excluded (controlled separately by BoilPercent), and other mods' patches are untouched.
        public static int VanillaReactionPercent
        {
            get
            {
                return vanillaReactionSpeedPercent != null
                    ? Math.Max(10, Math.Min(1000, vanillaReactionSpeedPercent.Value))
                    : 100;
            }
        }

        public static void Register()
        {
            try
            {
                // No min/max on numeric entries: the mod settings window draws a ranged number as a slider and an
                // unranged one as a text input field. Each getter clamps typed values to its valid range.
                ModConfig config = ModConfig.For(DreamToxinMod.MOD_ID);
                waterBoilPercent = config.Define("water_boil_percent", 100, SECTION,
                    () => IaText.Get("setting_water_boil"), (int?)null, (int?)null,
                    () => IaText.Get("setting_water_boil_tooltip"), false);
                reactionSpeedPercent = config.Define("reaction_speed_percent", 100, REACTION_SECTION,
                    () => IaText.Get("setting_reaction_speed"), (int?)null, (int?)null,
                    () => IaText.Get("setting_reaction_speed_tooltip"), false);
                vanillaReactionSpeedPercent = config.Define("vanilla_reaction_speed_percent", 100, REACTION_SECTION,
                    () => IaText.Get("setting_vanilla_reaction_speed"), (int?)null, (int?)null,
                    () => IaText.Get("setting_vanilla_reaction_speed_tooltip"), false);
                fridgeCoolPercent = config.Define("fridge_cool_percent", 400, FRIDGE_SECTION,
                    () => IaText.Get("setting_fridge_cool"), (int?)null, (int?)null,
                    () => IaText.Get("setting_fridge_cool_tooltip"), false);
                fermentPercent = config.Define("ferment_percent", 100, FERMENT_SECTION,
                    () => IaText.Get("setting_ferment"), (int?)null, (int?)null,
                    () => IaText.Get("setting_ferment_tooltip"), false);
                cartelEnabled = config.Define("cartel_expansion", false, CARTEL_SECTION,
                    () => IaText.Get("setting_cartel"), () => IaText.Get("setting_cartel_tooltip"), false);
                cartelPeerEnabled = config.Define("cartel_peer", true, CARTEL_SECTION,
                    () => IaText.Get("setting_cartel_peer"), () => IaText.Get("setting_cartel_peer_tooltip"), false);
                blendedWineDefaultGenuine = config.Define("blended_wine_default_genuine", false, WINE_SECTION,
                    () => IaText.Get("setting_wine_genuine"), () => IaText.Get("setting_wine_genuine_tooltip"), false);
                keepFilterResidue = config.Define("keep_filter_residue", true, FILTER_SECTION,
                    () => IaText.Get("setting_filter_residue"), () => IaText.Get("setting_filter_residue_tooltip"),
                    false);
                hplcMethanolPercent = config.Define("hplc_methanol_percent", 100, HPLC_SECTION,
                    () => IaText.Get("setting_hplc_methanol"), (int?)null, (int?)null,
                    () => IaText.Get("setting_hplc_methanol_tooltip"), false);
                advancedFabricRepair = config.Define("advanced_fabric_repair", AdvancedFabric.DAILY_REPAIR,
                    FILTER_SECTION,
                    () => IaText.Get("setting_fabric_repair"), (int?)null, (int?)null,
                    () => IaText.Get("setting_fabric_repair_tooltip"), false);
            }
            catch (Exception e)
            {
                IaLog.Error("settings registration failed", e);
            }
        }
    }

// Powered fridges cool (or warm) each container by a fixed number of degrees per second; scale it.
    [HarmonyPatch(typeof(MachineFridge), "CoolZoneContainers")]
    public static class FridgeCoolSpeedPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Prefix(ref double degreesPerSecond)
        {
            degreesPerSecond = degreesPerSecond * IaSettings.FridgeCoolPercent / 100.0;
        }
    }

// Vanilla boiling removes 2% (at least 0.1 mL) of each liquid above its boiling point per tick. Scale the
// amount it removed of every liquid by the setting.
    [HarmonyPatch(typeof(ChemicalHelper), "HandleBoilingReaction")]
    public static class BoilSpeedPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Prefix(GameItem container, out Dictionary<string, int> __state)
        {
            __state = null;
            if (container == null || IaSettings.BoilPercent == 100)
            {
                return;
            }

            foreach (Liquid liquid in Liquid.Liquids)
            {
                if (!liquid.isEvaporative)
                {
                    continue;
                }

                int amount = IaLiquids.Get(container, liquid.identifier);
                if (amount > 0)
                {
                    if (__state == null)
                    {
                        __state = new Dictionary<string, int>();
                    }

                    __state[liquid.identifier] = amount;
                }
            }
        }

        private static void Postfix(GameItem container, Dictionary<string, int> __state)
        {
            int percent = IaSettings.BoilPercent;
            if (container == null || percent == 100 || __state == null)
            {
                return;
            }

            foreach (KeyValuePair<string, int> entry in __state)
            {
                int removed = entry.Value - IaLiquids.Get(container, entry.Key);
                if (removed <= 0)
                {
                    continue;
                }

                int scaled = (int)Math.Min((long)entry.Value, (long)removed * percent / 100);
                IaLiquids.Set(container, entry.Key, entry.Value - scaled);
            }
        }
    }

// Accumulates fractional ticks for IaSettings.ReactionPercent per item and reaction channel, so accelerating or
// slowing mod reactions preserves exact stoichiometry and side-reaction ratios.
    public static class ReactionClock
    {
        public const int CHANNEL_MAIN = 0;
        public const int CHANNEL_IA = 1;
        public const int CHANNEL_NC = 2;
        public const int CHANNEL_GAS = 3;
        public const int CHANNEL_VANILLA = 4;

        private class Bucket
        {
            public double Credit;
        }

        private static readonly ConditionalWeakTable<GameItem, Bucket>[] channels =
        {
            new ConditionalWeakTable<GameItem, Bucket>(),
            new ConditionalWeakTable<GameItem, Bucket>(),
            new ConditionalWeakTable<GameItem, Bucket>(),
            new ConditionalWeakTable<GameItem, Bucket>(),
            new ConditionalWeakTable<GameItem, Bucket>()
        };

        public static int Steps(GameItem item, int channel)
        {
            return StepsWithPercent(item, channel, IaSettings.ReactionPercent);
        }

        public static int StepsVanilla(GameItem item)
        {
            return StepsWithPercent(item, CHANNEL_VANILLA, IaSettings.VanillaReactionPercent);
        }

        private static int StepsWithPercent(GameItem item, int channel, int pct)
        {
            if (pct == 100)
            {
                return 1;
            }

            if (item == null || channel < 0 || channel >= channels.Length)
            {
                return 0;
            }

            Bucket b = channels[channel].GetOrCreateValue(item);
            b.Credit += pct / 100.0;
            int steps = (int)Math.Floor(b.Credit + 1e-6);
            if (steps > 0)
            {
                b.Credit = Math.Max(0.0, b.Credit - steps);
            }

            return steps;
        }

        public static int ReadTickTag(GameItem item, string tag)
        {
            return item != null && item.IsTag(tag) ? item.GetTagReadonly(tag).GetInt() : 0;
        }

        public static void WriteTickTag(GameItem item, string tag, int value)
        {
            if (item == null || value <= 0)
            {
                return;
            }

            item.ModifyTag(tag, delegate(TagState state) { state.Enable().SetInt(value); }, true);
        }
    }

// Scales only vanilla's 21 non-boiling reaction methods directly, without patching HandleTemperatureReaction.
// Each method tracks its own per-container fractional credit and passes the step count via local __state, so mods
// that replace or short-circuit HandleTemperatureReaction (such as ChemExt and QuickReactions) never interfere.
    [HarmonyPatch]
    public static class VanillaReactionStepPatch
    {
        private class Bucket
        {
            public double Credit;
        }

        private static readonly string[] MethodNames =
        {
            "HandleMicrobeHeat",
            "HandleMicrobeAlcohol",
            "HandleCatalyticCultureHeat",
            "HandleOrganicWasteHeat",
            "HandleDreamCapMushReaction",
            "HandleNightmareCapMushReaction",
            "HandleCoffeeBeanExtractionSolvent",
            "HandleCoffeeBeanExtractionWater",
            "HandleNomoreReaction",
            "HandleDreamCapExtractDegradation",
            "HandleDreamCapMushDegradation",
            "HandleNightmareCapExtractDegradation",
            "HandleNightmareCapMushDegradation",
            "HandleCharringReaction",
            "HandleCharAshing",
            "HandleSaltpeterReaction",
            "HandleBlackPowderReaction",
            "HandleOrganicWasteMineralization",
            "HandleAcidBaseMicrobeKill",
            "HandleStabilizingAgentSedimentation",
            "HandleProteinPrecipitation",
            "HandleSugarPrecipitation",
            "HandleLipobondAgentSedimentation",
            "HandleAcidBaseNeutralization",
            "HandleFantaHeat",
            "HandleMethylolHeatReaction",
            "HandleChlorine"
        };

        private static readonly Dictionary<MethodBase, Func<GameItem, int>> runners =
            new Dictionary<MethodBase, Func<GameItem, int>>();

        private static readonly Dictionary<MethodBase, ConditionalWeakTable<GameItem, Bucket>> buckets =
            new Dictionary<MethodBase, ConditionalWeakTable<GameItem, Bucket>>();

        private static bool inStep;

        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static IEnumerable<MethodBase> TargetMethods()
        {
            Type[] sig = { typeof(GameItem) };
            foreach (string name in MethodNames)
            {
                MethodInfo m = AccessTools.Method(typeof(ChemicalHelper), name, sig);
                if (m != null && m.ReturnType == typeof(int))
                {
                    yield return m;
                }
            }
        }

        private static int NextSteps(GameItem container, MethodBase method, int pct)
        {
            if (container == null || method == null)
            {
                return 1;
            }

            ConditionalWeakTable<GameItem, Bucket> table;
            if (!buckets.TryGetValue(method, out table))
            {
                table = new ConditionalWeakTable<GameItem, Bucket>();
                buckets[method] = table;
            }

            Bucket b = table.GetOrCreateValue(container);
            b.Credit += pct / 100.0;
            int steps = (int)Math.Floor(b.Credit + 1e-6);
            if (steps > 0)
            {
                b.Credit = Math.Max(0.0, b.Credit - steps);
            }

            return steps;
        }

        private static bool Prefix(GameItem __0, MethodBase __originalMethod, out int __state, ref int __result)
        {
            if (inStep)
            {
                __state = 1;
                return true;
            }

            int pct = IaSettings.VanillaReactionPercent;
            if (pct == 100)
            {
                __state = 1;
                return true;
            }

            int steps = NextSteps(__0, __originalMethod, pct);
            __state = steps;
            if (steps <= 0)
            {
                __result = 0;
                return false;
            }

            return true;
        }

        private static void Postfix(GameItem __0, MethodBase __originalMethod, int __state, ref int __result)
        {
            if (inStep || __result <= 0 || __state <= 1 || __0 == null || __originalMethod == null)
            {
                return;
            }

            Func<GameItem, int> runner;
            if (!runners.TryGetValue(__originalMethod, out runner))
            {
                MethodInfo mi = __originalMethod as MethodInfo;
                if (mi == null)
                {
                    return;
                }

                runner = (Func<GameItem, int>)Delegate.CreateDelegate(typeof(Func<GameItem, int>), mi);
                runners[__originalMethod] = runner;
            }

            inStep = true;
            try
            {
                for (int i = 1; i < __state; i++)
                {
                    if (runner(__0) <= 0)
                    {
                        break;
                    }
                }
            }
            finally
            {
                inStep = false;
            }
        }
    }
}