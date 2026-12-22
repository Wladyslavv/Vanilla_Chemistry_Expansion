// Vanilla Chemistry Expansion (vanilla_chem_ext). Mod entry point plus Dream Toxin, a legal medical product
// from Dream Cap and Nightmare Cap extracts: Dream Cap Extract + Nightmare Cap Extract (1:1), 0.5-5% acid,
// refrigerated (2-8 C or a powered fridge chill zone) slowly turn into Dream Toxin plus debris, which the
// Chem Finisher presses into injectors that only sell well at pharma grade or better.
// Other features live in OreChemistry.cs, StarchGenes.cs, IndustrialAlcohol.cs, FakeWine.cs,
// AdvancedFabric.cs, Lantern.cs and Settings.cs.
// Written for the stock .NET Framework csc, so C# 5 syntax only. Optional arguments are passed
// explicitly on tag helpers: C# 5 ignores `where T : Enum` and would bind the generic overloads.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace VanillaChemExt
{
    public class DreamToxinMod : IMod
    {
        public const string MOD_ID = "vanilla_chem_ext";
        public const string MOD_NAME = "Vanilla Chemistry Expansion";

        public void Init(ModManifest manifest)
        {
            Log.Info("init " + manifest.ID + " v" + manifest.ModVersion);
            DeferredPatches.Schedule();
        }

        public void OnEnable()
        {
            StarchGenesSetup.Enable();
            IndustrialAlcohol.Enable();
            NuclearWaste.Enable();
            Lantern.Enable();
            SaltOre.Enable();
            GasCanister.Enable();
            Electrolyzer.Enable();
            ReloadingPress.Enable();
            Hplc.Enable();
            SepFunnel.Enable();
            Condenser.Enable();
            PuBattery.Enable();
            Strain.Enable();
            Fermenter.Enable();
            ArtificialMeat.Enable();
            IsotopeSeparator.Enable();
            AssemblyBench.Enable();
            RevRadical.Enable();
            FilterResidue.Enable();
            RatMedication.Enable();
            PortraitPreview.Enable();
            CartelVendor.Enable();
            Antibiotics.Enable();
            Resistance.Enable();
            AntibioticTestKit.Enable();
            ExplosivesTestKit.Enable();
            HplcTestKit.Enable();
            ShowcaseKit.Enable();
            Hose.Enable();
            CartelNetwork.Enable();
            CartelRaid.Enable();
            CartelSweep.Enable();
            CartelNetworkPerks.Enable();
            CartelTrader.Enable();
            CartelSupply.Enable();
            CartelPeer.Enable();
            CartelTourist.Enable();
#if VCE_OUT_OF_STOCK_SIGN
        OutOfStockSignPatch.Enable();
#endif
            // Liquids, recipes, genes and wine labels are registered later, in Content.EnsureRegistered.
            ModHook.OnModItemDirectoryInit += OnItemDirectoryInit;
            ModHook.OnModAssetsLoaded += OnModAssetsLoaded;
            ModHook.OnNewGameStarted += OnNewGameStarted;
            ModHook.OnGameLoadedInit += RefreshLocalizedNames;
            ModHook.OnGameLoadedLate += ToxinSprite.FixLoadedItems;
            ModHook.OnGameLoadedLate += OreItems.FixLoadedItems;
            ModHook.OnGameLoadedLate += WaterConditionSaveRepair.FixLoadedItems;
            try
            {
                // "Modding" is one of the debug panel's fixed categories; unknown ones fall back to "Special".
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Dream Toxin: test kit", DebugKit.SpawnTestKit);
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Dream Toxin: pre-mixed bottle (2% acid)",
                    DebugKit.SpawnPremixed);
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Dream Toxin: formula note", DebugKit.SpawnFormulaNote);
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Ore Chem: ore kit", OreDebugKit.SpawnOreKit);
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Ore Chem: quicklime reagent",
                    OreDebugKit.SpawnQuicklimeReagent);
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Ore Chem: silica gel reagent",
                    OreDebugKit.SpawnSilicaGelReagent);
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Ore Chem: notes", OreDebugKit.SpawnNotes);
                ModHelper.AddDebugFunction(MOD_ID, "Modding", "Chem: advanced chemistry handbook",
                    DebugKit.SpawnHandbook);
            }
            catch (Exception e)
            {
                Log.Error("debug function registration failed", e);
            }
        }

        public void OnDisable()
        {
            DeferredPatches.Cancel();
            ModHook.OnModItemDirectoryInit -= OnItemDirectoryInit;
            ModHook.OnModAssetsLoaded -= OnModAssetsLoaded;
            ModHook.OnNewGameStarted -= OnNewGameStarted;
            ModHook.OnGameLoadedInit -= RefreshLocalizedNames;
            ModHook.OnGameLoadedLate -= ToxinSprite.FixLoadedItems;
            ModHook.OnGameLoadedLate -= OreItems.FixLoadedItems;
            ModHook.OnGameLoadedLate -= WaterConditionSaveRepair.FixLoadedItems;
            Content.Unregister();
            StarchGenesSetup.Disable();
            IndustrialAlcohol.Disable();
            NuclearWaste.Disable();
            Lantern.Disable();
            GasCanister.Disable();
            Electrolyzer.Disable();
            ReloadingPress.Disable();
            PuBattery.Disable();
            Strain.Disable();
            Fermenter.Disable();
            ArtificialMeat.Disable();
            IsotopeSeparator.Disable();
            AssemblyBench.Disable();
            RevRadical.Disable();
            FilterResidue.Disable();
            RatMedication.Disable();
            PortraitPreview.Disable();
            CartelVendor.Disable();
            Antibiotics.Disable();
            Resistance.Disable();
            AntibioticTestKit.Disable();
            ExplosivesTestKit.Disable();
            HplcTestKit.Disable();
            ShowcaseKit.Disable();
            Hose.Disable();
            SepFunnel.Disable();
            Condenser.Disable();
            CartelNetwork.Disable();
            CartelRaid.Disable();
            CartelSweep.Disable();
            CartelNetworkPerks.Disable();
            CartelTrader.Disable();
            CartelSupply.Disable();
            CartelPeer.Disable();
            CartelTourist.Disable();
#if VCE_OUT_OF_STOCK_SIGN
        OutOfStockSignPatch.Disable();
#endif
            try
            {
                ModHelper.RemoveDebugFunctions(MOD_ID);
            }
            catch
            {
            }
        }

        private static void OnItemDirectoryInit(ModItemDirectory directory)
        {
            if (directory == null)
            {
                return;
            }

            // Items are only ever built after the item directory exists, saved ones included, so registering
            // here is both late enough (the game language is set) and early enough (before any save loads).
            Content.EnsureRegistered("item directory init");
            try
            {
                directory.Add(ToxinProduct.ITEM_ID, ToxinProduct.CreateInjector);
                IndustrialAlcohol.AddItems(directory);
                NuclearWaste.AddItems(directory);
                Lantern.AddItems(directory);
                SaltOre.AddItems(directory);
                GasCanister.AddItems(directory);
                Electrolyzer.AddItems(directory);
                Nitrocellulose.AddItems(directory);
                ReloadingPress.AddItems(directory);
                Hplc.AddItems(directory);
                SepFunnel.AddItems(directory);
                Condenser.AddItems(directory);
                Hose.AddItems(directory);
                PuBattery.AddItems(directory);
                Strain.AddItems(directory);
                Fermenter.AddItems(directory);
                ArtificialMeat.AddItems(directory);
                IsotopeSeparator.AddItems(directory);
                AssemblyBench.AddItems(directory);
                UraniumOre.AddItems(directory);
                RevRadical.AddItems(directory);
                Antibiotics.AddItems(directory);
                CartelNetwork.AddItems(directory);
                directory.Add(GuideBook.ITEM_ID, GuideBook.CreateItem);
                // Registered as its own item so it survives saves and shows up in item spawners;
                // the note still reads like any vanilla handnote (the reader only looks at its tags).
                foreach (HandNote note in Notes.All)
                {
                    directory.Add(note.ItemId, note.Create);
                }

                foreach (HandNote note in Notes.DeviceNotes)
                {
                    directory.Add(note.ItemId, note.Create);
                }

                Log.Info("registered " + ToxinProduct.ITEM_ID + " and " +
                         (Notes.All.Length + Notes.DeviceNotes.Length) + " notes");
            }
            catch (Exception e)
            {
                Log.Error("item registration failed", e);
            }
        }

        // Mod localization loads during startup, long before the content is registered; Content.EnsureRegistered
        // refreshes the names and builds the handbook itself. Afterwards, a late mod may still add a handbook section.
        private static void OnModAssetsLoaded(LoadedMod mod)
        {
            if (mod == null || mod.Manifest == null || !Content.Registered)
            {
                return;
            }

            RefreshLocalizedNames();
            GuideBook.Register();
            CartelNote.Register();
            RevRadicalCard.Register();
        }

        private static void OnNewGameStarted(string scenarioId)
        {
            Content.EnsureRegistered("new game");
            RefreshLocalizedNames();
            GuideBook.GiveChemistStart(scenarioId);
        }

        internal static void RefreshLocalizedNames()
        {
            if (!Content.Registered)
            {
                return;
            }

            ToxinLiquid.RefreshName();
            OreLiquids.RefreshNames();
            ToxinProduct.RefreshRecipeName();
            IaLiquids.RefreshNames();
            Xinke.RefreshNames();
            NuclearWaste.RefreshNames();
            Lantern.RefreshNames();
            SaltOre.RefreshNames();
            Antibiotics.RefreshNames();
            ArtificialMeat.RefreshNames();
            IsotopeSeparator.RefreshNames();
        }
    }

