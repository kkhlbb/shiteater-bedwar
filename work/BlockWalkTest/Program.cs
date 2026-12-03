using System.Reflection;
using System.Text.Json;
using BedwarsGame;
using Microsoft.Xna.Framework;

namespace BlockWalkTest;

internal static class Program
{
    private static readonly List<string> PassedTests = new();
    private static readonly List<(string Name, string Error)> FailedTests = new();

    private static int Main()
    {
        RunTest("CampaignRegistryAndProgress", TestCampaignRegistryAndProgress);
        RunTest("RaidCampaignRoutesAndEmptyEquipment", TestRaidCampaignRoutesAndEmptyEquipment);
        RunTest("CampaignInvalidStashPurchaseRejected", TestCampaignInvalidStashPurchaseRejected);
        RunTest("IndependentCampaignRaidLifecycle", TestIndependentCampaignRaidLifecycle);
        RunTest("IndependentCampaignScavenger5LootCap", TestIndependentCampaignScavenger5LootCap);
        RunTest("CampaignTaskMapMatch", TestCampaignTaskMapMatch);
        RunTest("IndependentCampaignSearchLoop", TestIndependentCampaignSearchLoop);
        RunTest("IndependentCampaignCombatLoop", TestIndependentCampaignCombatLoop);
        RunTest("IndependentCampaignMapsAndDifferentiation", TestIndependentCampaignMapsAndDifferentiation);
        RunTest("IndependentCampaignSaveAndProfileIsolation", TestIndependentCampaignSaveAndProfileIsolation);
        RunTest("CampaignMerchantsAndScavengerFreeKit", TestCampaignMerchantsAndScavengerFreeKit);
        RunTest("PieceGridQueriesAndBoundaries", TestPieceGridQueriesAndBoundaries);
        RunTest("BeaconCaptureReset", TestBeaconCaptureReset);
        RunTest("NetherBlockBurn", TestNetherBlockBurn);
        RunTest("NetherMeteorLifecycle", TestNetherMeteorLifecycle);
        RunTest("DesertAndFrozenMapEvents", TestDesertAndFrozenMapEvents);
        RunTest("AllMapSpawnsSupported", TestAllMapSpawnsSupported);
        RunTest("DifficultyEasyAndHardStats", TestDifficultyEasyAndHardStats);
        RunTest("AiGearUpgradeOrder", TestAiGearUpgradeOrder);
        RunTest("AiResourceCollectorWarehouseThreshold", TestAiResourceCollectorWarehouseThreshold);
        RunTest("MultiplayerSpawnPositions", TestMultiplayerSpawnPositions);
        RunTest("MultiplayerAiUniqueNetworkIds", TestMultiplayerAiUniqueNetworkIds);
        RunTest("UiOpenAiSimulation", TestUiOpenAiSimulation);
        RunTest("UiOpenRemoteSimulationAndCommands", TestUiOpenRemoteSimulationAndCommands);
        RunTest("RemotePickupItemAndAim", TestRemotePickupItemAndAim);
        RunTest("CampaignSaveRepositoryCorruptPreservesFileAndResetBacksUp", TestCampaignSaveRepositoryCorruptPreservesFileAndResetBacksUp);

        Console.WriteLine();
        Console.WriteLine($"SUMMARY: {PassedTests.Count} passed, {FailedTests.Count} failed.");
        if (FailedTests.Count > 0)
        {
            foreach ((string name, string error) in FailedTests)
            {
                Console.WriteLine($"  FAIL {name}: {error}");
            }
            return 1;
        }

        Console.WriteLine("ALL_BLOCK_WALK_TESTS_OK");
        return 0;
    }

    private static void RunTest(string name, Action test)
    {
        try
        {
            test();
            PassedTests.Add(name);
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            Exception root = ex is TargetInvocationException { InnerException: not null } tie
                ? tie.InnerException
                : ex;
            FailedTests.Add((name, root.Message));
            Console.WriteLine($"[FAIL] {name}: {root.Message}");
        }
    }

    private static CampaignDefinition GetAuditorsCampaign()
    {
        return CampaignDefaults.CreateRaidCampaigns()
            .First(campaign => campaign.Faction == RaidFaction.Auditors);
    }

    private static CampaignEquipmentSelection CreateAssaultEquipment()
    {
        CampaignEquipmentSelection assaultEquipment = new()
        {
            Armor = CampaignArmorOption.Iron,
            Supplies = CampaignSupplyOption.Assault
        };
        assaultEquipment.SetWeapon(0, CampaignWeaponKind.IronSword);
        assaultEquipment.SetWeapon(1, CampaignWeaponKind.Rifle);
        return assaultEquipment;
    }

    private static void TestCampaignRegistryAndProgress()
    {
        CampaignChapter campaignChapter = new(
            "chapter-1",
            "测试章节",
            "验证战役注册与成长接口",
            MapStyle.Desert,
            TeamColor.Blue,
            GameDifficulty.Hard,
            IncludeAi: false);
        CampaignDefinition campaign = new(
            "test-campaign",
            "测试战役",
            "战役接口回归测试",
            new[] { campaignChapter });

        CampaignRegistry.Clear();
        try
        {
            CampaignRegistry.Register(campaign);
            if (CampaignRegistry.GetCampaigns().Count != 1 ||
                CampaignRegistry.Find("test-campaign")?.Chapters.Count != 1 ||
                CampaignRegistry.Find("missing-campaign") != null)
            {
                throw new InvalidOperationException("Campaign registry did not expose the registered campaign.");
            }
        }
        finally
        {
            CampaignRegistry.Clear();
        }

        if (CampaignRegistry.GetCampaigns().Count != 0)
        {
            throw new InvalidOperationException("CampaignRegistry.Clear did not reset registered campaigns.");
        }

        CampaignProgress campaignProgress = new();
        int levelsGained = campaignProgress.AwardExperience(100);
        if (levelsGained != 1 ||
            campaignProgress.Level != 2 ||
            campaignProgress.Strength != 2 ||
            campaignProgress.Vitality != 2 ||
            campaignProgress.Agility != 2 ||
            campaignProgress.MaxHealthBonus != 10)
        {
            throw new InvalidOperationException("Campaign RPG progression did not level up correctly.");
        }
    }

    private static void TestRaidCampaignRoutesAndEmptyEquipment()
    {
        IReadOnlyList<CampaignDefinition> raidCampaigns = CampaignDefaults.CreateRaidCampaigns();
        if (raidCampaigns.Count != 3 ||
            raidCampaigns.Any(campaign => campaign.Chapters.Count != 5) ||
            raidCampaigns.Select(campaign => campaign.Faction).Distinct().Count() != 3)
        {
            throw new InvalidOperationException("Raid campaign routes were not configured correctly.");
        }

        CampaignEquipmentSelection emptyWeaponSelection = new();
        if (emptyWeaponSelection.GetWeapon(0) != CampaignWeaponKind.None ||
            emptyWeaponSelection.GetWeapon(1) != CampaignWeaponKind.None ||
            emptyWeaponSelection.GetWeapon(2) != CampaignWeaponKind.None ||
            new CampaignProgress().HasEquipmentInStash(emptyWeaponSelection))
        {
            throw new InvalidOperationException("Campaign weapon slots should start empty.");
        }
    }

