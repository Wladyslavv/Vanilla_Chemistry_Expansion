// Artificial meat (docs/ARTIFICIAL_MEAT_DESIGN.md):
//   protein + fat, dry, about 4:1 --Chem Finisher--> a cryovial holding 5 mL of cell suspension
//   cryovials pour together, up to 25 mL a vial
//   a cryovial in the fermenter's strain slot --two nights, 1500 kcal of feed a meat--> one meat per 5 mL, the cells
//   used up
//   a vial is single use: once empty (poured out, or grown out in the fermenter) it is gone
// The meat is vanilla raw meat in value and tags. The fermenter side is in Fermenter.cs.
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace VanillaChemExt
{
    public static class ArtificialMeat
    {
        public const string MEAT_ID = "vce_artificial_meat";

        public const string MEAT_SPRITE = "vce_artificial_meat";

        // Vanilla raw meat (FoodItemDirectory.RawMeat): value, calories and bio-printing work.
        public const long MEAT_VALUE = 159;
        public const int MEAT_KCAL = 1200;
        public const int MEAT_PRINT_WORK = 40;

        public const string VIAL_ID = "vce_meat_cells";
        public const string VIAL_SPRITE_PREFIX = "vce_meat_cells_";
        public const int VIAL_CAPACITY_ML = 25;
        public const int VIAL_BASE_PRICE = 10;
        public const long VIAL_VALUE = 20;

        public const string CELLS_ID = "vce_cell_suspension";
        public const int CELLS_PER_MEAT_UL = 5000;

        // The Chem Finisher recipe: 25 mL in, 5 mL of cells out.
        public const int RECIPE_UL = 25000;
        public const int RECIPE_YIELD_UL = 5000;
        public const double PROTEIN_SHARE_MIN = 0.75;
        public const double PROTEIN_SHARE_MAX = 0.85;
        public const double PROTEIN_FAT_MIN = 0.95;

        // The fermenter: two nights a batch, 1500 kcal a meat (1.25 x the meat's own), drawn half each night.
        public const int BATCH_NIGHTS = 2;
        public const int KCAL_PER_MEAT = 1500;

        // Save flag "vanilla_chem_ext:artificial_meat_test_kit" = "1": the test kit is given once on load.
        public const string TEST_FLAG_KEY = "artificial_meat_test_kit";

        public static void Enable()
        {
            ModHook.OnCreateTooltipLate += OnCreateTooltip;
            ModHook.OnGameLoadedLate += OnGameLoaded;
            try
            {
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Artificial meat: test kit", SpawnKit,
                    false);
            }
            catch (Exception e)
            {
                Log.Error("artificial meat debug function registration failed", e);
            }
        }

        public static void Disable()
        {
            ModHook.OnCreateTooltipLate -= OnCreateTooltip;
            ModHook.OnGameLoadedLate -= OnGameLoaded;
        }

        private static void OnGameLoaded()
        {
            try
            {
                if (ModHelper.GetModData(DreamToxinMod.MOD_ID, TEST_FLAG_KEY, null) == AntibioticTestKit.FLAG_PENDING)
                {
                    ModHelper.SetModData(DreamToxinMod.MOD_ID, TEST_FLAG_KEY, AntibioticTestKit.FLAG_GIVEN);
                    Log.Info("this save asked for the artificial meat test kit");
                    SpawnKit();
                }
            }
            catch (Exception e)
            {
                Log.Error("giving the artificial meat test kit on load failed", e);
            }
        }

        public static void AddItems(ModItemDirectory directory)
        {
            directory.Add(MEAT_ID, CreateMeat);
            directory.Add(VIAL_ID, CreateVial);
        }

        // From Content.EnsureRegistered, once the game language is set.
        public static void Register()
        {
            Liquid cells = IaLiquids.AddLiquid(CELLS_ID, "liquid_cell_suspension", 50, "c27a80", 2);
            if (cells != null)
            {
                // Living cells: the purifier and the evaporator leave them alone; a water filter (22) catches them.
                cells.canBeRemovedByPurifier = false;
                cells.basePurifierRemoveAmount = 0;
                cells.isEvaporative = false;
            }

            if (FinisherRecipes.Find(VIAL_ID) == null)
            {
                ChemFinisherRecipe recipe = new ChemFinisherRecipe();
                recipe.identifier = VIAL_ID;
                recipe.displayName = Text.Get("meat_cells_recipe");
                recipe.requiredVolume = RECIPE_UL;
                recipe.isRequireDry = true;
                recipe.activeIngredientId = "protein";
                ChemFinisherRecipe.chemFinisherRecipes.Add(recipe);
            }

            Log.Info("registered artificial meat");
        }

        public static void RefreshNames()
        {
            Liquid liquid;
            if (Liquid.LiquidDict.TryGetValue(CELLS_ID, out liquid))
            {
                liquid.displayName = Text.Get("liquid_cell_suspension");
            }

            ChemFinisherRecipe recipe = FinisherRecipes.Find(VIAL_ID);
            if (recipe != null)
            {
                recipe.displayName = Text.Get("meat_cells_recipe");
            }
        }

        public static bool IsMeat(GameItem item)
        {
            return item != null && item.identifier == MEAT_ID;
        }

        public static bool IsVial(GameItem item)
        {
            return item != null && item.identifier == VIAL_ID;
        }

        // ---- the meat -------------------------------------------------------------------------------------------------

        public static GameItem CreateMeat()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(MEAT_ID);
            try
            {
                item.name = Text.Get("artificial_meat_name");
                item.shortDescription = Text.Get("artificial_meat_desc");
                item.flavorText = Text.Get("artificial_meat_flavor");
                AudioHelper.InitFoodAudio(item);
                item.unitValue = MEAT_VALUE;
                item.EnableTag("BIO_PRINTABLE_TAG", false);
                item.ModifyTag("BIO_PRINTING_REQUIRED_WORK_INT",
                    delegate(TagState state) { state.Enable().SetInt(MEAT_PRINT_WORK); }, false);
                item.SetGameItemType("FOOD");
                item.SetGameItemType("LUXURY_ITEM");
                FoodItemHelper.InitFoodItem(item, MEAT_KCAL, false, true);
                BeerSprites.Apply(item, MEAT_SPRITE);
                ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + MEAT_ID + " failed", e);
            }

            return item;
        }

        // ---- the cryovial ---------------------------------------------------------------------------------------------

        public static GameItem CreateVial()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(VIAL_ID);
            try
            {
                item.name = Text.Get("meat_cells_name");
                item.shortDescription = Text.Get("meat_cells_desc");
                item.flavorText = "";
                item.SetGameItemType("CHEMICAL_SUPPLIES");
                item.SetGameItemType("TOOL");
                WaterHelper.InitLiquidContainerItem(item, VIAL_CAPACITY_ML, VIAL_BASE_PRICE, false, true);
                item.unitValue = VIAL_VALUE;
                AudioHelper.InitGlass(item);
                ApplySprite(item);
                item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)ApplySprite);
                // Poured out, or anything else that empties it: the vial goes on the next tick.
                item.onOneSecondItemFunc = delegate(GameItem vial, GameInventory inventory, SlotMarker marker)
                {
                    RemoveIfEmpty(vial);
                };
                ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + VIAL_ID + " failed", e);
            }

            return item;
        }

        // An empty vial disappears. Only one sitting in an inventory, and not while the left button is down: a vial the
        // player has just picked up waits until it is put down again.
        public static bool RemoveIfEmpty(GameItem vial)
        {
            if (!IsVial(vial) || !WaterHelper.IsEmpty(vial) || UnityEngine.Input.GetMouseButton(0))
            {
                return false;
            }

            GameInventory parent = vial.parentInventory;
            if (parent == null)
            {
                return false;
            }

            parent.Expel(vial);
            vial.Destroy();
            return true;
        }

        public static int Cells(GameItem item)
        {
            return IaLiquids.Get(item, CELLS_ID);
        }

        // Meat the vial's cells are enough for.
        public static int MeatsIn(GameItem vial)
        {
            return IsVial(vial) ? Cells(vial) / CELLS_PER_MEAT_UL : 0;
        }

        public static int KcalPerNight(int meats)
        {
            return meats * KCAL_PER_MEAT / BATCH_NIGHTS;
        }

        // A container with cell suspension in it and nothing else.
        public static bool HoldsOnlyCells(GameItem item)
        {
            if (item == null || !item.IsTag("LIQUID_CONTAINER_TAG"))
            {
                return false;
            }

            int cells = 0;
            foreach (Liquid liquid in Liquid.Liquids)
            {
                int amount = item.GetTagReadonly(liquid.currentPart).GetInt();
                if (amount <= 0)
                {
                    continue;
                }

                if (liquid.identifier != CELLS_ID)
                {
                    return false;
                }

                cells = amount;
            }

            return cells > 0;
        }

        // Empty, a fifth (what the Chem Finisher gives), half, full.
        public static void ApplySprite(GameItem vial)
        {
            if (!IsVial(vial))
            {
                return;
            }

            int total = WaterHelper.GetTotalVolume(vial);
            int capacity = VIAL_CAPACITY_ML * 1000;
            string level = total <= 0 ? "empty" :
                total * 10 < capacity * 3 ? "low" :
                total * 10 < capacity * 7 ? "half" : "full";
            BeerSprites.Apply(vial, VIAL_SPRITE_PREFIX + level);
        }

        // Only cell suspension goes into a vial; a vial never goes under a tap.
        public static bool PourAllowed(GameItem source, GameItem target)
        {
            if (IsVial(target))
            {
                return HoldsOnlyCells(source);
            }

            if (IsVial(source) && target != null && WaterHelper.IsFaucet(target))
            {
                return false;
            }

            return true;
        }

        // ---- the Chem Finisher ----------------------------------------------------------------------------------------

        public static bool IsSelected(GameItem finisher)
        {
            return finisher != null && finisher.IsTag(MachineChemFinisher.SELECTED_CHEM_ID_TAG)
                                    && finisher.GetTagReadonly(MachineChemFinisher.SELECTED_CHEM_ID_TAG).GetString() ==
                                    VIAL_ID;
        }

        // Protein about four parts to one of fat, and the two of them nearly all of the container.
        public static bool RatioOk(GameItem container)
        {
            if (container == null)
            {
                return false;
            }

            long total = WaterHelper.GetTotalVolume(container);
            long protein = IaLiquids.Get(container, "protein");
            long fat = IaLiquids.Get(container, "fat");
            long both = protein + fat;
            if (total <= 0 || both <= 0 || both < total * PROTEIN_FAT_MIN)
            {
                return false;
            }

            double share = (double)protein / both;
            return share >= PROTEIN_SHARE_MIN && share <= PROTEIN_SHARE_MAX;
        }

        // The Chem Finisher has poured the 25 mL into the new vial's liquid tags; it comes out holding 5 mL of cells.
        public static void FillFromFinisher(GameItem vial)
        {
            foreach (Liquid liquid in Liquid.Liquids)
            {
                if (vial.GetTagReadonly(liquid.currentPart).GetInt() != 0)
                {
                    IaLiquids.Set(vial, liquid.identifier, 0);
                }
            }

            IaLiquids.Set(vial, CELLS_ID, RECIPE_YIELD_UL);
            vial.ValidateShapeState();
            SpriteHelper.UpdateWaterContainerSprite(vial);
            Log.Info("pressed a cryovial: " + RECIPE_YIELD_UL + " uL of cell suspension");
        }

        // The status line under the Chem Finisher's target, when the reagent is there but its make-up is not.
        private static readonly ConditionalWeakTable<GameItem, MachineryText> statusLabels =
            new ConditionalWeakTable<GameItem, MachineryText>();

        internal static MachineryText LastStatusLabel;

        internal static void BindFinisher(GameItem finisher)
        {
            if (LastStatusLabel != null)
            {
                statusLabels.Remove(finisher);
                statusLabels.Add(finisher, LastStatusLabel);
                LastStatusLabel = null;
            }

            Action<GameItem, GameInventory, SlotMarker> tick = finisher.onOneSecondItemFunc;
            finisher.onOneSecondItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker marker)
            {
                if (tick != null)
                {
                    tick(item, inventory, marker);
                }

                try
                {
                    ShowRatioStatus(item);
                }
                catch (Exception e)
                {
                    Log.Error("chem finisher ratio status failed", e);
                }
            };
        }

        private static void ShowRatioStatus(GameItem finisher)
        {
            MachineryText label;
            if (!IsSelected(finisher) || !statusLabels.TryGetValue(finisher, out label))
            {
                return;
            }

            GameItem container = FinisherContainer(finisher);
            if (container == null || !container.IsTag("LIQUID_CONTAINER_TAG") || WaterHelper.IsWet(container)
                || WaterHelper.GetTotalVolume(container) < RECIPE_UL || RatioOk(container))
            {
                return;
            }

            label.SetText(LocHelper.GetLocalizedMechanic("mech_turbo_booster_status",
                Text.Get("meat_cells_status_ratio")));
        }

        private static GameItem FinisherContainer(GameItem finisher)
        {
            for (int i = 0; i < 6; i++)
            {
                GameSlotInventory slot = MachineHelper.GetBodyStorage(finisher, i) as GameSlotInventory;
                if (slot != null)
                {
                    return slot.childItem;
                }
            }

            return null;
        }

        // ---- tooltip and debug ----------------------------------------------------------------------------------------

        public static void OnCreateTooltip(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || !IsVial(item))
                {
                    return;
                }

                int meats = MeatsIn(item);
                builder.AddLine(meats > 0 ? Text.Get("meat_cells_tooltip", meats) : Text.Get("meat_cells_tooltip_none"),
                    true, meats > 0 ? RenderHandler.ColorPalette.LightCyan : RenderHandler.ColorPalette.LightYellow);
            }
            catch (Exception e)
            {
                Log.Error("cryovial tooltip failed", e);
            }
        }

        public static GameItem Vial(int cellsUl, bool owned)
        {
            GameItem vial = DirectoryMaster.Item(VIAL_ID, owned);
            if (cellsUl > 0)
            {
                IaLiquids.Set(vial, CELLS_ID, Math.Min(cellsUl, VIAL_CAPACITY_ML * 1000));
                vial.ValidateShapeState();
            }

            ApplySprite(vial);
            return vial;
        }

        // A fermenter fed and charged with an empty strain slot, cryovials at every fill level, 25 mL of protein and fat
        // in the right ratio and 25 mL in the wrong one (both dry), a Chem Finisher, and a piece of the meat.
        public static void SpawnKit()
        {
            try
            {
                GameItem fermenter = DirectoryMaster.Item(Fermenter.ITEM_ID, true);
                Fermenter.StockForTesting(fermenter, 30000, false);
                ModHelper.MoveItemToInventory(fermenter);
                ModHelper.MoveItemToInventory(Vial(25000, true));
                ModHelper.MoveItemToInventory(Vial(10000, true));
                ModHelper.MoveItemToInventory(Vial(5000, true));
                ModHelper.MoveItemToInventory(Reagent(20500, 4500, true));
                ModHelper.MoveItemToInventory(Reagent(15000, 10000, true));
                ModHelper.MoveItemToInventory(DirectoryMaster.Item("chem_finisher", true));
                ModHelper.MoveItemToInventory(DirectoryMaster.Item(MEAT_ID, true));
            }
            catch (Exception e)
            {
                Log.Error("artificial meat debug kit failed", e);
            }
        }

        private static GameItem Reagent(int proteinUl, int fatUl, bool owned)
        {
            GameItem bottle = DirectoryMaster.Item("bottled_water", owned);
            WaterHelper.EmptyContainer(bottle);
            WaterHelper.AddLiquid(bottle, "protein", proteinUl);
            WaterHelper.AddLiquid(bottle, "fat", fatUl);
            return bottle;
        }
    }

