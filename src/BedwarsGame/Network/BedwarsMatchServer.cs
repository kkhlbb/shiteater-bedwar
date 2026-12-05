using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

/// <summary>
/// 不依赖 MonoGame 渲染的权威局域网对局主机核心：
/// 负责协议版本校验、玩家名清洗、大厅座位与队伍人数上限校验、命令限流、
/// 64Hz 固定步长模拟、32Hz 瘦身状态快照与按需离散世界事件广播。
/// </summary>
public sealed class BedwarsMatchServer
{
    public const int MaxPlayersPerTeam = 4;
    public const int CommandCooldownMs = 100;
    public const float FixedStepSeconds = 1f / 64f;
    public const float SnapshotIntervalSeconds = 1f / 32f;

    private const int MaxPlayerNameLength = 16;
    private const int MaxSimulationStepsPerFrame = 4;

    private readonly GameWorld _world;
    private readonly LanNetworkSession? _lan;
    private readonly Dictionary<int, LobbyPlayerMessage> _lobbyPlayers = new();
    private readonly Dictionary<int, long> _lastCommandUtcTicks = new();
    private readonly Dictionary<(int X, int Y), PlacedBlockMessage> _trackedBlocks = new();
    private HashSet<Particle> _sentParticles = new(ReferenceEqualityComparer.Instance);
    private HashSet<FloatingText> _sentTexts = new(ReferenceEqualityComparer.Instance);

    private int _lastSyncedBlockRevision = -1;
    private float _simAccumulator;
    private float _snapshotAccumulator;
    private TimeSpan _totalSimTime = TimeSpan.Zero;

    public BedwarsMatchServer()
        : this(new GameWorld(), null)
    {
    }

    public BedwarsMatchServer(GameWorld world, LanNetworkSession? lan = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _lan = lan;
    }

    public GameWorld World => _world;
    public LanNetworkSession? Lan => _lan;
    public IReadOnlyDictionary<int, LobbyPlayerMessage> LobbyPlayers => _lobbyPlayers;
    public MapStyle SelectedMapStyle { get; set; } = MapStyle.Meadow;
    public GameDifficulty Difficulty { get; set; } = GameDifficulty.Easy;
    public bool MatchStarted { get; private set; }

    public static bool IsProtocolCompatible(int clientProtocolVersion) =>
        clientProtocolVersion == LanNetworkSession.CurrentProtocolVersion;

    public static string SanitizePlayerName(string? rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return "玩家";
        }

        StringBuilder cleaned = new(Math.Min(rawName.Length, MaxPlayerNameLength * 2));
        for (int i = 0; i < rawName.Length; i++)
        {
            char c = rawName[i];
            if (!char.IsControl(c))
            {
                cleaned.Append(c);
            }
        }

        string trimmed = cleaned.ToString().Trim();
        if (trimmed.Length == 0)
        {
            return "玩家";
        }

        if (trimmed.Length > MaxPlayerNameLength)
        {
            trimmed = trimmed[..MaxPlayerNameLength].Trim();
        }

