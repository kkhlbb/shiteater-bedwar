using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed partial class GameWorld
{
    public const int WorldWidth = 2400;
    public const int WorldHeight = 1600;
    public const float AttackRange = 58f;

    private static readonly Vector2[] BaseCenters =
    {
        new(240f, 240f),
        new(2160f, 240f),
        new(240f, 1360f),
        new(2160f, 1360f)
    };

    private readonly Random _random;
    private readonly PieceGrid _pieceGrid = new(WorldWidth, WorldHeight);
    private bool _pieceGridDirty;
    private float _netherMeteorTimer;
    private float _mapEventScheduleTimer;
    private float _mapEventDamageTimer;
    private int _nextAiNetworkId = -1;
    private int _nextBeaconId = 1;

    public GameWorld()
        : this(Random.Shared.Next())
    {
    }

    public GameWorld(int randomSeed)
    {
        _random = new Random(randomSeed);
    }

    public GameMode Mode = GameMode.Menu;
    public GameSessionType SessionType { get; private set; } = GameSessionType.SinglePlayer;
    public TeamColor SelectedPlayerTeam { get; private set; } = TeamColor.Red;
    public PlayerModelKind SelectedPlayerModel { get; private set; } = PlayerModelKind.Vanguard;
    public string PlayerName { get; private set; } = "玩家";
    public MapStyle SelectedMapStyle { get; private set; } = MapStyle.Meadow;
    public GameDifficulty Difficulty { get; private set; } = GameDifficulty.Easy;
    public UiMode Ui = UiMode.None;
    public Player Controlled = new();
    public Player? TrainingDummy;
    public Player? TrainingSpy;
    public Vector2 TrainingBedPosition;
    public float TrainingBedHealth;
    public bool TrainingBedDestroyed;
    public List<Player> Players = new();
    public List<MapPiece> Pieces = new();
    public List<Beacon> Beacons = new();
    public List<ResourceDrop> Drops = new();
    public List<FloatingText> Texts = new();
    public List<Particle> Particles = new();
    public List<KillFeedEntry> KillFeed = new();
    public List<Projectile> Projectiles = new();
    public List<Vector2> MidResourcePoints = new();
    public Dictionary<TeamColor, bool> Beds = new();
    public Dictionary<TeamColor, float> BedHealth = new();
    public Dictionary<TeamColor, Vector2> BaseSpawns = new();
    public Dictionary<TeamColor, Vector2> BaseShops = new();
    public Dictionary<TeamColor, Vector2> BaseTeleporters = new();
    public Dictionary<TeamColor, Vector2> BaseGenerators = new();
    public Dictionary<TeamColor, Vector2> BaseWarehouses = new();
    public Dictionary<TeamColor, Rectangle> BaseIslands = new();
    public Dictionary<TeamColor, int> TeamIronStorage = new();
    public Dictionary<TeamColor, int> TeamGoldStorage = new();
    public Dictionary<TeamColor, int> TeamDiamondStorage = new();
    public Dictionary<TeamColor, float> TeamWarehouseCooldowns = new();
    public float Time;

    public int PlacedBlockRevision { get; private set; }
    public MapEventKind ActiveMapEvent { get; private set; }
    public MapEventPhase MapEventPhase { get; private set; }
    public float MapEventTimer { get; private set; }
    public float MapEventDuration { get; private set; }
    public Vector2 MapEventDirection { get; private set; }
    public float ResourceTimer = 2f;

    public float GameOverTimer;
    public bool FinalBattleStarted;
    public string ResultMessage = string.Empty;
    public string Announcement = string.Empty;
    public float AnnouncementTimer;
    public HashSet<TeamColor> AnnouncedEliminated = new();
    public Beacon? ActiveBeacon;
    public int TeleportSelection;
    public int ShopPage;
    public bool PauseAiWhileUi;
    private float _textLimitTimer;
    private int _textCountInWindow;

    public void StartGame(
        GameSessionType sessionType = GameSessionType.SinglePlayer,
        TeamColor playerTeam = TeamColor.Red,
        string playerName = "玩家",
        MapStyle mapStyle = MapStyle.Meadow,
        bool includeAi = true,
        int networkPlayerId = -1,
        GameDifficulty difficulty = GameDifficulty.Easy,
        PlayerModelKind playerModel = PlayerModelKind.Vanguard)
    {
        PlayerModelKind safeModel = Enum.IsDefined(typeof(PlayerModelKind), playerModel)
            ? playerModel
            : PlayerModelKind.Vanguard;
        Mode = GameMode.Playing;
        SessionType = sessionType;
        SelectedPlayerTeam = playerTeam;
        SelectedPlayerModel = safeModel;
        PlayerName = string.IsNullOrWhiteSpace(playerName) ? "玩家" : playerName.Trim();
        SelectedMapStyle = mapStyle;
        Difficulty = difficulty;
        Ui = UiMode.None;
        Players.Clear();
        TrainingDummy = null;
        TrainingSpy = null;
        TrainingBedPosition = Vector2.Zero;
        TrainingBedHealth = 0f;
        TrainingBedDestroyed = false;
        Pieces.Clear();
        _pieceGrid.Clear();
        Beacons.Clear();
        Drops.Clear();
        Texts.Clear();
        Particles.Clear();
        KillFeed.Clear();
        Projectiles.Clear();
        MidResourcePoints.Clear();
        _textLimitTimer = 0f;
        _textCountInWindow = 0;
        Beds.Clear();
        BedHealth.Clear();
        BaseSpawns.Clear();
        BaseShops.Clear();
        BaseTeleporters.Clear();
        BaseGenerators.Clear();
        BaseWarehouses.Clear();
        BaseIslands.Clear();
        TeamIronStorage.Clear();
        TeamGoldStorage.Clear();
        TeamDiamondStorage.Clear();
        TeamWarehouseCooldowns.Clear();
        Time = 0f;
        _nextAiNetworkId = -1;
        _nextBeaconId = 1;
        PlacedBlockRevision = 0;
        ResourceTimer = 2f;
        GameOverTimer = 0f;
        FinalBattleStarted = false;
        _netherMeteorTimer = mapStyle == MapStyle.Nether
            ? NextNetherMeteorDelay(true)
            : float.PositiveInfinity;
        ResetMapEventState(mapStyle);
        ResultMessage = string.Empty;
        Announcement = string.Empty;
        AnnouncementTimer = 0f;
        AnnouncedEliminated.Clear();
        ActiveBeacon = null;
        ShopPage = 0;
        PauseAiWhileUi = true;

        foreach (TeamColor team in TeamPalette.All)
        {
            TeamIronStorage[team] = 0;
            TeamGoldStorage[team] = 0;
            TeamDiamondStorage[team] = 0;
            TeamWarehouseCooldowns[team] = 0f;
        }

        BuildMap(mapStyle, sessionType, playerTeam);
        NormalizeBaseSpawns();
        CreatePlayers(playerTeam, PlayerName, sessionType, includeAi, networkPlayerId, safeModel);
    }

    public Player AddNetworkPlayer(int networkId, string name, TeamColor team, PlayerModelKind playerModel)
    {
        Player player = AddNetworkPlayer(networkId, name, team);
        player.Model = Enum.IsDefined(typeof(PlayerModelKind), playerModel)
            ? playerModel
            : PlayerModelKind.Vanguard;
        return player;
    }

    private void RebuildPieceGrid()
    {
        _pieceGrid.Clear();
        foreach (MapPiece piece in Pieces)
        {
            _pieceGrid.Insert(piece);
        }

        _pieceGridDirty = false;
    }

    private IReadOnlyList<MapPiece> QueryPieces(Rectangle bounds)
    {
        if (_pieceGridDirty)
        {
            RebuildPieceGrid();
        }

        return _pieceGrid.Query(bounds);
    }

    public void ReturnToMenu()
    {
        Mode = GameMode.Menu;
        Ui = UiMode.None;
        ActiveBeacon = null;
        FinalBattleStarted = false;
        Announcement = string.Empty;
        AnnouncementTimer = 0f;
    }

    public void DebugKillControlled()
    {
        if (!Controlled.Alive)
        {
            return;
        }

        Controlled.Alive = false;
        Controlled.Health = 0f;
        Controlled.RespawnTimer = 0.8f;
        Controlled.DeathCount++;
        Controlled.Iron = 0;
        Controlled.Gold = 0;
        Controlled.Diamond = 0;
        ClearInventoryOnDeath(Controlled);
        AddText(Controlled.Position + new Vector2(0f, -42f), "控制台：玩家已死亡", Color.Red);
    }

    public void DebugDestroyAllBeds()
    {
        foreach (TeamColor team in TeamPalette.All)
        {
            Beds[team] = false;
            BedHealth[team] = 0f;
        }
        Announcement = "控制台：所有床已摧毁";
        AnnouncementTimer = 2.5f;
    }

    public void DebugEliminateTeam(TeamColor team)
    {
        Beds[team] = false;
        BedHealth[team] = 0f;
        foreach (Player player in Players.Where(p => p.Team == team))
        {
            player.Alive = false;
            player.Health = 0f;
            player.RespawnTimer = 999f;
        }
        Announcement = "控制台：" + TeamPalette.Name(team) + "已淘汰";
        AnnouncementTimer = 2.5f;
    }

    public void DebugSpawnBot(TeamColor team)
    {
        Player bot = new()
        {
            Name = "测试-" + TeamPalette.Name(team),
            Team = team,
            Position = Controlled.Position + new Vector2(_random.Next(-35, 36), _random.Next(-35, 36)),
            IsBot = true,
            Alive = true
        };
        bot.Model = PlayerModelInfo.ForBotRole(bot.Role);
        Players.Add(bot);
    }

    public void DebugStartFinalBattle()
    {
        if (SessionType == GameSessionType.Tutorial)
        {
            return;
        }

        Time = Math.Max(Time, Balance.FinalBattleTime);
        StartFinalBattle();
    }

    public void Update(GameTime gameTime, GameInput input)
    {
        if (Mode == GameMode.Menu || Mode == GameMode.GameOver)
        {
            return;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        dt = MathHelper.Clamp(dt, 0f, 0.05f);
        Time += dt;

        UpdateUiInput(input);

        if (Ui == UiMode.Pause)
        {
            return;
        }

        if (Ui == UiMode.None)
        {
            UpdatePlayerControl(Controlled, input, dt);
        }
        else
        {
            Controlled.HasBuildChain = false;
            RegenerateNearBase(Controlled, dt);
        }

        UpdateRemoteControls(dt);
        UpdateAi(dt);
        ResolvePlayerCollisions();
        for (int i = 0; i < Players.Count; i++)
        {
            Player player = Players[i];
            if (player.Alive)
            {
                MovePlayer(player, Vector2.Zero, 0f, dt);
            }
        }
        UpdateBeacons(dt);
        UpdateDrops(dt);
        UpdateRespawns(dt);
        UpdateCombatTimers(dt);
        UpdateFloatingTexts(dt);
        UpdateNetherBlocks(dt);
        UpdateNetherMeteors(dt);
        UpdateMapEvents(dt);
        UpdateParticles(dt);
        UpdateKillFeed(dt);
        UpdateProjectiles(dt);
        CheckGameOver();
    }

    public Color GetTeamColor(TeamColor team) => TeamPalette.Color(team);

    public bool IsBedAlive(TeamColor team) => Beds.TryGetValue(team, out bool alive) && alive;

    public bool CanPlayerRespawn(Player player)
    {
        return player.Alive || TryFindRespawnPoint(player, out _);
    }

    public bool IsTeamEliminated(TeamColor team)
    {
        if (IsBedAlive(team))
        {
            return false;
        }

        for (int i = 0; i < Players.Count; i++)
        {
            Player p = Players[i];
            if (p.Team == team && p.Alive)
            {
                return false;
            }
        }

        return true;
    }

    public List<Beacon> GetUsableTeleportBeacons(Player player)
    {
        var result = new List<Beacon>();
        foreach (Beacon beacon in Beacons)
        {
            if (!beacon.Active)
            {
                continue;
            }

            if (beacon.Team == player.Team && !beacon.Disrupted)
            {
                result.Add(beacon);
            }
            else if (beacon.Disrupted && beacon.DisruptedBy == player.Team)
            {
                result.Add(beacon);
            }
        }

        return result;
    }

    public bool IsInEnemyBase(Vector2 position, TeamColor baseTeam)
    {
        if (!BaseIslands.TryGetValue(baseTeam, out Rectangle bounds))
        {
            return false;
        }

        return bounds.Contains(new Point((int)position.X, (int)position.Y));
    }

    private void UpdatePlayerControl(Player player, GameInput input, float dt)
    {
        if (!player.Alive)
        {
            return;
        }

        Vector2 move = input.Move;
        if (move.LengthSquared() > 1f)
        {
            move.Normalize();
        }

        MovePlayer(player, move, GetMovementSpeed(player), dt);
        if (input.AimDirection.LengthSquared() > 0.01f)
        {
            player.Facing = Vector2.Normalize(input.AimDirection);
        }
        else if (move != Vector2.Zero)
        {
            player.Facing = move;
        }

        if (input.AttackPressed)
        {
            TryPlayerAttack(player);
        }

        if (input.PlaceBlockPressed)
        {
            TryPlaceBlock(player);
        }
        else if (input.PlaceBlockHeld)
        {
            TryPlaceBlock(player, true);
        }
        else
        {
            player.HasBuildChain = false;
        }

        if (input.DeployPressed)
        {
            DeployBeacon(player);
        }

        if (!player.IsRemote && input.InteractPressed)
        {
            TryInteract(player);
        }

        if (!player.IsRemote && input.OpenShopPressed)
        {
            TryOpenShop(player);
        }

        if (input.ToggleDisguisePressed)
        {
            ToggleDisguise(player);
        }

        RegenerateNearBase(player, dt);
    }

    private void UpdateRemoteControls(float dt)
    {
        for (int i = 0; i < Players.Count; i++)
        {
            Player player = Players[i];
            if (!player.IsRemote || !player.Alive)
            {
                continue;
            }
            GameInput current = player.PendingNetworkInput;
            GameInput previous = player.PreviousNetworkInput;
            var edgeInput = new GameInput
            {
                Move = current.Move,
                AimDirection = current.AimDirection,
                AttackPressed = current.AttackPressed && !previous.AttackPressed,
                PlaceBlockPressed = current.PlaceBlockHeld && !previous.PlaceBlockHeld,
                PlaceBlockHeld = current.PlaceBlockHeld,
                DeployPressed = current.DeployPressed && !previous.DeployPressed,
                InteractPressed = false,
                OpenShopPressed = false,
                ToggleDisguisePressed = current.ToggleDisguisePressed && !previous.ToggleDisguisePressed,
                CancelPressed = false,
                NextPagePressed = false,
                PreviousPagePressed = false,
                MenuKey = 0
            };

            UpdatePlayerControl(player, edgeInput, dt);
            player.PreviousNetworkInput = CloneInput(current);
        }
    }

    private void CheckGameOver()
    {
        if (SessionType == GameSessionType.Tutorial)
        {
            return;
        }

        if (Mode != GameMode.Playing && Mode != GameMode.Spectating)
        {
            return;
        }

        if (!FinalBattleStarted && Time >= Balance.FinalBattleTime)
        {
            StartFinalBattle();
        }

        foreach (TeamColor team in TeamPalette.All)
        {
            if (IsTeamEliminated(team) && AnnouncedEliminated.Add(team))
            {
                Announcement = TeamPalette.Name(team) + " 已被淘汰！";
                AnnouncementTimer = 4f;
            }
        }

        if (!Controlled.Alive && !TryFindRespawnPoint(Controlled, out _))
        {
            if (Mode == GameMode.Playing)
            {
                Mode = GameMode.Spectating;
                ResultMessage = "无法重生 - 回车重开 / S 观战";
            }
            return;
        }

        if (IsTeamEliminated(Controlled.Team))
        {
            if (Mode == GameMode.Playing)
            {
                Mode = GameMode.Spectating;
                ResultMessage = "你的队伍已被淘汰 - 回车重开 / S 观战";
            }
            return;
        }

        List<TeamColor> remaining = TeamPalette.All.Where(t => !IsTeamEliminated(t)).ToList();
        if (remaining.Count <= 1)
        {
            Mode = GameMode.GameOver;
            ResultMessage = remaining.Count == 1
                ? TeamPalette.Name(remaining[0]) + " 获胜！"
                : "平局";
        }
    }

    private void AddMapPiece(MapPiece piece)
    {
        Pieces.Add(piece);
        _pieceGrid.Insert(piece);
    }

    private void RemoveMapPiece(MapPiece piece)
    {
        if (Pieces.Remove(piece))
        {
            _pieceGrid.Remove(piece);
        }
    }
}
