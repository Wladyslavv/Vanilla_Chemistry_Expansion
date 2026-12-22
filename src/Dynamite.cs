// Dynamite: a bundle of sticks pressed in the Chem Finisher from dry TNT (FlavorChemistry.TNT) and/or HMX
// (FlavorChemistry.HMX). Like the vanilla breaching C4 it is a weapon and munition at contraband level 3 (+100% markup).
// When HMX makes up at least 80% of the active explosive (HMX + TNT), the bundle gains the High Explosive tag
// (VCE_HIGH_EXPLOSIVE_TAG) and +50% base value.
//
// Balance (per 80 g coffee bean, same purity grade either way):
//   caffeine pills: 4.4 mL caffeine + 75% of 25.8 mL mush by alcohol extraction = 23.75 mL; a pill is 5 mL for 10,
//                   so 47.5 a bean.
//   dynamite:       the same caffeine turned to fat at 150 C plus the bean's 8 mL of fat = 31.75 mL fat -> 25.4 mL
//                   toluene -> 25.4 mL TNT (with 76.2 mL nitric acid, i.e. 76.2 mL nitric oxide from the
//                   electrolyzer). 1.26 a mL (315 per 250 mL) x2 contraband markup = 64.0, less about 0.8 of battery
//                   power (0.2 nights of nitric oxide at 375 mL a night + 0.13 of fat electrolysis, at 24 power a night
//                   and 0.1 a unit) = 63.2, about 33% over pills.
// One bundle is 250 mL of TNT (or HMX): about 10 beans' worth, and 750 mL of nitric oxide, two electrolyzer nights.
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using HarmonyLib;

namespace VanillaChemExt
{
    public static class Dynamite
    {
        public const string ITEM_ID = "vce_dynamite";
        public const string SPRITE = "vce_dynamite";
        public const int REQUIRED_VOLUME = 250000;
        public const long VALUE = 315;
        public const int CONTRABAND_LEVEL = 3;

        public const string HIGH_EXPLOSIVE_TAG = "VCE_HIGH_EXPLOSIVE_TAG";
        public const int HIGH_EXPLOSIVE_MARKUP_PERCENT = 50;
        public const int HIGH_EXPLOSIVE_MIN_HMX_PERCENT = 80;

        public static void Register()
        {
            ModHook.OnCreateTooltipLate -= OnCreateTooltip;
            ModHook.OnCreateTooltipLate += OnCreateTooltip;
            if (FinisherRecipes.Find(ITEM_ID) != null)
            {
                return;
            }

            ChemFinisherRecipe recipe = new ChemFinisherRecipe();
            recipe.identifier = ITEM_ID;
            recipe.displayName = IaText.Get("dynamite_name");
            recipe.requiredVolume = REQUIRED_VOLUME;
            recipe.isRequireDry = true;
            recipe.activeIngredientId = FlavorChemistry.TNT;
            ChemFinisherRecipe.chemFinisherRecipes.Add(recipe);
        }

        public static void Unregister()
        {
            ModHook.OnCreateTooltipLate -= OnCreateTooltip;
            ChemFinisherRecipe.chemFinisherRecipes.RemoveAll(r => r.identifier == ITEM_ID);
        }

        public static void RefreshNames()
        {
            ChemFinisherRecipe recipe = FinisherRecipes.Find(ITEM_ID);
            if (recipe != null)
            {
                recipe.displayName = IaText.Get("dynamite_name");
            }
        }

        public static void AddItems(ModItemDirectory directory)
        {
            directory.Add(ITEM_ID, Create);
        }

        public static GameItem Create()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(ITEM_ID);
            try
            {
                item.name = IaText.Get("dynamite_name");
                item.shortDescription = IaText.Get("dynamite_desc");
                item.flavorText = IaText.Get("dynamite_flavor");
                item.unitValue = VALUE;
                item.SetGameItemType("WEAPON");
                item.SetGameItemType("MUNITION");
                ContrabandHelper.InitContrabandItem(item, CONTRABAND_LEVEL);
                ChemicalHelper.InitChemItem(item, false, false);
                // Default contents for bundles not made in the Chem Finisher (debug spawns): street grade.
                ChemFinisherRecipe.SetCompositionByPurity(item, 60, 80, REQUIRED_VOLUME, FlavorChemistry.TNT);
                ChemicalProductHelper.InitChemicalProduct(item, FlavorChemistry.TNT);
                AudioHelper.InitSolidMetal(item);
                BeerSprites.Apply(item, SPRITE);
                ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                IaLog.Error("create " + ITEM_ID + " failed", e);
            }

