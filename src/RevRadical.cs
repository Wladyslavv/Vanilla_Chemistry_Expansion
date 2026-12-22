// Revolutionary Radical / Primo Durruti visitor, phone contact (51904), starter & uranium supply visits,
// and first-uranium-enrichment milestone visit. Modeled on vanilla Odin (wanted4) & CartelSupply.
// Written for C# 5 (see DreamToxinMod.cs).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VanillaChemExt
{
    public static class RevRadicalCard
    {
        public const string ITEM_ID = "vce_card_rev_radical";
        public const string BOOK_ID = "vce_card_rev_radical";
        public const string SPRITE = "vce_card_rev_radical";
        public const long PHONE_NUMBER = 51904L;

        public static void Register()
        {
            try
            {
                PaperBookData book = PaperStarters.NewBook("blank", BOOK_ID, Text.Get("rev_radical_card_name"));
                book.designWidth = 139f;
                book.designHeight = 87f;
                book.width = 556f;
                book.height = 348f;
                book.background = SPRITE;
                book.chrome = PaperStarters.DefaultChrome(new Vector2(139f, 87f), 2f, true, false, false, false);
                book.pages.Clear();
                PaperPageData page = new PaperPageData();
                page.name = Text.Get("rev_radical_card_name");
                book.pages.Add(page);
                book.item = null;
                ModHelper.RegisterPaperBook(DreamToxinMod.MOD_ID, book);
            }
            catch (Exception e)
            {
                Log.Error("registering rev radical phone card failed", e);
            }
        }

        public static GameItem CreateItem()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(ITEM_ID);
            try
            {
                item.name = Text.Get("rev_radical_card_name");
                item.flavorText = Text.Get("rev_radical_card_flavor");
                item.SetSpriteAndShape("Items/items_misc", "card_rev");
                BeerSprites.Apply(item, SPRITE);
                item.unitValue = 0L;
                item.canActivateSlotItemFunc = (GameItem a, GameInventory b, SlotMarker c) => true;
                item.mayActivateSlotItemFunc = (GameItem a, GameInventory b, SlotMarker c) => true;
                item.SetGameItemType("DOCUMENT");
                AudioHelper.InitCartonCard(item);
                item.EnableTag("IMPORTANT_TAG", false);
                item.onActivateSlotItemFunc = delegate(GameItem a, GameInventory b, SlotMarker c)
                {
                    ModHelper.OpenPaper(DreamToxinMod.MOD_ID, BOOK_ID);
                };
                ModHelper.SetSource(item, DreamToxinMod.MOD_ID, DreamToxinMod.MOD_NAME);
            }
            catch (Exception e)
            {
                Log.Error("create " + ITEM_ID + " failed", e);
            }

            return item;
        }

        public static void GiveFreeItem(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            try
            {
                GeneralHelper.SetItemOwned(item, true);
                EmporiumEntry shop = EmporiumEntry.Instance;
                if (shop != null && GraphUtils.TryAcceptAllMid(shop.frontInvinvElement, item) == 0)
                {
                    return;
                }

                if (shop != null && GraphUtils.TryAcceptAllMid(shop.backInvinvElement, item) == 0)
                {
                    return;
                }

                if (shop != null)
                {
                    GraphUtils.EmporiumTryAdd(shop.invElement, item);
                }
            }
            catch (Exception e)
            {
                Log.Error("giving rev radical free item failed", e);
            }
        }

        public static void PlaceOnOuterCounter()
        {
            GiveFreeItem(DirectoryMaster.Item(ITEM_ID, true));
        }
    }

    public static class RevRadical
    {
        public const string INTRO_CLIENT_ID = "vce_rev_radical_intro";
        public const string SUPPLY_CLIENT_ID = "vce_rev_radical_supply";
        public const string ENRICHED_CLIENT_ID = "vce_rev_radical_enriched";
        public const string GUN_CLIENT_ID = "vce_rev_radical_gun";
        public const string GUN_DONE_KEY = "rev_radical_gun_done";
        public const string GUN_QUEUED_AFTER_KEY = "rev_radical_gun_queued_after";
        public const string IMP_CLIENT_ID = "vce_rev_radical_imp";
        public const string IMP_DONE_KEY = "rev_radical_imp_done";
        public const string IMP_QUEUED_AFTER_KEY = "rev_radical_imp_queued_after";
        public const string THERMO_CLIENT_ID = "vce_rev_radical_thermo";
        public const string THERMO_DONE_KEY = "rev_radical_thermo_done";
        public const string THERMO_QUEUED_AFTER_KEY = "rev_radical_thermo_queued_after";
        public const string FINALE_CHOICE_KEY = "rev_radical_finale_choice";
        public const string FINALE_ENDING_DONE_KEY = "rev_radical_ending_done";
        public const string ENDING_VIVE_LA_REV = "vce_vive_la_rev";
        public const string TEST_CHAIN_FLAG_KEY = "nuclear_chain_test_kit";
        public const string TEST_HMX_FLAG_KEY = "hmx_test_kit";
        public const string TEST_CUSTOMERS_FLAG_KEY = "nuclear_chain_test_customers";
        public const int FINALE_PAYMENT = 50000;
        public const string CRIME_NUCLEAR_TESTING = "NUCLEAR_TESTING";

        public const int CRIME_MAX_PER_RUN = 1000;

        // Reference outputs that hit the 1000 cap: 100 mL enriched uranium (10/mL), 20 mL bred plutonium (50/mL).
        public const double ENRICH_FULL_ML = 100.0;
        public const double BREED_FULL_ML = 20.0;
        public const string ODIN_WARN_CLIENT_ID = "vce_odin_radical_warning";
        public const string ENRICH_COUNT_KEY = "rev_radical_enrich_count";
        public const string ODIN_WARN_PENDING_KEY = "rev_radical_odin_warn_pending";
        public const string ODIN_WARN_DONE_KEY = "rev_radical_odin_warn_done";
        public const string PORTRAIT_SPRITE = "vce_portrait_rev_radical";
        public const string DIALOG_ID = "VceRevRadicalPhone";
        public const string PHONE_LOC_ID = "vce_rev_radical_phone";

        public const string STATE_KEY = "rev_radical_state";
        public const string PENDING_VISIT_KEY = "rev_radical_pending_visit";
        public const string STARTER_GIVEN_KEY = "rev_radical_starter_given";
        public const string ENRICHED_DONE_KEY = "rev_radical_enriched_done";
        public const string NAMED_KEY = "rev_radical_named_durruti";

        public const int REQ_REV_REP = 80;
        public const int REQ_NET_WORTH = 50000;
        public const int BOUNTY = 750;
        public const int SUPPLY_ORE_COUNT = 6;
        public const int PHONE_COOLDOWN_DAYS = 3;

        private const string STATE_NONE = "0";
        private const string STATE_VISITED = "1";
        private const string STATE_REPORTED = "2";

        private const string VISIT_NONE = "";
        private const string VISIT_STARTER = "starter";
        private const string VISIT_SUPPLY = "supply";
        private const string VISIT_ENRICHED = "enriched";
        private const string VISIT_GUN = "gun";
        private const string VISIT_IMP = "imp";
        private const string VISIT_THERMO = "thermo";

        public static void Enable()
        {
            PhoneClientList.DialogFuncs[DIALOG_ID] = PhoneDialog;
            ModHook.OnGenerateCustomerNormal += OnGenerateCustomers;
            ModHook.OnGameLoadedLate += SyncPhoneContact;
            ModHook.OnGameLoadedLate += CheckTestChainOnLoad;
            ModHook.OnWakingUpLate += SyncPhoneContact;
            ModHook.OnWakingUpLate += NuclearPanic.LogMorningStatus;
            try
            {
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Rev Radical: queue intro visit",
                    QueueIntroNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding",
                    "Rev Radical: queue starter + uranium visit", QueueStarterNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding",
                    "Rev Radical: queue Durruti milestone visit", QueueEnrichedNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding",
                    "Rev Radical: queue gun-type milestone visit", QueueGunNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding",
                    "Rev Radical: queue implosion milestone visit", QueueImplosionNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Rev Radical: queue thermo finale visit",
                    QueueThermoNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding",
                    "Rev Radical: trigger Vive la Revolution ending", TriggerEndingNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding", "Rev Radical: queue Odin warning visit",
                    QueueOdinWarningNow, false);
                ModHelper.AddDebugFunction(DreamToxinMod.MOD_ID, "Modding",
                    "Rev Radical: spawn phone card + enable line", SpawnCardNow, false);
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug registration failed", e);
            }
        }

        public static void Disable()
        {
            PhoneClientList.DialogFuncs.Remove(DIALOG_ID);
            ModHook.OnGenerateCustomerNormal -= OnGenerateCustomers;
            ModHook.OnGameLoadedLate -= SyncPhoneContact;
            ModHook.OnGameLoadedLate -= CheckTestChainOnLoad;
            ModHook.OnWakingUpLate -= SyncPhoneContact;
            ModHook.OnWakingUpLate -= NuclearPanic.LogMorningStatus;
        }

        public static void AddItems(ModItemDirectory directory)
        {
            directory.Add(RevRadicalCard.ITEM_ID, RevRadicalCard.CreateItem);
        }

        // ---- state helpers ----------------------------------------------------------------------------------------------

        private static string State()
        {
            string s = ModHelper.GetModData(DreamToxinMod.MOD_ID, STATE_KEY, STATE_NONE);
            return string.IsNullOrEmpty(s) ? STATE_NONE : s;
        }

        private static void SetState(string state)
        {
            ModHelper.SetModData(DreamToxinMod.MOD_ID, STATE_KEY, state);
        }

        private static bool IsReported()
        {
            return State() == STATE_REPORTED;
        }

        private static bool IsFlag(string key)
        {
            return ModHelper.GetModData(DreamToxinMod.MOD_ID, key, "0") == "1";
        }

        private static void SetFlag(string key)
        {
            ModHelper.SetModData(DreamToxinMod.MOD_ID, key, "1");
        }

        private static string PendingVisit()
        {
            return ModHelper.GetModData(DreamToxinMod.MOD_ID, PENDING_VISIT_KEY, VISIT_NONE) ?? VISIT_NONE;
        }

        private static void SetPendingVisit(string visit)
        {
            ModHelper.SetModData(DreamToxinMod.MOD_ID, PENDING_VISIT_KEY, visit ?? VISIT_NONE);
        }

        public static bool IsNamedDurruti()
        {
            return IsFlag(NAMED_KEY);
        }

        public static string DisplayName()
        {
            return Text.Get(IsNamedDurruti() ? "rev_radical_name_durruti" : "rev_radical_name");
        }

        private static bool PlayerHasAnyDeviceNote()
        {
            foreach (HandNote note in Notes.DeviceNotes)
            {
                if (note.PlayerOwnsOne())
                {
                    return true;
                }
            }

            return false;
        }

        public static bool MeetsIntroTrigger()
        {
            if (PlayerStore.Instance == null)
            {
                return false;
            }

            return StoreReputation.GetRevReputation() >= REQ_REV_REP
                   || PlayerStore.Instance.GetTotalEstimatedValue() >= REQ_NET_WORTH;
        }

        // Called once per night directly inside IsotopeSeparator.Enrich() when enriched U-235 is produced (zero polling).
        // Records Security Department "Nuclear Testing" crime scaled by output volume (capped at 1000), and triggers:
        // 1st enrichment -> Primo Durruti milestone visit tomorrow; 2nd enrichment -> Odin (or Rev Leader) warning tomorrow.
        public static void OnUraniumEnriched(double enrichedMl)
        {
            int crime = Math.Max(1,
                Math.Min(CRIME_MAX_PER_RUN, (int)Math.Round(enrichedMl / ENRICH_FULL_ML * CRIME_MAX_PER_RUN)));
            RecordNuclearTestingCrime(crime);

            int count = ModHelper.GetModDataInt(DreamToxinMod.MOD_ID, ENRICH_COUNT_KEY, 0);
            if (count == 0 && IsFlag(ENRICHED_DONE_KEY))
            {
                count = 1;
            }

            count++;
            ModHelper.SetModDataInt(DreamToxinMod.MOD_ID, ENRICH_COUNT_KEY, count);

            if (count == 1 && !IsFlag(ENRICHED_DONE_KEY) && !IsReported())
            {
                SetFlag(ENRICHED_DONE_KEY);
                SetPendingVisit(VISIT_ENRICHED);
                Log.Info("rev radical: 1st uranium enrichment detected; scheduling Primo Durruti visit tomorrow");
            }
            else if (count == 2 && !IsFlag(ODIN_WARN_DONE_KEY))
            {
                SetFlag(ODIN_WARN_DONE_KEY);
                SetFlag(ODIN_WARN_PENDING_KEY);
                Log.Info("rev radical: 2nd uranium enrichment detected; scheduling Odin warning visit tomorrow");
            }
        }

        // Called once per night directly inside IsotopeSeparator.Breed() when plutonium is bred (zero polling).
        public static void OnPlutoniumBred(double puMl)
        {
            int crime = Math.Max(1,
                Math.Min(CRIME_MAX_PER_RUN, (int)Math.Round(puMl / BREED_FULL_ML * CRIME_MAX_PER_RUN)));
            RecordNuclearTestingCrime(crime);
        }

        private static void RecordNuclearTestingCrime(int crimeAmount)
        {
            try
            {
                if (crimeAmount <= 0 || PlayerStore.Instance == null || PlayerStore.Instance.secData == null)
                {
                    return;
                }

                PlayerStore.Instance.secData.CommitCrime(CRIME_NUCLEAR_TESTING, crimeAmount);
                Log.Info("security: recorded " + CRIME_NUCLEAR_TESTING + " (+" + crimeAmount + " crime)");
            }
            catch (Exception e)
            {
                Log.Error("recording nuclear testing crime failed", e);
            }
        }

        // Called directly from AssemblyBench.Assemble() when a gun-type device with K > 1 is built (no polling).
        public static void OnGunDeviceAssembled()
        {
            if (IsFlag(GUN_DONE_KEY) || IsReported() || State() == STATE_NONE)
            {
                return;
            }

            SetFlag(GUN_DONE_KEY);
            // Don't overwrite a pending Durruti milestone; the gun visit then follows the day after.
            if (PendingVisit() == VISIT_ENRICHED)
            {
                SetFlag(GUN_QUEUED_AFTER_KEY);
            }
            else
            {
                SetPendingVisit(VISIT_GUN);
            }

            Log.Info("rev radical: first K>1 gun-type device assembled; scheduling visit tomorrow");
        }

        // Called directly from AssemblyBench.Assemble() when an implosion/boosted device with K > 1 is built (no polling).
        public static void OnImplosionDeviceAssembled()
        {
            if (IsFlag(IMP_DONE_KEY) || IsReported() || State() == STATE_NONE)
            {
                return;
            }

            SetFlag(IMP_DONE_KEY);
            string p = PendingVisit();
            if (p == VISIT_ENRICHED || p == VISIT_GUN)
            {
                SetFlag(IMP_QUEUED_AFTER_KEY);
            }
            else
            {
                SetPendingVisit(VISIT_IMP);
            }

            Log.Info("rev radical: first K>1 implosion device assembled; scheduling visit tomorrow");
        }

        // Called directly from AssemblyBench.Assemble() when a Teller-Ulam device with K > 1 and Yield > 1 Mt (1000 kt) is built.
        public static void OnThermoDeviceAssembled()
        {
            if (IsFlag(THERMO_DONE_KEY) || IsReported() || State() == STATE_NONE)
            {
                return;
            }

            SetFlag(THERMO_DONE_KEY);
            string p = PendingVisit();
            if (p == VISIT_ENRICHED || p == VISIT_GUN || p == VISIT_IMP)
            {
                SetFlag(THERMO_QUEUED_AFTER_KEY);
            }
            else
            {
                SetPendingVisit(VISIT_THERMO);
            }

            Log.Info("rev radical: >1 Mt Teller-Ulam device assembled; scheduling finale visit tomorrow");
        }

        // ---- phone contact (51904) --------------------------------------------------------------------------------------

        public static StorePhoneClient Contact()
        {
            StorePhoneClient contact;
            Dictionary<long, StorePhoneClient> book = PlayerStore.Instance != null
                ? PlayerStore.Instance.PhoneClientDict
                : null;
            return book != null && book.TryGetValue(RevRadicalCard.PHONE_NUMBER, out contact) ? contact : null;
        }

        public static void SyncPhoneContact()
        {
            try
            {
                if (PlayerStore.Instance == null || PlayerStore.Instance.PhoneClientDict == null)
                {
                    return;
                }

                StorePhoneClient contact = Contact();
                bool active = State() == STATE_VISITED;
                if (active)
                {
                    if (contact == null)
                    {
                        contact = new StorePhoneClient
                        {
                            displayName = DisplayName(),
                            locID = PHONE_LOC_ID,
                            dialogFuncId = DIALOG_ID,
                            cooldownDuration = PHONE_COOLDOWN_DAYS,
                            phoneClientType = StorePhoneClient.PhoneClientType.Supplier,
                            phoneState = StorePhoneClient.PhoneState.Regular,
                        };
                        PlayerStore.Instance.PhoneClientDict[RevRadicalCard.PHONE_NUMBER] = contact;
                    }
                    else
                    {
                        contact.displayName = DisplayName();
                        contact.locID = PHONE_LOC_ID;
                        contact.dialogFuncId = DIALOG_ID;
                        contact.cooldownDuration = PHONE_COOLDOWN_DAYS;
                        if (contact.phoneState == StorePhoneClient.PhoneState.NotResponding)
                        {
                            contact.phoneState = StorePhoneClient.PhoneState.Regular;
                        }
                    }
                }
                else if (contact != null)
                {
                    contact.phoneState = StorePhoneClient.PhoneState.NotResponding;
                }
            }
            catch (Exception e)
            {
                Log.Error("sync rev radical phone contact failed", e);
            }
        }

        private static Dialogue PhoneDialog(StorePhoneClient client)
        {
            if (IsReported())
            {
                return PhoneDialogList.BugDialog();
            }

            if (client != null && client.phoneState == StorePhoneClient.PhoneState.Cooldown)
            {
                Dialogue cd = new Dialogue();
                cd.SetText("", Text.Get("rev_radical_phone_cooldown"))
                    .SetEndAction(delegate { PhoneUIManager.Instance.OnPhoneDialogEnd(); });
                return cd;
            }

            string name = DisplayName();
            bool hasAnyNote = PlayerHasAnyDeviceNote();
            bool hasGunNote = Notes.GunDeviceNotes.PlayerOwnsOne();

            if (!hasAnyNote && !IsFlag(STARTER_GIVEN_KEY))
            {
                // First call when player has no notes: starter kit + uranium tomorrow first thing.
                Dialogue d = new Dialogue();
                d.SetText(name, Text.Get("rev_radical_phone_first_1"))
                    .NextDialogue().SetText(name, Text.Get("rev_radical_phone_first_2"))
                    .NextDialogue().SetText(name, Text.Get("rev_radical_phone_first_3"))
                    .NextDialogue().SetText(name, Text.Get("rev_radical_phone_first_4"))
                    .SetEndAction(delegate
                    {
                        SetPendingVisit(VISIT_STARTER);
                        if (client != null)
                        {
                            client.cooldownDuration = PHONE_COOLDOWN_DAYS;
                            client.UseService();
                        }

                        PhoneUIManager.Instance.OnPhoneDialogEnd();
                    });
                return d;
            }

            // Player has the gun-type note (or already received starter kit): "明天就到。"
            Dialogue shortReply = new Dialogue();
            shortReply.SetText(name, Text.Get("rev_radical_phone_tomorrow"))
                .SetEndAction(delegate
                {
                    string p = PendingVisit();
                    if (p != VISIT_ENRICHED && p != VISIT_GUN && p != VISIT_IMP && p != VISIT_THERMO)
                    {
                        SetPendingVisit(hasGunNote || IsFlag(STARTER_GIVEN_KEY) ? VISIT_SUPPLY : VISIT_STARTER);
                        if (client != null)
                        {
                            client.cooldownDuration = PHONE_COOLDOWN_DAYS;
                            client.UseService();
                        }
                    }

                    PhoneUIManager.Instance.OnPhoneDialogEnd();
                });
            return shortReply;
        }

        // ---- daily customer scheduling ----------------------------------------------------------------------------------

        private static void OnGenerateCustomers(StoreClientManager manager)
        {
            try
            {
                if (manager == null)
                {
                    return;
                }

                if (ModHelper.GetModData(DreamToxinMod.MOD_ID, TEST_CUSTOMERS_FLAG_KEY, null) ==
                    AntibioticTestKit.FLAG_PENDING)
                {
                    ModHelper.SetModData(DreamToxinMod.MOD_ID, TEST_CUSTOMERS_FLAG_KEY, AntibioticTestKit.FLAG_GIVEN);
                    ReplaceWithTestCustomers(manager);
                    return;
                }

                bool durrutiQueuedFirst = false;

                if (!IsReported())
                {
                    // 1. Scheduled next-day visit (always FIRST customer of the day).
                    string pending = PendingVisit();
                    if (!string.IsNullOrEmpty(pending))
                    {
                        SetPendingVisit(VISIT_NONE);
                        StoreClient visit = null;
                        if (pending == VISIT_ENRICHED)
                        {
                            visit = CreateEnrichedMilestoneClient();
                            if (IsFlag(GUN_QUEUED_AFTER_KEY))
                            {
                                ModHelper.SetModData(DreamToxinMod.MOD_ID, GUN_QUEUED_AFTER_KEY, "0");
                                SetPendingVisit(VISIT_GUN);
                            }
                            else if (IsFlag(IMP_QUEUED_AFTER_KEY))
                            {
                                ModHelper.SetModData(DreamToxinMod.MOD_ID, IMP_QUEUED_AFTER_KEY, "0");
                                SetPendingVisit(VISIT_IMP);
                            }
                            else if (IsFlag(THERMO_QUEUED_AFTER_KEY))
                            {
                                ModHelper.SetModData(DreamToxinMod.MOD_ID, THERMO_QUEUED_AFTER_KEY, "0");
                                SetPendingVisit(VISIT_THERMO);
                            }
                        }
                        else if (pending == VISIT_GUN)
                        {
                            visit = CreateGunMilestoneClient();
                            if (IsFlag(IMP_QUEUED_AFTER_KEY))
                            {
                                ModHelper.SetModData(DreamToxinMod.MOD_ID, IMP_QUEUED_AFTER_KEY, "0");
                                SetPendingVisit(VISIT_IMP);
                            }
                            else if (IsFlag(THERMO_QUEUED_AFTER_KEY))
                            {
                                ModHelper.SetModData(DreamToxinMod.MOD_ID, THERMO_QUEUED_AFTER_KEY, "0");
                                SetPendingVisit(VISIT_THERMO);
                            }
                        }
                        else if (pending == VISIT_IMP)
                        {
                            visit = CreateImplosionMilestoneClient();
                            if (IsFlag(THERMO_QUEUED_AFTER_KEY))
                            {
                                ModHelper.SetModData(DreamToxinMod.MOD_ID, THERMO_QUEUED_AFTER_KEY, "0");
                                SetPendingVisit(VISIT_THERMO);
                            }
                        }
                        else if (pending == VISIT_THERMO)
                        {
                            visit = CreateThermoFinaleClient();
                        }
                        else if (pending == VISIT_STARTER)
                        {
                            visit = CreateSupplyClient(true);
                        }
                        else if (pending == VISIT_SUPPLY)
                        {
                            visit = CreateSupplyClient(false);
                        }

                        if (visit != null)
                        {
                            manager.clientStack.Insert(0, visit);
                            durrutiQueuedFirst = true;
                            Log.Info("rev radical scheduled visit queued first: " + pending);
                        }
                    }
                    // 2. One-time intro visit when Rev rep >= 80 or total assets >= 50,000.
                    else if (State() == STATE_NONE && MeetsIntroTrigger())
                    {
                        SetState(STATE_VISITED);
                        StoreClient intro = CreateIntroClient();
                        int insertAt = manager.clientStack.Count > 1 ? 1 : 0;
                        manager.clientStack.Insert(insertAt, intro);
                        Log.Info("rev radical intro queued (revRep=" + StoreReputation.GetRevReputation()
                                                                     + ", netWorth=" +
                                                                     PlayerStore.Instance.GetTotalEstimatedValue() +
                                                                     ")");
                    }
                }

                // 3. Odin (or Revolutionary Leader if Odin was reported) warning visit after 2nd uranium enrichment.
                if (IsFlag(ODIN_WARN_PENDING_KEY))
                {
                    ModHelper.SetModData(DreamToxinMod.MOD_ID, ODIN_WARN_PENDING_KEY, "0");
                    int pos = durrutiQueuedFirst ? Math.Min(1, manager.clientStack.Count) : 0;
                    manager.clientStack.Insert(pos, CreateOdinWarningClient());
                    Log.Info("rev radical: Odin/Revolutionary Leader warning visit queued");
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical customer generation failed", e);
            }
        }

        // ---- client builders --------------------------------------------------------------------------------------------

        private static void AttachWantedAndOdinArrest(StoreClient client)
        {
            client.SetWanted(BOUNTY, client.displayName);
            client.reputationPenalty = 0;
            client.reportDegradesFaction = false;
            client.onCaptureAction = OnReportedOrCaptured;
            client.onReportAction = OnReportedOrCaptured;
            client.customOnArrestDialogue = new Dialogue();
            client.customOnArrestDialogue
                .SetText("CLIENT", LocHelper.GetLocalizedDialogue("dialog_wanted4_arrest_client"))
                .NextDialogue()
                .SetText("SEC", LocHelper.GetLocalizedDialogue("dialog_wanted4_arrest_sec"))
                .SetEndAction(delegate { StoreUIManager.Instance.OnArrestDialoguePlayed(); });
        }

        private static void OnReportedOrCaptured()
        {
            SetState(STATE_REPORTED);
            SetPendingVisit(VISIT_NONE);
            SyncPhoneContact();
        }

        public static StoreClient CreateIntroClient()
        {
            StoreClient client = new StoreClient();
            client.identifier = INTRO_CLIENT_ID;
            client.displayName = DisplayName();
            client.spriteName = PORTRAIT_SPRITE;
            client.clientFaction = "FACTION_REVOLUTION";
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            AttachWantedAndOdinArrest(client);

            string name = client.displayName;
            client.mainDialogue
                .SetText(name, Text.Get("rev_radical_dialog_1"))
                .SetStartAction(delegate { client.dismissable = true; })
                .NextDialogue().SetText(name, Text.Get("rev_radical_dialog_2"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_dialog_3"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_dialog_4"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_dialog_5"))
                .SetEndAction(delegate
                {
                    RevRadicalCard.PlaceOnOuterCounter();
                    if (!IsReported())
                    {
                        SetState(STATE_VISITED);
                        SyncPhoneContact();
                    }
                })
                .NextDialogue().SetText(name, Text.Get("rev_radical_dialog_6"))
                .SetEndAction(delegate { PlayerStore.Instance.DismissCurrentClient(false); });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, DreamToxinMod.MOD_ID);
            return client;
        }

        public static StoreClient CreateSupplyClient(bool withStarterKit)
        {
            StoreClient client = new StoreClient();
            client.identifier = SUPPLY_CLIENT_ID;
            client.displayName = DisplayName();
            client.spriteName = PORTRAIT_SPRITE;
            client.clientFaction = "FACTION_REVOLUTION";
            client.clientIntent = StoreClient.ClientIntent.SELL;
            AttachWantedAndOdinArrest(client);

            string name = client.displayName;
            client.mainDialogue
                .SetText(name, Text.Get("rev_radical_visit_ellipsis"))
                .SetEndAction(delegate { LayOutSupplyGoods(withStarterKit); });

            client.AddBasicDialog();
            client.acceptDealDialogue = new Dialogue().SetText(name, Text.Get("rev_radical_buy_line"));
            client.allDoneDialogue = new Dialogue().SetText(name, Text.Get("rev_radical_leave_line"))
                .SetEndAction(delegate { PlayerStore.Instance.DismissCurrentClient(false); });
            client.CompleteClientCreation(false);
            ModHelper.SetClientSource(client, DreamToxinMod.MOD_ID);
            return client;
        }

        private static void LayOutSupplyGoods(bool withStarterKit)
        {
            try
            {
                if (withStarterKit)
                {
                    SetFlag(STARTER_GIVEN_KEY);
                    RevRadicalCard.GiveFreeItem(DirectoryMaster.Item(Notes.GunDeviceNotes.ItemId, true));
                    RevRadicalCard.GiveFreeItem(CreateMachineBayWithMachines());
                }

                for (int i = 0; i < SUPPLY_ORE_COUNT; i++)
                {
                    GameItem ore = DirectoryMaster.Item(UraniumOre.ITEM_ID, false);
                    if (ore != null)
                    {
                        PlayerStore.Instance.TryAddDirectSellingItemToTable(ore, false, false, false, 0);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical supply layout failed", e);
            }
        }

        public static StoreClient CreateEnrichedMilestoneClient()
        {
            SetFlag(NAMED_KEY);
            SyncPhoneContact();

            StoreClient client = new StoreClient();
            client.identifier = ENRICHED_CLIENT_ID;
            client.displayName = DisplayName(); // 普里莫·杜鲁蒂
            client.spriteName = PORTRAIT_SPRITE;
            client.clientFaction = "FACTION_REVOLUTION";
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            AttachWantedAndOdinArrest(client);

            string name = client.displayName;
            client.mainDialogue
                .SetText(name, Text.Get("rev_radical_enriched_1"))
                .SetStartAction(delegate { client.dismissable = true; })
                .NextDialogue()
                .SetText(name, Text.Get("rev_radical_enriched_2"))
                .SetEndAction(delegate
                {
                    GiveEnrichedMilestoneRewards();
                    PlayerStore.Instance.DismissCurrentClient(false);
                });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, DreamToxinMod.MOD_ID);
            return client;
        }

        private static void GiveEnrichedMilestoneRewards()
        {
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    RevRadicalCard.GiveFreeItem(DirectoryMaster.Item(UraniumOre.ITEM_ID, true));
                }

                for (int i = 0; i < 4; i++)
                {
                    RevRadicalCard.GiveFreeItem(DirectoryMaster.Item("energy_credit_dis", true));
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical enriched reward failed", e);
            }
        }

        public static StoreClient CreateGunMilestoneClient()
        {
            StoreClient client = new StoreClient();
            client.identifier = GUN_CLIENT_ID;
            client.displayName = DisplayName();
            client.spriteName = PORTRAIT_SPRITE;
            client.clientFaction = "FACTION_REVOLUTION";
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            AttachWantedAndOdinArrest(client);

            string name = client.displayName;
            client.mainDialogue
                .SetText(name, Text.Get("rev_radical_gun_1"))
                .SetStartAction(delegate { client.dismissable = true; })
                .NextDialogue().SetText(name, Text.Get("rev_radical_gun_2"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_gun_3"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_gun_4"))
                .SetEndAction(delegate
                {
                    GiveGunMilestoneRewards();
                    PlayerStore.Instance.DismissCurrentClient(false);
                });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, DreamToxinMod.MOD_ID);
            return client;
        }

        private static void GiveGunMilestoneRewards()
        {
            try
            {
                RevRadicalCard.GiveFreeItem(DirectoryMaster.Item(Notes.ImplosionDeviceNotes.ItemId, true));
                for (int i = 0; i < 4; i++)
                {
                    RevRadicalCard.GiveFreeItem(DirectoryMaster.Item(UraniumOre.ITEM_ID, true));
                }

                for (int i = 0; i < 4; i++)
                {
                    RevRadicalCard.GiveFreeItem(DirectoryMaster.Item("energy_credit_dis", true));
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical gun reward failed", e);
            }
        }

        public static void QueueGunNow()
        {
            try
            {
                if (PlayerStore.Instance != null && PlayerStore.Instance.storeClientManager != null)
                {
                    PlayerStore.Instance.storeClientManager.AddNextClient(CreateGunMilestoneClient());
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug queue gun failed", e);
            }
        }

        public static StoreClient CreateImplosionMilestoneClient()
        {
            StoreClient client = new StoreClient();
            client.identifier = IMP_CLIENT_ID;
            client.displayName = DisplayName();
            client.spriteName = PORTRAIT_SPRITE;
            client.clientFaction = "FACTION_REVOLUTION";
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            AttachWantedAndOdinArrest(client);

            string name = client.displayName;
            client.mainDialogue
                .SetText(name, Text.Get("rev_radical_imp_1"))
                .SetStartAction(delegate { client.dismissable = true; })
                .NextDialogue().SetText(name, Text.Get("rev_radical_imp_2"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_imp_3"))
                .SetEndAction(delegate
                {
                    GiveImplosionMilestoneRewards();
                    PlayerStore.Instance.DismissCurrentClient(false);
                });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, DreamToxinMod.MOD_ID);
            return client;
        }

        private static void GiveImplosionMilestoneRewards()
        {
            try
            {
                RevRadicalCard.GiveFreeItem(DirectoryMaster.Item(Notes.ThermoDeviceNotes.ItemId, true));
                for (int i = 0; i < 4; i++)
                {
                    RevRadicalCard.GiveFreeItem(DirectoryMaster.Item(UraniumOre.ITEM_ID, true));
                }

                for (int i = 0; i < 4; i++)
                {
                    RevRadicalCard.GiveFreeItem(DirectoryMaster.Item("energy_credit_dis", true));
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical implosion reward failed", e);
            }
        }

        public static void QueueImplosionNow()
        {
            try
            {
                if (PlayerStore.Instance != null && PlayerStore.Instance.storeClientManager != null)
                {
                    PlayerStore.Instance.storeClientManager.AddNextClient(CreateImplosionMilestoneClient());
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug queue implosion failed", e);
            }
        }

        private static bool IsOdinReported()
        {
            if (PlayerStore.Instance == null || PlayerStore.Instance.storeClientManager == null)
            {
                return false;
            }

            List<string> arrested = PlayerStore.Instance.storeClientManager.arrestedClients;
            return arrested != null && (arrested.Contains("wanted4") || arrested.Contains("wanted4Normal"));
        }

        public static StoreClient CreateOdinWarningClient()
        {
            bool odinGone = IsOdinReported();
            StoreClient client = new StoreClient();
            client.identifier = ODIN_WARN_CLIENT_ID;
            client.clientFaction = "FACTION_REVOLUTION";
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;

            if (odinGone)
            {
                client.displayName = Text.Get("rev_leader_name");
                client.spriteName = SpriteDict.GetRandomRevSpriteName();
            }
            else
            {
                client.displayName = LocHelper.GetLocalizedClientName("name_odin");
                client.spriteName = "wanted4";
                client.SetWanted(300, client.displayName);
                client.wantedPosterId = "wanted4";
                client.onCaptureAction = delegate
                {
                    StorePhoneClient rev = StorePhoneClient.GetRevMerchantClient();
                    if (rev != null) rev.phoneState = StorePhoneClient.PhoneState.NotResponding;
                };
                client.onReportAction = delegate
                {
                    StorePhoneClient rev = StorePhoneClient.GetRevMerchantClient();
                    if (rev != null) rev.phoneState = StorePhoneClient.PhoneState.NotResponding;
                };
                client.customOnArrestDialogue = new Dialogue();
                client.customOnArrestDialogue
                    .SetText("CLIENT", LocHelper.GetLocalizedDialogue("dialog_wanted4_arrest_client"))
                    .NextDialogue()
                    .SetText("SEC", LocHelper.GetLocalizedDialogue("dialog_wanted4_arrest_sec"))
                    .SetEndAction(delegate { StoreUIManager.Instance.OnArrestDialoguePlayed(); });
            }

            string name = client.displayName;
            client.mainDialogue
                .SetText(name, Text.Get("odin_warn_1"))
                .SetStartAction(delegate { client.dismissable = true; })
                .NextDialogue().SetText(name, Text.Get("odin_warn_2"))
                .NextDialogue().SetText(name, Text.Get("odin_warn_3"))
                .NextDialogue().SetText(name, Text.Get("odin_warn_4"))
                .NextDialogue().SetText(name, Text.Get("odin_warn_5"))
                .SetEndAction(delegate { PlayerStore.Instance.DismissCurrentClient(false); });

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, DreamToxinMod.MOD_ID);
            return client;
        }

        public static void QueueOdinWarningNow()
        {
            try
            {
                if (PlayerStore.Instance != null && PlayerStore.Instance.storeClientManager != null)
                {
                    PlayerStore.Instance.storeClientManager.AddNextClient(CreateOdinWarningClient());
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug queue odin warning failed", e);
            }
        }

        public static StoreClient CreateThermoFinaleClient()
        {
            SetFlag(NAMED_KEY);
            SyncPhoneContact();

            StoreClient client = new StoreClient();
            client.identifier = THERMO_CLIENT_ID;
            client.displayName = DisplayName(); // 普里莫·杜鲁蒂
            client.spriteName = PORTRAIT_SPRITE;
            client.clientFaction = "FACTION_REVOLUTION";
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            AttachWantedAndOdinArrest(client);

            string name = client.displayName;
            Dialogue prompt = new Dialogue();
            prompt.SetText(name, Text.Get("rev_radical_thermo_4"));

            Dialogue accept = new Dialogue();
            accept.SetText("PLAYER", Text.Get("rev_radical_thermo_choice_accept"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_thermo_accept_1"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_thermo_accept_2"))
                .SetEndAction(delegate { PlayerStore.Instance.DismissCurrentClient(false); });

            Dialogue refuse = new Dialogue();
            refuse.SetText("PLAYER", Text.Get("rev_radical_thermo_choice_refuse"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_thermo_refuse_1"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_thermo_refuse_2"))
                .SetEndAction(delegate { PlayerStore.Instance.DismissCurrentClient(false); });

            prompt.AddChoice(DirectoryMaster.Item("$", true), "", "", accept, delegate
            {
                ModHelper.SetModData(DreamToxinMod.MOD_ID, FINALE_CHOICE_KEY, "accepted");
                if (PlayerStore.Instance != null)
                {
                    PlayerStore.Instance.ModCash(FINALE_PAYMENT, true);
                }
            });
            prompt.AddChoice(DirectoryMaster.Item("$", true), "", "", refuse,
                delegate { ModHelper.SetModData(DreamToxinMod.MOD_ID, FINALE_CHOICE_KEY, "refused"); });

            client.mainDialogue
                .SetText(name, Text.Get("rev_radical_thermo_1"))
                .SetStartAction(delegate { client.dismissable = true; })
                .NextDialogue().SetText(name, Text.Get("rev_radical_thermo_2"))
                .NextDialogue().SetText(name, Text.Get("rev_radical_thermo_3"))
                .SetNextDialogue(prompt);

            client.AddBasicDialog();
            client.CompleteClientCreation();
            ModHelper.SetClientSource(client, DreamToxinMod.MOD_ID);
            return client;
        }

        public static void QueueThermoNow()
        {
            try
            {
                if (PlayerStore.Instance != null && PlayerStore.Instance.storeClientManager != null)
                {
                    PlayerStore.Instance.storeClientManager.AddNextClient(CreateThermoFinaleClient());
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug queue thermo failed", e);
            }
        }

        public static bool ConsumePendingFinaleEnding()
        {
            if (ModHelper.GetModData(DreamToxinMod.MOD_ID, FINALE_CHOICE_KEY, "") != "accepted")
            {
                return false;
            }

            if (IsFlag(FINALE_ENDING_DONE_KEY))
            {
                return false;
            }

            SetFlag(FINALE_ENDING_DONE_KEY);
            return true;
        }

        public static void TriggerEndingNow()
        {
            try
            {
                if (PlayerStore.Instance != null)
                {
                    PlayerStore.Instance.ExecuteGameOver(ENDING_VIVE_LA_REV);
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug trigger ending failed", e);
            }
        }

        // One-shot save test kit (triggered by modData "vanilla_chem_ext:nuclear_chain_test_kit" = "1").
        // Spawns the complete uranium -> separator -> assembly bench -> 3-device chain test kit and replaces
        // today's customer queue with all 7 new story/dialogue visits in sequence.
        private static void CheckTestChainOnLoad()
        {
            try
            {
                if (ModHelper.GetModData(DreamToxinMod.MOD_ID, TEST_HMX_FLAG_KEY, null) ==
                    AntibioticTestKit.FLAG_PENDING)
                {
                    ModHelper.SetModData(DreamToxinMod.MOD_ID, TEST_HMX_FLAG_KEY, AntibioticTestKit.FLAG_GIVEN);
                    Log.Info("this save asked for the HMX synthesis test kit");
                    SpawnHmxTestKit();
                }
            }
            catch (Exception e)
            {
                Log.Error("HMX test kit on load failed", e);
            }

            try
            {
                if (ModHelper.GetModData(DreamToxinMod.MOD_ID, TEST_CHAIN_FLAG_KEY, null) !=
                    AntibioticTestKit.FLAG_PENDING)
                {
                    return;
                }

                ModHelper.SetModData(DreamToxinMod.MOD_ID, TEST_CHAIN_FLAG_KEY, AntibioticTestKit.FLAG_GIVEN);
                Log.Info("this save asked for the full nuclear chain test kit + new customer dialogues");

                SpawnFullChainTestKit();

                StoreClientManager manager =
                    PlayerStore.Instance != null ? PlayerStore.Instance.storeClientManager : null;
                if (manager != null && manager.clientStack != null && manager.clientStack.Count > 0)
                {
                    ReplaceWithTestCustomers(manager);
                }
                else
                {
                    ModHelper.SetModData(DreamToxinMod.MOD_ID, TEST_CUSTOMERS_FLAG_KEY, AntibioticTestKit.FLAG_PENDING);
                }
            }
            catch (Exception e)
            {
                Log.Error("nuclear chain test kit on load failed", e);
            }
        }

        private static GameItem CreateMachineBayWithMachines()
        {
            GameItem bay = DirectoryMaster.Item("machine_bay", true);
            if (bay == null)
            {
                return null;
            }

            GeneralHelper.SetItemOwned(bay, true);
            GameItem sep = DirectoryMaster.Item(IsotopeSeparator.ITEM_ID, true);
            GameItem bench = DirectoryMaster.Item(AssemblyBench.ITEM_ID, true);
            if (sep != null)
            {
                GeneralHelper.SetItemOwned(sep, true);
                GraphUtils.TryAcceptAll(bay, sep);
            }

            if (bench != null)
            {
                GeneralHelper.SetItemOwned(bench, true);
                GraphUtils.TryAcceptAll(bay, bench);
            }

            return bay;
        }

        private static void SpawnHmxTestKit()
        {
            GiveInv(DirectoryMaster.Item("fridge", true));
            GiveInv(DirectoryMaster.Item("heating_plate", true));
            GiveInv(PreBuiltItemHelper.EnergyCredit(100));
            GiveInv(PreBuiltItemHelper.EnergyCredit(100));
            GiveInv(
                MakeLiquidTank("bottled_water", 500, new string[] { FlavorChemistry.TOLUENE }, new int[] { 200000 }));
            GiveInv(MakeLiquidTank("bottled_water", 500, new string[] { FlavorChemistry.ACETIC_ACID },
                new int[] { 100000 }));
            GiveInv(MakeLiquidTank("bottled_water", 500, new string[] { FlavorChemistry.NITRIC_ACID },
                new int[] { 300000 }));
            GiveInv(MakeLiquidTank("bottled_water", 500, new string[] { "acid" }, new int[] { 200000 }));
            GiveInv(MakeLiquidTank("bottled_water", 500, new string[0], new int[0]));
            Log.Info(
                "HMX test kit spawned (fridge, heating plate, 2x battery, 200mL toluene, 100mL acetic, 300mL nitric, 200mL acid, empty bottle)");
        }

        private static void SpawnFullChainTestKit()
        {
            // Machine bay holding both Isotope Separator and Assembly Bench
            GiveInv(CreateMachineBayWithMachines());
            // Liquids & parts specifically for building an Implosion-Boosted device:
            //   - 500 mL low-Pu-240 plutonium (10 kg: core + initiator)
            //   - 500 mL 40:60 HMX/TNT explosive lens
            //   - 6,000 mL depleted uranium (5,200 mL = 100 kg DU tamper)
            //   - 50 mL compressed LiD (for ~2% core boosting)
            //   - 4x 100 kJ batteries (detonator ring) + 1 empty bottle
            GiveInv(MakeLiquidTank("bottled_water", 500,
                new string[] { IsotopeSeparator.PU239, IsotopeSeparator.PU240 }, new int[] { 475000, 25000 }));
            GiveInv(MakeLiquidTank("bottled_water", 500, new string[] { FlavorChemistry.HMX, FlavorChemistry.TNT },
                new int[] { 200000, 300000 }));
            GiveInv(
                MakeLiquidTank("bottled_water", 6000, new string[] { IsotopeSeparator.U238 }, new int[] { 5200000 }));
            GiveInv(MakeLiquidTank("bottled_water", 50, new string[] { IsotopeSeparator.LID }, new int[] { 50000 }));
            for (int i = 0; i < 4; i++)
            {
                GiveInv(PreBuiltItemHelper.EnergyCredit(100));
            }

            GiveInv(MakeLiquidTank("bottled_water", 1000, new string[0], new int[0]));
            // 3 process notes + phone card (and activate 51904)
            foreach (HandNote note in Notes.DeviceNotes)
            {
                GiveInv(DirectoryMaster.Item(note.ItemId, true));
            }

            SetState(STATE_VISITED);
            SyncPhoneContact();
            GiveInv(DirectoryMaster.Item(RevRadicalCard.ITEM_ID, true));
        }

        private static void ReplaceWithTestCustomers(StoreClientManager manager)
        {
            if (manager == null || manager.clientStack == null)
            {
                return;
            }

            // Build in narrative order so #1 & #2 use "革命军成员" before #3 reveals "普里莫·杜鲁蒂".
            ModHelper.SetModData(DreamToxinMod.MOD_ID, NAMED_KEY, "0");
            StoreClient c1 = CreateIntroClient();
            StoreClient c2 = CreateSupplyClient(true);
            StoreClient c3 = CreateEnrichedMilestoneClient();
            StoreClient c4 = CreateOdinWarningClient();
            StoreClient c5 = CreateGunMilestoneClient();
            StoreClient c6 = CreateImplosionMilestoneClient();
            StoreClient c7 = CreateThermoFinaleClient();

            manager.clientStack.Clear();
            manager.clientStack.Add(c1);
            manager.clientStack.Add(c2);
            manager.clientStack.Add(c3);
            manager.clientStack.Add(c4);
            manager.clientStack.Add(c5);
            manager.clientStack.Add(c6);
            manager.clientStack.Add(c7);
            Log.Info("nuclear chain test kit: replaced today's customer queue with 7 new story customers");
        }

        private static void GiveInv(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            ModHelper.SetItemOwnerShip(item, true);
            ModHelper.MoveItemToInventory(item);
        }

        private static GameItem MakePerfectIngot()
        {
            GameItem ingot = DirectoryMaster.Item("metal_ingot", true);
            if (ingot != null)
            {
                ingot.ModifyTag("INGOT_PURITY_TAG", delegate(TagState state) { state.Enable().SetInt(100); }, true);
            }

            return ingot;
        }

        private static GameItem MakeLiquidTank(string baseId, int capMl, string[] liquids, int[] amounts)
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

        // ---- debug helpers ----------------------------------------------------------------------------------------------

        public static void QueueIntroNow()
        {
            try
            {
                if (PlayerStore.Instance != null && PlayerStore.Instance.storeClientManager != null)
                {
                    PlayerStore.Instance.storeClientManager.AddNextClient(CreateIntroClient());
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug queue intro failed", e);
            }
        }

        public static void QueueStarterNow()
        {
            try
            {
                if (PlayerStore.Instance != null && PlayerStore.Instance.storeClientManager != null)
                {
                    PlayerStore.Instance.storeClientManager.AddNextClient(CreateSupplyClient(true));
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug queue starter failed", e);
            }
        }

        public static void QueueEnrichedNow()
        {
            try
            {
                if (PlayerStore.Instance != null && PlayerStore.Instance.storeClientManager != null)
                {
                    PlayerStore.Instance.storeClientManager.AddNextClient(CreateEnrichedMilestoneClient());
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical debug queue enriched failed", e);
            }
        }

        public static void SpawnCardNow()
        {
            try
            {
                SetState(STATE_VISITED);
                SyncPhoneContact();
                GameItem card = DirectoryMaster.Item(RevRadicalCard.ITEM_ID, true);
                if (card != null)
                {
                    ModHelper.SetItemOwnerShip(card, true);
                    ModHelper.MoveItemToInventory(card);
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical card spawn failed", e);
            }
        }
    }

// Keep the phonebook display name localized and dynamically updated to "普里莫·杜鲁蒂" once revealed.
    [HarmonyPatch(typeof(StorePhoneClient), "GetLocalizedDisplayName")]
    public static class RevRadicalPhoneNamePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(StorePhoneClient __instance, ref string __result)
        {
            if (__instance != null && __instance.locID == RevRadical.PHONE_LOC_ID)
            {
                __result = RevRadical.DisplayName();
            }
        }
    }

// Localize the custom "NUCLEAR_TESTING" charge in Security Department records and warrants.
    [HarmonyPatch(typeof(SecData), "GetCrimeString", new Type[] { typeof(string) })]
    public static class NuclearTestingCrimeNamePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(string crimeID, ref string __result)
        {
            if (crimeID == RevRadical.CRIME_NUCLEAR_TESTING)
            {
                __result = Text.Get("sec_crime_nuclear_testing");
            }
        }
    }

// Trigger the "Vive la Revolution" ending on the night after accepting Primo Durruti's final payment.
    [HarmonyPatch(typeof(TutorialUIManager), "OnDayBegin")]
    public static class RevRadicalEndingTriggerPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix()
        {
            try
            {
                if (PlayerStore.Instance != null && RevRadical.ConsumePendingFinaleEnding())
                {
                    PlayerStore.Instance.ExecuteGameOver(RevRadical.ENDING_VIVE_LA_REV);
                }
            }
            catch (Exception e)
            {
                Log.Error("rev radical ending trigger failed", e);
            }
        }
    }

// Render the custom ending title & narrative text in GameOverUIManager.
    [HarmonyPatch(typeof(PlayerStore), "ExecuteGameOver", new Type[] { typeof(string) })]
    public static class RevRadicalExecuteGameOverPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static bool Prefix(PlayerStore __instance, string ending)
        {
            if (ending != RevRadical.ENDING_VIVE_LA_REV)
            {
                return true;
            }

            EmporiumAnalytics.TrackGameOver(ending);
            RunStats.OnRunEnded(StoreStation.Instance.dayCounter, __instance.GetTotalEstimatedValue(),
                __instance.playerCash);
            GameOverUIManager.Instance.SetEnding(ending);
            GameOverUIManager.Instance.DisplayUI(Text.Get("ending_vive_rev_reason"), Text.Get("ending_vive_rev_desc"),
                true);
            return false;
        }
    }

// Render the custom ending title in RunSummaryUI.
    [HarmonyPatch(typeof(RunSummaryUI), "EndingTitle", new Type[] { typeof(string) })]
    public static class RevRadicalRunSummaryTitlePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static bool Prefix(string endingId, ref string __result)
        {
            if (endingId == RevRadical.ENDING_VIVE_LA_REV)
            {
                __result = Text.Get("ending_vive_rev_reason");
                return false;
            }

            return true;
        }
    }

// Rename right-click context menu buttons on finished nuclear devices: Activate -> "核试验", Toggle -> "点燃".
    [HarmonyPatch(typeof(ItemContextHandler), "SetButtonColor")]
    public static class DeviceContextMenuLabelPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(RichTextElement button, RichTextElement selectedButton, bool isEnabled,
            GameItem ___currentItem,
            RichTextElement ___buttonActivate, RichTextElement ___buttonToggle,
            RenderHandler.ColorPalette ___textColor, RenderHandler.ColorPalette ___textDisabledColor,
            RenderHandler.ColorPalette ___textSelectColor, RenderHandler.ColorPalette ___textSelectDisabledColor)
        {
            try
            {
                if (button == null || !AssemblyBench.IsDevice(___currentItem))
                {
                    return;
                }

                string key = null;
                if (button == ___buttonActivate)
                {
                    key = "dev_btn_nuclear_test";
                }
                else if (button == ___buttonToggle)
                {
                    key = "dev_btn_ignite";
                }

                if (key == null)
                {
                    return;
                }

                bool selected = button == selectedButton;
                RenderHandler.ColorPalette color = !isEnabled
                    ? (selected ? ___textSelectDisabledColor : ___textDisabledColor)
                    : (selected ? ___textSelectColor : ___textColor);
                button.SetText(Text.Get(key), 10000, color);
            }
            catch (Exception e)
            {
                Log.Error("device context menu label failed", e);
            }
        }
    }

// 7-day Nuclear Panic hoarding surge triggered the day after a nuclear test (non-stacking; newer test overwrites).
// Boosts selling price of survival/defense essentials by 20 + 20*log10(yieldKt) % (clamped 20..120%).
// When panic yield > 20 kt, player bargaining (Markup & BuyingDiscount) is guaranteed to succeed (100% accept, 0% leave).
    public static class NuclearPanic
    {
        public const string START_DAY_KEY = "vce_nuclear_panic_start";
        public const string END_DAY_KEY = "vce_nuclear_panic_end";
        public const string YIELD_KEY = "vce_nuclear_panic_yield";
        public const string FEATURE_ID = "vce_nuclear_panic_markup";
        public const int DURATION_DAYS = 7;
        public const double GUARANTEED_BARGAIN_KT = 20.0;

        public static void TriggerFromTest(double yieldKt)
        {
            if (yieldKt <= 0.0)
            {
                return;
            }

            int today = StoreStation.GetDayCounter();
            int start = today + 1;
            int end = start + DURATION_DAYS - 1;
            ModHelper.SetModDataInt(DreamToxinMod.MOD_ID, START_DAY_KEY, start);
            ModHelper.SetModDataInt(DreamToxinMod.MOD_ID, END_DAY_KEY, end);
            ModHelper.SetModData(DreamToxinMod.MOD_ID, YIELD_KEY,
                yieldKt.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            Log.Info("nuclear panic scheduled: days " + start + ".." + end + " (yield=" +
                     yieldKt.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " kt)");
        }

        public static bool IsActive()
        {
            int start = ModHelper.GetModDataInt(DreamToxinMod.MOD_ID, START_DAY_KEY, -1);
            int end = ModHelper.GetModDataInt(DreamToxinMod.MOD_ID, END_DAY_KEY, -1);
            if (start < 0 || end < start)
            {
                return false;
            }

            int today = StoreStation.GetDayCounter();
            return today >= start && today <= end;
        }

        public static int DaysRemaining()
        {
            if (!IsActive())
            {
                return 0;
            }

            int end = ModHelper.GetModDataInt(DreamToxinMod.MOD_ID, END_DAY_KEY, -1);
            return Math.Max(0, end - StoreStation.GetDayCounter() + 1);
        }

        public static double ActiveYieldKt()
        {
            if (!IsActive())
            {
                return 0.0;
            }

            string raw = ModHelper.GetModData(DreamToxinMod.MOD_ID, YIELD_KEY, "0");
            double val;
            return double.TryParse(raw, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out val)
                ? val
                : 0.0;
        }

        public static int MarkupPercent()
        {
            double kt = ActiveYieldKt();
            if (kt <= 0.0)
            {
                return 0;
            }

            int pct = (int)Math.Round(20.0 + 20.0 * Math.Log10(Math.Max(1.0, kt)));
            return Math.Max(20, Math.Min(120, pct));
        }

        public static bool IsGuaranteedBargain()
        {
            return IsActive() && ActiveYieldKt() > GUARANTEED_BARGAIN_KT;
        }

        public static bool IsHoardingEssential(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            if (item.IsTag("FOOD") || item.IsTag("MEAT") || item.IsTag("DRINK") || item.IsTag("WATER")
                || item.IsTag("MEDICAL") || item.IsTag("MEDICINE")
                || item.IsTag("WEAPON") || item.IsTag("FIREARM") || item.IsTag("MELEE_WEAPON")
                || item.IsTag("ARMOR") || item.IsTag("AMMUNITION")
                || item.IsTag("ENERGY_CREDIT") || item.IsTag("BATTERY"))
            {
                return true;
            }

            if (item.identifier != null && item.identifier.StartsWith("energy_credit", StringComparison.Ordinal))
            {
                return true;
            }

            if (IaLiquids.Get(item, "water") > 0)
            {
                return true;
            }

            return false;
        }

        public static ItemFeature CreateMarkupFeature(int percent)
        {
            ItemFeature f = new ItemFeature(ItemFeature.FeatureType.TemporarySelling);
            f.identifier = FEATURE_ID;
            f.category = FEATURE_ID;
            f.valueStage = ItemFeature.ValueStage.Market;
            string label = Text.Get("nuclear_panic_feature");
            f.SetPublicDisplay(label);
            f.SetActualDisplay(label);
            f.isFeatureMatch = true;
            f.SetPreExposedValueMod(percent);
            return f;
        }

        public static void LogMorningStatus()
        {
            try
            {
                if (!IsActive() || PlayerStore.Instance == null)
                {
                    return;
                }

                int days = DaysRemaining();
                int pct = MarkupPercent();
                string msg = IsGuaranteedBargain()
                    ? Text.Get("nuclear_panic_morning_bargain", days, pct)
                    : Text.Get("nuclear_panic_morning", days, pct);
                PlayerStore.Instance.AddNightLog(msg, "e07a5f");
            }
            catch (Exception e)
            {
                Log.Error("nuclear panic morning log failed", e);
            }
        }
    }

// Apply Nuclear Panic hoarding surge markup to owned essentials placed on the selling counter.
    [HarmonyPatch(typeof(GameItem), "OnAddedToWeightedArea")]
    public static class NuclearPanicPricePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(GameItem __instance)
        {
            try
            {
                if (__instance == null || !NuclearPanic.IsActive() || !GeneralHelper.IsItemOwned(__instance))
                {
                    return;
                }

                if (!NuclearPanic.IsHoardingEssential(__instance))
                {
                    return;
                }

                if (__instance.FindItemFeatureByID(NuclearPanic.FEATURE_ID) != null)
                {
                    return;
                }

                int pct = NuclearPanic.MarkupPercent();
                if (pct > 0)
                {
                    __instance.AddItemFeature(NuclearPanic.CreateMarkupFeature(pct));
                }
            }
            catch (Exception e)
            {
                Log.Error("nuclear panic markup patch failed", e);
            }
        }
    }

// When Nuclear Panic yield > 20 kt, show 100% success / 0% leave for Markup & BuyingDiscount.
    [HarmonyPatch(typeof(BargainUIManager), "GetBargainSuccessChance")]
    public static class NuclearPanicBargainChancePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(BargainType type, ref int __result)
        {
            if (NuclearPanic.IsGuaranteedBargain()
                && (type == BargainType.Markup || type == BargainType.BuyingDiscount))
            {
                __result = 100;
            }
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), "GetBargainLeaveChance")]
    public static class NuclearPanicBargainLeavePatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Postfix(BargainType type, ref int __result)
        {
            if (NuclearPanic.IsGuaranteedBargain()
                && (type == BargainType.Markup || type == BargainType.BuyingDiscount))
            {
                __result = 0;
            }
        }
    }

// Guarantee Markup (抬价) succeeds when Nuclear Panic yield > 20 kt.
    [HarmonyPatch(typeof(BargainUIManager), "OfferMarkup")]
    public static class NuclearPanicOfferMarkupPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Prefix(out int __state)
        {
            __state = -1;
            if (NuclearPanic.IsGuaranteedBargain() && PlayerStore.Instance != null)
            {
                __state = PlayerStore.Instance.dealMakerBargainBonus;
                PlayerStore.Instance.dealMakerBargainBonus = __state + 1000;
            }
        }

        private static void Postfix(int __state)
        {
            if (__state >= 0 && PlayerStore.Instance != null)
            {
                PlayerStore.Instance.dealMakerBargainBonus = __state;
            }
        }
    }

// Guarantee BuyingDiscount (降价) succeeds when Nuclear Panic yield > 20 kt.
    [HarmonyPatch(typeof(BargainUIManager), "DemandBuyingDiscount")]
    public static class NuclearPanicDemandDiscountPatch
    {
        private static bool Prepare()
        {
            return DeferredPatches.Ready;
        }

        private static void Prefix(out int __state)
        {
            __state = -1;
            if (NuclearPanic.IsGuaranteedBargain() && PlayerStore.Instance != null)
            {
                __state = PlayerStore.Instance.dealMakerBargainBonus;
                PlayerStore.Instance.dealMakerBargainBonus = __state + 1000;
            }
        }

        private static void Postfix(int __state)
        {
            if (__state >= 0 && PlayerStore.Instance != null)
            {
                PlayerStore.Instance.dealMakerBargainBonus = __state;
            }
        }
    }
}