    private static void TestCampaignInvalidStashPurchaseRejected()
    {
        CampaignProgress progress = new();
        int ironBefore = progress.Iron;
        int goldBefore = progress.Gold;
        int diamondBefore = progress.Diamond;

        (int Group, int Variant, int Iron, int Gold, int Diamond)[] invalidPurchases =
        {
            (-1, 1, 5, 0, 0),
            (3, 0, 5, 0, 0),
            (99, 1, 5, 5, 1),
            (0, 0, 5, 0, 0),
            (0, 3, 5, 0, 0),
            (1, (int)CampaignWeaponKind.None, 5, 0, 0),
            (1, 99, 5, 5, 1),
            (2, -1, 5, 0, 0),
            (2, 3, 5, 0, 0),
            (0, 1, -1, 0, 0),
            (1, (int)CampaignWeaponKind.StoneSword, 0, -2, 0),
            (2, 0, 0, 0, -1)
        };

        foreach ((int group, int variant, int iron, int gold, int diamond) in invalidPurchases)
        {
            bool purchased = progress.TryPurchaseStashItemAtPrice(group, variant, iron, gold, diamond);
            if (purchased)
            {
                throw new InvalidOperationException(
                    $"Invalid stash purchase succeeded for group={group} variant={variant} price=({iron},{gold},{diamond}).");
            }
            if (progress.Iron != ironBefore ||
                progress.Gold != goldBefore ||
                progress.Diamond != diamondBefore)
            {
                throw new InvalidOperationException(
                    $"Invalid stash purchase modified currency for group={group} variant={variant}.");
            }
        }
    }

    private static void TestIndependentCampaignRaidLifecycle()
    {
        CampaignDefinition auditors = GetAuditorsCampaign();
        CampaignProgress independentProgress = new();
        int ironBeforeLoadout = independentProgress.Iron;
        int goldBeforeLoadout = independentProgress.Gold;
        int diamondBeforeLoadout = independentProgress.Diamond;
        CampaignEquipmentSelection assaultEquipment = CreateAssaultEquipment();
        (int assaultIronCost, int assaultGoldCost, int assaultDiamondCost) =
            CampaignEquipmentInfo.TotalCost(assaultEquipment);

        if (!independentProgress.TryPurchaseStashItem(0, 1) ||
            !independentProgress.TryPurchaseStashItem(1, (int)CampaignWeaponKind.IronSword) ||
            !independentProgress.TryPurchaseStashItem(1, (int)CampaignWeaponKind.Rifle) ||
            !independentProgress.TryPurchaseStashItem(2, 1))
        {
            throw new InvalidOperationException("Failed to purchase custom stash equipment.");
        }
        if (!independentProgress.HasEquipmentInStash(assaultEquipment) ||
            !independentProgress.TakeEquipmentFromStash(assaultEquipment) ||
            independentProgress.Iron != ironBeforeLoadout - assaultIronCost ||
            independentProgress.Gold != goldBeforeLoadout - assaultGoldCost ||
            independentProgress.Diamond != diamondBeforeLoadout - assaultDiamondCost)
        {
            throw new InvalidOperationException(
                "Custom campaign equipment purchase did not consume base resources. " +
                $"iron {ironBeforeLoadout}->{independentProgress.Iron} " +
                $"gold {goldBeforeLoadout}->{independentProgress.Gold} " +
                $"diamond {independentProgress.Diamond} cost={CampaignEquipmentInfo.TotalCost(assaultEquipment)}");
        }
        if (independentProgress.IronArmorCount != 0 ||
            independentProgress.IronSwordCount != 0 ||
            independentProgress.RifleCount != 0 ||
            independentProgress.AssaultSupplyCount != 0)
        {
            throw new InvalidOperationException("Equipped items were not removed from the campaign stash.");
        }

        CampaignProgress unaffordableHeavy = new();
        bool boughtDiamondArmor = unaffordableHeavy.TryPurchaseStashItem(0, 2);
        bool boughtOversizedRifle = unaffordableHeavy.TryPurchaseStashItem(
            1,
            (int)CampaignWeaponKind.HeavyRifle);
        if (!boughtDiamondArmor || boughtOversizedRifle)
        {
            throw new InvalidOperationException("Campaign custom equipment bypassed diamond currency requirements.");
        }

        CampaignRaidWorld independentRaid = new(20261110);
        independentRaid.StartMission(
            auditors,
            auditors.Chapters[0],
            auditors.Chapters[0].MapStyle,
            independentProgress,
            assaultEquipment);
        if (!independentRaid.IsActive ||
            independentRaid.Phase != CampaignRaidPhase.Active ||
            independentRaid.Walls.Count < 8 ||
            independentRaid.Loot.Count < 8 ||
            independentRaid.Actors.Count < 6 ||
            independentRaid.Extractions.Count != 2 ||
            independentRaid.SwordLevel != 2 ||
            independentRaid.ArmorLevel != 1 ||
            independentRaid.HasBow ||
            independentRaid.Arrows != 0 ||
            independentRaid.HasRifle ||
            independentRaid.RifleAmmo != 36 ||
            independentRaid.GoldenApples != 3 ||
            independentRaid.SpyDetectorUses != 2 ||
            independentRaid.Tnt != 1 ||
            independentRaid.Fireballs != 1 ||
            independentRaid.Player.Armor != 35f)
        {
            throw new InvalidOperationException("Independent campaign raid did not initialize correctly.");
        }
        if (independentRaid.GetWeaponSlot(0) != CampaignWeaponKind.IronSword ||
            independentRaid.GetWeaponSlot(1) != CampaignWeaponKind.Rifle ||
            independentRaid.GetWeaponSlot(2) != CampaignWeaponKind.None)
        {
            throw new InvalidOperationException("Campaign weapon slots did not preserve player-defined order.");
        }

        independentRaid.DebugGrantLoot(RaidLootKind.BuildingScreenshot, 5);
        int ironBeforeExtraction = independentProgress.Iron;
        independentRaid.DebugGrantLoot(RaidLootKind.Iron, 3);
        if (!independentRaid.MissionComplete)
        {
            throw new InvalidOperationException("Independent campaign objective did not complete.");
        }
        independentRaid.DebugExtract();
        independentProgress.ReturnEquipmentToStash(assaultEquipment);
        if (independentRaid.Phase != CampaignRaidPhase.Extracted ||
            !independentProgress.IsMissionCompleted("audit-1") ||
            independentProgress.SuccessfulExtractions != 1 ||
            independentProgress.Iron != ironBeforeExtraction + 3 ||
            independentProgress.DataFragmentsBanked <= 0 ||
            independentProgress.IronArmorCount != 1 ||
            independentProgress.IronSwordCount != 1 ||
            independentProgress.RifleCount != 1 ||
            independentProgress.AssaultSupplyCount != 1)
        {
            throw new InvalidOperationException("Independent campaign extraction did not settle correctly.");
        }

        CampaignProgress independentFailureProgress = new();
        CampaignRaidWorld independentFailureRaid = new(20261111);
        independentFailureRaid.StartMission(
            auditors,
            auditors.Chapters[0],
            auditors.Chapters[0].MapStyle,
            independentFailureProgress,
            new CampaignEquipmentSelection());
        independentFailureRaid.DebugGrantLoot(RaidLootKind.DataShard, 4);
        independentFailureRaid.DebugFail();
        if (independentFailureRaid.Phase != CampaignRaidPhase.Died ||
            independentFailureProgress.FailedExtractions != 1 ||
            independentFailureProgress.InsuredItemsRecovered <= 0 ||
            independentFailureProgress.IsMissionCompleted("audit-1"))
        {
            throw new InvalidOperationException("Independent campaign death settlement was incorrect.");
        }
    }

