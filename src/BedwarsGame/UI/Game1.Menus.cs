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
    private TeamColor _selectedPlayerTeam = TeamColor.Red;
    private MenuPage _lastCursorMenuPage = MenuPage.Root;
    private PausePage _lastCursorPausePage = PausePage.Root;
    private bool _pauseCursorInitialized;

    private void UpdateMainMenu(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_menuStatusTimer > 0f)
        {
            _menuStatusTimer = Math.Max(0f, _menuStatusTimer - dt);
        }

        _menuBlinkTimer += dt;
        _menuAnimationTime += dt;
        _menuBackgroundFade = MathHelper.Clamp(_menuBackgroundFade + dt * 1.5f, 0f, 1f);
        Vector2 targetParallax = new(
            (mouse.X - ScreenWidth / 2f) / (ScreenWidth / 2f) * 20f,
            (mouse.Y - ScreenHeight / 2f) / (ScreenHeight / 2f) * 12f);
        _menuBackgroundParallax = Vector2.Lerp(
            _menuBackgroundParallax,
            targetParallax,
            MathHelper.Clamp(dt * 5f, 0f, 1f));
        if (_menuPage == MenuPage.ModelSelect)
        {
            UpdateModelSelect(gameTime, keyboard, mouse);
            return;
        }
        if (_menuPage == MenuPage.CampaignWarehouse)
        {
            UpdateCampaignWarehouse(keyboard, mouse);
            return;
        }
        if (_menuPage == MenuPage.CampaignFactionSelect)
        {
            UpdateCampaignFactionSelect(keyboard, mouse);
            return;
        }
        if (_menuPage == MenuPage.CampaignTasks)
        {
            UpdateCampaignTasks(keyboard, mouse);
            return;
        }
        if (_menuPage == MenuPage.CampaignMapSelect)
        {
            UpdateCampaignMapSelect(keyboard, mouse);
            return;
        }
        if (_menuPage == MenuPage.CampaignMerchants)
        {
            UpdateCampaignMerchants(keyboard, mouse);
            return;
        }
        if (_menuPage == MenuPage.CampaignMenu && UpdateCampaignMainMenu(keyboard, mouse))
        {
            return;
        }

        List<MenuItem> items = GetMenuItems();
        if (items.Count == 0)
        {
            return;
        }

        if (_isEditingLanAddress)
        {
            if (WasPressed(keyboard, Keys.Enter) || WasPressed(keyboard, Keys.Escape))
            {
                FinishLanAddressEditing();
            }
            return;
        }

        if (_isEditingPlayerName)
        {
            if (WasPressed(keyboard, Keys.Enter) || WasPressed(keyboard, Keys.Escape))
            {
                FinishPlayerNameEditing();
            }
            return;
        }

        int previousSelection = _menuSelection;
        bool keyboardChanged = false;
        if (WasPressed(keyboard, Keys.W) || WasPressed(keyboard, Keys.Up))
        {
            _menuSelection = (_menuSelection - 1 + items.Count) % items.Count;
            keyboardChanged = true;
        }
        else if (WasPressed(keyboard, Keys.S) || WasPressed(keyboard, Keys.Down))
        {
            _menuSelection = (_menuSelection + 1) % items.Count;
            keyboardChanged = true;
        }

        _menuSelection = Math.Clamp(_menuSelection, 0, items.Count - 1);

        Point mousePosition = new(mouse.X, mouse.Y);
        bool mouseMoved = mouse.X != _previousMouse.X || mouse.Y != _previousMouse.Y;
        int hoveredItem = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (GetMenuItemBounds(i).Contains(mousePosition))
            {
                hoveredItem = i;
                break;
            }
        }

        if (hoveredItem >= 0 && !keyboardChanged && mouseMoved)
        {
            _menuSelection = hoveredItem;
        }

        bool mouseOnPlayerNameBox = _menuPage == MenuPage.Settings &&
                                    UpdateSettingsHover(mousePosition, false, ref _menuSelection);
        Rectangle lanAddressBox = GetLanAddressBoxBounds();
        bool mouseOnLanAddressBox = _menuPage == MenuPage.LanJoin &&
                                    lanAddressBox.Contains(mousePosition);
        Rectangle campaignQuickButton = GetCampaignQuickButtonBounds();
        bool mouseOnCampaignQuickButton = _menuPage == MenuPage.Root &&
                                          campaignQuickButton.Contains(mousePosition);
        if (mouseOnLanAddressBox)
        {
            _menuSelection = 1;
        }

        if (_menuSelection != previousSelection)
        {
            MenuAudio.PlayMove();
        }

        bool snapMenuCursor = _menuPage != _lastCursorMenuPage;
        _lastCursorMenuPage = _menuPage;
        _uiAnim.UpdateSelectionCursor(dt, GetMenuItemBounds(_menuSelection), snapMenuCursor);

        bool campaignQuickActivated =
            _menuPage == MenuPage.Root &&
            (WasPressed(keyboard, Keys.C) ||
             (mouseOnCampaignQuickButton &&
              mouse.LeftButton == ButtonState.Pressed &&
              _previousMouse.LeftButton == ButtonState.Released));
        if (campaignQuickActivated)
        {
            _uiAnim.TriggerConfirmPulse(campaignQuickButton);
            MenuAudio.PlayConfirm();
            OpenMenuPage(MenuPage.CampaignFactionSelect);
            return;
        }

        if (_menuPage == MenuPage.Settings &&
            UpdateSettingsInputs(keyboard, mouse, _menuSelection, false))
        {
            return;
        }

        bool mouseActivated = hoveredItem >= 0 &&
                              mouse.LeftButton == ButtonState.Pressed &&
                              _previousMouse.LeftButton == ButtonState.Released;
        bool playerNameBoxClicked = mouseOnPlayerNameBox &&
                                    mouse.LeftButton == ButtonState.Pressed &&
                                    _previousMouse.LeftButton == ButtonState.Released;
        bool lanAddressBoxClicked = mouseOnLanAddressBox &&
                                    mouse.LeftButton == ButtonState.Pressed &&
                                    _previousMouse.LeftButton == ButtonState.Released;

        if (playerNameBoxClicked)
        {
            StartPlayerNameEditing();
            MenuAudio.PlayConfirm();
            return;
        }

        if (lanAddressBoxClicked)
        {
            StartLanAddressEditing();
            MenuAudio.PlayConfirm();
            return;
        }

        if (WasPressed(keyboard, Keys.Enter) || mouseActivated)
        {
            _uiAnim.TriggerConfirmPulse(GetMenuItemBounds(_menuSelection));
            MenuAudio.PlayConfirm();
            items[_menuSelection].Activate();
            return;
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            if (_menuPage == MenuPage.Root)
            {
                MenuAudio.PlayBack();
                Exit();
            }
            else
            {
                MenuAudio.PlayBack();
                MenuPage destination = _menuPage switch
                {
                    MenuPage.CampaignChapterSelect =>
                        CampaignRegistry.GetCampaigns().Count > 1
                            ? MenuPage.CampaignSelect
                            : MenuPage.CampaignMenu,
                    MenuPage.CampaignSelect => MenuPage.CampaignMenu,
                    MenuPage.CampaignMenu => MenuPage.Root,
                    _ => MenuPage.Root
                };
                OpenMenuPage(destination);
            }
        }
    }

    private List<MenuItem> GetMenuItems()
    {
        return _menuPage switch
        {
            MenuPage.Root => new List<MenuItem>
            {
                new("开始游戏", "选择地图风格，然后进入单人起床战争。", () => OpenMenuPage(MenuPage.MapSelect)),
                new("多人联机", "创建或加入局域网房间，主机选择地图、难度和队伍，空位由 AI 补齐。", () => OpenMenuPage(MenuPage.Multiplayer)),
                new("设置", "调整背景音乐、菜单音效、界面透明度和玩家名称。", () => OpenMenuPage(MenuPage.Settings)),
                new("操作说明", "查看目标、资源、信标、间谍和战斗道具说明。", () => OpenMenuPage(MenuPage.Help)),
                new("退出游戏", "关闭游戏。", Exit)
            },
            MenuPage.MapSelect => new List<MenuItem>
            {
                new(MapTheme.Name(MapStyle.Meadow), MapTheme.Description(MapStyle.Meadow), () => SelectMap(MapStyle.Meadow)),
                new(MapTheme.Name(MapStyle.Desert), MapTheme.Description(MapStyle.Desert), () => SelectMap(MapStyle.Desert)),
                new(MapTheme.Name(MapStyle.Frozen), MapTheme.Description(MapStyle.Frozen), () => SelectMap(MapStyle.Frozen)),
                new(MapTheme.Name(MapStyle.Nether), MapTheme.Description(MapStyle.Nether), () => SelectMap(MapStyle.Nether)),
                new("返回主菜单", "回到模式选择。", () => OpenMenuPage(MenuPage.Root))
            },
            MenuPage.DifficultySelect => new List<MenuItem>
            {
                new("简单", DifficultyInfo.Description(GameDifficulty.Easy), () => SelectDifficulty(GameDifficulty.Easy)),
                new("困难", DifficultyInfo.Description(GameDifficulty.Hard), () => SelectDifficulty(GameDifficulty.Hard)),
                new("返回地图选择", "重新选择地图。", () => OpenMenuPage(MenuPage.MapSelect))
            },
            MenuPage.TeamSelect => new List<MenuItem>
            {
                new("加入红队", "红队基地位于左上角，队伍颜色鲜明，适合快速辨认。", () => SelectTeam(TeamColor.Red)),
                new("加入蓝队", "蓝队基地位于右上角，适合从右侧发起进攻。", () => SelectTeam(TeamColor.Blue)),
                new("加入绿队", "绿队基地位于左下角，适合控制中岛南部入口。", () => SelectTeam(TeamColor.Green)),
                new("加入黄队", "黄队基地位于右下角，适合快速争夺中央资源。", () => SelectTeam(TeamColor.Yellow)),
                new("返回难度选择", "重新选择游戏难度。", () => OpenMenuPage(MenuPage.DifficultySelect))
            },
            MenuPage.CampaignFactionSelect => new List<MenuItem>
            {
                new("清算者", string.Empty, () => SelectCampaignFaction(RaidFaction.Auditors)),
                new("福瑞卫队", string.Empty, () => SelectCampaignFaction(RaidFaction.FurryGuard)),
                new("拾荒者", string.Empty, () => SelectCampaignFaction(RaidFaction.Scavengers)),
                new("返回", string.Empty, () => OpenMenuPage(MenuPage.Root))
            },
            MenuPage.CampaignMenu => BuildCampaignMainMenuItems(),
            MenuPage.CampaignSelect => BuildCampaignMenuItems(),
            MenuPage.CampaignChapterSelect => BuildCampaignChapterMenuItems(),
            MenuPage.CampaignTasks => BuildCampaignTasksFallbackItems(),
            MenuPage.CampaignMapSelect => BuildCampaignMapFallbackItems(),
            MenuPage.CampaignBriefing => BuildCampaignBriefingMenuItems(),
            MenuPage.CampaignWarehouse => BuildCampaignWarehouseMenuItems(),
            MenuPage.CampaignMerchants => new List<MenuItem>
            {
                new("返回战役菜单", string.Empty, () => OpenMenuPage(MenuPage.CampaignMenu))
            },
            MenuPage.Multiplayer => new List<MenuItem>
            {
                new("创建局域网房间", "作为主机启动房间，自动监听 TCP 25565 端口。", StartLanHost),
                new("加入局域网房间", "输入主机 IP 地址并连接到局域网房间。", () => OpenMenuPage(MenuPage.LanJoin)),
                new("联机说明", "支持局域网房间、队伍选择、AI 补位以及移动、战斗、物品、方块、信标和界面同步。", () => ShowMenuStatus("主机监听 TCP 25565，客户端输入并接收主机快照")),
                new("返回主菜单", "回到模式选择。", () => OpenMenuPage(MenuPage.Root))
            },
            MenuPage.LanJoin => new List<MenuItem>
            {
                new("连接主机", "连接到上方输入框中显示的 IP 地址。", StartLanClient),
                new("编辑主机地址", "点击地址框或按回车编辑主机 IP。", StartLanAddressEditing),
                new("返回多人联机", "回到多人联机菜单。", () => OpenMenuPage(MenuPage.Multiplayer))
            },
            MenuPage.Settings => new List<MenuItem>
            {
                new("音乐音量 " + MathF.Round(_musicVolume * 100f) + "%", "按 A / D 或左 / 右方向键调整，按回车切换静音。", ToggleMute),
                new("菜单音效 " + MathF.Round(_menuSoundVolume * 100f) + "%", "按 A / D 或左 / 右方向键调整，按回车切换静音。", ToggleMenuSoundMute),
                new("界面透明度 " + MathF.Round(_hudOpacity * 100f) + "%", "调整局内 HUD 和功能面板背景的透明度。", () => SetHudOpacity(_hudOpacity > 0.25f ? 0.25f : 1f)),
                new("玩家名称：" + _playerName, "按回车开始编辑；直接输入新名称，退格删除，回车确认，Esc 结束编辑。", StartPlayerNameEditing),
                new("主菜单背景：" + (_menuBackgroundEnabled ? "开启" : "关闭"), "切换主菜单的背景图片；关闭后使用主题空岛背景。", ToggleMenuBackground),
                new("返回主菜单", "保存当前会话设置并返回。", () => OpenMenuPage(MenuPage.Root))
            },
            MenuPage.Help => new List<MenuItem>
            {
                new("新手教程", "进入分步教学，学习资源、商店、搭桥、信标和重生点。", StartTutorial),
                new("核心目标", "摧毁敌方床，阻止敌人重生；最终只剩一支队伍时获胜。", () => ShowMenuStatus("保护自己的床，同时寻找进攻机会")),
                new("生存与资源", "基地和中岛会提供铁、金、钻石，可在商店购买装备和战斗道具。", () => ShowMenuStatus("资源达到阈值后可以存入队伍仓库")),
                new("信标系统", "部署信标、设置重生点、回城、干扰和抢夺敌方信标，形成突袭路线。", () => ShowMenuStatus("基地传送器可快速抵达可用的己方信标")),
                new("间谍系统", "购买敌方伪装潜入敌营，识破器可以反制间谍，目击者会揭穿攻击行为。", () => ShowMenuStatus("反制道具只能对显示为队友的目标使用")),
                new("返回主菜单", "回到主菜单。", () => OpenMenuPage(MenuPage.Root))
            },
            _ => new List<MenuItem>()
        };
    }

    private void UpdatePauseMenu(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _menuBlinkTimer += dt;
        if (_pauseStatusTimer > 0f)
        {
            _pauseStatusTimer = Math.Max(0f, _pauseStatusTimer - dt);
        }

        List<MenuItem> items = GetPauseItems();
        if (_isEditingPlayerName)
        {
            if (WasPressed(keyboard, Keys.Enter) || WasPressed(keyboard, Keys.Escape))
            {
                FinishPlayerNameEditing();
            }
            return;
        }

        int previousSelection = _pauseSelection;

        if (WasPressed(keyboard, Keys.W) || WasPressed(keyboard, Keys.Up))
        {
            _pauseSelection = (_pauseSelection - 1 + items.Count) % items.Count;
        }
        else if (WasPressed(keyboard, Keys.S) || WasPressed(keyboard, Keys.Down))
        {
            _pauseSelection = (_pauseSelection + 1) % items.Count;
        }

        _pauseSelection = Math.Clamp(_pauseSelection, 0, items.Count - 1);
        Point mousePosition = new(mouse.X, mouse.Y);
        bool mouseMoved = mouse.X != _previousMouse.X || mouse.Y != _previousMouse.Y;
        int hoveredItem = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (GetPauseItemBounds(_pausePage, i).Contains(mousePosition))
            {
                hoveredItem = i;
                break;
            }
        }

        if (hoveredItem >= 0 && mouseMoved)
        {
            _pauseSelection = hoveredItem;
        }

        bool mouseOnPlayerNameBox = _pausePage == PausePage.Settings &&
                                    UpdateSettingsHover(mousePosition, true, ref _pauseSelection);

        if (_pauseSelection != previousSelection)
        {
            MenuAudio.PlayMove();
        }

        bool snapPauseCursor = !_pauseCursorInitialized || _pausePage != _lastCursorPausePage;
        _pauseCursorInitialized = true;
        _lastCursorPausePage = _pausePage;
        _uiAnim.UpdateSelectionCursor(dt, GetPauseItemBounds(_pausePage, _pauseSelection), snapPauseCursor);

        if (_pausePage == PausePage.Settings &&
            UpdateSettingsInputs(keyboard, mouse, _pauseSelection, true))
        {
            return;
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            MenuAudio.PlayBack();
            if (_pausePage == PausePage.Settings)
            {
                _pausePage = PausePage.Root;
                _pauseSelection = 0;
                _uiAnim.TriggerModalOpen();
            }
            else
            {
                _pauseCursorInitialized = false;
                _world.Ui = UiMode.None;
            }
            return;
        }

        bool nameBoxClicked = mouseOnPlayerNameBox &&
                              mouse.LeftButton == ButtonState.Pressed &&
                              _previousMouse.LeftButton == ButtonState.Released;
        if (nameBoxClicked)
        {
            StartPlayerNameEditing();
            MenuAudio.PlayConfirm();
            return;
        }

        bool mouseActivated = hoveredItem >= 0 &&
                              mouse.LeftButton == ButtonState.Pressed &&
                              _previousMouse.LeftButton == ButtonState.Released;
        if (WasPressed(keyboard, Keys.Enter) || mouseActivated)
        {
            _uiAnim.TriggerConfirmPulse(GetPauseItemBounds(_pausePage, _pauseSelection));
            MenuAudio.PlayConfirm();
            items[_pauseSelection].Activate();
        }
    }

    private List<MenuItem> GetPauseItems()
    {
        if (_pausePage == PausePage.Settings)
        {
            return new List<MenuItem>
            {
                new("音乐音量 " + MathF.Round(_musicVolume * 100f) + "%", string.Empty, ToggleMute),
                new("菜单音效 " + MathF.Round(_menuSoundVolume * 100f) + "%", string.Empty, ToggleMenuSoundMute),
                new("界面透明度 " + MathF.Round(_hudOpacity * 100f) + "%", string.Empty, () => SetHudOpacity(_hudOpacity > 0.25f ? 0.25f : 1f)),
                new("玩家名称：" + _playerName, string.Empty, StartPlayerNameEditing),
                new("主菜单背景：" + (_menuBackgroundEnabled ? "开启" : "关闭"), string.Empty, ToggleMenuBackground),
                new("返回暂停菜单", string.Empty, () =>
                {
                    _pausePage = PausePage.Root;
                    _pauseSelection = 0;
                    _uiAnim.TriggerModalOpen();
                })
            };
        }

        return new List<MenuItem>
        {
            new("继续游戏", string.Empty, () =>
            {
                _pauseCursorInitialized = false;
                _world.Ui = UiMode.None;
            }),
            new("设置", string.Empty, () =>
            {
                _pausePage = PausePage.Settings;
                _pauseSelection = 0;
                _uiAnim.TriggerModalOpen();
            }),
            new("重新开始", string.Empty, RestartCurrentMatch),
            new("返回主菜单", string.Empty, ReturnToMainMenu),
            new("退出游戏", string.Empty, Exit)
        };
    }

    private void RestartCurrentMatch()
    {
        if (_campaignRaid.IsActive)
        {
            ReturnToMainMenu();
            OpenMenuPage(MenuPage.CampaignMenu);
            return;
        }

        _world.StartGame(
            _world.SessionType,
            _world.SelectedPlayerTeam,
            _playerName,
            _world.SelectedMapStyle,
            difficulty: _difficulty,
            playerModel: _selectedPlayerModel);
        _uiAnim.ResetResources(_world.Controlled.Iron, _world.Controlled.Gold, _world.Controlled.Diamond);
        _uiAnim.ResetBedwarsHp(1f);
        _pauseCursorInitialized = false;
        _spectatorPromptHidden = false;
        _freeCamera = false;
    }

    private void OpenMenuPage(MenuPage page)
    {
        bool enteringRoot = page == MenuPage.Root && _menuPage != MenuPage.Root;
        _menuPage = page;
        _uiAnim.TriggerPageTransition();
        _uiAnim.TriggerModalOpen();
        _menuSelection = 0;
        _menuStatus = string.Empty;
        _menuStatusTimer = 0f;
        if (page == MenuPage.ModelSelect)
        {
            _menuSelection = Math.Clamp((int)_selectedPlayerModel, 0, PlayerModelInfo.All.Length - 1);
            _uiAnim.UpdateCardLifts(0.1f, _menuSelection, PlayerModelInfo.All.Length);
        }
        if (page == MenuPage.CampaignWarehouse)
        {
            _campaignWarehouseBuyOpen = false;
            _campaignWarehouseDragging = false;
            _campaignWarehouseDragSlot = -1;
            _campaignWarehouseDragVariant = -1;
        }
        if (page == MenuPage.CampaignFactionSelect)
        {
            _menuSelection = _activeCampaignFaction switch
            {
                RaidFaction.FurryGuard => 1,
                RaidFaction.Scavengers => 2,
                _ => 0
            };
        }
        if (page == MenuPage.CampaignMerchants)
        {
            _campaignMerchantSelection = _activeCampaignFaction == RaidFaction.FurryGuard
                ? (int)CampaignMerchantType.Supplier
                : (int)CampaignMerchantType.BlackMarket;
            _campaignMerchantOfferSelection = 0;
        }
        if (enteringRoot)
        {
            SelectRandomMenuBackground();
        }
    }

    private void SelectTeam(TeamColor team)
    {
        _selectedPlayerTeam = team;
        OpenMenuPage(MenuPage.ModelSelect);
    }

    private void ConfirmModelSelectAndStartMatch()
    {
        if (_uiAnim.IsSceneTransitionActive)
        {
            return;
        }

        TeamColor chosenTeam = _selectedPlayerTeam;
        PlayerModelKind chosenModel = _selectedPlayerModel;
        MenuAudio.PlayConfirm();
        _uiAnim.TriggerSceneTransition(() =>
        {
            _selectedPlayerModel = chosenModel;
            StartMatch(chosenTeam);
        });
    }

    private void UpdateModelSelect(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        int count = PlayerModelInfo.All.Length;
        if (count <= 0)
        {
            return;
        }

        _menuSelection = Math.Clamp(_menuSelection, 0, count - 1);
        int previousSelection = _menuSelection;
        bool keyboardChanged = false;

        if (WasPressed(keyboard, Keys.A) || WasPressed(keyboard, Keys.Left))
        {
            _menuSelection = (_menuSelection - 1 + count) % count;
            keyboardChanged = true;
        }
        else if (WasPressed(keyboard, Keys.D) || WasPressed(keyboard, Keys.Right))
        {
            _menuSelection = (_menuSelection + 1) % count;
            keyboardChanged = true;
        }

        Point mousePosition = new(mouse.X, mouse.Y);
        bool mouseMoved = mouse.X != _previousMouse.X || mouse.Y != _previousMouse.Y;
        int hoveredCard = -1;
        for (int i = 0; i < count; i++)
        {
            int lift = (int)MathF.Round(_uiAnim.GetCardLift(i));
            Rectangle hitRect = GetModelSelectCardBounds(i, lift);
            if (hitRect.Contains(mousePosition))
            {
                hoveredCard = i;
                break;
            }
        }

        if (hoveredCard >= 0 && !keyboardChanged && mouseMoved)
        {
            _menuSelection = hoveredCard;
        }

        _selectedPlayerModel = PlayerModelInfo.All[_menuSelection];
        _uiAnim.UpdateCardLifts(dt, _menuSelection, count);

        if (_menuSelection != previousSelection)
        {
            MenuAudio.PlayMove();
        }

        Rectangle confirmButton = GetModelSelectConfirmButtonBounds();
        Rectangle backButton = GetModelSelectBackButtonBounds();

        if (WasLeftMousePressed(mouse))
        {
            if (confirmButton.Contains(mousePosition))
            {
                _uiAnim.TriggerConfirmPulse(confirmButton);
                ConfirmModelSelectAndStartMatch();
                return;
            }

            if (backButton.Contains(mousePosition))
            {
                MenuAudio.PlayBack();
                OpenMenuPage(MenuPage.TeamSelect);
                return;
            }

            if (hoveredCard >= 0)
            {
                if (hoveredCard == previousSelection)
                {
                    int lift = (int)MathF.Round(_uiAnim.GetCardLift(hoveredCard));
                    _uiAnim.TriggerConfirmPulse(GetModelSelectCardBounds(hoveredCard, lift));
                    ConfirmModelSelectAndStartMatch();
                    return;
                }

                _menuSelection = hoveredCard;
                _selectedPlayerModel = PlayerModelInfo.All[_menuSelection];
                MenuAudio.PlayMove();
                return;
            }
        }

        if (WasPressed(keyboard, Keys.Enter))
        {
            _uiAnim.TriggerConfirmPulse(confirmButton);
            ConfirmModelSelectAndStartMatch();
            return;
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.TeamSelect);
        }
    }

    private void StartMatch(TeamColor team)
    {
        FinishPlayerNameEditing();
        _world.StartGame(
            GameSessionType.SinglePlayer,
            team,
            _playerName,
            _selectedMapStyle,
            difficulty: _difficulty,
            playerModel: _selectedPlayerModel);
        _uiAnim.ResetResources(_world.Controlled.Iron, _world.Controlled.Gold, _world.Controlled.Diamond);
        _uiAnim.ResetBedwarsHp(1f);
        _pauseCursorInitialized = false;
        _spectatorPromptHidden = false;
        _freeCamera = false;
        ApplyMusicVolume();
    }

    private void StartTutorial()
    {
        FinishPlayerNameEditing();
        _world.StartGame(
            GameSessionType.Tutorial,
            TeamColor.Red,
            _playerName,
            MapStyle.Meadow,
            difficulty: GameDifficulty.Easy);
        _tutorialStep = TutorialStep.ReachGenerator;
        _tutorialBeaconCount = _world.Beacons.Count(b => b.Team == TeamColor.Red);
        _tutorialStepFlashTimer = 0f;
        _spectatorPromptHidden = false;
        _freeCamera = false;
        ApplyMusicVolume();
    }

    private void UpdateTutorial(GameTime gameTime, KeyboardState keyboard)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_tutorialStepFlashTimer > 0f)
        {
            _tutorialStepFlashTimer = Math.Max(0f, _tutorialStepFlashTimer - dt);
        }

        Player player = _world.Controlled;
        bool advance = false;
        switch (_tutorialStep)
        {
            case TutorialStep.ReachGenerator:
                advance = Vector2.DistanceSquared(player.Position, _world.BaseGenerators[player.Team]) <= 110f * 110f &&
                          player.Iron >= 3;
                break;
            case TutorialStep.BuyBlocks:
                advance = player.Blocks > 0;
                break;
            case TutorialStep.PlaceBridge:
                advance = _world.Pieces.Count(piece => piece.IsPlaced && piece.Team == player.Team) >= 5;
                break;
            case TutorialStep.BuySword:
                advance = player.SwordLevel >= 1;
                break;
            case TutorialStep.DefeatDummy:
                advance = _world.TrainingDummy != null && !_world.TrainingDummy.Alive;
                break;
            case TutorialStep.BuyDisguise:
                advance = player.DisguiseTeam >= 0 && player.IsDisguised;
                break;
            case TutorialStep.BuySpyDetector:
                advance = player.SpyDetectorUses > 0;
                break;
            case TutorialStep.DetectSpy:
                advance = _world.TrainingSpy != null && _world.TrainingSpy.CannotHide;
                break;
            case TutorialStep.BuyBeaconKit:
                advance = player.BeaconKits > 0;
                break;
            case TutorialStep.DeployBeacon:
                advance = _world.Beacons.Count(beacon => beacon.Team == player.Team) > _tutorialBeaconCount;
                break;
            case TutorialStep.SetRespawn:
                advance = player.RespawnBeaconId >= 0;
                break;
            case TutorialStep.DestroyTrainingBed:
                advance = _world.TrainingBedDestroyed;
                break;
            case TutorialStep.Complete:
                if (WasPressed(keyboard, Keys.Enter))
                {
                    ReturnToMainMenu();
                }
                return;
        }

        if (advance)
        {
            _tutorialStep = (TutorialStep)((int)_tutorialStep + 1);
            _tutorialStepFlashTimer = 1.8f;
            MenuAudio.PlayConfirm();
        }
    }

    private string GetTutorialObjective()
    {
        return _tutorialStep switch
        {
            TutorialStep.ReachGenerator => "前往基地资源点，收集至少 3 个铁。",
            TutorialStep.BuyBlocks => "靠近基地商店，使用 6 铁购买 32 个方块。",
            TutorialStep.PlaceBridge => "按 F 放置至少 5 个方块，搭桥抵达右侧训练平台。",
            TutorialStep.BuySword => "收集 10 铁，在商店购买石剑 Lv1。",
            TutorialStep.DefeatDummy => "使用石剑击败训练平台上的假人。",
            TutorialStep.BuyDisguise => "收集 10 金，在商店购买任意敌方队伍伪装。",
            TutorialStep.BuySpyDetector => "收集 8 金，在商店购买间谍识破器。",
            TutorialStep.DetectSpy => "切换到识破器，攻击伪装成红队的训练间谍。",
            TutorialStep.BuyBeaconKit => "继续收集 6 铁，并购买一个信标工具包。",
            TutorialStep.DeployBeacon => "按 B 在安全位置部署信标，等待它激活。",
            TutorialStep.SetRespawn => "靠近信标按 E，在信标界面设置重生点。",
            TutorialStep.DestroyTrainingBed => "用剑摧毁训练平台上的敌方床。",
            TutorialStep.Complete => "教程完成：击败敌方队伍，按回车返回主菜单。",
            _ => string.Empty
        };
    }

    private string GetTutorialHint()
    {
        return _tutorialStep switch
        {
            TutorialStep.ReachGenerator => "资源点在基地下方，站在两格资源平台内会自动获得资源。",
            TutorialStep.BuyBlocks => "靠近商店按 E 打开界面，也可以直接用鼠标点击商品。",
            TutorialStep.PlaceBridge => "可以长按 F 连续铺设方块，按空格挥剑可以拆开自己放错的方块。",
            TutorialStep.BuySword => "石剑能提高攻击伤害，购买后会自动装备剑特效。",
            TutorialStep.DefeatDummy => "靠近假人后按空格或鼠标左键连续攻击。",
            TutorialStep.BuyDisguise => "伪装会让你显示为敌方颜色，并免疫该队伍的伤害。",
            TutorialStep.BuySpyDetector => "识破器不造成伤害，只能用来检查显示为队友的目标。",
            TutorialStep.DetectSpy => "按 2 手持识破器，靠近训练间谍后按空格或鼠标左键。",
            TutorialStep.BuyBeaconKit => "重新站回基地资源点补充铁，然后到商店第二项购买信标工具包。",
            TutorialStep.DeployBeacon => "信标部署需要 3 秒，激活后会生成醒目光柱。",
            TutorialStep.SetRespawn => "信标界面第一项就是设置重生点。",
            TutorialStep.DestroyTrainingBed => "床被摧毁后敌方不能重生，全部成员被淘汰即可获胜。",
            TutorialStep.Complete => "胜利条件：摧毁敌床并淘汰全队，或在最终决战中成为最后一队。",
            _ => string.Empty
        };
    }

    private void SelectMap(MapStyle mapStyle)
    {
        _selectedMapStyle = mapStyle;
        OpenMenuPage(MenuPage.DifficultySelect);
    }

    private void SelectDifficulty(GameDifficulty difficulty)
    {
        _difficulty = difficulty;
        OpenMenuPage(MenuPage.TeamSelect);
    }

    private void ReturnToMainMenu()
    {
        StopLanSession();
        _campaignRaid.Stop();
        _campaignPauseOpen = false;
        _campaignBackpackOpen = false;
        _campaignMapOverlayOpen = false;
        _campaignTaskOverlayOpen = false;
        _world.ReturnToMenu();
        _freeCamera = false;
        _spectatorPromptHidden = false;
        _selectedCampaign = null;
        OpenMenuPage(MenuPage.Root);
        _currentMusicIndex = -1;
        MediaPlayer.IsRepeating = false;
        PlayMenuMusic();
        ApplyMusicVolume();
    }

    private void ToggleMute()
    {
        _musicVolume = _musicVolume > 0f ? 0f : 0.4f;
        ApplyMusicVolume();
    }

    private void ToggleMenuSoundMute()
    {
        SetMenuSoundVolume(_menuSoundVolume > 0f ? 0f : 0.6f);
    }

    private void SetMenuSoundVolume(float value, bool playSound = true)
    {
        _menuSoundVolume = MathHelper.Clamp(value, 0f, 1f);
        MenuAudio.Volume = _menuSoundVolume;
        if (playSound)
        {
            MenuAudio.PlayMove();
        }
    }

    private void SetHudOpacity(float value, bool playSound = true)
    {
        _hudOpacity = MathHelper.Clamp(value, 0.25f, 1f);
        if (playSound)
        {
            MenuAudio.PlayMove();
        }
    }

    private bool UpdateSettingsHover(Point mousePosition, bool pauseMenu, ref int selection)
    {
        Rectangle musicSlider = GetSettingsSliderBounds(0, pauseMenu);
        Rectangle menuSoundSlider = GetSettingsSliderBounds(1, pauseMenu);
        Rectangle hudOpacitySlider = GetSettingsSliderBounds(2, pauseMenu);
        Rectangle playerNameBox = pauseMenu
            ? GetPausePlayerNameBoxBounds()
            : GetPlayerNameBoxBounds();

        bool mouseOnPlayerNameBox = playerNameBox.Contains(mousePosition);
        if (musicSlider.Contains(mousePosition))
        {
            selection = 0;
        }
        else if (menuSoundSlider.Contains(mousePosition))
        {
            selection = 1;
        }
        else if (hudOpacitySlider.Contains(mousePosition))
        {
            selection = 2;
        }
        else if (mouseOnPlayerNameBox)
        {
            selection = 3;
        }

        return mouseOnPlayerNameBox;
    }

    private bool UpdateSettingsInputs(
        KeyboardState keyboard,
        MouseState mouse,
        int selection,
        bool pauseMenu)
    {
        if (selection == 0)
        {
            if (WasPressed(keyboard, Keys.A) || WasPressed(keyboard, Keys.Left))
            {
                _musicVolume = MathHelper.Clamp(_musicVolume - 0.1f, 0f, 1f);
                ApplyMusicVolume();
                MenuAudio.PlayMove();
            }
            else if (WasPressed(keyboard, Keys.D) || WasPressed(keyboard, Keys.Right))
            {
                _musicVolume = MathHelper.Clamp(_musicVolume + 0.1f, 0f, 1f);
                ApplyMusicVolume();
                MenuAudio.PlayMove();
            }
        }
        else if (selection == 1)
        {
            if (WasPressed(keyboard, Keys.A) || WasPressed(keyboard, Keys.Left))
            {
                SetMenuSoundVolume(_menuSoundVolume - 0.1f);
            }
            else if (WasPressed(keyboard, Keys.D) || WasPressed(keyboard, Keys.Right))
            {
                SetMenuSoundVolume(_menuSoundVolume + 0.1f);
            }
        }
        else if (selection == 2)
        {
            if (WasPressed(keyboard, Keys.A) || WasPressed(keyboard, Keys.Left))
            {
                SetHudOpacity(_hudOpacity - 0.1f);
            }
            else if (WasPressed(keyboard, Keys.D) || WasPressed(keyboard, Keys.Right))
            {
                SetHudOpacity(_hudOpacity + 0.1f);
            }
        }
        else if (selection == 4)
        {
            if (WasPressed(keyboard, Keys.A) || WasPressed(keyboard, Keys.Left))
            {
                SetMenuBackgroundEnabled(false);
            }
            else if (WasPressed(keyboard, Keys.D) || WasPressed(keyboard, Keys.Right))
            {
                SetMenuBackgroundEnabled(true);
            }
        }

        return UpdateSettingsSliderDrag(mouse, pauseMenu);
    }

    private bool UpdateSettingsSliderDrag(MouseState mouse, bool pauseMenu)
    {
        if (_draggingSettingsSlider >= 0)
        {
            if (mouse.LeftButton == ButtonState.Released)
            {
                _draggingSettingsSlider = -1;
                return false;
            }

            ApplySettingsSliderFromMouse(_draggingSettingsSlider, mouse, pauseMenu, false);
            return true;
        }

        if (!WasLeftMousePressed(mouse))
        {
            return false;
        }

        Point position = new(mouse.X, mouse.Y);
        for (int slider = 0; slider < 3; slider++)
        {
            Rectangle bounds = GetSettingsSliderBounds(slider, pauseMenu);
            Rectangle hitArea = bounds;
            hitArea.Inflate(0, 8);
            if (hitArea.Contains(position))
            {
                _draggingSettingsSlider = slider;
                ApplySettingsSliderFromMouse(slider, mouse, pauseMenu, true);
                return true;
            }
        }

        return false;
    }

    private void ApplySettingsSliderFromMouse(
        int slider,
        MouseState mouse,
        bool pauseMenu,
        bool playSound)
    {
        Rectangle bounds = GetSettingsSliderBounds(slider, pauseMenu);
        float value = MathHelper.Clamp(
            (mouse.X - bounds.X) / (float)bounds.Width,
            0f,
            1f);
        if (slider == 0)
        {
            _musicVolume = value;
            ApplyMusicVolume();
            if (playSound)
            {
                MenuAudio.PlayMove();
            }
        }
        else if (slider == 1)
        {
            SetMenuSoundVolume(value, playSound);
        }
        else
        {
            SetHudOpacity(value, playSound);
        }
    }

    private static Rectangle GetSettingsSliderBounds(int slider, bool pauseMenu)
    {
        if (pauseMenu)
        {
            return slider switch
            {
                0 => GetPauseMusicSliderBounds(),
                1 => GetPauseMenuSoundSliderBounds(),
                _ => GetPauseHudOpacitySliderBounds()
            };
        }

        return slider switch
        {
            0 => GetMusicSliderBounds(),
            1 => GetMenuSoundSliderBounds(),
            _ => GetHudOpacitySliderBounds()
        };
    }

    private void DrawSettingsSlider(Rectangle bounds, float value, Color fillColor)
    {
        float clamped = MathHelper.Clamp(value, 0f, 1f);
        _spriteBatch.Draw(_pixel, bounds, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.92f));
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), UiTheme.WithAlpha(UiTheme.Border, 0.75f));
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), UiTheme.WithAlpha(UiTheme.Border, 0.75f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(bounds.X, bounds.Y + 1, (int)(bounds.Width * clamped), Math.Max(1, bounds.Height - 2)),
            fillColor);
        int thumbX = bounds.X + (int)(bounds.Width * clamped);
        thumbX = Math.Clamp(thumbX, bounds.X + 4, bounds.Right - 4);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(thumbX - 7, bounds.Y - 5, 14, bounds.Height + 10),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.92f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(thumbX - 5, bounds.Y - 3, 10, bounds.Height + 6),
            UiTheme.BoneWhite);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(thumbX - 2, bounds.Y, 4, bounds.Height),
            fillColor);
    }

    private void ToggleMenuBackground()
    {
        SetMenuBackgroundEnabled(!_menuBackgroundEnabled);
    }

    private void SelectRandomMenuBackground()
    {
        if (_menuBackgrounds.Count == 0)
        {
            _menuBackground = null;
            return;
        }

        _menuBackgroundFade = 0f;
        if (_menuBackgrounds.Count == 1)
        {
            _menuBackground = _menuBackgrounds[0];
            return;
        }

        var alternatives = _menuBackgrounds.Where(texture => texture != _menuBackground).ToList();
        _menuBackground = alternatives[Random.Shared.Next(alternatives.Count)];
    }

    private void SetMenuBackgroundEnabled(bool enabled)
    {
        _menuBackgroundEnabled = enabled;
        if (enabled)
        {
            _menuBackgroundFade = 0f;
        }
        MenuAudio.PlayMove();
    }

    private void ToggleDifficulty()
    {
        if (_lanClient)
        {
            return;
        }

        SetDifficulty(_difficulty == GameDifficulty.Easy
            ? GameDifficulty.Hard
            : GameDifficulty.Easy);
    }

    private void SetDifficulty(GameDifficulty difficulty)
    {
        if (_lanClient)
        {
            return;
        }

        _difficulty = difficulty;
    }

    private void StartPlayerNameEditing()
    {
        _isEditingPlayerName = true;
        _menuBlinkTimer = 0f;
        if (_world.Ui == UiMode.Pause)
        {
            ShowPauseStatus("正在编辑玩家名称，回车确认");
        }
        else
        {
            ShowMenuStatus("正在编辑玩家名称，回车确认");
        }
    }

    private void FinishPlayerNameEditing()
    {
        _playerName = string.IsNullOrWhiteSpace(_playerName)
            ? "玩家"
            : _playerName.Trim();
        if (_playerName.Length > 16)
        {
            _playerName = _playerName[..16];
        }
        _isEditingPlayerName = false;
        if (_world.Mode == GameMode.Playing && _world.Ui == UiMode.Pause)
        {
            _world.Controlled.Name = _playerName;
            ShowPauseStatus("玩家名称已保存：" + _playerName);
        }
        else
        {
            ShowMenuStatus("玩家名称已保存：" + _playerName);
        }
    }

    private void ShowPauseStatus(string message)
    {
        _pauseStatus = message;
        _pauseStatusTimer = 2.8f;
    }

    private void ApplyMusicVolume()
    {
        try
        {
            if (MediaPlayer.State != MediaState.Stopped)
            {
                MediaPlayer.Volume = _musicVolume;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Game1] Failed to apply music volume: {ex.Message}");
        }
    }

    private void ShowMenuStatus(string message)
    {
        _menuStatus = message;
        _menuStatusTimer = 2.8f;
    }

    private void DrawPauseMenu()
    {
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), UiTheme.WithAlpha(UiTheme.VoidBlack, 0.78f));
        Rectangle panel = UiAnimator.ScaleRectCentered(new Rectangle(390, 60, 500, 620), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.96f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 18, panel.Y + 10, panel.Width - 36, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.65f));
        string title = _pausePage == PausePage.Root ? "游戏暂停" : "暂停设置";
        _font.DrawFitted(_spriteBatch, title, new Vector2(panel.Center.X, panel.Y + 40), panel.Width - 48, 2.0f, UiTheme.BoneWhite, true, true);
        _font.DrawFitted(
            _spriteBatch,
            MapTheme.Name(_world.SelectedMapStyle) + " · " + TeamPalette.Name(_world.SelectedPlayerTeam) +
            " · 难度：" + DifficultyInfo.Name(_world.Difficulty),
            new Vector2(panel.Center.X, panel.Y + 84),
            panel.Width - 48,
            0.95f,
            UiTheme.TextMuted,
            true,
            true);

        if (_pausePage == PausePage.Settings)
        {
            _font.Draw(_spriteBatch, "音乐音量", new Vector2(panel.X + 80, panel.Y + 118), 0.92f, UiTheme.TextMuted, false, true);
            Rectangle slider = GetPauseMusicSliderBounds();
            DrawSettingsSlider(slider, _musicVolume, UiTheme.Green);

            _font.Draw(_spriteBatch, "菜单音效", new Vector2(panel.X + 80, panel.Y + 172), 0.92f, UiTheme.TextMuted, false, true);
            Rectangle menuSoundSlider = GetPauseMenuSoundSliderBounds();
            DrawSettingsSlider(menuSoundSlider, _menuSoundVolume, UiTheme.SoulCyan);

            _font.Draw(_spriteBatch, "界面透明度", new Vector2(panel.X + 80, panel.Y + 226), 0.92f, UiTheme.TextMuted, false, true);
            Rectangle hudOpacitySlider = GetPauseHudOpacitySliderBounds();
            DrawSettingsSlider(hudOpacitySlider, _hudOpacity, UiTheme.TarnishedGold);

            _font.Draw(_spriteBatch, "玩家名称", new Vector2(panel.X + 80, panel.Y + 280), 0.92f, UiTheme.TextMuted, false, true);
            Rectangle nameBox = GetPausePlayerNameBoxBounds();
            Color border = _isEditingPlayerName ? UiTheme.SoulCyan : UiTheme.Border;
            _spriteBatch.Draw(_pixel, nameBox, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.94f));
            _spriteBatch.Draw(_pixel, new Rectangle(nameBox.X, nameBox.Y, nameBox.Width, 2), border);
            _spriteBatch.Draw(_pixel, new Rectangle(nameBox.X, nameBox.Bottom - 2, nameBox.Width, 2), border);
            _spriteBatch.Draw(_pixel, new Rectangle(nameBox.X, nameBox.Y, 2, nameBox.Height), border);
            _spriteBatch.Draw(_pixel, new Rectangle(nameBox.Right - 2, nameBox.Y, 2, nameBox.Height), border);
            string displayedName = _playerName;
            if (_isEditingPlayerName && (int)(_menuBlinkTimer * 2f) % 2 == 0)
            {
                displayedName += "|";
            }
            string fittedName = _font.FitTailToWidth(displayedName, nameBox.Width - 24, 0.96f);
            _font.DrawInBox(_spriteBatch, fittedName, nameBox, 0.96f, UiTheme.BoneWhite, TextAlign.Left, paddingX: 12f, shadow: false, ellipsis: false);
        }

        List<MenuItem> items = GetPauseItems();
        for (int i = 0; i < items.Count; i++)
        {
            Rectangle bounds = GetPauseItemBounds(_pausePage, i);
            bool selected = i == _pauseSelection;
            Color accent = _pausePage == PausePage.Settings
                ? i switch
                {
                    0 => UiTheme.Green,
                    1 => UiTheme.SoulCyan,
                    _ => UiTheme.TarnishedGold
                }
                : GetMenuAccent(i);
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, selected, 0.96f);
            if (selected)
            {
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(bounds.X + 6, bounds.Y + 6, 3, Math.Max(4, bounds.Height - 12)),
                    accent);
            }
            _font.DrawInBox(_spriteBatch, items[i].Label, bounds, selected ? 1.18f : 1.06f, selected ? UiTheme.BoneWhite : UiTheme.TextMuted, TextAlign.Center, paddingX: 20f, shadow: true);
        }

        Color pauseCursorAccent = _pausePage == PausePage.Settings
            ? _pauseSelection switch
            {
                0 => UiTheme.Green,
                1 => UiTheme.SoulCyan,
                _ => UiTheme.TarnishedGold
            }
            : GetMenuAccent(_pauseSelection);
        DrawSlidingSelectionCursor(pauseCursorAccent, 0.96f);

        string footer = _pausePage == PausePage.Root
            ? "W / S 选择   回车确认   ESC 继续游戏"
            : "W / S 选择   A / D 调整   ESC 返回";
        _font.DrawFitted(_spriteBatch, footer, new Vector2(panel.Center.X, panel.Bottom - 34), panel.Width - 36, 0.88f, UiTheme.TextMuted, true, true);

        if (_pauseStatusTimer > 0f)
        {
            float alpha = MathHelper.Clamp(_pauseStatusTimer, 0f, 1f);
            _font.DrawFitted(_spriteBatch, _pauseStatus, new Vector2(panel.Center.X, panel.Bottom - 14), panel.Width - 36, 0.84f, UiTheme.WithAlpha(UiTheme.SoulCyan, alpha), true, true);
        }

        DrawConfirmPulseOverlay();
    }

    private void DrawLanLobby()
    {
        GraphicsDevice.Clear(UiTheme.VoidBlack);
        _font.Draw(_spriteBatch, "局域网等待房间", new Vector2(ScreenWidth / 2f, 48f), 2.2f, UiTheme.BoneWhite, true, true);
        _font.Draw(
            _spriteBatch,
            _lanHost ? "主机端口 25565" : "已连接到主机",
            new Vector2(ScreenWidth / 2f, 90f),
            1.0f,
            UiTheme.SoulCyan,
            true,
            true);

        Rectangle controlsPanel = UiAnimator.ScaleRectCentered(new Rectangle(150, 126, 520, 526), _uiAnim.ModalScale);
        Rectangle playersPanel = UiAnimator.ScaleRectCentered(new Rectangle(700, 126, 430, 526), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, controlsPanel, 0.96f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, playersPanel, 0.96f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(controlsPanel.X + 18, controlsPanel.Y + 10, controlsPanel.Width - 36, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.6f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(playersPanel.X + 18, playersPanel.Y + 10, playersPanel.Width - 36, 2),
            UiTheme.WithAlpha(UiTheme.SoulCyan, 0.6f));

        // Personal character model preview strip inside controlsPanel
        Rectangle localPreviewBox = new(controlsPanel.X + 24, controlsPanel.Y + 22, controlsPanel.Width - 48, 66);
        Color localTeamColor = TeamPalette.Color(_localLobbyTeam);
        _spriteBatch.Draw(_pixel, localPreviewBox, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
        DrawMenuRectBorder(localPreviewBox, UiTheme.WithAlpha(localTeamColor, 0.65f), 1);

        int localBobY = (int)MathF.Round(MathF.Sin(_uiAnim.UiTime * 3.6f) * 2.2f);
        Rectangle localSpriteBox = new(localPreviewBox.X + 10, localPreviewBox.Y + 7 + localBobY, 52, 52);
        _spriteBatch.Draw(
            _glow,
            new Rectangle(localSpriteBox.X - 6, localSpriteBox.Y - 6, localSpriteBox.Width + 12, localSpriteBox.Height + 12),
            UiTheme.WithAlpha(localTeamColor, 0.34f));
        Texture2D? localModelSprite = _uiSkin.GetPlayerModelSprite(_selectedPlayerModel);
        if (localModelSprite != null)
        {
            _uiSkin.DrawIconFit(_spriteBatch, localModelSprite, localSpriteBox, Color.White);
        }
        else
        {
            _spriteBatch.Draw(_pixel, localSpriteBox, UiTheme.WithAlpha(localTeamColor, 0.5f));
        }

        _font.DrawFitted(
            _spriteBatch,
            _playerName + " · " + PlayerModelInfo.Name(_selectedPlayerModel),
            new Vector2(localPreviewBox.X + 74, localPreviewBox.Y + 12),
            localPreviewBox.Width - 86,
            1.02f,
            UiTheme.BoneWhite,
            false,
            true);
        _font.DrawFitted(
            _spriteBatch,
            PlayerModelInfo.Title(_selectedPlayerModel) + "  |  [Q/E] 切换角色模型",
            new Vector2(localPreviewBox.X + 74, localPreviewBox.Y + 39),
            localPreviewBox.Width - 86,
            0.78f,
            UiTheme.TarnishedGold,
            false,
            true);

        List<MenuItem> items = GetLobbyItems();
        for (int i = 0; i < items.Count; i++)
        {
            Rectangle bounds = GetLobbyItemBounds(i);
            bool selected = i == _lobbySelection;
            Color accent = TeamPalette.Color(_localLobbyTeam);
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, selected, 0.96f);
            if (selected)
            {
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(bounds.X + 6, bounds.Y + 6, 3, Math.Max(4, bounds.Height - 12)),
                    accent);
            }
            _font.DrawInBox(_spriteBatch, items[i].Label, bounds, selected ? 1.18f : 1.06f, selected ? UiTheme.BoneWhite : UiTheme.TextMuted, TextAlign.Center, paddingX: 20f, shadow: true);
        }

        _font.Draw(_spriteBatch, "玩家与 AI 配置", new Vector2(playersPanel.Center.X, playersPanel.Y + 28), 1.25f, UiTheme.TarnishedGold, true, true);
        for (int i = 0; i < TeamPalette.All.Length; i++)
        {
            TeamColor team = TeamPalette.All[i];
            List<LobbyPlayerMessage> humans = _lobbyPlayers.Values.Where(player => player.Team == team).ToList();
            int aiCount = Math.Max(0, 4 - humans.Count);
            int y = playersPanel.Y + 72 + i * 108;
            Color color = TeamPalette.Color(team);
            _font.Draw(_spriteBatch, TeamPalette.Name(team), new Vector2(playersPanel.X + 22, y), 1.1f, color, false, true);
            DrawTextRightAligned("AI " + aiCount + " 人", playersPanel.Right - 22, y + 2, 0.9f, aiCount > 0 ? UiTheme.TextMuted : UiTheme.SoulCyan, true);

            if (humans.Count == 0)
            {
                _font.Draw(_spriteBatch, "暂无玩家", new Vector2(playersPanel.X + 22, y + 34), 0.85f, UiTheme.TextMuted, false, true);
            }
            else
            {
                int shown = Math.Min(2, humans.Count);
                for (int h = 0; h < shown; h++)
                {
                    LobbyPlayerMessage p = humans[h];
                    int rowY = y + 28 + h * 34;
                    Rectangle iconRect = new(playersPanel.X + 22, rowY, 28, 28);
                    _spriteBatch.Draw(_pixel, iconRect, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
                    DrawMenuRectBorder(iconRect, UiTheme.WithAlpha(color, 0.55f), 1);
                    Texture2D? sprite = _uiSkin.GetPlayerModelSprite(p.Model);
                    if (sprite != null)
                    {
                        _uiSkin.DrawIconFit(_spriteBatch, sprite, new Rectangle(iconRect.X + 2, iconRect.Y + 2, iconRect.Width - 4, iconRect.Height - 4), Color.White);
                    }
                    Rectangle nameRect = new(iconRect.Right + 10, rowY, Math.Max(60, playersPanel.Right - iconRect.Right - 64), 28);
                    _font.DrawInBox(
                        _spriteBatch,
                        p.Name + " · " + PlayerModelInfo.Name(p.Model),
                        nameRect,
                        0.82f,
                        UiTheme.BoneWhite,
                        TextAlign.Left,
                        paddingX: 0f,
                        shadow: true);
                }

                if (humans.Count > 2)
                {
                    DrawTextRightAligned(
                        "+" + (humans.Count - 2),
                        playersPanel.Right - 22,
                        y + 34,
                        0.82f,
                        UiTheme.TarnishedGold,
                        true);
                }
            }
        }

        string footer = _lanHost
            ? "W/S 选择   A/D 修改   [Q/E] 切换角色模型   Enter 确认   ESC 返回"
            : "W/S 选择   A/D 更换队伍   [Q/E] 切换角色模型   ESC 返回";
        _font.DrawFitted(_spriteBatch, footer, new Vector2(ScreenWidth / 2f, 676f), ScreenWidth - 64, 0.88f, UiTheme.TextMuted, true, true);
    }

    private void DrawMenuBackdrop()
    {
        Color sky = MapTheme.Sky(_selectedMapStyle);
        Color island = MapTheme.Island(_selectedMapStyle);
        Color mid = MapTheme.Mid(_selectedMapStyle);
        Color accent = MapTheme.MidAccent(_selectedMapStyle);

        const int bands = 20;
        for (int i = 0; i < bands; i++)
        {
            float t = i / (bands - 1f);
            Color band = Color.Lerp(
                UiTheme.Mix(sky, UiTheme.Background, 0.28f),
                UiTheme.Background,
                t);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(0, i * ScreenHeight / bands, ScreenWidth, ScreenHeight / bands + 1),
                band);
        }

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 402, ScreenWidth, 2),
            new Color(accent.R, accent.G, accent.B, (byte)42));
        _spriteBatch.Draw(_pixel, new Rectangle(-80, 488, 390, 92), island * 0.32f);
        _spriteBatch.Draw(_pixel, new Rectangle(1020, 456, 360, 112), island * 0.28f);
        _spriteBatch.Draw(_pixel, new Rectangle(430, 536, 420, 84), island * 0.22f);
        _spriteBatch.Draw(_pixel, new Rectangle(510, 500, 260, 52), mid * 0.26f);
        _spriteBatch.Draw(_pixel, new Rectangle(570, 484, 140, 28), accent * 0.34f);
        for (int i = 0; i < 16; i++)
        {
            float x = (i * 211f + _menuAnimationTime * (6f + i % 3 * 2f)) % ScreenWidth;
            float y = (i * 109f + MathF.Sin(_menuAnimationTime * 0.2f + i) * 16f) % ScreenHeight;
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)x, (int)y, 2, 2),
                new Color(accent.R, accent.G, accent.B, (byte)24));
        }
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), UiTheme.WithAlpha(UiTheme.VoidBlack, 0.48f));
        _spriteBatch.Draw(_pixel, new Rectangle(0, 34, ScreenWidth, 138), UiTheme.WithAlpha(UiTheme.VoidBlack, 0.56f));
        _spriteBatch.Draw(_pixel, new Rectangle(0, 170, ScreenWidth, 2), UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.22f));
    }

    private void DrawMenuImageBackdrop(Texture2D texture)
    {
        float coverScale = Math.Max(
            ScreenWidth / (float)texture.Width,
            ScreenHeight / (float)texture.Height);
        float kenBurns = 1.00f + 0.02f * (1f + MathF.Sin(_uiAnim.UiTime * 0.35f));
        float scale = coverScale * 1.05f * kenBurns;
        int width = (int)Math.Ceiling(texture.Width * scale);
        int height = (int)Math.Ceiling(texture.Height * scale);
        float driftX = MathF.Sin(_menuAnimationTime * 0.10f) * 14f;
        float driftY = MathF.Cos(_menuAnimationTime * 0.08f) * 8f;
        Rectangle destination = new(
            (ScreenWidth - width) / 2 + (int)MathF.Round(driftX + _menuBackgroundParallax.X),
            (ScreenHeight - height) / 2 + (int)MathF.Round(driftY + _menuBackgroundParallax.Y),
            width,
            height);
        float fade = 1f - (1f - MathHelper.Clamp(_menuBackgroundFade, 0f, 1f)) *
            (1f - MathHelper.Clamp(_menuBackgroundFade, 0f, 1f));
        _spriteBatch.Draw(texture, destination, Color.White * fade);

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.42f + MathF.Sin(_menuAnimationTime * 0.22f) * 0.02f));
        for (int i = 0; i < 24; i++)
        {
            float x = (i * 173f + _menuAnimationTime * (7f + i % 4 * 2f)) % ScreenWidth;
            float y = (i * 97f + MathF.Sin(_menuAnimationTime * 0.24f + i) * 18f) % ScreenHeight;
            int size = 1 + i % 2;
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)x, (int)y, size, size),
                UiTheme.WithAlpha(UiTheme.SoulCyan, 0.16f * fade));
        }
        _spriteBatch.Draw(_pixel, new Rectangle(0, 34, ScreenWidth, 138), UiTheme.WithAlpha(UiTheme.VoidBlack, 0.64f));
        _spriteBatch.Draw(_pixel, new Rectangle(0, 170, ScreenWidth, 2), UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.26f));
    }

    private void DrawMainMenu()
    {
        GraphicsDevice.Clear(UiTheme.VoidBlack);
        if (_menuBackgroundEnabled && _menuBackground != null)
        {
            DrawMenuImageBackdrop(_menuBackground);
        }
        else
        {
            DrawMenuBackdrop();
        }
        _uiAnim.DrawMenuAtmosphereParticles(_spriteBatch, _pixel, ScreenWidth, ScreenHeight, _menuBackgroundParallax, 0.95f);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, 4), UiTheme.VoidBlack);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 4, ScreenWidth, 2), UiTheme.TarnishedGold);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 6, ScreenWidth, 2), UiTheme.WithAlpha(UiTheme.CrimsonBlood, 0.85f));
        _spriteBatch.Draw(_pixel, new Rectangle(0, 8, ScreenWidth, 1), UiTheme.WithAlpha(UiTheme.SoulCyan, 0.45f));

        if (_menuPage == MenuPage.Root)
        {
            DrawRootMainMenu();
            return;
        }

        if (_menuPage == MenuPage.CampaignMenu)
        {
            DrawCampaignMainMenu();
            return;
        }

        if (_menuPage == MenuPage.ModelSelect)
        {
            DrawModelSelect();
            return;
        }

        if (_menuPage == MenuPage.CampaignWarehouse)
        {
            DrawCampaignWarehouse();
            return;
        }

        if (_menuPage == MenuPage.CampaignMerchants)
        {
            DrawCampaignMerchants();
            return;
        }

        if (_menuPage == MenuPage.CampaignTasks)
        {
            DrawCampaignTasks();
            return;
        }

        if (_menuPage == MenuPage.CampaignMapSelect)
        {
            DrawCampaignMapSelect();
            return;
        }

        if (_menuPage == MenuPage.CampaignFactionSelect)
        {
            DrawCampaignFactionSelect();
            return;
        }

        float titleGlow = UiAnimator.Pulse(_uiAnim.UiTime, 1.8f);
        _spriteBatch.Draw(
            _glow,
            new Rectangle(30, 52, 280, 96),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.08f + 0.08f * titleGlow));
        _font.Draw(_spriteBatch, "nextgenbedwars", new Vector2(64, 42), 0.92f, UiTheme.SoulCyan, false, true);
        _font.Draw(_spriteBatch, "次世起床", new Vector2(60, 66), 3.0f, UiTheme.BoneWhite, false, true);
        _font.Draw(_spriteBatch, "信标与间谍", new Vector2(64, 136), 1.2f, UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.82f + 0.18f * titleGlow), false, true);
        DrawTextRightAligned(
            "主菜单",
            ScreenWidth - 64,
            54,
            0.9f,
            UiTheme.TextMuted,
            true);

        bool useModalScale = _menuPage is MenuPage.Settings or MenuPage.Help;
        Rectangle menuPanel = useModalScale
            ? UiAnimator.ScaleRectCentered(new Rectangle(64, 184, 550, 440), _uiAnim.ModalScale)
            : new Rectangle(64, 184, 550, 440);
        Rectangle detailPanel = useModalScale
            ? UiAnimator.ScaleRectCentered(new Rectangle(640, 184, 576, 440), _uiAnim.ModalScale)
            : new Rectangle(640, 184, 576, 440);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, menuPanel, 0.96f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, detailPanel, 0.96f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(menuPanel.X + 18, menuPanel.Y + 10, menuPanel.Width - 36, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.65f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(detailPanel.X + 18, detailPanel.Y + 10, detailPanel.Width - 36, 2),
            UiTheme.WithAlpha(UiTheme.SoulCyan, 0.65f));

        string pageTitle = _menuPage switch
        {
            MenuPage.MapSelect => "选择地图",
            MenuPage.DifficultySelect => "选择难度",
            MenuPage.TeamSelect => "选择队伍",
            MenuPage.CampaignSelect => "单人战役",
            MenuPage.CampaignChapterSelect => "选择章节",
            MenuPage.Multiplayer => "多人联机",
            MenuPage.LanJoin => "加入局域网",
            MenuPage.Settings => "设置",
            MenuPage.Help => "操作说明",
            _ => "主菜单"
        };
        _font.Draw(_spriteBatch, pageTitle, new Vector2(92, 196), 1.45f, UiTheme.BoneWhite, false, true);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(92, 226, 96, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.8f));

        List<MenuItem> items = GetMenuItems();
        if (items.Count > 0)
        {
            _menuSelection = Math.Clamp(_menuSelection, 0, items.Count - 1);
            for (int i = 0; i < items.Count; i++)
            {
                Rectangle itemBounds = GetMenuItemBounds(i);
                bool selected = i == _menuSelection;
                Color accent = GetMenuAccent(i);
                _uiSkin.DrawMenuItem(_spriteBatch, _pixel, itemBounds, selected, 0.96f);
                if (selected)
                {
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(itemBounds.X + 6, itemBounds.Y + 6, 3, Math.Max(4, itemBounds.Height - 12)),
                        accent);
                }
                _font.DrawInBox(
                    _spriteBatch,
                    (i + 1).ToString("00"),
                    new Rectangle(itemBounds.X + 12, itemBounds.Y, 32, itemBounds.Height),
                    0.78f,
                    selected ? accent : UiTheme.TextMuted,
                    TextAlign.Left,
                    paddingX: 0f,
                    shadow: true);
                _font.DrawInBox(
                    _spriteBatch,
                    items[i].Label,
                    new Rectangle(itemBounds.X + 46, itemBounds.Y, itemBounds.Width - 80, itemBounds.Height),
                    selected ? 1.18f : 1.08f,
                    selected ? UiTheme.BoneWhite : UiTheme.TextMuted,
                    TextAlign.Left,
                    paddingX: 2f,
                    shadow: true);
                if (selected)
                {
                    _font.Draw(_spriteBatch, ">", new Vector2(itemBounds.Right - 22, itemBounds.Center.Y), 1.08f, accent, true, true);
                }
            }

            DrawSlidingSelectionCursor(GetMenuAccent(_menuSelection), 0.96f);

            MenuItem active = items[_menuSelection];
            Color activeAccent = GetMenuAccent(_menuSelection);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(detailPanel.X + 26, detailPanel.Y + 24, 4, 22),
                activeAccent);
            _font.Draw(
                _spriteBatch,
                "当前选项",
                new Vector2(detailPanel.X + 40, detailPanel.Y + 25),
                0.92f,
                UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                active.Label,
                new Vector2(detailPanel.X + 32, detailPanel.Y + 62),
                detailPanel.Width - 64,
                1.72f,
                activeAccent,
                false,
                true);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(detailPanel.X + 32, detailPanel.Y + 108, detailPanel.Width - 64, 2),
                UiTheme.WithAlpha(activeAccent, 0.45f));
            DrawWrappedText(active.Description, new Vector2(detailPanel.X + 32, detailPanel.Y + 122), detailPanel.Width - 64, 1.0f, UiTheme.BoneWhite, 3);

            if (_menuPage == MenuPage.MapSelect && _menuSelection < 4)
            {
                MapStyle previewStyle = (MapStyle)_menuSelection;
                Rectangle preview = new(detailPanel.X + 32, detailPanel.Y + 264, detailPanel.Width - 64, 108);
                _spriteBatch.Draw(_pixel, preview, MapTheme.Sky(previewStyle));
                _spriteBatch.Draw(_pixel, new Rectangle(preview.X + 18, preview.Y + 70, 116, 24), MapTheme.Island(previewStyle));
                _spriteBatch.Draw(_pixel, new Rectangle(preview.Right - 134, preview.Y + 70, 116, 24), MapTheme.Island(previewStyle));
                _spriteBatch.Draw(_pixel, new Rectangle(preview.Center.X - 52, preview.Y + 54, 104, 40), MapTheme.Mid(previewStyle));
                _spriteBatch.Draw(_pixel, new Rectangle(preview.Center.X - 20, preview.Y + 66, 40, 18), MapTheme.MidAccent(previewStyle));
                _spriteBatch.Draw(_pixel, new Rectangle(preview.X, preview.Y, preview.Width, 2), UiTheme.Border);
                _spriteBatch.Draw(_pixel, new Rectangle(preview.X, preview.Bottom - 2, preview.Width, 2), UiTheme.Border);
                _spriteBatch.Draw(_pixel, new Rectangle(preview.X, preview.Y, 2, preview.Height), UiTheme.Border);
                _spriteBatch.Draw(_pixel, new Rectangle(preview.Right - 2, preview.Y, 2, preview.Height), UiTheme.Border);
                _font.Draw(_spriteBatch, "地图预览", new Vector2(preview.X + 12, preview.Y + 10), 0.9f, UiTheme.BoneWhite, false, true);
            }
            else if (_menuPage == MenuPage.DifficultySelect && _menuSelection < 2)
            {
                Color difficultyColor = _menuSelection == 0
                    ? UiTheme.SoulCyan
                    : UiTheme.CrimsonBlood;
                _spriteBatch.Draw(_pixel, new Rectangle(detailPanel.X + 32, detailPanel.Y + 294, detailPanel.Width - 64, 8), difficultyColor);
                _font.Draw(_spriteBatch, "当前地图：" + MapTheme.Name(_selectedMapStyle), new Vector2(detailPanel.X + 32, detailPanel.Y + 322), 1.0f, difficultyColor, false, true);
            }
            else if (_menuPage == MenuPage.TeamSelect && _menuSelection < 4)
            {
                Color teamColor = TeamPalette.Color((TeamColor)_menuSelection);
                _spriteBatch.Draw(_pixel, new Rectangle(detailPanel.X + 32, detailPanel.Y + 294, detailPanel.Width - 64, 8), teamColor);
                _font.Draw(_spriteBatch, "当前地图：" + MapTheme.Name(_selectedMapStyle), new Vector2(detailPanel.X + 32, detailPanel.Y + 322), 1.0f, teamColor, false, true);
            }
            else if (_menuPage == MenuPage.LanJoin)
            {
                _font.Draw(_spriteBatch, "主机 IP 地址", new Vector2(detailPanel.X + 32, detailPanel.Y + 256), 0.98f, UiTheme.TextMuted, false, true);
                Rectangle addressBox = GetLanAddressBoxBounds();
                Color border = _isEditingLanAddress ? UiTheme.SoulCyan : UiTheme.Border;
                _spriteBatch.Draw(_pixel, addressBox, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.94f));
                _spriteBatch.Draw(_pixel, new Rectangle(addressBox.X, addressBox.Y, addressBox.Width, 2), border);
                _spriteBatch.Draw(_pixel, new Rectangle(addressBox.X, addressBox.Bottom - 2, addressBox.Width, 2), border);
                _spriteBatch.Draw(_pixel, new Rectangle(addressBox.X, addressBox.Y, 2, addressBox.Height), border);
                _spriteBatch.Draw(_pixel, new Rectangle(addressBox.Right - 2, addressBox.Y, 2, addressBox.Height), border);
                string displayAddress = _lanAddress;
                if (_isEditingLanAddress && (int)(_menuBlinkTimer * 2f) % 2 == 0)
                {
                    displayAddress += "|";
                }
                string fittedAddress = _font.FitTailToWidth(displayAddress, addressBox.Width - 28, 1.02f);
                _font.DrawInBox(_spriteBatch, fittedAddress, addressBox, 1.02f, UiTheme.BoneWhite, TextAlign.Left, paddingX: 14f, shadow: false, ellipsis: false);
                DrawWrappedText("本机作为主机时，其他电脑连接你的局域网 IPv4 地址", new Vector2(detailPanel.X + 32, detailPanel.Y + 336), detailPanel.Width - 64, 0.88f, UiTheme.TextMuted, 2);
                if (_lanConnecting)
                {
                    _font.Draw(_spriteBatch, "正在连接主机...", new Vector2(detailPanel.X + 32, detailPanel.Y + 382), 0.96f, UiTheme.SoulCyan, false, true);
                }
            }
            else if (_menuPage == MenuPage.Multiplayer)
            {
                _font.Draw(_spriteBatch, "局域网联机已启用", new Vector2(detailPanel.X + 32, detailPanel.Y + 260), 1.25f, UiTheme.SoulCyan, false, true);
                _font.DrawFitted(_spriteBatch, "主机创建房间并选择地图、难度和队伍", new Vector2(detailPanel.X + 32, detailPanel.Y + 302), detailPanel.Width - 64, 0.95f, UiTheme.BoneWhite, false, true);
                _font.DrawFitted(_spriteBatch, "客户端选择队伍后加入，空位由 AI 自动补齐", new Vector2(detailPanel.X + 32, detailPanel.Y + 336), detailPanel.Width - 64, 0.95f, UiTheme.TextMuted, false, true);
                _font.Draw(_spriteBatch, "默认端口 TCP 25565", new Vector2(detailPanel.X + 32, detailPanel.Y + 374), 0.92f, UiTheme.TarnishedGold, false, true);
            }
            else if (_menuPage == MenuPage.Settings)
            {
                _font.Draw(_spriteBatch, "音乐音量 " + MathF.Round(_musicVolume * 100f) + "%", new Vector2(detailPanel.X + 32, 412), 0.9f, UiTheme.Green, false, true);
                Rectangle musicSlider = GetMusicSliderBounds();
                DrawSettingsSlider(musicSlider, _musicVolume, UiTheme.Green);

                _font.Draw(_spriteBatch, "菜单音效 " + MathF.Round(_menuSoundVolume * 100f) + "%", new Vector2(detailPanel.X + 32, 462), 0.9f, UiTheme.SoulCyan, false, true);
                Rectangle menuSoundSlider = GetMenuSoundSliderBounds();
                DrawSettingsSlider(menuSoundSlider, _menuSoundVolume, UiTheme.SoulCyan);

                _font.Draw(_spriteBatch, "界面透明度 " + MathF.Round(_hudOpacity * 100f) + "%", new Vector2(detailPanel.X + 32, 512), 0.9f, UiTheme.TarnishedGold, false, true);
                Rectangle hudOpacitySlider = GetHudOpacitySliderBounds();
                DrawSettingsSlider(hudOpacitySlider, _hudOpacity, UiTheme.TarnishedGold);

                _font.Draw(_spriteBatch, "玩家名称", new Vector2(detailPanel.X + 32, 558), 0.88f, UiTheme.TextMuted, false, true);
                Rectangle nameBox = GetPlayerNameBoxBounds();
                Color nameBorder = _isEditingPlayerName ? UiTheme.SoulCyan : UiTheme.Border;
                _spriteBatch.Draw(_pixel, nameBox, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.94f));
                _spriteBatch.Draw(_pixel, new Rectangle(nameBox.X, nameBox.Y, nameBox.Width, 2), nameBorder);
                _spriteBatch.Draw(_pixel, new Rectangle(nameBox.X, nameBox.Bottom - 2, nameBox.Width, 2), nameBorder);
                _spriteBatch.Draw(_pixel, new Rectangle(nameBox.X, nameBox.Y, 2, nameBox.Height), nameBorder);
                _spriteBatch.Draw(_pixel, new Rectangle(nameBox.Right - 2, nameBox.Y, 2, nameBox.Height), nameBorder);
                string displayedName = _playerName;
                if (_isEditingPlayerName && (int)(_menuBlinkTimer * 2f) % 2 == 0)
                {
                    displayedName += "|";
                }
                string fittedName = _font.FitTailToWidth(displayedName, nameBox.Width - 28, 1.0f);
                _font.DrawInBox(_spriteBatch, fittedName, nameBox, 1.0f, UiTheme.BoneWhite, TextAlign.Left, paddingX: 14f, shadow: false, ellipsis: false);
            }
            else if (_menuPage == MenuPage.Help)
            {
                DrawWrappedText("战斗中按 ESC 返回主菜单前请确认当前对局进度", new Vector2(detailPanel.X + 32, detailPanel.Y + 312), detailPanel.Width - 64, 0.96f, UiTheme.TextMuted, 2);
            }
        }

        const string footer = "W / S 或方向键选择   回车确认   ESC返回";
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 628, ScreenWidth, 72),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.82f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 628, ScreenWidth, 1),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.28f));
        _font.DrawFitted(_spriteBatch, footer, new Vector2(ScreenWidth / 2f, 648f), ScreenWidth - 64, 0.98f, UiTheme.TextMuted, true, true);

        if (_menuStatusTimer > 0f)
        {
            float alpha = MathHelper.Clamp(_menuStatusTimer, 0f, 1f);
            Rectangle statusToast = new(310, 670, 660, 40);
            _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, statusToast, 0.94f * alpha);
            _font.DrawInBox(_spriteBatch, _menuStatus, statusToast, 0.98f, UiTheme.WithAlpha(UiTheme.SoulCyan, alpha), TextAlign.Center, paddingX: 16f, shadow: true);
        }

        DrawConfirmPulseOverlay();
    }

    private void DrawBetaNoticeBanner(Rectangle bounds)
    {
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, bounds, 0.96f);

        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X + 14, bounds.Y + 8, bounds.Width - 28, 2), UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.72f));
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X + 14, bounds.Bottom - 10, bounds.Width - 28, 2), UiTheme.WithAlpha(UiTheme.CrimsonBlood, 0.65f));

        Vector2 iconCenter = new(bounds.X + 58, bounds.Center.Y);
        DrawMenuWarningIcon(iconCenter);

        _font.DrawFitted(
            _spriteBatch,
            "注意！ 这是“次世起床”的测试版本。",
            new Vector2(bounds.X + 102, bounds.Y + 24),
            bounds.Width - 120,
            1.12f,
            UiTheme.TarnishedGold,
            false,
            true);
        _font.DrawFitted(
            _spriteBatch,
            "测试版本不代表本产品的最终质量。感谢您的理解和支持，祝你好运！",
            new Vector2(bounds.X + 102, bounds.Y + 60),
            bounds.Width - 120,
            0.86f,
            UiTheme.BoneWhite,
            false,
            true);
    }

    private void DrawMenuWarningIcon(Vector2 center)
    {
        Color badge = UiTheme.VoidBlack;
        Color edge = UiTheme.TarnishedGold;
        for (int y = -34; y <= 34; y++)
        {
            float distance = Math.Abs(y) / 34f;
            int halfWidth = distance <= 0.56f
                ? 31
                : (int)MathHelper.Lerp(31f, 13f, (distance - 0.56f) / 0.44f);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(
                    (int)center.X - halfWidth - 2,
                    (int)center.Y + y,
                    halfWidth * 2 + 4,
                    1),
                edge);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(
                    (int)center.X - halfWidth,
                    (int)center.Y + y,
                    halfWidth * 2,
                    1),
                badge);
        }

        Color mark = UiTheme.CrimsonBlood;
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)center.X - 5, (int)center.Y - 22, 10, 28),
            mark);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)center.X - 5, (int)center.Y + 13, 10, 10),
            mark);
    }

    private void DrawRootMainMenu()
    {
        float titleBreath = UiAnimator.Pulse(_uiAnim.UiTime, 1.8f);
        _spriteBatch.Draw(
            _glow,
            new Rectangle(ScreenWidth / 2 - 220, 56, 440, 118),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.08f + 0.10f * titleBreath));
        _font.Draw(
            _spriteBatch,
            "nextgenbedwars",
            new Vector2(ScreenWidth / 2f, 48f),
            0.95f,
            UiTheme.WithAlpha(UiTheme.SoulCyan, 0.84f + 0.16f * titleBreath),
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "次世起床",
            new Vector2(ScreenWidth / 2f, 98f),
            3.35f,
            UiTheme.BoneWhite,
            true,
            true);
        int ruleW = 360 + (int)MathF.Round(titleBreath * 20f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(ScreenWidth / 2 - ruleW / 2, 148, ruleW, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.46f + 0.36f * titleBreath));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(ScreenWidth / 2 - 72, 148, 144, 1),
            UiTheme.WithAlpha(UiTheme.BoneWhite, 0.24f + 0.34f * titleBreath));
        _font.Draw(
            _spriteBatch,
            "信标与间谍",
            new Vector2(ScreenWidth / 2f, 176f),
            1.12f,
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.80f + 0.20f * titleBreath),
            true,
            true);

        DrawBetaNoticeBanner(new Rectangle(ScreenWidth / 2 - 440, 216, 880, 104));

        List<MenuItem> items = GetMenuItems();
        for (int i = 0; i < items.Count; i++)
        {
            Rectangle baseBounds = GetMenuItemBounds(i);
            float stagger = _uiAnim.GetStaggerProgress(i);
            int slideX = _uiAnim.GetStaggerOffsetX(i, 24f);
            bool selected = i == _menuSelection;
            int selectLiftY = selected ? -2 : 0;
            Rectangle bounds = new(baseBounds.X + slideX, baseBounds.Y + selectLiftY, baseBounds.Width, baseBounds.Height);
            Color accent = GetMenuAccent(i);
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, selected, 0.96f * stagger);
            if (selected)
            {
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(bounds.X + 12, bounds.Center.Y, 44, 2),
                    accent * stagger);
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(bounds.Right - 56, bounds.Center.Y, 44, 2),
                    accent * stagger);
            }
            _font.DrawInBox(
                _spriteBatch,
                items[i].Label,
                bounds,
                selected ? 1.48f : 1.24f,
                selected ? UiTheme.BoneWhite : UiTheme.TextMuted,
                TextAlign.Center,
                paddingX: 60f,
                shadow: true);
        }

        if (items.Count > 0)
        {
            DrawSlidingSelectionCursor(GetMenuAccent(_menuSelection), _uiAnim.PageProgress);
        }

        if (items.Count > 0)
        {
            _font.DrawFitted(
                _spriteBatch,
                items[_menuSelection].Description,
                new Vector2(ScreenWidth / 2f, 626f),
                ScreenWidth - 80,
                0.85f,
                UiTheme.TextMuted,
                true,
                true);
        }

        Rectangle statusBar = new(0, ScreenHeight - 42, ScreenWidth, 42);
        _spriteBatch.Draw(_pixel, statusBar, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.88f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, statusBar.Y, ScreenWidth, 1),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.28f));
        _font.DrawInBox(
            _spriteBatch,
            "NEXTGEN BEDWARS",
            new Rectangle(18, statusBar.Y, 260, statusBar.Height),
            0.78f,
            UiTheme.SoulCyan,
            TextAlign.Left,
            paddingX: 0f,
            shadow: true);
        _font.DrawFitted(
            _spriteBatch,
            "W / S 选择   回车确认   ESC 退出",
            new Vector2(ScreenWidth / 2f, statusBar.Center.Y),
            440f,
            0.76f,
            UiTheme.TextMuted,
            true,
            true);

        Rectangle campaignButton = GetCampaignQuickButtonBounds();
        MouseState currentMouse = Mouse.GetState();
        bool campaignHovered = campaignButton.Contains(new Point(currentMouse.X, currentMouse.Y));
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, campaignButton, campaignHovered, 0.96f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(campaignButton.X + 4, campaignButton.Y + 6, 3, campaignButton.Height - 12),
            UiTheme.TarnishedGold);
        _font.DrawInBox(
            _spriteBatch,
            "单人战役",
            new Rectangle(campaignButton.X + 14, campaignButton.Y, campaignButton.Width - 50, campaignButton.Height),
            0.88f,
            campaignHovered ? UiTheme.BoneWhite : UiTheme.TarnishedGold,
            TextAlign.Left,
            paddingX: 0f,
            shadow: true);
        Rectangle keyChip = new(campaignButton.Right - 30, campaignButton.Y + 8, 20, 20);
        _spriteBatch.Draw(_pixel, keyChip, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.92f));
        _font.DrawInBox(
            _spriteBatch,
            "C",
            keyChip,
            0.74f,
            UiTheme.TarnishedGold,
            TextAlign.Center,
            paddingX: 2f,
            shadow: true);
        DrawTextRightAligned(
            "Windows x64 · LAN",
            campaignButton.X - 16,
            statusBar.Center.Y,
            0.72f,
            UiTheme.TextMuted,
            true,
            verticallyCentered: true);

        if (_menuStatusTimer > 0f)
        {
            float alpha = MathHelper.Clamp(_menuStatusTimer, 0f, 1f);
            _font.DrawFitted(
                _spriteBatch,
                _menuStatus,
                new Vector2(ScreenWidth / 2f, 658f),
                ScreenWidth - 80,
                0.85f,
                UiTheme.WithAlpha(UiTheme.TarnishedGold, alpha),
                true,
                true);
        }

        DrawConfirmPulseOverlay();
    }

    private void DrawModelSelect()
    {
        Color teamColor = TeamPalette.Color(_selectedPlayerTeam);
        float breath = UiAnimator.Pulse(_uiAnim.UiTime, 2.4f);

        _font.Draw(
            _spriteBatch,
            "CHARACTER SELECT",
            new Vector2(ScreenWidth / 2f, 40f),
            0.9f,
            UiTheme.SoulCyan,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "选择出战角色",
            new Vector2(ScreenWidth / 2f, 80f),
            2.45f,
            UiTheme.BoneWhite,
            true,
            true);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(ScreenWidth / 2 - 190, 118, 380, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.48f + 0.32f * breath));
        _font.DrawFitted(
            _spriteBatch,
            MapTheme.Name(_selectedMapStyle) + " · 难度：" + DifficultyInfo.Name(_difficulty) + " · " + TeamPalette.Name(_selectedPlayerTeam),
            new Vector2(ScreenWidth / 2f, 140f),
            ScreenWidth - 80,
            1.0f,
            teamColor,
            true,
            true);

        PlayerModelKind[] models = PlayerModelInfo.All;
        for (int i = 0; i < models.Length; i++)
        {
            PlayerModelKind model = models[i];
            bool selected = i == _menuSelection;
            float stagger = _uiAnim.GetStaggerProgress(i, 0.04f, 0.22f);
            float lift = _uiAnim.GetCardLift(i);
            int liftPx = (int)MathF.Round(lift);
            int entryDrop = (int)MathF.Round((1f - stagger) * 24f);
            Rectangle card = GetModelSelectCardBounds(i, liftPx - entryDrop);

            // Bottom breathing glow under lifted/selected card
            float liftRatio = Math.Clamp(lift / 8f, 0f, 1f);
            if (liftRatio > 0.02f)
            {
                float glowPulse = 0.65f + 0.35f * UiAnimator.Pulse(_uiAnim.UiTime, 3.6f);
                Rectangle underGlow = new(card.X - 8, card.Bottom - 18, card.Width + 16, 36);
                _spriteBatch.Draw(
                    _glow,
                    underGlow,
                    UiTheme.WithAlpha(UiTheme.Mix(teamColor, UiTheme.TarnishedGold, 0.45f), 0.52f * liftRatio * glowPulse * stagger));
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(card.X + 18, card.Bottom + 3, card.Width - 36, 3),
                    UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.85f * liftRatio * glowPulse * stagger));
            }

            _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, card, (selected ? 0.98f : 0.88f) * stagger);

            Color topTrim = selected ? UiTheme.TarnishedGold : UiTheme.WithAlpha(teamColor, 0.55f);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(card.X + 14, card.Y + 8, card.Width - 28, selected ? 3 : 2),
                topTrim * stagger);

            if (selected)
            {
                DrawMenuRectBorder(card, UiTheme.WithAlpha(UiTheme.TarnishedGold, (0.72f + 0.24f * breath) * stagger), 2);
            }

            // Team-colored aura + live breathing/gait sprite preview
            Rectangle previewStage = new(card.X + 20, card.Y + 26, card.Width - 40, 152);
            _spriteBatch.Draw(_pixel, previewStage, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.62f * stagger));
            DrawMenuRectBorder(previewStage, UiTheme.WithAlpha(selected ? teamColor : UiTheme.Border, (selected ? 0.72f : 0.45f) * stagger), 1);

            float auraPulse = 0.55f + 0.45f * MathF.Sin(_uiAnim.UiTime * (selected ? 3.8f : 2.0f) + i * 1.3f);
            int auraSize = selected ? 132 : 108;
            Rectangle auraRect = new(
                previewStage.Center.X - auraSize / 2,
                previewStage.Center.Y - auraSize / 2,
                auraSize,
                auraSize);
            _spriteBatch.Draw(
                _glow,
                auraRect,
                UiTheme.WithAlpha(teamColor, (selected ? 0.52f : 0.24f) * auraPulse * stagger));

            // Ground shadow
            int shadowW = selected ? 68 : 56;
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(previewStage.Center.X - shadowW / 2, previewStage.Bottom - 20, shadowW, 8),
                UiTheme.WithAlpha(UiTheme.VoidBlack, 0.55f * stagger));

            float gaitSpeed = selected ? 4.4f : 2.5f;
            float bobY = MathF.Sin(_uiAnim.UiTime * gaitSpeed + i * 1.1f) * (selected ? 3.6f : 1.8f);
            float swayX = selected ? MathF.Sin(_uiAnim.UiTime * 2.2f + i) * 2.2f : 0f;
            int spriteSize = selected ? 104 : 92;
            Rectangle spriteRect = new(
                previewStage.Center.X - spriteSize / 2 + (int)MathF.Round(swayX),
                previewStage.Center.Y - spriteSize / 2 - 4 + (int)MathF.Round(bobY),
                spriteSize,
                spriteSize);
            Texture2D? modelSprite = _uiSkin.GetPlayerModelSprite(model);
            if (modelSprite != null)
            {
                _uiSkin.DrawIconFit(_spriteBatch, modelSprite, spriteRect, Color.White * stagger);
            }
            else
            {
                _spriteBatch.Draw(_pixel, spriteRect, UiTheme.WithAlpha(teamColor, 0.6f * stagger));
            }

            // Role name, title, description
            _font.DrawFitted(
                _spriteBatch,
                PlayerModelInfo.Name(model),
                new Vector2(card.Center.X, previewStage.Bottom + 24),
                card.Width - 28,
                selected ? 1.42f : 1.28f,
                (selected ? UiTheme.BoneWhite : UiTheme.TextMuted) * stagger,
                true,
                true);
            _font.DrawFitted(
                _spriteBatch,
                PlayerModelInfo.Title(model),
                new Vector2(card.Center.X, previewStage.Bottom + 52),
                card.Width - 28,
                0.9f,
                UiTheme.WithAlpha(selected ? UiTheme.TarnishedGold : teamColor, 0.92f * stagger),
                true,
                true);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(card.X + 26, previewStage.Bottom + 70, card.Width - 52, 1),
                UiTheme.WithAlpha(selected ? UiTheme.TarnishedGold : UiTheme.Border, 0.48f * stagger));
            DrawWrappedText(
                PlayerModelInfo.Description(model),
                new Vector2(card.X + 20, previewStage.Bottom + 80),
                card.Width - 40,
                0.8f,
                UiTheme.WithAlpha(selected ? UiTheme.BoneWhite : UiTheme.TextMuted, 0.94f * stagger),
                3);

            string badgeText = selected ? "已选定" : "点击选择";
            _font.Draw(
                _spriteBatch,
                badgeText,
                new Vector2(card.Center.X, card.Bottom - 20),
                0.82f,
                (selected ? UiTheme.TarnishedGold : UiTheme.TextMuted) * stagger,
                true,
                true);
        }

        Point mousePos = new(Mouse.GetState().X, Mouse.GetState().Y);
        Rectangle confirmBtn = GetModelSelectConfirmButtonBounds();
        Rectangle backBtn = GetModelSelectBackButtonBounds();
        bool confirmHovered = confirmBtn.Contains(mousePos);
        bool backHovered = backBtn.Contains(mousePos);

        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, backBtn, backHovered, 0.94f);
        _font.DrawInBox(
            _spriteBatch,
            "返回选队",
            backBtn,
            1.1f,
            backHovered ? UiTheme.BoneWhite : UiTheme.TextMuted,
            TextAlign.Center,
            paddingX: 12f,
            shadow: true);

        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, confirmBtn, true, 0.98f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(confirmBtn.X + 8, confirmBtn.Y + 6, 4, confirmBtn.Height - 12),
            teamColor);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(confirmBtn.Right - 12, confirmBtn.Y + 6, 4, confirmBtn.Height - 12),
            teamColor);
        _font.DrawInBox(
            _spriteBatch,
            "进入战场",
            confirmBtn,
            confirmHovered ? 1.4f : 1.3f,
            UiTheme.BoneWhite,
            TextAlign.Center,
            paddingX: 20f,
            shadow: true);

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, ScreenHeight - 40, ScreenWidth, 40),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.84f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, ScreenHeight - 40, ScreenWidth, 1),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.28f));
        _font.DrawFitted(
            _spriteBatch,
            "A / D 或左右键切换   Enter / 再次点击进入战场   ESC 返回选队",
            new Vector2(ScreenWidth / 2f, ScreenHeight - 20f),
            ScreenWidth - 64,
            0.86f,
            UiTheme.TextMuted,
            true,
            true);

        DrawConfirmPulseOverlay();
    }

    private void DrawSlidingSelectionCursor(Color accent, float opacity = 1f)
    {
        if (!_uiAnim.HasSelectionCursor || opacity <= 0.01f)
        {
            return;
        }

        Rectangle cursor = _uiAnim.SelectionCursorRect;
        if (cursor.Width <= 0 || cursor.Height <= 0)
        {
            return;
        }

        float pulse = 0.55f + 0.45f * UiAnimator.Pulse(_uiAnim.UiTime, 4.2f);
        Rectangle outer = new(cursor.X - 2, cursor.Y - 2, cursor.Width + 4, cursor.Height + 4);
        DrawMenuRectBorder(outer, UiTheme.WithAlpha(UiTheme.TarnishedGold, opacity * (0.45f + 0.35f * pulse)), 1);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(cursor.X - 3, cursor.Y + 4, 3, Math.Max(4, cursor.Height - 8)),
            UiTheme.WithAlpha(UiTheme.Mix(UiTheme.TarnishedGold, accent, 0.35f), opacity * 0.95f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(cursor.Right, cursor.Y + 4, 3, Math.Max(4, cursor.Height - 8)),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, opacity * (0.65f + 0.3f * pulse)));
    }

    private void DrawConfirmPulseOverlay()
    {
        float alpha = _uiAnim.ConfirmPulseAlpha;
        if (alpha <= 0.001f)
        {
            return;
        }

        Rectangle bounds = _uiAnim.ConfirmPulseBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        _spriteBatch.Draw(_pixel, bounds, UiTheme.WithAlpha(UiTheme.TarnishedGold, alpha * 0.28f));
        DrawMenuRectBorder(bounds, UiTheme.WithAlpha(UiTheme.BoneWhite, alpha * 0.88f), 2);
    }

    private void DrawMenuRectBorder(Rectangle rect, Color color, int thickness)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || thickness <= 0)
        {
            return;
        }

        int t = Math.Min(thickness, Math.Min(rect.Width, rect.Height));
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, t), color);
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - t, rect.Width, t), color);
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, t, rect.Height), color);
        _spriteBatch.Draw(_pixel, new Rectangle(rect.Right - t, rect.Y, t, rect.Height), color);
    }

    private static Rectangle GetModelSelectCardBounds(int index, int liftOffset = 0)
    {
        const int cardWidth = 264;
        const int cardHeight = 368;
        const int gap = 24;
        int totalWidth = 4 * cardWidth + 3 * gap;
        int startX = (ScreenWidth - totalWidth) / 2;
        return new Rectangle(startX + index * (cardWidth + gap), 178 - liftOffset, cardWidth, cardHeight);
    }

    private static Rectangle GetModelSelectConfirmButtonBounds()
    {
        return new Rectangle(ScreenWidth / 2 - 140, 588, 280, 52);
    }

    private static Rectangle GetModelSelectBackButtonBounds()
    {
        return new Rectangle(ScreenWidth / 2 - 320, 592, 156, 44);
    }

    private Color GetMenuAccent(int index)
    {
        if (_menuPage == MenuPage.DifficultySelect)
        {
            return index == 0 ? UiTheme.SoulCyan : UiTheme.CrimsonBlood;
        }

        if (_menuPage == MenuPage.CampaignSelect ||
            _menuPage == MenuPage.CampaignMenu ||
            _menuPage == MenuPage.CampaignBriefing ||
            _menuPage == MenuPage.CampaignWarehouse)
        {
            return UiTheme.TarnishedGold;
        }

        if (_menuPage == MenuPage.CampaignChapterSelect)
        {
            return UiTheme.SoulCyan;
        }

        if (_menuPage == MenuPage.TeamSelect && index < 4)
        {
            return TeamPalette.Color((TeamColor)index);
        }

        if (_menuPage == MenuPage.MapSelect && index < 4)
        {
            return index switch
            {
                0 => UiTheme.Green,
                1 => UiTheme.TarnishedGold,
                2 => UiTheme.SoulCyan,
                _ => UiTheme.CrimsonBlood
            };
        }

        return (index % 4) switch
        {
            0 => UiTheme.TarnishedGold,
            1 => UiTheme.SoulCyan,
            2 => UiTheme.CrimsonBlood,
            _ => UiTheme.BoneWhite
        };
    }

    private Rectangle GetMenuItemBounds(int index)
    {
        if (_menuPage == MenuPage.Root)
        {
            return new Rectangle(ScreenWidth / 2 - 220, 330 + index * 52, 440, 44);
        }

        if (_menuPage == MenuPage.CampaignMenu)
        {
            return new Rectangle(ScreenWidth / 2 - 220, 292 + index * 42, 440, 36);
        }

        if (_menuPage == MenuPage.CampaignBriefing)
        {
            return new Rectangle(90, 242 + index * 49, 516, 42);
        }

        return new Rectangle(90, 252 + index * 58, 516, 48);
    }

    private static Rectangle GetCampaignQuickButtonBounds()
    {
        return new Rectangle(ScreenWidth - 330, ScreenHeight - 39, 312, 36);
    }

    private static Rectangle GetMusicSliderBounds()
    {
        return new Rectangle(684, 440, 496, 14);
    }

    private static Rectangle GetMenuSoundSliderBounds()
    {
        return new Rectangle(684, 490, 496, 14);
    }

    private static Rectangle GetHudOpacitySliderBounds()
    {
        return new Rectangle(684, 540, 496, 14);
    }

    private static Rectangle GetPlayerNameBoxBounds()
    {
        return new Rectangle(684, 582, 496, 32);
    }

    private static Rectangle GetLanAddressBoxBounds()
    {
        return new Rectangle(684, 470, 496, 38);
    }

    private static Rectangle GetLobbyItemBounds(int index)
    {
        return new Rectangle(220, 220 + index * 62, 400, 52);
    }

    private static Rectangle GetPauseItemBounds(PausePage page, int index)
    {
        return page == PausePage.Root
            ? new Rectangle(430, 225 + index * 68, 420, 52)
            : new Rectangle(430, 410 + index * 38, 420, 34);
    }

    private static Rectangle GetPauseMusicSliderBounds()
    {
        return new Rectangle(470, 206, 340, 16);
    }

    private static Rectangle GetPauseMenuSoundSliderBounds()
    {
        return new Rectangle(470, 260, 340, 16);
    }

    private static Rectangle GetPauseHudOpacitySliderBounds()
    {
        return new Rectangle(470, 314, 340, 16);
    }

    private static Rectangle GetPausePlayerNameBoxBounds()
    {
        return new Rectangle(470, 368, 340, 34);
    }
}
