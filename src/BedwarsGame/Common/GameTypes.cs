using Microsoft.Xna.Framework;

namespace BedwarsGame;

public enum TeamColor
{
    Red,
    Blue,
    Green,
    Yellow
}

public enum GameMode
{
    Menu,
    Lobby,
    Playing,
    Spectating,
    GameOver
}

public enum GameSessionType
{
    SinglePlayer,
    Tutorial,
    Multiplayer,
    Campaign
}

public enum GameDifficulty
{
    Easy,
    Hard
}

public enum RaidFaction
{
    None,
    Auditors,
    FurryGuard,
    Scavengers
}

public enum RaidObjectiveKind
{
    None,
    CollectLoot,
    DefeatEnemies,
    ExtractValue,
    EvidenceChain,
    ScanWithLog,
    SurviveEvent,
    ProtectCore
}

public enum RaidLootKind
{
    None,
    DataShard,
    PirateCredential,
    BuildingScreenshot,
    MachineryPart,
    AloneDiary,
    TrainPart,
    IpDatabase,
    PhoneRecording,
    ServerLog,
    InsuranceLedger,
    Iron,
    Gold,
    Diamond
}

public enum RaidRunState
{
    Active,
    Extracted,
    Failed
}

public static class DifficultyInfo
{
    public static string Name(GameDifficulty difficulty)
    {
        return difficulty == GameDifficulty.Hard ? "困难" : "简单";
    }

    public static string Description(GameDifficulty difficulty)
    {
        return difficulty == GameDifficulty.Hard
            ? "新开对局中，玩家使用与 AI 相同的移动速度、伤害、击退、攻击间隔、床伤害和初始信标工具包。"
            : "保留当前玩家数值，新开对局生效。";
    }
}

public enum TutorialStep
{
    ReachGenerator,
    BuyBlocks,
    PlaceBridge,
    BuySword,
    DefeatDummy,
    BuyDisguise,
    BuySpyDetector,
    DetectSpy,
    BuyBeaconKit,
    DeployBeacon,
    SetRespawn,
    DestroyTrainingBed,
    Complete
}

public enum MenuPage
{
    Root,
    MapSelect,
    DifficultySelect,
    TeamSelect,
    ModelSelect,
    CampaignMenu,
    CampaignFactionSelect,
    CampaignSelect,
    CampaignChapterSelect,
    CampaignTasks,
    CampaignMapSelect,
    CampaignBriefing,
    CampaignWarehouse,
    CampaignMerchants,
    Multiplayer,
    LanJoin,
    Settings,
    Help
}

public enum PausePage
{
    Root,
    Settings
}

public enum MapStyle
{
    Meadow,
    Desert,
    Frozen,
    Nether
}

public enum PlayerModelKind
{
    Vanguard = 0,
    Shadow = 1,
    Engineer = 2,
    Ranger = 3
}

public static class PlayerModelInfo
{
    public static readonly PlayerModelKind[] All =
    {
        PlayerModelKind.Vanguard,
        PlayerModelKind.Shadow,
        PlayerModelKind.Engineer,
        PlayerModelKind.Ranger
    };

    public static string Name(PlayerModelKind model)
    {
        return model switch
        {
            PlayerModelKind.Vanguard => "重甲卫士",
            PlayerModelKind.Shadow => "暗影潜行者",
            PlayerModelKind.Engineer => "信标工匠",
            PlayerModelKind.Ranger => "虚空游侠",
            _ => "重甲卫士"
        };
    }

    public static string Title(PlayerModelKind model)
    {
        return model switch
        {
            PlayerModelKind.Vanguard => "板甲与披风",
            PlayerModelKind.Shadow => "兜帽与面罩",
            PlayerModelKind.Engineer => "护目镜与背包",
            PlayerModelKind.Ranger => "轻甲围巾与羽饰",
            _ => "板甲与披风"
        };
    }

