using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

internal static class CropNutrientGenes
{
    private const string Coffee = "coffee_bean";
    private const string Mushroom = "dream_cap_seed";
    private const string Protein = "protein";
    private const string Fat = "fat";
    private const int ProteinAtRankOne = 1600;
    private const int FatAtRankOne = 3200;
    private const float StandardCoffeeGrams = 80f;
    private const float CoffeeDefaultPotency = 1.25f;
    private const float StandardMushroomGrams = 32.5f;
    private const float MushroomDefaultPotency = 0.75f;
    private static readonly ConditionalWeakTable<GameItem, ProduceSize> Sizes =
        new ConditionalWeakTable<GameItem, ProduceSize>();

    private sealed class ProduceSize
    {
        public float Scale;
    }

    private sealed class Gene
    {
        public readonly string Liquid;
        public readonly string TraitId;
        public readonly string MigrationTag;
        public readonly int MicrolitersAtRankOne;
        public readonly int CoffeeRank;
        public readonly int MushroomRank;
        public PlantTrait Trait;

        public Gene(string liquid, int microlitersAtRankOne, int coffeeRank, int mushroomRank)
        {
            Liquid = liquid;
            TraitId = PlantTraitList.ProductionId(liquid);
            MigrationTag = "VCE_CROP_" + liquid.ToUpperInvariant() + "_GENE_MIGRATED_BOOL";
            MicrolitersAtRankOne = microlitersAtRankOne;
            CoffeeRank = coffeeRank;
            MushroomRank = mushroomRank;
        }

        public bool Registered
        {
            get { return Trait != null && ReferenceEquals(PlantTraitRegistry.Get(TraitId), Trait); }
        }

        public int SourceRank(string plantId)
        {
            if (plantId == Coffee)
            {
                return CoffeeRank;
            }
            return plantId == Mushroom ? MushroomRank : 0;
        }

        public void Register()
        {
            if (PlantTraitRegistry.Get(TraitId) != null)
            {
                SgLog.Info("leaving existing " + TraitId + " trait and vanilla composition to its owner");
                return;
            }
            Trait = new PlantTrait(TraitId, Liquid + " Production", 2, "")
                .Named(() => PlantGeneticsText.ProductionName(LiquidName()),
                    () => PlantGeneticsText.ProductionDescription(LiquidName()))
                .Infuses(Liquid)
                .Unlimited()
                .AppliesToSeedProduce()
                .OnHarvestItem(ctx => Infuse(ctx.item, ctx.rank))
                .Describe(rank => PlantGeneticsText.EffectProduction(
                    (ProducedMicroliters(rank, 1f) / 1000f).ToString("0.###"), LiquidName()));
            PlantTraitRegistry.Add(Trait);
            SetInnate(Coffee, CoffeeRank);
            SetInnate(Mushroom, MushroomRank);
        }

        public void Unregister()
        {
            if (Registered)
            {
                ClearInnate(Coffee, CoffeeRank);
                ClearInnate(Mushroom, MushroomRank);
                PlantTraitRegistry.Remove(TraitId);
            }
            Trait = null;
        }

        private void SetInnate(string plantId, int rank)
        {
            PlantDefinition plant = PlantRegistry.Get(plantId);
            if (rank > 0 && plant != null)
            {
                plant.Innate(TraitId, rank);
            }
        }

        private void ClearInnate(string plantId, int rank)
        {
            PlantDefinition plant = PlantRegistry.Get(plantId);
            if (rank > 0 && plant != null && plant.GetInnateRank(TraitId) == rank)
            {
                plant.innateTraits.Remove(TraitId);
            }
        }

        private string LiquidName()
        {
            Liquid liquid = global::Liquid.GetLiquidFromId(Liquid);
            return liquid != null ? liquid.displayName : Liquid;
        }

        public int ProducedMicroliters(int rank, float sizeScale)
        {
            return Mathf.RoundToInt(MicrolitersAtRankOne * PlantGeneticsHelper.RankScale(rank) * sizeScale);
        }

        private void Infuse(GameItem item, int rank)
        {
            if (item == null || rank <= 0)
            {
                return;
            }
            if (!item.IsTag("CHEM_ITEM_TAG"))
            {
                ChemicalHelper.InitChemItem(item, true, false);
            }
            ProduceSize size;
            float sizeScale = Sizes.TryGetValue(item, out size)
                ? size.Scale : StarchGenes.GramsOf(item) / StarchGenes.DEFAULT_GRAMS;
            ChemicalHelper.AddChemContentUL(item, Liquid, ProducedMicroliters(rank, sizeScale));
        }
    }

    private static readonly Gene ProteinGene = new Gene(Protein, ProteinAtRankOne, 1, 1);
    private static readonly Gene FatGene = new Gene(Fat, FatAtRankOne, 1, 0);
    private static readonly Gene[] Genes = { ProteinGene, FatGene };

