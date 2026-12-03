using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BedwarsGame;

public enum CampaignDialogueSpeaker
{
    Auditor,
    FurryGuard,
    Scavenger,
    YifanWang
}

public enum CampaignDialogueMood
{
    Neutral,
    Serious,
    Cold,
    Shocked,
    Angry,
    Smirk,
    Visor,
    Alert,
    Grin,
    Tired,
    Distressed,
    Glitch,
    Smile
}

public sealed record CampaignDialogueLine(
    CampaignDialogueSpeaker Speaker,
    CampaignDialogueMood Mood,
    string SpeakerTitle,
    string Text);

public sealed record CampaignChapter(
    string Id,
    string Name,
    string Description,
    MapStyle MapStyle,
    TeamColor Team,
    GameDifficulty Difficulty,
    bool IncludeAi = true,
    string Objective = "",
    int ExperienceReward = 100,
    RaidFaction Faction = RaidFaction.None,
    RaidObjectiveKind ObjectiveKind = RaidObjectiveKind.None,
    RaidLootKind RequiredLoot = RaidLootKind.None,
    int RequiredAmount = 0,
    RaidLootKind SecondaryLoot = RaidLootKind.None,
    RaidLootKind TertiaryLoot = RaidLootKind.None,
    string LocationName = "",
    string ExtractionName = "",
    float TimeLimit = 600f,
    bool GrantsInsurance = false,
    IReadOnlyList<CampaignDialogueLine>? BriefingLines = null,
    IReadOnlyList<CampaignDialogueLine>? RadioLines = null,
    IReadOnlyList<CampaignDialogueLine>? OutroLines = null);

public sealed record CampaignDefinition(
    string Id,
    string Name,
    string Description,
    IReadOnlyList<CampaignChapter> Chapters,
    RaidFaction Faction = RaidFaction.None,
    string EndingTitle = "",
    string EndingText = "");

public sealed class CampaignSaveData
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public int Level { get; set; } = 1;
    public int Experience { get; set; }
    public int Strength { get; set; } = 1;
    public int Vitality { get; set; } = 1;
    public int Agility { get; set; } = 1;
    public int EnemiesDefeated { get; set; }
    public int BedsDestroyed { get; set; }
    public int DataFragmentsBanked { get; set; }
    public int Iron { get; set; } = 100;
    public int Gold { get; set; } = 80;
    public int Diamond { get; set; } = 20;
    public int InsuranceTokens { get; set; } = 1;
    public int SuccessfulExtractions { get; set; }
    public int FailedExtractions { get; set; }
    public int InsuredItemsRecovered { get; set; }
    public bool InsuranceEnabled { get; set; } = true;
    public string ActiveMissionId { get; set; } = string.Empty;
    public int StoneSwordCount { get; set; }
    public int IronSwordCount { get; set; }
    public int DiamondSwordCount { get; set; }
    public int BowCount { get; set; }
    public int RifleCount { get; set; }
    public int HeavyRifleCount { get; set; }
    public int IronArmorCount { get; set; }
    public int DiamondArmorCount { get; set; }
    public int BasicSupplyCount { get; set; }
    public int AssaultSupplyCount { get; set; }
    public int HeavySupplyCount { get; set; }
    public List<string> CompletedMissionIds { get; set; } = new();
}

public interface ICampaignProvider
{
    IReadOnlyList<CampaignDefinition> GetCampaigns();
}

public readonly record struct CampaignStashItemKey(int Group, int Variant);

public sealed class CampaignProgress
{
    private readonly HashSet<string> _completedMissionIds = new();
    private readonly Dictionary<CampaignStashItemKey, int> _stashCounts = new();

    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int Strength { get; private set; } = 1;
    public int Vitality { get; private set; } = 1;
    public int Agility { get; private set; } = 1;
    public int EnemiesDefeated { get; private set; }
    public int BedsDestroyed { get; private set; }
    public int DataFragmentsBanked { get; private set; }
    public int Iron { get; private set; } = 100;
    public int Gold { get; private set; } = 80;
    public int Diamond { get; private set; } = 20;
    public int InsuranceTokens { get; private set; } = 1;
    public int SuccessfulExtractions { get; private set; }
    public int FailedExtractions { get; private set; }
    public int InsuredItemsRecovered { get; private set; }
    public bool InsuranceEnabled { get; private set; } = true;
    public string ActiveMissionId { get; private set; } = string.Empty;
    public int StoneSwordCount
    {
        get => GetStashCount(WeaponKey(CampaignWeaponKind.StoneSword));
        private set => SetStashCount(WeaponKey(CampaignWeaponKind.StoneSword), value);
    }
    public int IronSwordCount
    {
        get => GetStashCount(WeaponKey(CampaignWeaponKind.IronSword));
        private set => SetStashCount(WeaponKey(CampaignWeaponKind.IronSword), value);
    }
    public int DiamondSwordCount
    {
        get => GetStashCount(WeaponKey(CampaignWeaponKind.DiamondSword));
        private set => SetStashCount(WeaponKey(CampaignWeaponKind.DiamondSword), value);
    }
    public int BowCount
    {
        get => GetStashCount(WeaponKey(CampaignWeaponKind.Bow));
        private set => SetStashCount(WeaponKey(CampaignWeaponKind.Bow), value);
    }
    public int RifleCount
    {
        get => GetStashCount(WeaponKey(CampaignWeaponKind.Rifle));
        private set => SetStashCount(WeaponKey(CampaignWeaponKind.Rifle), value);
    }
    public int HeavyRifleCount
    {
        get => GetStashCount(WeaponKey(CampaignWeaponKind.HeavyRifle));
        private set => SetStashCount(WeaponKey(CampaignWeaponKind.HeavyRifle), value);
    }
    public int IronArmorCount
    {
        get => GetStashCount(ArmorKey(CampaignArmorOption.Iron));
        private set => SetStashCount(ArmorKey(CampaignArmorOption.Iron), value);
    }
    public int DiamondArmorCount
    {
        get => GetStashCount(ArmorKey(CampaignArmorOption.Diamond));
        private set => SetStashCount(ArmorKey(CampaignArmorOption.Diamond), value);
    }
    public int BasicSupplyCount
    {
        get => GetStashCount(SupplyKey(CampaignSupplyOption.Basic));
        private set => SetStashCount(SupplyKey(CampaignSupplyOption.Basic), value);
    }
    public int AssaultSupplyCount
    {
        get => GetStashCount(SupplyKey(CampaignSupplyOption.Assault));
        private set => SetStashCount(SupplyKey(CampaignSupplyOption.Assault), value);
    }
    public int HeavySupplyCount
    {
        get => GetStashCount(SupplyKey(CampaignSupplyOption.Heavy));
        private set => SetStashCount(SupplyKey(CampaignSupplyOption.Heavy), value);
    }
    public IReadOnlyCollection<string> CompletedMissionIds => _completedMissionIds;

