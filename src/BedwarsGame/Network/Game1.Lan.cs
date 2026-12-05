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
    private BedwarsMatchServer? _matchServer;
    private string _lanStatus = string.Empty;
    private PlayerModelKind _selectedPlayerModel = PlayerModelKind.Vanguard;

    private void UpdateLanLobby(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
    {
        List<MenuItem> items = GetLobbyItems();
        int previousSelection = _lobbySelection;

        if (WasPressed(keyboard, Keys.W) || WasPressed(keyboard, Keys.Up))
        {
            _lobbySelection = (_lobbySelection - 1 + items.Count) % items.Count;
        }
        else if (WasPressed(keyboard, Keys.S) || WasPressed(keyboard, Keys.Down))
        {
            _lobbySelection = (_lobbySelection + 1) % items.Count;
        }

        _lobbySelection = Math.Clamp(_lobbySelection, 0, items.Count - 1);
        Point mousePosition = new(mouse.X, mouse.Y);
        bool mouseMoved = mouse.X != _previousMouse.X || mouse.Y != _previousMouse.Y;
        int hovered = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (GetLobbyItemBounds(i).Contains(mousePosition))
            {
                hovered = i;
                break;
            }
        }
        if (hovered >= 0 && mouseMoved)
        {
            _lobbySelection = hovered;
        }

        if (_lobbySelection != previousSelection)
        {
            MenuAudio.PlayMove();
        }

        if (WasPressed(keyboard, Keys.Q))
        {
            CycleLobbyModel(-1);
            MenuAudio.PlayMove();
        }
        else if (WasPressed(keyboard, Keys.E))
        {
            CycleLobbyModel(1);
            MenuAudio.PlayMove();
        }

        int direction = 0;
        if (WasPressed(keyboard, Keys.A) || WasPressed(keyboard, Keys.Left))
        {
            direction = -1;
        }
        else if (WasPressed(keyboard, Keys.D) || WasPressed(keyboard, Keys.Right))
        {
            direction = 1;
        }

        if (direction != 0)
        {
            if (_lanHost && _lobbySelection == 0)
            {
                _selectedMapStyle = (MapStyle)(((int)_selectedMapStyle + direction + 4) % 4);
                BroadcastLobbyState();
                MenuAudio.PlayMove();
            }
            else if (_lanHost && _lobbySelection == 1)
            {
                ToggleDifficulty();
                BroadcastLobbyState();
                MenuAudio.PlayMove();
            }
            else if ((_lanHost && _lobbySelection == 2) ||
                     (_lanClient && _lobbySelection == 0))
            {
                CycleLobbyTeam(direction);
                MenuAudio.PlayMove();
            }
            else if ((_lanHost && _lobbySelection == 3) ||
                     (_lanClient && _lobbySelection == 1))
            {
                CycleLobbyModel(direction);
                MenuAudio.PlayMove();
            }
        }

        bool mouseActivated = hovered >= 0 &&
                              mouse.LeftButton == ButtonState.Pressed &&
                              _previousMouse.LeftButton == ButtonState.Released;
        if (WasPressed(keyboard, Keys.Enter) || mouseActivated)
        {
            MenuAudio.PlayConfirm();
            items[_lobbySelection].Activate();
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            MenuAudio.PlayBack();
            ReturnToMainMenu();
        }
    }

    private List<MenuItem> GetLobbyItems()
    {
        if (_lanHost)
        {
            return new List<MenuItem>
            {
                new("地图：" + MapTheme.Name(_selectedMapStyle), string.Empty, () =>
                {
                    _selectedMapStyle = (MapStyle)(((int)_selectedMapStyle + 1) % 4);
                    BroadcastLobbyState();
                }),
                new("难度：" + DifficultyInfo.Name(_difficulty), DifficultyInfo.Description(_difficulty), ToggleDifficulty),
                new("我的队伍：" + TeamPalette.Name(_localLobbyTeam), string.Empty, () => CycleLobbyTeam(1)),
                new("我的角色：" + PlayerModelInfo.Name(_selectedPlayerModel), PlayerModelInfo.Title(_selectedPlayerModel), () => CycleLobbyModel(1)),
                new("开始游戏", string.Empty, StartLanHostMatch),
                new("返回主菜单", string.Empty, ReturnToMainMenu)
            };
        }

        return new List<MenuItem>
        {
            new("我的队伍：" + TeamPalette.Name(_localLobbyTeam), string.Empty, () => CycleLobbyTeam(1)),
            new("我的角色：" + PlayerModelInfo.Name(_selectedPlayerModel), PlayerModelInfo.Title(_selectedPlayerModel), () => CycleLobbyModel(1)),
            new("返回主菜单", string.Empty, ReturnToMainMenu)
        };
    }

    private void CycleLobbyTeam(int direction)
    {
        if (_lanHost && _matchServer != null)
        {
            for (int step = 1; step <= 4; step++)
            {
                TeamColor candidate = (TeamColor)(((int)_localLobbyTeam + direction * step + 16) % 4);
                if (_matchServer.TrySetHostTeam(candidate))
                {
                    _localLobbyTeam = candidate;
                    SyncHostLobbyPlayersFromServer();
                    break;
                }
            }
            return;
        }

        _localLobbyTeam = (TeamColor)(((int)_localLobbyTeam + direction + 4) % 4);
        if (_lanClient && _lan != null && _lan.IsConnected)
        {
            _lan.SendToHost(new NetworkEnvelope
            {
                Type = "lobby_choice",
                LobbyChoice = new LobbyChoiceMessage
                {
                    Team = _localLobbyTeam,
                    Model = _selectedPlayerModel
                }
            });
        }
    }

    private void CycleLobbyModel(int direction)
    {
        int count = PlayerModelInfo.All.Length;
        PlayerModelKind next = (PlayerModelKind)(((int)_selectedPlayerModel + direction + count) % count);
        _selectedPlayerModel = next;
        if (_lanHost && _matchServer != null)
        {
            if (_matchServer.SetHostModel(next))
            {
                SyncHostLobbyPlayersFromServer();
            }
            return;
        }

        if (_lanClient && _lan != null && _lan.IsConnected)
        {
            _lan.SendToHost(new NetworkEnvelope
            {
                Type = "lobby_choice",
                LobbyChoice = new LobbyChoiceMessage
                {
                    Team = _localLobbyTeam,
                    Model = _selectedPlayerModel
                }
            });
        }
    }

    private void StartLanHost()
    {
        FinishPlayerNameEditing();
        StopLanSession();
        _lan = new LanNetworkSession();
        _lan.StartHost();
        _matchServer = new BedwarsMatchServer(_world, _lan);
        _lanHost = true;
        _lanClient = false;
        _lanConnecting = false;
        _localNetworkId = 0;
        _localLobbyTeam = TeamColor.Red;
        _lobbySelection = 0;
        _lanMatchStarted = false;
        _lastSentBlockRevision = -1;
        _lanBlockSnapshotTimer = 0f;
        _lanStatus = "主机监听中（TCP 25565）";
        _matchServer.ConfigureHost(_playerName, _localLobbyTeam, _selectedMapStyle, _difficulty, _selectedPlayerModel);
        SyncHostLobbyPlayersFromServer();
        _spectatorPromptHidden = false;
        _freeCamera = false;
        ApplyMusicVolume();
    }

    private void StartLanClient()
    {
        FinishPlayerNameEditing();
        StopLanSession();
        _lan = new LanNetworkSession();
        _lan.StartClient(
            string.IsNullOrWhiteSpace(_lanAddress) ? "127.0.0.1" : _lanAddress.Trim(),
            _playerName,
            _selectedMapStyle,
            playerModel: _selectedPlayerModel);
        _lanClient = true;
        _lanHost = false;
        _lanConnecting = true;
        _lanConnectElapsed = 0f;
        _localNetworkId = -1;
        _lastAppliedBlockRevision = -1;
        _networkPreviousPositions.Clear();
        _networkTargetPositions.Clear();
        _networkInterpolationTimer = 0f;
        _networkSecondsSinceSnapshot = 0f;
        _lastNetworkAnnouncement = string.Empty;
        _world.StartGame(
            GameSessionType.Multiplayer,
            TeamColor.Red,
            _playerName,
            _selectedMapStyle,
            includeAi: false,
            networkPlayerId: -1,
            difficulty: GameDifficulty.Easy,
            playerModel: _selectedPlayerModel);
        _world.Mode = GameMode.Menu;
        ShowMenuStatus("正在连接 " + _lanAddress + ":25565");
    }

    private void StartLanAddressEditing()
    {
        _isEditingLanAddress = true;
        _menuBlinkTimer = 0f;
        ShowMenuStatus("正在编辑主机地址，回车确认");
    }

    private void FinishLanAddressEditing()
    {
        _lanAddress = string.IsNullOrWhiteSpace(_lanAddress) ? "127.0.0.1" : _lanAddress.Trim();
        _isEditingLanAddress = false;
        ShowMenuStatus("主机地址：" + _lanAddress);
    }

    private void StopLanSession()
    {
        _matchServer = null;
        _lan?.Stop();
        _lan = null;
        _lanHost = false;
        _lanClient = false;
        _lanConnecting = false;
        _localNetworkId = -1;
        _lastSentBlockRevision = -1;
        _lastAppliedBlockRevision = -1;
        _networkPreviousPositions.Clear();
        _networkTargetPositions.Clear();
        _lastNetworkAnnouncement = string.Empty;
        _lobbyPlayers.Clear();
        _lanMatchStarted = false;
    }

    private void ProcessLanMessages()
    {
        if (_lan == null)
        {
            return;
        }

        NetworkEnvelope? latestSnapshot = null;
        while (_lan.TryDequeue(out NetworkEnvelope message))
        {
            if (_lanHost && _matchServer != null)
            {
                _matchServer.SelectedMapStyle = _selectedMapStyle;
                _matchServer.Difficulty = _difficulty;
                _matchServer.ProcessMessage(message);
                if (message.Type == "hello" ||
                    message.Type == "lobby_choice" ||
                    message.Type == "disconnect")
                {
                    SyncHostLobbyPlayersFromServer();
                }
                continue;
            }

            switch (message.Type)
            {
                case "welcome" when _lanClient && message.Welcome != null:
                    _localNetworkId = message.Welcome.PlayerId;
                    _localLobbyTeam = message.Welcome.Team;
                    _difficulty = message.Welcome.Difficulty;
                    _world.StartGame(
                        GameSessionType.Multiplayer,
                        message.Welcome.Team,
                        _playerName,
                        message.Welcome.MapStyle,
                        includeAi: false,
                        networkPlayerId: _localNetworkId,
                        difficulty: message.Welcome.Difficulty,
                        playerModel: _selectedPlayerModel);
                    _world.Mode = GameMode.Lobby;
                    _lanConnecting = false;
                    _lanStatus = "已连接到主机";
                    break;
                case "reject" when _lanClient:
                    string rejectReason = string.IsNullOrWhiteSpace(message.Reject?.Reason)
                        ? "主机拒绝了连接请求"
                        : message.Reject.Reason;
                    _lanStatus = rejectReason;
                    StopLanSession();
                    _world.ReturnToMenu();
                    OpenMenuPage(MenuPage.Multiplayer);
                    ShowMenuStatus(rejectReason);
                    return;
                case "lobby_state" when _lanClient && message.LobbyState != null:
                    ApplyLobbyState(message.LobbyState);
                    break;
                case "start_match" when _lanClient && message.StartMatch != null:
                    _localLobbyTeam = message.StartMatch.Team;
                    if (Enum.IsDefined(typeof(PlayerModelKind), message.StartMatch.Model))
                    {
                        _selectedPlayerModel = message.StartMatch.Model;
                    }
                    _difficulty = message.StartMatch.Difficulty;
                    _world.StartGame(
                        GameSessionType.Multiplayer,
                        message.StartMatch.Team,
                        _playerName,
                        message.StartMatch.MapStyle,
                        includeAi: false,
                        networkPlayerId: _localNetworkId,
                        difficulty: message.StartMatch.Difficulty,
                        playerModel: _selectedPlayerModel);
                    Player? localPlayer = _world.Players.FirstOrDefault(
                        player => player.NetworkId == _localNetworkId);
                    if (localPlayer != null && message.StartMatch.HasSpawn)
                    {
                        localPlayer.Position = new Vector2(
                            message.StartMatch.SpawnX,
                            message.StartMatch.SpawnY);
                        localPlayer.IsFalling = false;
                        localPlayer.FallTimer = 0f;
                    }
                    _networkPreviousPositions.Clear();
                    _networkTargetPositions.Clear();
                    _networkInterpolationTimer = 0f;
                    _networkSecondsSinceSnapshot = 0f;
                    _world.Mode = GameMode.Playing;
                    _lanMatchStarted = true;
                    _lastAppliedBlockRevision = -1;
                    _lastNetworkAnnouncement = string.Empty;
                    break;
                case "world_events" when _lanClient && message.WorldEvents != null:
                    ApplyWorldEvents(message.WorldEvents);
                    break;
                case "snapshot" when _lanClient && message.Snapshot != null:
                    latestSnapshot = message;
                    break;
                case "disconnect" when _lanClient:
                    _lanStatus = "与主机的连接已断开";
                    StopLanSession();
                    _world.ReturnToMenu();
                    OpenMenuPage(MenuPage.Multiplayer);
                    ShowMenuStatus(_lanStatus);
                    return;
            }
        }

        if (latestSnapshot?.Snapshot != null && _lanClient)
        {
            ApplyNetworkSnapshot(latestSnapshot.Snapshot);
        }
    }

    private void UpdateLanNetwork(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
    {
        if (_lan == null)
        {
            return;
        }

        float frameDt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_lanHost && _matchServer != null)
        {
            _matchServer.SelectedMapStyle = _selectedMapStyle;
            _matchServer.Difficulty = _difficulty;
            _matchServer.UpdateNetworkBroadcast(frameDt);
            return;
        }

        if (_lanClient && _lanConnecting)
        {
            _lanConnectElapsed += frameDt;
            if (_lanConnectElapsed >= 10f && !_lan.IsConnected)
            {
                _lanStatus = "连接主机超时，请检查 IP 地址";
                StopLanSession();
                _world.ReturnToMenu();
                OpenMenuPage(MenuPage.Multiplayer);
                ShowMenuStatus(_lanStatus);
                return;
            }
        }

        if (_lanClient && _lan.IsConnected && _world.Mode == GameMode.Playing)
        {
            _world.PredictLocalNetworkMovement(
                _world.Controlled,
                GetMoveInput(keyboard),
                frameDt);
        }

        _lanTimer += gameTime.ElapsedGameTime.TotalSeconds;
        double interval = 1.0 / NetworkInputRate;
        if (_lanTimer < interval)
        {
            return;
        }
        _lanTimer = 0;

        if (_lanClient && _lan.IsConnected && _world.Mode == GameMode.Playing)
        {
            bool attackHeld = keyboard.IsKeyDown(Keys.Space) || mouse.LeftButton == ButtonState.Pressed;
            if (_suppressPrimaryAttack)
            {
                attackHeld = false;
                if (mouse.LeftButton == ButtonState.Released)
                {
                    _suppressPrimaryAttack = false;
                }
            }
            if (!_suppressPrimaryAttack &&
                (WasPressed(keyboard, Keys.Space) || WasLeftMousePressed(mouse)) &&
                _world.Controlled.Alive)
            {
                _world.Controlled.SwingTime = Balance.PlayerSwingTime;
            }
            GameInput input = new()
            {
                Move = GetMoveInput(keyboard),
                AimDirection = GetAimDirection(mouse),
                AttackPressed = attackHeld,
                PlaceBlockHeld = keyboard.IsKeyDown(Keys.F),
                DeployPressed = keyboard.IsKeyDown(Keys.B),
                ToggleDisguisePressed = keyboard.IsKeyDown(Keys.G),
                SelectedItem = _world.Controlled.SelectedItem
            };
            _lan.SendToHost(new NetworkEnvelope
            {
                Type = "input",
                Input = InputMessage.From(input)
            });
        }
    }

    private void ProcessLanClientUi(GameInput input)
    {
        if (!_lanClient || _lan == null || !_lan.IsConnected)
        {
            return;
        }

        if (input.CancelPressed)
        {
            _world.Ui = UiMode.None;
            _world.ActiveBeacon = null;
            return;
        }

        if (_world.Ui == UiMode.None)
        {
            if (input.OpenShopPressed)
            {
                _world.OpenClientShop(_world.Controlled);
            }
            else if (input.InteractPressed)
            {
                _world.OpenClientInteraction(_world.Controlled);
            }
            return;
        }

        if (_world.Ui == UiMode.Shop)
        {
            if (input.NextPagePressed)
            {
                _world.ShopPage = Math.Min(2, _world.ShopPage + 1);
                return;
            }
            if (input.PreviousPagePressed)
            {
                _world.ShopPage = Math.Max(0, _world.ShopPage - 1);
                return;
            }
            if (input.MenuKey > 0)
            {
                int offset = _world.ShopPage == 2 ? 15 : _world.ShopPage * 7;
                SendNetworkCommand("buy", input.MenuKey + offset, 0);
            }
            return;
        }

        if (_world.Ui == UiMode.Beacon && input.MenuKey > 0 && _world.ActiveBeacon != null)
        {
            SendNetworkCommand("beacon", input.MenuKey, _world.ActiveBeacon.Id);
            _world.Ui = UiMode.None;
            return;
        }

        if (_world.Ui == UiMode.Teleport && input.MenuKey > 0)
        {
            SendNetworkCommand("teleport", input.MenuKey, 0);
            _world.Ui = UiMode.None;
            return;
        }

        if (_world.Ui == UiMode.Warehouse && input.MenuKey > 0)
        {
            SendNetworkCommand("warehouse", input.MenuKey, 0);
            _world.Ui = UiMode.None;
        }
    }

    private void SendNetworkCommand(string command, int value, int targetId)
    {
        _lan?.SendToHost(new NetworkEnvelope
        {
            Type = "command",
            Command = new PlayerCommandMessage
            {
                Command = command,
                Value = value,
                TargetId = targetId
            }
        });
    }

    private void SyncHostLobbyPlayersFromServer()
    {
        if (_matchServer == null)
        {
            return;
        }

        _lobbyPlayers.Clear();
        foreach (KeyValuePair<int, LobbyPlayerMessage> pair in _matchServer.LobbyPlayers)
        {
            _lobbyPlayers[pair.Key] = pair.Value;
        }
    }

    private void BroadcastLobbyState()
    {
        if (!_lanHost || _matchServer == null)
        {
            return;
        }

        _matchServer.SelectedMapStyle = _selectedMapStyle;
        _matchServer.Difficulty = _difficulty;
        _matchServer.BroadcastLobbyState();
        SyncHostLobbyPlayersFromServer();
    }

    private void ApplyLobbyState(LobbyStateMessage state)
    {
        _selectedMapStyle = state.MapStyle;
        _lobbyPlayers.Clear();
        foreach (LobbyPlayerMessage player in state.Players)
        {
            _lobbyPlayers[player.PlayerId] = player;
        }

        if (_lobbyPlayers.TryGetValue(_localNetworkId, out LobbyPlayerMessage? local))
        {
            _localLobbyTeam = local.Team;
            if (Enum.IsDefined(typeof(PlayerModelKind), local.Model))
            {
                _selectedPlayerModel = local.Model;
            }
        }
        _world.Mode = GameMode.Lobby;
    }

    private void StartLanHostMatch()
    {
        if (!_lanHost || _matchServer == null)
        {
            return;
        }

        _matchServer.SelectedMapStyle = _selectedMapStyle;
        _matchServer.Difficulty = _difficulty;
        if (!_matchServer.StartMatch(_playerName))
        {
            return;
        }

        _lanMatchStarted = _matchServer.MatchStarted;
        SyncHostLobbyPlayersFromServer();
        _lastSentBlockRevision = _world.PlacedBlockRevision;
        _lanBlockSnapshotTimer = 0f;
    }

    private void ApplyWorldEvents(WorldEventsMessage events)
    {
        if (events.FullBlockSync)
        {
            var placedBlocks = new List<MapPiece>(events.AddedBlocks.Length);
            foreach (PlacedBlockMessage block in events.AddedBlocks)
            {
                placedBlocks.Add(new MapPiece
                {
                    Bounds = new Rectangle(block.X, block.Y, block.Width, block.Height),
                    Color = new Color { PackedValue = block.PackedColor },
                    Kind = PieceKind.Solid,
                    Team = block.Team,
                    Label = "方块",
                    IsPlaced = true,
                    BurnTimer = block.BurnTimer
                });
            }
            _world.ReplacePlacedBlocks(placedBlocks);
            _lastAppliedBlockRevision = events.BlockRevision;
        }
        else if (events.AddedBlocks.Length > 0 || events.RemovedBlocks.Length > 0)
        {
            Dictionary<(int X, int Y), MapPiece> blockMap = new();
            for (int i = 0; i < _world.Pieces.Count; i++)
            {
                MapPiece piece = _world.Pieces[i];
                if (piece.IsPlaced)
                {
                    blockMap[(piece.Bounds.X, piece.Bounds.Y)] = piece;
                }
            }

            foreach (BlockPosMessage removed in events.RemovedBlocks)
            {
                blockMap.Remove((removed.X, removed.Y));
            }

            foreach (PlacedBlockMessage block in events.AddedBlocks)
            {
                blockMap[(block.X, block.Y)] = new MapPiece
                {
                    Bounds = new Rectangle(block.X, block.Y, block.Width, block.Height),
                    Color = new Color { PackedValue = block.PackedColor },
                    Kind = PieceKind.Solid,
                    Team = block.Team,
                    Label = "方块",
                    IsPlaced = true,
                    BurnTimer = block.BurnTimer
                };
            }

            _world.ReplacePlacedBlocks(blockMap.Values);
            _lastAppliedBlockRevision = events.BlockRevision;
        }

        const int maxClientParticles = 800;
        foreach (ParticleStateMessage state in events.Particles)
        {
            if (_world.Particles.Count >= maxClientParticles)
            {
                break;
            }
            _world.Particles.Add(new Particle
            {
                Position = new Vector2(state.X, state.Y),
                Velocity = new Vector2(state.VelocityX, state.VelocityY),
                Color = new Color { PackedValue = state.PackedColor },
                Age = state.Age,
                Duration = state.Duration,
                Size = state.Size
            });
        }

        const int maxClientTexts = 128;
        foreach (FloatingTextStateMessage state in events.FloatingTexts)
        {
            if (_world.Texts.Count >= maxClientTexts)
            {
                break;
            }
            _world.Texts.Add(new FloatingText
            {
                Position = new Vector2(state.X, state.Y),
                Text = state.Text,
                Color = new Color { PackedValue = state.PackedColor },
                Age = state.Age,
                Duration = state.Duration
            });
        }
    }

    private void UpdateNetworkInterpolation(float dt)
    {
        if (!_lanClient || _world.Mode != GameMode.Playing)
        {
            return;
        }

        _networkSecondsSinceSnapshot += dt;
        if (_networkInterpolationTimer >= _networkInterpolationDuration)
        {
            float extrapolationTime = MathHelper.Clamp(
                _networkInterpolationTimer - _networkInterpolationDuration,
                0f,
                0.2f);
            foreach (KeyValuePair<int, Vector2> target in _networkTargetPositions)
            {
                if (target.Key == _localNetworkId)
                {
                    continue;
                }
                Player? player = _world.Players.FirstOrDefault(p => p.NetworkId == target.Key);
                if (player != null)
                {
                    Vector2 previous = _networkPreviousPositions.TryGetValue(target.Key, out Vector2 value)
                        ? value
                        : target.Value;
                    Vector2 velocity = (target.Value - previous) /
                                       Math.Max(0.001f, _networkInterpolationDuration);
                    player.Position = target.Value + velocity * extrapolationTime;
                }
            }
            _networkInterpolationTimer = Math.Min(
                _networkInterpolationTimer + dt,
                _networkInterpolationDuration + 0.2f);
            return;
        }

        _networkInterpolationTimer += dt;
        float alpha = MathHelper.Clamp(
            _networkInterpolationTimer / Math.Max(0.001f, _networkInterpolationDuration),
            0f,
            1f);

        foreach (KeyValuePair<int, Vector2> target in _networkTargetPositions)
        {
            if (target.Key == _localNetworkId)
            {
                continue;
            }
            if (!_networkPreviousPositions.TryGetValue(target.Key, out Vector2 previous))
            {
                previous = target.Value;
            }

            Player? player = _world.Players.FirstOrDefault(p => p.NetworkId == target.Key);
            if (player != null)
            {
                player.Position = Vector2.Lerp(previous, target.Value, alpha);
            }
        }
    }

    private void UpdateClientAnnouncement(float dt)
    {
        if (!_lanClient)
        {
            return;
        }

        if (_world.AnnouncementTimer > 0f)
        {
            _world.AnnouncementTimer = Math.Max(0f, _world.AnnouncementTimer - dt);
            if (_world.AnnouncementTimer <= 0f)
            {
                _world.Announcement = string.Empty;
            }
        }
    }

    private void UpdateClientVisuals(float dt)
    {
        if (!_lanClient)
        {
            return;
        }

        foreach (Player player in _world.Players)
        {
            player.HitFlashTimer = Math.Max(0f, player.HitFlashTimer - dt);
            player.SwingTime = Math.Max(0f, player.SwingTime - dt);
        }

        foreach (Particle particle in _world.Particles)
        {
            particle.Age += dt;
            particle.Position += particle.Velocity * dt;
            particle.Velocity *= Math.Max(0f, 1f - dt * 2.2f);
        }
        _world.Particles.RemoveAll(particle => particle.Age >= particle.Duration);

        foreach (ResourceDrop drop in _world.Drops)
        {
            drop.Life -= dt;
        }
        _world.Drops.RemoveAll(drop => drop.Life <= 0f);

        foreach (FloatingText text in _world.Texts)
        {
            text.Age += dt;
            text.Position.Y -= 18f * dt;
        }
        _world.Texts.RemoveAll(text => text.Age >= text.Duration);
    }

    private void ApplyNetworkSnapshot(SnapshotMessage snapshot)
    {
        _networkInterpolationDuration = MathHelper.Clamp(
            _networkSecondsSinceSnapshot * 1.35f,
            1f / 30f,
            0.2f);
        _networkInterpolationTimer = 0f;
        _networkSecondsSinceSnapshot = 0f;
        _world.Time = snapshot.Time;
        _world.FinalBattleStarted = snapshot.FinalBattleStarted;
        _world.ApplyNetworkMapEvent(
            snapshot.MapEventKind,
            snapshot.MapEventPhase,
            snapshot.MapEventTimer,
            snapshot.MapEventDuration,
            new Vector2(snapshot.MapEventDirectionX, snapshot.MapEventDirectionY));
        if (string.IsNullOrEmpty(snapshot.Announcement))
        {
            _lastNetworkAnnouncement = string.Empty;
        }
        else if (snapshot.Announcement != _lastNetworkAnnouncement)
        {
            _world.Announcement = snapshot.Announcement;
            _world.AnnouncementTimer = 2f;
            _lastNetworkAnnouncement = snapshot.Announcement;
        }

        HashSet<int> receivedPlayers = new();
        bool localCanRespawn = true;
        bool hasLocalState = false;
        foreach (PlayerStateMessage state in snapshot.Players)
        {
            receivedPlayers.Add(state.NetworkId);
            Player? player = _world.Players.FirstOrDefault(p => p.NetworkId == state.NetworkId);
            Vector2 targetPosition = new(state.X, state.Y);
            Vector2 previousPosition = player?.Position ?? targetPosition;
            _networkPreviousPositions[state.NetworkId] = previousPosition;
            _networkTargetPositions[state.NetworkId] = targetPosition;
            PlayerModelKind safeModel = Enum.IsDefined(typeof(PlayerModelKind), state.Model)
                ? state.Model
                : PlayerModelKind.Vanguard;
            if (player == null)
            {
                player = new Player
                {
                    NetworkId = state.NetworkId,
                    Name = state.Name,
                    Team = state.Team,
                    Model = safeModel
                };
                _world.Players.Add(player);
            }

            player.Name = state.Name;
            player.Team = state.Team;
            player.Model = safeModel;
            player.Position = previousPosition;
            player.Facing = new Vector2(state.FacingX, state.FacingY);
            player.Health = state.Health;
            player.MaxHealth = state.MaxHealth;
            player.HitFlashTimer = state.HitFlashTimer;
            player.SwingTime = state.SwingTime;
            player.Alive = state.Alive;
            player.IsFalling = state.IsFalling;
            player.FallTimer = state.FallTimer;
            player.IsBot = state.IsBot;
            player.RespawnTimer = state.RespawnTimer;
            player.Blocks = state.Blocks;
            player.GoldenApples = state.GoldenApples;
            player.HasScissors = state.HasScissors;
            player.HasBow = state.HasBow;
            player.Arrows = state.Arrows;
            player.Tnt = state.Tnt;
            player.Fireballs = state.Fireballs;
            player.Iron = state.Iron;
            player.Gold = state.Gold;
            player.Diamond = state.Diamond;
            player.BeaconKits = state.BeaconKits;
            player.SpyDetectorUses = state.SpyDetectorUses;
            player.DisguiseTeam = state.DisguiseTeam;
            player.CannotHide = state.CannotHide;
            player.SpyExposed = state.SpyExposed;
            player.SwordLevel = state.SwordLevel;
            player.ArmorLevel = state.ArmorLevel;
            player.SpeedBoostTimer = state.SpeedBoostTimer;
            player.TeleportCooldown = state.TeleportCooldown;
            player.KillCount = state.KillCount;
            player.DeathCount = state.DeathCount;
            if (state.NetworkId == _localNetworkId)
            {
                hasLocalState = true;
                localCanRespawn = state.CanRespawn;
            }
            if (state.NetworkId == _localNetworkId)
            {
                float errorDistance = Vector2.Distance(player.Position, targetPosition);
                if (errorDistance > 90f)
                {
                    player.Position = targetPosition;
                }
                else if (errorDistance > 6f)
                {
                    player.Position = Vector2.Lerp(player.Position, targetPosition, 0.2f);
                }
            }
            player.IsRemote = state.NetworkId != _localNetworkId;
        }

        _world.Players.RemoveAll(player => player.NetworkId >= 0 && !receivedPlayers.Contains(player.NetworkId));
        foreach (int networkId in _networkTargetPositions.Keys.Where(id => !receivedPlayers.Contains(id)).ToArray())
        {
            _networkTargetPositions.Remove(networkId);
            _networkPreviousPositions.Remove(networkId);
        }
        Player? controlled = _world.Players.FirstOrDefault(player => player.NetworkId == _localNetworkId);
        if (controlled != null)
        {
            _world.Controlled = controlled;
        }

        if (_lanClient && hasLocalState && controlled != null)
        {
            if (!controlled.Alive && !localCanRespawn)
            {
                _world.Mode = GameMode.Spectating;
                _world.ResultMessage = "无法重生 - 按 ESC 返回主菜单 / V 自由视角";
            }
            else if (controlled.Alive && _world.Mode == GameMode.Spectating)
            {
                _world.Mode = GameMode.Playing;
                _world.ResultMessage = string.Empty;
            }
        }

        if (snapshot.BlocksIncluded &&
            snapshot.BlockRevision != _lastAppliedBlockRevision)
        {
            var placedBlocks = new List<MapPiece>(snapshot.Blocks.Length);
            foreach (PlacedBlockMessage block in snapshot.Blocks)
            {
                placedBlocks.Add(new MapPiece
                {
                    Bounds = new Rectangle(block.X, block.Y, block.Width, block.Height),
                    Color = new Color { PackedValue = block.PackedColor },
                    Kind = PieceKind.Solid,
                    Team = block.Team,
                    Label = "方块",
                    IsPlaced = true,
                    BurnTimer = block.BurnTimer
                });
            }
            _world.ReplacePlacedBlocks(placedBlocks);
            _lastAppliedBlockRevision = snapshot.BlockRevision;
        }

        _world.Projectiles.Clear();
        foreach (ProjectileStateMessage state in snapshot.Projectiles)
        {
            _world.Projectiles.Add(new Projectile
            {
                Position = new Vector2(state.X, state.Y),
                Velocity = new Vector2(state.VelocityX, state.VelocityY),
                Team = state.Team,
                Owner = _world.Players.FirstOrDefault(player => player.NetworkId == state.OwnerNetworkId),
                Kind = state.Kind,
                Life = state.Life,
                Fuse = state.Fuse
            });
        }

        _world.Drops.Clear();
        foreach (ResourceDropStateMessage state in snapshot.ResourceDrops)
        {
            _world.Drops.Add(new ResourceDrop
            {
                Position = new Vector2(state.X, state.Y),
                Kind = state.Kind,
                Amount = state.Amount,
                Life = state.Life
            });
        }

        if (snapshot.Particles.Length > 0)
        {
            _world.Particles.Clear();
            foreach (ParticleStateMessage state in snapshot.Particles)
            {
                _world.Particles.Add(new Particle
                {
                    Position = new Vector2(state.X, state.Y),
                    Velocity = new Vector2(state.VelocityX, state.VelocityY),
                    Color = new Color { PackedValue = state.PackedColor },
                    Age = state.Age,
                    Duration = state.Duration,
                    Size = state.Size
                });
            }
        }

        if (snapshot.FloatingTexts.Length > 0)
        {
            _world.Texts.Clear();
            foreach (FloatingTextStateMessage state in snapshot.FloatingTexts)
            {
                _world.Texts.Add(new FloatingText
                {
                    Position = new Vector2(state.X, state.Y),
                    Text = state.Text,
                    Color = new Color { PackedValue = state.PackedColor },
                    Age = state.Age,
                    Duration = state.Duration
                });
            }
        }

        _world.KillFeed.Clear();
        foreach (KillFeedStateMessage state in snapshot.KillFeed)
        {
            _world.KillFeed.Add(new KillFeedEntry
            {
                KillerName = state.KillerName,
                TargetName = state.TargetName,
                KillerColor = new Color { PackedValue = state.KillerColor },
                TargetColor = new Color { PackedValue = state.TargetColor },
                Age = state.Age,
                Duration = state.Duration
            });
        }

        foreach (BedStateMessage bed in snapshot.Beds)
        {
            _world.Beds[bed.Team] = bed.Alive;
            _world.BedHealth[bed.Team] = bed.Health;
        }

        HashSet<int> receivedBeacons = new();
        foreach (BeaconStateMessage state in snapshot.Beacons)
        {
            receivedBeacons.Add(state.Id);
            Beacon? beacon = _world.Beacons.FirstOrDefault(value => value.Id == state.Id);
            if (beacon == null)
            {
                beacon = new Beacon();
                _world.Beacons.Add(beacon);
            }
            beacon.Id = state.Id;
            beacon.Position = new Vector2(state.X, state.Y);
            beacon.Team = state.Team;
            beacon.Active = state.Active;
            beacon.DeployTimer = state.DeployTimer;
            beacon.Disrupted = state.Disrupted;
            beacon.DisruptedBy = state.DisruptedBy >= 0 ? (TeamColor)state.DisruptedBy : null;
            beacon.DisruptTimer = state.DisruptTimer;
        }
        _world.Beacons.RemoveAll(beacon => !receivedBeacons.Contains(beacon.Id));
        if (_world.ActiveBeacon != null)
        {
            _world.ActiveBeacon = _world.Beacons.FirstOrDefault(beacon => beacon.Id == _world.ActiveBeacon.Id);
        }

        foreach (TeamStorageMessage storage in snapshot.TeamStorage)
        {
            _world.TeamIronStorage[storage.Team] = storage.Iron;
            _world.TeamGoldStorage[storage.Team] = storage.Gold;
            _world.TeamDiamondStorage[storage.Team] = storage.Diamond;
        }
    }
}