    private static void TestIndependentCampaignScavenger5LootCap()
    {
        CampaignDefinition scavengers = CampaignDefaults.CreateRaidCampaigns()
            .First(campaign => campaign.Faction == RaidFaction.Scavengers);
        CampaignChapter scavenger5 = scavengers.Chapters
            .First(chapter => chapter.Id == "scavenger-5");

        CampaignRaidWorld scavengerRaid = new(20261118);
        scavengerRaid.StartMission(
            scavengers,
            scavenger5,
            scavenger5.MapStyle,
            new CampaignProgress(),
            new CampaignEquipmentSelection());

        int totalLoot = scavengerRaid.Loot.Count;
        int dataShardCount = scavengerRaid.Loot.Count(item => item.Kind == RaidLootKind.DataShard);
        // CreateLoot spawns 20 base items + capped required DataShards (18) + 3 Nether items = 41 total, 23 DataShards.
        if (totalLoot < 8 || totalLoot > 50 || dataShardCount > 30)
        {
            throw new InvalidOperationException(
                $"scavenger-5 spawned unexpected loot counts: total={totalLoot}, dataShards={dataShardCount}.");
        }
    }

    private static void TestCampaignTaskMapMatch()
    {
        CampaignDefinition auditors = GetAuditorsCampaign();
        CampaignRaidWorld wrongMapRaid = new(20261114);
        wrongMapRaid.StartMission(
            auditors,
            auditors.Chapters[0],
            MapStyle.Desert,
            new CampaignProgress(),
            new CampaignEquipmentSelection());
        wrongMapRaid.DebugGrantLoot(RaidLootKind.BuildingScreenshot, 5);
        if (!wrongMapRaid.IsActive ||
            wrongMapRaid.SelectedMapStyle != MapStyle.Desert ||
            wrongMapRaid.TaskMapMatches ||
            wrongMapRaid.MissionComplete)
        {
            throw new InvalidOperationException("Campaign task settled on the wrong deployment map.");
        }
    }

    private static void TestIndependentCampaignSearchLoop()
    {
        CampaignDefinition auditors = GetAuditorsCampaign();
        CampaignRaidWorld searchRaid = new(20261112);
        searchRaid.StartMission(
            auditors,
            auditors.Chapters[0],
            auditors.Chapters[0].MapStyle,
            new CampaignProgress(),
            new CampaignEquipmentSelection());
        CampaignRaidLoot searchTarget = searchRaid.Loot.First();
        searchRaid.Player.Position = searchTarget.Position;
        for (int i = 0; i < 32; i++)
        {
            searchRaid.Update(0.05f, new CampaignRaidInput { InteractHeld = true });
        }
        if (searchRaid.Inventory.Count != 1 ||
            searchRaid.Inventory[0] != searchTarget.Kind ||
            searchRaid.InventoryValue <= 0 ||
            !searchTarget.Searched)
        {
            throw new InvalidOperationException("Independent campaign hold-to-search loop failed.");
        }
    }

    private static void TestIndependentCampaignCombatLoop()
    {
        CampaignDefinition auditors = GetAuditorsCampaign();
        CampaignEquipmentSelection assaultEquipment = CreateAssaultEquipment();
        CampaignRaidWorld combatRaid = new(20261113);
        combatRaid.StartMission(
            auditors,
            auditors.Chapters[0],
            auditors.Chapters[0].MapStyle,
            new CampaignProgress(),
            assaultEquipment);
        if (combatRaid.Actors.Select(actor => actor.Faction).Distinct().Count() != 3)
        {
            throw new InvalidOperationException("Campaign raid did not spawn all three factions.");
        }
        CampaignRaidActor combatTarget = combatRaid.Actors.First(
            actor => actor.Faction != combatRaid.Player.Faction);
        combatTarget.Position = combatRaid.Player.Position + new Vector2(140f, 0f);
        combatRaid.Player.Facing = Vector2.UnitX;
        combatRaid.SelectSlot(1);
        float targetHealthBefore = combatTarget.Health;
        combatRaid.Update(0.05f, new CampaignRaidInput
        {
            AimDirection = Vector2.UnitX,
            AttackHeld = true
        });
        if (combatTarget.Health >= targetHealthBefore ||
            combatRaid.RifleAmmo != 35 ||
            !combatRaid.Tracers.Any())
        {
            throw new InvalidOperationException("Independent campaign rifle loop failed.");
        }
    }

    private static void TestIndependentCampaignMapsAndDifferentiation()
    {
        IReadOnlyList<CampaignDefinition> raidCampaigns = CampaignDefaults.CreateRaidCampaigns();
        foreach (CampaignDefinition raidCampaign in raidCampaigns)
        {
            CampaignRaidWorld routeWorld = new();
            routeWorld.StartMission(
                raidCampaign,
                raidCampaign.Chapters[0],
                raidCampaign.Chapters[0].MapStyle,
                new CampaignProgress(),
                new CampaignEquipmentSelection());
            if (routeWorld.Walls.Count < 8 ||
                routeWorld.Loot.Count < 8 ||
                routeWorld.Extractions.Count != 2 ||
                routeWorld.Player.Position.X <= 0f)
            {
                throw new InvalidOperationException(
                    $"Campaign route {raidCampaign.Id} did not initialize its independent map. " +
                    $"walls={routeWorld.Walls.Count} loot={routeWorld.Loot.Count} " +
                    $"extracts={routeWorld.Extractions.Count} player={routeWorld.Player.Position}");
            }
        }

        CampaignDefinition auditors = GetAuditorsCampaign();
        CampaignRaidWorld plazaMap = new(20261115);
        plazaMap.StartMission(
            auditors,
            auditors.Chapters[0],
            MapStyle.Meadow,
            new CampaignProgress(),
            new CampaignEquipmentSelection());
        CampaignRaidWorld factoryMap = new(20261116);
        factoryMap.StartMission(
            auditors,
            auditors.Chapters[0],
            MapStyle.Desert,
            new CampaignProgress(),
            new CampaignEquipmentSelection());
        CampaignRaidWorld reserveMap = new(20261117);
        reserveMap.StartMission(
            auditors,
            auditors.Chapters[0],
            MapStyle.Nether,
            new CampaignProgress(),
            new CampaignEquipmentSelection());
        if (!plazaMap.MapFeatures.Any(feature =>
                feature.Kind == CampaignMapFeatureKind.Road) ||
            !factoryMap.MapFeatures.Any(feature =>
                feature.Kind == CampaignMapFeatureKind.Conveyor) ||
            !factoryMap.MapFeatures.Any(feature =>
                feature.Kind == CampaignMapFeatureKind.Machine) ||
            !reserveMap.MapFeatures.Any(feature =>
                feature.Kind == CampaignMapFeatureKind.Rail) ||
            !reserveMap.MapFeatures.Any(feature =>
                feature.Kind == CampaignMapFeatureKind.Dome))
        {
            throw new InvalidOperationException("Campaign maps do not expose distinct layouts.");
        }
    }