// No patch of this mod is installed by the loader at load: every patch class has a Prepare() that returns
// DeferredPatches.Ready, so the loader's PatchAll skips them all, and they are installed here once the game's
// localization is initialized. A new patch class needs the same Prepare (or "DeferredPatches.Ready && ..." when it
// has its own condition). docs/MOD_GUIDE.md, "本地化与静态初始化", has the history and the rules.
// Why: installing a patch makes Mono compile the patched method (GetFunctionPointer), and compiling runs the static
// initializers of the method's own class and of the classes it reads. Many vanilla classes translate texts there and
// cache them (Liquid, WaterFeatureHelper, ItemFeatureList, ChemFinisherRecipe, ItemConditionList...). Mods load very
// early; on some machines the localization system is still initializing then, Unity throws "Attempting to use an
// invalid operation handle", the static initializer fails for good and the game's localization stays broken for the
// session.
// When: on the first frame (Runner.Update) at which LocalizationSettings.InitializationOperation is done, and never
// from inside anyone else's call. 1.11.1 after the Dec 2026 fix installed from the operation's Completed callback, but
// Unity runs that callback synchronously inside whatever call first waits for localization, often a vanilla static
// initializer (WaterFeatureHelper's, translating its water labels): installing there made ItemConditionList read
// WaterFeatureHelper's labels before they were assigned, every water condition got a null identifier and the Chem
// Scanner threw on every container. An Update tick is always at the top of the stack. Content.EnsureRegistered (first
// item directory init or new game) calls Apply too, as a fallback. Cancel (from OnDisable) drops a pending install, so
// a mod stopped before localization was ready does not patch the game afterwards.
// How: plain Harmony. Apply sets Ready and has Harmony process every type of this assembly in the order the loader's
// PatchAll would have, one class at a time, so a failing patch is logged and the others still go in. Same Harmony ID
// as the loader's ("mod." + mod ID), so unloading the mod removes these patches too. Afterwards VanillaTextRepair
// checks the cached vanilla texts this mod depends on and repairs them.
    public static class DeferredPatches
    {
        public static bool Ready { get; private set; }

        private static GameObject runner;
        private static bool cancelled;

        public static void Schedule()
        {
            cancelled = false;
            if (Ready || runner != null)
            {
                return;
            }

            try
            {
                runner = new GameObject("VanillaChemExt.DeferredPatches");
                UnityEngine.Object.DontDestroyOnLoad(runner);
                runner.AddComponent<Runner>();
            }
            catch (Exception e)
            {
                // Left to the fallback in Content.EnsureRegistered.
                runner = null;
                Log.Error("could not start waiting for localization", e);
            }
        }

        public static void Cancel()
        {
            cancelled = true;
            StopRunner();
        }

        private static void StopRunner()
        {
            if (runner != null)
            {
                UnityEngine.Object.Destroy(runner);
                runner = null;
            }
        }

        public class Runner : MonoBehaviour
        {
            private int frames;

            private void Update()
            {
                frames++;
                bool done;
                try
                {
                    done = LocalizationSettings.InitializationOperation.IsDone;
                }
                catch (Exception e)
                {
                    Log.Error("could not read the localization initialization; patches wait for the item directory", e);
                    StopRunner();
                    return;
                }

                if (!done)
                {
                    return;
                }

                StopRunner();
                Apply("localization initialized, frame " + frames);
            }
        }

        public static void Apply(string trigger)
        {
            if (Ready || cancelled)
            {
                return;
            }

            Ready = true;
            StopRunner();
            LocalizationProbe.Report();
            Harmony harmony = new Harmony("mod." + DreamToxinMod.MOD_ID);
            int classes = 0;
            int failed = 0;
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(DreamToxinMod).Assembly))
            {
                try
                {
                    List<System.Reflection.MethodInfo> replacements = harmony.CreateClassProcessor(type).Patch();
                    if (replacements != null && replacements.Count > 0)
                    {
                        classes++;
                    }
                }
                catch (Exception e)
                {
                    failed++;
                    Log.Error("patch " + type.Name + " failed", e);
                }
            }

            int methods = 0;
            foreach (System.Reflection.MethodBase method in harmony.GetPatchedMethods())
            {
                methods++;
            }

            Log.Info("deferred patches installed (" + trigger + "): " + classes + " patch classes, " + methods
                     + " methods" + (failed > 0 ? ", " + failed + " failed" : ""));
            VanillaTextRepair.CheckWaterConditions("after patches");
        }
    }