    public static string Description(PlayerModelKind model)
    {
        return model switch
        {
            PlayerModelKind.Vanguard => "身披厚重肩甲与队伍披风的前线守卫，轮廓沉稳醒目。",
            PlayerModelKind.Shadow => "深色兜帽与战术面罩装束的潜行专家，适合侦察与突袭。",
            PlayerModelKind.Engineer => "佩戴战术护目镜与信标工具背包的工匠，擅长搭桥与部署。",
            PlayerModelKind.Ranger => "轻便围巾与羽饰头盔装束的游侠，身形灵动利落。",
            _ => string.Empty
        };
    }

    public static PlayerModelKind ForBotRole(BotRole role)
    {
        return role switch
        {
            BotRole.Guard => PlayerModelKind.Vanguard,
            BotRole.Spy => PlayerModelKind.Shadow,
            BotRole.BeaconPlanter => PlayerModelKind.Engineer,
            BotRole.ResourceCollector => PlayerModelKind.Ranger,
            _ => PlayerModelKind.Vanguard
        };
    }
}

public enum UiMode
{
    None,
    Shop,
    Beacon,
    Teleport,
    Warehouse,
    Pause
}

public enum ItemType
{
    Sword,
    Blocks,
    BeaconKit,
    SpyDetector,
    GoldenApple,
    Scissors,
    Bow,
    Tnt,
    Fireball
}

public enum ResourceKind
{
    Iron,
    Gold,
    Diamond
}

public enum PieceKind
{
    Ground,
    Solid,
    Bed,
    Shop,
    Teleporter,
    Generator,
    Warehouse
}

public static class TeamPalette
{
    public static readonly TeamColor[] All =
    {
        TeamColor.Red,
        TeamColor.Blue,
        TeamColor.Green,
        TeamColor.Yellow
    };

    public static Color Color(TeamColor team)
    {
        return team switch
        {
            TeamColor.Red => new Color(232, 76, 61),
            TeamColor.Blue => new Color(56, 128, 255),
            TeamColor.Green => new Color(70, 205, 110),
            TeamColor.Yellow => new Color(250, 200, 60),
            _ => Microsoft.Xna.Framework.Color.White
        };
    }

    public static Color Dark(TeamColor team)
    {
        return team switch
        {
            TeamColor.Red => new Color(120, 28, 20),
            TeamColor.Blue => new Color(18, 52, 120),
            TeamColor.Green => new Color(20, 110, 55),
            TeamColor.Yellow => new Color(125, 92, 10),
            _ => Microsoft.Xna.Framework.Color.Gray
        };
    }

    public static Color Soft(TeamColor team)
    {
        return team switch
        {
            TeamColor.Red => new Color(232, 76, 61, 70),
            TeamColor.Blue => new Color(56, 128, 255, 70),
            TeamColor.Green => new Color(70, 205, 110, 70),
            TeamColor.Yellow => new Color(250, 200, 60, 70),
            _ => Microsoft.Xna.Framework.Color.White * 0.3f
        };
    }

    public static string Name(TeamColor team)
    {
        return team switch
        {
            TeamColor.Red => "红队",
            TeamColor.Blue => "蓝队",
            TeamColor.Green => "绿队",
            TeamColor.Yellow => "黄队",
            _ => "队伍"
        };
    }
}

public static class MapTheme
{
    public static string Name(MapStyle style)
    {
        return style switch
        {
            MapStyle.Meadow => "草原空岛",
            MapStyle.Desert => "沙漠遗迹",
            MapStyle.Frozen => "冰原群岛",
            MapStyle.Nether => "岩浆要塞",
            _ => "草原空岛"
        };
    }

    public static string Description(MapStyle style)
    {
        return style switch
        {
            MapStyle.Meadow => "经典草地块空岛，视野清晰，适合熟悉搭桥和信标突袭。",
            MapStyle.Desert => "砂岩遗迹环绕中岛，暖色调地图，掩体与进攻路线更明显。",
            MapStyle.Frozen => "雪原与冰晶平台组成的中岛，冷色调环境，资源点周围更开阔。",
            MapStyle.Nether => "暗红基岩岛屿与熔岩核心，中岛结构紧凑，适合高强度团战。",
            _ => string.Empty
        };
    }

