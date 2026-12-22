// Reloading press: a 2x3 machine (art/explosives/draw_reloading_press.py) that presses vanilla ammunition out of
// nitrocellulose propellant, matching-caliber vanilla projectiles and casings, plus TNT (for AP / 25mm grenades)
// or depleted uranium U-238 (for the dedicated Depleted Uranium variant of each caliber).
// Window layout (preserving original inventory order [0]Powder, [1]Container, [2]Output for save compatibility,
// followed by [3]Projectiles and [4]Casings):
//   nitrocellulose grid (6x6) | liquid container slot | output grid (8x6) | projectiles (4x4) | casings (4x4) | control
// Every round pressed on this machine is tagged Military-Grade (+15% value); the Depleted Uranium variant adds
// +35% more (+50% total over the AP base price) with a uranium-green tinted sprite.
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace VanillaChemExt
{
    public static class ReloadingPress
    {
        public const string ITEM_ID = "vce_reloading_press";
        public const string SPRITE = "vce_reloading_press";
        public const long VALUE = 300;

        // Grid sizes (Powder and Output sizes are preserved for existing-save compatibility).
        public const int OUTPUT_WIDTH = 8;
        public const int OUTPUT_HEIGHT = 6;
        public const int POWDER_WIDTH = 6;
        public const int POWDER_HEIGHT = 6;
        public const int COMP_WIDTH = 4;
        public const int COMP_HEIGHT = 4;
        public const int HOPPER_CAPACITY = 3000;

        // Value markups (% of vanilla base price).
        public const int MILITARY_MARKUP_PERCENT = 15;
        public const int DU_MARKUP_PERCENT = 35;

        // Machine state tags (saved with the machine).
        public const string CALIBER_TAG = "VCE_PRESS_CALIBER_INT"; // 0 = .22, 1 = 10mm, 2 = 12ga, 3 = 25mm
        public const string TYPE_TAG = "VCE_PRESS_TYPE_INT"; // index into Rounds[caliber]
        public const string POWDER_TAG = "VCE_PRESS_POWDER_INT"; // propellant in the hopper
        public const string COUNT_TAG = "VCE_PRESS_COUNT_INT"; // index into Counts: rounds per press

        // Pressed ammo tags (saved with each finished round).
        public const string MILITARY_AMMO_TAG = "VCE_MILITARY_AMMO_TAG";
        public const string DU_AMMO_TAG = "VCE_DU_AMMO_TAG";

        // Rounds per press of the button; stops early when materials or output room run out.
        private static readonly int[] Counts = { 1, 5, 10 };

        // Uranium-green tint applied to Depleted Uranium rounds.
        private static readonly Color DU_TINT = new Color(0.38f, 0.96f, 0.42f, 1f);

        // Cache of resolved vanilla sprites keyed by atlas|spritePath.
        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        // The sound of one press of the button: vanilla's pistol magazine click (AudioHelper.MOD_PISTOL_RELOAD).
        public const string PRESS_SOUND = "pistol_reload";

        private static readonly string[] SoundCandidates =
        {
            "pistol_reload", "pistol_reload_light", "smg_reload", "cocking2-1", "cocking2-2", "modding1", "modding2",
            "shotgun_pump", "shotgun_cock",
        };

        private class Round
        {
            public int Caliber; // vanilla AmmoPressHelper caliber int: 22, 10, 12, 25
            public string ItemId; // underlying vanilla ammo ID
            public string NameKey; // vanilla item name key (used when CustomNameKey is null)
            public string CustomNameKey; // mod localization key for DU variant display & item name
            public string TypeKey; // button label key for the ammo variant
            public int Powder; // nitrocellulose hopper units
            public int TntUl; // required TNT in uL (0 = none)
            public int DuUl; // required U-238 in uL (0 = none; >0 marks a DU variant)

            public bool IsDu
            {
                get { return DuUl > 0; }
            }

            public Round(int caliber, string itemId, string nameKey, string customNameKey, string typeKey,
                int powder, int tntUl, int duUl)
            {
                Caliber = caliber;
                ItemId = itemId;
                NameKey = nameKey;
                CustomNameKey = customNameKey;
                TypeKey = typeKey;
                Powder = powder;
                TntUl = tntUl;
                DuUl = duUl;
            }
        }

        // [caliberIndex][typeIndex]
        private static readonly Round[][] Rounds =
        {
            // 0: .22 SR (vanilla base prices 14 / 20 / 26; DU uses AP template 26 -> +50% = 39)
            new Round[]
            {
                new Round(22, "small_pistol_ammo_nl", "item_small_pistol_ammo_nl_name", null, "reloading_press_type_0",
                    10, 0, 0),
                new Round(22, "small_pistol_ammo", "item_small_pistol_ammo_name", null, "reloading_press_type_1", 14, 0,
                    0),
                new Round(22, "small_pistol_ammo_p", "item_small_pistol_ammo_p_name", null, "reloading_press_type_2",
                    18, 2000, 0),
                new Round(22, "small_pistol_ammo_p", "item_small_pistol_ammo_p_name", "reloading_press_du_22",
                    "reloading_press_type_4", 18, 0, 5000),
            },
            // 1: 10mm (vanilla base prices 24 / 30 / 36; DU uses AP template 36 -> +50% = 54)
            new Round[]
            {
                new Round(10, "heavy_pistol_ammo_nl", "item_heavy_pistol_ammo_nl_name", null, "reloading_press_type_0",
                    16, 0, 0),
                new Round(10, "heavy_pistol_ammo", "item_heavy_pistol_ammo_name", null, "reloading_press_type_1", 20, 0,
                    0),
                new Round(10, "heavy_pistol_ammo_p", "item_heavy_pistol_ammo_p_name", null, "reloading_press_type_2",
                    24, 3000, 0),
                new Round(10, "heavy_pistol_ammo_p", "item_heavy_pistol_ammo_p_name", "reloading_press_du_10",
                    "reloading_press_type_4", 24, 0, 8000),
            },
            // 2: 12 Gauge (vanilla base prices 34 / 40 / 46; DU uses AP template 46 -> +50% = 69)
            new Round[]
            {
                new Round(12, "shotgun_ammo_nl", "item_shotgun_ammo_nl_name", null, "reloading_press_type_0", 22, 0, 0),
                new Round(12, "shotgun_ammo", "item_shotgun_ammo_name", null, "reloading_press_type_1", 26, 0, 0),
                new Round(12, "shotgun_ammo_p", "item_shotgun_ammo_p_name", null, "reloading_press_type_2", 30, 4000,
                    0),
                new Round(12, "shotgun_ammo_p", "item_shotgun_ammo_p_name", "reloading_press_du_12",
                    "reloading_press_type_4", 30, 0, 10000),
            },
            // 3: 25mm Grenades (vanilla base prices 60 / 80 / 100 / 120; TNT scales 4 / 8 / 12 / 16 mL; DU uses AP template 100 -> +50% = 150)
            new Round[]
            {
                new Round(25, "grenade_ammo_nl", "item_grenade_ammo_nl_name", null, "reloading_press_type_0", 36, 4000,
                    0),
                new Round(25, "grenade_ammo", "item_grenade_ammo_name", null, "reloading_press_type_1", 48, 8000, 0),
                new Round(25, "grenade_ammo_p", "item_grenade_ammo_p_name", null, "reloading_press_type_2", 60, 12000,
                    0),
                new Round(25, "grenade_ammo_s", "item_grenade_ammo_s_name", null, "reloading_press_type_3", 72, 16000,
                    0),
                new Round(25, "grenade_ammo_p", "item_grenade_ammo_p_name", "reloading_press_du_25",
                    "reloading_press_type_4", 60, 0, 20000),
            },
        };

        private static readonly string[] CaliberKeys =
        {
            "reloading_press_caliber_small",
            "reloading_press_caliber_heavy",
            "reloading_press_caliber_12ga",
            "reloading_press_caliber_25mm",
        };

        private class Ui
        {
            public GameGridInventory Powder;
            public GameSlotInventory Container;
            public GameGridInventory Output;
            public GameGridInventory Projectiles;
            public GameGridInventory Casings;
            public MachineryButton Caliber;
            public MachineryButton Type;
            public MachineryButton Count;
            public MachineryText Target;
            public MachineryText Status;
        }

        // Set while the press puts a round in the output, which refuses anything put in by hand.
        private static bool pressing;

        public static void Enable()
        {
            ModHook.OnGameLoadedLate += RestoreAmmoVisuals;
            ModHook.OnCreateTooltipLate += OnCreateTooltip;
            try
            {
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Reloading press: spawn one", SpawnOne,
                    false);
                foreach (string sound in SoundCandidates)
                {
                    string name = sound;
                    ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Press sound: " + name,
                        delegate { PlaySound(name); }, false);
                }
            }
            catch (Exception e)
            {
                Log.Error("reloading press debug function registration failed", e);
            }
        }

        public static void Disable()
        {
            ModHook.OnGameLoadedLate -= RestoreAmmoVisuals;
            ModHook.OnCreateTooltipLate -= OnCreateTooltip;
        }

        public static bool IsReloadingPress(GameItem item)
        {
            return item != null && item.identifier == ITEM_ID;
        }

        public static void AddItems(ModItemDirectory directory)
        {
            directory.Add(ITEM_ID, Create);
        }

        public static GameItem Create()
        {
            Ui ui = new Ui();
            ui.Powder = new GameGridInventory(POWDER_WIDTH, POWDER_HEIGHT);
            ui.Container = new GameSlotInventory();
            ui.Output = new GameGridInventory(OUTPUT_WIDTH, OUTPUT_HEIGHT);
            ui.Projectiles = new GameGridInventory(COMP_WIDTH, COMP_HEIGHT);
            ui.Casings = new GameGridInventory(COMP_WIDTH, COMP_HEIGHT);
            ui.Caliber = new MachineryButton("");
            ui.Type = new MachineryButton("");
            ui.Count = new MachineryButton("");
            ui.Target = new MachineryText("", 6, HorizontalAlignmentOptions.Center, false);
            ui.Status = new MachineryText("", 6, HorizontalAlignmentOptions.Center, false);
            MachineryButton press = new MachineryButton(Text.Get("reloading_press_btn_press"));
            ui.Caliber.SetSize(75);
            ui.Type.SetSize(75);
            ui.Count.SetSize(75);
            MachineryStack control =
                MachineryStack.Vertical(ui.Caliber, ui.Type, ui.Count, ui.Target, ui.Status, press);
            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(Text.Get("reloading_press_label_powder"), ui.Powder, "powder", true),
                MachineHelper.Panel(Text.Get("reloading_press_label_container"), ui.Container, "container", true),
                MachineHelper.Panel(Text.Get("reloading_press_label_output"), ui.Output, "output", true),
                MachineHelper.Panel(Text.Get("reloading_press_label_projectile"), ui.Projectiles, "projectile", true),
                MachineHelper.Panel(Text.Get("reloading_press_label_casing"), ui.Casings, "casing", true),
                MachineHelper.Panel(Text.Get("reloading_press_label_control"), control, "control", true));

            GameItem machine = ItemDirectory.CreateEmptyItem(ITEM_ID).SetContentWindow(window);
            try
            {
                machine.name = Text.Get("reloading_press_name");
                machine.shortDescription = Text.Get("reloading_press_desc").Replace("\\n", "\n");
                machine.flavorText = "";
                machine.unitValue = VALUE;
                machine.SetGameItemType("MACHINE");
                machine.EnableTag("CONTAINER_TAG", false);
                AudioHelper.InitMetalMachine(machine);
                BeerSprites.Apply(machine, SPRITE);

                ui.Powder.mayInventoryAddItemFunc = (GameItem item, GameInventory _) =>
                    GeneralHelper.IsItemOwned(item) && Nitrocellulose.IsNitrocellulose(item);
                ui.Container.mayInventoryAddItemFunc = (GameItem item, GameInventory _) =>
                    GeneralHelper.IsItemOwned(item) && item.IsTag("LIQUID_CONTAINER_TAG");
                ui.Container.SetBackgroundFadeSprite("Items/water_container4", "xl");
                ui.Container.slotPriorityFunc = (GameItem _, GameInventory __, SlotMarker ___) => 4;
                ui.Output.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => pressing;
                ui.Projectiles.mayInventoryAddItemFunc = (GameItem item, GameInventory _) =>
                    GeneralHelper.IsItemOwned(item) &&
                    AmmoPressHelper.MayEnterGrid(item, AmmoPressHelper.KIND_PROJECTILE);
                ui.Casings.mayInventoryAddItemFunc = (GameItem item, GameInventory _) =>
                    GeneralHelper.IsItemOwned(item) && AmmoPressHelper.MayEnterGrid(item, AmmoPressHelper.KIND_CASING);

                ui.Caliber.SetCallback(delegate
                {
                    int nextCal = (Clamp(GetInt(machine, CALIBER_TAG), Rounds.Length - 1) + 1) % Rounds.Length;
                    SetInt(machine, CALIBER_TAG, nextCal);
                    int maxType = Rounds[nextCal].Length - 1;
                    if (GetInt(machine, TYPE_TAG) > maxType)
                    {
                        SetInt(machine, TYPE_TAG, maxType);
                    }

                    Refresh(machine, ui);
                });
                ui.Type.SetCallback(delegate
                {
                    int cal = Clamp(GetInt(machine, CALIBER_TAG), Rounds.Length - 1);
                    int count = Rounds[cal].Length;
                    SetInt(machine, TYPE_TAG, (Clamp(GetInt(machine, TYPE_TAG), count - 1) + 1) % count);
                    Refresh(machine, ui);
                });
                ui.Count.SetCallback(delegate
                {
                    SetInt(machine, COUNT_TAG,
                        (Clamp(GetInt(machine, COUNT_TAG), Counts.Length - 1) + 1) % Counts.Length);
                    Refresh(machine, ui);
                });
                press.SetCallback(delegate
                {
                    Press(machine, ui);
                    Refresh(machine, ui);
                });
                // Every second: tip waiting nitrocellulose into the hopper, then bring the labels up to date.
                machine.onOneSecondItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker marker)
                {
                    try
                    {
                        LoadHopper(machine, ui);
                        Refresh(machine, ui);
                    }
                    catch (Exception e)
                    {
                        Log.Error("reloading press tick failed", e);
                    }
                };
                SetIntIfMissing(machine, CALIBER_TAG, 1);
                SetIntIfMissing(machine, TYPE_TAG, 1);
                Refresh(machine, ui);
                ModHelper.SetSource(machine, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + ITEM_ID + " failed", e);
            }

            return machine;
        }

        // ---- state ----------------------------------------------------------------------------------------------------------

        private static int GetInt(GameItem item, string tag)
        {
            return item.state != null && item.state.IsTag(tag) ? item.state.GetTag(tag).GetInt() : 0;
        }

        private static void SetInt(GameItem item, string tag, int value)
        {
            item.ModifyTag(tag, delegate(TagState state) { state.Enable().SetInt(value); }, true);
        }

        private static void SetIntIfMissing(GameItem item, string tag, int value)
        {
            if (item.state == null || !item.state.IsTag(tag))
            {
                SetInt(item, tag, value);
            }
        }

        private static int Clamp(int value, int max)
        {
            return Math.Max(0, Math.Min(max, value));
        }

        private static Round Selected(GameItem machine)
        {
            int cal = Clamp(GetInt(machine, CALIBER_TAG), Rounds.Length - 1);
            int type = Clamp(GetInt(machine, TYPE_TAG), Rounds[cal].Length - 1);
            return Rounds[cal][type];
        }

        // ---- components, hopper and pressing --------------------------------------------------------------------------------

        // Prefers an exact ammo-ID projectile match when present, and falls back to any projectile of the same caliber.
        private static GameItem FindProjectile(Ui ui, Round round)
        {
            if (ui == null || ui.Projectiles == null)
            {
                return null;
            }

            GameItem fallback = null;
            foreach (GameItem item in ui.Projectiles.childItems)
            {
                if (item == null || !AmmoPressHelper.IsComponent(item, AmmoPressHelper.KIND_PROJECTILE))
                {
                    continue;
                }

                if (AmmoPressHelper.GetUsesLeft(item) <= 0)
                {
                    continue;
                }

                if (AmmoPressHelper.GetCaliber(item) != round.Caliber)
                {
                    continue;
                }

                string ammoId = item.ReadTagString(AmmoPressHelper.PROJECTILE_AMMO_ID_STRING);
                if (!round.IsDu && ammoId == round.ItemId)
                {
                    return item;
                }

                if (fallback == null)
                {
                    fallback = item;
                }
            }

            return fallback;
        }

        private static GameItem FindCasing(Ui ui, Round round)
        {
            if (ui == null || ui.Casings == null)
            {
                return null;
            }

            foreach (GameItem item in ui.Casings.childItems)
            {
                if (item == null || !AmmoPressHelper.IsComponent(item, AmmoPressHelper.KIND_CASING))
                {
                    continue;
                }

                if (AmmoPressHelper.GetUsesLeft(item) <= 0)
                {
                    continue;
                }

                if (AmmoPressHelper.GetCaliber(item) == round.Caliber)
                {
                    return item;
                }
            }

            return null;
        }

        private static void ConsumeComponentUse(GameItem comp)
        {
            if (comp == null)
            {
                return;
            }

            int uses = AmmoPressHelper.GetUsesLeft(comp);
            if (AmmoPressHelper.IsSingleComponent(comp) || uses <= 1)
            {
                comp.Destroy();
                return;
            }

            comp.ModifyTag("CURRENT_USE_COUNT_INT", delegate(TagState st) { st.Enable().SetInt(uses - 1); }, true);
            AmmoPressHelper.RefreshComponentValue(comp);
            comp.ValidateShapeState();
        }

        // Every piece in the grid that still fits in the hopper goes in; the rest wait for room.
        private static void LoadHopper(GameItem machine, Ui ui)
        {
            int powder = GetInt(machine, POWDER_TAG);
            bool changed = false;
            foreach (GameItem piece in new List<GameItem>(ui.Powder.childItems))
            {
                if (piece == null || !Nitrocellulose.IsNitrocellulose(piece))
                {
                    continue;
                }

                int add = Nitrocellulose.PowderOf(piece);
                if (add <= 0 || powder + add > HOPPER_CAPACITY)
                {
                    continue;
                }

                powder += add;
                piece.Destroy();
                changed = true;
            }

            if (changed)
            {
                SetInt(machine, POWDER_TAG, powder);
            }
        }

        // Why the selected round cannot be pressed now, or null.
        private static string Blocker(GameItem machine, Ui ui, Round round)
        {
            if (GetInt(machine, POWDER_TAG) < round.Powder)
            {
                return "reloading_press_status_no_powder";
            }

            if (FindProjectile(ui, round) == null)
            {
                return "reloading_press_status_no_projectile";
            }

            if (FindCasing(ui, round) == null)
            {
                return "reloading_press_status_no_casing";
            }

            GameItem container = ui.Container.childItem;
            if (round.TntUl > 0 && (container == null || IaLiquids.Get(container, FlavorChemistry.TNT) < round.TntUl))
            {
                return "reloading_press_status_no_tnt";
            }

            if (round.DuUl > 0 && (container == null || IaLiquids.Get(container, IsotopeSeparator.U238) < round.DuUl))
            {
                return "reloading_press_status_no_du";
            }

            return null;
        }

        private static int CountOf(GameItem machine)
        {
            return Counts[Clamp(GetInt(machine, COUNT_TAG), Counts.Length - 1)];
        }

        // Presses up to the selected count of rounds, one at a time, stopping at the first one that cannot be made.
        private static void Press(GameItem machine, Ui ui)
        {
            try
            {
                Round round = Selected(machine);
                int wanted = CountOf(machine);
                int made = 0;
                bool full = false;
                bool usedLiquid = false;
                while (made < wanted && Blocker(machine, ui, round) == null)
                {
                    bool roundUsedLiquid;
                    if (!PressOne(machine, ui, round, out roundUsedLiquid))
                    {
                        full = true;
                        break;
                    }

                    if (roundUsedLiquid)
                    {
                        usedLiquid = true;
                    }

                    made++;
                }

                if (made > 0)
                {
                    PlaySound(PRESS_SOUND);
                    GameItem container = ui.Container.childItem;
                    if (usedLiquid && container != null)
                    {
                        WaterFeatureHelper.OnLiquidContainerPourOutOf(container);
                        SpriteHelper.UpdateWaterContainerSprite(container);
                    }
                }

                if (full)
                {
                    Notify(Text.Get("reloading_press_status_full"));
                }
                else if (made > 0 && made < wanted)
                {
                    Notify(Text.Get("reloading_press_made_some", made, wanted));
                }
            }
            catch (Exception e)
            {
                Log.Error("reloading press failed", e);
            }
        }

        // One round into the output; false if the output has no room for it (nothing is used up then).
        private static bool PressOne(GameItem machine, Ui ui, Round round, out bool usedLiquid)
        {
            usedLiquid = false;
            GameItem proj = FindProjectile(ui, round);
            GameItem casing = FindCasing(ui, round);
            if (proj == null || casing == null)
            {
                return false;
            }

            GameItem container = ui.Container.childItem;
            if (round.TntUl > 0 && (container == null || IaLiquids.Get(container, FlavorChemistry.TNT) < round.TntUl))
            {
                return false;
            }

            if (round.DuUl > 0 && (container == null || IaLiquids.Get(container, IsotopeSeparator.U238) < round.DuUl))
            {
                return false;
            }

            GameItem made = DirectoryMaster.Item(round.ItemId, true);
            if (made == null)
            {
                return false;
            }

            ModHelper.SetItemOwnerShip(made, true);
            ApplyPressedBonuses(made, round);

            pressing = true;
            bool placed;
            try
            {
                placed = ItemPlacement.TryPut(ui.Output, made);
            }
            finally
            {
                pressing = false;
            }

            if (!placed)
            {
                made.Destroy();
                return false;
            }

            SetInt(machine, POWDER_TAG, GetInt(machine, POWDER_TAG) - round.Powder);
            ConsumeComponentUse(proj);
            ConsumeComponentUse(casing);
            if (round.TntUl > 0)
            {
                IaLiquids.Set(container, FlavorChemistry.TNT,
                    IaLiquids.Get(container, FlavorChemistry.TNT) - round.TntUl);
                usedLiquid = true;
            }

            if (round.DuUl > 0)
            {
                IaLiquids.Set(container, IsotopeSeparator.U238,
                    IaLiquids.Get(container, IsotopeSeparator.U238) - round.DuUl);
                usedLiquid = true;
            }

            return true;
        }

        private static void ApplyPressedBonuses(GameItem made, Round round)
        {
            long baseValue = made.unitValue;
            int totalPct = MILITARY_MARKUP_PERCENT + (round.IsDu ? DU_MARKUP_PERCENT : 0);
            made.unitValue = baseValue + (long)Math.Round(baseValue * totalPct / 100.0);
            made.EnableTag(MILITARY_AMMO_TAG, true);
            if (round.IsDu)
            {
                made.EnableTag(DU_AMMO_TAG, true);
                made.name = round.CustomNameKey != null
                    ? Text.Get(round.CustomNameKey)
                    : Text.Get("reloading_press_du_name", made.name);
                AttachDuSpriteModifier(made);
            }

            made.ValidateShapeState();
        }

        private static void AttachDuSpriteModifier(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            item.getItemSpriteModifierForItemFunc = delegate(GameItem self)
            {
                Sprite sp = ResolveBaseSprite(self);
                if (sp == null)
                {
                    return null;
                }

                return new List<ItemSpriteModifier>
                {
                    new ItemSpriteModifier(sp, Vector2.zero, 0, false, 1, false, DU_TINT)
                };
            };
        }

        private static Sprite ResolveBaseSprite(GameItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.spritePath))
            {
                return null;
            }

            string key = (item.spriteAtlasPath ?? "") + "|" + item.spritePath;
            Sprite cached;
            if (spriteCache.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            Sprite sp = null;
            if (CustomUIManager.Instance != null)
            {
                sp = CustomUIManager.Instance.GetSprite(item.spritePath, true);
            }

            if (sp == null && !string.IsNullOrEmpty(item.spriteAtlasPath))
            {
                Sprite[] atlas = Resources.LoadAll<Sprite>(item.spriteAtlasPath);
                if (atlas != null)
                {
                    for (int i = 0; i < atlas.Length; i++)
                    {
                        if (atlas[i] != null && atlas[i].name == item.spritePath)
                        {
                            sp = atlas[i];
                            break;
                        }
                    }
                }
            }

            if (sp != null)
            {
                spriteCache[key] = sp;
            }

            return sp;
        }

        public static void RestoreAmmoVisuals()
        {
            try
            {
                if (EmporiumEntry.Instance == null)
                {
                    return;
                }

                foreach (GameItem item in EmporiumEntry.Instance.GetAllItems())
                {
                    if (item == null)
                    {
                        continue;
                    }

                    if (item.IsTag(DU_AMMO_TAG))
                    {
                        AttachDuSpriteModifier(item);
                    }
                    else if (IsReloadingPress(item))
                    {
                        item.shortDescription = Text.Get("reloading_press_desc").Replace("\\n", "\n");
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("reloading press restore DU visuals failed", e);
            }
        }

        public static void OnCreateTooltip(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || item == null)
                {
                    return;
                }

                if (item.IsTag(MILITARY_AMMO_TAG))
                {
                    builder.AddLine(Text.Get("reloading_press_tooltip_military", MILITARY_MARKUP_PERCENT), true,
                        RenderHandler.ColorPalette.LightYellow);
                }

                if (item.IsTag(DU_AMMO_TAG))
                {
                    builder.AddLine(Text.Get("reloading_press_tooltip_du", DU_MARKUP_PERCENT), true,
                        RenderHandler.ColorPalette.LightGreen);
                }
            }
            catch (Exception e)
            {
                Log.Error("reloading press tooltip failed", e);
            }
        }

        private static void Refresh(GameItem machine, Ui ui)
        {
            try
            {
                int cal = Clamp(GetInt(machine, CALIBER_TAG), Rounds.Length - 1);
                int type = Clamp(GetInt(machine, TYPE_TAG), Rounds[cal].Length - 1);
                Round round = Rounds[cal][type];
                ui.Caliber.SetText(Text.Get(CaliberKeys[cal]));
                ui.Type.SetText(Text.Get(round.TypeKey));
                ui.Count.SetText(Text.Get("reloading_press_count", CountOf(machine)));

                string cost;
                if (round.TntUl > 0 && round.DuUl > 0)
                {
                    cost = Text.Get("reloading_press_cost_tnt_du", round.Powder, round.TntUl / 1000, round.DuUl / 1000);
                }
                else if (round.TntUl > 0)
                {
                    cost = Text.Get("reloading_press_cost_tnt", round.Powder, round.TntUl / 1000);
                }
                else if (round.DuUl > 0)
                {
                    cost = Text.Get("reloading_press_cost_du", round.Powder, round.DuUl / 1000);
                }
                else
                {
                    cost = Text.Get("reloading_press_cost", round.Powder);
                }

                string targetName = round.CustomNameKey != null
                    ? Text.Get(round.CustomNameKey)
                    : LocHelper.GetLocalizedItem(round.NameKey);
                ui.Target.SetText(targetName + "\n" + cost);
                string blocker = Blocker(machine, ui, round);
                ui.Status.SetText(Text.Get("reloading_press_hopper", GetInt(machine, POWDER_TAG), HOPPER_CAPACITY)
                                  + "\n" + Text.Get(blocker ?? "reloading_press_status_ready"));
            }
            catch (Exception e)
            {
                Log.Error("reloading press refresh failed", e);
            }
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
            catch (Exception e)
            {
                Log.Error("reloading press sound " + sound + " failed", e);
            }
        }

        private static void Notify(string text)
        {
            if (StoreUIManager.Instance != null)
            {
                StoreUIManager.Instance.Notify(text, "default");
            }
        }

        private static void SpawnOne()
        {
            try
            {
                GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, DirectoryMaster.Item(ITEM_ID, true));
            }
            catch (Exception e)
            {
                Log.Error("reloading press debug spawn failed", e);
            }
        }
    }
}