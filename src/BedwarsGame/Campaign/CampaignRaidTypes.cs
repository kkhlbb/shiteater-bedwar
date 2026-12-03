using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public enum CampaignArmorOption
{
    None,
    Iron,
    Diamond
}

public enum CampaignWeaponKind
{
    None,
    StoneSword,
    IronSword,
    DiamondSword,
    Bow,
    Rifle,
    HeavyRifle
}

public enum CampaignSupplyOption
{
    Basic,
    Assault,
    Heavy
}

public enum CampaignMerchantType
{
    Armor,
    Weapon,
    Items,
    BlackMarket,
    Supplier
}

public sealed record CampaignMerchantOffer(
    int Group,
    int Variant,
    string Name,
    string Detail,
    int Iron,
    int Gold,
    int Diamond);

public sealed class CampaignEquipmentSelection
{
    public CampaignArmorOption Armor { get; set; }
    public CampaignWeaponKind[] WeaponSlots { get; } =
    {
        CampaignWeaponKind.None,
        CampaignWeaponKind.None,
        CampaignWeaponKind.None
    };
    public CampaignSupplyOption Supplies { get; set; } = CampaignSupplyOption.Basic;

    public CampaignWeaponKind GetWeapon(int slotIndex)
    {
        return slotIndex is >= 0 and < 3
            ? WeaponSlots[slotIndex]
            : CampaignWeaponKind.None;
    }

    public void SetWeapon(int slotIndex, CampaignWeaponKind weapon)
    {
        if (slotIndex is >= 0 and < 3)
        {
            WeaponSlots[slotIndex] = weapon;
        }
    }

    public CampaignEquipmentSelection Clone()
    {
        CampaignEquipmentSelection clone = new()
        {
            Armor = Armor,
            Supplies = Supplies
        };
        for (int i = 0; i < 3; i++)
        {
            clone.WeaponSlots[i] = WeaponSlots[i];
        }
        return clone;
    }
}

public enum CampaignRaidPhase
{
    Active,
    Extracted,
    Died,
    TimedOut
}

public sealed class CampaignRaidInput
{
    public Vector2 Move;
    public Vector2 AimDirection;
    public bool AttackPressed;
    public bool AttackHeld;
    public bool InteractHeld;
    public bool SprintHeld;
    public bool ReloadPressed;
    public int SelectSlot = -1;
}

public sealed class CampaignRaidActor
{
    public int Id;
    public string Name = string.Empty;
    public RaidFaction Faction;
    public Vector2 Position;
    public Vector2 Facing = new(1f, 0f);
    public Vector2 PatrolTarget;
    public float Health = 100f;
    public float MaxHealth = 100f;
    public float Armor;
    public float FireCooldown;
    public float HitFlash;
    public float SearchCooldown;
    public bool Alive = true;
    public int RifleTier;
}

public sealed class CampaignRaidLoot
{
    public int Id;
    public RaidLootKind Kind;
    public string Label = string.Empty;
    public Vector2 Position;
    public int Value;
    public bool Searched;
    public float SearchProgress;
    public float Pulse;
}

public sealed class CampaignRaidExtraction
{
    public string Name = string.Empty;
    public Vector2 Position;
    public bool RequiresObjective;
}

public sealed class CampaignTracer
{
    public Vector2 Start;
    public Vector2 End;
    public Color Color;
    public float Life = 0.12f;
    public float InitialLife = 0.12f;
}

public sealed class CampaignSearchMarker
{
    public Vector2 Position;
    public float Life = 1.2f;
}

public enum CampaignMapFeatureKind
{
    Road,
    Sidewalk,
    Building,
    Room,
    Machine,
    Conveyor,
    Catwalk,
    Rail,
    Bunker,
    Warehouse,
    Container,
    Dome,
    Grass,
    Tunnel
}

public sealed class CampaignMapFeature
{
    public CampaignMapFeatureKind Kind;
    public Rectangle Bounds;
    public Color Color;
    public string Label = string.Empty;
}

public static class CampaignEquipmentInfo
{
    private readonly record struct EquipmentSpec(
        string DisplayName,
        string StashName,
        int Iron,
        int Gold,
        int Diamond)
    {
        public (int Iron, int Gold, int Diamond) Cost => (Iron, Gold, Diamond);
    }

    private static readonly IReadOnlyDictionary<CampaignArmorOption, EquipmentSpec> ArmorSpecs =
        new Dictionary<CampaignArmorOption, EquipmentSpec>
        {
            [CampaignArmorOption.None] = new("无护甲", "无护甲", 0, 0, 0),
            [CampaignArmorOption.Iron] = new("铁护甲 Lv1", "铁护甲", 0, 20, 0),
            [CampaignArmorOption.Diamond] = new("钻石护甲 Lv2", "钻石护甲", 0, 0, 20)
        };