// The cryovial's picture follows its fill level wherever vanilla refreshes a container's picture (pouring, emptying,
// adding liquid).
    [HarmonyPatch(typeof(SpriteHelper), "UpdateWaterContainerSprite")]
    public static class MeatVialSpritePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem gameItem)
        {
            try
            {
                if (ArtificialMeat.IsVial(gameItem))
                {
                    ArtificialMeat.ApplySprite(gameItem);
                }
            }
            catch (Exception e)
            {
                Log.Error("cryovial sprite failed", e);
            }
        }
    }

// Pouring (and any other targeting) into a cryovial: only from a container of nothing but cell suspension.
    [HarmonyPatch(typeof(GameItem), "MayTarget")]
    public static class MeatVialMayTargetPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result && !ArtificialMeat.PourAllowed(__instance, targetItem))
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(GameItem), "CanTarget")]
    public static class MeatVialCanTargetPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result && !ArtificialMeat.PourAllowed(__instance, targetItem))
            {
                __result = false;
            }
        }
    }

// The recipe needs protein and fat in ratio, on top of vanilla's volume and dryness. A postfix, so it holds even when
// another mod's prefix replaces the reagent check (ChemFinisherCanisterOutputPatch explains those).
    [HarmonyPatch(typeof(MachineChemFinisher), "CanOutput")]
    public static class MeatCellsRatioPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem machine, GameSlotInventory containerSlot, ref bool __result)
        {
            try
            {
                if (__result && ArtificialMeat.IsSelected(machine)
                             && !ArtificialMeat.RatioOk(containerSlot != null ? containerSlot.childItem : null))
                {
                    __result = false;
                }
            }
            catch (Exception e)
            {
                Log.Error("cryovial ratio check failed", e);
            }
        }
    }