// Tells in Player.log whether the game's localization already works when this mod installs its patches. If it throws,
// something earlier (the game, or another mod that translated while localization was initializing) broke it for the
// session; the errors that follow anywhere are not this mod's, and the first such error in the log names the culprit.
    public static class LocalizationProbe
    {
        public static void Report()
        {
            try
            {
                string text =
                    LocalizationSettings.StringDatabase.GetLocalizedString("Mechanic", "mech_condition_pure_water");
                if (string.IsNullOrEmpty(text))
                {
                    Log.Info("localization check: the game returned no text for a vanilla key");
                }
            }
            catch (Exception e)
            {
                Log.Error("localization check: the game's localization was already broken before this mod installed its"
                          + " patches (the game or a mod loaded earlier translated while it was initializing; see the first"
                          + " 'invalid operation handle' error in this log)", e);
            }
        }
    }

// Content is registered once, at the first item directory init or new game: by then the game language is
// set, and no item (saved ones included) has been built yet. Registration also re-translates vanilla texts
// that were cached in the system language during mod loading (see VanillaTextRepair.cs); in 1.3.0 and older,
// with the system and game languages differing, that left water unsellable and liquid names wrong or blank.
    public static class Content
    {
        public static bool Registered { get; private set; }

        public static void EnsureRegistered(string trigger)
        {
            if (Registered)
            {
                return;
            }

            Registered = true;
            DeferredPatches.Apply(trigger);
            try
            {
                ToxinLiquid.Register();
                OreLiquids.Register();
                ToxinProduct.RegisterRecipe();
                StarchGenes.Register();
                IndustrialAlcohol.RegisterContent();
                NuclearWaste.RegisterContent(); // after IndustrialAlcohol: it uses ethyl acetate
                Lantern.Register();
                SaltOre.Register();
                Antibiotics.Register();
                ArtificialMeat.Register();
                IsotopeSeparator.Register();
                DreamToxinMod.RefreshLocalizedNames();
                GuideBook.Register();
                CartelNote.Register();
                RevRadicalCard.Register();
                Log.Info("content registered on " + trigger);
            }
            catch (Exception e)
            {
                Log.Error("content registration failed", e);
            }

            LanguageCheck.Report("before repair");
            VanillaTextRepair.Run();
            LanguageCheck.Report("after repair");
        }

        public static void Unregister()
        {
            if (!Registered)
            {
                return;
            }

            ToxinProduct.UnregisterRecipe();
            StarchGenes.Unregister();
            IndustrialAlcohol.UnregisterContent();
            NuclearWaste.UnregisterContent();
            Lantern.Unregister();
            Antibiotics.Unregister();
            Registered = false;
        }
    }