    private static CampaignStashItemKey ArmorKey(CampaignArmorOption armor) => new(0, (int)armor);
    private static CampaignStashItemKey WeaponKey(CampaignWeaponKind weapon) => new(1, (int)weapon);
    private static CampaignStashItemKey SupplyKey(CampaignSupplyOption supply) => new(2, (int)supply);

    private int GetStashCount(CampaignStashItemKey key)
    {
        return _stashCounts.TryGetValue(key, out int count) ? count : 0;
    }

    private void SetStashCount(CampaignStashItemKey key, int value)
    {
        int clamped = Math.Max(0, value);
        if (clamped == 0)
        {
            _stashCounts.Remove(key);
        }
        else
        {
            _stashCounts[key] = clamped;
        }
    }

    private void AdjustStashCount(CampaignStashItemKey key, int delta)
    {
        if (delta == 0 || !IsValidStashItem(key.Group, key.Variant))
        {
            return;
        }
        SetStashCount(key, GetStashCount(key) + delta);
    }

    private void EnsureMinimumStashCount(CampaignStashItemKey key, int minimum)
    {
        if (GetStashCount(key) < minimum)
        {
            SetStashCount(key, minimum);
        }
    }

    public int ExperienceToNextLevel => 100 + (Level - 1) * 50;
    public float DamageBonus => (Strength - 1) * 2f;
    public int MaxHealthBonus => (Vitality - 1) * 10;
    public float MoveSpeedMultiplier => 1f + (Agility - 1) * 0.035f;

    public int AwardExperience(int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        Experience += amount;
        int levelsGained = 0;
        while (Experience >= ExperienceToNextLevel)
        {
            Experience -= ExperienceToNextLevel;
            Level++;
            Strength++;
            Vitality++;
            Agility++;
            levelsGained++;
        }

        return levelsGained;
    }

    public void RecordEnemyDefeat()
    {
        EnemiesDefeated++;
    }

    public void RecordBedDestroyed()
    {
        BedsDestroyed++;
    }

    public bool IsMissionCompleted(string missionId)
    {
        return _completedMissionIds.Contains(missionId);
    }

    public bool CompleteMission(string missionId, int reward)
    {
        bool firstCompletion = _completedMissionIds.Add(missionId);
        if (firstCompletion)
        {
            AwardExperience(reward);
        }
        return firstCompletion;
    }

    public void RecordExtraction(int lootValue, int insuranceValue)
    {
        SuccessfulExtractions++;
        DataFragmentsBanked += Math.Max(0, lootValue);
        if (insuranceValue > 0)
        {
            InsuranceTokens = Math.Min(5, InsuranceTokens + 1);
        }
    }

    public int RecordFailure(int insuredValue)
    {
        FailedExtractions++;
        if (InsuranceEnabled && insuredValue > 0 && InsuranceTokens > 0)
        {
            DataFragmentsBanked += insuredValue;
            InsuredItemsRecovered += insuredValue;
            InsuranceTokens--;
            return insuredValue;
        }

        return 0;
    }

    public void SetInsuranceEnabled(bool enabled)
    {
        InsuranceEnabled = enabled;
    }

    public void AddInsuranceToken(int amount = 1)
    {
        InsuranceTokens = Math.Clamp(InsuranceTokens + amount, 0, 5);
    }

    public void SetActiveMission(string missionId)
    {
        ActiveMissionId = missionId ?? string.Empty;
    }

    public int GetEquipmentCount(
        int slot,
        CampaignEquipmentSelection equipment)
    {
        return slot switch
        {
            0 => equipment.Armor == CampaignArmorOption.None
                ? 1
                : GetStashCount(ArmorKey(equipment.Armor)),
            1 or 2 or 3 => equipment.GetWeapon(slot - 1) == CampaignWeaponKind.None
                ? 1
                : GetWeaponStashCount(equipment.GetWeapon(slot - 1)),
            4 => GetStashCount(SupplyKey(ResolveSupplyOption(equipment.Supplies))),
            _ => 0
        };
    }

    public bool HasEquipmentInStash(CampaignEquipmentSelection equipment)
    {
        if (GetEquipmentCount(0, equipment) <= 0 ||
            GetEquipmentCount(4, equipment) <= 0)
        {
            return false;
        }

        int[] required = new int[7];
        bool hasWeapon = false;
        for (int slot = 1; slot <= 3; slot++)
        {
            CampaignWeaponKind weapon = equipment.GetWeapon(slot - 1);
            if (weapon == CampaignWeaponKind.None)
            {
                continue;
            }
            hasWeapon = true;
            required[(int)weapon]++;
        }
        for (int weaponIndex = 1; weaponIndex < required.Length; weaponIndex++)
        {
            if (required[weaponIndex] > GetWeaponStashCount(
                    (CampaignWeaponKind)weaponIndex))
            {
                return false;
            }
        }
        return hasWeapon;
    }

    public bool HasEquipmentForSlot(
        int slot,
        CampaignEquipmentSelection equipment)
    {
        if (slot == 0)
        {
            return GetEquipmentCount(0, equipment) > 0;
        }
        if (slot == 4)
        {
            return GetEquipmentCount(4, equipment) > 0;
        }
        if (slot is not (1 or 2 or 3))
        {
            return false;
        }

        CampaignWeaponKind weapon = equipment.GetWeapon(slot - 1);
        if (weapon == CampaignWeaponKind.None)
        {
            return true;
        }
        int required = 0;
        for (int i = 0; i < 3; i++)
        {
            if (equipment.GetWeapon(i) == weapon)
            {
                required++;
            }
        }
        return required <= GetWeaponStashCount(weapon);
    }