    public static void Register()
    {
        foreach (Gene gene in Genes)
        {
            gene.Register();
        }
        StarchGenes.MovePotencyAfterProduction();
    }

    public static void Unregister()
    {
        foreach (Gene gene in Genes)
        {
            gene.Unregister();
        }
    }

    private static void RecordSize(GameItem item, float scale)
    {
        Sizes.GetValue(item, ignored => new ProduceSize()).Scale = scale;
    }

    private static void SetFixedPortion(GameItem item, Gene gene, int nativeMicroliters, int innateRank,
        float sizeScale, float defaultPotency)
    {
        // The fixed portion and innate production together reproduce the vanilla amount
        // after the game's Potent or Weak hook runs. Edited seeds still use that hook.
        int beforePotency = Mathf.RoundToInt(nativeMicroliters / defaultPotency);
        int fixedPortion = Math.Max(0, beforePotency - gene.ProducedMicroliters(innateRank, sizeScale));
        string part = Liquid.GetCurrentPartFromId(gene.Liquid);
        int current = item.GetTagReadonly(part).GetInt();
        ChemicalHelper.SetChemContentUL(item, gene.Liquid, Math.Max(0, current + fixedPortion - nativeMicroliters));
    }

    private static int NativeCoffeeMicroliters(float weightGrams)
    {
        return (int)((5f * (weightGrams / 50f)) * 1000d);
    }

    private static void SetMushroomSource(GameItem item, float weightGrams, bool isComestible)
    {
        float sizeScale = weightGrams / StandardMushroomGrams;
        RecordSize(item, sizeScale);
        // A ready-made meal cap does not go through the game's genetics hooks.
        if (!ProteinGene.Registered || (isComestible && !PlantHarvest.isHarvesting))
        {
            return;
        }
        int nativeProtein = (int)((2f * sizeScale) * 1000d);
        SetFixedPortion(item, ProteinGene, nativeProtein, ProteinGene.MushroomRank, sizeScale, MushroomDefaultPotency);
    }

    public static void MigrateSavedSeeds()
    {
        if (EmporiumEntry.Instance == null)
        {
            return;
        }
        foreach (GameItem seed in EmporiumEntry.Instance.GetAllItems())
        {
            if (seed == null || !seed.IsTag("SEED_ITEM_TAG"))
            {
                continue;
            }
            string plantId = HydroponicHelper.GetPlantId(seed);
            foreach (Gene gene in Genes)
            {
                int rank = gene.SourceRank(plantId);
                if (!gene.Registered || rank == 0 || seed.IsTag(gene.MigrationTag))
                {
                    continue;
                }
                if (PlantGeneticsHelper.GetTraitRank(seed, gene.TraitId) <= 0)
                {
                    PlantGeneticsHelper.SetTraitRank(seed, gene.TraitId, rank);
                }
                seed.EnableTag(gene.MigrationTag, true);
            }
        }
    }

    [HarmonyPatch(typeof(ChemicalCompositionHelper), "SetCoffeeBeanComposition")]
    private static class CoffeeComposition
    {
        private static void Postfix(GameItem item, float weightGrams)
        {
            float sizeScale = weightGrams / StandardCoffeeGrams;
            RecordSize(item, sizeScale);
            int nativeMicroliters = NativeCoffeeMicroliters(weightGrams);
            foreach (Gene gene in Genes)
            {
                if (gene.Registered)
                {
                    SetFixedPortion(item, gene, nativeMicroliters, gene.CoffeeRank, sizeScale, CoffeeDefaultPotency);
                }
            }
        }
    }

    [HarmonyPatch(typeof(ChemicalCompositionHelper), "SetDreamCapComposition")]
    private static class DreamCapComposition
    {
        private static void Postfix(GameItem item, float weightGrams, bool isComestible)
        {
            SetMushroomSource(item, weightGrams, isComestible);
        }
    }

    [HarmonyPatch(typeof(ChemicalCompositionHelper), "SetNightmareCapComposition")]
    private static class NightmareCapComposition
    {
        private static void Postfix(GameItem item, float weightGrams)
        {
            SetMushroomSource(item, weightGrams, false);
        }
    }

    [HarmonyPatch(typeof(PlantGeneticsHelper), "InitInnateTraits")]
    private static class MarkNewSeeds
    {
        private static void Postfix(GameItem seed, PlantDefinition plant)
        {
            if (seed == null || plant == null)
            {
                return;
            }
            foreach (Gene gene in Genes)
            {
                if (gene.Registered && gene.SourceRank(plant.id) > 0)
                {
                    seed.EnableTag(gene.MigrationTag, true);
                }
            }
        }
    }
}
