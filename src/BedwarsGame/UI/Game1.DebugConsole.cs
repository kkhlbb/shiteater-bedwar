using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BedwarsGame;

public partial class Game1 : Game
{
    private void ToggleDebugConsole()
    {
        _debugConsoleOpen = !_debugConsoleOpen;
        _debugConsoleInput = string.Empty;
        _debugHistoryIndex = -1;
        if (_debugConsoleOpen && _debugConsoleOutput.Count == 0)
        {
            LogConsole("开发者控制台已开启，输入 help 查看命令。");
            LogConsole("F1 关闭控制台。");
        }
        MenuAudio.PlayConfirm();
    }

    private void UpdateDebugConsole(GameTime gameTime, KeyboardState keyboard)
    {
        _consoleCaretTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (WasPressed(keyboard, Keys.Back) && _debugConsoleInput.Length > 0)
        {
            _debugConsoleInput = _debugConsoleInput[..^1];
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            _debugConsoleOpen = false;
            MenuAudio.PlayBack();
            return;
        }

        if (_debugConsoleHistory.Count > 0)
        {
            if (WasPressed(keyboard, Keys.Up))
            {
                _debugHistoryIndex = _debugHistoryIndex < 0
                    ? _debugConsoleHistory.Count - 1
                    : Math.Max(0, _debugHistoryIndex - 1);
                _debugConsoleInput = _debugConsoleHistory[_debugHistoryIndex];
            }
            else if (WasPressed(keyboard, Keys.Down))
            {
                if (_debugHistoryIndex >= 0)
                {
                    _debugHistoryIndex++;
                    if (_debugHistoryIndex >= _debugConsoleHistory.Count)
                    {
                        _debugHistoryIndex = -1;
                        _debugConsoleInput = string.Empty;
                    }
                    else
                    {
                        _debugConsoleInput = _debugConsoleHistory[_debugHistoryIndex];
                    }
                }
            }
        }

        if (WasPressed(keyboard, Keys.Enter))
        {
            string command = _debugConsoleInput.Trim();
            _debugConsoleInput = string.Empty;
            if (command.Length == 0)
            {
                return;
            }

            LogConsole("> " + command);
            _debugConsoleHistory.Add(command);
            _debugHistoryIndex = -1;
            ExecuteDebugCommand(command);
        }
    }

    private void ExecuteDebugCommand(string command)
    {
        string[] parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return;
        }

        string name = parts[0].ToLowerInvariant();
        if (_campaignRaid.IsActive)
        {
            ExecuteCampaignDebugCommand(parts, name);
            return;
        }

        if (name == "help")
        {
            LogConsole("give <资源|装备> <数量> | heal | damage <值> | kill | respawn");
            LogConsole("god | tp <base|mid|beacon> | time <秒> | final / finalbattle");
            LogConsole("destroybeds | eliminate <队伍> | spawnbot <队伍>");
            LogConsole("map <meadow|desert|frozen|nether> | team <red|blue|green|yellow>");
            LogConsole("restart | clear");
            return;
        }

        if (name == "clear")
        {
            _debugConsoleOutput.Clear();
            return;
        }

        if (_world.Mode == GameMode.Menu || _world.Mode == GameMode.Lobby)
        {
            LogConsole("当前未处于对局中，无法执行该调试命令。");
            return;
        }

        Player player = _world.Controlled;

