using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed partial class GameWorld
{
    private void BuildMap(MapStyle mapStyle, GameSessionType sessionType, TeamColor playerTeam)
    {
        for (int i = 0; i < TeamPalette.All.Length; i++)
        {
            TeamColor team = TeamPalette.All[i];
            CreateBase(team, BaseCenters[i], mapStyle);
        }

        CreateMid(mapStyle);
        if (sessionType == GameSessionType.Tutorial)
        {
            CreateTutorialArea(playerTeam);
        }
    }

    private void CreateTutorialArea(TeamColor playerTeam)
    {
        Rectangle platform = GetTutorialPlatformBounds(playerTeam);
        AddGround(platform, new Color(74, 156, 212));
        AddGround(new Rectangle(platform.X, platform.Y, platform.Width, 7), new Color(45, 103, 155));
        AddGround(new Rectangle(platform.X, platform.Bottom - 7, platform.Width, 7), new Color(45, 103, 155));
        AddGround(new Rectangle(platform.X, platform.Y, 7, platform.Height), new Color(45, 103, 155));
        AddGround(new Rectangle(platform.Right - 7, platform.Y, 7, platform.Height), new Color(45, 103, 155));
        AddPiece(new Rectangle(platform.Center.X - 24, platform.Center.Y - 24, 48, 48), new Color(100, 110, 125), PieceKind.Ground, null, "训练平台");
        Rectangle trainingBed = new(platform.Center.X - 31, platform.Y + 10, 62, 36);
        TrainingBedPosition = trainingBed.Center.ToVector2();
        TrainingBedHealth = 60f;
        AddPiece(trainingBed, TeamPalette.Color(TeamColor.Blue), PieceKind.Bed, TeamColor.Blue, "训练敌床");
    }

    private static Rectangle GetTutorialPlatformBounds(TeamColor playerTeam)
    {
        Vector2 baseCenter = BaseCenters[(int)playerTeam];
        return new Rectangle((int)baseCenter.X + 430, (int)baseCenter.Y - 50, 150, 100);
    }

    private void CreateBase(TeamColor team, Vector2 center, MapStyle mapStyle)
    {
        var island = new Rectangle((int)center.X - 180, (int)center.Y - 130, 360, 260);
        BaseIslands[team] = island;
        BaseSpawns[team] = center + new Vector2(0f, 16f);
        BaseShops[team] = center + new Vector2(-76f, 68f);
        BaseTeleporters[team] = center + new Vector2(76f, 68f);
        BaseGenerators[team] = center + new Vector2(0f, 108f);
        BaseWarehouses[team] = center + new Vector2(118f, -20f);

        CreateBaseGround(team, center, island, mapStyle);

        var bed = new Rectangle((int)center.X - 48, (int)center.Y - 88, 96, 46);
        AddPiece(bed, TeamPalette.Color(team), PieceKind.Bed, team, "床");

        var shop = new Rectangle((int)BaseShops[team].X - 24, (int)BaseShops[team].Y - 24, 48, 48);
        AddPiece(shop, new Color(85, 205, 255), PieceKind.Shop, team, "商店");

        var teleporter = new Rectangle((int)BaseTeleporters[team].X - 24, (int)BaseTeleporters[team].Y - 24, 48, 48);
        AddPiece(teleporter, new Color(180, 110, 255), PieceKind.Teleporter, team, "传送器");

        var generator = new Rectangle((int)BaseGenerators[team].X - 48, (int)BaseGenerators[team].Y - 24, 96, 48);
        AddPiece(generator, new Color(245, 190, 60), PieceKind.Generator, team, "资源");

        var warehouse = new Rectangle((int)BaseWarehouses[team].X - 24, (int)BaseWarehouses[team].Y - 24, 48, 48);
        AddPiece(warehouse, new Color(210, 170, 90), PieceKind.Warehouse, team, "仓库");

        var initialBeacon = new Beacon(_nextBeaconId++)
        {
            Position = center + new Vector2(0f, -20f),
            Team = team,
            Active = true
        };
        Beacons.Add(initialBeacon);
    }

    private void CreateBaseGround(TeamColor team, Vector2 center, Rectangle island, MapStyle mapStyle)
    {
        Color islandColor = MapTheme.Island(mapStyle);
        Color borderColor = MapTheme.IslandBorder(mapStyle);
        Color accent = MapTheme.MidAccent(mapStyle);
        Rectangle core = mapStyle switch
        {
            MapStyle.Desert => new Rectangle(island.X + 24, island.Y + 20, island.Width - 48, island.Height - 40),
            MapStyle.Frozen => new Rectangle(island.X + 28, island.Y + 18, island.Width - 56, island.Height - 36),
            MapStyle.Nether => new Rectangle(island.X + 42, island.Y + 34, island.Width - 84, island.Height - 68),
            _ => island
        };

        switch (mapStyle)
        {
            case MapStyle.Desert:
                AddGround(new Rectangle(island.X + 24, island.Y + 20, island.Width - 48, island.Height - 40), islandColor);
                AddGround(new Rectangle(island.X, island.Y + 58, 72, 144), new Color(179, 142, 76));
                AddGround(new Rectangle(island.Right - 72, island.Y + 58, 72, 144), new Color(179, 142, 76));
                AddGround(new Rectangle(island.X + 86, island.Y, 188, 42), new Color(179, 142, 76));
                AddGround(new Rectangle(island.X + 104, island.Bottom - 42, 152, 42), new Color(179, 142, 76));
                AddGround(new Rectangle(island.X + 32, island.Y + 28, 32, 32), accent);
                AddGround(new Rectangle(island.Right - 64, island.Y + 28, 32, 32), accent);
                AddGround(new Rectangle(island.X + 32, island.Bottom - 60, 32, 32), accent);
                AddGround(new Rectangle(island.Right - 64, island.Bottom - 60, 32, 32), accent);
                break;
            case MapStyle.Frozen:
                AddGround(new Rectangle(island.X + 28, island.Y + 18, island.Width - 56, island.Height - 36), islandColor);
                AddGround(new Rectangle(island.X - 46, island.Y + 78, 86, 104), new Color(174, 209, 226));
                AddGround(new Rectangle(island.Right - 40, island.Y + 78, 86, 104), new Color(174, 209, 226));
                AddGround(new Rectangle(island.X + 92, island.Y - 52, 176, 82), new Color(181, 218, 235));
                AddGround(new Rectangle(island.X + 112, island.Bottom - 30, 136, 64), new Color(165, 205, 226));
                AddGround(new Rectangle(island.X + 60, island.Y + 42, island.Width - 120, 12), new Color(226, 244, 250));
                break;
            case MapStyle.Nether:
                AddGround(new Rectangle(island.X + 42, island.Y + 34, island.Width - 84, island.Height - 68), islandColor);
                AddGround(new Rectangle(island.X + 70, island.Y, 220, 52), new Color(75, 39, 42));
                AddGround(new Rectangle(island.X + 70, island.Bottom - 52, 220, 52), new Color(75, 39, 42));
                AddGround(new Rectangle(island.X, island.Y + 68, 68, 124), accent);
                AddGround(new Rectangle(island.Right - 68, island.Y + 68, 68, 124), accent);
                AddGround(new Rectangle(island.X + 24, island.Y + 20, 44, 44), new Color(105, 43, 34));
                AddGround(new Rectangle(island.Right - 68, island.Y + 20, 44, 44), new Color(105, 43, 34));
                AddGround(new Rectangle(island.X + 24, island.Bottom - 64, 44, 44), new Color(105, 43, 34));
                AddGround(new Rectangle(island.Right - 68, island.Bottom - 64, 44, 44), new Color(105, 43, 34));
                break;
            default:
                AddGround(island, islandColor);
                AddGround(new Rectangle(island.X, island.Y, island.Width, 8), borderColor);
                AddGround(new Rectangle(island.X, island.Bottom - 8, island.Width, 8), borderColor);
                AddGround(new Rectangle(island.X, island.Y, 8, island.Height), borderColor);
                AddGround(new Rectangle(island.Right - 8, island.Y, 8, island.Height), borderColor);
                break;
        }

        AddGround(
            new Rectangle((int)center.X - 65, (int)center.Y - 45, 130, 110),
            islandColor);

        if (mapStyle != MapStyle.Meadow)
        {
            AddGround(new Rectangle(core.X, core.Y, core.Width, 7), borderColor);
            AddGround(new Rectangle(core.X, core.Bottom - 7, core.Width, 7), borderColor);
            AddGround(new Rectangle(core.X, core.Y, 7, core.Height), borderColor);
            AddGround(new Rectangle(core.Right - 7, core.Y, 7, core.Height), borderColor);
        }
    }

    private void CreateBridges()
    {
        AddGround(new Rectangle(280, 206, 880, 100), new Color(35, 42, 55));
        AddGround(new Rectangle(1120, 206, 100, 590), new Color(35, 42, 55));

        AddGround(new Rectangle(1240, 206, 880, 100), new Color(35, 42, 55));
        AddGround(new Rectangle(1240, 206, 100, 590), new Color(35, 42, 55));

        AddGround(new Rectangle(280, 1304, 880, 100), new Color(35, 42, 55));
        AddGround(new Rectangle(1120, 806, 100, 590), new Color(35, 42, 55));

        AddGround(new Rectangle(1240, 1304, 880, 100), new Color(35, 42, 55));
        AddGround(new Rectangle(1240, 806, 100, 590), new Color(35, 42, 55));
    }

    private void CreateMid(MapStyle mapStyle)
    {
        var mid = new Rectangle(940, 620, 520, 360);
        Color midColor = MapTheme.Mid(mapStyle);
        Color accent = MapTheme.MidAccent(mapStyle);
        AddGround(mid, midColor);

        switch (mapStyle)
        {
            case MapStyle.Desert:
                AddGround(new Rectangle(1128, 728, 144, 144), accent);
                AddGround(new Rectangle(1152, 752, 96, 96), new Color(226, 195, 124));
                AddGround(new Rectangle(1176, 776, 48, 48), new Color(145, 98, 48));
                AddGround(new Rectangle(1010, 665, 82, 42), new Color(164, 120, 62));
                AddGround(new Rectangle(1308, 665, 82, 42), new Color(164, 120, 62));
                AddGround(new Rectangle(1010, 893, 82, 42), new Color(164, 120, 62));
                AddGround(new Rectangle(1308, 893, 82, 42), new Color(164, 120, 62));
                break;
            case MapStyle.Frozen:
                AddGround(new Rectangle(1130, 730, 140, 140), new Color(137, 191, 219));
                AddGround(new Rectangle(1162, 762, 76, 76), new Color(221, 241, 248));
                AddGround(new Rectangle(1010, 672, 104, 34), accent);
                AddGround(new Rectangle(1286, 672, 104, 34), accent);
                AddGround(new Rectangle(1010, 894, 104, 34), accent);
                AddGround(new Rectangle(1286, 894, 104, 34), accent);
                break;
            case MapStyle.Nether:
                AddGround(new Rectangle(1128, 728, 144, 144), accent);
                AddGround(new Rectangle(1160, 760, 80, 80), new Color(218, 76, 32));
                AddGround(new Rectangle(1180, 780, 40, 40), new Color(255, 145, 48));
                AddGround(new Rectangle(1012, 650, 42, 116), new Color(62, 34, 38));
                AddGround(new Rectangle(1346, 650, 42, 116), new Color(62, 34, 38));
                AddGround(new Rectangle(1012, 834, 42, 116), new Color(62, 34, 38));
                AddGround(new Rectangle(1346, 834, 42, 116), new Color(62, 34, 38));
                break;
            default:
                AddGround(new Rectangle(1140, 740, 120, 120), accent);
                AddGround(new Rectangle(1166, 766, 68, 68), new Color(112, 101, 166));
                AddGround(new Rectangle(1184, 784, 32, 32), new Color(145, 123, 202));
                break;
        }

        Vector2[] resourcePoints = mapStyle switch
        {
            MapStyle.Desert => new[]
            {
                new Vector2(1050f, 690f),
                new Vector2(1350f, 690f),
                new Vector2(1050f, 910f),
                new Vector2(1350f, 910f)
            },
            MapStyle.Frozen => new[]
            {
                new Vector2(1050f, 800f),
                new Vector2(1350f, 800f),
                new Vector2(1200f, 660f),
                new Vector2(1200f, 940f)
            },
            MapStyle.Nether => new[]
            {
                new Vector2(1090f, 720f),
                new Vector2(1310f, 720f),
                new Vector2(1090f, 880f),
                new Vector2(1310f, 880f)
            },
            _ => new[]
            {
                new Vector2(1040f, 650f),
                new Vector2(1324f, 650f),
                new Vector2(1040f, 914f),
                new Vector2(1324f, 914f)
            }
        };

        foreach (Vector2 point in resourcePoints)
        {
            MidResourcePoints.Add(point);
            AddPiece(
                new Rectangle((int)point.X - 18, (int)point.Y - 18, 36, 36),
                new Color(120, 190, 255),
                PieceKind.Generator,
                null,
                "钻石资源");
        }

        AddPiece(new Rectangle(1180, 610, 40, 110), accent, PieceKind.Ground, null, "墙");
        AddPiece(new Rectangle(1180, 880, 40, 100), accent, PieceKind.Ground, null, "墙");
        AddPiece(new Rectangle(1000, 760, 120, 40), accent, PieceKind.Ground, null, "墙");
        AddPiece(new Rectangle(1280, 760, 120, 40), accent, PieceKind.Ground, null, "墙");
    }

    private void CreatePlayers(
        TeamColor playerTeam,
        string playerName,
        GameSessionType sessionType,
        bool includeAi,
        int networkPlayerId,
        PlayerModelKind playerModel = PlayerModelKind.Vanguard)
    {
        bool tutorial = sessionType == GameSessionType.Tutorial;
        Controlled = new Player
        {
            Name = playerName,
            NetworkId = networkPlayerId,
            Team = playerTeam,
            Model = playerModel,
            Position = FindNearestSafePosition(BaseSpawns[playerTeam]),
            IsControlled = true,
            Alive = true,
            SpawnGraceTimer = 1.5f,
            Blocks = 0,
            BeaconKits = tutorial ? 0 : Difficulty == GameDifficulty.Hard ? 1 : 3,
            SpyDetectorUses = 0,
            MaxHealth = 100f,
            Health = 100f
        };
        Players.Add(Controlled);

        if (tutorial)
        {
            Beds[playerTeam] = true;
            BedHealth[playerTeam] = 180f;
            foreach (TeamColor team in TeamPalette.All)
            {
                if (team != playerTeam)
                {
                    Beds[team] = true;
                    BedHealth[team] = 180f;
                }
            }

            TeamColor dummyTeam = playerTeam == TeamColor.Blue ? TeamColor.Green : TeamColor.Blue;
            Rectangle tutorialPlatform = GetTutorialPlatformBounds(playerTeam);
            Vector2 dummyPosition = tutorialPlatform.Center.ToVector2() + new Vector2(-62f, 22f);
            TrainingDummy = new Player
            {
                Name = "训练假人",
                Team = dummyTeam,
                Position = dummyPosition,
                Alive = true,
                NoRespawn = true,
                MaxHealth = 72f,
                Health = 72f
            };
            Players.Add(TrainingDummy);

            TrainingSpy = new Player
            {
                Name = "训练间谍",
                Team = dummyTeam,
                Model = PlayerModelInfo.ForBotRole(BotRole.Spy),
                Position = dummyPosition + new Vector2(124f, 0f),
                Alive = true,
                NoRespawn = true,
                MaxHealth = 100f,
                Health = 100f
            };
            TrainingSpy.SetDisguise(playerTeam);
            Players.Add(TrainingSpy);
            return;
        }

        if (!includeAi)
        {
            foreach (TeamColor team in TeamPalette.All)
            {
                Beds[team] = true;
                BedHealth[team] = 180f;
            }
            return;
        }

        string[] suffixes = { "1", "2", "3", "4" };
        foreach (TeamColor team in TeamPalette.All)
        {
            int count = team == playerTeam ? 3 : 4;
            for (int i = 0; i < count; i++)
            {
                var bot = new Player
                {
                    Name = TeamPalette.Name(team) + "-" + suffixes[i],
                    NetworkId = NextAiNetworkId(),
                    Team = team,
                    Position = FindNearestSafePosition(
                        BaseSpawns[team] + new Vector2(_random.Next(-45, 46), _random.Next(-25, 36))),
                    IsBot = true,
                    IsGuard = i == 0,
                    IsBeaconPlanter = i == 1,
                    IsSpy = i == 2,
                    IsResourceCollector = i == (team == playerTeam ? 2 : 3),
                    Alive = true,
                    SpawnGraceTimer = 1.5f,
                    Blocks = 0,
                    BeaconKits = i == 1 ? 2 : 1,
                    MaxHealth = 100f,
                    Health = 100f
                };
                bot.Model = PlayerModelInfo.ForBotRole(bot.Role);
                Players.Add(bot);
            }
        }

        foreach (TeamColor team in TeamPalette.All)
        {
            Beds[team] = true;
            BedHealth[team] = 180f;
        }
    }

    private Vector2 GetNetworkSpawn(TeamColor team)
    {
        int slot = Players.Count(player => player.Team == team);
        Vector2 offset = slot switch
        {
            1 => new Vector2(-44f, -30f),
            2 => new Vector2(44f, -30f),
            3 => new Vector2(-44f, 30f),
            _ => new Vector2(44f, 30f)
        };
        return FindNearestSafePosition(BaseSpawns[team] + offset);
    }

    public void FillMissingPlayersWithAi()
    {
        foreach (TeamColor team in TeamPalette.All)
        {
            int missing = 4 - Players.Count(player => player.Team == team);
            for (int i = 0; i < missing; i++)
            {
                var bot = new Player
                {
                    Name = TeamPalette.Name(team) + "-AI" + (i + 1),
                    NetworkId = NextAiNetworkId(),
                    Team = team,
                    Position = FindNearestSafePosition(
                        BaseSpawns[team] + new Vector2(_random.Next(-45, 46), _random.Next(-25, 36))),
                    IsBot = true,
                    IsGuard = i == 0,
                    IsBeaconPlanter = i == 1,
                    IsSpy = i == 2,
                    IsResourceCollector = i == 3,
                    Alive = true,
                    SpawnGraceTimer = 1.5f,
                    Blocks = 0,
                    MaxHealth = 100f,
                    Health = 100f
                };
                bot.Model = PlayerModelInfo.ForBotRole(bot.Role);
                Players.Add(bot);
            }
        }
    }

    private int NextAiNetworkId()
    {
        int value = _nextAiNetworkId;
        _nextAiNetworkId--;
        return value;
    }

    private void NormalizeBaseSpawns()
    {
        foreach (TeamColor team in TeamPalette.All)
        {
            BaseSpawns[team] = FindNearestSafePosition(BaseSpawns[team]);
        }
    }

    private void AddGround(Rectangle bounds, Color color)
    {
        AddMapPiece(new MapPiece
        {
            Bounds = bounds,
            Color = color,
            Kind = PieceKind.Ground
        });
    }

    private void AddPiece(Rectangle bounds, Color color, PieceKind kind, TeamColor? team, string label)
    {
        AddMapPiece(new MapPiece
        {
            Bounds = bounds,
            Color = color,
            Kind = kind,
            Team = team,
            Label = label
        });
    }
}