    private int GetWeaponStashCount(CampaignWeaponKind weapon)
    {
        return IsValidStashItem(1, (int)weapon)
            ? GetStashCount(WeaponKey(weapon))
            : 0;
    }

    private static CampaignSupplyOption ResolveSupplyOption(CampaignSupplyOption supplies)
    {
        return IsValidStashItem(2, (int)supplies)
            ? supplies
            : CampaignSupplyOption.Basic;
    }

    public bool TakeEquipmentFromStash(CampaignEquipmentSelection equipment)
    {
        if (!HasEquipmentInStash(equipment))
        {
            return false;
        }

        AdjustEquipmentStash(equipment, -1);
        return true;
    }

    public void ReturnEquipmentToStash(CampaignEquipmentSelection equipment)
    {
        AdjustEquipmentStash(equipment, 1);
    }

    private void AdjustEquipmentStash(CampaignEquipmentSelection equipment, int delta)
    {
        if (equipment.Armor != CampaignArmorOption.None)
        {
            AdjustStashCount(ArmorKey(equipment.Armor), delta);
        }

        for (int slot = 0; slot < 3; slot++)
        {
            CampaignWeaponKind weapon = equipment.GetWeapon(slot);
            if (delta < 0)
            {
                ConsumeWeapon(weapon);
            }
            else if (delta > 0)
            {
                ReturnWeapon(weapon);
            }
        }

        AdjustStashCount(SupplyKey(ResolveSupplyOption(equipment.Supplies)), delta);
    }

    public bool TryPurchaseStashItem(int group, int variant)
    {
        (int iron, int gold, int diamond) =
            CampaignEquipmentInfo.StashItemCost(group, variant);
        return TryPurchaseStashItemAtPrice(group, variant, iron, gold, diamond);
    }

    public bool TryPurchaseStashItemAtPrice(
        int group,
        int variant,
        int iron,
        int gold,
        int diamond)
    {
        if (iron < 0 || gold < 0 || diamond < 0)
        {
            return false;
        }
        if (!IsValidStashItem(group, variant))
        {
            return false;
        }
        if (Iron < iron || Gold < gold || Diamond < diamond)
        {
            return false;
        }
        if (!AddStashItem(group, variant))
        {
            return false;
        }

        Iron -= iron;
        Gold -= gold;
        Diamond -= diamond;
        return true;
    }

    private static bool IsValidStashItem(int group, int variant)
    {
        return group switch
        {
            0 => variant is 1 or 2,
            1 => variant is >= (int)CampaignWeaponKind.StoneSword
                            and <= (int)CampaignWeaponKind.HeavyRifle,
            2 => variant is 0 or 1 or 2,
            _ => false
        };
    }

    private bool AddStashItem(int group, int variant)
    {
        if (!IsValidStashItem(group, variant))
        {
            return false;
        }

        AdjustStashCount(new CampaignStashItemKey(group, variant), 1);
        return true;
    }

    private void ConsumeWeapon(CampaignWeaponKind weapon)
    {
        AdjustStashCount(WeaponKey(weapon), -1);
    }

    private void ReturnWeapon(CampaignWeaponKind weapon)
    {
        AdjustStashCount(WeaponKey(weapon), 1);
    }

    public void AddRaidResources(int iron, int gold, int diamond)
    {
        Iron = Math.Max(0, Iron + iron);
        Gold = Math.Max(0, Gold + gold);
        Diamond = Math.Max(0, Diamond + diamond);
    }

    public void GrantScavengerFreeKit()
    {
        EnsureMinimumStashCount(WeaponKey(CampaignWeaponKind.StoneSword), 1);
        EnsureMinimumStashCount(WeaponKey(CampaignWeaponKind.Bow), 1);
        EnsureMinimumStashCount(SupplyKey(CampaignSupplyOption.Basic), 1);
    }

    public CampaignSaveData CreateSaveData()
    {
        return new CampaignSaveData
        {
            SchemaVersion = CampaignSaveData.CurrentSchemaVersion,
            Level = Level,
            Experience = Experience,
            Strength = Strength,
            Vitality = Vitality,
            Agility = Agility,
            EnemiesDefeated = EnemiesDefeated,
            BedsDestroyed = BedsDestroyed,
            DataFragmentsBanked = DataFragmentsBanked,
            Iron = Iron,
            Gold = Gold,
            Diamond = Diamond,
            InsuranceTokens = InsuranceTokens,
            SuccessfulExtractions = SuccessfulExtractions,
            FailedExtractions = FailedExtractions,
            InsuredItemsRecovered = InsuredItemsRecovered,
            InsuranceEnabled = InsuranceEnabled,
            ActiveMissionId = ActiveMissionId,
            StoneSwordCount = StoneSwordCount,
            IronSwordCount = IronSwordCount,
            DiamondSwordCount = DiamondSwordCount,
            BowCount = BowCount,
            RifleCount = RifleCount,
            HeavyRifleCount = HeavyRifleCount,
            IronArmorCount = IronArmorCount,
            DiamondArmorCount = DiamondArmorCount,
            BasicSupplyCount = BasicSupplyCount,
            AssaultSupplyCount = AssaultSupplyCount,
            HeavySupplyCount = HeavySupplyCount,
            CompletedMissionIds = _completedMissionIds.ToList()
        };
    }