    private static readonly IReadOnlyDictionary<CampaignWeaponKind, EquipmentSpec> WeaponSpecs =
        new Dictionary<CampaignWeaponKind, EquipmentSpec>
        {
            [CampaignWeaponKind.None] = new("空栏位", "空栏位", 0, 0, 0),
            [CampaignWeaponKind.StoneSword] = new("石剑 Lv1", "石剑 Lv1", 10, 0, 0),
            [CampaignWeaponKind.IronSword] = new("铁剑 Lv2", "铁剑 Lv2", 0, 15, 0),
            [CampaignWeaponKind.DiamondSword] = new("钻石剑 Lv3", "钻石剑 Lv3", 0, 0, 10),
            [CampaignWeaponKind.Bow] = new("弓 + 24 箭", "弓 + 24 箭", 23, 0, 0),
            [CampaignWeaponKind.Rifle] = new("制式步枪 + 36 弹", "制式步枪 + 36 弹", 20, 10, 0),
            [CampaignWeaponKind.HeavyRifle] = new("重型步枪 + 48 弹", "重型步枪 + 48 弹", 0, 15, 15)
        };

    private static readonly IReadOnlyDictionary<CampaignSupplyOption, EquipmentSpec> SupplySpecs =
        new Dictionary<CampaignSupplyOption, EquipmentSpec>
        {
            [CampaignSupplyOption.Basic] = new("基础补给", "基础补给", 0, 5, 0),
            [CampaignSupplyOption.Assault] = new("突击补给", "突击补给", 0, 15, 0),
            [CampaignSupplyOption.Heavy] = new("重装补给", "重装补给", 0, 20, 8)
        };

    private static EquipmentSpec GetArmorSpec(CampaignArmorOption armor)
    {
        return ArmorSpecs.TryGetValue(armor, out EquipmentSpec spec)
            ? spec
            : ArmorSpecs[CampaignArmorOption.None];
    }

    private static EquipmentSpec GetWeaponSpec(CampaignWeaponKind weapon)
    {
        return WeaponSpecs.TryGetValue(weapon, out EquipmentSpec spec)
            ? spec
            : WeaponSpecs[CampaignWeaponKind.None];
    }

    private static EquipmentSpec GetSupplySpec(CampaignSupplyOption supplies)
    {
        return SupplySpecs.TryGetValue(supplies, out EquipmentSpec spec)
            ? spec
            : SupplySpecs[CampaignSupplyOption.Basic];
    }

    private static CampaignArmorOption ResolveStashArmor(int variant)
    {
        return variant == (int)CampaignArmorOption.Diamond
            ? CampaignArmorOption.Diamond
            : CampaignArmorOption.Iron;
    }

    public static string ArmorName(CampaignArmorOption armor)
    {
        return GetArmorSpec(armor).DisplayName;
    }

    public static string WeaponName(CampaignWeaponKind weapon)
    {
        return GetWeaponSpec(weapon).DisplayName;
    }

    public static string SupplyName(CampaignSupplyOption supplies)
    {
        return GetSupplySpec(supplies).DisplayName;
    }

    public static (int Iron, int Gold, int Diamond) ItemCost(
        int selectionIndex,
        CampaignEquipmentSelection equipment)
    {
        return selectionIndex switch
        {
            0 => GetArmorSpec(equipment.Armor).Cost,
            1 or 2 or 3 => WeaponCost(equipment.GetWeapon(selectionIndex - 1)),
            4 => GetSupplySpec(equipment.Supplies).Cost,
            _ => (0, 0, 0)
        };
    }

    public static (int Iron, int Gold, int Diamond) TotalCost(
        CampaignEquipmentSelection equipment)
    {
        (int iron, int gold, int diamond) = (0, 0, 0);
        for (int i = 0; i < 5; i++)
        {
            (int itemIron, int itemGold, int itemDiamond) = ItemCost(i, equipment);
            iron += itemIron;
            gold += itemGold;
            diamond += itemDiamond;
        }
        return (iron, gold, diamond);
    }

    public static string CostText(CampaignEquipmentSelection equipment)
    {
        (int iron, int gold, int diamond) = TotalCost(equipment);
        return FormatCost(iron, gold, diamond);
    }