        switch (name)
        {
            case "give":
                if (parts.Length < 2)
                {
                    LogConsole("用法：give <资源|装备> [数量]");
                    break;
                }
                int amount = parts.Length >= 3 && int.TryParse(parts[2], out int parsedAmount)
                    ? Math.Max(1, parsedAmount)
                    : 1;
                GiveDebugItem(player, parts[1].ToLowerInvariant(), amount);
                break;
            case "heal":
                player.Health = player.MaxHealth;
                player.Alive = true;
                LogConsole("生命值已恢复。");
                break;
            case "damage":
                if (parts.Length >= 2 && float.TryParse(parts[1], out float damage))
                {
                    player.Health = Math.Max(0f, player.Health - damage);
                    player.HitFlashTimer = 0.18f;
                    LogConsole("玩家受到 " + damage + " 点伤害。");
                }
                else
                {
                    LogConsole("用法：damage <数值>");
                }
                break;
            case "kill":
                _world.DebugKillControlled();
                LogConsole("玩家已进入死亡流程。");
                break;
            case "respawn":
                player.Alive = true;
                player.Health = player.MaxHealth;
                player.RespawnTimer = 0f;
                if (_world.BaseSpawns.TryGetValue(player.Team, out Vector2 respawnPos))
                {
                    player.Position = respawnPos;
                    LogConsole("玩家已复活到基地。");
                }
                else
                {
                    LogConsole("玩家已复活（未找到对应队伍基地出生点）。");
                }
                break;
            case "god":
                player.GodMode = !player.GodMode;
                LogConsole(player.GodMode ? "无敌模式：开启" : "无敌模式：关闭");
                break;
            case "tp":
                if (parts.Length >= 2)
                {
                    TeleportDebugPlayer(parts[1].ToLowerInvariant());
                }
                else
                {
                    LogConsole("用法：tp <base|mid|beacon>");
                }
                break;
            case "time":
                if (parts.Length >= 2 && float.TryParse(parts[1], out float time))
                {
                    _world.Time = Math.Max(0f, time);
                    LogConsole("对局时间设置为 " + _world.Time.ToString("0.0") + " 秒。");
                }
                else
                {
                    LogConsole("用法：time <秒数>");
                }
                break;
            case "final":
            case "finalbattle":
                _world.DebugStartFinalBattle();
                LogConsole(_world.FinalBattleStarted
                    ? "最终决战已立即开始。"
                    : "教程模式不会触发最终决战。");
                break;
            case "destroybeds":
                _world.DebugDestroyAllBeds();
                LogConsole("所有床已摧毁。");
                break;
            case "eliminate":
                if (parts.Length >= 2 && TryParseTeam(parts[1], out TeamColor eliminateTeam))
                {
                    _world.DebugEliminateTeam(eliminateTeam);
                    LogConsole(TeamPalette.Name(eliminateTeam) + "已淘汰。");
                }
                else
                {
                    LogConsole("用法：eliminate <red|blue|green|yellow>");
                }
                break;
            case "spawnbot":
                if (parts.Length >= 2 && TryParseTeam(parts[1], out TeamColor botTeam))
                {
                    _world.DebugSpawnBot(botTeam);
                    LogConsole("已生成 " + TeamPalette.Name(botTeam) + " 测试 AI。");
                }
                else
                {
                    LogConsole("用法：spawnbot <red|blue|green|yellow>");
                }
                break;
            case "map":
                if (parts.Length >= 2 && TryParseMap(parts[1], out MapStyle mapStyle))
                {
                    _selectedMapStyle = mapStyle;
                    RestartCurrentMatch();
                    LogConsole("已切换到 " + MapTheme.Name(mapStyle));
                }
                else
                {
                    LogConsole("用法：map <meadow|desert|frozen|nether>");
                }
                break;
            case "team":
                if (parts.Length >= 2 && TryParseTeam(parts[1], out TeamColor playerTeam))
                {
                    _world.StartGame(
                        _world.SessionType,
                        playerTeam,
                        _playerName,
                        _world.SelectedMapStyle,
                        difficulty: _difficulty);
                    LogConsole("已加入 " + TeamPalette.Name(playerTeam));
                }
                else
                {
                    LogConsole("用法：team <red|blue|green|yellow>");
                }
                break;
            case "restart":
                RestartCurrentMatch();
                LogConsole("对局已重新开始。");
                break;
            default:
                LogConsole("未知命令：" + parts[0] + "，输入 help 查看命令。");
                break;
        }
    }

    private void ExecuteCampaignDebugCommand(string[] parts, string name)
    {
        switch (name)
        {
            case "help":
                LogConsole("raid complete|extract|fail|event | tp extract");
                LogConsole("give data|screenshot|log|recording|ip|train|iron|gold|diamond|ammo [数量]");
                LogConsole("resources <铁> <金> <钻> | heal | clear");
                break;
            case "raid":
                if (parts.Length < 2)
                {
                    LogConsole(
                        "阶段=" + _campaignRaid.Phase +
                        " 目标=" + _campaignRaid.MissionComplete +
                        " 价值=" + _campaignRaid.InventoryValue);
                    break;
                }
                switch (parts[1].ToLowerInvariant())
                {
                    case "complete":
                        _campaignRaid.DebugCompleteObjective();
                        LogConsole("战役目标已完成。");
                        break;
                    case "extract":
                        _campaignRaid.DebugExtract();
                        LogConsole("已执行强制撤离。");
                        break;
                    case "fail":
                        _campaignRaid.DebugFail();
                        LogConsole("已执行强制死亡。");
                        break;
                    case "event":
                        _campaignRaid.DebugTriggerEvent();
                        LogConsole("已触发地图事件。");
                        break;
                    default:
                        LogConsole("用法：raid complete|extract|fail|event");
                        break;
                }
                break;
            case "tp":
                if (parts.Length >= 2 && parts[1].Equals("extract", StringComparison.OrdinalIgnoreCase))
                {
                    _campaignRaid.DebugTeleportToExtraction();
                    LogConsole("已传送到撤离点。");
                }
                break;
            case "give":
                if (parts.Length < 2)
                {
                    LogConsole("用法：give <物资> [数量]");
                    break;
                }
                int amount = parts.Length >= 3 && int.TryParse(parts[2], out int parsed)
                    ? Math.Max(1, parsed)
                    : 1;
                if (parts[1].Equals("ammo", StringComparison.OrdinalIgnoreCase))
                {
                    _campaignRaid.DebugAddRifleAmmo(amount);
                    LogConsole("步枪弹药 +" + amount);
                    break;
                }
                RaidLootKind kind = parts[1].ToLowerInvariant() switch
                {
                    "data" => RaidLootKind.DataShard,
                    "screenshot" => RaidLootKind.BuildingScreenshot,
                    "log" => RaidLootKind.ServerLog,
                    "recording" => RaidLootKind.PhoneRecording,
                    "ip" => RaidLootKind.IpDatabase,
                    "train" => RaidLootKind.TrainPart,
                    "iron" => RaidLootKind.Iron,
                    "gold" => RaidLootKind.Gold,
                    "diamond" => RaidLootKind.Diamond,
                    _ => RaidLootKind.None
                };
                if (kind == RaidLootKind.None)
                {
                    LogConsole("未知战役物资。");
                    break;
                }
                _campaignRaid.DebugGrantLoot(kind, amount);
                LogConsole("已添加 " + RaidLootInfo.Name(kind) + " x" + amount);
                break;
            case "resources":
                int iron = parts.Length >= 2 && int.TryParse(parts[1], out int parsedIron)
                    ? parsedIron
                    : 50;
                int gold = parts.Length >= 3 && int.TryParse(parts[2], out int parsedGold)
                    ? parsedGold
                    : 20;
                int diamond = parts.Length >= 4 && int.TryParse(parts[3], out int parsedDiamond)
                    ? parsedDiamond
                    : 5;
                _campaignProgress.AddRaidResources(iron, gold, diamond);
                LogConsole(
                    "仓库资源：铁 " + _campaignProgress.Iron +
                    " 金 " + _campaignProgress.Gold +
                    " 钻 " + _campaignProgress.Diamond);
                break;
            case "heal":
                _campaignRaid.DebugHeal();
                LogConsole("生命与护甲已恢复。");
                break;
            case "clear":
                _debugConsoleOutput.Clear();
                break;
            default:
                LogConsole("未知战役命令：" + name);
                break;
        }
    }

    private void GiveDebugItem(Player player, string item, int amount)
    {
        switch (item)
        {
            case "iron": player.Iron += amount; break;
            case "gold": player.Gold += amount; break;
            case "diamond": player.Diamond += amount; break;
            case "blocks": player.Blocks += amount; break;
            case "kit": player.BeaconKits += amount; break;
            case "detector": player.SpyDetectorUses += amount; break;
            case "apple": player.GoldenApples += amount; break;
            case "arrow": player.Arrows += amount; break;
            case "tnt": player.Tnt += amount; break;
            case "fireball": player.Fireballs += amount; break;
            case "scissors": player.HasScissors = true; break;
            case "bow": player.HasBow = true; break;
            case "sword": player.SwordLevel = Math.Clamp(amount, 0, 3); break;
            case "armor": player.ArmorLevel = Math.Clamp(amount, 0, 2); break;
            case "all":
                player.Iron = 999;
                player.Gold = 999;
                player.Diamond = 999;
                player.Blocks = 999;
                player.BeaconKits = 99;
                player.SpyDetectorUses = 99;
                player.GoldenApples = 99;
                player.Arrows = 999;
                player.Tnt = 99;
                player.Fireballs = 99;
                player.HasScissors = true;
                player.HasBow = true;
                player.SwordLevel = 3;
                player.ArmorLevel = 2;
                break;
            default:
                LogConsole("未知物品：" + item);
                return;
        }

        LogConsole("已添加 " + item + "：" + amount);
    }

    private void TeleportDebugPlayer(string destination)
    {
        Player player = _world.Controlled;
        switch (destination)
        {
            case "base":
                if (!_world.BaseSpawns.TryGetValue(player.Team, out Vector2 baseSpawn))
                {
                    LogConsole("未找到对应队伍基地出生点。");
                    return;
                }
                player.Position = baseSpawn;
                break;
            case "mid":
                player.Position = new Vector2(1200f, 800f);
                break;
            case "beacon":
                Beacon? beacon = _world
                    .GetUsableTeleportBeacons(player)
                    .FirstOrDefault();
                if (beacon == null)
                {
                    LogConsole("没有可用信标。");
                    return;
                }
                player.Position = beacon.Position;
                break;
            default:
                LogConsole("传送目标只能是 base、mid 或 beacon。");
                return;
        }
        LogConsole("已传送到 " + destination + "。");
    }

    private static bool TryParseTeam(string value, out TeamColor team)
    {
        team = value.ToLowerInvariant() switch
        {
            "red" or "红" or "红队" => TeamColor.Red,
            "blue" or "蓝" or "蓝队" => TeamColor.Blue,
            "green" or "绿" or "绿队" => TeamColor.Green,
            "yellow" or "黄" or "黄队" => TeamColor.Yellow,
            _ => (TeamColor)(-1)
        };
        return (int)team >= 0;
    }

    private static bool TryParseMap(string value, out MapStyle style)
    {
        style = value.ToLowerInvariant() switch
        {
            "meadow" => MapStyle.Meadow,
            "desert" => MapStyle.Desert,
            "frozen" => MapStyle.Frozen,
            "nether" => MapStyle.Nether,
            _ => (MapStyle)(-1)
        };
        return (int)style >= 0;
    }

    private void LogConsole(string message)
    {
        _debugConsoleOutput.Add(message);
        if (_debugConsoleOutput.Count > 12)
        {
            _debugConsoleOutput.RemoveAt(0);
        }
    }

    private void DrawDebugConsole()
    {
        if (!_debugConsoleOpen)
        {
            return;
        }

        Rectangle panel = new(14, 430, ScreenWidth - 28, 276);
        DrawPanel(panel, new Color(5, 9, 15, 245), new Color(110, 220, 170));
        _font.Draw(_spriteBatch, "开发者控制台", new Vector2(panel.X + 18, panel.Y + 14), 1.15f, new Color(150, 245, 190), false, true);
        DrawTextRightAligned("F1 关闭   help 查看命令   ↑/↓ 历史", panel.Right - 18, panel.Y + 16, 0.88f, Color.LightGray, true);

        int outputStart = Math.Max(0, _debugConsoleOutput.Count - 9);
        int lineY = panel.Y + 46;
        for (int i = outputStart; i < _debugConsoleOutput.Count; i++)
        {
            _font.DrawFitted(_spriteBatch, _debugConsoleOutput[i], new Vector2(panel.X + 18, lineY), panel.Width - 36, 0.84f, new Color(205, 220, 212), false, false);
            lineY += 20;
        }

        Rectangle inputBox = new(panel.X + 16, panel.Bottom - 42, panel.Width - 32, 28);
        _spriteBatch.Draw(_pixel, inputBox, new Color(16, 25, 24));
        _spriteBatch.Draw(_pixel, new Rectangle(inputBox.X, inputBox.Y, inputBox.Width, 2), new Color(75, 150, 112));
        string caret = (int)(_consoleCaretTimer * 2f) % 2 == 0 ? "|" : string.Empty;
        string inputLine = _font.FitTailToWidth("> " + _debugConsoleInput + caret, inputBox.Width - 20, 0.9f);
        _font.DrawInBox(_spriteBatch, inputLine, inputBox, 0.9f, Color.White, TextAlign.Left, paddingX: 10f, shadow: false, ellipsis: false);
    }
}