    private static void TestIndependentCampaignSaveAndProfileIsolation()
    {
        CampaignProgress saveProgress = new();
        saveProgress.CompleteMission("audit-1", 150);
        saveProgress.SetActiveMission("audit-2");
        saveProgress.RecordExtraction(720, 0);
        saveProgress.TryPurchaseStashItem(0, 1);
        saveProgress.TryPurchaseStashItem(1, (int)CampaignWeaponKind.IronSword);
        saveProgress.TryPurchaseStashItem(1, (int)CampaignWeaponKind.Rifle);
        saveProgress.TryPurchaseStashItem(2, 1);
        CampaignSaveData saveData = saveProgress.CreateSaveData();
        string saveJson = JsonSerializer.Serialize(saveData);
        CampaignSaveData? loadedSaveData = JsonSerializer.Deserialize<CampaignSaveData>(saveJson);
        CampaignProgress loadedProgress = CampaignProgress.FromSaveData(loadedSaveData!);
        if (!loadedProgress.IsMissionCompleted("audit-1") ||
            loadedProgress.SuccessfulExtractions != saveProgress.SuccessfulExtractions ||
            loadedProgress.Iron != saveProgress.Iron ||
            loadedProgress.Gold != saveProgress.Gold ||
            loadedProgress.Diamond != saveProgress.Diamond ||
            loadedProgress.IronArmorCount != saveProgress.IronArmorCount ||
            loadedProgress.RifleCount != saveProgress.RifleCount ||
            loadedProgress.AssaultSupplyCount != saveProgress.AssaultSupplyCount ||
            loadedProgress.ActiveMissionId != "audit-2" ||
            loadedProgress.Level != saveProgress.Level)
        {
            throw new InvalidOperationException("Campaign progression save round-trip failed.");
        }

        CampaignProgress auditorProfile = new();
        CampaignProgress scavengerProfile = new();
        auditorProfile.CompleteMission("audit-1", 150);
        scavengerProfile.TryPurchaseStashItem(1, (int)CampaignWeaponKind.Rifle);
        if (!auditorProfile.IsMissionCompleted("audit-1") ||
            scavengerProfile.IsMissionCompleted("audit-1") ||
            auditorProfile.RifleCount != 0 ||
            scavengerProfile.RifleCount != 1)
        {
            throw new InvalidOperationException("Campaign faction profiles are not isolated.");
        }
    }

    private static void TestCampaignMerchantsAndScavengerFreeKit()
    {
        bool auditorBlackUnlocked = CampaignMerchantCatalog.IsUnlocked(
            RaidFaction.Auditors,
            CampaignMerchantType.BlackMarket,
            0,
            out _);
        bool auditorArmorLocked = !CampaignMerchantCatalog.IsUnlocked(
            RaidFaction.Auditors,
            CampaignMerchantType.Armor,
            0,
            out _);
        bool auditorArmorUnlocked = CampaignMerchantCatalog.IsUnlocked(
            RaidFaction.Auditors,
            CampaignMerchantType.Armor,
            1,
            out _);
        bool furrySupplierUnlocked = CampaignMerchantCatalog.IsUnlocked(
            RaidFaction.FurryGuard,
            CampaignMerchantType.Supplier,
            0,
            out _);
        bool scavengerSupplierLocked = !CampaignMerchantCatalog.IsUnlocked(
            RaidFaction.Scavengers,
            CampaignMerchantType.Supplier,
            5,
            out _);
        CampaignMerchantOffer blackStoneSword = CampaignMerchantCatalog
            .GetOffers(CampaignMerchantType.BlackMarket)
            .First(offer => offer.Group == 1 &&
                            offer.Variant == (int)CampaignWeaponKind.StoneSword);
        CampaignMerchantOffer supplierBow = CampaignMerchantCatalog
            .GetOffers(CampaignMerchantType.Supplier)
            .First(offer => offer.Group == 1 &&
                            offer.Variant == (int)CampaignWeaponKind.Bow);
        if (!auditorBlackUnlocked ||
            !auditorArmorLocked ||
            !auditorArmorUnlocked ||
            !furrySupplierUnlocked ||
            !scavengerSupplierLocked ||
            blackStoneSword.Iron != 15 ||
            supplierBow.Iron != 16)
        {
            throw new InvalidOperationException(
                "Campaign merchant unlock or pricing rules failed. " +
                $"black={auditorBlackUnlocked} armorLocked={auditorArmorLocked} " +
                $"armorUnlocked={auditorArmorUnlocked} supplier={furrySupplierUnlocked} " +
                $"scavLocked={scavengerSupplierLocked} blackStone={blackStoneSword.Iron} " +
                $"supplierBow={supplierBow.Iron}");
        }

        CampaignProgress scavengerKit = new();
        CampaignEquipmentSelection freeKitSelection = new();
        freeKitSelection.SetWeapon(0, CampaignWeaponKind.StoneSword);
        freeKitSelection.SetWeapon(1, CampaignWeaponKind.Bow);
        scavengerKit.TakeEquipmentFromStash(freeKitSelection);
        scavengerKit.TakeEquipmentFromStash(freeKitSelection);
        scavengerKit.GrantScavengerFreeKit();
        if (scavengerKit.StoneSwordCount != 1 ||
            scavengerKit.BowCount != 1 ||
            scavengerKit.BasicSupplyCount != 1)
        {
            throw new InvalidOperationException("Scavenger free starter kit was not granted.");
        }
    }