            return item;
        }

        public static void ApplyHighExplosive(GameItem item)
        {
            if (item == null || item.IsTag(HIGH_EXPLOSIVE_TAG))
            {
                return;
            }

            item.EnableTag(HIGH_EXPLOSIVE_TAG, true);
            item.unitValue = item.unitValue + (long)Math.Round(item.unitValue * HIGH_EXPLOSIVE_MARKUP_PERCENT / 100.0);
            item.ValidateShapeState();
        }

        public static void OnCreateTooltip(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || item == null || item.identifier != ITEM_ID)
                {
                    return;
                }

                if (item.IsTag(HIGH_EXPLOSIVE_TAG))
                {
                    builder.AddLine(IaText.Get("dynamite_tooltip_high_explosive", HIGH_EXPLOSIVE_MARKUP_PERCENT), true,
                        RenderHandler.ColorPalette.LightOrange);
                }
            }
            catch (Exception e)
            {
                IaLog.Error("dynamite tooltip failed", e);
            }
        }

        public static void SpawnKit()
        {
            try
            {
                GameItem item = DirectoryMaster.Item(ITEM_ID, true);
                ChemicalProductHelper.GradeProduct(item);
                GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, item);
            }
            catch (Exception e)
            {
                IaLog.Error("dynamite debug kit failed", e);
            }
        }
    }

// Lets the dynamite Chem Finisher recipe count both TNT and HMX (octogen) as active explosive when computing
// press/mix purity (which also drives IsMixPureEnough and MachineChemFinisher.CanOutput).
    [HarmonyPatch(typeof(ChemFinisherRecipe), "GetPressPurity")]
    public static class DynamitePressPurityPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static bool Prefix(ChemFinisherRecipe __instance, GameItem container, int lossPercent,
            ref double __result)
        {
            if (__instance == null || __instance.identifier != Dynamite.ITEM_ID || container == null)
            {
                return true;
            }

            try
            {
                int total = WaterHelper.GetTotalVolume(container);
                if (total <= 0)
                {
                    __result = 0.0;
                    return false;
                }

                long active = (long)IaLiquids.Get(container, FlavorChemistry.TNT)
                              + (long)IaLiquids.Get(container, FlavorChemistry.HMX);
                int keep = 100 - Math.Max(0, Math.Min(100, lossPercent));
                __result = (100.0 * active / total) * keep / 100.0;
                return false;
            }
            catch (Exception e)
            {
                IaLog.Error("dynamite HMX press purity patch failed", e);
                return true;
            }
        }
    }

// Grades dynamite bundles on combined TNT + HMX purity, preserves the real HMX/TNT contents for spectrometry,
// and tags bundles with >= 80% HMX share as High Explosive (+50% base value).
    [HarmonyPatch(typeof(ChemicalProductHelper), "GradeProduct")]
    public static class DynamiteGradePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Prefix(GameItem item, out int[] __state)
        {
            __state = null;
            if (item == null || item.identifier != Dynamite.ITEM_ID)
            {
                return;
            }

            try
            {
                int hmx = IaLiquids.Get(item, FlavorChemistry.HMX);
                if (hmx <= 0)
                {
                    return;
                }

                int tnt = IaLiquids.Get(item, FlavorChemistry.TNT);
                __state = new int[] { tnt, hmx };
                IaLiquids.Set(item, FlavorChemistry.TNT, tnt + hmx);
                IaLiquids.Set(item, FlavorChemistry.HMX, 0);
                item.ValidateShapeState();
            }
            catch (Exception e)
            {
                __state = null;
                IaLog.Error("dynamite HMX grade prefix failed", e);
            }
        }

        private static void Postfix(GameItem item, int[] __state)
        {
            if (item == null || __state == null)
            {
                return;
            }

            try
            {
                int tnt = __state[0];
                int hmx = __state[1];
                IaLiquids.Set(item, FlavorChemistry.TNT, tnt);
                IaLiquids.Set(item, FlavorChemistry.HMX, hmx);
                long totalActive = (long)tnt + (long)hmx;
                if (totalActive > 0 && (long)hmx * 100L >= totalActive * Dynamite.HIGH_EXPLOSIVE_MIN_HMX_PERCENT)
                {
                    Dynamite.ApplyHighExplosive(item);
                }
                else
                {
                    item.ValidateShapeState();
                }
            }
            catch (Exception e)
            {
                IaLog.Error("dynamite HMX grade postfix failed", e);
            }
        }
    }
}