    public static string FormatCost(int iron, int gold, int diamond)
    {
        if (iron == 0 && gold == 0 && diamond == 0)
        {
            return "免费";
        }

        List<string> parts = new();
        if (iron > 0)
        {
            parts.Add(iron + " 铁");
        }
        if (gold > 0)
        {
            parts.Add(gold + " 金");
        }
        if (diamond > 0)
        {
            parts.Add(diamond + " 钻");
        }
        return string.Join(" + ", parts);
    }

    public static string Description(CampaignEquipmentSelection equipment)
    {
        return ArmorName(equipment.Armor) + " · " +
               "武器槽 1 " + WeaponName(equipment.GetWeapon(0)) + " · " +
               "武器槽 2 " + WeaponName(equipment.GetWeapon(1)) + " · " +
               "武器槽 3 " + WeaponName(equipment.GetWeapon(2)) + " · " +
               SupplyName(equipment.Supplies);
    }

    public static (int Iron, int Gold, int Diamond) WeaponCost(
        CampaignWeaponKind weapon)
    {
        return GetWeaponSpec(weapon).Cost;
    }

    public static (int Iron, int Gold, int Diamond) StashItemCost(
        int group,
        int variant)
    {
        return group switch
        {
            0 => GetArmorSpec(ResolveStashArmor(variant)).Cost,
            1 => WeaponCost((CampaignWeaponKind)variant),
            2 => GetSupplySpec((CampaignSupplyOption)variant).Cost,
            _ => (0, 0, 0)
        };
    }

    public static string StashItemName(int group, int variant)
    {
        return group switch
        {
            0 => GetArmorSpec(ResolveStashArmor(variant)).StashName,
            1 => GetWeaponSpec((CampaignWeaponKind)variant).StashName,
            _ => GetSupplySpec((CampaignSupplyOption)variant).StashName
        };
    }
}

public static class CampaignMapTheme
{
    public static Color Background(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(44, 39, 36),
            MapStyle.Nether => new Color(17, 12, 18),
            _ => new Color(31, 38, 47)
        };
    }

    public static Color Floor(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(78, 68, 57),
            MapStyle.Nether => new Color(42, 24, 30),
            _ => new Color(48, 60, 69)
        };
    }

    public static Color Wall(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(118, 91, 62),
            MapStyle.Nether => new Color(71, 39, 52),
            _ => new Color(83, 94, 108)
        };
    }

    public static Color Accent(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(241, 166, 65),
            MapStyle.Nether => new Color(239, 70, 82),
            _ => new Color(91, 210, 180)
        };
    }
}

public static class CampaignMapInfo
{
    public static string Name(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => "机械动力工厂",
            MapStyle.Nether => "离线深渊",
            _ => "主城·土豆广场"
        };
    }

    public static string Danger(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => "中",
            MapStyle.Nether => "高",
            _ => "低"
        };
    }

    public static string Description(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert =>
                "一帆王独自建造的机械动力流水线。传送带仍在运转，但没人知道它在生产什么。",
            MapStyle.Nether =>
                "服务器底层操作中心。EULA 在这里不生效，IP 数据库、电话录音和服务器日志都藏在这里。",
            _ =>
                "OurWorld 的门面：低帧数、高延迟、挂机盗版玩家和遍布街区的违规建筑。"
        };
    }

    public static string Extractions(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => "矿车轨道 / 流水线尽头",
            MapStyle.Nether => "报警回执 / 删库跑路",
            _ => "正门 / 后门"
        };
    }

    public static string Loot(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => "机械动力零件 · 孤独日记 · 火车头零件",
            MapStyle.Nether => "IP 数据库 · 电话录音 · 服务器日志",
            _ => "数据残片 · 盗版客户端凭证 · 违规建筑截图"
        };
    }

    public static string Event(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => "一个人开火车：靠近后福瑞卫队增援抵达",
            MapStyle.Nether => "明天再搞 / 定位打击：焦虑减速与追猎",
            _ => "查 IP：被扫描后遭到福瑞卫队定位"
        };
    }

    public static Color Color(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(235, 165, 70),
            MapStyle.Nether => new Color(235, 72, 82),
            _ => new Color(80, 205, 170)
        };
    }
}

public static class CampaignMerchantCatalog
{
    public static string Name(CampaignMerchantType merchant)
    {
        return merchant switch
        {
            CampaignMerchantType.Armor => "护甲商",
            CampaignMerchantType.Weapon => "武器商",
            CampaignMerchantType.Items => "道具商",
            CampaignMerchantType.BlackMarket => "黑商",
            CampaignMerchantType.Supplier => "供应商",
            _ => "商人"
        };
    }