    private static void TestPieceGridQueriesAndBoundaries()
    {
        PieceGrid pieceGrid = new(GameWorld.WorldWidth, GameWorld.WorldHeight);
        MapPiece gridPieceA = new()
        {
            Bounds = new Rectangle(100, 100, 64, 64),
            Kind = PieceKind.Ground
        };
        MapPiece gridPieceB = new()
        {
            Bounds = new Rectangle(350, 350, 64, 64),
            Kind = PieceKind.Solid,
            IsPlaced = true
        };
        pieceGrid.Insert(gridPieceA);
        pieceGrid.Insert(gridPieceB);

        if (!pieceGrid.Query(new Rectangle(110, 110, 10, 10)).Contains(gridPieceA) ||
            pieceGrid.Query(new Rectangle(330, 330, 10, 10)).Contains(gridPieceA) ||
            !pieceGrid.Query(new Rectangle(360, 360, 10, 10)).Contains(gridPieceB))
        {
            throw new InvalidOperationException("PieceGrid returned incorrect candidates.");
        }

        // Test Query(Rectangle, List<MapPiece>) overload: clears stale items, deduplicates cross-cell piece, preserves insertion order.
        MapPiece crossCellPiece = new()
        {
            Bounds = new Rectangle(110, 110, 64, 64), // spans cells (0,0), (1,0), (0,1), (1,1) for CellSize=128
            Kind = PieceKind.Solid,
            IsPlaced = true
        };
        MapPiece negativeBoundaryPiece = new()
        {
            Bounds = new Rectangle(-20, -20, 64, 64),
            Kind = PieceKind.Ground
        };
        pieceGrid.Insert(crossCellPiece);
        pieceGrid.Insert(negativeBoundaryPiece);

        List<MapPiece> buffer = new() { gridPieceB };
        pieceGrid.Query(new Rectangle(100, 100, 100, 100), buffer);
        if (buffer.Count != 2 ||
            !ReferenceEquals(buffer[0], gridPieceA) ||
            !ReferenceEquals(buffer[1], crossCellPiece))
        {
            throw new InvalidOperationException(
                $"PieceGrid.Query(Rectangle, List<MapPiece>) failed cross-cell deduplication or ordering (count={buffer.Count}).");
        }

        // Negative coordinate query hitting partially-negative piece
        pieceGrid.Query(new Rectangle(-30, -30, 40, 40), buffer);
        if (buffer.Count != 1 || !ReferenceEquals(buffer[0], negativeBoundaryPiece))
        {
            throw new InvalidOperationException(
                $"PieceGrid.Query failed on negative coordinate overlap (count={buffer.Count}).");
        }

        // Completely out-of-bounds negative and positive queries should return empty without throwing
        pieceGrid.Query(new Rectangle(-200, -200, 32, 32), buffer);
        if (buffer.Count != 0)
        {
            throw new InvalidOperationException("PieceGrid.Query returned results for disjoint negative bounds.");
        }

        pieceGrid.Query(new Rectangle(GameWorld.WorldWidth + 50, GameWorld.WorldHeight + 50, 32, 32), buffer);
        if (buffer.Count != 0)
        {
            throw new InvalidOperationException("PieceGrid.Query returned results beyond world bounds.");
        }

        pieceGrid.Remove(gridPieceB);
        pieceGrid.Query(new Rectangle(360, 360, 10, 10), buffer);
        if (buffer.Contains(gridPieceB))
        {
            throw new InvalidOperationException("PieceGrid did not remove a piece.");
        }
    }

    private static void TestBeaconCaptureReset()
    {
        Beacon beaconReset = new() { RallyTimer = 2f, RallyUsed = true };
        beaconReset.Take(TeamColor.Blue);
        if (beaconReset.RallyTimer != 0f || beaconReset.RallyUsed)
        {
            throw new InvalidOperationException("Beacon capture did not reset rally state.");
        }
    }