// Writes the languages involved to Player.log, so a report can tell whether the vanilla water labels were
// cached in the right language: "cached" is what vanilla froze, "current" what the game language says now.
// Looks a Chem Finisher recipe up in the list itself. ChemFinisherRecipe.GetRecipeById can be patched by other mods
// (Chem Finisher Recipe Guard returns a placeholder instead of null), which would make "already registered" checks
// skip our recipes and make name refreshes rename that placeholder.
    public static class FinisherRecipes
    {
        public static ChemFinisherRecipe Find(string id)
        {
            foreach (ChemFinisherRecipe recipe in ChemFinisherRecipe.chemFinisherRecipes)
            {
                if (recipe != null && recipe.identifier == id)
                {
                    return recipe;
                }
            }

            return null;
        }
    }

    public static class LanguageCheck
    {
        public static void Report(string stage)
        {
            try
            {
                string cached = WaterFeatureHelper.PURE_WATER_DISPLAY;
                string current = LocHelper.GetLocalizedMechanic("mech_condition_pure_water");
                Liquid acid = Liquid.GetLiquidFromId("acid");
                Log.Info("language check (" + stage + "): system=" + Application.systemLanguage
                         + ", pure water label cached='" + cached + "' current='" + current + "'"
                         + ", acid name='" + (acid != null ? acid.displayName : "?") + "'"
                         + (cached == current ? ", OK" : ", MISMATCH (cached before the game language was set)"));
            }
            catch (Exception e)
            {
                Log.Error("language check failed", e);
            }
        }
    }

    public static class ToxinLiquid
    {
        public const string ID = "dream_toxin";

        public static void Register()
        {
            if (Liquid.LiquidDict.ContainsKey(ID))
            {
                return;
            }

            // Mirrors the vanilla Nightmare Cap Extract entry; SetIdentifier is private, so set its fields directly.
            Liquid liquid = new Liquid();
            liquid.displayName = Text.Get("liquid_dream_toxin");
            liquid.identifier = ID;
            liquid.part = "PART_" + ID.ToUpperInvariant();
            liquid.currentPart = "CURRENT_PART_" + ID.ToUpperInvariant();
            liquid.baseMaxPurityFromMachine = 12;
            liquid.basePurifierRemoveAmount = 4000;
            liquid.particleSize = 5;
            // The game counts lethality x microlitres against 750 (toxic) and 1000 (lethal) for sold products. A full
            // injector holds 5000 uL, so this keeps it at 500: harmless as a cosmetic dose, deadly by the litre.
            liquid.lethality = 0.1;
            liquid.color = "6b3fa0";
            liquid.colorMultiplier = 4;
            Liquid.Liquids.Add(liquid);
            Liquid.LiquidDict[ID] = liquid;
            Log.Info("registered liquid " + ID);
        }

        public static void RefreshName()
        {
            Liquid liquid;
            if (Liquid.LiquidDict.TryGetValue(ID, out liquid))
            {
                liquid.displayName = Text.Get("liquid_dream_toxin");
            }
        }
    }

    public static class ToxinReaction
    {
        public const double ACID_MIN_PERCENT = 0.5;
        public const double ACID_MAX_PERCENT = 5.0;
        public const double COLD_MIN_TEMP = 2.0;
        public const double COLD_MAX_TEMP = 8.0;

        // Per tick: 5% of the limiting extract (min 400 uL).
        public const double REACT_RATE = 0.05;
        public const int REACT_MIN_UL = 400;
        public const double DEGRADE_RATE = 0.02;

        // Set by the fridge chill zone every tick it is powered; counts down in the container's own tick.
        public const string CHILL_TAG = "DREAM_TOXIN_CHILL_TICKS_INT";
        public const int CHILL_TICKS = 3;

        public static int Run(GameItem container)
        {
            if (container == null || WaterHelper.IsEmpty(container))
            {
                return 0;
            }

            // The fridge's chill mark counts down every tick of a non-empty container, whatever it holds.
            bool chilled = ConsumeChillTick(container);
            int dream = Get(container, "dream_cap_extract");
            int nightmare = Get(container, "nightmare_extract");
            int toxin = Get(container, ToxinLiquid.ID);
            // Neither toxin to spoil nor both extracts to react: nothing below can happen. Checked before the total
            // volume, which reads every liquid; this runs for every container every second, all night long.
            if (toxin <= 0 && (dream <= 0 || nightmare <= 0))
            {
                return 0;
            }

            int total = WaterHelper.GetTotalVolume(container);
            if (total <= 0)
            {
                return 0;
            }

            double temp = container.GetTagReadonly("CONTAINER_TEMP_TAG").GetDouble();
            int acid = Get(container, "acid");
            double acidPercent = acid * 100.0 / total;

            // The toxin is heat-stable on purpose: heating destroys leftover extracts (vanilla degradation,
            // dream >= 60 C, nightmare >= 50 C, no residue) without touching the toxin. Only excess acid hurts it.
            if (toxin > 0 && acidPercent > ACID_MAX_PERCENT)
            {
                int loss = Math.Min(toxin, Math.Max(1, (int)Math.Round(toxin * DEGRADE_RATE)));
                Set(container, ToxinLiquid.ID, toxin - loss);
                Add(container, "debris", loss);
                return 1;
            }

            bool cold = chilled || (temp >= COLD_MIN_TEMP && temp <= COLD_MAX_TEMP);
            if (dream <= 0 || nightmare <= 0 || !cold || acidPercent < ACID_MIN_PERCENT ||
                acidPercent > ACID_MAX_PERCENT)
            {
                return 0;
            }

            int limiting = Math.Min(dream, nightmare);
            int amount = Math.Min(limiting, Math.Max(REACT_MIN_UL, (int)Math.Round(limiting * REACT_RATE)));
            // One part of each extract becomes one part toxin and one part debris (filterable, particle size 200).
            Set(container, "dream_cap_extract", dream - amount);
            Set(container, "nightmare_extract", nightmare - amount);
            Set(container, ToxinLiquid.ID, toxin + amount);
            Add(container, "debris", amount);
            return 1;
        }

        public static void MarkChilled(GameItem container)
        {
            container.ModifyTag(CHILL_TAG, delegate(TagState state) { state.Enable().SetInt(CHILL_TICKS); }, true);
        }

        private static bool ConsumeChillTick(GameItem container)
        {
            if (!container.IsTag(CHILL_TAG))
            {
                return false;
            }

            int ticks = container.GetTagReadonly(CHILL_TAG).GetInt();
            if (ticks <= 0)
            {
                return false;
            }

            container.ModifyTag(CHILL_TAG, delegate(TagState state) { state.SetInt(ticks - 1); }, true);
            return true;
        }

        private static int Get(GameItem container, string liquidId)
        {
            return container.GetTagReadonly(Liquid.GetCurrentPartFromId(liquidId)).GetInt();
        }

        private static void Set(GameItem container, string liquidId, int value)
        {
            container.ModifyTag(Liquid.GetCurrentPartFromId(liquidId),
                delegate(TagState state) { state.Enable().SetInt(Math.Max(0, value)); }, true);
        }

        private static void Add(GameItem container, string liquidId, int value)
        {
            Set(container, liquidId, Get(container, liquidId) + value);
        }
    }

    public static class ToxinProduct
    {
        public const string ITEM_ID = "dream_toxin.injector";
        public const int REQUIRED_VOLUME = 5000;

        public const long BASE_VALUE = 150L;

        // A cosmetic treatment for the Upper Level: medical and luxury at once.
        public const string LUXURY_TYPE = "LUXURY_ITEM";

        public static GameItem CreateInjector()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(ITEM_ID);
            try
            {
                ToxinSprite.Apply(item);
                item.name = Text.Get("injector_name");
                item.shortDescription = Text.Get("injector_desc");
                item.flavorText = Text.Get("injector_flavor");
                item.unitValue = BASE_VALUE;
                item.bonusAccuracy = 1000;
                item.EnableTag("injector", false);
                item.EnableTag("ITEM_MEDICAL_TAG", false);
                item.EnableProficiency("MEDICAL_PROFICIENCY");
                item.SetGameItemType("MEDICAL");
                item.SetGameItemType(LUXURY_TYPE);
                ChemicalHelper.InitChemItem(item, true, true);
                // Default contents for items not made in the Chem Finisher (debug spawns, shops).
                ChemFinisherRecipe.SetCompositionByPurity(item, 90, 96, REQUIRED_VOLUME, ToxinLiquid.ID);
                ChemicalProductHelper.InitChemicalProduct(item, ToxinLiquid.ID);
                ChemicalFeedbackHelper.InitChemicalIntentItem(item, ChemicalFeedbackHelper.ChemicalIntent.MEDICAL);
                AudioHelper.InitInjectorAudio(item);
                ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + ITEM_ID + " failed", e);
            }

            return item;
        }

        public static void RegisterRecipe()
        {
            if (FinisherRecipes.Find(ITEM_ID) != null)
            {
                return;
            }

            ChemFinisherRecipe recipe = new ChemFinisherRecipe();
            recipe.identifier = ITEM_ID;
            recipe.displayName = Text.Get("injector_name");
            recipe.requiredVolume = REQUIRED_VOLUME;
            recipe.isRequireDry = true;
            recipe.activeIngredientId = ToxinLiquid.ID;
            ChemFinisherRecipe.chemFinisherRecipes.Add(recipe);
        }

        public static void UnregisterRecipe()
        {
            ChemFinisherRecipe.chemFinisherRecipes.RemoveAll(r => r.identifier == ITEM_ID);
        }

        public static void RefreshRecipeName()
        {
            ChemFinisherRecipe recipe = FinisherRecipes.Find(ITEM_ID);
            if (recipe != null)
            {
                recipe.displayName = Text.Get("injector_name");
            }
        }

        // Medical grading: same bonuses as vanilla at pharma grade and above, steep penalties below.
        public static ItemCondition ConditionFor(double purity)
        {
            if (purity >= 99.0)
            {
                return Condition("lab_pure", "mech_condition_lab_pure", 135);
            }

            if (purity >= 90.0)
            {
                return Condition("pharma_grade", "mech_condition_pharma_grade", 85);
            }

            if (purity >= 80.0)
            {
                return Condition("near_pharma", "mech_condition_near_pharma", -60);
            }

            if (purity >= 60.0)
            {
                return Condition("street_standard", "mech_condition_street_standard", -90);
            }

            if (purity >= 45.0)
            {
                return Condition("cut_product", "mech_condition_cut_product", -95);
            }

            if (purity >= 30.0)
            {
                return Condition("junk_grade", "mech_condition_junk_grade", -95);
            }

            return Condition("starch_grade", "mech_condition_starch_grade", -95);
        }

        private static ItemCondition Condition(string identifier, string displayKey, int modValue)
        {
            ItemCondition condition = new ItemCondition();
            condition.category = "CATEGORY_CHEMICAL_PURITY";
            condition.display = LocHelper.GetLocalizedMechanic(displayKey);
            condition.modValue = modValue;
            condition.identifier = identifier;
            return condition;
        }
    }

    [HarmonyPatch(typeof(ChemicalHelper), "HandleTemperatureReaction")]
    public static class TemperatureReactionPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem container)
        {
            try
            {
                int steps = ReactionClock.Steps(container, ReactionClock.CHANNEL_MAIN);
                if (steps <= 0)
                {
                    return;
                }

                int chillBefore = steps > 1 ? ReactionClock.ReadTickTag(container, ToxinReaction.CHILL_TAG) : 0;
                int freezeBefore = steps > 1 ? ReactionClock.ReadTickTag(container, OreReactions.FREEZE_TAG) : 0;
                int changed = 0;
                for (int i = 0; i < steps; i++)
                {
                    if (i > 0)
                    {
                        ReactionClock.WriteTickTag(container, ToxinReaction.CHILL_TAG, chillBefore);
                        ReactionClock.WriteTickTag(container, OreReactions.FREEZE_TAG, freezeBefore);
                    }

                    int step = ToxinReaction.Run(container) | OreReactions.Run(container) | Crackine.Run(container) |
                               Lantern.Run(container);
                    changed |= step;
                    if (step == 0)
                    {
                        break;
                    }
                }

                if (steps > 1)
                {
                    if (chillBefore > 1)
                        ReactionClock.WriteTickTag(container, ToxinReaction.CHILL_TAG, chillBefore - 1);
                    if (freezeBefore > 1)
                        ReactionClock.WriteTickTag(container, OreReactions.FREEZE_TAG, freezeBefore - 1);
                }

                if (changed > 0)
                {
                    ItemFeature waterFeature = WaterFeatureHelper.GetWaterFeature(container);
                    WaterFeatureHelper.OnLiquidChanged(container, waterFeature != null && waterFeature.IsExposed());
                }
            }
            catch (Exception e)
            {
                Log.Error("reaction failed", e);
            }
        }
    }

    [HarmonyPatch(typeof(MachineFridge), "CoolZoneContainers")]
    public static class FridgeChillPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        // Only called while the fridge has power; the chill zone targets 3 C, the freezer -18 C.
        private static void Postfix(GameGridInventory zone, double targetTemp)
        {
            try
            {
                if (zone == null)
                {
                    return;
                }

                foreach (GameItem item in zone.childItems)
                {
                    if (item == null || !item.IsTag("LIQUID_CONTAINER_TAG") || WaterHelper.IsEmpty(item))
                    {
                        continue;
                    }

                    if (targetTemp > 0.0)
                    {
                        ToxinReaction.MarkChilled(item);
                    }
                    else
                    {
                        OreReactions.MarkFrozen(item);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("fridge chill mark failed", e);
            }
        }
    }

    [HarmonyPatch(typeof(ChemicalProductHelper), "GradeProduct")]
    public static class GradeProductPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem item)
        {
            try
            {
                if (item == null || item.identifier != ToxinProduct.ITEM_ID || !item.IsTag("CHEMICAL_PRODUCT_TAG"))
                {
                    return;
                }

                double purity = item.GetTagReadonly("CHEMICAL_PRODUCT_PURITY_TAG").GetDouble();
                ChemicalProductHelper.SetPurityFeature(item, ToxinProduct.ConditionFor(purity));
            }
            catch (Exception e)
            {
                Log.Error("grading failed", e);
            }
        }
    }