    public static CampaignProgress FromSaveData(CampaignSaveData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.SchemaVersion > CampaignSaveData.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"不支持的战役存档版本 v{data.SchemaVersion}（当前仅支持 v{CampaignSaveData.CurrentSchemaVersion} 及以下版本）。");
        }

        // SchemaVersion <= 0 的旧版存档按 v1 兼容读取
        CampaignProgress progress = new()
        {
            Level = Math.Max(1, data.Level),
            Experience = Math.Max(0, data.Experience),
            Strength = Math.Max(1, data.Strength),
            Vitality = Math.Max(1, data.Vitality),
            Agility = Math.Max(1, data.Agility),
            EnemiesDefeated = Math.Max(0, data.EnemiesDefeated),
            BedsDestroyed = Math.Max(0, data.BedsDestroyed),
            DataFragmentsBanked = Math.Max(0, data.DataFragmentsBanked),
            Iron = Math.Max(0, data.Iron),
            Gold = Math.Max(0, data.Gold),
            Diamond = Math.Max(0, data.Diamond),
            InsuranceTokens = Math.Clamp(data.InsuranceTokens, 0, 5),
            SuccessfulExtractions = Math.Max(0, data.SuccessfulExtractions),
            FailedExtractions = Math.Max(0, data.FailedExtractions),
            InsuredItemsRecovered = Math.Max(0, data.InsuredItemsRecovered),
            InsuranceEnabled = data.InsuranceEnabled,
            ActiveMissionId = data.ActiveMissionId ?? string.Empty,
            StoneSwordCount = Math.Max(0, data.StoneSwordCount),
            IronSwordCount = Math.Max(0, data.IronSwordCount),
            DiamondSwordCount = Math.Max(0, data.DiamondSwordCount),
            BowCount = Math.Max(0, data.BowCount),
            RifleCount = Math.Max(0, data.RifleCount),
            HeavyRifleCount = Math.Max(0, data.HeavyRifleCount),
            IronArmorCount = Math.Max(0, data.IronArmorCount),
            DiamondArmorCount = Math.Max(0, data.DiamondArmorCount),
            BasicSupplyCount = Math.Max(0, data.BasicSupplyCount),
            AssaultSupplyCount = Math.Max(0, data.AssaultSupplyCount),
            HeavySupplyCount = Math.Max(0, data.HeavySupplyCount)
        };
        foreach (string missionId in data.CompletedMissionIds ?? new List<string>())
        {
            if (!string.IsNullOrWhiteSpace(missionId))
            {
                progress._completedMissionIds.Add(missionId);
            }
        }
        return progress;
    }
}

public static class CampaignDefaults
{
    private static CampaignDialogueLine Line(
        CampaignDialogueSpeaker speaker,
        CampaignDialogueMood mood,
        string speakerTitle,
        string text)
    {
        return new CampaignDialogueLine(speaker, mood, speakerTitle, text);
    }

