// The fermenter (docs/ANTIBIOTICS_DESIGN.md section 3): a battery-powered machine built like this mod's
// electrolyzer, with a vanilla livestock feed dispenser bolted into its input slot as the carbon source.
//   battery | modules | feed dispenser (fixed) | strain | harvest (9x6) | note
// Every night it draws 12 power and the strain's own kcal from the dispenser. A batch runs two nights at the
// standard growth speed and then turns the one strain inside into four, each of which rolls a natural mutation,
// so a line re-seeded from its own harvest drifts downhill. Sold by Dr. Jackson and the retired chemist for 400.
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace VanillaChemExt
{
    public static class Fermenter
    {
        public const string ITEM_ID = "vce_fermenter";
        public const string SPRITE = "vce_fermenter";

        public const string SPRITE_RUNNING = "vce_fermenter_b";

        // Growing artificial meat from a cryovial (ArtificialMeat.cs): the window shows meat instead of the culture.
        public const string SPRITE_MEAT = "vce_fermenter_meat";

        public const long VALUE = 400;
        public const int POWER_PER_NIGHT = 12;

        // Standard traits: two nights a batch, four strains out of the one that went in.
        public const int BASE_NIGHTS = 2;
        public const int BASE_HARVEST = 4;

        public const string FEED_DISPENSER_ID = "livestock_feed_dispenser";
        public const string STORED_KCAL_TAG = "STORED_KCAL_TAG";

        // Nights this batch has run.
        public const string NIGHTS_TAG = "VCE_FERMENTER_NIGHTS_TAG";

        // The strain (GameItem.uniqueId) those nights belong to. Loading a save puts the strain back into its slot,
        // which fires the slot's add callback; comparing the id keeps that from restarting a multi-night batch.
        public const string BATCH_STRAIN_TAG = "VCE_FERMENTER_BATCH_STRAIN_TAG";

        // How many pieces of meat a meat batch was started for: changing the cryovial's contents mid-batch restarts it,
        // so topping a vial up before the last night cannot skip the feed for the meat added.
        public const string BATCH_MEATS_TAG = "VCE_FERMENTER_BATCH_MEATS_TAG";

        // Set once the fixed dispenser and the manual are in, so they are never added twice.
        public const string STOCKED_TAG = "VCE_FERMENTER_STOCKED_TAG";
        public const string TURBO_ELIGIBLE_TAG = "TURBO_BOOST_ELIGIBLE_TAG";


        public const int OUTPUT_WIDTH = 9;
        public const int OUTPUT_HEIGHT = 6;

        private class Slots
        {
            public GameSlotInventory Battery;
            public GameGridInventory Modules;
            public GameSlotInventory Feed;
            public GameSlotInventory StrainInput;
            public GameGridInventory Output;
            public GameSlotInventory Note;
        }

        private static readonly ConditionalWeakTable<GameItem, Slots> slots =
            new ConditionalWeakTable<GameItem, Slots>();

        public static void Enable()
        {
            ModHook.OnGameLoadedLate += FixLoadedItems;
            ModHook.OnCreateTooltipLate += OnCreateTooltip;
            try
            {
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Antibiotics: fermenter kit", SpawnKit,
                    false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Antibiotics: run one fermenter night",
                    RunNight, false);
            }
            catch (Exception e)
            {
                Log.Error("fermenter debug function registration failed", e);
            }
        }

        public static void Disable()
        {
            ModHook.OnGameLoadedLate -= FixLoadedItems;
            ModHook.OnCreateTooltipLate -= OnCreateTooltip;
        }

        public static void AddItems(ModItemDirectory directory)
        {
            directory.Add(ITEM_ID, Create);
        }

        public static bool IsFermenter(GameItem item)
        {
            return item != null && item.identifier == ITEM_ID;
        }

        // ---- the machine ----------------------------------------------------------------------------------------------

        public static GameItem Create()
        {
            Slots s = new Slots();
            s.Battery = new GameSlotInventory();
            s.Modules = new GameGridInventory(Electrolyzer.MODULE_BAY_SHAPE, Electrolyzer.MODULE_BAY_WIDTH);
            s.Feed = new GameSlotInventory();
            s.StrainInput = new GameSlotInventory();
            s.Output = new GameGridInventory(OUTPUT_WIDTH, OUTPUT_HEIGHT);
            s.Note = new GameSlotInventory();
            GameSlotInventory note = s.Note;

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(s.Battery),
                MachineHelper.Panel(Text.Get("fermenter_label_module"), s.Modules, "module", true),
                MachineHelper.Panel(Text.Get("fermenter_label_feed"), s.Feed, "feed", true),
                MachineHelper.Panel(Text.Get("fermenter_label_strain"), s.StrainInput, "strain", true),
                MachineHelper.Panel(Text.Get("fermenter_label_output"), s.Output, "output", true),
                MachineHelper.NotePanel(note));

            GameItem machine = ItemDirectory.CreateEmptyItem(ITEM_ID).SetContentWindow(window);
            slots.Remove(machine);
            slots.Add(machine, s);
            try
            {
                ApplyText(machine);
                // A save keeps the text the item had when it was saved; take the current wording on load.
                machine.onLoaded = (Action<GameItem>)Delegate.Combine(machine.onLoaded, (Action<GameItem>)ApplyText);
                machine.unitValue = VALUE;
                machine.SetGameItemType("MACHINE");
                machine.EnableTag("CONTAINER_TAG", false);
                AudioHelper.InitMetalMachine(machine);
                ApplySprite(machine);

                // The feed dispenser is bolted in: nothing else goes in, and it never comes out.
                s.Feed.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => IsFeedDispenser(item);
                s.Feed.mayInventoryRemoveItemFunc = (GameItem _, GameInventory __) => false;
                s.Feed.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 3;

                s.StrainInput.mayInventoryAddItemFunc = (GameItem item, GameInventory _) =>
                    (Strain.IsStrain(item) || ArtificialMeat.IsVial(item)) && GeneralHelper.IsItemOwned(item);
                s.StrainInput.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 2;
                // The harvest comes out of the machine; nothing is put back in by hand.
                s.Output.mayInventoryAddItemFunc = (GameItem _, GameInventory __) => false;

                // A different strain starts a new batch; the same strain coming back (a save being loaded) keeps it.
                s.StrainInput.onSlotAddItemEndFunc = delegate(GameItem added, GameInventory __, SlotMarker ___)
                {
                    BindBatch(machine, added);
                    ApplySprite(machine);
                };
                s.StrainInput.onSlotRemoveItemEndFunc = delegate(GameItem _, GameInventory __, SlotMarker ___)
                {
                    ApplySprite(machine);
                };

                MachineHelper.SetupBatterySlot(s.Battery, machine);
                MachineHelper.SetupModuleBay(s.Modules, machine, null, new string[] { "MODULE_TYPE_UNIVERSAL" });
                MachineHelper.SetupManualSlot(note);

                machine.onOneSecondItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker marker)
                {
                    try
                    {
                        if (!item.IsTag(STOCKED_TAG))
                        {
                            AddFixtures(item, GeneralHelper.IsItemOwned(item));
                        }
                    }
                    catch (Exception e)
                    {
                        Log.Error("stocking the fermenter failed", e);
                    }
                };

                MachineryHelper.InitMachinery(machine, POWER_PER_NIGHT, false);
                machine.EnableTag(TURBO_ELIGIBLE_TAG, false);
                machine.EnableTag(MachineHelper.STANDARD_MACHINE_TAG, false);
                machine.onCycleEndSlotItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker marker)
                {
                    try
                    {
                        RunCycle(item);
                    }
                    catch (Exception e)
                    {
                        Log.Error("fermenter cycle failed", e);
                    }
                };
                ModHelper.SetSource(machine, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + ITEM_ID + " failed", e);
            }

            return machine;
        }

        private static Slots SlotsOf(GameItem machine)
        {
            Slots s;
            return machine != null && slots.TryGetValue(machine, out s) ? s : null;
        }

        public static bool IsFeedDispenser(GameItem item)
        {
            return item != null && item.identifier == FEED_DISPENSER_ID;
        }

        public static void ApplySprite(GameItem machine)
        {
            Slots s = SlotsOf(machine);
            GameItem input = s != null ? s.StrainInput.childItem : null;
            string sprite = input == null ? SPRITE
                : ArtificialMeat.IsVial(input) ? (ArtificialMeat.MeatsIn(input) > 0 ? SPRITE_MEAT : SPRITE)
                : SPRITE_RUNNING;
            BeerSprites.Apply(machine, sprite);
        }

        public static void FixLoadedItems()
        {
            try
            {
                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    if (IsFermenter(item))
                    {
                        item.EnableTag(TURBO_ELIGIBLE_TAG, false);
                        item.EnableTag(MachineHelper.STANDARD_MACHINE_TAG, false);
                        // Fermenters saved before this sync existed hold vanilla's efficiency-only figure.
                        SyncPowerTag(item);
                        ApplySprite(item);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("fixing loaded fermenters failed", e);
            }
        }

        // ---- power and feed -------------------------------------------------------------------------------------------

        // Efficiency, performance and quality all do the same thing here: they take percent off the power draw,
        // down to nothing at all, never below it.
        public static int PowerUsage(GameItem machine)
        {
            int sum = machine.GetTagReadonly("TOTAL_PERCENTAGE_POWER_BONUS_INT").GetInt()
                      + MachineryHelper.GetCurrentPerformanceBonus(machine)
                      + MachineryHelper.GetCurrentQualityBonus(machine);
            double usage = POWER_PER_NIGHT * (1.0 - sum / 100.0);
            return Math.Max(0, (int)Math.Round(usage, MidpointRounding.AwayFromZero));
        }

        // Vanilla keeps its own figure in machinery_drawn_power, recomputed whenever a module goes in or out
        // (ModuleHelper.ApplyBasicModuleEffect: base x (1 - efficiency), at least 1). The machine tooltip shows that
        // tag as "energy required" and warns "insufficient power" from it, so it is overwritten with ours; otherwise a
        // fermenter full of performance modules draws nothing at night but claims to need 54 and to be short of power.
        public const string DRAWN_POWER_TAG = "machinery_drawn_power";

        public static void SyncPowerTag(GameItem machine)
        {
            if (!IsFermenter(machine))
            {
                return;
            }

            int usage = PowerUsage(machine);
            if (machine.GetTagReadonly(DRAWN_POWER_TAG).GetInt() == usage)
            {
                return;
            }

            machine.ModifyTag(DRAWN_POWER_TAG, delegate(TagState state) { state.Enable().SetInt(usage); }, true);
            machine.ValidateShapeState();
        }

        public static int StoredKcal(GameItem machine)
        {
            Slots s = SlotsOf(machine);
            GameItem dispenser = s != null ? s.Feed.childItem : null;
            return dispenser != null && dispenser.IsTag(STORED_KCAL_TAG)
                ? Math.Max(0, dispenser.GetTagReadonly(STORED_KCAL_TAG).GetInt())
                : 0;
        }

        private static bool DrawKcal(GameItem machine, int kcal)
        {
            Slots s = SlotsOf(machine);
            GameItem dispenser = s != null ? s.Feed.childItem : null;
            if (dispenser == null)
            {
                return false;
            }

            if (kcal <= 0)
            {
                return true;
            }

            int stored = StoredKcal(machine);
            if (stored < kcal)
            {
                return false;
            }

            int left = stored - kcal;
            dispenser.ModifyTag(STORED_KCAL_TAG, delegate(TagState state) { state.Enable().SetInt(left); }, true);
            dispenser.ValidateShapeState();
            return true;
        }

        // ---- the batch ------------------------------------------------------------------------------------------------

        public static int Nights(GameItem machine)
        {
            return machine != null && machine.IsTag(NIGHTS_TAG)
                ? Math.Max(0, machine.GetTagReadonly(NIGHTS_TAG).GetInt())
                : 0;
        }

        private static void SetNights(GameItem machine, int nights)
        {
            if (machine == null)
            {
                return;
            }

            int value = Math.Max(0, nights);
            machine.ModifyTag(NIGHTS_TAG, delegate(TagState state) { state.Enable().SetInt(value); }, true);
            machine.ValidateShapeState();
        }

        private static void ApplyText(GameItem machine)
        {
            if (machine == null)
            {
                return;
            }

            machine.name = Text.Get("fermenter_name");
            machine.shortDescription = Text.Get("fermenter_desc");
            machine.flavorText = Text.Get("fermenter_flavor");
        }

        public static void ResetBatch(GameItem machine)
        {
            SetNights(machine, 0);
        }

        // Ties the night count to this strain; restarts it only when the strain is a different one. GetUniqueID hands
        // out an id to a strain that has none yet; loading restores the saved ids before children go back into slots.
        private static void BindBatch(GameItem machine, GameItem strain)
        {
            if (machine == null || strain == null || PlayerStore.Instance == null)
            {
                return;
            }

            int id = strain.GetUniqueID();
            int bound = machine.IsTag(BATCH_STRAIN_TAG) ? machine.GetTagReadonly(BATCH_STRAIN_TAG).GetInt() : 0;
            if (bound == id)
            {
                return;
            }

            // Batches started before this tag existed have no owner yet: keep their nights.
            if (bound != 0)
            {
                SetNights(machine, 0);
            }

            machine.ModifyTag(BATCH_STRAIN_TAG, delegate(TagState state) { state.Enable().SetInt(id); }, true);
        }

        // Nights this batch needs, from the strain in the machine.
        public static int NightsNeeded(GameItem machine)
        {
            Slots s = SlotsOf(machine);
            GameItem strain = s != null ? s.StrainInput.childItem : null;
            if (ArtificialMeat.IsVial(strain))
            {
                return ArtificialMeat.BATCH_NIGHTS;
            }

            return strain != null ? StrainTraits.BatchNights(strain, BASE_NIGHTS) : BASE_NIGHTS;
        }

        public static void RunCycle(GameItem machine)
        {
            Slots s = SlotsOf(machine);
            if (s == null || s.Battery.childItem == null)
            {
                return;
            }

            GameItem strain = s.StrainInput.childItem;
            if (strain == null)
            {
                return;
            }

            if (ArtificialMeat.IsVial(strain))
            {
                RunMeatCycle(machine, s, strain);
                return;
            }

            // Same as the blender: a strain put in before its first tick still gets a genome before it breeds.
            Strain.EnsureIdentity(strain);
            BindBatch(machine, strain);
            SyncPowerTag(machine);
            int kcal = StrainTraits.KcalPerNight(strain);
            if (StoredKcal(machine) < kcal)
            {
                return;
            }

            if (!PowerHelper.DrawPowerSource(s.Battery.childItem, PowerUsage(machine)))
            {
                return;
            }

            if (!DrawKcal(machine, kcal))
            {
                return;
            }

            int nights = Nights(machine) + 1;
            int needed = StrainTraits.BatchNights(strain, BASE_NIGHTS);
            Log.Info("fermenter night " + nights + " of " + needed + ": power " + PowerUsage(machine)
                     + ", kcal " + kcal + " (" + StoredKcal(machine) + " left), strain speed "
                     + StrainTraits.Format(StrainTraits.Speed(strain)) + ", yield "
                     + StrainTraits.Format(StrainTraits.Yield(strain)));
            if (nights < needed)
            {
                SetNights(machine, nights);
                MachineHelper.OnMachineActioned(machine, s.Modules);
                return;
            }

            Harvest(machine, s, strain);
            MachineHelper.OnMachineActioned(machine, s.Modules);
        }

        // The batch is done: the strain inside is used up and its offspring come out, each with a natural mutation.
        private static void Harvest(GameItem machine, Slots s, GameItem strain)
        {
            int count = StrainTraits.HarvestCount(strain, BASE_HARVEST);
            bool owned = GeneralHelper.IsItemOwned(strain);
            int made = 0;
            // The harvest grid refuses everything by hand, so like vanilla's hydroponic machine
            // (HydroponicHelper, around FinishGrowing) it is opened only while the machine fills it.
            s.Output.mayInventoryAddItemFunc = (GameItem _, GameInventory __) => true;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    GameItem child = Strain.Spawn(owned, strain, false);
                    if (child == null)
                    {
                        break;
                    }

                    StrainMutation.Natural(child);
                    // The mutation may have moved the purity trait, which decides how the blend grades.
                    Strain.ApplyContents(child);
                    Log.Info("  harvested strain: genome " + StrainTraits.Genome(child)
                                                           + ", purity " +
                                                           StrainTraits.Format(StrainTraits.Purity(child))
                                                           + ", yield " + StrainTraits.Format(StrainTraits.Yield(child))
                                                           + ", speed " + StrainTraits.Format(StrainTraits.Speed(child))
                                                           + ", carbon " +
                                                           StrainTraits.Format(StrainTraits.Carbon(child))
                                                           + ", target " + StrainTraits.Target(child)
                                                           + ", seed " + StrainTraits.IsSeedStock(child)
                                                           + ", ceph " + IaLiquids.Get(child, Antibiotics.CEPH_ID) +
                                                           " uL");
                    if (!ItemPlacement.TryPut(s.Output, child))
                    {
                        // The harvest grid is full: the rest of the batch is lost rather than spilled over the shop.
                        child.Destroy();
                        break;
                    }

                    made++;
                }
            }
            finally
            {
                s.Output.mayInventoryAddItemFunc = (GameItem _, GameInventory __) => false;
            }

            SetNights(machine, 0);
            s.StrainInput.Expel(strain);
            strain.Destroy();
            ApplySprite(machine);
            Log.Info("fermenter harvested " + made + " of " + count + " strain(s)");
        }

        // ---- artificial meat ------------------------------------------------------------------------------------------

        private static int BatchMeats(GameItem machine)
        {
            return machine.IsTag(BATCH_MEATS_TAG) ? machine.GetTagReadonly(BATCH_MEATS_TAG).GetInt() : 0;
        }

        private static void SetBatchMeats(GameItem machine, int meats)
        {
            machine.ModifyTag(BATCH_MEATS_TAG, delegate(TagState state) { state.Enable().SetInt(meats); }, true);
        }

        // A night of a meat batch: power, and half of each meat's feed. A vial with less than one meat's cells idles.
        private static void RunMeatCycle(GameItem machine, Slots s, GameItem vial)
        {
            int meats = ArtificialMeat.MeatsIn(vial);
            if (meats <= 0)
            {
                return;
            }

            BindBatch(machine, vial);
            if (BatchMeats(machine) != meats)
            {
                SetNights(machine, 0);
                SetBatchMeats(machine, meats);
            }

            SyncPowerTag(machine);
            int kcal = ArtificialMeat.KcalPerNight(meats);
            if (StoredKcal(machine) < kcal)
            {
                return;
            }

            if (!PowerHelper.DrawPowerSource(s.Battery.childItem, PowerUsage(machine)))
            {
                return;
            }

            if (!DrawKcal(machine, kcal))
            {
                return;
            }

            int nights = Nights(machine) + 1;
            Log.Info("fermenter meat night " + nights + " of " + ArtificialMeat.BATCH_NIGHTS + ": " + meats
                     + " meat, power " + PowerUsage(machine) + ", kcal " + kcal + " (" + StoredKcal(machine) +
                     " left)");
            if (nights < ArtificialMeat.BATCH_NIGHTS)
            {
                SetNights(machine, nights);
                MachineHelper.OnMachineActioned(machine, s.Modules);
                return;
            }

            HarvestMeat(machine, s, vial, meats);
            MachineHelper.OnMachineActioned(machine, s.Modules);
        }

        // The cells become meat. A vial with cells left over (the harvest grid was full, or less than a meat's worth)
        // stays in the slot; an emptied one is gone.
        private static void HarvestMeat(GameItem machine, Slots s, GameItem vial, int meats)
        {
            bool owned = GeneralHelper.IsItemOwned(vial);
            int made = 0;
            s.Output.mayInventoryAddItemFunc = (GameItem _, GameInventory __) => true;
            try
            {
                for (int i = 0; i < meats; i++)
                {
                    GameItem meat = DirectoryMaster.Item(ArtificialMeat.MEAT_ID, owned);
                    if (meat == null)
                    {
                        break;
                    }

                    if (!ItemPlacement.TryPut(s.Output, meat))
                    {
                        // The harvest grid is full: the cells for the rest stay in the vial for the next batch.
                        meat.Destroy();
                        break;
                    }

                    made++;
                }
            }
            finally
            {
                s.Output.mayInventoryAddItemFunc = (GameItem _, GameInventory __) => false;
            }

            IaLiquids.Set(vial, ArtificialMeat.CELLS_ID,
                ArtificialMeat.Cells(vial) - made * ArtificialMeat.CELLS_PER_MEAT_UL);
            vial.ValidateShapeState();
            SpriteHelper.UpdateWaterContainerSprite(vial);
            ArtificialMeat.RemoveIfEmpty(vial);
            SetNights(machine, 0);
            SetBatchMeats(machine, 0);
            ApplySprite(machine);
            Log.Info("fermenter harvested " + made + " of " + meats + " artificial meat");
        }

        // ---- fixtures and shops ---------------------------------------------------------------------------------------

        private static void AddFixtures(GameItem machine, bool owned)
        {
            Slots s = SlotsOf(machine);
            if (s == null)
            {
                return;
            }

            if (s.Feed.childItem == null)
            {
                GameItem dispenser = DirectoryMaster.Item(FEED_DISPENSER_ID, owned);
                if (dispenser != null)
                {
                    GeneralHelper.LockItem(dispenser);
                    GraphUtils.TryAcceptAll(s.Feed, dispenser);
                }
            }

            if (s.Note.childItem == null)
            {
                GraphUtils.TryAcceptAll(s.Note, CreateManual(owned));
            }

            machine.EnableTag(STOCKED_TAG, true);
            ApplySprite(machine);
        }

        public static GameItem CreateManual(bool owned)
        {
            GameItem note = DirectoryMaster.Item("postit", owned);
            note.name = Text.Get("fermenter_manual_name");
            note.shortDescription = Text.Get("fermenter_manual_short");
            note.flavorText = Text.Get("fermenter_manual_flavor");
            note.SetGameItemType("DOCUMENT");
            note.EnableTag("IMPORTANT_TAG", false);
            note.EnableTag("MACHINE_MANUAL_TAG", false);
            note.unitValue = 0L;
            return note;
        }

        // For sale (the Cartel Vendor, CartelVendor.cs): the machine with its feed dispenser and manual inside.
        public static GameItem CreateForSale()
        {
            GameItem machine = DirectoryMaster.Item(ITEM_ID, false);
            // DirectoryMaster.Item strips child items from new items, so the fixtures go in afterwards.
            AddFixtures(machine, false);
            return machine;
        }

        // Vanilla marks only the bought machine as owned; pass it on to the fixtures inside.
        public static void SyncOwnership(GameItem machine, bool own)
        {
            Slots s = SlotsOf(machine);
            if (s == null)
            {
                return;
            }

            foreach (GameSlotInventory slot in new GameSlotInventory[] { s.Feed, s.Note })
            {
                if (slot.childItem != null && GeneralHelper.IsItemOwned(slot.childItem) != own)
                {
                    GeneralHelper.SetItemOwned(slot.childItem, own);
                }
            }
        }

        // ---- tooltip and debug ----------------------------------------------------------------------------------------

        public static void OnCreateTooltip(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || !IsFermenter(item))
                {
                    return;
                }

                Slots s = SlotsOf(item);
                GameItem strain = s != null ? s.StrainInput.childItem : null;
                if (strain == null)
                {
                    builder.AddLine(Text.Get("fermenter_tooltip_idle"), true, RenderHandler.ColorPalette.LightYellow);
                }
                else if (ArtificialMeat.IsVial(strain))
                {
                    int meats = ArtificialMeat.MeatsIn(strain);
                    if (meats <= 0)
                    {
                        builder.AddLine(Text.Get("fermenter_tooltip_meat_low"), true,
                            RenderHandler.ColorPalette.LightYellow);
                    }
                    else
                    {
                        int nights = BatchMeats(item) == meats ? Nights(item) : 0;
                        builder.AddLine(Text.Get("fermenter_tooltip_meat", nights, ArtificialMeat.BATCH_NIGHTS, meats),
                            true, RenderHandler.ColorPalette.LightCyan);
                        builder.AddLine(Text.Get("fermenter_tooltip_draw", PowerUsage(item),
                            ArtificialMeat.KcalPerNight(meats)), true, RenderHandler.ColorPalette.LightCyan);
                    }
                }
                else
                {
                    builder.AddLine(Text.Get("fermenter_tooltip_batch", Nights(item), NightsNeeded(item),
                        StrainTraits.HarvestCount(strain, BASE_HARVEST)), true, RenderHandler.ColorPalette.LightCyan);
                    builder.AddLine(Text.Get("fermenter_tooltip_draw", PowerUsage(item),
                        StrainTraits.KcalPerNight(strain)), true, RenderHandler.ColorPalette.LightCyan);
                }

                builder.AddLine(Text.Get("fermenter_tooltip_feed", StoredKcal(item)), true,
                    RenderHandler.ColorPalette.LightCyan);
            }
            catch (Exception e)
            {
                Log.Error("fermenter tooltip failed", e);
            }
        }

        // An owned fermenter with a charged battery, a fed dispenser and a strain in it.
        public static void SpawnKit()
        {
            try
            {
                GameItem machine = DirectoryMaster.Item(ITEM_ID, true);
                StockForTesting(machine, 20000);
                ModHelper.MoveItemToInventory(machine);
            }
            catch (Exception e)
            {
                Log.Error("fermenter debug kit failed", e);
            }
        }

        // Fixtures, a charged battery, kcal in the dispenser and a random strain inside (also AntibioticTestKit.cs).
        public static void StockForTesting(GameItem machine, int kcal)
        {
            StockForTesting(machine, kcal, true);
        }

        public static void StockForTesting(GameItem machine, int kcal, bool withStrain)
        {
            AddFixtures(machine, true);
            Slots s = SlotsOf(machine);
            if (s == null)
            {
                return;
            }

            GraphUtils.TryAcceptAll(s.Battery, PreBuiltItemHelper.EnergyCredit(100));
            GameItem dispenser = s.Feed.childItem;
            if (dispenser != null)
            {
                int stored = kcal;
                dispenser.ModifyTag(STORED_KCAL_TAG, delegate(TagState state) { state.Enable().SetInt(stored); }, true);
                dispenser.ValidateShapeState();
            }

            if (!withStrain)
            {
                return;
            }

            GameItem strain = Strain.Spawn(true, null, false);
            if (strain != null)
            {
                GraphUtils.TryAcceptAll(s.StrainInput, strain);
            }
        }

        public static void RunNight()
        {
            try
            {
                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    if (IsFermenter(item))
                    {
                        RunCycle(item);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("fermenter debug night failed", e);
            }
        }
    }

// After vanilla recomputes a machine's power draw for a module change (efficiency only), the fermenter puts back its
// own figure (efficiency + performance + quality), so the tooltip and the "insufficient power" warning match what
// the machine actually draws at night. The parameter name has to match vanilla's: ApplyBasicModuleEffect(
// GameInventory invModule, GameItem item, GameItem system).
    [HarmonyPatch(typeof(ModuleHelper), "ApplyBasicModuleEffect")]
    public static class FermenterPowerDisplayPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem system)
        {
            try
            {
                Fermenter.SyncPowerTag(system);
            }
            catch (Exception e)
            {
                Log.Error("syncing the fermenter's power draw failed", e);
            }
        }
    }

    [HarmonyPatch(typeof(GeneralHelper), "SetItemOwned", new Type[] { typeof(GameItem), typeof(bool) })]
    public static class FermenterOwnershipPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem item, bool own)
        {
            try
            {
                if (Fermenter.IsFermenter(item))
                {
                    Fermenter.SyncOwnership(item, own);
                }
            }
            catch (Exception e)
            {
                Log.Error("fermenter fixture ownership failed", e);
            }
        }
    }
}