    private static void TestNetherBlockBurn()
    {
        MethodInfo placeBlockAt = typeof(GameWorld).GetMethod(
            "PlaceBlockAt",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo updateNetherBlocks = typeof(GameWorld).GetMethod(
            "UpdateNetherBlocks",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        GameWorld netherWorld = new(20260806);
        netherWorld.StartGame(
            GameSessionType.SinglePlayer,
            TeamColor.Red,
            "NETHER",
            MapStyle.Nether,
            includeAi: false);
        Vector2 buildPosition = netherWorld.BaseSpawns[TeamColor.Red] + new Vector2(150f, 0f);
        bool placedForBurn = (bool)placeBlockAt.Invoke(netherWorld, new object[] { buildPosition, TeamColor.Red })!;
        MapPiece? burningBlock = netherWorld.Pieces.FirstOrDefault(piece => piece.IsPlaced);
        if (!placedForBurn || burningBlock == null || burningBlock.BurnTimer != Balance.NetherBlockBurnTime)
        {
            throw new InvalidOperationException("Nether placed block did not receive a burn timer.");
        }

        int revisionBeforeBurn = netherWorld.PlacedBlockRevision;
        updateNetherBlocks.Invoke(netherWorld, new object[] { Balance.NetherBlockBurnTime + 0.1f });
        if (netherWorld.Pieces.Contains(burningBlock) || netherWorld.PlacedBlockRevision <= revisionBeforeBurn)
        {
            throw new InvalidOperationException("Nether block did not burn away.");
        }
    }

    private static void TestNetherMeteorLifecycle()
    {
        MethodInfo placeBlockAt = typeof(GameWorld).GetMethod(
            "PlaceBlockAt",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        FieldInfo meteorTimer = typeof(GameWorld).GetField(
            "_netherMeteorTimer",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo updateNetherMeteors = typeof(GameWorld).GetMethod(
            "UpdateNetherMeteors",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo updateProjectiles = typeof(GameWorld).GetMethod(
            "UpdateProjectiles",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo explodeNetherMeteor = typeof(GameWorld).GetMethod(
            "ExplodeNetherMeteor",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        GameWorld netherWorld = new(20260806);
        netherWorld.StartGame(
            GameSessionType.SinglePlayer,
            TeamColor.Red,
            "NETHER",
            MapStyle.Nether,
            includeAi: false);
        meteorTimer.SetValue(netherWorld, 0f);
        updateNetherMeteors.Invoke(netherWorld, new object[] { 0.1f });
        if (!netherWorld.Projectiles.Any(projectile => projectile.Kind == ProjectileKind.Meteor))
        {
            throw new InvalidOperationException("Nether meteor warning was not created.");
        }

        Projectile meteorWarning = netherWorld.Projectiles.First(
            projectile => projectile.Kind == ProjectileKind.Meteor);
        float meteorWarningTime = meteorWarning.Fuse;
        updateProjectiles.Invoke(netherWorld, new object[] { meteorWarningTime + 0.01f });
        if (meteorWarning.Velocity.Y <= 0f || meteorWarning.Life <= 0f)
        {
            throw new InvalidOperationException("Nether meteor did not enter its falling phase.");
        }
        netherWorld.Projectiles.Clear();

        Vector2 impactPosition = new(1200f, 800f);
        netherWorld.Controlled.Position = impactPosition;
        netherWorld.Controlled.Health = netherWorld.Controlled.MaxHealth = 100f;
        bool placedAtImpact = (bool)placeBlockAt.Invoke(
            netherWorld,
            new object[] { impactPosition, TeamColor.Red })!;
        explodeNetherMeteor.Invoke(netherWorld, new object[] { impactPosition });
        if (netherWorld.Controlled.Health >= 100f ||
            (placedAtImpact && netherWorld.Pieces.Any(piece =>
                piece.IsPlaced && Vector2.DistanceSquared(piece.Center, impactPosition) <= 10f * 10f)))
        {
            throw new InvalidOperationException("Nether meteor impact did not damage or clear the target area.");
        }
    }

    private static void TestDesertAndFrozenMapEvents()
    {
        FieldInfo mapEventScheduleTimer = typeof(GameWorld).GetField(
            "_mapEventScheduleTimer",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo updateMapEvents = typeof(GameWorld).GetMethod(
            "UpdateMapEvents",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo getEventMovementSpeed = typeof(GameWorld).GetMethod(
            "GetMovementSpeed",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        GameWorld desertEventWorld = new(20260806);
        desertEventWorld.StartGame(
            GameSessionType.SinglePlayer,
            TeamColor.Red,
            "DESERT",
            MapStyle.Desert,
            includeAi: false);
        mapEventScheduleTimer.SetValue(desertEventWorld, 0f);
        updateMapEvents.Invoke(desertEventWorld, new object[] { 0.1f });
        if (desertEventWorld.ActiveMapEvent != MapEventKind.Sandstorm ||
            desertEventWorld.MapEventPhase != MapEventPhase.Warning)
        {
            throw new InvalidOperationException("Desert sandstorm warning did not start.");
        }
        updateMapEvents.Invoke(desertEventWorld, new object[] { Balance.DesertSandstormWarningTime + 0.1f });
        desertEventWorld.Controlled.Position = desertEventWorld.BaseSpawns[TeamColor.Red] + new Vector2(600f, 0f);
        float stormSpeed = (float)getEventMovementSpeed.Invoke(
            desertEventWorld,
            new object[] { desertEventWorld.Controlled })!;
        if (desertEventWorld.MapEventPhase != MapEventPhase.Active || stormSpeed >= Balance.PlayerSpeed)
        {
            throw new InvalidOperationException("Desert sandstorm did not slow players outside the base.");
        }

        GameWorld frozenEventWorld = new(20260806);
        frozenEventWorld.StartGame(
            GameSessionType.SinglePlayer,
            TeamColor.Red,
            "FROZEN",
            MapStyle.Frozen,
            includeAi: false);
        mapEventScheduleTimer.SetValue(frozenEventWorld, 0f);
        updateMapEvents.Invoke(frozenEventWorld, new object[] { 0.1f });
        updateMapEvents.Invoke(frozenEventWorld, new object[] { Balance.FrozenColdSnapWarningTime + 0.1f });
        frozenEventWorld.Controlled.Position = frozenEventWorld.BaseSpawns[TeamColor.Red] + new Vector2(600f, 0f);
        frozenEventWorld.Controlled.Health = 100f;
        updateMapEvents.Invoke(frozenEventWorld, new object[] { 0.6f });
        float coldSpeed = (float)getEventMovementSpeed.Invoke(
            frozenEventWorld,
            new object[] { frozenEventWorld.Controlled })!;
        if (frozenEventWorld.ActiveMapEvent != MapEventKind.ColdSnap ||
            frozenEventWorld.MapEventPhase != MapEventPhase.Active ||
            frozenEventWorld.Controlled.Health >= 100f ||
            coldSpeed >= Balance.PlayerSpeed)
        {
            throw new InvalidOperationException("Frozen cold snap did not slow and damage players.");
        }
    }

    private static void TestAllMapSpawnsSupported()
    {
        foreach (MapStyle style in Enum.GetValues<MapStyle>())
        {
            foreach (TeamColor team in Enum.GetValues<TeamColor>())
            {
                GameWorld world = new();
                world.StartGame(GameSessionType.SinglePlayer, team, "TEST", style);
                foreach (Player player in world.Players.Where(player => player.Alive))
                {
                    Point point = player.Position.ToPoint();
                    bool insideWorld = point.X >= 0 && point.X < GameWorld.WorldWidth &&
                                       point.Y >= 0 && point.Y < GameWorld.WorldHeight;
                    bool supported = world.Pieces.Any(piece =>
                        piece.Kind == PieceKind.Ground && piece.Bounds.Contains(point));
                    if (!insideWorld || !supported)
                    {
                        throw new InvalidOperationException(
                            $"{style}/{team}: {player.Name} spawned at {player.Position}");
                    }
                }
            }
        }
    }

    private static void TestDifficultyEasyAndHardStats()
    {
        GameWorld easyWorld = new();
        easyWorld.StartGame(
            GameSessionType.SinglePlayer,
            TeamColor.Red,
            "EASY",
            MapStyle.Meadow,
            difficulty: GameDifficulty.Easy);
        GameWorld hardWorld = new();
        hardWorld.StartGame(
            GameSessionType.SinglePlayer,
            TeamColor.Red,
            "HARD",
            MapStyle.Meadow,
            difficulty: GameDifficulty.Hard);

        if (easyWorld.Difficulty != GameDifficulty.Easy || easyWorld.Controlled.BeaconKits != 3)
        {
            throw new InvalidOperationException("Easy difficulty did not preserve player data.");
        }
        if (hardWorld.Difficulty != GameDifficulty.Hard || hardWorld.Controlled.BeaconKits != 1)
        {
            throw new InvalidOperationException("Hard difficulty did not apply AI starting data.");
        }

        MethodInfo getMovementSpeed = typeof(GameWorld).GetMethod(
            "GetMovementSpeed",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        easyWorld.Controlled.SpeedBoostTimer = 5f;
        hardWorld.Controlled.SpeedBoostTimer = 5f;
        float easySpeed = (float)getMovementSpeed.Invoke(easyWorld, new object[] { easyWorld.Controlled })!;
        float hardSpeed = (float)getMovementSpeed.Invoke(hardWorld, new object[] { hardWorld.Controlled })!;
        if (Math.Abs(easySpeed - 195f) > 0.01f || Math.Abs(hardSpeed - 120f) > 0.01f)
        {
            throw new InvalidOperationException("Hard difficulty movement speed is not using the AI value.");
        }

        MethodInfo attackTarget = typeof(GameWorld).GetMethod(
            "AttackTarget",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        Player easyTarget = easyWorld.Players.First(player => player.IsBot && player.Team != easyWorld.Controlled.Team);
        Player hardTarget = hardWorld.Players.First(player => player.IsBot && player.Team != hardWorld.Controlled.Team);
        easyTarget.Position = easyWorld.Controlled.Position;
        easyTarget.Health = easyTarget.MaxHealth = 100f;
        hardTarget.Position = hardWorld.Controlled.Position;
        hardTarget.Health = hardTarget.MaxHealth = 100f;
        attackTarget.Invoke(easyWorld, new object[] { easyWorld.Controlled, easyTarget });
        attackTarget.Invoke(hardWorld, new object[] { hardWorld.Controlled, hardTarget });
        if (Math.Abs(easyTarget.Health - 76f) > 0.01f || Math.Abs(hardTarget.Health - 82f) > 0.01f)
        {
            throw new InvalidOperationException("Difficulty melee stats are not using the expected player/AI values.");
        }
    }

    private static void TestAiGearUpgradeOrder()
    {
        MethodInfo tryAiBuyGear = typeof(GameWorld).GetMethod(
            "TryAiBuyGear",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        GameWorld gearWorld = new(20260806);
        gearWorld.StartGame(GameSessionType.SinglePlayer, TeamColor.Red, "GEAR-TEST", MapStyle.Meadow);
        gearWorld.Time = 30f;
        Player gearBot = gearWorld.Players.First(player => player.IsBot);
        gearBot.Position = gearWorld.BaseShops[gearBot.Team];
        gearBot.SwordLevel = 0;
        gearBot.ArmorLevel = 0;
        gearBot.Iron = 0;
        gearBot.Gold = 0;
        gearBot.Diamond = 20;
        gearBot.AiShopCooldown = 0f;
        tryAiBuyGear.Invoke(gearWorld, new object[] { gearBot });
        if (gearBot.SwordLevel != 0 || gearBot.ArmorLevel != 0 || gearBot.Diamond != 20)
        {
            throw new InvalidOperationException("AI skipped a prerequisite armor upgrade.");
        }

        gearBot.Iron = 10;
        gearBot.AiShopCooldown = 0f;
        tryAiBuyGear.Invoke(gearWorld, new object[] { gearBot });
        if (gearBot.SwordLevel != 1 || gearBot.Iron != 0)
        {
            throw new InvalidOperationException("AI did not buy the first sword upgrade.");
        }

        gearBot.Iron = 10;
        gearBot.AiShopCooldown = 0f;
        tryAiBuyGear.Invoke(gearWorld, new object[] { gearBot });
        if (!gearBot.HasScissors || gearBot.Iron != 0 || gearBot.ArmorLevel != 0)
        {
            throw new InvalidOperationException("AI did not prioritize scissors after the first sword upgrade.");
        }

        gearBot.Gold = 20;
        gearBot.AiShopCooldown = 0f;
        tryAiBuyGear.Invoke(gearWorld, new object[] { gearBot });
        if (gearBot.ArmorLevel != 1 || gearBot.Gold != 0)
        {
            throw new InvalidOperationException("AI did not buy the first armor upgrade.");
        }

        gearBot.Gold = 15;
        gearBot.AiShopCooldown = 0f;
        tryAiBuyGear.Invoke(gearWorld, new object[] { gearBot });
        if (gearBot.SwordLevel != 2 || gearBot.Gold != 0)
        {
            throw new InvalidOperationException("AI did not buy the second sword upgrade.");
        }

        gearBot.Diamond = 20;
        gearBot.AiShopCooldown = 0f;
        tryAiBuyGear.Invoke(gearWorld, new object[] { gearBot });
        if (gearBot.ArmorLevel != 2 || gearBot.Diamond != 0)
        {
            throw new InvalidOperationException("AI did not buy the second armor upgrade.");
        }

        gearBot.Diamond = 10;
        gearBot.AiShopCooldown = 0f;
        tryAiBuyGear.Invoke(gearWorld, new object[] { gearBot });
        if (gearBot.SwordLevel != 3 || gearBot.Diamond != 0)
        {
            throw new InvalidOperationException("AI did not buy the third sword upgrade.");
        }
    }

    private static void TestAiResourceCollectorWarehouseThreshold()
    {
        MethodInfo getBotGoal = typeof(GameWorld).GetMethod(
            "GetAiGoal",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        MethodInfo tryAiManageWarehouse = typeof(GameWorld).GetMethod(
            "TryAiManageWarehouse",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        GameWorld gearWorld = new(20260806);
        gearWorld.StartGame(GameSessionType.SinglePlayer, TeamColor.Red, "WAREHOUSE-TEST", MapStyle.Meadow);
        gearWorld.Time = 30f;

        Player collector = gearWorld.Players.First(player => player.IsBot && player.IsResourceCollector);
        collector.Position = gearWorld.MidResourcePoints[0];
        collector.Blocks = 32;
        collector.Iron = 23;
        collector.Gold = 0;
        collector.Diamond = 0;
        collector.AiWarehouseCooldown = 0f;
        gearWorld.TeamWarehouseCooldowns[collector.Team] = 0f;

        Vector2 collectorGoal = (Vector2)getBotGoal.Invoke(gearWorld, new object[] { collector })!;
        if (Vector2.Distance(collectorGoal, gearWorld.BaseWarehouses[collector.Team]) < 1f)
        {
            throw new InvalidOperationException("Resource collector returned to the warehouse too early.");
        }

        collector.Iron = 24;
        collectorGoal = (Vector2)getBotGoal.Invoke(gearWorld, new object[] { collector })!;
        if (Vector2.Distance(collectorGoal, gearWorld.BaseWarehouses[collector.Team]) > 1f)
        {
            throw new InvalidOperationException("Resource collector did not return to the warehouse at the new threshold.");
        }

        collector.Position = gearWorld.BaseWarehouses[collector.Team];
        collector.Gold = 8;
        tryAiManageWarehouse.Invoke(gearWorld, new object[] { collector });
        if (collector.Gold != 0 || gearWorld.TeamGoldStorage[collector.Team] < 8)
        {
            throw new InvalidOperationException("Resource collector did not deposit its inventory.");
        }
    }

    private static void TestMultiplayerSpawnPositions()
    {
        GameWorld spawnWorld = new();
        spawnWorld.StartGame(
            GameSessionType.Multiplayer,
            TeamColor.Red,
            "HOST",
            MapStyle.Meadow,
            includeAi: false,
            networkPlayerId: 0);
        Player spawnP1 = spawnWorld.AddNetworkPlayer(1, "P1", TeamColor.Red);
        Player spawnP2 = spawnWorld.AddNetworkPlayer(2, "P2", TeamColor.Red);
        Player spawnP3 = spawnWorld.AddNetworkPlayer(3, "P3", TeamColor.Red);
        Player[] spawnPlayers = { spawnWorld.Controlled, spawnP1, spawnP2, spawnP3 };
        float minimumSpawnDistance = Player.Radius * 2f;
        for (int i = 0; i < spawnPlayers.Length; i++)
        {
            for (int j = i + 1; j < spawnPlayers.Length; j++)
            {
                if (Vector2.Distance(spawnPlayers[i].Position, spawnPlayers[j].Position) < minimumSpawnDistance)
                {
                    throw new InvalidOperationException("Multiplayer players received overlapping spawn positions.");
                }
            }
        }
    }

    private static void TestMultiplayerAiUniqueNetworkIds()
    {
        GameWorld multiplayerWorld = new();
        multiplayerWorld.StartGame(
            GameSessionType.Multiplayer,
            TeamColor.Red,
            "HOST",
            MapStyle.Meadow,
            includeAi: false,
            networkPlayerId: 0);
        multiplayerWorld.FillMissingPlayersWithAi();
        int uniqueNetworkIds = multiplayerWorld.Players
            .Select(player => player.NetworkId)
            .Distinct()
            .Count();
        if (uniqueNetworkIds != multiplayerWorld.Players.Count)
        {
            throw new InvalidOperationException("Multiplayer AI network IDs are not unique.");
        }
    }

    private static void TestUiOpenAiSimulation()
    {
        GameWorld uiWorld = new();
        uiWorld.StartGame(GameSessionType.SinglePlayer, TeamColor.Red, "HOST", MapStyle.Meadow);
        uiWorld.Ui = UiMode.Shop;
        Player testAi = uiWorld.Players.First(player => player.IsBot && !player.IsGuard);
        testAi.Position = uiWorld.BaseSpawns[testAi.Team];
        Vector2 aiBefore = testAi.Position;
        for (int i = 0; i < 20; i++)
        {
            uiWorld.Update(
                new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 64.0)),
                new GameInput());
        }
        Vector2 aiAfter = testAi.Position;
        if (uiWorld.Time <= 0.2f || Vector2.Distance(aiBefore, aiAfter) < 1f)
        {
            throw new InvalidOperationException("AI simulation stopped while the local UI was open.");
        }
    }

    private static void TestUiOpenRemoteSimulationAndCommands()
    {
        GameWorld remoteWorld = new();
        remoteWorld.StartGame(
            GameSessionType.Multiplayer,
            TeamColor.Red,
            "HOST",
            MapStyle.Meadow,
            includeAi: false,
            networkPlayerId: 0);
        Player remotePlayer = remoteWorld.AddNetworkPlayer(1, "REMOTE", TeamColor.Blue);
        remoteWorld.SetNetworkInput(1, new GameInput { Move = new Vector2(1f, 0f) });
        remoteWorld.Ui = UiMode.Shop;
        Vector2 remoteBefore = remotePlayer.Position;
        for (int i = 0; i < 20; i++)
        {
            remoteWorld.Update(
                new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 64.0)),
                new GameInput());
        }
        if (Vector2.Distance(remoteBefore, remotePlayer.Position) < 10f)
        {
            throw new InvalidOperationException("Remote player stopped while the host UI was open.");
        }

        Player shopRemote = remoteWorld.AddNetworkPlayer(2, "SHOP-REMOTE", TeamColor.Blue);
        shopRemote.Position = remoteWorld.BaseShops[TeamColor.Blue];
        shopRemote.Iron = 6;
        remoteWorld.ApplyNetworkCommand(2, "buy", 1, 0);
        if (shopRemote.Blocks < 32 || shopRemote.Iron != 0)
        {
            throw new InvalidOperationException("Remote shop command did not execute on the host.");
        }
    }

    private static void TestRemotePickupItemAndAim()
    {
        GameWorld remoteWorld = new();
        remoteWorld.StartGame(
            GameSessionType.Multiplayer,
            TeamColor.Red,
            "HOST",
            MapStyle.Meadow,
            includeAi: false,
            networkPlayerId: 0);

        Player remotePlayer = remoteWorld.AddNetworkPlayer(1, "REMOTE", TeamColor.Blue);
        remoteWorld.Ui = UiMode.None;
        remoteWorld.Drops.Add(new ResourceDrop
        {
            Position = remotePlayer.Position,
            Kind = ResourceKind.Iron,
            Amount = 7,
            Life = 10f
        });
        remoteWorld.Update(
            new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 64.0)),
            new GameInput());
        if (remotePlayer.Iron < 7)
        {
            throw new InvalidOperationException("Remote player did not pick up a resource drop.");
        }

        Player remoteItemPlayer = remoteWorld.AddNetworkPlayer(4, "ITEM-REMOTE", TeamColor.Blue);
        remoteItemPlayer.Health = 50f;
        remoteItemPlayer.GoldenApples = 1;
        remoteWorld.SetNetworkInput(4, new GameInput
        {
            AttackPressed = true,
            SelectedItem = 2
        });
        remoteWorld.Update(
            new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 64.0)),
            new GameInput());
        if (remoteItemPlayer.GoldenApples != 0 || remoteItemPlayer.Health < 70f)
        {
            throw new InvalidOperationException("Remote player input did not use a golden apple on the host.");
        }

        Player remoteArcher = remoteWorld.AddNetworkPlayer(5, "BOW-REMOTE", TeamColor.Blue);
        remoteArcher.HasBow = true;
        remoteArcher.Arrows = 1;
        remoteWorld.Projectiles.Clear();
        remoteWorld.SetNetworkInput(5, new GameInput
        {
            AttackPressed = true,
            AimDirection = new Vector2(0f, -1f),
            SelectedItem = 4
        });
        remoteWorld.Update(
            new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 64.0)),
            new GameInput());
        Projectile? remoteArrow = remoteWorld.Projectiles.FirstOrDefault(
            projectile => projectile.Kind == ProjectileKind.Arrow && projectile.Owner == remoteArcher);
        if (remoteArrow == null || remoteArrow.Velocity.Y >= -300f)
        {
            throw new InvalidOperationException("Remote bow input did not use the mouse aim direction.");
        }

        Player remoteFireballer = remoteWorld.AddNetworkPlayer(6, "FIREBALL-REMOTE", TeamColor.Blue);
        remoteFireballer.Fireballs = 1;
        remoteWorld.Projectiles.Clear();
        remoteWorld.SetNetworkInput(6, new GameInput
        {
            AttackPressed = true,
            AimDirection = new Vector2(1f, 0f),
            SelectedItem = 6
        });
        remoteWorld.Update(
            new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 64.0)),
            new GameInput());
        Projectile? remoteFireball = remoteWorld.Projectiles.FirstOrDefault(
            projectile => projectile.Kind == ProjectileKind.Fireball && projectile.Owner == remoteFireballer);
        if (remoteFireball == null || remoteFireball.Velocity.X < 250f)
        {
            throw new InvalidOperationException("Remote fireball input did not use the mouse aim direction.");
        }
    }

    private static void TestCampaignSaveRepositoryCorruptPreservesFileAndResetBacksUp()
    {
        string tempDir = Path.Combine(
            Path.GetTempPath(),
            "BedwarsCampaignSaveTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            JsonCampaignSaveRepository repository = new(tempDir);
            string savePath = repository.GetSavePath(RaidFaction.Auditors);
            byte[] corruptedBytes = System.Text.Encoding.UTF8.GetBytes(
                "{ \"SchemaVersion\": 1, \"Level\": [corrupted_json");
            File.WriteAllBytes(savePath, corruptedBytes);

            CampaignSaveLoadResult loadResult = repository.Load(RaidFaction.Auditors);
            if (loadResult.Status != CampaignSaveLoadStatus.Corrupted ||
                !string.Equals(loadResult.FilePath, savePath, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(loadResult.ErrorMessage))
            {
                throw new InvalidOperationException(
                    $"Expected Corrupted load result, got status={loadResult.Status}, path={loadResult.FilePath}, error={loadResult.ErrorMessage}.");
            }

            byte[] afterLoadBytes = File.ReadAllBytes(savePath);
            if (!corruptedBytes.SequenceEqual(afterLoadBytes))
            {
                throw new InvalidOperationException(
                    "Corrupted campaign save file was modified or overwritten during Load.");
            }

            bool resetSucceeded = repository.TryReset(
                RaidFaction.Auditors,
                out CampaignProgress freshProgress,
                out string? resetError);
            if (!resetSucceeded || resetError != null || freshProgress == null)
            {
                throw new InvalidOperationException(
                    $"TryReset failed: succeeded={resetSucceeded}, error={resetError}.");
            }

            string[] backupFiles = Directory.GetFiles(tempDir, "*.bak");
            if (backupFiles.Length == 0 ||
                !backupFiles.Any(path => corruptedBytes.SequenceEqual(File.ReadAllBytes(path))))
            {
                throw new InvalidOperationException(
                    $"TryReset did not create a byte-identical .bak backup of the corrupted save (found {backupFiles.Length} .bak files).");
            }

            CampaignSaveLoadResult reloadedResult = repository.Load(RaidFaction.Auditors);
            if (reloadedResult.Status != CampaignSaveLoadStatus.Loaded ||
                reloadedResult.ErrorMessage != null ||
                reloadedResult.Progress.Level != 1)
            {
                throw new InvalidOperationException(
                    $"Reload after TryReset failed: status={reloadedResult.Status}, error={reloadedResult.ErrorMessage}, level={reloadedResult.Progress.Level}.");
            }

            CampaignSaveData? persistedData = JsonSerializer.Deserialize<CampaignSaveData>(File.ReadAllText(savePath));
            if (persistedData == null ||
                persistedData.SchemaVersion != 1 ||
                reloadedResult.Progress.CreateSaveData().SchemaVersion != 1)
            {
                throw new InvalidOperationException(
                    $"Reset save did not persist SchemaVersion == 1 (got {persistedData?.SchemaVersion}).");
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