    public static IReadOnlyList<CampaignDefinition> CreateRaidCampaigns()
    {
        return new[]
        {
            new CampaignDefinition(
                "auditors",
                "清算者 · 合规审计",
                "距 OurWorld 停机清档仅剩 72 小时。在三方冷战彻底失控前，锁定离线鉴权、隐私越界与违规运营的完整证据链——只是每一份铁证背后，似乎都藏着另一张面孔。",
                new[]
                {
                    RaidChapter(
                        "audit-1",
                        "第一章：收集证据",
                        "停机倒计时第 72 小时。在主城土豆广场搜集 5 份违规建筑截图，顺带回收散落的盗版客户端凭证，从正门或后门撤离。",
                        MapStyle.Meadow,
                        RaidFaction.Auditors,
                        RaidObjectiveKind.CollectLoot,
                        RaidLootKind.BuildingScreenshot,
                        5,
                        "主城·土豆广场",
                        "正门 / 后门",
                        secondaryLoot: RaidLootKind.PirateCredential,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Serious,
                                "清算者 · 审计特派员",
                                "机房停机倒计时 72 小时。土豆广场的违规建筑与离线模式漏洞必须今天就地固定证据。"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Cold,
                                "清算者 · 审计特派员",
                                "顺手带回流通在广场上的盗版客户端凭证——这足以把『纵容离线黑户』写进首轮违规报告。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Angry,
                                "福瑞卫队 · 截获频道",
                                "广场外围又摸进来带截屏器的外人！全体执勤组封锁正门，别让他们拍走一张图！")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Neutral,
                                "清算者 · 审计特派员",
                                "奇怪……这张离线鉴权卡的备注只有一行小字：『室友买不起正版，先开个白名单别踢他』？"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Cold,
                                "清算者 · 审计特派员",
                                "动机不影响定性。善意开的漏洞照样违反 EULA，收好截图，准备撤离。")
                        }),
                    RaidChapter(
                        "audit-2",
                        "第二章：日志审计",
                        "倒计时第 54 小时。潜入已半荒废的机械动力工厂，取得核心服务器日志，并顺带清查被拆毁的机械动力零件与服主残稿。",
                        MapStyle.Desert,
                        RaidFaction.Auditors,
                        RaidObjectiveKind.CollectLoot,
                        RaidLootKind.ServerLog,
                        1,
                        "机械动力工厂",
                        "矿车轨道",
                        secondaryLoot: RaidLootKind.MachineryPart,
                        tertiaryLoot: RaidLootKind.AloneDiary,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Serious,
                                "清算者 · 审计特派员",
                                "主城只是表层。机械动力工厂的控制台保留着过去半年的完整服务器日志，必须完整导出。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Smirk,
                                "拾荒者 · 残片掮客",
                                "哟，穿制服的也来翻垃圾？01 号车头刚被我们拆成散件，你要的日志大概压在齿轮堆底下。"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Cold,
                                "清算者 · 审计特派员",
                                "产线零件和服主私密记录一并封存。别和拾荒者纠缠，拿完日志走矿车轨道。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Tired,
                                "一帆王 · 孤独日记残页",
                                "『01 号火车头就差最后一组齿轮了。等室友考完试上线，带大伙沿着主城环线跑一圈。』"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Shocked,
                                "清算者 · 审计特派员",
                                "这根本不是什么商业刷物产线……整座工厂的齿轮早被拾荒者拆空倒卖了，日记只剩半本。")
                        }),
                    RaidChapter(
                        "audit-3",
                        "第三章：电话录音",
                        "倒计时第 36 小时。深入离线深渊操作中心，夺取流传已久的电话录音文件，并比对现场遗留的孤独日记。",
                        MapStyle.Nether,
                        RaidFaction.Auditors,
                        RaidObjectiveKind.CollectLoot,
                        RaidLootKind.PhoneRecording,
                        1,
                        "离线深渊",
                        "报警回执",
                        secondaryLoot: RaidLootKind.AloneDiary,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Serious,
                                "清算者 · 审计特派员",
                                "线报称一帆王在离线深渊留过一段威胁查水表的电话录音。拿到原档，我们就能直接走终审。"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Neutral,
                                "清算者 · 审计特派员",
                                "黑市商人给的坐标很准，但深渊里同时混进了福瑞卫队和拾荒者，全员保持静默。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Distressed,
                                "一帆王 · 电话录音原档",
                                "『……喂，机房客服吗？这个月托管费能不能宽限三天？行吧，报错和续费我都明天再搞……』"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Shocked,
                                "清算者 · 审计特派员",
                                "什么？网上疯传的『明天再搞』根本不是恐吓，只是机房欠费催缴时的敷衍？可剪辑版已经发出去了……")
                        }),
                    RaidChapter(
                        "audit-4",
                        "第四章：完整证据链",
                        "倒计时第 18 小时。三方冷战演变为全面抢档：你必须同时集齐服务器日志、电话录音与玩家 IP 数据库，从离线深渊强行撤离。",
                        MapStyle.Nether,
                        RaidFaction.Auditors,
                        RaidObjectiveKind.EvidenceChain,
                        RaidLootKind.ServerLog,
                        1,
                        "离线深渊",
                        "删库跑路",
                        secondaryLoot: RaidLootKind.PhoneRecording,
                        tertiaryLoot: RaidLootKind.IpDatabase,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Cold,
                                "清算者 · 审计特派员",
                                "真相如何已经不重要了。审批流程已经启动，缺少日志、录音、IP 库任何一环都会让行动前功尽弃。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Smirk,
                                "福瑞卫队 · 秩序督察",
                                "审计官，你以为你在审判服主？真正动用 IP 库封人的早就不止他一个了。"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Serious,
                                "清算者 · 审计特派员",
                                "那就把整条证据链连根拔起。全员集齐三件核心证物，向删库跑路通道突围。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Shocked,
                                "清算者 · 审计特派员",
                                "IP 数据库近 48 小时的查询记录全是福瑞卫队子账号发起的！一帆王的根权限早被架空了。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 公共频段",
                                "顺带一提，给你们悬赏证据、给卫队卖子弹、给我办保险的，全是一个黑市账房。祝清算愉快！")
                        }),
                    RaidChapter(
                        "audit-5",
                        "第五章：最终审计",
                        "倒计时最后 3 小时。携带完整证据链突入报警回执撤离点，顶住一帆王残余定位脚本与各方截杀，亲手敲下停服法槌。",
                        MapStyle.Nether,
                        RaidFaction.Auditors,
                        RaidObjectiveKind.EvidenceChain,
                        RaidLootKind.ServerLog,
                        1,
                        "离线深渊",
                        "报警回执",
                        secondaryLoot: RaidLootKind.PhoneRecording,
                        tertiaryLoot: RaidLootKind.IpDatabase,
                        grantsInsurance: true,
                        timeLimit: 720f,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Cold,
                                "清算者 · 审计特派员",
                                "距离机房彻底断电只剩三小时。把日志、录音和 IP 数据库送进报警回执通道，一切就会归于合规。"),
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Glitch,
                                "一帆王 · 自动防御回声",
                                "『[离线守护进程] 检测到异常导出……等一下，至少让我把 01 号火车的存档……明天再……』"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Serious,
                                "清算者 · 审计特派员",
                                "没有明天了。执行最终清算，活着把回执带出去。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Neutral,
                                "清算者 · 审计特派员",
                                "定位打击只是老旧的自动防扒库脚本，他本人甚至没在线……可程序已经停不下来了。"),
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Smile,
                                "一帆王 · 存档末行留言",
                                "『如果哪天这里关服了，记得把土豆广场的灯关掉。谢谢大家陪我玩过。』")
                        },
                        outroLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Cold,
                                "清算者 · 审计特派员",
                                "举报回执已签收，OurWorld 域名与镜像在 72 小时倒计时归零前被永久封禁。"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Shocked,
                                "清算者 · 审计特派员",
                                "卷宗合上时我又看了一眼那张离线鉴权卡——他只是想让买不起正版的室友一起上车。"),
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Tired,
                                "一帆王 · 离线留言",
                                "『算了，本来欠费也撑不到下周了。只是广场上还有人在等我明天再搞……』"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Neutral,
                                "清算者 · 审计特派员",
                                "合规报告满分结案。只是屏幕黑下去以后，没有一个人真正赢了。")
                        })
                },
                RaidFaction.Auditors,
                "清算",
                "完整证据链送达，OurWorld 在停机前夕被永久封禁。你证明了离线鉴权卡、欠费录音与失控的 IP 库皆违规——却也亲手碾碎了那个留给室友的『明天再搞』。"),
            new CampaignDefinition(
                "furry-guard",
                "福瑞卫队 · 忠诚考验",
                "停机危机倒计时 72 小时。土豆广场容不下举报者与盗版贼——以守护地球与服主之名清场，哪怕最后站在控制台后面的，不再是一帆王本人。",
                new[]
                {
                    RaidChapter(
                        "loyalty-1",
                        "第一章：举报入侵者",
                        "停机倒计时第 72 小时。清剿 3 名潜入土豆广场的敌对分子，收缴流传的盗版客户端凭证，随后从后门撤离。",
                        MapStyle.Meadow,
                        RaidFaction.FurryGuard,
                        RaidObjectiveKind.DefeatEnemies,
                        RaidLootKind.None,
                        3,
                        "主城·土豆广场",
                        "后门",
                        secondaryLoot: RaidLootKind.PirateCredential,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Angry,
                                "福瑞卫队 · 秩序督察",
                                "清算者和拾荒者趁着服主失联摸进了土豆广场！敢在我们的世界里偷拍，一个都别放跑。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Visor,
                                "福瑞卫队 · 秩序督察",
                                "面罩识别已上线。击溃 3 名入侵者，把他们兜里的盗版客户端凭证全扣下来当叛徒罪证。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Neutral,
                                "福瑞卫队 · 秩序督察",
                                "咦，这张离线鉴权卡上的白名单备注居然是一帆王亲笔？写着『给 302 室友留的』……"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Smirk,
                                "福瑞卫队 · 秩序督察",
                                "服主太心软了才会招来清算者。这种备注不必上报，以后白名单由卫队统一审批。")
                        }),
                    RaidChapter(
                        "loyalty-2",
                        "第二章：守卫主城",
                        "倒计时第 56 小时。在查 IP 风暴席卷广场时稳住防线，击败 5 名趁乱洗劫的拾荒者，并回收外泄的违规建筑截图。",
                        MapStyle.Meadow,
                        RaidFaction.FurryGuard,
                        RaidObjectiveKind.DefeatEnemies,
                        RaidLootKind.None,
                        5,
                        "主城·土豆广场",
                        "正门",
                        secondaryLoot: RaidLootKind.BuildingScreenshot,
                        timeLimit: 720f,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Angry,
                                "福瑞卫队 · 秩序督察",
                                "拾荒者趁着全服查 IP 警报冲进了主城！守住广场，把这群吸血鬼打出去。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 残片掮客",
                                "卫队老爷别演了，你们军需官昨天还在黑市高价收违规截图呢，谁干净啊？"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Visor,
                                "福瑞卫队 · 秩序督察",
                                "少听造谣！击败 5 名拾荒者，把散落的截图全部没收归档，正门撤离。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Smirk,
                                "福瑞卫队 · 秩序督察",
                                "这些违规截图别销毁——留着当筹码，广场上谁敢质疑卫队执勤，就拿它定性『内鬼』。"),
                            Line(
                                CampaignDialogueSpeaker.Auditor,
                                CampaignDialogueMood.Cold,
                                "清算者 · 截获频道",
                                "有意思，喊着护服最响的人，手里囤的黑料比审计组还多。")
                        }),
                    RaidChapter(
                        "loyalty-3",
                        "第三章：查 IP 训练",
                        "倒计时第 38 小时。进驻机械动力工厂接管服务器日志，使用间谍识破器扫描潜伏目标，顺带扣押散落的机械动力零件。",
                        MapStyle.Desert,
                        RaidFaction.FurryGuard,
                        RaidObjectiveKind.ScanWithLog,
                        RaidLootKind.ServerLog,
                        1,
                        "机械动力工厂",
                        "流水线尽头",
                        secondaryLoot: RaidLootKind.MachineryPart,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Visor,
                                "福瑞卫队 · 秩序督察",
                                "服主已经 30 个小时没回消息了。今天开始，机械动力工厂的服务器日志由卫队接管。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Neutral,
                                "福瑞卫队 · 秩序督察",
                                "拿到日志后立刻启用识破器，把混在产线里拆火车零件的拾荒者全标出来。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Angry,
                                "福瑞卫队 · 秩序督察",
                                "01 号火车头被拆得只剩空壳和几枚机械动力零件！那群拾荒者连服主的纪念车都敢卖。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Smirk,
                                "福瑞卫队 · 秩序督察",
                                "不过日志里的管理令牌还在。既然服主不管事，这批扫描权限先绑定到卫队终端上。")
                        }),
                    RaidChapter(
                        "loyalty-4",
                        "第四章：明天再搞",
                        "倒计时第 20 小时。深渊警报与『明天再搞』停滞潮同时爆发，在离线深渊撑到撤离通道开启，并找回散落的孤独日记与电话录音。",
                        MapStyle.Nether,
                        RaidFaction.FurryGuard,
                        RaidObjectiveKind.SurviveEvent,
                        RaidLootKind.None,
                        1,
                        "离线深渊",
                        "删库跑路",
                        secondaryLoot: RaidLootKind.AloneDiary,
                        tertiaryLoot: RaidLootKind.PhoneRecording,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Neutral,
                                "福瑞卫队 · 秩序督察",
                                "深渊广播一直在循环服主那句『明天再搞』，卫队上下都把这当成死守待援的命令。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Visor,
                                "福瑞卫队 · 秩序督察",
                                "不管外面怎么传机房要停，先在深渊事件里活下来，把现场的录音和日记带回去核实。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Distressed,
                                "一帆王 · 电话录音残段",
                                "『……欠费通知我看到了，真的凑不齐，明天再搞吧……求你别今晚拔网线……』"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Smirk,
                                "福瑞卫队 · 秩序督察",
                                "原来『明天再搞』不是什么反攻暗号，他连机房电费都交不起了。很好，那这个世界该换新主人了。")
                        }),
                    RaidChapter(
                        "loyalty-5",
                        "第五章：高傲的地球",
                        "倒计时最后 2 小时。以『保卫服务器核心』之名清场离线深渊，携带服务器日志、玩家 IP 数据库与孤独日记，接管最高权限。",
                        MapStyle.Nether,
                        RaidFaction.FurryGuard,
                        RaidObjectiveKind.ProtectCore,
                        RaidLootKind.ServerLog,
                        1,
                        "离线深渊",
                        "报警回执",
                        secondaryLoot: RaidLootKind.IpDatabase,
                        tertiaryLoot: RaidLootKind.AloneDiary,
                        grantsInsurance: true,
                        timeLimit: 720f,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Visor,
                                "福瑞卫队 · 秩序督察",
                                "核心机柜就在前方。守住核心并带出服务器日志，顺手把 IP 数据库镜像一并装进卫队私钥。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Smirk,
                                "福瑞卫队 · 秩序督察",
                                "一帆王太软弱，守不住这颗高傲的地球。从今晚起，由我们来决定谁配留在白名单里。"),
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Glitch,
                                "一帆王 · 终端残影",
                                "『……你们把我的 OP 密码改了？等等，别动玩家 IP 表，那只是防刷屏插件自动存的……』")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Angry,
                                "福瑞卫队 · 秩序督察",
                                "清算者想删库，拾荒者想拆骨，只有我们把服务器搬上了新节点——闭嘴，继续清场！"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Visor,
                                "福瑞卫队 · 秩序督察",
                                "根权限移交 100%。从这一秒开始，不再需要一帆王了。")
                        },
                        outroLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Visor,
                                "福瑞卫队 · 新任总管",
                                "镜像迁移完成。OurWorld 换了个域名重新上线，所有管理员密钥已全部收归卫队。"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Smirk,
                                "福瑞卫队 · 新任总管",
                                "至于那本孤独日记？烧了吧。新秩序不需要一个只会说『明天再搞』的软弱服主。"),
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Tired,
                                "一帆王 · 被踢出记录",
                                "『连接已断开：你已被管理员移出白名单。理由——不再符合忠诚度审查。』"),
                            Line(
                                CampaignDialogueSpeaker.FurryGuard,
                                CampaignDialogueMood.Neutral,
                                "福瑞卫队 · 新任总管",
                                "面罩里的 IP 扫描列表亮了一整夜。你终于坐上了王座，也变成了曾经最痛恨的人。")
                        })
                },
                RaidFaction.FurryGuard,
                "忠诚",
                "你以护服之名架空了欠费失联的一帆王，带着服务器日志与玩家 IP 数据库重启了新节点。面罩下的扫描红点永不熄灭——你终于变成了曾经最痛恨的人。"),
            new CampaignDefinition(
                "scavengers",
                "拾荒者 · 活着出去",
                "停机倒计时 72 小时就是一场狂欢清仓。清算者要正义，卫队要王座，你只要把数据残片、火车零件和三方通吃的黑市账本全部变现离场。",
                new[]
                {
                    RaidChapter(
                        "scavenger-1",
                        "第一章：第一桶金",
                        "停机倒计时第 70 小时。凭盗版客户端凭证混入主城土豆广场，捞够价值 1000 的数据残片，避开两派交火从后门撤离。",
                        MapStyle.Meadow,
                        RaidFaction.Scavengers,
                        RaidObjectiveKind.ExtractValue,
                        RaidLootKind.DataShard,
                        1000,
                        "主城·土豆广场",
                        "后门",
                        secondaryLoot: RaidLootKind.PirateCredential,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 残片掮客",
                                "机房还有 72 小时断电，清算者和福瑞卫队已经在广场上掐起来了——这不就是白捡钱的好日子？"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Alert,
                                "拾荒者 · 残片掮客",
                                "拿好手里的盗版客户端凭证，凑够 1000 价值的数据残片就溜后门，千万别替任何一方挡枪。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Smirk,
                                "拾荒者 · 残片掮客",
                                "哈哈，这离线鉴权卡居然是服主写给室友的免检通行证，黑市翻三倍收，清算者还当宝贝查呢。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Neutral,
                                "拾荒者 · 残片掮客",
                                "包快满了。记住行规：不站队，不听苦情戏，活着带出去的才叫筹码。")
                        }),
                    RaidChapter(
                        "scavenger-2",
                        "第二章：机械动力淘金",
                        "倒计时第 50 小时。潜入机械动力工厂，把烂尾的 01 号未完成火车头零件与高价值机械动力零件拆解打包，走矿车轨道出货。",
                        MapStyle.Desert,
                        RaidFaction.Scavengers,
                        RaidObjectiveKind.CollectLoot,
                        RaidLootKind.TrainPart,
                        1,
                        "机械动力工厂",
                        "矿车轨道",
                        secondaryLoot: RaidLootKind.MachineryPart,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 残片掮客",
                                "买主开出了天价单：点名要工厂里那台烂尾的 01 号未完成火车头零件，顺带扫几箱机械动力零件。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Alert,
                                "拾荒者 · 残片掮客",
                                "听说这破车是服主攒了半年的心血？关我屁事，服务器一关它就是堆废铁，趁热拆了还能换套房。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Smile,
                                "一帆王 · 车头铭牌刻字",
                                "『OurWorld 01 号观光专列——等大伙都放假了，一起从土豆广场开到世界尽头。』"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Smirk,
                                "拾荒者 · 残片掮客",
                                "铭牌刮掉还能多卖两百。撬棍收好，卫队巡逻队快摸到轨道口了，撤！")
                        }),
                    RaidChapter(
                        "scavenger-3",
                        "第三章：深渊快递",
                        "倒计时第 32 小时。替匿名金主深入离线深渊，带出高危玩家 IP 数据库，并顺手拷走一份电话录音副本。",
                        MapStyle.Nether,
                        RaidFaction.Scavengers,
                        RaidObjectiveKind.CollectLoot,
                        RaidLootKind.IpDatabase,
                        1,
                        "离线深渊",
                        "报警回执",
                        secondaryLoot: RaidLootKind.PhoneRecording,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Alert,
                                "拾荒者 · 残片掮客",
                                "这一单烫手：清算者和福瑞卫队都在抢离线深渊的 IP 数据库，而黑市金主只认谁先交货。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Smirk,
                                "拾荒者 · 残片掮客",
                                "顺手拷一份机房电话录音。我有预感，里面藏着这破服到底还能撑几个小时的内部消息。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 残片掮客",
                                "听完录音我差点笑出声——机房早就欠费倒计时了！两边还在为一块快拔电的硬盘拼命。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Neutral,
                                "拾荒者 · 残片掮客",
                                "消息差就是利润。把 IP 库和录音副本塞进防爆箱，报警回执口见。")
                        }),
                    RaidChapter(
                        "scavenger-4",
                        "第四章：保险生意",
                        "倒计时第 16 小时。重返机械动力工厂取回黑市保险凭证，顺带搜刮机械动力零件与一帆王的孤独日记，揭开黑商三头通吃的账目。",
                        MapStyle.Desert,
                        RaidFaction.Scavengers,
                        RaidObjectiveKind.CollectLoot,
                        RaidLootKind.InsuranceLedger,
                        1,
                        "机械动力工厂",
                        "流水线尽头",
                        secondaryLoot: RaidLootKind.MachineryPart,
                        tertiaryLoot: RaidLootKind.AloneDiary,
                        grantsInsurance: true,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Neutral,
                                "拾荒者 · 残片掮客",
                                "最后的大买卖前得把信用额度续上。去工厂暗格拿回黑市保险凭证，顺便看看黑商到底在玩什么花样。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Alert,
                                "拾荒者 · 残片掮客",
                                "流水线尽头有人蹲点，像是卫队的暗哨。速战速决，别把命搭在账本上。")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 残片掮客",
                                "好家伙！同一本黑市保险账本里，左边记着清算者的悬赏金，右边记着卫队的弹药欠条，底下才是咱们的理赔！"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Smirk,
                                "拾荒者 · 残片掮客",
                                "三方打生打死，全在给黑商冲业绩。这本账比钻石还值钱，带走！")
                        }),
                    RaidChapter(
                        "scavenger-5",
                        "第五章：退休",
                        "倒计时最后 1 小时。在停服前的终极混战中累计带出价值 10000 的数据残片，连同保险凭证与盗版凭证一起套现离场。",
                        MapStyle.Nether,
                        RaidFaction.Scavengers,
                        RaidObjectiveKind.ExtractValue,
                        RaidLootKind.DataShard,
                        10000,
                        "离线深渊",
                        "报警回执",
                        secondaryLoot: RaidLootKind.InsuranceLedger,
                        tertiaryLoot: RaidLootKind.PirateCredential,
                        grantsInsurance: true,
                        timeLimit: 720f,
                        briefingLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 残片掮客",
                                "倒计时最后一小时！清算者在敲法槌，卫队在夺控制台，咱们去把深渊里最后 10000 价值的残片全扫空。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Alert,
                                "拾荒者 · 残片掮客",
                                "手里有黑市三头通吃的账本和白名单卡，这趟只要活着走出报警回执口，下半辈子就能直接退休。"),
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Tired,
                                "一帆王 · 公共广播残音",
                                "『……要关服了。广场上的东西大家随便拿吧，明天……大概不用再搞了。』")
                        },
                        radioLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Neutral,
                                "拾荒者 · 残片掮客",
                                "说实话，服主最后那句广播听着还挺惨的……不过惨归惨，标价不能少一分。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Smirk,
                                "拾荒者 · 残片掮客",
                                "够数了！把拉链拉死，留这群理想主义者在断电前的深渊里慢慢扯皮吧。")
                        },
                        outroLines: new[]
                        {
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Grin,
                                "拾荒者 · 退休掌柜",
                                "OurWorld 断电那天，我在现实里租下了一间带玻璃柜台的小店。"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Smirk,
                                "拾荒者 · 退休掌柜",
                                "柜台第一排摆着 01 号火车头零件和黑市账本复印件，清算者和福瑞卫队的老熟人至今还在匿名竞价。"),
                            Line(
                                CampaignDialogueSpeaker.YifanWang,
                                CampaignDialogueMood.Smile,
                                "一帆王 · 旧日记扉页",
                                "『哪怕只有一个人记得土豆广场的晚风，这个离线世界就不算白建。』"),
                            Line(
                                CampaignDialogueSpeaker.Scavenger,
                                CampaignDialogueMood.Neutral,
                                "拾荒者 · 退休掌柜",
                                "我把那页日记夹回了柜台最底格，贴上『非卖品』的标签——至于你们的恩怨，关我屁事。")
                        })
                },
                RaidFaction.Scavengers,
                "退休",
                "你在停机前一刻带着满箱数据残片、01 号火车零件与黑市三头通吃的账本全身而退。你在现实世界开了家专卖旧服残片的小店，只在柜台底格留了半页非卖日记——『你的恩怨，关我屁事。』")
        };
    }

    private static CampaignChapter RaidChapter(
        string id,
        string name,
        string description,
        MapStyle mapStyle,
        RaidFaction faction,
        RaidObjectiveKind objectiveKind,
        RaidLootKind requiredLoot,
        int requiredAmount,
        string locationName,
        string extractionName,
        RaidLootKind secondaryLoot = RaidLootKind.None,
        RaidLootKind tertiaryLoot = RaidLootKind.None,
        bool grantsInsurance = false,
        float timeLimit = 600f,
        IReadOnlyList<CampaignDialogueLine>? briefingLines = null,
        IReadOnlyList<CampaignDialogueLine>? radioLines = null,
        IReadOnlyList<CampaignDialogueLine>? outroLines = null)
    {
        return new CampaignChapter(
            id,
            name,
            description,
            mapStyle,
            FactionTeam(faction),
            GameDifficulty.Easy,
            IncludeAi: true,
            Objective: description,
            ExperienceReward: 150,
            Faction: faction,
            ObjectiveKind: objectiveKind,
            RequiredLoot: requiredLoot,
            RequiredAmount: requiredAmount,
            SecondaryLoot: secondaryLoot,
            TertiaryLoot: tertiaryLoot,
            LocationName: locationName,
            ExtractionName: extractionName,
            TimeLimit: timeLimit,
            GrantsInsurance: grantsInsurance,
            BriefingLines: briefingLines,
            RadioLines: radioLines,
            OutroLines: outroLines);
    }

    private static TeamColor FactionTeam(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => TeamColor.Blue,
            RaidFaction.FurryGuard => TeamColor.Red,
            RaidFaction.Scavengers => TeamColor.Green,
            _ => TeamColor.Red
        };
    }
}