    public static Color Sky(MapStyle style)
    {
        return style switch
        {
            MapStyle.Meadow => new Color(125, 205, 250),
            MapStyle.Desert => new Color(238, 205, 142),
            MapStyle.Frozen => new Color(105, 162, 205),
            MapStyle.Nether => new Color(42, 16, 22),
            _ => new Color(125, 205, 250)
        };
    }

    public static Color Cloud(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(255, 236, 190),
            MapStyle.Frozen => new Color(235, 248, 255),
            MapStyle.Nether => new Color(90, 68, 70),
            _ => Color.White
        };
    }

    public static Color Island(MapStyle style)
    {
        return style switch
        {
            MapStyle.Meadow => new Color(76, 170, 82),
            MapStyle.Desert => new Color(172, 119, 54),
            MapStyle.Frozen => new Color(228, 241, 246),
            MapStyle.Nether => new Color(122, 55, 46),
            _ => new Color(76, 170, 82)
        };
    }

    public static Color IslandBorder(MapStyle style)
    {
        return style switch
        {
            MapStyle.Meadow => new Color(46, 120, 55),
            MapStyle.Desert => new Color(91, 57, 24),
            MapStyle.Frozen => new Color(66, 111, 151),
            MapStyle.Nether => new Color(232, 91, 46),
            _ => new Color(46, 120, 55)
        };
    }

    public static Color Mid(MapStyle style)
    {
        return style switch
        {
            MapStyle.Meadow => new Color(92, 185, 95),
            MapStyle.Desert => new Color(192, 145, 72),
            MapStyle.Frozen => new Color(205, 230, 240),
            MapStyle.Nether => new Color(86, 37, 39),
            _ => new Color(92, 185, 95)
        };
    }

    public static Color MidAccent(MapStyle style)
    {
        return style switch
        {
            MapStyle.Meadow => new Color(96, 86, 150),
            MapStyle.Desert => new Color(104, 68, 30),
            MapStyle.Frozen => new Color(82, 135, 177),
            MapStyle.Nether => new Color(218, 73, 31),
            _ => new Color(96, 86, 150)
        };
    }

    public static Color FinalSky(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(82, 56, 34),
            MapStyle.Frozen => new Color(34, 56, 80),
            MapStyle.Nether => new Color(30, 8, 13),
            _ => new Color(55, 70, 85)
        };
    }

    public static Color FinalOverlay(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => new Color(112, 70, 30, 66),
            MapStyle.Frozen => new Color(45, 88, 125, 72),
            MapStyle.Nether => new Color(92, 8, 12, 54),
            _ => new Color(55, 65, 80, 130)
        };
    }
}

public sealed class MapPiece
{
    public Rectangle Bounds;
    public Color Color;
    public PieceKind Kind;
    public TeamColor? Team;
    public string Label = string.Empty;
    public bool IsPlaced;
    public float BurnTimer;

    public Vector2 Center => new(Bounds.Center.X, Bounds.Center.Y);

    public bool IsSolid => Kind != PieceKind.Ground;
}

public sealed class ResourceDrop
{
    public Vector2 Position;
    public ResourceKind Kind;
    public int Amount;
    public float Life = 45f;
}

public static class RaidLootInfo
{
    public static string Name(RaidLootKind kind)
    {
        return kind switch
        {
            RaidLootKind.DataShard => "数据残片",
            RaidLootKind.PirateCredential => "盗版客户端凭证",
            RaidLootKind.BuildingScreenshot => "违规建筑截图",
            RaidLootKind.MachineryPart => "机械动力零件",
            RaidLootKind.AloneDiary => "一帆王的孤独日记",
            RaidLootKind.TrainPart => "未完成火车头零件",
            RaidLootKind.IpDatabase => "玩家 IP 数据库",
            RaidLootKind.PhoneRecording => "电话录音文件",
            RaidLootKind.ServerLog => "服务器日志",
            RaidLootKind.InsuranceLedger => "保险凭证",
            RaidLootKind.Iron => "铁",
            RaidLootKind.Gold => "金",
            RaidLootKind.Diamond => "钻石",
            _ => "未知物资"
        };
    }