// The injector sprite ships as Textures/Items/dream_toxin_injector.png (the vanilla Nomore injector,
// recoloured off-white with a faint yellow), which ModLoader loads into this mod's item sprites.
// The vanilla "injector_white" atlas sprite is fully transparent, so it cannot be used as a base.
    public static class ToxinSprite
    {
        public const string KEY = "dream_toxin_injector";
        public const string FALLBACK_ATLAS = "Items/items_medical";
        public const string FALLBACK_SPRITE = "injector_pink_alt";

        public static bool IsToxin(GameItem item)
        {
            return item != null && item.identifier == ToxinProduct.ITEM_ID;
        }

        public static void Apply(GameItem item)
        {
            LoadedMod mod = ModLoader.Mods.Find(m => m.Manifest != null && m.Manifest.ID == DreamToxinMod.MOD_ID);
            if (mod != null && mod.Sprites.ContainsKey(KEY))
            {
                item.SetSpriteAndShapeFromMod(DreamToxinMod.MOD_ID, KEY);
                return;
            }

            Log.Info("sprite " + KEY + " not loaded, using " + FALLBACK_SPRITE);
            // SetSpriteAndShape does not clear the mod-sprite flag, so reset it explicitly.
            item.useSpriteFromMod = false;
            item.SetSpriteAndShape(FALLBACK_ATLAS, FALLBACK_SPRITE);
        }

        // Injectors saved by 0.2.x point at sprites that no longer exist (or the transparent vanilla
        // white injector); give every loaded injector the current sprite.
        public static void FixLoadedItems()
        {
            try
            {
                int count = 0, luxury = 0;
                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    if (IsToxin(item) && (!item.useSpriteFromMod || item.spriteAtlasPath != DreamToxinMod.MOD_ID ||
                                          item.spritePath != KEY))
                    {
                        Apply(item);
                        count++;
                    }

                    // Item types are saved with the item: injectors from before 1.8.2 lack the luxury type.
                    if (IsToxin(item) && !item.IsGameItemType(ToxinProduct.LUXURY_TYPE))
                    {
                        item.SetGameItemType(ToxinProduct.LUXURY_TYPE);
                        luxury++;
                    }
                }

                if (count > 0)
                {
                    Log.Info("updated the sprite of " + count + " saved injector(s)");
                }

                if (luxury > 0)
                {
                    Log.Info("marked " + luxury + " saved injector(s) as luxury items");
                }
            }
            catch (Exception e)
            {
                Log.Error("updating saved injector sprites failed", e);
            }
        }
    }