public static class CampaignRegistry
{
    private static readonly List<ICampaignProvider> Providers = new();
    private static IReadOnlyList<CampaignDefinition>? _cachedCampaigns;

    public static void Register(ICampaignProvider provider)
    {
        if (!Providers.Contains(provider))
        {
            Providers.Add(provider);
            _cachedCampaigns = null;
        }
    }

    public static void Register(CampaignDefinition campaign)
    {
        Register(new StaticCampaignProvider(campaign));
    }

    public static void Clear()
    {
        Providers.Clear();
        _cachedCampaigns = null;
    }

    public static IReadOnlyList<CampaignDefinition> GetCampaigns()
    {
        return _cachedCampaigns ??= Providers
            .SelectMany(provider => provider.GetCampaigns())
            .Where(campaign => campaign.Chapters.Count > 0)
            .GroupBy(campaign => campaign.Id)
            .Select(group => group.First())
            .ToList()
            .AsReadOnly();
    }

    public static CampaignDefinition? Find(string campaignId)
    {
        return GetCampaigns().FirstOrDefault(
            campaign => string.Equals(campaign.Id, campaignId, System.StringComparison.Ordinal));
    }

    private sealed class StaticCampaignProvider : ICampaignProvider
    {
        private readonly IReadOnlyList<CampaignDefinition> _campaigns;

        public StaticCampaignProvider(params CampaignDefinition[] campaigns)
        {
            _campaigns = campaigns;
        }

        public IReadOnlyList<CampaignDefinition> GetCampaigns()
        {
            return _campaigns;
        }
    }
}