        return trimmed.Length == 0 ? "玩家" : trimmed;
    }

    public bool TryConsumeCommandRateLimit(int clientId, long nowUtcTicks)
    {
        long minIntervalTicks = CommandCooldownMs * TimeSpan.TicksPerMillisecond;
        if (_lastCommandUtcTicks.TryGetValue(clientId, out long lastTicks) &&
            nowUtcTicks - lastTicks < minIntervalTicks)
        {
            return false;
        }

        _lastCommandUtcTicks[clientId] = nowUtcTicks;
        return true;
    }

    public void ConfigureHost(
        string? hostName,
        TeamColor hostTeam,
        MapStyle mapStyle,
        GameDifficulty difficulty,
        PlayerModelKind hostModel = PlayerModelKind.Vanguard)
    {
        string sanitizedName = SanitizePlayerName(hostName);
        TeamColor safeTeam = Enum.IsDefined(typeof(TeamColor), hostTeam)
            ? hostTeam
            : TeamColor.Red;
        PlayerModelKind safeModel = Enum.IsDefined(typeof(PlayerModelKind), hostModel)
            ? hostModel
            : PlayerModelKind.Vanguard;

        SelectedMapStyle = mapStyle;
        Difficulty = difficulty;
        MatchStarted = false;

        _lobbyPlayers.Clear();
        _lastCommandUtcTicks.Clear();
        ResetSyncState();

        _lobbyPlayers[0] = new LobbyPlayerMessage
        {
            PlayerId = 0,
            Name = sanitizedName,
            Team = safeTeam,
            Model = safeModel,
            IsHost = true
        };

        _world.StartGame(
            GameSessionType.Multiplayer,
            safeTeam,
            sanitizedName,
            SelectedMapStyle,
            includeAi: false,
            networkPlayerId: 0,
            difficulty: Difficulty,
            playerModel: safeModel);
        _world.Mode = GameMode.Lobby;

        BroadcastLobbyState();
    }

    public bool TrySetHostTeam(TeamColor team)
    {
        PlayerModelKind currentModel = _lobbyPlayers.TryGetValue(0, out LobbyPlayerMessage? hostPlayer)
            ? hostPlayer.Model
            : PlayerModelKind.Vanguard;
        return HandleLobbyChoice(0, new LobbyChoiceMessage
        {
            Team = team,
            Model = currentModel
        });
    }

    public bool SetHostModel(PlayerModelKind model)
    {
        TeamColor currentTeam = _lobbyPlayers.TryGetValue(0, out LobbyPlayerMessage? hostPlayer)
            ? hostPlayer.Team
            : TeamColor.Red;
        return HandleLobbyChoice(0, new LobbyChoiceMessage
        {
            Team = currentTeam,
            Model = model
        });
    }

    public void ProcessMessage(NetworkEnvelope message)
    {
        switch (message.Type)
        {
            case "hello":
                HandleHello(message.ClientId, message.Hello);
                break;
            case "lobby_choice":
                HandleLobbyChoice(message.ClientId, message.LobbyChoice);
                break;
            case "input":
                HandleInput(message.ClientId, message.Input);
                break;
            case "command":
                HandleCommand(message.ClientId, message.Command);
                break;
            case "disconnect":
                HandleDisconnect(message.ClientId);
                break;
        }
    }

    public bool HandleHello(int clientId, HelloMessage? msg)
    {
        int clientProtocolVersion = msg?.ProtocolVersion ?? 0;
        if (msg == null || !IsProtocolCompatible(clientProtocolVersion))
        {
            _lan?.RejectAndDisconnect(
                clientId,
                $"协议版本不匹配（主机 v{LanNetworkSession.CurrentProtocolVersion}，客户端 v{clientProtocolVersion}），请升级版本");
            return false;
        }

        string playerName = SanitizePlayerName(msg.Name);
        PlayerModelKind requestedModel = Enum.IsDefined(typeof(PlayerModelKind), msg.Model)
            ? msg.Model
            : PlayerModelKind.Vanguard;
        if (!TryChooseAvailableTeam(out TeamColor assignedTeam))
        {
            _lan?.RejectAndDisconnect(clientId, "房间队伍已满，无法加入");
            return false;
        }

        if (MatchStarted)
        {
            Player joinedPlayer = _world.AddNetworkPlayer(clientId, playerName, assignedTeam, requestedModel);
            _lobbyPlayers[clientId] = new LobbyPlayerMessage
            {
                PlayerId = clientId,
                Name = playerName,
                Team = assignedTeam,
                Model = requestedModel,
                IsHost = false
            };

            _lan?.SendTo(clientId, new NetworkEnvelope
            {
                Type = "welcome",
                Welcome = new WelcomeMessage
                {
                    PlayerId = clientId,
                    Team = assignedTeam,
                    MapStyle = SelectedMapStyle,
                    Difficulty = Difficulty,
                    IsLobby = false,
                    ProtocolVersion = LanNetworkSession.CurrentProtocolVersion
                }
            });

            _lan?.SendTo(clientId, new NetworkEnvelope
            {
                Type = "start_match",
                StartMatch = new StartMatchMessage
                {
                    MapStyle = SelectedMapStyle,
                    Team = assignedTeam,
                    Model = requestedModel,
                    Difficulty = Difficulty,
                    HasSpawn = true,
                    SpawnX = joinedPlayer.Position.X,
                    SpawnY = joinedPlayer.Position.Y
                }
            });

            SendFullBlockSyncTo(clientId);
            return true;
        }

        _lobbyPlayers[clientId] = new LobbyPlayerMessage
        {
            PlayerId = clientId,
            Name = playerName,
            Team = assignedTeam,
            Model = requestedModel,
            IsHost = false
        };

        _lan?.SendTo(clientId, new NetworkEnvelope
        {
            Type = "welcome",
            Welcome = new WelcomeMessage
            {
                PlayerId = clientId,
                Team = assignedTeam,
                MapStyle = SelectedMapStyle,
                Difficulty = Difficulty,
                IsLobby = true,
                ProtocolVersion = LanNetworkSession.CurrentProtocolVersion
            }
        });

        BroadcastLobbyState();
        return true;
    }

    public bool HandleLobbyChoice(int clientId, LobbyChoiceMessage? choice)
    {
        if (choice == null || MatchStarted)
        {
            return false;
        }

        if (!Enum.IsDefined(typeof(TeamColor), choice.Team) ||
            !Enum.IsDefined(typeof(PlayerModelKind), choice.Model))
        {
            return false;
        }

        if (!_lobbyPlayers.TryGetValue(clientId, out LobbyPlayerMessage? player))
        {
            return false;
        }

        bool teamChanged = player.Team != choice.Team;
        bool modelChanged = player.Model != choice.Model;
        if (!teamChanged && !modelChanged)
        {
            return true;
        }

        if (teamChanged)
        {
            int targetTeamCount = _lobbyPlayers.Values.Count(p => p.Team == choice.Team);
            if (targetTeamCount >= MaxPlayersPerTeam)
            {
                return false;
            }
            player.Team = choice.Team;
        }

        player.Model = choice.Model;
        if (clientId == 0 && _world.Controlled.NetworkId == 0)
        {
            _world.Controlled.Model = player.Model;
        }

        BroadcastLobbyState();
        return true;
    }

    public void HandleInput(int clientId, InputMessage? input)
    {
        if (input != null)
        {
            _world.SetNetworkInput(clientId, input.ToGameInput());
        }
    }

    public bool HandleCommand(int clientId, PlayerCommandMessage? command)
    {
        return HandleCommand(clientId, command, DateTime.UtcNow.Ticks);
    }

    public bool HandleCommand(int clientId, PlayerCommandMessage? command, long nowUtcTicks)
    {
        if (command == null || string.IsNullOrWhiteSpace(command.Command))
        {
            return false;
        }

        if (!TryConsumeCommandRateLimit(clientId, nowUtcTicks))
        {
            return false;
        }

        _world.ApplyNetworkCommand(
            clientId,
            command.Command,
            command.Value,
            command.TargetId);
        return true;
    }

    public void HandleDisconnect(int clientId)
    {
        _lobbyPlayers.Remove(clientId);
        _lastCommandUtcTicks.Remove(clientId);
        _world.RemoveNetworkPlayer(clientId);
        BroadcastLobbyState();
    }

    public bool StartMatch(string? hostName)
    {
        if (_lobbyPlayers.Count == 0)
        {
            return false;
        }

        string sanitizedHostName = SanitizePlayerName(hostName);
        TeamColor hostTeam = _lobbyPlayers.TryGetValue(0, out LobbyPlayerMessage? hostPlayer)
            ? hostPlayer.Team
            : TeamColor.Red;
        PlayerModelKind hostModel = hostPlayer != null && Enum.IsDefined(typeof(PlayerModelKind), hostPlayer.Model)
            ? hostPlayer.Model
            : PlayerModelKind.Vanguard;

        if (_lobbyPlayers.TryGetValue(0, out LobbyPlayerMessage? hostEntry))
        {
            hostEntry.Name = sanitizedHostName;
        }

        _world.StartGame(
            GameSessionType.Multiplayer,
            hostTeam,
            sanitizedHostName,
            SelectedMapStyle,
            includeAi: false,
            networkPlayerId: 0,
            difficulty: Difficulty,
            playerModel: hostModel);

        foreach (LobbyPlayerMessage player in _lobbyPlayers.Values.Where(player => player.PlayerId != 0))
        {
            _world.AddNetworkPlayer(player.PlayerId, player.Name, player.Team, player.Model);
        }

        _world.FillMissingPlayersWithAi();

        foreach (LobbyPlayerMessage player in _lobbyPlayers.Values.Where(player => player.PlayerId != 0))
        {
            Player? networkPlayer = _world.Players.FirstOrDefault(
                worldPlayer => worldPlayer.NetworkId == player.PlayerId);
            _lan?.SendTo(player.PlayerId, new NetworkEnvelope
            {
                Type = "start_match",
                StartMatch = new StartMatchMessage
                {
                    MapStyle = SelectedMapStyle,
                    Team = player.Team,
                    Model = player.Model,
                    Difficulty = Difficulty,
                    HasSpawn = networkPlayer != null,
                    SpawnX = networkPlayer?.Position.X ?? 0f,
                    SpawnY = networkPlayer?.Position.Y ?? 0f
                }
            });
        }

        MatchStarted = true;
        _world.Mode = GameMode.Playing;
        _world.Announcement = "局域网对局已开始";
        _world.AnnouncementTimer = 3f;

        ResetSyncState();
        BroadcastFullBlockSync();
        return true;
    }

    public int StepSimulation(float deltaSeconds, GameInput hostInput, bool inMatch)
    {
        if (!inMatch ||
            _world.Mode == GameMode.Menu ||
            _world.Mode == GameMode.GameOver ||
            !float.IsFinite(deltaSeconds) ||
            deltaSeconds <= 0f)
        {
            if (!inMatch)
            {
                _simAccumulator = 0f;
            }
            return 0;
        }

        float clampedDelta = Math.Clamp(deltaSeconds, 0f, FixedStepSeconds * MaxSimulationStepsPerFrame);
        _simAccumulator += clampedDelta;

        int steps = 0;
        TimeSpan fixedSpan = TimeSpan.FromSeconds(FixedStepSeconds);
        while (_simAccumulator >= FixedStepSeconds && steps < MaxSimulationStepsPerFrame)
        {
            _simAccumulator -= FixedStepSeconds;
            _totalSimTime += fixedSpan;

            GameInput stepInput = steps == 0 ? hostInput : CreateHeldOnlyInput(hostInput);
            _world.Update(new GameTime(_totalSimTime, fixedSpan), stepInput);
            steps++;
        }

        if (_simAccumulator >= FixedStepSeconds * MaxSimulationStepsPerFrame)
        {
            _simAccumulator = 0f;
        }

        return steps;
    }

    public void UpdateNetworkBroadcast(float deltaSeconds)
    {
        if (_lan == null || !_lan.IsConnected || _world.Mode != GameMode.Playing)
        {
            return;
        }

        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0f)
        {
            return;
        }

        _snapshotAccumulator += deltaSeconds;
        if (_snapshotAccumulator < SnapshotIntervalSeconds)
        {
            return;
        }

        _snapshotAccumulator = 0f;

        WorldEventsMessage? events = CollectDiscreteWorldEvents();
        if (events != null)
        {
            _lan.Broadcast(new NetworkEnvelope
            {
                Type = "world_events",
                WorldEvents = events
            });
        }

        _lan.Broadcast(new NetworkEnvelope
        {
            Type = "snapshot",
            Snapshot = BuildSlimSnapshot()
        });
    }

    public void BroadcastLobbyState()
    {
        if (_lan == null)
        {
            return;
        }

        _lan.Broadcast(new NetworkEnvelope
        {
            Type = "lobby_state",
            LobbyState = new LobbyStateMessage
            {
                MapStyle = SelectedMapStyle,
                Players = _lobbyPlayers.Values
                    .OrderBy(player => player.PlayerId)
                    .ToArray(),
                MatchStarted = MatchStarted
            }
        });
    }

    public SnapshotMessage BuildSlimSnapshot()
    {
        return new SnapshotMessage
        {
            Time = _world.Time,
            FinalBattleStarted = _world.FinalBattleStarted,
            MapEventKind = _world.ActiveMapEvent,
            MapEventPhase = _world.MapEventPhase,
            MapEventTimer = _world.MapEventTimer,
            MapEventDuration = _world.MapEventDuration,
            MapEventDirectionX = _world.MapEventDirection.X,
            MapEventDirectionY = _world.MapEventDirection.Y,
            Announcement = _world.AnnouncementTimer > 0f ? _world.Announcement : string.Empty,
            BlockRevision = _world.PlacedBlockRevision,
            BlocksIncluded = false,
            Players = _world.Players.Select(player => new PlayerStateMessage
            {
                NetworkId = player.NetworkId,
                Name = player.Name,
                Team = player.Team,
                Model = player.Model,
                X = player.Position.X,
                Y = player.Position.Y,
                FacingX = player.Facing.X,
                FacingY = player.Facing.Y,
                Health = player.Health,
                MaxHealth = player.MaxHealth,
                HitFlashTimer = player.HitFlashTimer,
                SwingTime = player.SwingTime,
                Alive = player.Alive,
                IsFalling = player.IsFalling,
                FallTimer = player.FallTimer,
                CanRespawn = _world.CanPlayerRespawn(player),
                IsBot = player.IsBot,
                RespawnTimer = player.RespawnTimer,
                Blocks = player.Blocks,
                GoldenApples = player.GoldenApples,
                HasScissors = player.HasScissors,
                HasBow = player.HasBow,
                Arrows = player.Arrows,
                Tnt = player.Tnt,
                Fireballs = player.Fireballs,
                Iron = player.Iron,
                Gold = player.Gold,
                Diamond = player.Diamond,
                BeaconKits = player.BeaconKits,
                SpyDetectorUses = player.SpyDetectorUses,
                DisguiseTeam = player.DisguiseTeam,
                CannotHide = player.CannotHide,
                SpyExposed = player.SpyExposed,
                SwordLevel = player.SwordLevel,
                ArmorLevel = player.ArmorLevel,
                SpeedBoostTimer = player.SpeedBoostTimer,
                TeleportCooldown = player.TeleportCooldown,
                KillCount = player.KillCount,
                DeathCount = player.DeathCount
            }).ToArray(),
            Blocks = Array.Empty<PlacedBlockMessage>(),
            Projectiles = _world.Projectiles.Select(projectile => new ProjectileStateMessage
            {
                X = projectile.Position.X,
                Y = projectile.Position.Y,
                VelocityX = projectile.Velocity.X,
                VelocityY = projectile.Velocity.Y,
                Team = projectile.Team,
                OwnerNetworkId = projectile.Owner?.NetworkId ?? -1,
                Kind = projectile.Kind,
                Life = projectile.Life,
                Fuse = projectile.Fuse
            }).ToArray(),
            ResourceDrops = _world.Drops.Select(drop => new ResourceDropStateMessage
            {
                X = drop.Position.X,
                Y = drop.Position.Y,
                Kind = drop.Kind,
                Amount = drop.Amount,
                Life = drop.Life
            }).ToArray(),
            Particles = Array.Empty<ParticleStateMessage>(),
            FloatingTexts = Array.Empty<FloatingTextStateMessage>(),
            KillFeed = _world.KillFeed.Select(entry => new KillFeedStateMessage
            {
                KillerName = entry.KillerName,
                TargetName = entry.TargetName,
                KillerColor = entry.KillerColor.PackedValue,
                TargetColor = entry.TargetColor.PackedValue,
                Age = entry.Age,
                Duration = entry.Duration
            }).ToArray(),
            Beds = TeamPalette.All.Select(team => new BedStateMessage
            {
                Team = team,
                Alive = _world.IsBedAlive(team),
                Health = _world.BedHealth.TryGetValue(team, out float health) ? health : 0f
            }).ToArray(),
            Beacons = _world.Beacons.Select(beacon => new BeaconStateMessage
            {
                Id = beacon.Id,
                X = beacon.Position.X,
                Y = beacon.Position.Y,
                Team = beacon.Team,
                Active = beacon.Active,
                DeployTimer = beacon.DeployTimer,
                Disrupted = beacon.Disrupted,
                DisruptedBy = beacon.DisruptedBy.HasValue ? (int)beacon.DisruptedBy.Value : -1,
                DisruptTimer = beacon.DisruptTimer
            }).ToArray(),
            TeamStorage = TeamPalette.All.Select(team => new TeamStorageMessage
            {
                Team = team,
                Iron = _world.TeamIronStorage.TryGetValue(team, out int iron) ? iron : 0,
                Gold = _world.TeamGoldStorage.TryGetValue(team, out int gold) ? gold : 0,
                Diamond = _world.TeamDiamondStorage.TryGetValue(team, out int diamond) ? diamond : 0
            }).ToArray()
        };
    }

    public WorldEventsMessage? CollectDiscreteWorldEvents()
    {
        List<PlacedBlockMessage>? addedBlocks = null;
        List<BlockPosMessage>? removedBlocks = null;

        if (_world.PlacedBlockRevision != _lastSyncedBlockRevision)
        {
            Dictionary<(int X, int Y), PlacedBlockMessage> currentBlocks = BuildPlacedBlockMap();

            foreach (KeyValuePair<(int X, int Y), PlacedBlockMessage> kv in currentBlocks)
            {
                if (!_trackedBlocks.TryGetValue(kv.Key, out PlacedBlockMessage? previous) ||
                    previous.Width != kv.Value.Width ||
                    previous.Height != kv.Value.Height ||
                    previous.Team != kv.Value.Team ||
                    previous.PackedColor != kv.Value.PackedColor)
                {
                    addedBlocks ??= new List<PlacedBlockMessage>();
                    addedBlocks.Add(kv.Value);
                }
            }

            foreach (KeyValuePair<(int X, int Y), PlacedBlockMessage> kv in _trackedBlocks)
            {
                if (!currentBlocks.ContainsKey(kv.Key))
                {
                    removedBlocks ??= new List<BlockPosMessage>();
                    removedBlocks.Add(new BlockPosMessage { X = kv.Key.X, Y = kv.Key.Y });
                }
            }

            _trackedBlocks.Clear();
            foreach (KeyValuePair<(int X, int Y), PlacedBlockMessage> kv in currentBlocks)
            {
                _trackedBlocks[kv.Key] = kv.Value;
            }
            _lastSyncedBlockRevision = _world.PlacedBlockRevision;
        }

        List<ParticleStateMessage>? newParticles = null;
        HashSet<Particle> currentParticles = new(_world.Particles.Count, ReferenceEqualityComparer.Instance);
        for (int i = 0; i < _world.Particles.Count; i++)
        {
            Particle particle = _world.Particles[i];
            currentParticles.Add(particle);
            if (!_sentParticles.Contains(particle))
            {
                newParticles ??= new List<ParticleStateMessage>();
                newParticles.Add(new ParticleStateMessage
                {
                    X = particle.Position.X,
                    Y = particle.Position.Y,
                    VelocityX = particle.Velocity.X,
                    VelocityY = particle.Velocity.Y,
                    PackedColor = particle.Color.PackedValue,
                    Age = particle.Age,
                    Duration = particle.Duration,
                    Size = particle.Size
                });
            }
        }
        _sentParticles = currentParticles;

        List<FloatingTextStateMessage>? newTexts = null;
        HashSet<FloatingText> currentTexts = new(_world.Texts.Count, ReferenceEqualityComparer.Instance);
        for (int i = 0; i < _world.Texts.Count; i++)
        {
            FloatingText text = _world.Texts[i];
            currentTexts.Add(text);
            if (!_sentTexts.Contains(text))
            {
                newTexts ??= new List<FloatingTextStateMessage>();
                newTexts.Add(new FloatingTextStateMessage
                {
                    X = text.Position.X,
                    Y = text.Position.Y,
                    Text = text.Text,
                    PackedColor = text.Color.PackedValue,
                    Age = text.Age,
                    Duration = text.Duration
                });
            }
        }
        _sentTexts = currentTexts;

        if ((addedBlocks == null || addedBlocks.Count == 0) &&
            (removedBlocks == null || removedBlocks.Count == 0) &&
            (newParticles == null || newParticles.Count == 0) &&
            (newTexts == null || newTexts.Count == 0))
        {
            return null;
        }

        return new WorldEventsMessage
        {
            BlockRevision = _world.PlacedBlockRevision,
            FullBlockSync = false,
            AddedBlocks = addedBlocks?.ToArray() ?? Array.Empty<PlacedBlockMessage>(),
            RemovedBlocks = removedBlocks?.ToArray() ?? Array.Empty<BlockPosMessage>(),
            Particles = newParticles?.ToArray() ?? Array.Empty<ParticleStateMessage>(),
            FloatingTexts = newTexts?.ToArray() ?? Array.Empty<FloatingTextStateMessage>()
        };
    }

    public void SendFullBlockSyncTo(int clientId)
    {
        if (_lan == null)
        {
            return;
        }

        Dictionary<(int X, int Y), PlacedBlockMessage> currentBlocks = BuildPlacedBlockMap();
        _lan.SendTo(clientId, new NetworkEnvelope
        {
            Type = "world_events",
            WorldEvents = new WorldEventsMessage
            {
                BlockRevision = _world.PlacedBlockRevision,
                FullBlockSync = true,
                AddedBlocks = currentBlocks.Values.ToArray(),
                RemovedBlocks = Array.Empty<BlockPosMessage>(),
                Particles = Array.Empty<ParticleStateMessage>(),
                FloatingTexts = Array.Empty<FloatingTextStateMessage>()
            }
        });
    }

    public void BroadcastFullBlockSync()
    {
        Dictionary<(int X, int Y), PlacedBlockMessage> currentBlocks = BuildPlacedBlockMap();
        _trackedBlocks.Clear();
        foreach (KeyValuePair<(int X, int Y), PlacedBlockMessage> kv in currentBlocks)
        {
            _trackedBlocks[kv.Key] = kv.Value;
        }
        _lastSyncedBlockRevision = _world.PlacedBlockRevision;

        _lan?.Broadcast(new NetworkEnvelope
        {
            Type = "world_events",
            WorldEvents = new WorldEventsMessage
            {
                BlockRevision = _world.PlacedBlockRevision,
                FullBlockSync = true,
                AddedBlocks = currentBlocks.Values.ToArray(),
                RemovedBlocks = Array.Empty<BlockPosMessage>(),
                Particles = Array.Empty<ParticleStateMessage>(),
                FloatingTexts = Array.Empty<FloatingTextStateMessage>()
            }
        });
    }

    private void ResetSyncState()
    {
        _trackedBlocks.Clear();
        _sentParticles = new HashSet<Particle>(ReferenceEqualityComparer.Instance);
        _sentTexts = new HashSet<FloatingText>(ReferenceEqualityComparer.Instance);
        _lastSyncedBlockRevision = -1;
        _simAccumulator = 0f;
        _snapshotAccumulator = 0f;
        _totalSimTime = TimeSpan.Zero;
    }

    private bool TryChooseAvailableTeam(out TeamColor selectedTeam)
    {
        foreach (TeamColor team in TeamPalette.All
                     .OrderBy(GetTeamPlayerCount)
                     .ThenBy(t => (int)t))
        {
            if (GetTeamPlayerCount(team) < MaxPlayersPerTeam)
            {
                selectedTeam = team;
                return true;
            }
        }

        selectedTeam = TeamColor.Red;
        return false;
    }

    private int GetTeamPlayerCount(TeamColor team)
    {
        if (MatchStarted)
        {
            return _world.Players.Count(player => !player.IsBot && player.Team == team);
        }

        return _lobbyPlayers.Values.Count(player => player.Team == team);
    }

    private Dictionary<(int X, int Y), PlacedBlockMessage> BuildPlacedBlockMap()
    {
        Dictionary<(int X, int Y), PlacedBlockMessage> map = new();
        for (int i = 0; i < _world.Pieces.Count; i++)
        {
            MapPiece piece = _world.Pieces[i];
            if (!piece.IsPlaced)
            {
                continue;
            }

            map[(piece.Bounds.X, piece.Bounds.Y)] = new PlacedBlockMessage
            {
                X = piece.Bounds.X,
                Y = piece.Bounds.Y,
                Width = piece.Bounds.Width,
                Height = piece.Bounds.Height,
                Team = piece.Team ?? TeamColor.Red,
                PackedColor = piece.Color.PackedValue,
                BurnTimer = piece.BurnTimer
            };
        }

        return map;
    }

    private static GameInput CreateHeldOnlyInput(GameInput source)
    {
        return new GameInput
        {
            Move = source.Move,
            AimDirection = source.AimDirection,
            PlaceBlockHeld = source.PlaceBlockHeld,
            InteractHeld = source.InteractHeld,
            SelectedItem = source.SelectedItem
        };
    }
}
