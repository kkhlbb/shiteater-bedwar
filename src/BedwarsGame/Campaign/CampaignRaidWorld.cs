using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed class CampaignRaidWorld
{
    public const int WorldWidth = 2400;
    public const int WorldHeight = 1600;
    public const float ActorRadius = 15f;
    private const float RadioLineDuration = 6.5f;

    private readonly Random _random;
    private readonly List<Vector2> _patrolPoints = new();
    private readonly Queue<CampaignDialogueLine> _radioQueue = new();
    private readonly CampaignWeaponKind[] _weaponSlots =
    {
        CampaignWeaponKind.None,
        CampaignWeaponKind.None,
        CampaignWeaponKind.None
    };
    private int _nextActorId;
    private int _nextLootId;
    private float _messageTimer;
    private float _serverLogFlashTimer;
    private bool _radioLootTriggered;
    private bool _radioObjectiveOrEventTriggered;

    public CampaignRaidWorld(int? seed = null)
    {
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    public CampaignDefinition? Campaign { get; private set; }
    public CampaignChapter? Chapter { get; private set; }
    public CampaignProgress? Progress { get; private set; }
    public CampaignEquipmentSelection Equipment { get; private set; } = new();
    public MapStyle SelectedMapStyle { get; private set; } = MapStyle.Meadow;
    public bool TaskMapMatches { get; private set; }
    public CampaignRaidPhase Phase { get; private set; }
    public CampaignRaidActor Player { get; private set; } = new();
    public List<CampaignRaidActor> Actors { get; } = new();
    public List<CampaignRaidLoot> Loot { get; } = new();
    public List<CampaignRaidExtraction> Extractions { get; } = new();
    public List<Rectangle> Walls { get; } = new();
    public List<Rectangle> Zones { get; } = new();
    public List<CampaignMapFeature> MapFeatures { get; } = new();
    public List<CampaignTracer> Tracers { get; } = new();
    public List<CampaignSearchMarker> SearchMarkers { get; } = new();
    public List<RaidLootKind> Inventory { get; } = new();

    public int SelectedSlot { get; private set; }
    public CampaignWeaponKind GetWeaponSlot(int slot)
    {
        return slot is >= 0 and < 3 ? _weaponSlots[slot] : CampaignWeaponKind.None;
    }
    public int SwordLevel { get; private set; }
    public int ArmorLevel { get; private set; }
    public bool HasBow { get; private set; }
    public int Arrows { get; private set; }
    public bool HasRifle { get; private set; } = true;
    public int RifleAmmo { get; private set; }
    public int RifleLevel { get; private set; }
    public int GoldenApples { get; private set; }
    public int SpyDetectorUses { get; private set; }
    public int Tnt { get; private set; }
    public int Fireballs { get; private set; }
    public int CarriedIron { get; private set; }
    public int CarriedGold { get; private set; }
    public int CarriedDiamond { get; private set; }
    public int InventoryCapacity { get; private set; } = 12;
    public int InventoryValue { get; private set; }
    public int EnemyDefeats { get; private set; }
    public int EventsSurvived { get; private set; }
    public int HuntedCount { get; private set; }
    public bool MissionComplete { get; private set; }
    public bool FirstCompletion { get; private set; }
    public float TimeRemaining { get; private set; }
    public float EventTimer { get; private set; }
    public float ExtractionProgress { get; private set; }
    public float SearchProgress { get; private set; }
    public float Stamina { get; private set; } = 100f;
    public float HitFlash { get; private set; }
    public float TrackedTimer { get; private set; }
    public float SlowTimer { get; private set; }
    public float ScanRevealTimer { get; private set; }
    public bool HasHeavyTrainPart { get; private set; }
    public bool HasIpDatabase { get; private set; }
    public float IpStrikeTimer { get; private set; }
    public float ExtraExtractionSeconds => HasIpDatabase ? 3f : 0f;
    public float LedgerAlertTimer { get; private set; }
    public bool HasServerLog { get; private set; }
    public float ServerLogPulseTimer { get; private set; }
    public bool IsServerLogFlashing { get; private set; }
    public CampaignDialogueLine? ActiveRadioDialogue { get; private set; }
    public float ActiveRadioTimer { get; private set; }
    public float MessageTimer => _messageTimer;
    public string Message { get; private set; } = string.Empty;
    public string ActiveEvent { get; private set; } = string.Empty;
    public string ResultMessage { get; private set; } = string.Empty;
    public CampaignRaidLoot? ActiveLoot { get; private set; }
    public CampaignRaidExtraction? ActiveExtraction { get; private set; }

    public bool IsActive => Campaign != null;
    public bool IsFinished => Phase != CampaignRaidPhase.Active;
    public Vector2 PlayerPosition => Player.Position;
    public float HealthRatio => Player.MaxHealth > 0f
        ? MathHelper.Clamp(Player.Health / Player.MaxHealth, 0f, 1f)
        : 0f;

    public void StartMission(
        CampaignDefinition campaign,
        CampaignChapter chapter,
        MapStyle deploymentMap,
        CampaignProgress progress,
        CampaignEquipmentSelection equipment)
    {
        Campaign = campaign;
        Chapter = chapter;
        Progress = progress;
        Equipment = equipment.Clone();
        SelectedMapStyle = deploymentMap;
        TaskMapMatches = chapter.MapStyle == deploymentMap;
        Phase = CampaignRaidPhase.Active;
        SelectedSlot = 0;
        Inventory.Clear();
        Actors.Clear();
        Loot.Clear();
        Extractions.Clear();
        Walls.Clear();
        Zones.Clear();
        MapFeatures.Clear();
        Tracers.Clear();
        SearchMarkers.Clear();
        _patrolPoints.Clear();
        _nextActorId = 0;
        _nextLootId = 0;
        _messageTimer = 0f;
        InventoryValue = 0;
        CarriedIron = 0;
        CarriedGold = 0;
        CarriedDiamond = 0;
        EnemyDefeats = 0;
        EventsSurvived = 0;
        HuntedCount = 0;
        MissionComplete = false;
        FirstCompletion = false;
        TimeRemaining = Math.Max(180f, chapter.TimeLimit);
        EventTimer = SelectedMapStyle switch
        {
            MapStyle.Meadow => 48f,
            MapStyle.Desert => 58f,
            MapStyle.Nether => 64f,
            _ => 55f
        };
        ExtractionProgress = 0f;
        SearchProgress = 0f;
        Stamina = 100f;
        HitFlash = 0f;
        TrackedTimer = 0f;
        SlowTimer = 0f;
        ScanRevealTimer = 0f;
        HasHeavyTrainPart = false;
        HasIpDatabase = false;
        IpStrikeTimer = 0f;
        LedgerAlertTimer = 0f;
        HasServerLog = false;
        ServerLogPulseTimer = 0f;
        IsServerLogFlashing = false;
        _serverLogFlashTimer = 0f;
        _radioQueue.Clear();
        ActiveRadioDialogue = null;
        ActiveRadioTimer = 0f;
        _radioLootTriggered = false;
        _radioObjectiveOrEventTriggered = false;
        string locationName = TaskMapMatches && !string.IsNullOrWhiteSpace(chapter.LocationName)
            ? chapter.LocationName
            : CampaignMapInfo.Name(SelectedMapStyle);
        Message = locationName + " · " + chapter.Name;
        ActiveEvent = string.Empty;
        ResultMessage = string.Empty;
        ActiveLoot = null;
        ActiveExtraction = null;

        CreateLoadout();
        CreateMapLayout(SelectedMapStyle);
        CreateLoot(chapter);
        SpawnHostiles(chapter);
    }

    public void Stop()
    {
        Campaign = null;
        Chapter = null;
        Progress = null;
        Phase = CampaignRaidPhase.Active;
        Actors.Clear();
        Loot.Clear();
        Extractions.Clear();
        Walls.Clear();
        Zones.Clear();
        MapFeatures.Clear();
        Tracers.Clear();
        SearchMarkers.Clear();
        Inventory.Clear();
        HasHeavyTrainPart = false;
        HasIpDatabase = false;
        IpStrikeTimer = 0f;
        LedgerAlertTimer = 0f;
        HasServerLog = false;
        ServerLogPulseTimer = 0f;
        IsServerLogFlashing = false;
        _serverLogFlashTimer = 0f;
        _radioQueue.Clear();
        ActiveRadioDialogue = null;
        ActiveRadioTimer = 0f;
        _radioLootTriggered = false;
        _radioObjectiveOrEventTriggered = false;
    }

    public void Update(float dt, CampaignRaidInput input)
    {
        if (IsFinished || Chapter == null)
        {
            return;
        }

        dt = MathHelper.Clamp(dt, 0f, 0.05f);
        TimeRemaining = Math.Max(0f, TimeRemaining - dt);
        EventTimer -= dt;
        HitFlash = Math.Max(0f, HitFlash - dt);
        TrackedTimer = Math.Max(0f, TrackedTimer - dt);
        SlowTimer = Math.Max(0f, SlowTimer - dt);
        ScanRevealTimer = Math.Max(0f, ScanRevealTimer - dt);
        LedgerAlertTimer = Math.Max(0f, LedgerAlertTimer - dt);
        _messageTimer = Math.Max(0f, _messageTimer - dt);

        UpdateHazards(dt);
        UpdateRadioDialogue(dt);
        UpdatePlayer(dt, input);
        UpdateActors(dt);
        UpdateTracers(dt);
        UpdateSearch(dt, input);
        UpdateExtraction(dt, input);
        UpdateEvents();
        EvaluateObjective();

        if (TimeRemaining <= 0f)
        {
            FinishRaid(CampaignRaidPhase.TimedOut, "撤离窗口关闭");
        }
    }

    public void QueueRadioDialogue(CampaignDialogueLine line)
    {
        if (line == null)
        {
            return;
        }

        if (ActiveRadioDialogue == null)
        {
            ActiveRadioDialogue = line;
            ActiveRadioTimer = RadioLineDuration;
            return;
        }

        _radioQueue.Enqueue(line);
    }

    public void AdvanceRadioDialogue()
    {
        if (_radioQueue.Count > 0)
        {
            ActiveRadioDialogue = _radioQueue.Dequeue();
            ActiveRadioTimer = RadioLineDuration;
            return;
        }

        ActiveRadioDialogue = null;
        ActiveRadioTimer = 0f;
    }

    public void SetMessage(string message, float duration = 3f)
    {
        Message = message;
        _messageTimer = duration;
    }

    public void SelectSlot(int slot)
    {
        SelectedSlot = Math.Clamp(slot, 0, 6);
        ConfigureSelectedWeapon();
    }

    public bool TrySelectSlot(int slot)
    {
        bool available = slot switch
        {
            0 or 1 or 2 => GetWeaponSlot(slot) != CampaignWeaponKind.None,
            3 => GoldenApples > 0,
            4 => SpyDetectorUses > 0,
            5 => Tnt > 0,
            6 => Fireballs > 0,
            _ => false
        };
        if (!available)
        {
            SetMessage(slot switch
            {
                0 or 1 or 2 => "武器槽 " + (slot + 1) + " 为空",
                3 => "没有金苹果",
                4 => "没有识破器",
                5 => "没有 TNT",
                6 => "没有烈焰弹",
                _ => "该物品不可用"
            }, 1.4f);
            return false;
        }

        SelectedSlot = slot;
        ConfigureSelectedWeapon();
        return true;
    }

    private void ConfigureSelectedWeapon()
    {
        CampaignWeaponKind weapon = SelectedSlot is >= 0 and < 3
            ? GetWeaponSlot(SelectedSlot)
            : CampaignWeaponKind.None;
        SwordLevel = weapon switch
        {
            CampaignWeaponKind.DiamondSword => 3,
            CampaignWeaponKind.IronSword => 2,
            CampaignWeaponKind.StoneSword => 1,
            _ => 0
        };
        HasBow = weapon == CampaignWeaponKind.Bow;
        HasRifle = weapon is CampaignWeaponKind.Rifle or CampaignWeaponKind.HeavyRifle;
        RifleLevel = weapon switch
        {
            CampaignWeaponKind.HeavyRifle => 2,
            CampaignWeaponKind.Rifle => 1,
            _ => 0
        };
    }

    public void AbandonRaid()
    {
        FinishRaid(CampaignRaidPhase.Died, "你放弃了本次撤离，携带装备已损失");
    }

    public void DebugCompleteObjective()
    {
        MissionComplete = true;
        TriggerMilestoneRadio();
        SetMessage("控制台：任务目标已完成", 3f);
    }

    public void DebugExtract()
    {
        FinishRaid(CampaignRaidPhase.Extracted, "控制台：强制撤离成功");
    }

    public void DebugFail()
    {
        FinishRaid(CampaignRaidPhase.Died, "控制台：强制死亡");
    }

    public void DebugTriggerEvent()
    {
        EventTimer = 0f;
        UpdateEvents();
    }

    public void DebugGrantLoot(RaidLootKind kind, int amount)
    {
        if (kind == RaidLootKind.None || amount <= 0)
        {
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            AddLootToInventory(kind);
        }
        ApplyLootMechanics(kind, fromSearch: false);
        SetMessage("控制台获得 " + RaidLootInfo.Name(kind) + " x" + amount, 2f);
        EvaluateObjective();
    }

    private void AddLootToInventory(RaidLootKind kind)
    {
        Inventory.Add(kind);
        switch (kind)
        {
            case RaidLootKind.Iron:
                CarriedIron++;
                break;
            case RaidLootKind.Gold:
                CarriedGold++;
                break;
            case RaidLootKind.Diamond:
                CarriedDiamond++;
                break;
            default:
                InventoryValue += LootValue(kind);
                break;
        }
    }

    public void DebugTeleportToExtraction()
    {
        CampaignRaidExtraction? extraction = Extractions.FirstOrDefault();
        if (extraction == null)
        {
            return;
        }
        Player.Position = extraction.Position;
        SetMessage("控制台：已传送到撤离点", 2f);
    }

    public void DebugHeal()
    {
        Player.Health = Player.MaxHealth;
        Player.Armor = Math.Max(Player.Armor, 50f);
        SetMessage("控制台：生命与护甲已恢复", 2f);
    }

    public void DebugAddRifleAmmo(int amount)
    {
        RifleAmmo = Math.Max(0, RifleAmmo + amount);
        SetMessage("控制台：步枪弹药 +" + amount, 2f);
    }

    private void CreateLoadout()
    {
        Player = new CampaignRaidActor
        {
            Id = _nextActorId++,
            Name = "测试员",
            Faction = Chapter?.Faction ?? RaidFaction.Scavengers,
            Position = new Vector2(260f, 800f),
            Facing = new Vector2(1f, 0f),
            Alive = true,
            RifleTier = 1
        };

        ArmorLevel = Equipment.Armor switch
        {
            CampaignArmorOption.Iron => 1,
            CampaignArmorOption.Diamond => 2,
            _ => 0
        };
        Player.Armor = ArmorLevel switch
        {
            2 => 70f,
            1 => 35f,
            _ => 0f
        };
        InventoryCapacity = ArmorLevel switch
        {
            2 => 16,
            1 => 14,
            _ => 12
        };
        for (int slot = 0; slot < 3; slot++)
        {
            _weaponSlots[slot] = Equipment.GetWeapon(slot);
        }
        bool hasBow = _weaponSlots.Any(weapon => weapon == CampaignWeaponKind.Bow);
        bool hasHeavyRifle = _weaponSlots.Any(
            weapon => weapon == CampaignWeaponKind.HeavyRifle);
        bool hasRifle = _weaponSlots.Any(
            weapon => weapon is CampaignWeaponKind.Rifle or CampaignWeaponKind.HeavyRifle);
        Arrows = hasBow ? 24 : 0;
        RifleLevel = hasHeavyRifle ? 2 : hasRifle ? 1 : 0;
        RifleAmmo = RifleLevel switch
        {
            2 => 48,
            1 => 36,
            _ => 0
        };

        switch (Equipment.Supplies)
        {
            case CampaignSupplyOption.Heavy:
                GoldenApples = 4;
                SpyDetectorUses = 3;
                Tnt = 2;
                Fireballs = 3;
                break;
            case CampaignSupplyOption.Assault:
                GoldenApples = 3;
                SpyDetectorUses = 2;
                Tnt = 1;
                Fireballs = 1;
                break;
            default:
                GoldenApples = 2;
                SpyDetectorUses = 1;
                Tnt = 0;
                Fireballs = 0;
                break;
        }

        Player.MaxHealth = 100f + (Progress?.MaxHealthBonus ?? 0);
        Player.Health = Player.MaxHealth;
        SelectedSlot = Array.FindIndex(
            _weaponSlots,
            weapon => weapon != CampaignWeaponKind.None);
        if (SelectedSlot < 0)
        {
            SelectedSlot = 0;
        }
        ConfigureSelectedWeapon();
    }

    private void CreateMapLayout(MapStyle style)
    {
        const int wall = 24;
        Walls.Add(new Rectangle(0, 0, WorldWidth, wall));
        Walls.Add(new Rectangle(0, WorldHeight - wall, WorldWidth, wall));
        Walls.Add(new Rectangle(0, 0, wall, WorldHeight));
        Walls.Add(new Rectangle(WorldWidth - wall, 0, wall, WorldHeight));

        switch (style)
        {
            case MapStyle.Desert:
                CreateFactoryLayout();
                break;
            case MapStyle.Nether:
                CreateAbyssLayout();
                break;
            default:
                CreatePlazaLayout();
                break;
        }

        if (Chapter != null)
        {
            string rawExtractionNames = TaskMapMatches && !string.IsNullOrWhiteSpace(Chapter.ExtractionName)
                ? Chapter.ExtractionName
                : CampaignMapInfo.Extractions(style);
            string[] names = rawExtractionNames
                .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            string[] mapDefaults = CampaignMapInfo.Extractions(style)
                .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            string firstName = names.FirstOrDefault()
                ?? mapDefaults.FirstOrDefault()
                ?? "主撤离点";
            string secondName = names.Skip(1).FirstOrDefault()
                ?? mapDefaults.FirstOrDefault(name => name != firstName)
                ?? "备用撤离点";
            Vector2 first = style switch
            {
                MapStyle.Desert => new Vector2(2180f, 1410f),
                MapStyle.Nether => new Vector2(1960f, 760f),
                _ => new Vector2(2220f, 1460f)
            };
            Vector2 second = style switch
            {
                MapStyle.Desert => new Vector2(1950f, 130f),
                MapStyle.Nether => new Vector2(2110f, 1450f),
                _ => new Vector2(250f, 580f)
            };
            Extractions.Add(new CampaignRaidExtraction
            {
                Name = firstName,
                Position = FindOpenPoint(first),
                RequiresObjective = false
            });
            Extractions.Add(new CampaignRaidExtraction
            {
                Name = secondName,
                Position = FindOpenPoint(second),
                RequiresObjective = true
            });
        }
    }

    private void CreatePlazaLayout()
    {
        Zones.Add(new Rectangle(24, 24, 2352, 1552));
        Color road = new(48, 52, 58);
        Color sidewalk = new(104, 108, 112);
        Color building = new(80, 90, 102);
        Color glass = new(54, 105, 132);
        AddFeature(CampaignMapFeatureKind.Road, new Rectangle(930, 24, 540, 1552), road, "Nakamura 大道");
        AddFeature(CampaignMapFeatureKind.Road, new Rectangle(24, 650, 2352, 350), road, "中心商业街");
        AddFeature(CampaignMapFeatureKind.Road, new Rectangle(1680, 24, 220, 1552), road, "地下通道线");
        AddFeature(CampaignMapFeatureKind.Sidewalk, new Rectangle(900, 24, 30, 1552), sidewalk);
        AddFeature(CampaignMapFeatureKind.Sidewalk, new Rectangle(1470, 24, 30, 1552), sidewalk);
        AddFeature(CampaignMapFeatureKind.Sidewalk, new Rectangle(24, 620, 2352, 30), sidewalk);
        AddFeature(CampaignMapFeatureKind.Sidewalk, new Rectangle(24, 1000, 2352, 30), sidewalk);

        AddCityBuilding(220, 130, 520, 340, building, glass, "天际大厦");
        AddCityBuilding(610, 250, 240, 220, new Color(93, 82, 76), glass, "红酒店");
        AddCityBuilding(1510, 130, 500, 340, new Color(88, 96, 108), glass, "泰拉集团大楼");
        AddCityBuilding(2050, 180, 240, 300, building, glass, "帝国大厦");
        AddCityBuilding(230, 1050, 520, 350, new Color(109, 92, 76), glass, "融汇大厦");
        AddCityBuilding(830, 1080, 300, 300, building, glass, "资本洞察大厦");
        AddCityBuilding(1510, 1080, 430, 310, new Color(73, 83, 96), glass, "中谷大厦");
        AddCityBuilding(2010, 1080, 280, 330, new Color(94, 79, 74), glass, "Nakatani 办公楼");
        AddCityBuilding(1120, 180, 190, 170, new Color(80, 74, 82), glass, "绿洲广场");
        AddFeature(
            CampaignMapFeatureKind.Tunnel,
            new Rectangle(1850, 720, 210, 120),
            new Color(38, 42, 48),
            "地下通道入口");
        AddFeature(
            CampaignMapFeatureKind.Grass,
            new Rectangle(1640, 500, 340, 110),
            new Color(47, 104, 72),
            "Mira 大道绿化带");

        AddPatrol(1200, 580);
        AddPatrol(1200, 900);
        AddPatrol(780, 810);
        AddPatrol(1760, 810);
        AddPatrol(770, 1300);
        AddPatrol(1450, 1270);
        AddPatrol(2050, 820);
    }

    private void CreateFactoryLayout()
    {
        Zones.Add(new Rectangle(24, 24, 2352, 1552));
        Color factoryFloor = new(72, 70, 66);
        Color belt = new(156, 116, 57);
        AddFeature(
            CampaignMapFeatureKind.Building,
            new Rectangle(210, 90, 2010, 1420),
            factoryFloor,
            "机械动力工厂");
        AddFeature(
            CampaignMapFeatureKind.Room,
            new Rectangle(270, 150, 420, 420),
            new Color(70, 77, 80),
            "办公室侧翼");
        AddFeature(
            CampaignMapFeatureKind.Room,
            new Rectangle(270, 1040, 420, 350),
            new Color(70, 77, 80),
            "地下控制室");
        AddFeature(
            CampaignMapFeatureKind.Room,
            new Rectangle(760, 230, 930, 1040),
            new Color(84, 82, 76),
            "主生产车间");
        AddFeature(
            CampaignMapFeatureKind.Room,
            new Rectangle(1760, 180, 400, 520),
            new Color(67, 73, 78),
            "地下机械间");
        AddFeature(
            CampaignMapFeatureKind.Room,
            new Rectangle(1760, 840, 400, 500),
            new Color(67, 73, 78),
            "实验流水线");

        AddFeature(CampaignMapFeatureKind.Conveyor, new Rectangle(820, 430, 800, 34), belt, "上层传送带");
        AddFeature(CampaignMapFeatureKind.Conveyor, new Rectangle(820, 780, 800, 34), belt, "主传送带");
        AddFeature(CampaignMapFeatureKind.Conveyor, new Rectangle(820, 1110, 800, 34), belt, "回收传送带");
        AddFeature(CampaignMapFeatureKind.Catwalk, new Rectangle(760, 610, 930, 34), new Color(90, 103, 108), "中层天桥");
        AddFeature(CampaignMapFeatureKind.Catwalk, new Rectangle(1170, 250, 34, 1000), new Color(90, 103, 108), "检修通道");

        AddFactoryMachine(920, 310, 160, 64);
        AddFactoryMachine(1210, 310, 160, 64);
        AddFactoryMachine(1480, 310, 120, 64);
        AddFactoryMachine(920, 515, 130, 80);
        AddFactoryMachine(1090, 515, 130, 80);
        AddFactoryMachine(1290, 515, 130, 80);
        AddFactoryMachine(1480, 515, 130, 80);
        AddFactoryMachine(920, 850, 130, 80);
        AddFactoryMachine(1090, 850, 130, 80);
        AddFactoryMachine(1290, 850, 130, 80);
        AddFactoryMachine(1480, 850, 130, 80);
        AddFactoryMachine(920, 1180, 170, 62);
        AddFactoryMachine(1210, 1180, 170, 62);
        AddFactoryMachine(1480, 1180, 120, 62);

        AddFeature(CampaignMapFeatureKind.Tunnel, new Rectangle(1840, 560, 180, 120), new Color(45, 45, 47), "地下通道");
        AddFeature(CampaignMapFeatureKind.Container, new Rectangle(1785, 1000, 90, 180), new Color(94, 83, 58), "实验舱");
        AddFeature(CampaignMapFeatureKind.Container, new Rectangle(1900, 1000, 90, 180), new Color(94, 83, 58), "实验舱");
        AddPatrol(500, 410);
        AddPatrol(1080, 690);
        AddPatrol(1450, 690);
        AddPatrol(1950, 420);
        AddPatrol(530, 1230);
        AddPatrol(1240, 1290);
        AddPatrol(1950, 1200);
    }

    private void CreateAbyssLayout()
    {
        Zones.Add(new Rectangle(24, 24, 2352, 1552));
        Color concrete = new(99, 91, 79);
        Color warehouse = new(105, 100, 88);
        Color rail = new(112, 104, 91);
        AddFeature(CampaignMapFeatureKind.Grass, new Rectangle(120, 150, 310, 500), new Color(52, 76, 53));
        AddFeature(CampaignMapFeatureKind.Grass, new Rectangle(1600, 170, 500, 340), new Color(52, 76, 53));
        AddFeature(CampaignMapFeatureKind.Road, new Rectangle(190, 680, 2020, 250), new Color(68, 64, 57), "基地中央道路");
        AddFeature(CampaignMapFeatureKind.Road, new Rectangle(960, 150, 250, 1300), new Color(68, 64, 57), "指挥区大道");

        AddBaseWarehouse(290, 190, 520, 280, warehouse, "E2 后勤仓库");
        AddBaseWarehouse(1650, 220, 520, 260, warehouse, "北侧仓储区");
        AddBaseWarehouse(1430, 520, 330, 250, new Color(88, 87, 84), "检查站营房");
        AddBaseWarehouse(280, 1030, 520, 280, warehouse, "装甲列车车库");
        AddBaseWarehouse(1620, 1010, 520, 300, warehouse, "D-2 通信仓库");
        AddFeature(
            CampaignMapFeatureKind.Dome,
            new Rectangle(1050, 560, 300, 300),
            new Color(102, 110, 106),
            "D-2 主穹顶");
        AddFeature(
            CampaignMapFeatureKind.Bunker,
            new Rectangle(620, 740, 250, 130),
            concrete,
            "地下掩体入口");
        AddFeature(
            CampaignMapFeatureKind.Bunker,
            new Rectangle(1510, 740, 260, 130),
            concrete,
            "库房密闭门");
        AddFeature(CampaignMapFeatureKind.Rail, new Rectangle(180, 1190, 2050, 70), rail, "装甲列车铁路");
        AddFeature(CampaignMapFeatureKind.Container, new Rectangle(840, 1230, 150, 60), new Color(76, 89, 66), "货运车厢");
        AddFeature(CampaignMapFeatureKind.Container, new Rectangle(1020, 1230, 150, 60), new Color(76, 89, 66), "货运车厢");
        AddFeature(CampaignMapFeatureKind.Container, new Rectangle(1200, 1230, 150, 60), new Color(76, 89, 66), "货运车厢");
        AddFeature(CampaignMapFeatureKind.Tunnel, new Rectangle(2040, 1310, 210, 120), new Color(37, 39, 40), "南侧检查站地下");

        AddPatrol(650, 580);
        AddPatrol(1210, 470);
        AddPatrol(1850, 650);
        AddPatrol(620, 1180);
        AddPatrol(1250, 1120);
        AddPatrol(1910, 1160);
    }

    private void AddFeature(
        CampaignMapFeatureKind kind,
        Rectangle bounds,
        Color color,
        string label = "")
    {
        MapFeatures.Add(new CampaignMapFeature
        {
            Kind = kind,
            Bounds = bounds,
            Color = color,
            Label = label
        });
    }

    private void AddCityBuilding(
        int x,
        int y,
        int width,
        int height,
        Color buildingColor,
        Color windowColor,
        string label)
    {
        AddFeature(
            CampaignMapFeatureKind.Building,
            new Rectangle(x, y, width, height),
            buildingColor,
            label);
        AddFeature(
            CampaignMapFeatureKind.Room,
            new Rectangle(x + 18, y + 18, width - 36, height - 36),
            windowColor * 0.72f);
        Walls.Add(new Rectangle(x, y, width, height));
    }

    private void AddFactoryMachine(int x, int y, int width, int height)
    {
        AddFeature(
            CampaignMapFeatureKind.Machine,
            new Rectangle(x, y, width, height),
            new Color(122, 113, 96));
        Walls.Add(new Rectangle(x, y, width, height));
    }

    private void AddBaseWarehouse(
        int x,
        int y,
        int width,
        int height,
        Color color,
        string label)
    {
        AddFeature(
            CampaignMapFeatureKind.Warehouse,
            new Rectangle(x, y, width, height),
            color,
            label);
        AddFeature(
            CampaignMapFeatureKind.Room,
            new Rectangle(x + 18, y + 18, width - 36, height - 36),
            new Color(73, 76, 72));
        Walls.Add(new Rectangle(x, y, width, height));
    }

    private void AddPatrol(float x, float y)
    {
        _patrolPoints.Add(new Vector2(x, y));
    }

    private void CreateLoot(CampaignChapter chapter)
    {
        Vector2[] points =
        {
            new(330f, 780f),
            new(620f, 690f),
            new(820f, 960f),
            new(980f, 520f),
            new(1180f, 880f),
            new(1420f, 430f),
            new(1560f, 780f),
            new(1780f, 540f),
            new(1910f, 880f),
            new(2060f, 1160f),
            new(670f, 1240f),
            new(1280f, 1320f),
            new(1830f, 1280f),
            new(280f, 430f),
            new(2120f, 470f)
        };
        int cursor = 0;
        AddLoot(RaidLootKind.DataShard, 180, points[cursor++]);
        AddLoot(RaidLootKind.DataShard, 220, points[cursor++]);
        AddLoot(RaidLootKind.DataShard, 260, points[cursor++]);
        AddLoot(RaidLootKind.DataShard, 300, points[cursor++]);
        AddLoot(RaidLootKind.DataShard, 340, points[cursor++]);
        AddLoot(RaidLootKind.PirateCredential, 420, points[cursor++]);
        AddLoot(RaidLootKind.InsuranceLedger, 650, points[cursor++]);
        for (int i = 0; i < 6; i++)
        {
            AddLoot(RaidLootKind.Iron, 1, points[cursor++ % points.Length]);
        }
        for (int i = 0; i < 4; i++)
        {
            AddLoot(RaidLootKind.Gold, 1, points[cursor++ % points.Length]);
        }
        for (int i = 0; i < 3; i++)
        {
            AddLoot(RaidLootKind.Diamond, 1, points[cursor++ % points.Length]);
        }

        if (chapter.RequiredLoot != RaidLootKind.None)
        {
            int amount = GetRequiredLootSpawnCount(chapter);
            for (int i = 0; i < amount; i++)
            {
                AddLoot(chapter.RequiredLoot, LootValue(chapter.RequiredLoot), points[cursor++ % points.Length]);
            }
        }
        if (chapter.SecondaryLoot != RaidLootKind.None)
        {
            AddLoot(chapter.SecondaryLoot, LootValue(chapter.SecondaryLoot), points[cursor++ % points.Length]);
            AddLoot(chapter.SecondaryLoot, LootValue(chapter.SecondaryLoot), points[cursor++ % points.Length]);
        }
        if (chapter.TertiaryLoot != RaidLootKind.None)
        {
            AddLoot(chapter.TertiaryLoot, LootValue(chapter.TertiaryLoot), points[cursor++ % points.Length]);
            AddLoot(chapter.TertiaryLoot, LootValue(chapter.TertiaryLoot), points[cursor++ % points.Length]);
        }

        switch (SelectedMapStyle)
        {
            case MapStyle.Desert:
                AddLoot(RaidLootKind.MachineryPart, 340, points[cursor++ % points.Length]);
                AddLoot(RaidLootKind.AloneDiary, 580, points[cursor++ % points.Length]);
                AddLoot(RaidLootKind.TrainPart, 1250, points[cursor++ % points.Length]);
                break;
            case MapStyle.Nether:
                AddLoot(RaidLootKind.ServerLog, 1100, points[cursor++ % points.Length]);
                AddLoot(RaidLootKind.PhoneRecording, 1550, points[cursor++ % points.Length]);
                AddLoot(RaidLootKind.IpDatabase, 2300, points[cursor++ % points.Length]);
                break;
            default:
                AddLoot(RaidLootKind.BuildingScreenshot, 300, points[cursor++ % points.Length]);
                AddLoot(RaidLootKind.PirateCredential, 460, points[cursor++ % points.Length]);
                break;
        }
    }

    private void AddLoot(RaidLootKind kind, int value, Vector2 position)
    {
        Loot.Add(new CampaignRaidLoot
        {
            Id = _nextLootId++,
            Kind = kind,
            Label = RaidLootInfo.Name(kind),
            Value = value,
            Position = FindOpenPoint(position),
            Pulse = _random.NextSingle() * MathHelper.TwoPi
        });
    }

    private static int GetRequiredLootSpawnCount(CampaignChapter chapter)
    {
        if (chapter.ObjectiveKind == RaidObjectiveKind.ExtractValue)
        {
            int unitValue = Math.Max(1, LootValue(chapter.RequiredLoot));
            int estimated = (Math.Max(1, chapter.RequiredAmount) + unitValue - 1) / unitValue;
            return Math.Clamp(estimated + 2, 6, 18);
        }

        return Math.Clamp(Math.Max(1, chapter.RequiredAmount) + 2, 1, 18);
    }

    private static int LootValue(RaidLootKind kind)
    {
        return kind switch
        {
            RaidLootKind.DataShard => 220,
            RaidLootKind.PirateCredential => 460,
            RaidLootKind.BuildingScreenshot => 320,
            RaidLootKind.MachineryPart => 360,
            RaidLootKind.AloneDiary => 620,
            RaidLootKind.TrainPart => 1250,
            RaidLootKind.IpDatabase => 2300,
            RaidLootKind.PhoneRecording => 1550,
            RaidLootKind.ServerLog => 1100,
            RaidLootKind.InsuranceLedger => 700,
            _ => 100
        };
    }

    private void SpawnHostiles(CampaignChapter chapter)
    {
        SpawnFactionSquad(
            chapter.Faction,
            new[]
            {
                new Vector2(520f, 500f),
                new Vector2(760f, 1160f),
                new Vector2(1030f, 1280f),
                new Vector2(430f, 860f)
            },
            new[] { "阵营盟友" });

        RaidFaction[] otherFactions = new[]
        {
            RaidFaction.Auditors,
            RaidFaction.FurryGuard,
            RaidFaction.Scavengers
        }.Where(faction => faction != chapter.Faction).ToArray();
        Vector2[][] factionSpawns =
        {
            new[]
            {
                new Vector2(1880f, 420f),
                new Vector2(2020f, 720f),
                new Vector2(1740f, 1060f),
                new Vector2(2110f, 1280f)
            },
            new[]
            {
                new Vector2(1160f, 430f),
                new Vector2(1320f, 640f),
                new Vector2(980f, 900f),
                new Vector2(1390f, 1160f)
            }
        };
        string[][] factionNames =
        {
            new[] { "清算者审计员", "清算者护卫", "清算者调查员", "清算者记录员" },
            new[] { "福瑞守门员", "福瑞巡逻兵", "福瑞猎手", "福瑞地勤" },
            new[] { "拾荒枪手", "拾荒搜刮者", "拾荒向导", "拾荒护卫" }
        };
        for (int group = 0; group < otherFactions.Length; group++)
        {
            int factionIndex = (int)otherFactions[group] - 1;
            string[] codenames = factionIndex >= 0 && factionIndex < factionNames.Length
                ? factionNames[factionIndex]
                : new[] { "敌对小队" };
            SpawnFactionSquad(
                otherFactions[group],
                factionSpawns[group],
                codenames);
        }
    }

    private void SpawnFactionSquad(
        RaidFaction faction,
        IReadOnlyList<Vector2> spawns,
        IReadOnlyList<string> codenames)
    {
        string[] ranks = { "队长", "步枪手", "斥候", "守卫" };
        for (int i = 0; i < spawns.Count; i++)
        {
            string codename = codenames.Count > 0
                ? codenames[i % codenames.Count]
                : "阵营成员";
            AddHostile(
                codename + " " + ranks[i % ranks.Length],
                faction,
                spawns[i],
                i == 0 ? 2 : i % 2);
        }
    }

    private CampaignRaidActor AddHostile(
        string name,
        RaidFaction faction,
        Vector2 position,
        int rifleTier)
    {
        CampaignRaidActor actor = new()
        {
            Id = _nextActorId++,
            Name = name,
            Faction = faction,
            Position = FindOpenPoint(position),
            Facing = Vector2.UnitX,
            PatrolTarget = _patrolPoints.Count > 0
                ? _patrolPoints[_random.Next(_patrolPoints.Count)]
                : FindOpenPoint(position),
            MaxHealth = 90f + rifleTier * 20f,
            Health = 90f + rifleTier * 20f,
            Armor = rifleTier * 15f,
            RifleTier = rifleTier,
            Alive = true
        };
        Actors.Add(actor);
        return actor;
    }

    private void UpdatePlayer(float dt, CampaignRaidInput input)
    {
        if (!Player.Alive)
        {
            return;
        }

        Player.HitFlash = Math.Max(0f, Player.HitFlash - dt);
        Player.FireCooldown = Math.Max(0f, Player.FireCooldown - dt);

        if (input.SelectSlot >= 0 && input.SelectSlot <= 6)
        {
            TrySelectSlot(input.SelectSlot);
        }

        Vector2 move = input.Move;
        if (move.LengthSquared() > 1f)
        {
            move = SafeNormalize(move);
        }
        bool sprinting = input.SprintHeld && move.LengthSquared() > 0.01f && Stamina > 1f;
        float baseSpeed = ArmorLevel switch
        {
            2 => 174f,
            1 => 190f,
            _ => 202f
        };
        if (SlowTimer > 0f)
        {
            baseSpeed *= 0.8f;
        }
        if (HasHeavyTrainPart)
        {
            baseSpeed *= 0.85f;
        }
        float speed = baseSpeed * (sprinting ? 1.42f : 1f);
        MoveActor(Player, move * speed * dt);
        Stamina = MathHelper.Clamp(
            Stamina + (sprinting ? -34f : 20f) * dt,
            0f,
            100f);

        if (input.AimDirection.LengthSquared() > 0.01f)
        {
            Player.Facing = SafeNormalize(input.AimDirection, Player.Facing);
        }
        else if (move.LengthSquared() > 0.01f)
        {
            Player.Facing = SafeNormalize(move, Player.Facing);
        }

        if (SelectedSlot is >= 0 and < 3)
        {
            CampaignWeaponKind weapon = GetWeaponSlot(SelectedSlot);
            if (weapon is CampaignWeaponKind.Rifle or CampaignWeaponKind.HeavyRifle)
            {
                if (input.AttackHeld)
                {
                    FireRifle();
                }
            }
            else if (input.AttackPressed)
            {
                if (weapon == CampaignWeaponKind.Bow)
                {
                    FireBow();
                }
                else if (weapon is CampaignWeaponKind.StoneSword or
                         CampaignWeaponKind.IronSword or
                         CampaignWeaponKind.DiamondSword)
                {
                    SwingSword();
                }
            }
            return;
        }

        if (!input.AttackPressed)
        {
            return;
        }

        if (SelectedSlot == 3)
        {
            UseGoldenApple();
        }
        else if (SelectedSlot == 4)
        {
            UseSpyDetector();
        }
        else if (SelectedSlot == 5)
        {
            ThrowTnt();
        }
        else if (SelectedSlot == 6)
        {
            ThrowFireball();
        }
    }

    private void FireBow()
    {
        if (Player.FireCooldown > 0f)
        {
            return;
        }
        if (!HasBow || Arrows <= 0)
        {
            Player.FireCooldown = 0.4f;
            SetMessage(HasBow ? "箭矢耗尽" : "没有购买弓", 1.4f);
            return;
        }

        Arrows--;
        Player.FireCooldown = 0.48f;
        CampaignRaidActor? target = FindShotTarget(Player, 620f, 0.96f);
        Vector2 end = Player.Position + Player.Facing * 620f;
        if (target != null)
        {
            end = target.Position;
            DamageActor(target, 38, Player.Position, true);
        }
        Tracers.Add(new CampaignTracer
        {
            Start = Player.Position + Player.Facing * 16f,
            End = end,
            Color = new Color(225, 235, 242),
            Life = 0.18f,
            InitialLife = 0.18f
        });
    }

    private void FireRifle()
    {
        if (Player.FireCooldown > 0f)
        {
            return;
        }
        if (!HasRifle || RifleAmmo <= 0)
        {
            Player.FireCooldown = 0.4f;
            SetMessage(HasRifle ? "步枪弹药耗尽" : "没有步枪", 1.4f);
            return;
        }

        RifleAmmo--;
        Player.FireCooldown = RifleLevel switch
        {
            2 => 0.16f,
            1 => 0.2f,
            _ => 0.27f
        };
        int damage = 22 + RifleLevel * 9;
        CampaignRaidActor? target = FindShotTarget(Player, 690f, 0.965f);
        Vector2 end = Player.Position + Player.Facing * 690f;
        if (target != null)
        {
            end = target.Position;
            DamageActor(target, damage, Player.Position, true);
        }
        Tracers.Add(new CampaignTracer
        {
            Start = Player.Position + Player.Facing * 18f,
            End = end,
            Color = new Color(255, 224, 118),
            Life = 0.11f,
            InitialLife = 0.11f
        });
    }

    private void SwingSword()
    {
        if (Player.FireCooldown > 0f)
        {
            return;
        }

        Player.FireCooldown = 0.48f;
        CampaignRaidActor? target = FindShotTarget(Player, 68f, 0.45f);
        Tracers.Add(new CampaignTracer
        {
            Start = Player.Position + Player.Facing * 10f,
            End = Player.Position + Player.Facing * 62f,
            Color = new Color(220, 230, 240),
            Life = 0.08f,
            InitialLife = 0.08f
        });
        if (target != null)
        {
            DamageActor(target, 22 + SwordLevel * 8, Player.Position, true);
        }
    }

    private void UseGoldenApple()
    {
        if (Player.FireCooldown > 0f)
        {
            return;
        }
        if (GoldenApples <= 0)
        {
            SetMessage("没有金苹果", 1.5f);
            return;
        }
        if (Player.Health >= Player.MaxHealth - 0.5f)
        {
            SetMessage("生命值已满", 1.5f);
            return;
        }

        GoldenApples--;
        Player.FireCooldown = 0.5f;
        Player.Health = Math.Min(Player.MaxHealth, Player.Health + 45f);
        SetMessage("使用金苹果 +45 生命", 1.8f);
    }

    private void UseSpyDetector()
    {
        if (Player.FireCooldown > 0f)
        {
            return;
        }
        if (SpyDetectorUses <= 0)
        {
            SetMessage("间谍识破器次数不足", 1.5f);
            return;
        }

        SpyDetectorUses--;
        Player.FireCooldown = 0.8f;
        ScanRevealTimer = 6f;
        SetMessage("识破器扫描完成：显示附近人员阵营", 3f);
        EvaluateObjective();
    }

    private void ThrowTnt()
    {
        if (Player.FireCooldown > 0f)
        {
            return;
        }
        if (Tnt <= 0)
        {
            SetMessage("没有 TNT", 1.5f);
            return;
        }

        Tnt--;
        Player.FireCooldown = 0.9f;
        Vector2 impact = Player.Position + Player.Facing * 250f;
        Tracers.Add(new CampaignTracer
        {
            Start = Player.Position + Player.Facing * 16f,
            End = impact,
            Color = new Color(245, 82, 58),
            Life = 0.28f,
            InitialLife = 0.28f
        });
        DamageEnemiesInRadius(impact, 92f, 72f);
        SetMessage("TNT 爆炸", 1.2f);
    }

    private void ThrowFireball()
    {
        if (Player.FireCooldown > 0f)
        {
            return;
        }
        if (Fireballs <= 0)
        {
            SetMessage("没有烈焰弹", 1.5f);
            return;
        }

        Fireballs--;
        Player.FireCooldown = 0.72f;
        Vector2 impact = Player.Position + Player.Facing * 360f;
        Tracers.Add(new CampaignTracer
        {
            Start = Player.Position + Player.Facing * 16f,
            End = impact,
            Color = new Color(255, 145, 48),
            Life = 0.24f,
            InitialLife = 0.24f
        });
        DamageEnemiesInRadius(impact, 112f, 46f);
        SetMessage("烈焰弹爆炸", 1.2f);
    }

    private void DamageEnemiesInRadius(Vector2 center, float radius, float damage)
    {
        foreach (CampaignRaidActor actor in Actors.Where(actor =>
                     actor.Alive &&
                     actor.Faction != Player.Faction &&
                     Vector2.DistanceSquared(actor.Position, center) <= radius * radius))
        {
            DamageActor(actor, damage, center, true);
        }
    }

    private CampaignRaidActor? FindShotTarget(
        CampaignRaidActor source,
        float range,
        float minimumDot)
    {
        return Actors
            .Where(actor => actor.Alive &&
                            actor.Faction != source.Faction &&
                            Vector2.DistanceSquared(actor.Position, source.Position) <= range * range)
            .Select(actor => new
            {
                Actor = actor,
                Direction = SafeNormalize(actor.Position - source.Position, source.Facing)
            })
            .Where(candidate =>
                Vector2.Dot(source.Facing, candidate.Direction) >= minimumDot &&
                HasLineOfSight(source.Position, candidate.Actor.Position))
            .OrderBy(candidate => Vector2.DistanceSquared(candidate.Actor.Position, source.Position))
            .Select(candidate => candidate.Actor)
            .FirstOrDefault();
    }

    private void UpdateActors(float dt)
    {
        foreach (CampaignRaidActor actor in Actors.Where(actor => actor.Alive))
        {
            actor.FireCooldown = Math.Max(0f, actor.FireCooldown - dt);
            actor.HitFlash = Math.Max(0f, actor.HitFlash - dt);
            CampaignRaidActor? actorTarget = Actors
                .Where(other =>
                    other != actor &&
                    other.Alive &&
                    other.Faction != actor.Faction &&
                    Vector2.DistanceSquared(other.Position, actor.Position) <= 500f * 500f &&
                    HasLineOfSight(actor.Position, other.Position))
                .OrderBy(other => Vector2.DistanceSquared(other.Position, actor.Position))
                .FirstOrDefault();
            bool playerIsEnemy = Player.Alive && Player.Faction != actor.Faction;
            float playerDistance = Vector2.Distance(actor.Position, Player.Position);
            float detectRange = 500f;
            if (LedgerAlertTimer > 0f)
            {
                detectRange = Math.Max(detectRange, 700f);
            }
            if (IsServerLogFlashing)
            {
                detectRange = Math.Max(detectRange, 560f);
            }
            bool canSeePlayer = playerIsEnemy &&
                                (TrackedTimer > 0f || playerDistance <= detectRange) &&
                                HasLineOfSight(actor.Position, Player.Position);
            float actorDistance = actorTarget == null
                ? float.PositiveInfinity
                : Vector2.Distance(actor.Position, actorTarget.Position);

            if (canSeePlayer && playerDistance <= actorDistance)
            {
                Vector2 direction = SafeNormalize(Player.Position - actor.Position, actor.Facing);
                actor.Facing = direction;
                if (playerDistance > 245f)
                {
                    MoveActor(actor, direction * 105f * dt);
                }
                else if (playerDistance < 130f)
                {
                    Vector2 retreat = -direction;
                    MoveActor(actor, retreat * 65f * dt);
                }

                if (actor.FireCooldown <= 0f && playerDistance <= 470f)
                {
                    actor.FireCooldown = 0.58f + _random.NextSingle() * 0.28f;
                    Tracers.Add(new CampaignTracer
                    {
                        Start = actor.Position + direction * 15f,
                        End = Player.Position,
                        Color = new Color(255, 120, 85)
                    });
                    DamagePlayer(10f + actor.RifleTier * 4f);
                }
                continue;
            }
            if (actorTarget != null)
            {
                Vector2 direction = SafeNormalize(actorTarget.Position - actor.Position, actor.Facing);
                actor.Facing = direction;
                if (actorDistance > 245f)
                {
                    MoveActor(actor, direction * 105f * dt);
                }
                else if (actorDistance < 130f)
                {
                    MoveActor(actor, -direction * 65f * dt);
                }
                if (actor.FireCooldown <= 0f && actorDistance <= 470f)
                {
                    actor.FireCooldown = 0.58f + _random.NextSingle() * 0.28f;
                    Tracers.Add(new CampaignTracer
                    {
                        Start = actor.Position + direction * 15f,
                        End = actorTarget.Position,
                        Color = new Color(255, 120, 85)
                    });
                    DamageActor(
                        actorTarget,
                        10f + actor.RifleTier * 4f,
                        actor.Position,
                        false);
                }
                continue;
            }

            Vector2 toPatrol = actor.PatrolTarget - actor.Position;
            if (toPatrol.LengthSquared() < 40f * 40f || _patrolPoints.Count == 0)
            {
                actor.PatrolTarget = _patrolPoints.Count > 0
                    ? _patrolPoints[_random.Next(_patrolPoints.Count)]
                    : actor.Position;
            }
            else
            {
                Vector2 patrolDirection = SafeNormalize(toPatrol, actor.Facing);
                actor.Facing = patrolDirection;
                MoveActor(actor, patrolDirection * 62f * dt);
            }
        }
    }

    private void DamageActor(
        CampaignRaidActor target,
        float damage,
        Vector2 source,
        bool creditPlayer)
    {
        if (!target.Alive)
        {
            return;
        }

        float armorReduction = MathHelper.Clamp(target.Armor / 100f, 0f, 0.45f);
        target.Armor = Math.Max(0f, target.Armor - damage * 0.35f);
        target.Health -= damage * (1f - armorReduction);
        target.HitFlash = 0.16f;
        if (target.Health > 0f)
        {
            return;
        }

        target.Alive = false;
        target.Health = 0f;
        if (creditPlayer)
        {
            EnemyDefeats++;
            SetMessage("击倒 " + target.Name, 1.4f);
            EvaluateObjective();
        }
    }

    private void DamagePlayer(float damage)
    {
        if (!Player.Alive || IsFinished)
        {
            return;
        }

        float armorReduction = ArmorLevel switch
        {
            2 => 0.4f,
            1 => 0.2f,
            _ => 0f
        };
        Player.Armor = Math.Max(0f, Player.Armor - damage * 0.45f);
        Player.Health -= damage * (1f - armorReduction);
        HitFlash = 0.2f;
        if (Player.Health > 0f)
        {
            return;
        }

        Player.Health = 0f;
        Player.Alive = false;
        FinishRaid(CampaignRaidPhase.Died, "你在搜刮途中阵亡");
    }

    private void MoveActor(CampaignRaidActor actor, Vector2 delta)
    {
        Vector2 next = actor.Position + new Vector2(delta.X, 0f);
        if (!IsBlocked(next))
        {
            actor.Position = next;
        }

        next = actor.Position + new Vector2(0f, delta.Y);
        if (!IsBlocked(next))
        {
            actor.Position = next;
        }
    }

    private bool IsBlocked(Vector2 position)
    {
        if (position.X < ActorRadius ||
            position.Y < ActorRadius ||
            position.X > WorldWidth - ActorRadius ||
            position.Y > WorldHeight - ActorRadius)
        {
            return true;
        }

        Rectangle bounds = new(
            (int)(position.X - ActorRadius),
            (int)(position.Y - ActorRadius),
            (int)(ActorRadius * 2f),
            (int)(ActorRadius * 2f));
        return Walls.Any(wall => wall.Intersects(bounds));
    }

    private bool HasLineOfSight(Vector2 start, Vector2 end)
    {
        float distance = Vector2.Distance(start, end);
        int steps = Math.Max(2, (int)(distance / 28f));
        for (int i = 1; i < steps; i++)
        {
            float t = i / (float)steps;
            Vector2 point = Vector2.Lerp(start, end, t);
            if (Walls.Any(wall => wall.Contains(point.ToPoint())))
            {
                return false;
            }
        }
        return true;
    }

    private void UpdateTracers(float dt)
    {
        foreach (CampaignTracer tracer in Tracers)
        {
            tracer.Life -= dt;
        }
        Tracers.RemoveAll(tracer => tracer.Life <= 0f);

        foreach (CampaignSearchMarker marker in SearchMarkers)
        {
            marker.Life -= dt;
        }
        SearchMarkers.RemoveAll(marker => marker.Life <= 0f);

        foreach (CampaignRaidLoot loot in Loot)
        {
            loot.Pulse += dt * 2.8f;
        }
    }

    private void UpdateSearch(float dt, CampaignRaidInput input)
    {
        ActiveLoot = Loot
            .Where(loot => !loot.Searched &&
                           Vector2.DistanceSquared(loot.Position, Player.Position) <= 54f * 54f)
            .OrderBy(loot => Vector2.DistanceSquared(loot.Position, Player.Position))
            .FirstOrDefault();
        ActiveExtraction = Extractions
            .OrderBy(point => Vector2.DistanceSquared(point.Position, Player.Position))
            .FirstOrDefault(point =>
                Vector2.DistanceSquared(point.Position, Player.Position) <= 66f * 66f);

        if (ActiveLoot == null)
        {
            SearchProgress = Math.Max(0f, SearchProgress - dt * 2f);
            return;
        }

        bool searching = input.InteractHeld &&
                         input.Move.LengthSquared() < 0.01f &&
                         !input.AttackHeld;
        if (!searching)
        {
            SearchProgress = Math.Max(0f, SearchProgress - dt * 1.8f);
            return;
        }

        float requiredSearchSeconds = ActiveLoot.Kind == RaidLootKind.InsuranceLedger
            ? 4f
            : 1.35f;
        SearchProgress = Math.Min(requiredSearchSeconds, SearchProgress + dt);
        if (SearchProgress < requiredSearchSeconds)
        {
            return;
        }

        if (Inventory.Count >= InventoryCapacity)
        {
            SearchProgress = 0f;
            SetMessage("背包已满，无法继续搜刮", 2f);
            return;
        }

        ActiveLoot.Searched = true;
        AddLootToInventory(ActiveLoot.Kind);
        SearchMarkers.Add(new CampaignSearchMarker { Position = ActiveLoot.Position });
        SetMessage(
            "获得 " + ActiveLoot.Label +
            (ActiveLoot.Kind is RaidLootKind.Iron or RaidLootKind.Gold or RaidLootKind.Diamond
                ? " +1"
                : "  +" + ActiveLoot.Value),
            2f);
        ApplyLootMechanics(ActiveLoot.Kind, fromSearch: true);
        SearchProgress = 0f;
        EvaluateObjective();
    }

    private void UpdateExtraction(float dt, CampaignRaidInput input)
    {
        if (ActiveLoot != null || ActiveExtraction == null)
        {
            ExtractionProgress = Math.Max(0f, ExtractionProgress - dt * 2f);
            return;
        }

        bool extracting = input.InteractHeld &&
                          input.Move.LengthSquared() < 0.01f &&
                          !input.AttackHeld;
        if (!extracting)
        {
            ExtractionProgress = Math.Max(0f, ExtractionProgress - dt * 2f);
            return;
        }

        float requiredSeconds = 5f + ExtraExtractionSeconds;
        ExtractionProgress = Math.Min(requiredSeconds, ExtractionProgress + dt);
        if (ExtractionProgress >= requiredSeconds)
        {
            FinishRaid(CampaignRaidPhase.Extracted, "成功离开离线事故服务器");
        }
    }

    private void UpdateEvents()
    {
        if (EventTimer > 0f || IsFinished)
        {
            return;
        }

        EventTimer = 82f + _random.NextSingle() * 28f;
        EventsSurvived++;
        switch (SelectedMapStyle)
        {
            case MapStyle.Desert:
                ActiveEvent = "一个人开火车";
                SpawnHunters(2);
                HuntedCount += 2;
                SetMessage("事件：流水线警报 - 福瑞卫队正在抵达", 4f);
                break;
            case MapStyle.Nether:
                ActiveEvent = "明天再搞";
                SlowTimer = 45f;
                SetMessage("事件：明天再搞 - 移动速度降低 20%", 4f);
                if (Inventory.Contains(RaidLootKind.IpDatabase))
                {
                    TrackedTimer = 300f;
                    SpawnHunters(2);
                    HuntedCount += 2;
                }
                break;
            default:
                ActiveEvent = "查 IP";
                TrackedTimer = 300f;
                SpawnHunters(2);
                HuntedCount += 2;
                SetMessage("事件：查 IP - 敌对阵营已获得你的位置", 4f);
                break;
        }
        TriggerMilestoneRadio();
        EvaluateObjective();
    }

    private void UpdateHazards(float dt)
    {
        if (HasIpDatabase)
        {
            IpStrikeTimer = Math.Max(0f, IpStrikeTimer - dt);
            if (IpStrikeTimer <= 0f)
            {
                IpStrikeTimer = 12f;
                TrackedTimer = Math.Max(TrackedTimer, 6f);
                int aliveHostiles = Actors.Count(actor => actor.Alive && actor.Faction != Player.Faction);
                if (aliveHostiles < 18)
                {
                    SpawnHunters(1);
                    HuntedCount++;
                    if (Actors.Count > 0)
                    {
                        Actors[^1].PatrolTarget = Player.Position;
                    }
                }
                AlertHostilesInRadius(900f);
                SetMessage("定位打击警报：IP 数据库已锁定你的当前坐标", 3.5f);
            }
        }

        if (HasServerLog)
        {
            if (IsServerLogFlashing)
            {
                _serverLogFlashTimer = Math.Max(0f, _serverLogFlashTimer - dt);
                if (_serverLogFlashTimer <= 0f)
                {
                    IsServerLogFlashing = false;
                }
            }

            ServerLogPulseTimer = Math.Max(0f, ServerLogPulseTimer - dt);
            if (ServerLogPulseTimer <= 0f)
            {
                ServerLogPulseTimer = 6f;
                IsServerLogFlashing = true;
                _serverLogFlashTimer = 1.5f;
                AlertHostilesInRadius(560f);
                SetMessage("蓝光脉冲：服务器日志正在暴露你的方位", 2.2f);
            }
        }
    }

    private void UpdateRadioDialogue(float dt)
    {
        if (ActiveRadioDialogue == null)
        {
            return;
        }

        ActiveRadioTimer = Math.Max(0f, ActiveRadioTimer - dt);
        if (ActiveRadioTimer <= 0f)
        {
            AdvanceRadioDialogue();
        }
    }

    private void ApplyLootMechanics(RaidLootKind kind, bool fromSearch)
    {
        switch (kind)
        {
            case RaidLootKind.TrainPart:
                HasHeavyTrainPart = true;
                if (fromSearch)
                {
                    SetMessage("重度负重：火车部件使移动速度降低 15%", 3.5f);
                }
                break;
            case RaidLootKind.IpDatabase:
                bool firstIpDatabase = !HasIpDatabase;
                HasIpDatabase = true;
                if (firstIpDatabase)
                {
                    IpStrikeTimer = 12f;
                }
                TrackedTimer = Math.Max(TrackedTimer, 300f);
                if (fromSearch)
                {
                    HuntedCount += 2;
                    SpawnHunters(2);
                    SetMessage("警报触发：IP 数据库每 12 秒定位打击，撤离读条 +3 秒", 4f);
                }
                break;
            case RaidLootKind.InsuranceLedger:
                LedgerAlertTimer = 6f;
                AlertHostilesInRadius(700f);
                if (fromSearch)
                {
                    SetMessage("破译警报：保险账本触发防盗信号，附近敌人正在围拢！", 4f);
                }
                break;
            case RaidLootKind.ServerLog:
                if (!HasServerLog)
                {
                    HasServerLog = true;
                    ServerLogPulseTimer = 6f;
                    IsServerLogFlashing = false;
                    _serverLogFlashTimer = 0f;
                }
                if (fromSearch)
                {
                    SetMessage("高危日志：服务器日志每 6 秒发出蓝光脉冲暴露方位", 3.5f);
                }
                break;
        }

        if (IsStoryLoot(kind))
        {
            TriggerLootRadio();
        }
    }

    private void AlertHostilesInRadius(float radius)
    {
        float radiusSquared = radius * radius;
        foreach (CampaignRaidActor actor in Actors)
        {
            if (actor.Alive &&
                actor.Faction != Player.Faction &&
                Vector2.DistanceSquared(actor.Position, Player.Position) <= radiusSquared)
            {
                actor.PatrolTarget = Player.Position;
            }
        }
    }

    private static bool IsStoryLoot(RaidLootKind kind)
    {
        return kind is not (RaidLootKind.None or
            RaidLootKind.Iron or
            RaidLootKind.Gold or
            RaidLootKind.Diamond);
    }

    private void TriggerLootRadio()
    {
        if (_radioLootTriggered || Chapter?.RadioLines == null || Chapter.RadioLines.Count == 0)
        {
            return;
        }

        _radioLootTriggered = true;
        QueueRadioDialogue(Chapter.RadioLines[0]);
    }

    private void TriggerMilestoneRadio()
    {
        if (_radioObjectiveOrEventTriggered || Chapter?.RadioLines == null)
        {
            return;
        }

        _radioObjectiveOrEventTriggered = true;
        if (Chapter.RadioLines.Count == 1)
        {
            if (!_radioLootTriggered)
            {
                _radioLootTriggered = true;
                QueueRadioDialogue(Chapter.RadioLines[0]);
            }
            return;
        }

        for (int i = 1; i < Chapter.RadioLines.Count; i++)
        {
            QueueRadioDialogue(Chapter.RadioLines[i]);
        }
    }

    private void SpawnHunters(int count)
    {
        if (Chapter == null)
        {
            return;
        }

        RaidFaction hostile = Chapter.Faction == RaidFaction.Auditors
            ? RaidFaction.FurryGuard
            : RaidFaction.Auditors;
        for (int i = 0; i < count; i++)
        {
            Vector2 point = new(
                _random.Next(900, 2050),
                _random.Next(260, 1350));
            AddHostile("地球追猎者", hostile, point, 2);
        }
    }

    private void EvaluateObjective()
    {
        if (MissionComplete || Chapter == null || !TaskMapMatches)
        {
            return;
        }

        int required = Math.Max(1, Chapter.RequiredAmount);
        int count = Inventory.Count(kind => kind == Chapter.RequiredLoot);
        int secondary = Inventory.Count(kind => kind == Chapter.SecondaryLoot);
        int tertiary = Inventory.Count(kind => kind == Chapter.TertiaryLoot);
        MissionComplete = Chapter.ObjectiveKind switch
        {
            RaidObjectiveKind.CollectLoot => count >= required,
            RaidObjectiveKind.DefeatEnemies => EnemyDefeats >= required,
            RaidObjectiveKind.ExtractValue =>
                InventoryValue + (Progress?.DataFragmentsBanked ?? 0) >= required,
            RaidObjectiveKind.EvidenceChain =>
                count >= 1 && secondary >= 1 && tertiary >= 1,
            RaidObjectiveKind.ScanWithLog =>
                count >= required && ScanRevealTimer > 0f,
            RaidObjectiveKind.SurviveEvent => EventsSurvived >= required,
            RaidObjectiveKind.ProtectCore =>
                EventsSurvived >= required && count >= 1,
            _ => false
        };
        if (MissionComplete)
        {
            TriggerMilestoneRadio();
            SetMessage("任务目标完成 - 现在可以撤离", 4f);
        }
    }

    private void FinishRaid(CampaignRaidPhase phase, string reason)
    {
        if (IsFinished || Progress == null || Chapter == null)
        {
            return;
        }

        Phase = phase;
        ExtractionProgress = 0f;
        if (phase == CampaignRaidPhase.Extracted)
        {
            Progress.RecordExtraction(InventoryValue, 0);
            Progress.AddRaidResources(CarriedIron, CarriedGold, CarriedDiamond);
            if (MissionComplete)
            {
                FirstCompletion = Progress.CompleteMission(
                    Chapter.Id,
                    Chapter.ExperienceReward);
                if (Chapter.GrantsInsurance)
                {
                    Progress.AddInsuranceToken();
                }
                ResultMessage =
                    "撤离成功 · 带出数据价值 " + InventoryValue +
                    " · 铁 " + CarriedIron +
                    " 金 " + CarriedGold +
                    " 钻 " + CarriedDiamond +
                    " · 任务完成 +" + Chapter.ExperienceReward + " EXP";
                if (Campaign != null &&
                    Campaign.Chapters.LastOrDefault()?.Id == Chapter.Id)
                {
                    ResultMessage += "\n" + Campaign.EndingTitle + "结局：" + Campaign.EndingText;
                }
            }
            else
            {
                ResultMessage =
                    "撤离成功 · 带出数据价值 " + InventoryValue +
                    " · 铁 " + CarriedIron +
                    " 金 " + CarriedGold +
                    " 钻 " + CarriedDiamond +
                    (TaskMapMatches
                        ? " · 任务目标未完成，本局不计任务进度"
                        : " · 当前地图与任务目标地图不匹配");
            }
            return;
        }

        int insuredValue = 0;
        if (Progress.InsuranceEnabled && Progress.InsuranceTokens > 0)
        {
            insuredValue = (int)MathF.Ceiling(InventoryValue * 0.5f);
        }
        int recovered = Progress.RecordFailure(insuredValue);
        ResultMessage =
            reason +
            "\n装备已丢失 · 未保险战利品损失 " + Math.Max(0, InventoryValue - recovered) +
            (recovered > 0 ? " · 保险找回 " + recovered : " · 没有保险补偿");
    }

    private static Vector2 SafeNormalize(Vector2 value, Vector2 fallback = default)
    {
        float lengthSquared = value.LengthSquared();
        if (lengthSquared > 1e-6f)
        {
            return value / MathF.Sqrt(lengthSquared);
        }

        float fallbackLengthSquared = fallback.LengthSquared();
        if (fallbackLengthSquared > 1e-6f)
        {
            return fallback / MathF.Sqrt(fallbackLengthSquared);
        }

        return Vector2.UnitX;
    }

    private Vector2 FindOpenPoint(Vector2 desired)
    {
        if (!IsBlocked(desired))
        {
            return desired;
        }

        for (int radius = 32; radius <= 320; radius += 32)
        {
            for (int i = 0; i < 16; i++)
            {
                float angle = i / 16f * MathHelper.TwoPi;
                Vector2 candidate = desired + new Vector2(
                    MathF.Cos(angle) * radius,
                    MathF.Sin(angle) * radius);
                if (candidate.X > 50f &&
                    candidate.Y > 50f &&
                    candidate.X < WorldWidth - 50f &&
                    candidate.Y < WorldHeight - 50f &&
                    !IsBlocked(candidate))
                {
                    return candidate;
                }
            }
        }

        return new Vector2(260f, 800f);
    }

    public string GetObjectiveText()
    {
        if (Chapter == null)
        {
            return string.Empty;
        }

        int required = Math.Max(1, Chapter.RequiredAmount);
        int primary = Inventory.Count(kind => kind == Chapter.RequiredLoot);
        int secondary = Inventory.Count(kind => kind == Chapter.SecondaryLoot);
        int tertiary = Inventory.Count(kind => kind == Chapter.TertiaryLoot);
        return Chapter.ObjectiveKind switch
        {
            RaidObjectiveKind.CollectLoot =>
                RaidLootInfo.Name(Chapter.RequiredLoot) + " " + primary + "/" + required,
            RaidObjectiveKind.DefeatEnemies =>
                "击败敌对人员 " + EnemyDefeats + "/" + required,
            RaidObjectiveKind.ExtractValue =>
                "携带数据价值 " +
                (InventoryValue + (Progress?.DataFragmentsBanked ?? 0)) + "/" + required,
            RaidObjectiveKind.EvidenceChain =>
                "日志 " + primary + "/1 · 录音 " + secondary + "/1 · IP库 " + tertiary + "/1",
            RaidObjectiveKind.ScanWithLog =>
                "服务器日志 " + primary + "/1 · 使用扫描器 " +
                (ScanRevealTimer > 0f ? "已完成" : "未完成"),
            RaidObjectiveKind.SurviveEvent =>
                "在特殊事件中存活 " + EventsSurvived + "/" + required,
            RaidObjectiveKind.ProtectCore =>
                "守住核心 " + EventsSurvived + "/" + required +
                " · 日志 " + primary + "/1",
            _ => Chapter.Objective
        };
    }
}