    public static string Description(CampaignMerchantType merchant)
    {
        return merchant switch
        {
            CampaignMerchantType.Armor => "出售铁甲与钻石甲。",
            CampaignMerchantType.Weapon => "出售剑、弓和步枪。",
            CampaignMerchantType.Items => "出售基础、突击与重装补给。",
            CampaignMerchantType.BlackMarket => "什么都卖，但所有商品加价 50%。",
            CampaignMerchantType.Supplier => "福瑞卫队专属，低价提供基础装备和补给。",
            _ => string.Empty
        };
    }

    public static Color Color(CampaignMerchantType merchant)
    {
        return merchant switch
        {
            CampaignMerchantType.Armor => new Color(90, 155, 225),
            CampaignMerchantType.Weapon => new Color(225, 145, 72),
            CampaignMerchantType.Items => new Color(90, 205, 145),
            CampaignMerchantType.BlackMarket => new Color(220, 72, 82),
            CampaignMerchantType.Supplier => new Color(235, 195, 80),
            _ => Microsoft.Xna.Framework.Color.Gray
        };
    }

    public static bool IsUnlocked(
        RaidFaction faction,
        CampaignMerchantType merchant,
        int completedTasks,
        out string requirement)
    {
        if (merchant == CampaignMerchantType.BlackMarket)
        {
            requirement = string.Empty;
            return true;
        }

        if (merchant == CampaignMerchantType.Supplier)
        {
            requirement = faction == RaidFaction.FurryGuard
                ? string.Empty
                : "福瑞卫队专属";
            return faction == RaidFaction.FurryGuard;
        }

        if (faction == RaidFaction.Scavengers)
        {
            requirement = "拾荒者只能使用黑商";
            return false;
        }

        int requiredTasks = merchant switch
        {
            CampaignMerchantType.Armor => 1,
            CampaignMerchantType.Weapon => 2,
            CampaignMerchantType.Items => 3,
            _ => 99
        };
        requirement = "完成 " + requiredTasks + " 个任务后解锁";
        return completedTasks >= requiredTasks;
    }

    public static IReadOnlyList<CampaignMerchantOffer> GetOffers(
        CampaignMerchantType merchant)
    {
        return merchant switch
        {
            CampaignMerchantType.Armor => BuildOffers(
                new[] { (0, 1), (0, 2) },
                1f),
            CampaignMerchantType.Weapon => BuildOffers(
                new[] { (1, 1), (1, 2), (1, 3), (1, 4), (1, 5), (1, 6) },
                1f),
            CampaignMerchantType.Items => BuildOffers(
                new[] { (2, 0), (2, 1), (2, 2) },
                1f),
            CampaignMerchantType.BlackMarket => BuildOffers(
                new[]
                {
                    (0, 1), (0, 2),
                    (1, 1), (1, 2), (1, 3), (1, 4), (1, 5), (1, 6),
                    (2, 0), (2, 1), (2, 2)
                },
                1.5f),
            CampaignMerchantType.Supplier => new[]
            {
                SupplierOffer(0, 1, 0, 15, 0, "低价铁甲"),
                SupplierOffer(1, 1, 7, 0, 0, "低价石剑"),
                SupplierOffer(1, 4, 16, 0, 0, "低价弓与箭"),
                SupplierOffer(2, 0, 0, 2, 0, "低价基础补给")
            },
            _ => Array.Empty<CampaignMerchantOffer>()
        };
    }

    private static IReadOnlyList<CampaignMerchantOffer> BuildOffers(
        IEnumerable<(int Group, int Variant)> items,
        float multiplier)
    {
        List<CampaignMerchantOffer> offers = new();
        foreach ((int group, int variant) in items)
        {
            (int iron, int gold, int diamond) =
                CampaignEquipmentInfo.StashItemCost(group, variant);
            offers.Add(new CampaignMerchantOffer(
                group,
                variant,
                CampaignEquipmentInfo.StashItemName(group, variant),
                multiplier > 1f ? "黑市加价 50%" : "标准价格",
                (int)MathF.Ceiling(iron * multiplier),
                (int)MathF.Ceiling(gold * multiplier),
                (int)MathF.Ceiling(diamond * multiplier)));
        }
        return offers;
    }

    private static CampaignMerchantOffer SupplierOffer(
        int group,
        int variant,
        int iron,
        int gold,
        int diamond,
        string detail)
    {
        return new CampaignMerchantOffer(
            group,
            variant,
            CampaignEquipmentInfo.StashItemName(group, variant),
            detail,
            iron,
            gold,
            diamond);
    }
}
