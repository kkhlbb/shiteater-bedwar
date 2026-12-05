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
    private const int ScreenWidth = 1280;
    private const int ScreenHeight = 720;
    private const int HudMargin = 14;
    private const int TopHudPanelWidth = 430;
    private const int TopHudPanelHeight = 126;
    private const int ResourceHudPanelHeight = 104;
    private const int HotbarSlotSize = 64;
    private const int HotbarSlotGap = 5;
    private const double SimulationTickRate = 64.0;
    private const double NetworkInputRate = 64.0;
    private const double NetworkSnapshotRate = 32.0;

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private TextRenderer _font = null!;
    private readonly UiSkin _uiSkin = new();
    private GameWorld _world = new();
    private readonly CampaignRaidWorld _campaignRaid = new();

    private Texture2D _pixel = null!;
    private Texture2D _glow = null!;
    private Texture2D _tile = null!;
    private Texture2D _diamond = null!;
    private Texture2D? _menuBackground;
    private readonly List<Texture2D> _menuBackgrounds = new();
    private readonly List<Song> _musicTracks = new();
    private Song? _menuMusic;
    private Song? _finalMusic;
    private Song? _campaignMusic;
    private readonly Random _musicRandom = new();
    private int _currentMusicIndex = -1;
    private bool _musicSwitching;
    private bool _contentUnloaded;
    private readonly ICampaignSaveRepository _campaignSaveRepo = new JsonCampaignSaveRepository();
    private readonly Dictionary<RaidFaction, CampaignSaveLoadResult> _corruptedCampaignSaves = new();
    private bool _campaignCorruptedSaveModalOpen;

    private KeyboardState _previousKeyboard;
    private MouseState _previousMouse;
    private bool _suppressPrimaryAttack;
    private int _draggingSettingsSlider = -1;
    private bool _spectatorPromptHidden;
    private bool _freeCamera;
    private Vector2 _spectatorCameraPosition = new(1200f, 800f);
    private readonly List<Vector2> _rainDrops = new();
    private bool _rainInitialized;
    private readonly List<AmbientParticle> _ambientParticles = new();
    private readonly UiAnimator _uiAnim = new(ScreenWidth, ScreenHeight);
    private UiMode _lastWorldUi = UiMode.None;
    private GameMode _lastWorldMode = GameMode.Menu;
    private readonly Random _ambientRandom = new();
    private MapStyle _ambientMapStyle;
    private bool _ambientInitialized;
    private MenuPage _menuPage = MenuPage.Root;
    private int _menuSelection;
    private float _musicVolume = 0.4f;
    private float _menuSoundVolume = 0.6f;
    private float _hudOpacity = 1f;
    private bool _menuBackgroundEnabled = true;
    private float _menuBackgroundFade;
    private float _menuAnimationTime;
    private Vector2 _menuBackgroundParallax;
    private GameDifficulty _difficulty = GameDifficulty.Easy;
    private string _playerName = "玩家";
    private MapStyle _selectedMapStyle = MapStyle.Meadow;
    private CampaignDefinition? _selectedCampaign;
    private CampaignProgress _campaignProgress = new();
    private readonly Dictionary<RaidFaction, CampaignProgress> _campaignProfiles = new()
    {
        [RaidFaction.Auditors] = new CampaignProgress(),
        [RaidFaction.FurryGuard] = new CampaignProgress(),
        [RaidFaction.Scavengers] = new CampaignProgress()
    };
    private RaidFaction _activeCampaignFaction = RaidFaction.None;
    private CampaignEquipmentSelection _campaignEquipment = new();
    private int _campaignChapterIndex = -1;
    private MapStyle _campaignDeploymentMap = MapStyle.Meadow;
    private int _campaignTaskSelection;
    private int _campaignMapSelection;
    private int _campaignMerchantSelection;
    private int _campaignMerchantOfferSelection;
    private bool _campaignPauseOpen;
    private int _campaignPauseSelection;
    private bool _campaignResultPersisted;
    private bool _campaignBackpackOpen;
    private bool _campaignMapOverlayOpen;
    private bool _campaignTaskOverlayOpen;
    private bool _campaignWarehouseBuyOpen;
    private int _campaignWarehouseFilter;
    private bool _campaignWarehouseDragging;
    private int _campaignWarehouseDragSlot = -1;
    private int _campaignWarehouseDragVariant = -1;
    private Point _campaignWarehouseDragStart;
    private bool _isEditingPlayerName;
    private float _menuBlinkTimer;
    private int _pauseSelection;
    private PausePage _pausePage = PausePage.Root;
    private string _pauseStatus = string.Empty;
    private float _pauseStatusTimer;
    private TutorialStep _tutorialStep;
    private int _tutorialBeaconCount;
    private float _tutorialStepFlashTimer;
    private bool _debugConsoleOpen;
    private string _debugConsoleInput = string.Empty;
    private readonly List<string> _debugConsoleOutput = new();
    private readonly List<string> _debugConsoleHistory = new();
    private int _debugHistoryIndex = -1;
    private float _consoleCaretTimer;
    private bool _scoreboardVisible;
    private LanNetworkSession? _lan;
    private bool _lanHost;
    private bool _lanClient;
    private bool _lanConnecting;
    private int _localNetworkId = -1;
    private string _lanAddress = "127.0.0.1";
    private bool _isEditingLanAddress;
    private double _lanTimer;
    private float _lanConnectElapsed;
    private float _lanBlockSnapshotTimer;
    private int _lastSentBlockRevision = -1;
    private int _lastAppliedBlockRevision = -1;
    private readonly Dictionary<int, Vector2> _networkPreviousPositions = new();
    private readonly Dictionary<int, Vector2> _networkTargetPositions = new();
    private float _networkInterpolationTimer;
    private float _networkInterpolationDuration = 1f / 15f;
    private float _networkSecondsSinceSnapshot;
    private string _lastNetworkAnnouncement = string.Empty;
    private readonly Dictionary<int, LobbyPlayerMessage> _lobbyPlayers = new();
    private int _lobbySelection;
    private TeamColor _localLobbyTeam = TeamColor.Red;
    private bool _lanMatchStarted;
    private string _menuStatus = string.Empty;
    private float _menuStatusTimer;
    private readonly List<Player> _alivePlayersBuffer = new();
    private static readonly Comparison<Player> ComparePlayersByY = static (a, b) => a.Position.Y.CompareTo(b.Position.Y);

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = ScreenWidth,
            PreferredBackBufferHeight = ScreenHeight
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / SimulationTickRate);
        _graphics.SynchronizeWithVerticalRetrace = false;
        Window.Title = "NextGenBedwars";
        Window.TextInput += OnTextInput;
    }

    private void OnTextInput(object? sender, TextInputEventArgs args)
    {
        if (_debugConsoleOpen)
        {
            if (!char.IsControl(args.Character) && _debugConsoleInput.Length < 220)
            {
                _debugConsoleInput += args.Character;
            }
            return;
        }

        if (_isEditingLanAddress)
        {
            if (args.Character == '\b')
            {
                if (_lanAddress.Length > 0)
                {
                    _lanAddress = _lanAddress[..^1];
                }
                return;
            }

            if (!char.IsControl(args.Character) && _lanAddress.Length < 64)
            {
                _lanAddress += args.Character;
            }
            return;
        }

        bool editingFromMenu = _world.Mode == GameMode.Menu;
        bool editingFromPause = _world.Mode == GameMode.Playing && _world.Ui == UiMode.Pause;
        if (!_isEditingPlayerName || (!editingFromMenu && !editingFromPause))
        {
            return;
        }

        if (args.Character == '\b')
        {
            if (_playerName.Length > 0)
            {
                _playerName = _playerName[..^1];
            }
            return;
        }

        if (char.IsControl(args.Character) || _playerName.Length >= 16)
        {
            return;
        }

        _playerName += args.Character;
    }

    private CampaignProgress LoadCampaignProgress(RaidFaction faction)
    {
        CampaignSaveLoadResult result = _campaignSaveRepo.Load(faction);
        if (result.Status == CampaignSaveLoadStatus.Corrupted)
        {
            _corruptedCampaignSaves[faction] = result;
            _campaignProfiles[faction] = result.Progress;
            if (_activeCampaignFaction == faction)
            {
                _campaignProgress = result.Progress;
                _campaignCorruptedSaveModalOpen = true;
            }

            string reason = string.IsNullOrWhiteSpace(result.ErrorMessage)
                ? "存档文件损坏，已保留原文件"
                : result.ErrorMessage;
            System.Diagnostics.Debug.WriteLine(
                $"[Game1] Corrupted campaign save for {faction} at '{result.FilePath}': {reason}");
            ShowMenuStatus($"{CampaignFactionDisplayName(faction)}存档已损坏：{reason}");
            return result.Progress;
        }

        _corruptedCampaignSaves.Remove(faction);
        _campaignProfiles[faction] = result.Progress;
        if (_activeCampaignFaction == faction)
        {
            _campaignProgress = result.Progress;
            _campaignCorruptedSaveModalOpen = false;
        }

        return result.Progress;
    }

    private void LoadCampaignProgress()
    {
        foreach (RaidFaction faction in new[]
                 {
                     RaidFaction.Auditors,
                     RaidFaction.FurryGuard,
                     RaidFaction.Scavengers
                 })
        {
            LoadCampaignProgress(faction);
        }
    }

    private void SaveCampaignProgress()
    {
        SaveCampaignProgress(_activeCampaignFaction, _campaignProgress);
    }

    private bool SaveCampaignProgress(RaidFaction faction, CampaignProgress progress)
    {
        if (faction == RaidFaction.None)
        {
            return false;
        }

        if (_corruptedCampaignSaves.ContainsKey(faction))
        {
            System.Diagnostics.Debug.WriteLine(
                $"[Game1] Blocked saving campaign progress for {faction} because the existing save is corrupted.");
            ShowMenuStatus("战役存档已损坏，已阻止覆盖原文件");
            return false;
        }

        if (!_campaignSaveRepo.TrySave(faction, progress, out string? errorMessage))
        {
            string reason = string.IsNullOrWhiteSpace(errorMessage)
                ? "保存战役存档失败"
                : errorMessage;
            System.Diagnostics.Debug.WriteLine(
                $"[Game1] Failed to save campaign progress for {faction}: {reason}");
            ShowMenuStatus(reason);
            return false;
        }

        _campaignProfiles[faction] = progress;
        return true;
    }

    private bool TryResetCorruptedCampaignSave(RaidFaction faction)
    {
        if (faction == RaidFaction.None)
        {
            return false;
        }

        if (!_campaignSaveRepo.TryReset(faction, out CampaignProgress freshProgress, out string? errorMessage))
        {
            string reason = string.IsNullOrWhiteSpace(errorMessage)
                ? "重置战役存档失败"
                : errorMessage;
            System.Diagnostics.Debug.WriteLine(
                $"[Game1] Failed to reset corrupted campaign save for {faction}: {reason}");
            ShowMenuStatus(reason);
            return false;
        }

        _corruptedCampaignSaves.Remove(faction);
        _campaignProfiles[faction] = freshProgress;
        if (_activeCampaignFaction == faction)
        {
            _campaignProgress = freshProgress;
            _campaignEquipment = new CampaignEquipmentSelection();
            _campaignCorruptedSaveModalOpen = false;
            EnsureActiveCampaignTask();
            SaveCampaignProgress(faction, _campaignProgress);
        }

        ShowMenuStatus($"已备份原文件并重置 {CampaignFactionDisplayName(faction)} 存档");
        return true;
    }

    protected override void LoadContent()
    {
        _contentUnloaded = false;
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _font = new TextRenderer(GraphicsDevice);
        _uiSkin.Load(Content);
        _pixel = CreatePixel();
        _glow = CreateGlow();
        _tile = CreateTile();
        _diamond = CreateDiamond();
        foreach (string assetName in new[]
        {
            "menu_bg_1",
            "menu_bg_2"
        })
        {
            try
            {
                _menuBackgrounds.Add(Content.Load<Texture2D>(assetName));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Game1] Failed to load menu background '{assetName}': {ex.Message}");
            }
        }

        if (_menuBackgrounds.Count > 0)
        {
            _menuBackground = _menuBackgrounds[Random.Shared.Next(_menuBackgrounds.Count)];
        }
        LoadIntroAssets();
        _world = new GameWorld();
        if (CampaignRegistry.GetCampaigns().Count == 0)
        {
            foreach (CampaignDefinition campaign in CampaignDefaults.CreateRaidCampaigns())
            {
                CampaignRegistry.Register(campaign);
            }
        }
        LoadCampaignProgress();
        MenuAudio.Initialize();
        MenuAudio.Volume = _menuSoundVolume;
        try
        {
            _musicTracks.Add(Content.Load<Song>("battle_skyraid"));
            _musicTracks.Add(Content.Load<Song>("battle_shadow_groove"));
            _menuMusic = Content.Load<Song>("menu_theme");
            _finalMusic = Content.Load<Song>("final_boss");
            _campaignMusic = Content.Load<Song>("campaign_raid");
            MediaPlayer.IsRepeating = false;
            MediaPlayer.Volume = 0.4f;
            MediaPlayer.MediaStateChanged += OnMediaStateChanged;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Game1] Failed to load music assets: {ex.Message}");
            _musicTracks.Clear();
        }
        StartIntroSequence();
    }

    protected override void UnloadContent()
    {
        if (_contentUnloaded)
        {
            base.UnloadContent();
            return;
        }

        _contentUnloaded = true;
        Window.TextInput -= OnTextInput;
        MediaPlayer.MediaStateChanged -= OnMediaStateChanged;
        _lan?.Dispose();
        _lan = null;

        _font?.Dispose();
        _font = null!;
        _uiSkin.Dispose();
        _introBridgeTexture = null;
        _introBedRaidTexture = null;
        MenuAudio.Dispose();

        _spriteBatch?.Dispose();
        _spriteBatch = null!;
        _pixel?.Dispose();
        _pixel = null!;
        _glow?.Dispose();
        _glow = null!;
        _tile?.Dispose();
        _tile = null!;
        _diamond?.Dispose();
        _diamond = null!;

        base.UnloadContent();
    }

    private void PlayRandomMusic()
    {
        if (_musicTracks.Count == 0 || _musicSwitching)
        {
            return;
        }

        _musicSwitching = true;
        try
        {
            int next = _musicRandom.Next(_musicTracks.Count);
            if (_musicTracks.Count > 1 && next == _currentMusicIndex)
            {
                next = (next + 1) % _musicTracks.Count;
            }

            _currentMusicIndex = next;
            MediaPlayer.Play(_musicTracks[next]);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Game1] Failed to play random music: {ex.Message}");
        }
        finally
        {
            _musicSwitching = false;
        }
    }

    private void PlayMenuMusic()
    {
        if (_menuMusic == null)
        {
            PlayRandomMusic();
            return;
        }

        try
        {
            _currentMusicIndex = -3;
            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = _musicVolume;
            MediaPlayer.Play(_menuMusic);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Game1] Failed to play menu music: {ex.Message}");
        }
    }

    private void OnMediaStateChanged(object? sender, EventArgs args)
    {
        if (_introActive)
        {
            return;
        }

        if (MediaPlayer.State == MediaState.Stopped)
        {
            if (_campaignRaid.IsActive && _campaignMusic != null)
            {
                MediaPlayer.IsRepeating = true;
                MediaPlayer.Play(_campaignMusic);
            }
            else if (_world.Mode == GameMode.Menu && !_campaignRaid.IsActive)
            {
                PlayMenuMusic();
            }
            else if (_world.FinalBattleStarted && _finalMusic != null)
            {
                MediaPlayer.IsRepeating = true;
                MediaPlayer.Play(_finalMusic);
            }
            else
            {
                PlayRandomMusic();
            }
        }
    }

    private void UpdateMusic(GameTime gameTime)
    {
        if (_introActive)
        {
            return;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (_campaignRaid.IsActive && _campaignMusic != null)
        {
            if (_currentMusicIndex != -5)
            {
                _currentMusicIndex = -5;
                MediaPlayer.IsRepeating = true;
                MediaPlayer.Volume = 0f;
                MediaPlayer.Play(_campaignMusic);
            }
            else
            {
                MediaPlayer.Volume = MathHelper.Lerp(MediaPlayer.Volume, _musicVolume, dt * 2.5f);
            }
            return;
        }

        if (_world.Mode == GameMode.Menu && !_campaignRaid.IsActive)
        {
            if (_currentMusicIndex != -3)
            {
                PlayMenuMusic();
            }
            MediaPlayer.Volume = MathHelper.Lerp(MediaPlayer.Volume, _musicVolume, dt * 3f);
            return;
        }

        if (_world.FinalBattleStarted && _finalMusic != null)
        {
            if (_currentMusicIndex != -2)
            {
                _currentMusicIndex = -2;
                MediaPlayer.IsRepeating = true;
                MediaPlayer.Volume = 0f;
                MediaPlayer.Play(_finalMusic);
            }
            else
            {
                MediaPlayer.Volume = MathHelper.Lerp(MediaPlayer.Volume, Math.Min(1f, _musicVolume + 0.1f), dt * 2f);
            }
            return;
        }

        if (_currentMusicIndex is -2 or -3 or -4 or -5)
        {
            _currentMusicIndex = -1;
            MediaPlayer.IsRepeating = false;
            MediaPlayer.Volume = _musicVolume;
            PlayRandomMusic();
        }

        float fadeStart = Balance.FinalBattleTime - Balance.FinalBattleMusicFadeTime;
        float target = _world.Time >= fadeStart
            ? Math.Max(
                0f,
                _musicVolume * (Balance.FinalBattleTime - _world.Time) /
                Balance.FinalBattleMusicFadeTime)
            : _musicVolume;
        MediaPlayer.Volume = MathHelper.Lerp(MediaPlayer.Volume, target, dt * 3f);
    }

    protected override void Update(GameTime gameTime)
    {
        float frameDt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _uiAnim.Update(frameDt);
        _uiSkin.AnimationTime = _uiAnim.UiTime;

        if (_campaignRaid.IsActive)
        {
            _uiAnim.UpdateCampaignHp(frameDt, _campaignRaid.HealthRatio, !_campaignRaid.IsFinished);
            _uiAnim.UpdateCampaignHotbar(_campaignRaid.SelectedSlot);
        }
        else if (_world.Mode == GameMode.Playing && _world.Controlled != null)
        {
            float bwHp = _world.Controlled.MaxHealth > 0f
                ? _world.Controlled.Health / _world.Controlled.MaxHealth
                : 0f;
            _uiAnim.UpdateBedwarsHp(frameDt, bwHp, _world.Controlled.Alive);
            _uiAnim.UpdateBedwarsHotbar(_world.Controlled.SelectedItem);
            _uiAnim.UpdateResources(frameDt, _world.Controlled.Iron, _world.Controlled.Gold, _world.Controlled.Diamond);
        }

        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        _scoreboardVisible = keyboard.IsKeyDown(Keys.Tab) &&
                             !_campaignRaid.IsActive &&
                             _world.Mode != GameMode.Menu &&
                             !_debugConsoleOpen &&
                             _world.Ui == UiMode.None &&
                             !_isEditingPlayerName;

        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
        {
            Exit();
            return;
        }

        if (_introActive)
        {
            UpdateIntro(gameTime, keyboard, mouse);
            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            base.Update(gameTime);
            return;
        }

        if ((!_campaignRaid.IsActive && _world.Mode != GameMode.Menu &&
             WasPressed(keyboard, Keys.F1)) ||
            (_campaignRaid.IsActive && WasPressed(keyboard, Keys.F2)))
        {
            ToggleDebugConsole();
            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            UpdateRain(gameTime);
            UpdateAmbient(gameTime);
            UpdateMusic(gameTime);
            base.Update(gameTime);
            return;
        }

        if (_debugConsoleOpen)
        {
            UpdateDebugConsole(gameTime, keyboard);
            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            UpdateRain(gameTime);
            UpdateAmbient(gameTime);
            UpdateMusic(gameTime);
            base.Update(gameTime);
            return;
        }

        if (_campaignRaid.IsActive)
        {
            UpdateCampaignRaid(gameTime, keyboard, mouse);
            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            UpdateMusic(gameTime);
            base.Update(gameTime);
            return;
        }

        ProcessLanMessages();
        UpdateNetworkInterpolation((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateClientAnnouncement((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateClientVisuals((float)gameTime.ElapsedGameTime.TotalSeconds);

        if (_world.Mode == GameMode.Lobby)
        {
            UpdateLanLobby(gameTime, keyboard, mouse);
        }
        else if (_world.Mode == GameMode.Menu)
        {
            if (IsCorruptedCampaignSaveInterceptActive())
            {
                UpdateCorruptedCampaignSaveModal(gameTime, keyboard, mouse);
            }
            else
            {
                UpdateMainMenu(gameTime, keyboard, mouse);
            }
        }
        else if (_world.Mode == GameMode.GameOver)
        {
            if (WasPressed(keyboard, Keys.Enter))
            {
                if (_lanClient)
                {
                    ReturnToMainMenu();
                }
                else
                {
                    RestartCurrentMatch();
                }
            }
            else if (WasPressed(keyboard, Keys.Escape))
            {
                ReturnToMainMenu();
            }
        }
        else if (_world.Mode == GameMode.Spectating)
        {
            if (WasPressed(keyboard, Keys.V))
            {
                _freeCamera = !_freeCamera;
            }

            float spectateDt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_freeCamera)
            {
                Vector2 cameraMove = GetMoveInput(keyboard);
                if (cameraMove.LengthSquared() > 1f)
                {
                    cameraMove.Normalize();
                }

                _spectatorCameraPosition += cameraMove * 600f * spectateDt;
                _spectatorCameraPosition.X = MathHelper.Clamp(_spectatorCameraPosition.X, 0f, GameWorld.WorldWidth);
                _spectatorCameraPosition.Y = MathHelper.Clamp(_spectatorCameraPosition.Y, 0f, GameWorld.WorldHeight);
            }

            if (WasPressed(keyboard, Keys.Enter))
            {
                RestartCurrentMatch();
            }
            else if (WasPressed(keyboard, Keys.S))
            {
                _spectatorPromptHidden = true;
            }
            else if (WasPressed(keyboard, Keys.Escape))
            {
                ReturnToMainMenu();
            }

            if (!_lanClient)
            {
                if (_lanHost && _matchServer != null)
                {
                    _matchServer.StepSimulation((float)gameTime.ElapsedGameTime.TotalSeconds, new GameInput(), true);
                }
                else
                {
                    _world.Update(gameTime, new GameInput());
                }
            }
        }
        else
        {
            if (_world.Ui == UiMode.Pause)
            {
                UpdatePauseMenu(gameTime, keyboard, mouse);
            }
            else
            {
                if (WasPressed(keyboard, Keys.Escape) && _world.Ui == UiMode.None)
                {
                    _world.Ui = UiMode.Pause;
                    _pauseSelection = 0;
                    _pausePage = PausePage.Root;
                    _pauseStatus = string.Empty;
                    _pauseStatusTimer = 0f;
                    MenuAudio.PlayConfirm();
                }
                else
                {
                    var input = new GameInput
                    {
                        Move = GetMoveInput(keyboard),
                        AimDirection = GetAimDirection(mouse),
                        AttackPressed = WasPressed(keyboard, Keys.Space) || WasLeftMousePressed(mouse),
                        PlaceBlockPressed = WasPressed(keyboard, Keys.F),
                        PlaceBlockHeld = keyboard.IsKeyDown(Keys.F),
                        DeployPressed = WasPressed(keyboard, Keys.B),
                        InteractPressed = WasPressed(keyboard, Keys.E) || WasRightMousePressed(mouse),
                        InteractHeld = keyboard.IsKeyDown(Keys.E) || mouse.RightButton == ButtonState.Pressed,
                        OpenShopPressed = WasPressed(keyboard, Keys.C),
                        ToggleDisguisePressed = WasPressed(keyboard, Keys.G),
                        NextPagePressed = WasPressed(keyboard, Keys.E) || WasPressed(keyboard, Keys.Right),
                        PreviousPagePressed = WasPressed(keyboard, Keys.Q) || WasPressed(keyboard, Keys.Left),
                        CancelPressed = WasPressed(keyboard, Keys.Escape),
                        MenuKey = GetMenuKey(keyboard)
                    };

                    if (_world.Ui == UiMode.None)
                    {
                        SelectItem(keyboard);
                        ApplyHotbarMouseInput(mouse, input);
                    }

                    ApplyUiMouseInput(mouse, input);

                    if (_lanClient)
                    {
                        ProcessLanClientUi(input);
                    }
                    else
                    {
                        if (_lanHost && _matchServer != null)
                        {
                            _matchServer.StepSimulation((float)gameTime.ElapsedGameTime.TotalSeconds, input, true);
                        }
                        else
                        {
                            _world.Update(gameTime, input);
                        }
                        if (_world.SessionType == GameSessionType.Tutorial)
                        {
                            UpdateTutorial(gameTime, keyboard);
                        }
                    }
                }
            }
        }

        UpdateLanNetwork(gameTime, keyboard, mouse);
        if (_world.Mode != _lastWorldMode)
        {
            if (_world.Mode == GameMode.Lobby)
            {
                _uiAnim.TriggerModalOpen();
            }
            _lastWorldMode = _world.Mode;
        }
        if (_world.Ui != _lastWorldUi)
        {
            if (_world.Ui != UiMode.None)
            {
                _uiAnim.TriggerModalOpen();
            }
            _lastWorldUi = _world.Ui;
        }
        _previousKeyboard = keyboard;
        _previousMouse = mouse;
        UpdateRain(gameTime);
        UpdateAmbient(gameTime);
        UpdateMusic(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_introActive)
        {
            DrawIntro();
        }
        else if (_campaignRaid.IsActive)
        {
            GraphicsDevice.Clear(CampaignMapTheme.Background(_campaignRaid.SelectedMapStyle));
            DrawCampaignRaid();
        }
        else
        {
            GraphicsDevice.Clear(_world.FinalBattleStarted
                ? MapTheme.FinalSky(_world.SelectedMapStyle)
                : MapTheme.Sky(_world.SelectedMapStyle));

            if (_world.Mode == GameMode.Menu)
            {
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                DrawMainMenu();
                if (IsCorruptedCampaignSaveInterceptActive())
                {
                    DrawCorruptedCampaignSaveModal();
                }
                _spriteBatch.End();
            }
            else if (_world.Mode == GameMode.Lobby)
            {
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                DrawLanLobby();
                _spriteBatch.End();
            }
            else
            {
                Vector2 camera = GetCameraPosition();
                Matrix transform = Matrix.CreateTranslation(-camera.X, -camera.Y, 0f);

                _spriteBatch.Begin(
                    SpriteSortMode.Deferred,
                    BlendState.AlphaBlend,
                    SamplerState.PointClamp,
                    null,
                    null,
                    null,
                    transform);

                DrawWorld();
                _spriteBatch.End();

                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                DrawAmbient();
                DrawRain();
                DrawDamageVignette();
                _spriteBatch.End();

                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                if (_world.Mode == GameMode.Playing)
                {
                    DrawHud();
                }
                else if (_world.Mode == GameMode.Spectating)
                {
                    DrawSpectatorOverlay();
                }
                else
                {
                    DrawGameOver();
                }
                if (_world.Ui == UiMode.None)
                {
                    DrawAnnouncement();
                    DrawKillFeed();
                    DrawScoreboard();
                }
                DrawDebugConsole();
                _spriteBatch.End();
            }
        }

        if (_uiAnim.IsSceneTransitionActive)
        {
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            _uiSkin.DrawSceneTransitionCurtain(
                _spriteBatch,
                _pixel,
                ScreenWidth,
                ScreenHeight,
                _uiAnim.SceneTransitionAlpha,
                _uiAnim.SceneTransitionLineProgress);
            _spriteBatch.End();
        }

        base.Draw(gameTime);
    }

    private Vector2 GetCameraPosition()
    {
        Vector2 followPosition = _world.Controlled.Position;
        if (_world.Mode == GameMode.Spectating)
        {
            if (_freeCamera)
            {
                followPosition = _spectatorCameraPosition;
            }
            else
            {
                Player? spectatorTarget = _world.Players.FirstOrDefault(p => p.Alive);
                if (spectatorTarget != null)
                {
                    followPosition = spectatorTarget.Position;
                }
            }
        }

        Vector2 shake = _world.Mode == GameMode.Playing ? _uiAnim.GetScreenShakeOffset() : Vector2.Zero;
        return new Vector2(
            MathHelper.Clamp(followPosition.X - ScreenWidth / 2f + shake.X, 0f, GameWorld.WorldWidth - ScreenWidth),
            MathHelper.Clamp(followPosition.Y - ScreenHeight / 2f + shake.Y, 0f, GameWorld.WorldHeight - ScreenHeight));
    }

    private Vector2 GetMoveInput(KeyboardState keyboard)
    {
        Vector2 move = Vector2.Zero;
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up))
        {
            move.Y -= 1f;
        }
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down))
        {
            move.Y += 1f;
        }
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left))
        {
            move.X -= 1f;
        }
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right))
        {
            move.X += 1f;
        }

        return move;
    }

    private Vector2 GetAimDirection(MouseState mouse)
    {
        if (!UsesMouseAim(_world.Controlled))
        {
            return Vector2.Zero;
        }

        Vector2 camera = GetCameraPosition();
        Vector2 worldMouse = new(mouse.X + camera.X, mouse.Y + camera.Y);
        Vector2 direction = worldMouse - _world.Controlled.Position;
        return direction.LengthSquared() > 0.01f
            ? Vector2.Normalize(direction)
            : _world.Controlled.Facing;
    }

    private static bool UsesMouseAim(Player player)
    {
        return player.Alive &&
               player.CurrentItem is ItemType.Bow or ItemType.Fireball;
    }

    private void SelectItem(KeyboardState keyboard)
    {
        Player player = _world.Controlled;
        if (WasPressed(keyboard, Keys.D1))
        {
            player.SelectedItem = 0;
        }
        else if (WasPressed(keyboard, Keys.D2) && player.SpyDetectorUses > 0)
        {
            player.SelectedItem = 1;
        }
        else if (WasPressed(keyboard, Keys.D3) && player.GoldenApples > 0)
        {
            player.SelectedItem = 2;
        }
        else if (WasPressed(keyboard, Keys.D4) && player.HasScissors)
        {
            player.SelectedItem = 3;
        }
        else if (WasPressed(keyboard, Keys.D5) && player.HasBow)
        {
            player.SelectedItem = 4;
        }
        else if (WasPressed(keyboard, Keys.D6) && player.Tnt > 0)
        {
            player.SelectedItem = 5;
        }
        else if (WasPressed(keyboard, Keys.D7) && player.Fireballs > 0)
        {
            player.SelectedItem = 6;
        }
    }

    private int GetMenuKey(KeyboardState keyboard)
    {
        Keys[] keys =
        {
            Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9
        };

        for (int i = 0; i < keys.Length; i++)
        {
            if (WasPressed(keyboard, keys[i]))
            {
                return i + 1;
            }
        }

        return 0;
    }

    private void ApplyUiMouseInput(MouseState mouse, GameInput input)
    {
        switch (_world.Ui)
        {
            case UiMode.Shop:
                ApplyShopMouseInput(mouse, input);
                break;
            case UiMode.Beacon:
                ApplyBeaconMouseInput(mouse, input);
                break;
            case UiMode.Teleport:
                ApplyTeleportMouseInput(mouse, input);
                break;
            case UiMode.Warehouse:
                ApplyWarehouseMouseInput(mouse, input);
                break;
        }
    }

    private void ApplyHotbarMouseInput(MouseState mouse, GameInput input)
    {
        if (_suppressPrimaryAttack && mouse.LeftButton == ButtonState.Released)
        {
            _suppressPrimaryAttack = false;
        }

        if (!WasLeftMousePressed(mouse))
        {
            return;
        }

        int hovered = GetHotbarHoveredIndex(mouse);
        if (hovered < 0)
        {
            return;
        }

        _suppressPrimaryAttack = true;
        input.AttackPressed = false;
        if (IsHotbarSlotUnlocked(_world.Controlled, hovered))
        {
            _world.Controlled.SelectedItem = hovered;
        }
    }

    private void ApplyShopMouseInput(MouseState mouse, GameInput input)
    {
        if (!WasLeftMousePressed(mouse))
        {
            return;
        }

        Point position = new(mouse.X, mouse.Y);
        if (_world.ShopPage > 0 && GetShopPreviousButtonBounds().Contains(position))
        {
            input.PreviousPagePressed = true;
            return;
        }

        if (_world.ShopPage < 2 && GetShopNextButtonBounds().Contains(position))
        {
            input.NextPagePressed = true;
            return;
        }

        int itemCount = GetShopItemCount(_world.ShopPage);
        for (int i = 0; i < itemCount; i++)
        {
            if (GetShopItemBounds(i).Contains(position))
            {
                input.MenuKey = i + 1;
                return;
            }
        }
    }

    private void ApplyBeaconMouseInput(MouseState mouse, GameInput input)
    {
        if (!WasLeftMousePressed(mouse))
        {
            return;
        }

        Point position = new(mouse.X, mouse.Y);
        if (GetBeaconCloseButtonBounds().Contains(position))
        {
            input.CancelPressed = true;
            return;
        }

        int optionCount = GetBeaconOptionCount();
        for (int i = 0; i < optionCount; i++)
        {
            if (GetBeaconOptionBounds(i).Contains(position))
            {
                input.MenuKey = i + 1;
                return;
            }
        }
    }

    private void ApplyTeleportMouseInput(MouseState mouse, GameInput input)
    {
        if (!WasLeftMousePressed(mouse))
        {
            return;
        }

        Point position = new(mouse.X, mouse.Y);
        if (GetTeleportCloseButtonBounds().Contains(position))
        {
            input.CancelPressed = true;
            return;
        }

        List<Beacon> beacons = _world.GetUsableTeleportBeacons(_world.Controlled);
        int count = Math.Min(9, beacons.Count);
        for (int i = 0; i < count; i++)
        {
            if (GetTeleportItemBounds(i).Contains(position))
            {
                input.MenuKey = i + 1;
                return;
            }
        }

        int mapIndex = FindTeleportBeaconAt(position, beacons);
        if (mapIndex >= 0)
        {
            input.MenuKey = mapIndex + 1;
        }
    }

    private void ApplyWarehouseMouseInput(MouseState mouse, GameInput input)
    {
        if (!WasLeftMousePressed(mouse))
        {
            return;
        }

        Point position = new(mouse.X, mouse.Y);
        if (GetWarehouseCloseButtonBounds().Contains(position))
        {
            input.CancelPressed = true;
            return;
        }

        for (int i = 0; i < 2; i++)
        {
            if (GetWarehouseOptionBounds(i).Contains(position))
            {
                input.MenuKey = i + 1;
                return;
            }
        }
    }

    private int GetBeaconOptionCount()
    {
        Beacon? beacon = _world.ActiveBeacon;
        if (beacon == null)
        {
            return 0;
        }
        if (beacon.Team != _world.Controlled.Team)
        {
            return 2;
        }
        return beacon.Active ? 3 : 2;
    }

    private static int GetShopItemCount(int page)
    {
        return page switch
        {
            0 => 7,
            1 => 8,
            _ => 4
        };
    }

    private bool WasPressed(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    private bool WasLeftMousePressed(MouseState mouse)
    {
        return mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
    }

    private bool WasRightMousePressed(MouseState mouse)
    {
        return mouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;
    }

    private void DrawWrappedText(string text, Vector2 position, float maxWidth, float scale, Color color, int maxLines)
    {
        string remaining = text;
        float lineHeight = _font.Measure("文字", scale).Y + 8f;
        int line = 0;
        while (remaining.Length > 0 && line < maxLines)
        {
            int length = remaining.Length;
            while (length > 1 && _font.Measure(remaining[..length], scale).X > maxWidth)
            {
                length--;
            }

            _font.Draw(_spriteBatch, remaining[..length], position + new Vector2(0f, line * lineHeight), scale, color, false, true);
            remaining = remaining[length..].TrimStart();
            line++;
        }
    }

    private void DrawTextRightAligned(
        string text,
        float right,
        float y,
        float scale,
        Color color,
        bool shadow)
    {
        float width = _font.Measure(text, scale).X;
        _font.Draw(
            _spriteBatch,
            text,
            new Vector2(right - width, y),
            scale,
            color,
            false,
            shadow);
    }

    private void DrawPanel(Rectangle bounds, Color background, Color border)
    {
        float opacity = _hudOpacity;
        Color shadow = UiTheme.WithAlpha(UiTheme.Shadow, opacity);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(bounds.X + 4, bounds.Y + 5, bounds.Width, bounds.Height),
            shadow);

        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, bounds, opacity);

        if (bounds.Width > 12 && bounds.Height > 12)
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(bounds.X + 6, bounds.Y + 4, bounds.Width - 12, 2),
                UiTheme.WithAlpha(border, opacity * 0.85f));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(bounds.X + 4, bounds.Y + 6, 2, Math.Max(8, bounds.Height / 4)),
                UiTheme.WithAlpha(UiTheme.Mix(border, UiTheme.TarnishedGold, 0.25f), opacity * 0.65f));
        }
    }

    private Texture2D CreatePixel()
    {
        var texture = new Texture2D(GraphicsDevice, 1, 1);
        texture.SetData(new[] { Color.White });
        return texture;
    }

    private Texture2D CreateGlow()
    {
        const int size = 128;
        var texture = new Texture2D(GraphicsDevice, size, size);
        var data = new Color[size * size];
        Vector2 center = new(size / 2f, size / 2f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                float a = MathHelper.Clamp(1f - d, 0f, 1f);
                a *= a;
                data[y * size + x] = Color.White * a;
            }
        }

        texture.SetData(data);
        return texture;
    }

    private Texture2D CreateTile()
    {
        const int size = 16;
        var texture = new Texture2D(GraphicsDevice, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c = Color.White;
                if (x == 0 || y == 0)
                {
                    c = new Color(255, 255, 255, 90);
                }
                else if (x == size - 1 || y == size - 1)
                {
                    c = new Color(0, 0, 0, 110);
                }
                else if ((x + y) % 4 == 0)
                {
                    c = new Color(255, 255, 255, 24);
                }

                data[y * size + x] = c;
            }
        }

        texture.SetData(data);
        return texture;
    }

    private Texture2D CreateDiamond()
    {
        const int size = 16;
        var texture = new Texture2D(GraphicsDevice, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int dx = Math.Abs(x - size / 2);
                int dy = Math.Abs(y - size / 2);
                data[y * size + x] = dx + dy <= size / 2 ? Color.White : Color.Transparent;
            }
        }

        texture.SetData(data);
        return texture;
    }

    private sealed class CampaignStashItemView
    {
        public CampaignStashItemView(
            int slot,
            int variant,
            string name,
            string detail,
            Color color,
            int count,
            Rectangle bounds)
        {
            Slot = slot;
            Variant = variant;
            Name = name;
            Detail = detail;
            Color = color;
            Count = count;
            Bounds = bounds;
        }

        public int Slot { get; }
        public int Variant { get; }
        public string Name { get; }
        public string Detail { get; }
        public Color Color { get; }
        public int Count { get; set; }
        public Rectangle Bounds { get; set; }
    }

    private sealed record MenuItem(string Label, string Description, Action Activate);
}
