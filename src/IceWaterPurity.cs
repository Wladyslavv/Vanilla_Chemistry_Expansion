using System;
using HarmonyLib;

namespace VanillaChemExt
{
// Frozen water is still water for the purity reading: measure ice as part of the water fraction while every
// other liquid remains in the denominator. Containers without ia_ice keep the vanilla result untouched.
    [HarmonyPatch(typeof(WaterHelper), "GetWaterPurity")]
    public static class IceWaterPurityPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem gameItem, ref int __result)
        {
            if (gameItem == null
                || !gameItem.IsTag(WaterHelper.LIQUID_CONTAINER_TAG)
                || !Liquid.LiquidDict.ContainsKey(IaLiquids.ICE))
            {
                return;
            }

            int ice = IaLiquids.Get(gameItem, IaLiquids.ICE);
            if (ice <= 0)
            {
                return;
            }

            int total = WaterHelper.GetTotalVolume(gameItem);
            if (total <= 0)
            {
                return;
            }

            long water = IaLiquids.Get(gameItem, "water");
            __result = (int)Math.Min(10000L, (water + ice) * 10000L / total);
        }
    }
}