// Handwritten notes in the style of Li Bei Wen's Nomore formula, sold by the retired chemist.
// Each is registered as its own item; the vanilla note reader only looks at the handnote tags.
    public class HandNote
    {
        public string ItemId;
        public string Tag;
        public string NameKey;
        public string TitleKey;
        public string[] LineKeys;
        public long Value = 400L;

        public string Body()
        {
            List<string> lines = new List<string>();
            foreach (string key in LineKeys)
            {
                lines.Add(GuideBook.StripLayoutMarkup(Text.Get(key)));
            }

            return string.Join("\n", lines.ToArray());
        }

        public GameItem Create()
        {
            List<string> lines = new List<string>();
            foreach (string key in LineKeys)
            {
                lines.Add(GuideBook.StripLayoutMarkup(Text.Get(key)));
            }

            GameItem note =
                PreBuiltItemHelper.CreateHandnote(string.Join("\n", lines.ToArray()), Text.Get(TitleKey), "", 2);
            note.name = Text.Get(NameKey);
            note.unitValue = Value;
            note.EnableTag(Tag, false);
            ModHelper.SetSource(note, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            return note;
        }

        public bool PlayerOwnsOne()
        {
            foreach (GameItem item in EmporiumEntry.Instance.GetAllOwnedItems())
            {
                if (item != null && item.IsTag(Tag))
                {
                    return true;
                }
            }

            return false;
        }
    }

    public static class Notes
    {
        public static readonly HandNote ToxinFormula = new HandNote
        {
            ItemId = "dream_toxin.formula",
            Tag = "DREAM_TOXIN_FORMULA_TAG",
            NameKey = "formula_name",
            TitleKey = "injector_name",
            LineKeys = new string[]
            {
                "formula_step_1", "formula_step_2", "formula_step_3", "formula_step_4", "formula_step_5",
                "formula_step_6"
            }
        };

        public static readonly HandNote OreNotes = new HandNote
        {
            ItemId = "vce.ore_notes",
            Tag = "VCE_ORE_NOTES_TAG",
            NameKey = "ore_notes_name",
            TitleKey = "ore_notes_name",
            LineKeys = new string[]
            {
                "ore_notes_intro", "ore_notes_base", "ore_notes_base_1", "ore_notes_base_2", "ore_notes_base_3",
                "ore_notes_base_4",
                "ore_notes_acid", "ore_notes_acid_1", "ore_notes_acid_2", "ore_notes_acid_3", "ore_notes_acid_4"
            }
        };

        public static readonly HandNote WineMaking = new HandNote
        {
            ItemId = "ia.wine_making_notes",
            Tag = "IA_WINE_MAKING_NOTES_TAG",
            NameKey = "making_notes_name",
            TitleKey = "making_notes_name",
            LineKeys = new string[]
            {
                "making_alcohol", "making_alcohol_1", "making_alcohol_2", "making_alcohol_3", "making_alcohol_4",
                "making_alcohol_5",
                "making_ester", "making_1", "making_2", "making_3",
                "making_wine", "making_4", "making_5", "making_6"
            }
        };

        public static readonly HandNote WineSelling = new HandNote
        {
            ItemId = "ia.wine_selling_notes",
            Tag = "IA_WINE_SELLING_NOTES_TAG",
            NameKey = "selling_notes_name",
            TitleKey = "selling_notes_name",
            LineKeys = new string[]
                { "selling_1", "selling_2", "selling_3", "selling_4", "selling_5", "selling_6", "selling_7" }
        };

        public static readonly HandNote Reprocessing = new HandNote
        {
            ItemId = "nc.reprocessing_notes",
            Tag = "NC_REPROCESSING_NOTES_TAG",
            NameKey = "nc_notes_name",
            TitleKey = "nc_notes_name",
            LineKeys = new string[]
            {
                "nc_notes_warning", "nc_notes_1", "nc_notes_2", "nc_notes_3", "nc_notes_4", "nc_notes_5",
                "nc_notes_6", "nc_notes_7", "nc_notes_8", "nc_notes_9"
            }
        };

        public static readonly HandNote BeerBrewing = new HandNote
        {
            ItemId = "ia.beer_notes",
            Tag = "IA_BEER_NOTES_TAG",
            NameKey = "beer_notes_name",
            TitleKey = "beer_notes_name",
            LineKeys = new string[] { "beer_1", "beer_4", "beer_5", "beer_6", "beer_7" }
        };

        // The quality table lines use TextMeshPro <pos> tags to line up the columns on the handbook page.
        public static readonly HandNote BeerTable = new HandNote
        {
            ItemId = "ia.beer_quality_notes",
            Tag = "IA_BEER_QUALITY_NOTES_TAG",
            NameKey = "beer_table_name",
            TitleKey = "beer_table_name",
            LineKeys = new string[]
            {
                "beer_table_head", "beer_table_alcohol", "beer_table_yeast", "beer_table_sugar", "beer_table_protein",
                "beer_table_impurity", "beer_table_methanol", "beer_table_note_1", "beer_table_note_2",
                "beer_table_note_3"
            }
        };

        public static readonly HandNote CrackineNotes = new HandNote
        {
            ItemId = "vce.crackine_notes",
            Tag = "VCE_CRACKINE_NOTES_TAG",
            NameKey = "crackine_notes_name",
            TitleKey = "crackine_notes_name",
            LineKeys = new string[]
                { "crackine_1", "crackine_2", "crackine_3", "crackine_4", "crackine_5", "crackine_6", "crackine_7" }
        };

        public static readonly HandNote LanternNotes = new HandNote
        {
            ItemId = "vce.lantern_notes",
            Tag = "VCE_LANTERN_NOTES_TAG",
            NameKey = "lantern_notes_name",
            TitleKey = "lantern_notes_name",
            LineKeys = new string[]
            {
                "lantern_1", "lantern_2", "lantern_3", "lantern_4", "lantern_5", "lantern_6", "lantern_7", "lantern_8"
            }
        };

        public static readonly HandNote ElectrolysisNotes = new HandNote
        {
            ItemId = "vce.electrolysis_notes",
            Tag = "VCE_ELECTROLYSIS_NOTES_TAG",
            NameKey = "electrolysis_notes_name",
            TitleKey = "electrolysis_notes_name",
            LineKeys = new string[]
            {
                "electrolysis_1", "electrolysis_2", "electrolysis_3", "electrolysis_4", "electrolysis_5",
                "electrolysis_6", "electrolysis_7", "electrolysis_8", "electrolysis_9"
            }
        };

        public static readonly HandNote AntibioticNotes = new HandNote
        {
            ItemId = "vce.antibiotic_notes",
            Tag = "VCE_ANTIBIOTIC_NOTES_TAG",
            NameKey = "antibiotic_notes_name",
            TitleKey = "antibiotic_notes_name",
            LineKeys = new string[] { "abx_1", "abx_2", "abx_traits", "abx_3" }
        };

        // Its handbook tab sits beside the column, between the cover's and the Dream Toxin formula's (GuideBook.SideTabs).
        public static readonly HandNote ExplosivesNotes = new HandNote
        {
            ItemId = "vce.explosives_notes",
            Tag = "VCE_EXPLOSIVES_NOTES_TAG",
            NameKey = "explosives_notes_name",
            TitleKey = "explosives_notes_name",
            LineKeys = new string[]
            {
                "explosives_1", "explosives_2", "explosives_3", "explosives_4", "explosives_5", "explosives_6",
                "explosives_7", "explosives_8", "explosives_9", "explosives_10", "explosives_11", "explosives_12"
            }
        };

        // Cultured meat (ArtificialMeat.cs, docs/ARTIFICIAL_MEAT_DESIGN.md).
        public static readonly HandNote ArtificialMeatNotes = new HandNote
        {
            ItemId = "vce.artificial_meat_notes",
            Tag = "VCE_ARTIFICIAL_MEAT_NOTES_TAG",
            NameKey = "artificial_meat_notes_name",
            TitleKey = "artificial_meat_notes_name",
            LineKeys = new string[]
                { "meat_notes_1", "meat_notes_2", "meat_notes_3", "meat_notes_4", "meat_notes_5", "meat_notes_6" }
        };

        public static readonly HandNote[] All = new HandNote[]
        {
            ToxinFormula, OreNotes, WineMaking, WineSelling, BeerBrewing, BeerTable, Reprocessing, CrackineNotes,
            LanternNotes, ElectrolysisNotes, AntibioticNotes, ExplosivesNotes, ArtificialMeatNotes
        };

        // Sequential standalone notes for the three assembly bench configurations (given in order: 1 -> 2 -> 3).
        // Kept outside Notes.All so they stay standalone handnotes rather than handbook chapters.
        public static readonly HandNote GunDeviceNotes = new HandNote
        {
            ItemId = "vce.gun_device_notes",
            Tag = "VCE_GUN_DEVICE_NOTES_TAG",
            NameKey = "gun_notes_name",
            TitleKey = "gun_notes_name",
            LineKeys = new string[]
                { "gun_notes_1", "gun_notes_2", "gun_notes_3", "gun_notes_4", "gun_notes_5", "gun_notes_6" }
        };

        public static readonly HandNote ImplosionDeviceNotes = new HandNote
        {
            ItemId = "vce.implosion_device_notes",
            Tag = "VCE_IMPLOSION_DEVICE_NOTES_TAG",
            NameKey = "imp_notes_name",
            TitleKey = "imp_notes_name",
            LineKeys = new string[] { "imp_notes_1", "imp_notes_2", "imp_notes_3", "imp_notes_4", "imp_notes_5" }
        };

        public static readonly HandNote ThermoDeviceNotes = new HandNote
        {
            ItemId = "vce.thermo_device_notes",
            Tag = "VCE_THERMO_DEVICE_NOTES_TAG",
            NameKey = "tu_notes_name",
            TitleKey = "tu_notes_name",
            LineKeys = new string[] { "tu_notes_1", "tu_notes_2", "tu_notes_3", "tu_notes_4", "tu_notes_5" }
        };

        public static readonly HandNote[] DeviceNotes = new HandNote[]
            { GunDeviceNotes, ImplosionDeviceNotes, ThermoDeviceNotes };
    }

    public static class DebugKit
    {
        // 60 mL of each extract: enough volume to stay inside 2-8 C in a fridge.
        public const int EXTRACT_UL = 60000;

        public static void SpawnTestKit()
        {
            GameItem bottle = DirectoryMaster.Item("med_bottle_red", true);
            WaterHelper.AddLiquid(bottle, "dream_cap_extract", EXTRACT_UL);
            WaterHelper.AddLiquid(bottle, "nightmare_extract", EXTRACT_UL);
            AudioHelper.InitPlasticContainer(bottle);
            Give(bottle);
            Give(PreBuildChemHelper.CreateAcidBottle());
            Give(PreBuildChemHelper.CreateBaseBottle());
        }

        public static void SpawnPremixed()
        {
            GameItem bottle = DirectoryMaster.Item("med_bottle_red", true);
            WaterHelper.AddLiquid(bottle, "dream_cap_extract", EXTRACT_UL);
            WaterHelper.AddLiquid(bottle, "nightmare_extract", EXTRACT_UL);
            // 2% of the final volume: acid / (120 mL + acid) = 0.02
            WaterHelper.AddLiquid(bottle, "acid", 2449);
            AudioHelper.InitPlasticContainer(bottle);
            Give(bottle);
        }

        public static void SpawnHandbook()
        {
            Give(DirectoryMaster.Item(GuideBook.ITEM_ID, true));
        }

        public static void SpawnFormulaNote()
        {
            Give(DirectoryMaster.Item(Notes.ToxinFormula.ItemId, true));
        }

        private static void Give(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            ModHelper.SetItemOwnerShip(item, true);
            ModHelper.MoveItemToInventory(item);
        }
    }

    public static class Text
    {
        public static string Get(string key, params object[] args)
        {
            return ModHelper.GetLocalized(DreamToxinMod.MOD_ID, key, args);
        }
    }

    public static class Log
    {
        public static void Info(string message)
        {
            UnityEngine.Debug.Log("[VanillaChemExt] " + message);
        }

        public static void Error(string context, Exception e)
        {
            UnityEngine.Debug.LogError("[VanillaChemExt] " + context + ": " + e);
        }
    }
}