// The cells are made whole: no finisher contaminant goes into the vial.
    [HarmonyPatch(typeof(MachineChemFinisher), "IntroduceImpurity")]
    public static class MeatCellsNoImpurityPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static bool Prefix(GameItem chem)
        {
            return !ArtificialMeat.IsVial(chem);
        }
    }

// Right after pressing (GradeProduct leaves containers alone): 25 mL of protein and fat become 5 mL of cells.
    [HarmonyPatch(typeof(ChemicalProductHelper), "GradeProduct")]
    public static class MeatCellsFillPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem item)
        {
            try
            {
                if (ArtificialMeat.IsVial(item))
                {
                    ArtificialMeat.FillFromFinisher(item);
                }
            }
            catch (Exception e)
            {
                Log.Error("filling a cryovial failed", e);
            }
        }
    }

// The Chem Finisher's status label, for the "wrong ratio" line: CreateMachineInventoryWindow hands it out, and the
// ChemFinisher that called it binds it to the machine. Deferred (DeferredPatches), so a mismatch in the window's
// tuple only loses the status line.
    [HarmonyPatch(typeof(MachineChemFinisher), "CreateMachineInventoryWindow")]
    public static class MeatCellsStatusLabelPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(ValueTuple<PixelWindow, GameGridInventory, GameSlotInventory, GameGridInventory,
            MachineryButton, MachineryButton, MachineryText, ValueTuple<MachineryText, MachineryStack>> __result)
        {
            ArtificialMeat.LastStatusLabel = __result.Rest.Item1;
        }
    }

    [HarmonyPatch(typeof(MachineChemFinisher), "ChemFinisher")]
    public static class MeatCellsFinisherBindPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem __result)
        {
            try
            {
                ArtificialMeat.BindFinisher(__result);
            }
            catch (Exception e)
            {
                Log.Error("binding the chem finisher's ratio status failed", e);
            }
        }
    }
}