    public static string Description(RaidLootKind kind)
    {
        return kind switch
        {
            RaidLootKind.DataShard => "服务器中散落的基础数据残片。",
            RaidLootKind.PirateCredential => "可以卖给拾荒者，也能证明离线模式违规。",
            RaidLootKind.BuildingScreenshot => "清算者需要的违规建筑证据。",
            RaidLootKind.MachineryPart => "机械动力流水线中产出的高价值零件。",
            RaidLootKind.AloneDiary => "记录着“明天再搞”的任务物品。",
            RaidLootKind.TrainPart => "沉重但值钱的未完成火车头部件。",
            RaidLootKind.IpDatabase => "极高价值证据；携带后会触发定位打击。",
            RaidLootKind.PhoneRecording => "清算者证据链的关键录音。",
            RaidLootKind.ServerLog => "证明服务器长期处于离线模式的核心日志。",
            RaidLootKind.InsuranceLedger => "拾荒者保险经纪人认可的保险凭证。",
            RaidLootKind.Iron => "本体通用资源，可在撤离准备中购买装备。",
            RaidLootKind.Gold => "本体通用资源，可购买高阶剑、护甲和战斗道具。",
            RaidLootKind.Diamond => "本体通用资源，可购买钻石装备和高阶消耗品。",
            _ => string.Empty
        };
    }

    public static Color Color(RaidLootKind kind)
    {
        return kind switch
        {
            RaidLootKind.DataShard => new Color(90, 220, 255),
            RaidLootKind.PirateCredential => new Color(235, 190, 75),
            RaidLootKind.BuildingScreenshot => new Color(240, 120, 170),
            RaidLootKind.MachineryPart => new Color(205, 150, 75),
            RaidLootKind.AloneDiary => new Color(160, 125, 220),
            RaidLootKind.TrainPart => new Color(235, 105, 55),
            RaidLootKind.IpDatabase => new Color(255, 70, 80),
            RaidLootKind.PhoneRecording => new Color(120, 220, 145),
            RaidLootKind.ServerLog => new Color(100, 165, 255),
            RaidLootKind.InsuranceLedger => new Color(245, 215, 110),
            RaidLootKind.Iron => new Color(205, 215, 225),
            RaidLootKind.Gold => new Color(250, 197, 70),
            RaidLootKind.Diamond => new Color(85, 225, 245),
            _ => Microsoft.Xna.Framework.Color.Gray
        };
    }
}

public sealed class FloatingText
{
    public Vector2 Position;
    public string Text = string.Empty;
    public Color Color;
    public float Age;
    public float Duration = 2.2f;
}

public sealed class Particle
{
    public Vector2 Position;
    public Vector2 Velocity;
    public Color Color;
    public float Age;
    public float Duration = 0.55f;
    public float Size = 4f;
}

public sealed class AmbientParticle
{
    public Vector2 Position;
    public Vector2 Velocity;
    public float Size;
    public float Phase;
}

public sealed class KillFeedEntry
{
    public string KillerName = string.Empty;
    public string TargetName = string.Empty;
    public Color KillerColor;
    public Color TargetColor;
    public float Age;
    public float Duration = 4f;
}

public enum ProjectileKind
{
    Arrow,
    Fireball,
    Tnt,
    Meteor
}

public enum MapEventKind
{
    None,
    Sandstorm,
    ColdSnap
}

public enum MapEventPhase
{
    None,
    Warning,
    Active
}

public sealed class Projectile
{
    public Vector2 Position;
    public Vector2 Velocity;
    public TeamColor Team;
    public Player? Owner;
    public ProjectileKind Kind;
    public float Life = 3f;
    public float Fuse = 1.5f;
}

public sealed class GameInput
{
    public Vector2 Move;
    public Vector2 AimDirection;
    public bool AttackPressed;
    public bool PlaceBlockPressed;
    public bool PlaceBlockHeld;
    public bool DeployPressed;
    public bool InteractPressed;
    public bool InteractHeld;
    public bool OpenShopPressed;
    public bool ToggleDisguisePressed;
    public bool CancelPressed;
    public bool NextPagePressed;
    public bool PreviousPagePressed;
    public int MenuKey;
    public int SelectedItem;
}
