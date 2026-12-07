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
    private const float CampaignBannerUnfurlDuration = 0.22f;
    private float _campaignMessageBannerElapsed;
    private string _campaignLastBannerMessage = string.Empty;
    private float _campaignStatusBannerElapsed;
    private int _campaignStatusBannerKind;
    private float _campaignLedgerBannerElapsed;
    private float _campaignPromptBannerElapsed;
    private int _campaignPromptBannerKind;
    private float _campaignResultBannerElapsed;

    private static float GetCampaignBannerUnfurl(float elapsed)
    {
        return UiAnimator.EaseOutCubic(Math.Clamp(elapsed / CampaignBannerUnfurlDuration, 0f, 1f));
    }

    private void UpdateCampaignBannerTimers(float dt)
    {
        if (_campaignRaid.MessageTimer > 0f && !string.IsNullOrEmpty(_campaignRaid.Message))
        {
            if (!string.Equals(_campaignLastBannerMessage, _campaignRaid.Message, StringComparison.Ordinal))
            {
                _campaignLastBannerMessage = _campaignRaid.Message;
                _campaignMessageBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, dt);
            }
            else
            {
                _campaignMessageBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, _campaignMessageBannerElapsed + dt);
            }
        }
        else
        {
            _campaignMessageBannerElapsed = 0f;
            _campaignLastBannerMessage = string.Empty;
        }

        int statusKind = _campaignRaid.TrackedTimer > 0f ? 1 : _campaignRaid.SlowTimer > 0f ? 2 : 0;
        if (statusKind != 0)
        {
            if (statusKind != _campaignStatusBannerKind)
            {
                _campaignStatusBannerKind = statusKind;
                _campaignStatusBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, dt);
            }
            else
            {
                _campaignStatusBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, _campaignStatusBannerElapsed + dt);
            }
        }
        else
        {
            _campaignStatusBannerKind = 0;
            _campaignStatusBannerElapsed = 0f;
        }

        if (_campaignRaid.LedgerAlertTimer > 0f)
        {
            _campaignLedgerBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, _campaignLedgerBannerElapsed + dt);
        }
        else
        {
            _campaignLedgerBannerElapsed = 0f;
        }

        int promptKind = !_campaignRaid.IsFinished && _campaignRaid.ActiveLoot != null
            ? 1
            : !_campaignRaid.IsFinished && _campaignRaid.ActiveExtraction != null
                ? 2
                : 0;
        if (promptKind != 0)
        {
            if (promptKind != _campaignPromptBannerKind)
            {
                _campaignPromptBannerKind = promptKind;
                _campaignPromptBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, dt);
            }
            else
            {
                _campaignPromptBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, _campaignPromptBannerElapsed + dt);
            }
        }
        else
        {
            _campaignPromptBannerKind = 0;
            _campaignPromptBannerElapsed = 0f;
        }
    }

    private void UpdateCampaignRaid(
        GameTime gameTime,
        KeyboardState keyboard,
        MouseState mouse)
    {
        float frameDt = Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, 0f, 0.1f);
        if (_campaignRaid.IsFinished)
        {
            _campaignResultBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, _campaignResultBannerElapsed + frameDt);
            if (WasPressed(keyboard, Keys.Enter))
            {
                ContinueCampaignAfterRun();
            }
            else if (WasPressed(keyboard, Keys.Escape))
            {
                ReturnToMainMenu();
            }
            return;
        }
        _campaignResultBannerElapsed = 0f;

        if (WasPressed(keyboard, Keys.Tab))
        {
            _campaignBackpackOpen = !_campaignBackpackOpen;
            _campaignMapOverlayOpen = false;
            _campaignTaskOverlayOpen = false;
            if (_campaignBackpackOpen)
            {
                _uiAnim.TriggerModalOpen();
            }
            MenuAudio.PlayConfirm();
            return;
        }
        if (WasPressed(keyboard, Keys.M))
        {
            _campaignMapOverlayOpen = !_campaignMapOverlayOpen;
            _campaignBackpackOpen = false;
            _campaignTaskOverlayOpen = false;
            if (_campaignMapOverlayOpen)
            {
                _uiAnim.TriggerModalOpen();
            }
            MenuAudio.PlayConfirm();
            return;
        }
        if (WasPressed(keyboard, Keys.F1))
        {
            _campaignTaskOverlayOpen = !_campaignTaskOverlayOpen;
            _campaignBackpackOpen = false;
            _campaignMapOverlayOpen = false;
            if (_campaignTaskOverlayOpen)
            {
                _uiAnim.TriggerModalOpen();
            }
            MenuAudio.PlayConfirm();
            return;
        }

        if (_campaignBackpackOpen ||
            _campaignMapOverlayOpen ||
            _campaignTaskOverlayOpen)
        {
            if (WasPressed(keyboard, Keys.Escape))
            {
                _campaignBackpackOpen = false;
                _campaignMapOverlayOpen = false;
                _campaignTaskOverlayOpen = false;
                MenuAudio.PlayBack();
            }
            return;
        }

        if (_campaignPauseOpen)
        {
            if (WasPressed(keyboard, Keys.Escape))
            {
                _campaignPauseOpen = false;
                MenuAudio.PlayBack();
                return;
            }
            if (WasPressed(keyboard, Keys.W) || WasPressed(keyboard, Keys.Up))
            {
                _campaignPauseSelection = (_campaignPauseSelection + 2) % 3;
                MenuAudio.PlayMove();
            }
            else if (WasPressed(keyboard, Keys.S) || WasPressed(keyboard, Keys.Down))
            {
                _campaignPauseSelection = (_campaignPauseSelection + 1) % 3;
                MenuAudio.PlayMove();
            }

            if (WasPressed(keyboard, Keys.Enter))
            {
                MenuAudio.PlayConfirm();
                switch (_campaignPauseSelection)
                {
                    case 0:
                        _campaignPauseOpen = false;
                        break;
                    case 1:
                        _campaignRaid.AbandonRaid();
                        _campaignPauseOpen = false;
                        break;
                    default:
                        ReturnToMainMenu();
                        break;
                }
            }
            return;
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            _campaignPauseOpen = true;
            _campaignPauseSelection = 0;
            _uiAnim.TriggerModalOpen();
            MenuAudio.PlayConfirm();
            return;
        }

        if (_campaignRaid.ActiveRadioDialogue != null && WasPressed(keyboard, Keys.H))
        {
            _campaignRaid.AdvanceRadioDialogue();
            MenuAudio.PlayConfirm();
        }

        int clickedSlot = GetCampaignHotbarHoveredIndex(mouse);
        bool clickedHotbar = clickedSlot >= 0 &&
                             _scoreboardVisible == false &&
                             mouse.LeftButton == ButtonState.Pressed &&
                             _previousMouse.LeftButton == ButtonState.Released;
        if (clickedHotbar)
        {
            _campaignRaid.TrySelectSlot(clickedSlot);
            _suppressPrimaryAttack = true;
        }
        if (mouse.LeftButton == ButtonState.Released)
        {
            _suppressPrimaryAttack = false;
        }

        int selectedSlot = -1;
        if (WasPressed(keyboard, Keys.D1))
        {
            selectedSlot = 0;
        }
        else if (WasPressed(keyboard, Keys.D2))
        {
            selectedSlot = 1;
        }
        else if (WasPressed(keyboard, Keys.D3))
        {
            selectedSlot = 2;
        }
        else if (WasPressed(keyboard, Keys.D4))
        {
            selectedSlot = 3;
        }
        else if (WasPressed(keyboard, Keys.D5))
        {
            selectedSlot = 4;
        }
        else if (WasPressed(keyboard, Keys.D6))
        {
            selectedSlot = 5;
        }
        else if (WasPressed(keyboard, Keys.D7))
        {
            selectedSlot = 6;
        }

        bool suppressAttack = _suppressPrimaryAttack || _scoreboardVisible;
        CampaignRaidInput input = new()
        {
            Move = GetMoveInput(keyboard),
            AimDirection = GetCampaignAimDirection(mouse),
            AttackPressed = !suppressAttack &&
                            (WasPressed(keyboard, Keys.Space) || WasLeftMousePressed(mouse)),
            AttackHeld = !suppressAttack &&
                         (keyboard.IsKeyDown(Keys.Space) ||
                          mouse.LeftButton == ButtonState.Pressed),
            InteractHeld = keyboard.IsKeyDown(Keys.E) ||
                           mouse.RightButton == ButtonState.Pressed,
            SprintHeld = keyboard.IsKeyDown(Keys.LeftShift) ||
                         keyboard.IsKeyDown(Keys.RightShift),
            SelectSlot = selectedSlot
        };
        _campaignRaid.Update(
            (float)gameTime.ElapsedGameTime.TotalSeconds,
            input);
        UpdateCampaignBannerTimers(frameDt);
        if (_campaignRaid.IsFinished)
        {
            _campaignResultBannerElapsed = Math.Min(CampaignBannerUnfurlDuration, frameDt);
        }
        if (_campaignRaid.IsFinished && !_campaignResultPersisted)
        {
            _campaignResultPersisted = true;
            if (_campaignRaid.Phase == CampaignRaidPhase.Extracted)
            {
                _campaignProgress.ReturnEquipmentToStash(_campaignEquipment);
            }
            SaveCampaignProgress();
        }
    }

    private Vector2 GetCampaignCameraPosition()
    {
        return new Vector2(
            MathHelper.Clamp(
                _campaignRaid.PlayerPosition.X - ScreenWidth / 2f,
                0f,
                CampaignRaidWorld.WorldWidth - ScreenWidth),
            MathHelper.Clamp(
                _campaignRaid.PlayerPosition.Y - ScreenHeight / 2f,
                0f,
                CampaignRaidWorld.WorldHeight - ScreenHeight));
    }

    private Vector2 GetCampaignAimDirection(MouseState mouse)
    {
        Vector2 camera = GetCampaignCameraPosition();
        Vector2 worldMouse = new(mouse.X + camera.X, mouse.Y + camera.Y);
        Vector2 direction = worldMouse - _campaignRaid.PlayerPosition;
        return direction.LengthSquared() > 0.01f
            ? Vector2.Normalize(direction)
            : _campaignRaid.Player.Facing;
    }

    private static Rectangle GetCampaignHotbarBounds(int index)
    {
        const int slotSize = 56;
        const int gap = 5;
        int width = slotSize * 7 + gap * 6;
        int startX = (ScreenWidth - width) / 2;
        return new Rectangle(
            startX + index * (slotSize + gap),
            ScreenHeight - slotSize - 18,
            slotSize,
            slotSize);
    }

    private static int GetCampaignHotbarHoveredIndex(MouseState mouse)
    {
        Point point = new(mouse.X, mouse.Y);
        for (int i = 0; i < 7; i++)
        {
            if (GetCampaignHotbarBounds(i).Contains(point))
            {
                return i;
            }
        }
        return -1;
    }

    private void DrawCampaignRaid()
    {
        Vector2 camera = GetCampaignCameraPosition();
        Matrix transform = Matrix.CreateTranslation(-camera.X, -camera.Y, 0f);
        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            null,
            null,
            null,
            transform);
        DrawCampaignRaidWorld();
        _spriteBatch.End();

        _spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp);
        DrawCampaignRaidHud();
        DrawCampaignDamageVignette();
        if (_campaignBackpackOpen)
        {
            DrawCampaignBackpack();
        }
        if (_campaignMapOverlayOpen)
        {
            DrawCampaignTacticalMap();
        }
        if (_campaignTaskOverlayOpen)
        {
            DrawCampaignTaskOverlay();
        }
        if (_scoreboardVisible)
        {
            DrawCampaignScoreboard();
        }
        if (_campaignPauseOpen)
        {
            DrawCampaignPauseMenu();
        }
        if (_campaignRaid.IsFinished)
        {
            DrawCampaignRaidResult();
        }
        DrawDebugConsole();
        _spriteBatch.End();
    }

    private void DrawCampaignRaidWorld()
    {
        MapStyle style = _campaignRaid.SelectedMapStyle;
        Color floor = CampaignMapTheme.Floor(style);
        Color wall = CampaignMapTheme.Wall(style);
        Color accent = CampaignMapTheme.Accent(style);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(24, 24, CampaignRaidWorld.WorldWidth - 48, CampaignRaidWorld.WorldHeight - 48),
            floor);

        for (int i = 0; i < _campaignRaid.Zones.Count; i++)
        {
            Rectangle zone = _campaignRaid.Zones[i];
            Color zoneColor = UiTheme.Mix(floor, i % 2 == 0 ? accent : Color.White, 0.05f);
            _spriteBatch.Draw(_pixel, zone, zoneColor * 0.42f);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(zone.X, zone.Y, zone.Width, 2),
                accent * 0.12f);
        }

        foreach (Rectangle obstacle in _campaignRaid.Walls)
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(obstacle.X + 5, obstacle.Y + 6, obstacle.Width, obstacle.Height),
                Color.Black * 0.32f);
            _spriteBatch.Draw(_pixel, obstacle, wall);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(obstacle.X, obstacle.Y, obstacle.Width, 4),
                UiTheme.Mix(wall, Color.White, 0.18f));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(obstacle.X, obstacle.Bottom - 4, obstacle.Width, 4),
                Color.Black * 0.24f);
        }

        DrawCampaignMapFeatures();

        foreach (CampaignRaidExtraction extraction in _campaignRaid.Extractions)
        {
            float distance = Vector2.Distance(
                _campaignRaid.PlayerPosition,
                extraction.Position);
            Color color = new(95, 235, 145);
            float pulse = 0.88f + MathF.Sin((float)_campaignRaid.TimeRemaining * 3f) * 0.08f;
            _spriteBatch.Draw(
                _glow,
                extraction.Position,
                null,
                color * 0.36f,
                0f,
                new Vector2(64f),
                0.78f * pulse,
                SpriteEffects.None,
                0f);
            DrawMapRing(extraction.Position, distance < 90f ? 66 : 50, color * 0.62f);
            _font.Draw(
                _spriteBatch,
                extraction.Name,
                extraction.Position + new Vector2(0f, -64f),
                0.9f,
                color,
                true,
                true);
        }

        foreach (CampaignRaidLoot loot in _campaignRaid.Loot.Where(item => !item.Searched))
        {
            Color color = RaidLootInfo.Color(loot.Kind);
            float pulse = 0.9f + MathF.Sin(loot.Pulse) * 0.13f;
            Texture2D? lootSprite = _uiSkin.GetCampaignLootSprite(loot.Kind);
            Color auraColor = loot.Kind is RaidLootKind.ServerLog or
                RaidLootKind.IpDatabase or
                RaidLootKind.DataShard or
                RaidLootKind.PhoneRecording
                ? UiTheme.SoulCyan
                : UiTheme.TarnishedGold;
            if (lootSprite != null)
            {
                float auraAlpha = 0.24f + 0.14f * MathF.Sin(loot.Pulse);
                _spriteBatch.Draw(
                    _glow,
                    loot.Position,
                    null,
                    auraColor * auraAlpha,
                    0f,
                    new Vector2(64f),
                    0.4f * pulse,
                    SpriteEffects.None,
                    0f);
                DrawMapRing(loot.Position, (int)(20f * pulse), auraColor * (auraAlpha + 0.12f));
                Rectangle lootRect = new(
                    (int)loot.Position.X - 16,
                    (int)(loot.Position.Y - 16 + MathF.Sin(loot.Pulse) * 1.8f),
                    32,
                    32);
                _uiSkin.DrawIconFit(_spriteBatch, lootSprite, lootRect, Color.White);
            }
            else
            {
                _spriteBatch.Draw(
                    _glow,
                    loot.Position,
                    null,
                    color * 0.42f,
                    0f,
                    new Vector2(64f),
                    0.38f * pulse,
                    SpriteEffects.None,
                    0f);
                _spriteBatch.Draw(
                    _diamond,
                    loot.Position,
                    null,
                    color,
                    loot.Pulse * 0.25f,
                    new Vector2(_diamond.Width / 2f, _diamond.Height / 2f),
                    0.52f,
                    SpriteEffects.None,
                    0f);
            }
            if (Vector2.DistanceSquared(_campaignRaid.PlayerPosition, loot.Position) <= 145f * 145f)
            {
                _font.Draw(
                    _spriteBatch,
                    loot.Label + " +" + loot.Value,
                    loot.Position + new Vector2(0f, -34f),
                    0.76f,
                    color,
                    true,
                    true);
            }
        }

        foreach (CampaignRaidActor actor in _campaignRaid.Actors.Where(actor => actor.Alive))
        {
            DrawCampaignActor(actor, false);
        }
        if (_campaignRaid.HasServerLog && _campaignRaid.IsServerLogFlashing)
        {
            float pulsePhase = MathF.Abs(_campaignRaid.ServerLogPulseTimer * 1.6f) % 1f;
            float secondaryPhase = (pulsePhase + 0.5f) % 1f;
            int outerRadius = (int)(32f + pulsePhase * 110f);
            int innerRadius = (int)(24f + secondaryPhase * 84f);
            float outerAlpha = MathHelper.Clamp(1f - pulsePhase, 0.18f, 0.92f);
            float innerAlpha = MathHelper.Clamp(1f - secondaryPhase, 0.15f, 0.72f);
            _spriteBatch.Draw(
                _glow,
                _campaignRaid.PlayerPosition,
                null,
                UiTheme.SoulCyan * (0.2f + 0.18f * outerAlpha),
                0f,
                new Vector2(64f),
                0.55f + pulsePhase * 0.45f,
                SpriteEffects.None,
                0f);
            DrawMapRing(_campaignRaid.PlayerPosition, outerRadius, UiTheme.SoulCyan * outerAlpha);
            DrawMapRing(_campaignRaid.PlayerPosition, innerRadius, UiTheme.SoulCyan * innerAlpha);
        }
        DrawCampaignActor(_campaignRaid.Player, true);

        foreach (CampaignTracer tracer in _campaignRaid.Tracers)
        {
            float alpha = MathHelper.Clamp(tracer.Life / tracer.InitialLife, 0f, 1f);
            DrawHotbarLine(tracer.Start, tracer.End, tracer.Color * alpha, 2.2f);
        }
        foreach (CampaignSearchMarker marker in _campaignRaid.SearchMarkers)
        {
            float alpha = MathHelper.Clamp(marker.Life / 1.2f, 0f, 1f);
            _font.Draw(
                _spriteBatch,
                "已搜刮",
                marker.Position + new Vector2(0f, -24f),
                0.72f,
                Color.LightGray * alpha,
                true,
                true);
        }
    }

    private void DrawCampaignMapFeatures()
    {
        foreach (CampaignMapFeature feature in _campaignRaid.MapFeatures)
        {
            Rectangle bounds = feature.Bounds;
            switch (feature.Kind)
            {
                case CampaignMapFeatureKind.Road:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color);
                    if (bounds.Width >= bounds.Height)
                    {
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle(bounds.X, bounds.Center.Y - 3, bounds.Width, 6),
                            new Color(186, 166, 92, 110));
                        for (int x = bounds.X; x < bounds.Right; x += 120)
                        {
                            _spriteBatch.Draw(
                                _pixel,
                                new Rectangle(x, bounds.Center.Y - 2, 54, 4),
                                new Color(235, 209, 115, 150));
                        }
                    }
                    else
                    {
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle(bounds.Center.X - 3, bounds.Y, 6, bounds.Height),
                            new Color(186, 166, 92, 110));
                        for (int y = bounds.Y; y < bounds.Bottom; y += 120)
                        {
                            _spriteBatch.Draw(
                                _pixel,
                                new Rectangle(bounds.Center.X - 2, y, 4, 54),
                                new Color(235, 209, 115, 150));
                        }
                    }
                    break;
                case CampaignMapFeatureKind.Sidewalk:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color * 0.84f);
                    break;
                case CampaignMapFeatureKind.Grass:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color);
                    for (int i = 0; i < bounds.Width * bounds.Height / 5200; i++)
                    {
                        int x = bounds.X + 12 + (i * 67) % Math.Max(1, bounds.Width - 24);
                        int y = bounds.Y + 12 + (i * 43) % Math.Max(1, bounds.Height - 24);
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle(x, y, 3, 6),
                            new Color(88, 116, 77, 150));
                    }
                    break;
                case CampaignMapFeatureKind.Building:
                case CampaignMapFeatureKind.Warehouse:
                case CampaignMapFeatureKind.Room:
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(bounds.X + 5, bounds.Y + 6, bounds.Width, bounds.Height),
                        Color.Black * 0.28f);
                    _spriteBatch.Draw(_pixel, bounds, feature.Color);
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(bounds.X, bounds.Y, bounds.Width, 5),
                        UiTheme.Mix(feature.Color, Color.White, 0.2f));
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(bounds.X, bounds.Bottom - 5, bounds.Width, 5),
                        Color.Black * 0.22f);
                    if (bounds.Width > 180 && bounds.Height > 120)
                    {
                        for (int x = bounds.X + 28; x < bounds.Right - 20; x += 54)
                        {
                            for (int y = bounds.Y + 28; y < bounds.Bottom - 20; y += 46)
                            {
                                _spriteBatch.Draw(
                                    _pixel,
                                    new Rectangle(x, y, 18, 10),
                                    new Color(125, 174, 186, 90));
                            }
                        }
                    }
                    break;
                case CampaignMapFeatureKind.Machine:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color);
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(bounds.X + 8, bounds.Y + 8, bounds.Width - 16, bounds.Height - 16),
                        UiTheme.Mix(feature.Color, Color.Black, 0.22f));
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(bounds.Center.X - 6, bounds.Center.Y - 6, 12, 12),
                        new Color(235, 178, 70));
                    break;
                case CampaignMapFeatureKind.Conveyor:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color);
                    for (int x = bounds.X; x < bounds.Right; x += 34)
                    {
                        DrawHotbarLine(
                            new Vector2(x, bounds.Y + 4),
                            new Vector2(x + 20, bounds.Center.Y),
                            new Color(235, 210, 130) * 0.6f,
                            2f);
                        DrawHotbarLine(
                            new Vector2(x + 20, bounds.Center.Y),
                            new Vector2(x, bounds.Bottom - 4),
                            new Color(235, 210, 130) * 0.6f,
                            2f);
                    }
                    break;
                case CampaignMapFeatureKind.Catwalk:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color * 0.82f);
                    for (int x = bounds.X; x < bounds.Right; x += 28)
                    {
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle(x, bounds.Y, 2, bounds.Height),
                            Color.Black * 0.24f);
                    }
                    break;
                case CampaignMapFeatureKind.Rail:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color * 0.55f);
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(bounds.X, bounds.Y + 18, bounds.Width, 4),
                        new Color(170, 174, 178));
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(bounds.X, bounds.Bottom - 22, bounds.Width, 4),
                        new Color(170, 174, 178));
                    for (int x = bounds.X; x < bounds.Right; x += 36)
                    {
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle(x, bounds.Y + 10, 5, bounds.Height - 20),
                            new Color(92, 70, 54));
                    }
                    break;
                case CampaignMapFeatureKind.Dome:
                    _spriteBatch.Draw(
                        _glow,
                        bounds.Center.ToVector2(),
                        null,
                        feature.Color * 0.38f,
                        0f,
                        new Vector2(64f),
                        2.2f,
                        SpriteEffects.None,
                        0f);
                    DrawMapRing(
                        bounds.Center.ToVector2(),
                        (int)(bounds.Width / 2f),
                        feature.Color);
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(
                            bounds.Center.X - 38,
                            bounds.Y + 90,
                            76,
                            bounds.Height - 90),
                        feature.Color * 0.8f);
                    break;
                case CampaignMapFeatureKind.Bunker:
                case CampaignMapFeatureKind.Container:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color);
                    for (int x = bounds.X + 12; x < bounds.Right - 8; x += 26)
                    {
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle(x, bounds.Y, 2, bounds.Height),
                            Color.Black * 0.2f);
                    }
                    break;
                case CampaignMapFeatureKind.Tunnel:
                    _spriteBatch.Draw(_pixel, bounds, feature.Color);
                    DrawMapRing(
                        new Vector2(bounds.Center.X, bounds.Center.Y),
                        (int)(Math.Min(bounds.Width, bounds.Height) * 0.38f),
                        new Color(120, 135, 142));
                    _font.Draw(
                        _spriteBatch,
                        "▼",
                        new Vector2(bounds.Center.X, bounds.Center.Y),
                        1.2f,
                        new Color(225, 205, 135),
                        true,
                        true);
                    break;
            }

            if (!string.IsNullOrEmpty(feature.Label))
            {
                _font.Draw(
                    _spriteBatch,
                    feature.Label,
                    new Vector2(bounds.Center.X, bounds.Y + 8),
                    0.68f,
                    new Color(238, 236, 224, 220),
                    true,
                    true);
            }
        }
    }

    private void DrawCampaignActor(CampaignRaidActor actor, bool player)
    {
        Color factionColor = CampaignFactionColor(actor.Faction);
        Color body = actor.HitFlash > 0f
            ? Color.White
            : player
                ? new Color(92, 205, 255)
                : factionColor;
        Rectangle rect = new(
            (int)actor.Position.X - 16,
            (int)actor.Position.Y - 16,
            32,
            32);
        bool isYifanWang = !string.IsNullOrEmpty(actor.Name) &&
                           actor.Name.Contains("一帆王", StringComparison.Ordinal);
        Texture2D? sprite = _uiSkin.GetCampaignCharacterSprite(actor.Faction, isYifanWang);
        if (sprite != null)
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)actor.Position.X - 15, (int)actor.Position.Y + 12, 30, 7),
                Color.Black * 0.42f);
            Rectangle spriteRect = new(
                (int)actor.Position.X - 19,
                (int)actor.Position.Y - 19,
                38,
                38);
            SpriteEffects flip = actor.Facing.X < 0f
                ? SpriteEffects.FlipHorizontally
                : SpriteEffects.None;
            Color spriteTint = actor.HitFlash > 0f
                ? UiTheme.CrimsonBlood
                : Color.White;
            _spriteBatch.Draw(
                sprite,
                spriteRect,
                null,
                spriteTint,
                0f,
                Vector2.Zero,
                flip,
                0f);
        }
        else
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(rect.X + 4, rect.Y + 6, rect.Width, rect.Height),
                Color.Black * 0.42f);
            _spriteBatch.Draw(_pixel, rect, body);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(rect.X + 3, rect.Y + 3, rect.Width - 6, rect.Height - 6),
                UiTheme.Mix(body, Color.White, actor.HitFlash > 0f ? 0.25f : 0.09f));
        }
        if (player)
        {
            CampaignWeaponKind heldWeapon =
                _campaignRaid.SelectedSlot is >= 0 and < 3
                    ? _campaignRaid.GetWeaponSlot(_campaignRaid.SelectedSlot)
                    : CampaignWeaponKind.None;
            Color heldColor = _campaignRaid.SelectedSlot switch
            {
                0 or 1 or 2 => CampaignEquipmentVariantColor(1, (int)heldWeapon),
                3 => new Color(250, 210, 60),
                4 => new Color(95, 220, 245),
                5 => new Color(230, 70, 58),
                6 => new Color(255, 135, 45),
                _ => new Color(45, 50, 58)
            };
            float length = heldWeapon switch
            {
                CampaignWeaponKind.Bow => 34f,
                CampaignWeaponKind.Rifle => 30f,
                CampaignWeaponKind.HeavyRifle => 34f,
                CampaignWeaponKind.None => 22f,
                _ => 32f
            };
            DrawHotbarLine(
                actor.Position + actor.Facing * 7f,
                actor.Position + actor.Facing * length,
                heldColor,
                heldWeapon is CampaignWeaponKind.StoneSword or
                    CampaignWeaponKind.IronSword or
                    CampaignWeaponKind.DiamondSword
                    ? 5f
                    : 4f);
        }
        else
        {
            DrawHotbarLine(
                actor.Position + actor.Facing * 8f,
                actor.Position + actor.Facing * 29f,
                new Color(35, 39, 46),
                5f);
        }
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(
                (int)(actor.Position.X + actor.Facing.X * 11f) - 3,
                (int)(actor.Position.Y + actor.Facing.Y * 11f) - 3,
                6,
                6),
            Color.White * 0.82f);

        if (!player &&
            (actor.Health < actor.MaxHealth ||
             _campaignRaid.ScanRevealTimer > 0f ||
             Vector2.DistanceSquared(actor.Position, _campaignRaid.PlayerPosition) < 220f * 220f))
        {
            Rectangle health = new(rect.X, rect.Y - 13, rect.Width, 5);
            _spriteBatch.Draw(_pixel, health, new Color(15, 18, 22, 220));
            float ratio = MathHelper.Clamp(actor.Health / actor.MaxHealth, 0f, 1f);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(health.X, health.Y, (int)(health.Width * ratio), health.Height),
                new Color(235, 80, 70));
            _font.Draw(
                _spriteBatch,
                actor.Name,
                actor.Position + new Vector2(0f, -45f),
                0.7f,
                factionColor,
                true,
                true);
        }
    }

    private static Color CampaignFactionColor(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => UiTheme.SoulCyan,
            RaidFaction.FurryGuard => UiTheme.Mix(UiTheme.CrimsonBlood, new Color(224, 92, 84), 0.5f),
            RaidFaction.Scavengers => UiTheme.TarnishedGold,
            _ => UiTheme.TextMuted
        };
    }

    private RaidFaction GetActiveCampaignFaction()
    {
        if (_campaignRaid.Chapter != null && _campaignRaid.Chapter.Faction != RaidFaction.None)
        {
            return _campaignRaid.Chapter.Faction;
        }
        return _campaignRaid.Campaign?.Faction ?? RaidFaction.None;
    }

    private void DrawCampaignIconLabel(
        Texture2D? icon,
        string text,
        Vector2 position,
        float scale,
        Color textColor,
        int iconSize = 18,
        Color? iconTint = null,
        float maxWidth = 0f)
    {
        float textX = position.X;
        float textMaxWidth = maxWidth;
        if (icon != null)
        {
            float lineH = _font.GetLineHeight(scale);
            int iconY = (int)MathF.Round(position.Y + (lineH - iconSize) * 0.5f);
            Rectangle iconRect = new((int)position.X, iconY, iconSize, iconSize);
            _uiSkin.DrawIconFit(_spriteBatch, icon, iconRect, iconTint ?? Color.White);
            textX += iconSize + 6;
            if (textMaxWidth > 0f)
            {
                textMaxWidth = MathF.Max(24f, textMaxWidth - iconSize - 6);
            }
        }
        if (textMaxWidth > 0f)
        {
            _font.DrawFitted(
                _spriteBatch,
                text,
                new Vector2(textX, position.Y),
                textMaxWidth,
                scale,
                textColor,
                false,
                true);
        }
        else
        {
            _font.Draw(
                _spriteBatch,
                text,
                new Vector2(textX, position.Y),
                scale,
                textColor,
                false,
                true);
        }
    }

    private void DrawCampaignResourceStrip(
        Vector2 position,
        float scale,
        Color textColor,
        bool includeInsurance = false,
        int iconSize = 16)
    {
        float x = position.X;
        float y = position.Y;
        float lineH = _font.GetLineHeight(scale);

        (Texture2D? Icon, string Label)[] entries = includeInsurance
            ? new (Texture2D?, string)[]
            {
                (_uiSkin.IconIronIngot, _campaignRaid.CarriedIron.ToString()),
                (_uiSkin.IconGoldIngot, _campaignRaid.CarriedGold.ToString()),
                (_uiSkin.IconDiamond, _campaignRaid.CarriedDiamond.ToString()),
                (_uiSkin.IconInsuranceVoucher, "凭证 " + _campaignProgress.InsuranceTokens)
            }
            : new (Texture2D?, string)[]
            {
                (_uiSkin.IconIronIngot, "铁 " + _campaignRaid.CarriedIron),
                (_uiSkin.IconGoldIngot, "金 " + _campaignRaid.CarriedGold),
                (_uiSkin.IconDiamond, "钻 " + _campaignRaid.CarriedDiamond)
            };

        for (int i = 0; i < entries.Length; i++)
        {
            Texture2D? icon = entries[i].Icon;
            string label = entries[i].Label;
            if (icon != null)
            {
                int iconY = (int)MathF.Round(y + (lineH - iconSize) * 0.5f);
                _uiSkin.DrawIconFit(
                    _spriteBatch,
                    icon,
                    new Rectangle((int)x, iconY, iconSize, iconSize),
                    Color.White);
                x += iconSize + 5;
            }
            _font.Draw(
                _spriteBatch,
                label,
                new Vector2(x, y),
                scale,
                textColor,
                false,
                true);
            x += MathF.Max(50f, _font.Measure(label, scale).X + 18f);
        }
    }

    private void DrawCampaignRaidHud()
    {
        if (!_campaignRaid.IsFinished && _campaignRaid.HealthRatio < 0.30f)
        {
            _uiSkin.DrawLowHealthVignette(
                _spriteBatch,
                _pixel,
                ScreenWidth,
                ScreenHeight,
                _campaignRaid.HealthRatio,
                1f);
        }

        CampaignRaidActor player = _campaignRaid.Player;
        RaidFaction faction = GetActiveCampaignFaction();
        Texture2D? factionEmblem = _uiSkin.GetFactionEmblem(faction);
        Rectangle healthPanel = new(16, 16, 368, 120);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, healthPanel, 0.96f, borderPixels: 16);

        float titleX = healthPanel.X + 16;
        if (factionEmblem != null)
        {
            _uiSkin.DrawIconFit(
                _spriteBatch,
                factionEmblem,
                new Rectangle(healthPanel.X + 14, healthPanel.Y + 10, 20, 20),
                Color.White);
            titleX += 26;
        }
        _font.DrawFitted(
            _spriteBatch,
            _campaignRaid.Chapter?.Name ?? "战役任务",
            new Vector2(titleX, healthPanel.Y + 12),
            healthPanel.Right - 14 - titleX,
            0.88f,
            UiTheme.TarnishedGold,
            false,
            true);

        Rectangle hpRect = new(healthPanel.X + 16, healthPanel.Y + 38, 336, 20);
        _uiSkin.DrawHpBar(_spriteBatch, _pixel, hpRect, _campaignRaid.HealthRatio, _uiAnim.CampaignHpTrail, 1f);
        _font.DrawInBox(
            _spriteBatch,
            ((int)Math.Ceiling(player.Health)) + " / " + ((int)player.MaxHealth),
            hpRect,
            0.82f,
            UiTheme.BoneWhite,
            TextAlign.Center,
            paddingX: 8f,
            shadow: true);

        Texture2D? armorIcon = _uiSkin.GetCampaignArmorIcon(_campaignRaid.Equipment.Armor)
            ?? _uiSkin.GetArmorIcon(_campaignRaid.ArmorLevel);
        int barX = healthPanel.X + 16;
        int barW = 336;
        if (armorIcon != null)
        {
            _uiSkin.DrawIconFit(
                _spriteBatch,
                armorIcon,
                new Rectangle(healthPanel.X + 16, healthPanel.Y + 62, 22, 22),
                Color.White);
            barX += 28;
            barW -= 28;
        }
        DrawCampaignBar(
            new Rectangle(barX, healthPanel.Y + 63, barW, 11),
            MathHelper.Clamp(player.Armor / 100f, 0f, 1f),
            UiTheme.SoulCyan,
            string.Empty);
        DrawCampaignBar(
            new Rectangle(barX, healthPanel.Y + 78, barW, 9),
            _campaignRaid.Stamina / 100f,
            UiTheme.TarnishedGold,
            string.Empty);
        _font.Draw(
            _spriteBatch,
            "护甲 Lv" + _campaignRaid.ArmorLevel +
            " (" + ((int)Math.Ceiling(player.Armor)) + ")" +
            "    体力 " + ((int)_campaignRaid.Stamina),
            new Vector2(healthPanel.X + 16, healthPanel.Y + 95),
            0.72f,
            UiTheme.TextMuted,
            false,
            true);

        TimeSpan remaining = TimeSpan.FromSeconds(Math.Max(0f, _campaignRaid.TimeRemaining));
        string timeText = remaining.Minutes.ToString("00") + ":" + remaining.Seconds.ToString("00");
        Rectangle timer = new(ScreenWidth / 2 - 112, 16, 224, 50);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, timer, 0.96f, borderPixels: 14);
        _font.Draw(
            _spriteBatch,
            "撤离剩余 " + timeText,
            timer.Center.ToVector2(),
            1.02f,
            _campaignRaid.TimeRemaining <= 60f ? UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.BoneWhite, 0.3f) : UiTheme.BoneWhite,
            true,
            true);

        Rectangle objectivePanel = new(ScreenWidth - 446, 16, 430, 198);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, objectivePanel, 0.96f, borderPixels: 16);
        _font.Draw(
            _spriteBatch,
            CampaignMapInfo.Name(_campaignRaid.SelectedMapStyle),
            new Vector2(objectivePanel.X + 16, objectivePanel.Y + 13),
            0.8f,
            UiTheme.TarnishedGold,
            false,
            true);
        _font.DrawFitted(
            _spriteBatch,
            !_campaignRaid.TaskMapMatches
                ? "地图不匹配 · 本局不会结算任务"
                : _campaignRaid.MissionComplete
                    ? "任务完成 · 前往撤离点"
                    : "当前目标：" + (_campaignRaid.Chapter?.Name ?? "--"),
            new Vector2(objectivePanel.X + 16, objectivePanel.Y + 40),
            objectivePanel.Width - 32,
            0.9f,
            !_campaignRaid.TaskMapMatches
                ? UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.BoneWhite, 0.25f)
                : _campaignRaid.MissionComplete
                    ? UiTheme.Green
                    : UiTheme.BoneWhite,
            false,
            true);
        DrawWrappedText(
            _campaignRaid.GetObjectiveText(),
            new Vector2(objectivePanel.X + 16, objectivePanel.Y + 67),
            objectivePanel.Width - 32,
            0.88f,
            UiTheme.Text,
            2);
        DrawCampaignIconLabel(
            _uiSkin.IconSupplyCrate,
            "背包 " + _campaignRaid.Inventory.Count + "/" +
            _campaignRaid.InventoryCapacity +
            "    数据 " + _campaignRaid.InventoryValue,
            new Vector2(objectivePanel.X + 16, objectivePanel.Bottom - 50),
            0.82f,
            UiTheme.TarnishedGold,
            16);
        DrawCampaignResourceStrip(
            new Vector2(objectivePanel.X + 16, objectivePanel.Bottom - 26),
            0.78f,
            UiTheme.TextMuted,
            false,
            15);

        if (_campaignRaid.TrackedTimer > 0f)
        {
            Rectangle tracked = new(ScreenWidth / 2 - 170, 74, 340, 38);
            float statusUnfurl = GetCampaignBannerUnfurl(_campaignStatusBannerElapsed);
            float textAlpha = Math.Clamp((statusUnfurl - 0.2f) / 0.8f, 0f, 1f);
            _uiSkin.DrawEventBannerUnfurl(
                _spriteBatch,
                _pixel,
                tracked,
                statusUnfurl,
                0.96f,
                UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.35f));
            if (textAlpha > 0.01f)
            {
                _font.DrawInBox(
                    _spriteBatch,
                    "查 IP · 被定位 " + _campaignRaid.TrackedTimer.ToString("0") + "s",
                    tracked,
                    0.9f,
                    UiTheme.BoneWhite * textAlpha,
                    TextAlign.Center,
                    paddingX: 16f,
                    shadow: true);
            }
        }
        else if (_campaignRaid.SlowTimer > 0f)
        {
            Rectangle slowed = new(ScreenWidth / 2 - 170, 74, 340, 38);
            float statusUnfurl = GetCampaignBannerUnfurl(_campaignStatusBannerElapsed);
            float textAlpha = Math.Clamp((statusUnfurl - 0.2f) / 0.8f, 0f, 1f);
            _uiSkin.DrawEventBannerUnfurl(
                _spriteBatch,
                _pixel,
                slowed,
                statusUnfurl,
                0.96f,
                UiTheme.Mix(Color.White, UiTheme.SoulCyan, 0.28f));
            if (textAlpha > 0.01f)
            {
                _font.DrawInBox(
                    _spriteBatch,
                    "明天再搞 · 移速 -20%  " + _campaignRaid.SlowTimer.ToString("0") + "s",
                    slowed,
                    0.86f,
                    UiTheme.SoulCyan * textAlpha,
                    TextAlign.Center,
                    paddingX: 16f,
                    shadow: true);
            }
        }

        DrawCampaignHotbar();
        DrawCampaignInteractionPrompt();

        int debuffY = healthPanel.Bottom + 10;
        if (_campaignRaid.HasHeavyTrainPart)
        {
            Rectangle heavyTag = new(healthPanel.X, debuffY, healthPanel.Width, 34);
            _spriteBatch.Draw(_pixel, heavyTag, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.88f));
            _spriteBatch.Draw(_pixel, new Rectangle(heavyTag.X, heavyTag.Y, 4, heavyTag.Height), UiTheme.CrimsonBlood);
            _spriteBatch.Draw(_pixel, new Rectangle(heavyTag.X, heavyTag.Y, heavyTag.Width, 1), UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.72f));
            _spriteBatch.Draw(_pixel, new Rectangle(heavyTag.X, heavyTag.Bottom - 1, heavyTag.Width, 1), UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.72f));
            _spriteBatch.Draw(_pixel, new Rectangle(heavyTag.Right - 1, heavyTag.Y, 1, heavyTag.Height), UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.72f));
            DrawCampaignIconLabel(
                _uiSkin.GetCampaignLootSprite(RaidLootKind.TrainPart),
                "重度负重：移速 -15%",
                new Vector2(heavyTag.X + 12, heavyTag.Y + 7),
                0.82f,
                UiTheme.Mix(UiTheme.TarnishedGold, UiTheme.CrimsonBlood, 0.28f),
                18,
                maxWidth: heavyTag.Width - 22);
            debuffY += 40;
        }
        if (_campaignRaid.HasIpDatabase)
        {
            Rectangle ipTag = new(healthPanel.X, debuffY, healthPanel.Width, 34);
            _spriteBatch.Draw(_pixel, ipTag, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.88f));
            _spriteBatch.Draw(_pixel, new Rectangle(ipTag.X, ipTag.Y, 4, ipTag.Height), UiTheme.CrimsonBlood);
            _spriteBatch.Draw(_pixel, new Rectangle(ipTag.X, ipTag.Y, ipTag.Width, 1), UiTheme.WithAlpha(UiTheme.CrimsonBlood, 0.85f));
            _spriteBatch.Draw(_pixel, new Rectangle(ipTag.X, ipTag.Bottom - 1, ipTag.Width, 1), UiTheme.WithAlpha(UiTheme.CrimsonBlood, 0.85f));
            _spriteBatch.Draw(_pixel, new Rectangle(ipTag.Right - 1, ipTag.Y, 1, ipTag.Height), UiTheme.WithAlpha(UiTheme.CrimsonBlood, 0.85f));
            DrawCampaignIconLabel(
                _uiSkin.GetCampaignLootSprite(RaidLootKind.IpDatabase),
                $"IP 定位打击：{_campaignRaid.IpStrikeTimer:0.0}s · 撤离 +{_campaignRaid.ExtraExtractionSeconds:0}s",
                new Vector2(ipTag.X + 12, ipTag.Y + 7),
                0.78f,
                UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.BoneWhite, 0.28f),
                18,
                maxWidth: ipTag.Width - 22);
            debuffY += 40;
        }

        if (_campaignRaid.MessageTimer > 0f)
        {
            Rectangle message = new(ScreenWidth / 2 - 280, 120, 560, 48);
            bool isDangerEvent = _campaignRaid.Message.Contains("查 IP") ||
                                 _campaignRaid.Message.Contains("一个人开火车") ||
                                 _campaignRaid.Message.Contains("明天再搞") ||
                                 _campaignRaid.Message.Contains("伏击");
            Color? bannerTint = isDangerEvent
                ? UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.28f)
                : null;
            float messageUnfurl = GetCampaignBannerUnfurl(_campaignMessageBannerElapsed);
            float textAlpha = Math.Clamp((messageUnfurl - 0.2f) / 0.8f, 0f, 1f);
            _uiSkin.DrawEventBannerUnfurl(_spriteBatch, _pixel, message, messageUnfurl, 0.96f, bannerTint);
            if (textAlpha > 0.01f)
            {
                _font.DrawInBox(
                    _spriteBatch,
                    _campaignRaid.Message,
                    message,
                    0.88f,
                    (isDangerEvent ? UiTheme.TarnishedGold : UiTheme.BoneWhite) * textAlpha,
                    TextAlign.Center,
                    paddingX: 20f,
                    shadow: true);
            }
        }

        if (_campaignRaid.LedgerAlertTimer > 0f)
        {
            int ledgerBannerY = _campaignRaid.MessageTimer > 0f ? 174 : 120;
            Rectangle ledgerBanner = new(ScreenWidth / 2 - 270, ledgerBannerY, 540, 42);
            float ledgerUnfurl = GetCampaignBannerUnfurl(_campaignLedgerBannerElapsed);
            float textAlpha = Math.Clamp((ledgerUnfurl - 0.2f) / 0.8f, 0f, 1f);
            _uiSkin.DrawEventBannerUnfurl(
                _spriteBatch,
                _pixel,
                ledgerBanner,
                ledgerUnfurl,
                0.96f,
                UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.35f));
            if (textAlpha > 0.01f)
            {
                _font.DrawInBox(
                    _spriteBatch,
                    $"黑市账本警报：敌人正在围剿（{_campaignRaid.LedgerAlertTimer:0.0}s）",
                    ledgerBanner,
                    0.88f,
                    UiTheme.TarnishedGold * textAlpha,
                    TextAlign.Center,
                    paddingX: 20f,
                    shadow: true);
            }
        }

        bool hasFullscreenOverlay = _campaignBackpackOpen ||
                                    _campaignMapOverlayOpen ||
                                    _campaignTaskOverlayOpen ||
                                    _campaignPauseOpen ||
                                    _campaignRaid.IsFinished;
        if (!hasFullscreenOverlay && _campaignRaid.ActiveRadioDialogue != null)
        {
            float radioElapsed = Math.Max(0f, 6.5f - _campaignRaid.ActiveRadioTimer);
            string radioText = _campaignRaid.ActiveRadioDialogue.Text ?? string.Empty;
            int radioVisible = Math.Clamp((int)(radioElapsed * 42f), 1, Math.Max(1, radioText.Length));
            float radioEnter = UiAnimator.EaseOutCubic(Math.Clamp(radioElapsed / 0.22f, 0f, 1f));
            _uiSkin.DrawDialogueBox(
                _spriteBatch,
                _pixel,
                _font,
                ScreenWidth,
                ScreenHeight,
                _campaignRaid.ActiveRadioDialogue,
                "[H] 跳过电台",
                0.92f,
                radioVisible,
                radioEnter);
        }
    }

    private void DrawCampaignBar(Rectangle bounds, float ratio, Color color, string text)
    {
        _spriteBatch.Draw(_pixel, bounds, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.92f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(
                bounds.X + 1,
                bounds.Y + 1,
                (int)((bounds.Width - 2) * MathHelper.Clamp(ratio, 0f, 1f)),
                Math.Max(1, bounds.Height - 2)),
            color);
        Color border = UiTheme.WithAlpha(UiTheme.Border, 0.72f);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), border);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), border);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, 1, bounds.Height), border);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - 1, bounds.Y, 1, bounds.Height), border);
        if (!string.IsNullOrEmpty(text))
        {
            _font.Draw(
                _spriteBatch,
                text,
                bounds.Center.ToVector2(),
                bounds.Height >= 18 ? 0.84f : 0.66f,
                UiTheme.BoneWhite,
                true,
                true);
        }
    }

    private Texture2D? GetCampaignHotbarIcon(int slot)
    {
        return slot switch
        {
            0 or 1 or 2 => _uiSkin.GetCampaignWeaponIcon(_campaignRaid.GetWeaponSlot(slot)),
            3 => _uiSkin.IconGoldenApple,
            4 => _uiSkin.IconSpyDetector,
            5 => _uiSkin.IconTnt,
            6 => _uiSkin.IconFireball,
            _ => null
        };
    }

    private void DrawCampaignHotbar()
    {
        string[] labels =
        {
            CampaignHotbarWeaponLabel(0),
            CampaignHotbarWeaponLabel(1),
            CampaignHotbarWeaponLabel(2),
            "苹果",
            "识破",
            "TNT",
            "烈焰"
        };
        int hovered = GetCampaignHotbarHoveredIndex(Mouse.GetState());
        for (int i = 0; i < 7; i++)
        {
            Rectangle baseSlot = GetCampaignHotbarBounds(i);
            int lift = _uiAnim.GetCampaignHotbarLift(i);
            Rectangle slot = new(baseSlot.X, baseSlot.Y - lift, baseSlot.Width, baseSlot.Height);
            bool selected = _campaignRaid.SelectedSlot == i;
            bool available = i switch
            {
                0 or 1 or 2 =>
                    _campaignRaid.GetWeaponSlot(i) != CampaignWeaponKind.None,
                3 => _campaignRaid.GoldenApples > 0,
                4 => _campaignRaid.SpyDetectorUses > 0,
                5 => _campaignRaid.Tnt > 0,
                6 => _campaignRaid.Fireballs > 0,
                _ => false
            };
            UiSlotStyle style = selected
                ? UiSlotStyle.Selected
                : i == 4 && (_campaignRaid.ScanRevealTimer > 0f || available)
                    ? UiSlotStyle.Soul
                    : UiSlotStyle.Normal;
            Texture2D? icon = GetCampaignHotbarIcon(i);
            Color iconTint = available
                ? Color.White
                : UiTheme.WithAlpha(UiTheme.TextMuted, 0.4f);

            _uiSkin.DrawSlot(
                _spriteBatch,
                _pixel,
                slot,
                style,
                icon,
                hovered == i || selected ? 1f : 0.94f,
                iconPadding: 10,
                iconTint: iconTint);

            if (hovered == i && !selected)
            {
                Color hoverEdge = UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.7f);
                _spriteBatch.Draw(_pixel, new Rectangle(slot.X, slot.Y, slot.Width, 1), hoverEdge);
                _spriteBatch.Draw(_pixel, new Rectangle(slot.X, slot.Bottom - 1, slot.Width, 1), hoverEdge);
                _spriteBatch.Draw(_pixel, new Rectangle(slot.X, slot.Y, 1, slot.Height), hoverEdge);
                _spriteBatch.Draw(_pixel, new Rectangle(slot.Right - 1, slot.Y, 1, slot.Height), hoverEdge);
            }

            float cooldownRatio = 0f;
            if (selected && _campaignRaid.Player.FireCooldown > 0f)
            {
                float maxCooldown = GetCampaignSlotMaxCooldown(i);
                cooldownRatio = Math.Clamp(_campaignRaid.Player.FireCooldown / maxCooldown, 0f, 1f);
            }
            if (i == 4 && _campaignRaid.ScanRevealTimer > 0f)
            {
                cooldownRatio = MathF.Max(
                    cooldownRatio,
                    Math.Clamp(_campaignRaid.ScanRevealTimer / 6f, 0f, 1f));
            }
            if (cooldownRatio > 0f)
            {
                _uiSkin.DrawCooldownWipe(_spriteBatch, _pixel, slot, cooldownRatio);
            }

            _font.Draw(
                _spriteBatch,
                (i + 1).ToString(),
                new Vector2(slot.X + 5, slot.Y + 3),
                0.6f,
                selected ? UiTheme.TarnishedGold : UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                labels[i],
                new Vector2(slot.Center.X, slot.Bottom - 9),
                slot.Width - 6,
                labels[i].Length > 3 ? 0.56f : 0.62f,
                available
                    ? (selected ? UiTheme.BoneWhite : UiTheme.Text)
                    : UiTheme.WithAlpha(UiTheme.TextMuted, 0.55f),
                true,
                true,
                minScale: 0.48f);
            string count = CampaignHotbarCount(i);
            if (count.Length > 0)
            {
                DrawTextRightAligned(
                    count,
                    slot.Right - 4,
                    slot.Y + 3,
                    0.64f,
                    i == 4 && _campaignRaid.ScanRevealTimer > 0f ? UiTheme.SoulCyan : UiTheme.TarnishedGold,
                    true,
                    maxWidth: slot.Width - 20);
            }
        }
    }

    private float GetCampaignSlotMaxCooldown(int slot)
    {
        if (slot is 0 or 1 or 2)
        {
            return _campaignRaid.GetWeaponSlot(slot) switch
            {
                CampaignWeaponKind.Bow => 0.48f,
                CampaignWeaponKind.Rifle => _campaignRaid.RifleLevel switch
                {
                    2 => 0.16f,
                    1 => 0.20f,
                    _ => 0.27f
                },
                CampaignWeaponKind.HeavyRifle => _campaignRaid.RifleLevel switch
                {
                    2 => 0.16f,
                    1 => 0.20f,
                    _ => 0.27f
                },
                _ => 0.48f
            };
        }

        return slot switch
        {
            3 => 0.50f,
            4 => 0.80f,
            5 => 0.90f,
            6 => 0.72f,
            _ => 0.48f
        };
    }

    private string CampaignHotbarWeaponLabel(int slot)
    {
        CampaignWeaponKind weapon = _campaignRaid.GetWeaponSlot(slot);
        return weapon switch
        {
            CampaignWeaponKind.StoneSword => "石剑",
            CampaignWeaponKind.IronSword => "铁剑",
            CampaignWeaponKind.DiamondSword => "钻剑",
            CampaignWeaponKind.Bow => "弓",
            CampaignWeaponKind.Rifle => "步枪",
            CampaignWeaponKind.HeavyRifle => "重枪",
            _ => "空栏"
        };
    }

    private Color CampaignHotbarColor(int slot)
    {
        if (slot is 0 or 1 or 2)
        {
            return CampaignEquipmentVariantColor(
                1,
                (int)_campaignRaid.GetWeaponSlot(slot));
        }
        return slot switch
        {
            3 => UiTheme.TarnishedGold,
            4 => UiTheme.SoulCyan,
            5 => UiTheme.CrimsonBlood,
            _ => UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.TarnishedGold, 0.5f)
        };
    }

    private string CampaignHotbarCount(int slot)
    {
        if (slot is 0 or 1 or 2)
        {
            return _campaignRaid.GetWeaponSlot(slot) switch
            {
                CampaignWeaponKind.Bow => _campaignRaid.Arrows.ToString(),
                CampaignWeaponKind.Rifle => _campaignRaid.RifleAmmo.ToString(),
                CampaignWeaponKind.HeavyRifle => _campaignRaid.RifleAmmo.ToString(),
                CampaignWeaponKind.None => string.Empty,
                CampaignWeaponKind.StoneSword => "L1",
                CampaignWeaponKind.IronSword => "L2",
                CampaignWeaponKind.DiamondSword => "L3",
                _ => string.Empty
            };
        }
        return slot switch
        {
            3 => _campaignRaid.GoldenApples.ToString(),
            4 => _campaignRaid.SpyDetectorUses.ToString(),
            5 => _campaignRaid.Tnt.ToString(),
            6 => _campaignRaid.Fireballs.ToString(),
            _ => string.Empty
        };
    }

    private void DrawCampaignInteractionPrompt()
    {
        string text = string.Empty;
        bool isExtraction = false;
        bool hasProgress = false;
        float progress = 0f;
        Color fillColor = UiTheme.TarnishedGold;

        if (_campaignRaid.ActiveLoot != null && !_campaignRaid.IsFinished)
        {
            hasProgress = _campaignRaid.SearchProgress > 0f;
            progress = Math.Clamp(_campaignRaid.SearchProgress / 1.35f, 0f, 1f);
            fillColor = _campaignRaid.ActiveLoot.Kind is RaidLootKind.ServerLog or
                RaidLootKind.IpDatabase or
                RaidLootKind.DataShard or
                RaidLootKind.PhoneRecording
                ? UiTheme.SoulCyan
                : UiTheme.TarnishedGold;
            text = hasProgress
                ? "搜刮中 " + (progress * 100f).ToString("0") + "%"
                : "按住 E 搜刮：" + _campaignRaid.ActiveLoot.Label;
        }
        else if (_campaignRaid.ActiveExtraction != null && !_campaignRaid.IsFinished)
        {
            isExtraction = true;
            float totalExtractSeconds = 5.0f + _campaignRaid.ExtraExtractionSeconds;
            hasProgress = _campaignRaid.ExtractionProgress > 0f;
            progress = Math.Clamp(_campaignRaid.ExtractionProgress / Math.Max(0.1f, totalExtractSeconds), 0f, 1f);
            fillColor = UiTheme.Green;
            text = hasProgress
                ? "撤离中 " + _campaignRaid.ExtractionProgress.ToString("0.0") + " / " + totalExtractSeconds.ToString("0.0")
                : "按住 E 从 " + _campaignRaid.ActiveExtraction.Name + " 撤离";
        }
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        Rectangle prompt = hasProgress
            ? new Rectangle(ScreenWidth / 2 - 260, ScreenHeight - 154, 520, 58)
            : new Rectangle(ScreenWidth / 2 - 260, ScreenHeight - 144, 520, 48);
        float promptUnfurl = GetCampaignBannerUnfurl(_campaignPromptBannerElapsed);
        float textAlpha = Math.Clamp((promptUnfurl - 0.2f) / 0.8f, 0f, 1f);
        _uiSkin.DrawEventBannerUnfurl(
            _spriteBatch,
            _pixel,
            prompt,
            promptUnfurl,
            0.96f,
            isExtraction ? UiTheme.Mix(Color.White, UiTheme.Green, 0.25f) : null);
        if (textAlpha > 0.01f)
        {
            Vector2 textPos = hasProgress
                ? new Vector2(prompt.Center.X, prompt.Y + 20)
                : prompt.Center.ToVector2();
            _font.DrawFitted(
                _spriteBatch,
                text,
                textPos,
                prompt.Width - 36,
                0.9f,
                (isExtraction ? UiTheme.Green : UiTheme.BoneWhite) * textAlpha,
                true,
                true);
        }

        if (hasProgress && promptUnfurl >= 0.35f)
        {
            Rectangle barRect = new(prompt.X + 26, prompt.Bottom - 18, prompt.Width - 52, 10);
            _uiSkin.DrawProgressBarWithShimmer(_spriteBatch, _pixel, barRect, progress, fillColor, 0.96f);
        }
    }

    private void DrawCampaignDamageVignette()
    {
        float flash = MathHelper.Clamp(_campaignRaid.HitFlash / 0.2f, 0f, 1f);
        if (flash <= 0f)
        {
            return;
        }
        Color color = UiTheme.CrimsonBlood * (flash * 0.42f);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, 18), color);
        _spriteBatch.Draw(_pixel, new Rectangle(0, ScreenHeight - 18, ScreenWidth, 18), color);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, 18, ScreenHeight), color);
        _spriteBatch.Draw(_pixel, new Rectangle(ScreenWidth - 18, 0, 18, ScreenHeight), color);
    }

    private void DrawCampaignScoreboard()
    {
        Rectangle panel = new(250, 92, 780, 526);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f, borderPixels: 20);
        _font.Draw(
            _spriteBatch,
            "战术情报",
            new Vector2(panel.Center.X, panel.Y + 20),
            1.8f,
            UiTheme.BoneWhite,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "地图：" + CampaignMapInfo.Name(_campaignRaid.SelectedMapStyle) +
            "    撤离：" + (_campaignRaid.Chapter?.ExtractionName ?? "--"),
            new Vector2(panel.X + 26, panel.Y + 66),
            0.86f,
            UiTheme.TarnishedGold,
            false,
            true);
        _font.DrawFitted(
            _spriteBatch,
            "任务：" + _campaignRaid.GetObjectiveText(),
            new Vector2(panel.X + 26, panel.Y + 96),
            panel.Width - 52,
            0.86f,
            _campaignRaid.MissionComplete ? UiTheme.Green : UiTheme.BoneWhite,
            false,
            true);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 24, panel.Y + 130, panel.Width - 48, 1),
            UiTheme.WithAlpha(UiTheme.Border, 0.6f));
        _font.Draw(
            _spriteBatch,
            "敌对人员",
            new Vector2(panel.X + 26, panel.Y + 148),
            0.86f,
            UiTheme.TextMuted,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            "阵营",
            new Vector2(panel.X + 360, panel.Y + 148),
            0.86f,
            UiTheme.TextMuted,
            false,
            true);
        DrawTextRightAligned(
            "状态",
            panel.Right - 32,
            panel.Y + 148,
            0.86f,
            UiTheme.TextMuted,
            true);

        CampaignRaidActor[] actors = _campaignRaid.Actors.Take(9).ToArray();
        for (int i = 0; i < actors.Length; i++)
        {
            CampaignRaidActor actor = actors[i];
            float y = panel.Y + 182 + i * 32;
            Color color = CampaignFactionColor(actor.Faction);
            _font.DrawFitted(_spriteBatch, actor.Name, new Vector2(panel.X + 32, y), 308f, 0.84f, UiTheme.BoneWhite, false, true);
            DrawCampaignIconLabel(
                _uiSkin.GetFactionEmblem(actor.Faction),
                RaidFactionName(actor.Faction),
                new Vector2(panel.X + 356, y),
                0.84f,
                color,
                18);
            DrawTextRightAligned(
                actor.Alive ? "存活" : "已击倒",
                panel.Right - 32,
                y,
                0.82f,
                actor.Alive ? UiTheme.TextMuted : UiTheme.Green,
                true);
        }
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 24, panel.Bottom - 54, panel.Width - 48, 1),
            UiTheme.WithAlpha(UiTheme.Border, 0.5f));
        DrawCampaignIconLabel(
            _uiSkin.IconSupplyCrate,
            "背包 " + _campaignRaid.Inventory.Count + "/" + _campaignRaid.InventoryCapacity +
            "    数据价值 " + _campaignRaid.InventoryValue,
            new Vector2(panel.X + 32, panel.Bottom - 38),
            0.84f,
            UiTheme.TarnishedGold,
            18);
        DrawCampaignResourceStrip(
            new Vector2(panel.X + 430, panel.Bottom - 38),
            0.82f,
            UiTheme.BoneWhite,
            false,
            16);
    }

    private static string RaidFactionName(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => "清算者",
            RaidFaction.FurryGuard => "福瑞卫队",
            RaidFaction.Scavengers => "拾荒者",
            _ => "系统"
        };
    }

    private void DrawCampaignPauseMenu()
    {
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.75f));
        Rectangle panel = UiAnimator.ScaleRectCentered(new Rectangle(390, 154, 500, 380), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f, borderPixels: 20);
        _font.Draw(
            _spriteBatch,
            "撤离暂停",
            new Vector2(panel.Center.X, panel.Y + 28),
            2.2f,
            UiTheme.BoneWhite,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "注意：放弃撤离会失去本次装备",
            new Vector2(panel.Center.X, panel.Y + 82),
            0.9f,
            UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.BoneWhite, 0.28f),
            true,
            true);
        string[] items = { "继续撤离", "放弃行动", "返回主菜单" };
        for (int i = 0; i < items.Length; i++)
        {
            Rectangle bounds = new(panel.X + 64, panel.Y + 126 + i * 64, panel.Width - 128, 48);
            bool selected = _campaignPauseSelection == i;
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, selected, 0.96f);
            _font.DrawInBox(
                _spriteBatch,
                items[i],
                bounds,
                selected ? 1.2f : 1.06f,
                selected ? UiTheme.TarnishedGold : UiTheme.BoneWhite,
                TextAlign.Center,
                paddingX: 16f,
                shadow: true);
        }
    }

    private void DrawCampaignBackpack()
    {
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
        Rectangle panel = UiAnimator.ScaleRectCentered(new Rectangle(120, 78, 1040, 564), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f, borderPixels: 20);
        RaidFaction faction = GetActiveCampaignFaction();
        Texture2D? factionEmblem = _uiSkin.GetFactionEmblem(faction);
        float headerX = panel.X + 28;
        if (factionEmblem != null)
        {
            _uiSkin.DrawIconFit(
                _spriteBatch,
                factionEmblem,
                new Rectangle(panel.X + 26, panel.Y + 20, 30, 30),
                Color.White);
            headerX += 38;
        }
        _font.Draw(
            _spriteBatch,
            "背包",
            new Vector2(headerX, panel.Y + 20),
            1.9f,
            UiTheme.BoneWhite,
            false,
            true);
        DrawTextRightAligned(
            "Tab / ESC 关闭   世界已暂停",
            panel.Right - 26,
            panel.Y + 28,
            0.78f,
            UiTheme.TextMuted,
            true);

        Rectangle equipment = new(panel.X + 24, panel.Y + 72, 330, 278);
        Rectangle inventory = new(panel.X + 374, panel.Y + 72, Math.Max(200, panel.Width - 398), Math.Max(200, panel.Height - 98));
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, equipment, 0.95f, borderPixels: 14);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, inventory, 0.95f, borderPixels: 14);
        _font.Draw(
            _spriteBatch,
            "当前装备",
            new Vector2(equipment.X + 16, equipment.Y + 12),
            0.9f,
            UiTheme.TarnishedGold,
            false,
            true);

        Texture2D? armorIcon = _uiSkin.GetCampaignArmorIcon(_campaignRaid.Equipment.Armor)
            ?? _uiSkin.GetArmorIcon(_campaignRaid.ArmorLevel);
        Texture2D? supplyIcon = _uiSkin.GetCampaignSupplyIcon(_campaignRaid.Equipment.Supplies)
            ?? _uiSkin.IconSupplyCrate;
        (Texture2D? Icon, string Text, Color Color)[] equipmentRows =
        {
            (armorIcon, "护甲：" + CampaignEquipmentSlotItemName(0) + " · " + CampaignEquipmentSlotItemDetail(0), UiTheme.BoneWhite),
            (_uiSkin.GetCampaignWeaponIcon(_campaignRaid.GetWeaponSlot(0)), "武器 1：" + CampaignWeaponSlotDisplay(0), UiTheme.BoneWhite),
            (_uiSkin.GetCampaignWeaponIcon(_campaignRaid.GetWeaponSlot(1)), "武器 2：" + CampaignWeaponSlotDisplay(1), UiTheme.BoneWhite),
            (_uiSkin.GetCampaignWeaponIcon(_campaignRaid.GetWeaponSlot(2)), "武器 3：" + CampaignWeaponSlotDisplay(2), UiTheme.BoneWhite),
            (supplyIcon, "补给：" + CampaignEquipmentSlotItemName(4), UiTheme.BoneWhite),
            (_uiSkin.IconInsuranceVoucher, "保险：" + (_campaignProgress.InsuranceEnabled ? "开启" : "关闭") + " · 凭证 " + _campaignProgress.InsuranceTokens, _campaignProgress.InsuranceEnabled ? UiTheme.TarnishedGold : UiTheme.TextMuted),
            (null, "生命：" + (int)Math.Ceiling(_campaignRaid.Player.Health) + " / " + (int)_campaignRaid.Player.MaxHealth, _campaignRaid.HealthRatio < 0.35f ? UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.BoneWhite, 0.25f) : UiTheme.BoneWhite),
            (_uiSkin.IconArrows, "弹药：箭 " + _campaignRaid.Arrows + " / 枪 " + _campaignRaid.RifleAmmo, UiTheme.TextMuted)
        };
        for (int i = 0; i < equipmentRows.Length; i++)
        {
            DrawCampaignIconLabel(
                equipmentRows[i].Icon,
                equipmentRows[i].Text,
                new Vector2(equipment.X + 18, equipment.Y + 44 + i * 28),
                0.76f,
                equipmentRows[i].Color,
                18,
                maxWidth: equipment.Width - 36);
        }

        _font.Draw(
            _spriteBatch,
            "战利品与资源",
            new Vector2(inventory.X + 16, inventory.Y + 12),
            0.9f,
            UiTheme.TarnishedGold,
            false,
            true);
        List<(RaidLootKind Kind, int Count)> lootGroups = _campaignRaid.Inventory
            .GroupBy(kind => kind)
            .Select(group => (group.Key, group.Count()))
            .ToList();
        if (lootGroups.Count == 0)
        {
            _font.Draw(
                _spriteBatch,
                "背包为空",
                new Vector2(inventory.X + 20, inventory.Y + 48),
                0.78f,
                UiTheme.TextMuted,
                false,
                true);
        }
        else
        {
            for (int i = 0; i < lootGroups.Count && i < 16; i++)
            {
                (RaidLootKind kind, int count) = lootGroups[i];
                int column = i % 2;
                int row = i / 2;
                int itemX = inventory.X + 20 + column * 300;
                int itemY = inventory.Y + 46 + row * 38;
                Texture2D? lootSprite = _uiSkin.GetCampaignLootSprite(kind);
                if (lootSprite != null)
                {
                    _uiSkin.DrawIconFit(
                        _spriteBatch,
                        lootSprite,
                        new Rectangle(itemX, itemY, 32, 32),
                        Color.White);
                }
                else
                {
                    _spriteBatch.Draw(
                        _pixel,
                        new Rectangle(itemX + 4, itemY + 4, 24, 24),
                        RaidLootInfo.Color(kind));
                }
                _font.DrawFitted(
                    _spriteBatch,
                    RaidLootInfo.Name(kind) + " x" + count,
                    new Vector2(itemX + 40, itemY + 8),
                    248f,
                    0.78f,
                    UiTheme.BoneWhite,
                    false,
                    true);
            }
        }
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(inventory.X + 16, inventory.Bottom - 68, inventory.Width - 32, 1),
            UiTheme.WithAlpha(UiTheme.Border, 0.55f));
        DrawCampaignIconLabel(
            _uiSkin.IconSupplyCrate,
            "容量 " + _campaignRaid.Inventory.Count + "/" +
            _campaignRaid.InventoryCapacity +
            "    数据价值 " + _campaignRaid.InventoryValue,
            new Vector2(inventory.X + 18, inventory.Bottom - 56),
            0.8f,
            UiTheme.TarnishedGold,
            18);
        DrawCampaignResourceStrip(
            new Vector2(inventory.X + 18, inventory.Bottom - 28),
            0.8f,
            UiTheme.BoneWhite,
            true,
            16);

        Rectangle consumables = new(panel.X + 24, panel.Y + 364, 330, Math.Max(120, panel.Height - 390));
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, consumables, 0.95f, borderPixels: 14);
        _font.Draw(
            _spriteBatch,
            "消耗品",
            new Vector2(consumables.X + 16, consumables.Y + 12),
            0.84f,
            UiTheme.TarnishedGold,
            false,
            true);
        (Texture2D? Icon, string Text, Color Color)[] consumableRows =
        {
            (_uiSkin.IconGoldenApple, "4  金苹果  " + _campaignRaid.GoldenApples, _campaignRaid.GoldenApples > 0 ? UiTheme.BoneWhite : UiTheme.TextMuted),
            (_uiSkin.IconSpyDetector, "5  间谍识破器  " + _campaignRaid.SpyDetectorUses, _campaignRaid.SpyDetectorUses > 0 ? UiTheme.SoulCyan : UiTheme.TextMuted),
            (_uiSkin.IconTnt, "6  TNT  " + _campaignRaid.Tnt, _campaignRaid.Tnt > 0 ? UiTheme.BoneWhite : UiTheme.TextMuted),
            (_uiSkin.IconFireball, "7  烈焰弹  " + _campaignRaid.Fireballs, _campaignRaid.Fireballs > 0 ? UiTheme.BoneWhite : UiTheme.TextMuted)
        };
        for (int i = 0; i < consumableRows.Length; i++)
        {
            DrawCampaignIconLabel(
                consumableRows[i].Icon,
                consumableRows[i].Text,
                new Vector2(consumables.X + 18, consumables.Y + 44 + i * 30),
                0.76f,
                consumableRows[i].Color,
                18);
        }
    }

    private string CampaignWeaponSlotDisplay(int slot)
    {
        CampaignWeaponKind weapon = _campaignRaid.GetWeaponSlot(slot);
        return weapon == CampaignWeaponKind.None
            ? "空"
            : CampaignEquipmentInfo.WeaponName(weapon);
    }

    private void DrawCampaignTacticalMap()
    {
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.75f));
        Rectangle panel = UiAnimator.ScaleRectCentered(new Rectangle(150, 48, 980, 620), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f, borderPixels: 20);
        MapStyle style = _campaignRaid.SelectedMapStyle;
        _font.Draw(
            _spriteBatch,
            CampaignMapInfo.Name(style),
            new Vector2(panel.X + 26, panel.Y + 18),
            1.55f,
            UiTheme.BoneWhite,
            false,
            true);
        DrawTextRightAligned(
            "危险等级 " + CampaignMapInfo.Danger(style) +
            "    M / ESC 关闭",
            panel.Right - 26,
            panel.Y + 24,
            0.78f,
            UiTheme.TextMuted,
            true);
        int viewportH = Math.Max(120, panel.Height - 102);
        int viewportW = Math.Max(180, (int)MathF.Round(viewportH * (778f / 518f)));
        Rectangle viewport = new(panel.Center.X - viewportW / 2, panel.Y + 64, viewportW, viewportH);
        _spriteBatch.Draw(_pixel, viewport, UiTheme.VoidBlack);
        Color mapBorder = UiTheme.WithAlpha(UiTheme.Border, 0.85f);
        _spriteBatch.Draw(_pixel, new Rectangle(viewport.X, viewport.Y, viewport.Width, 1), mapBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(viewport.X, viewport.Bottom - 1, viewport.Width, 1), mapBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(viewport.X, viewport.Y, 1, viewport.Height), mapBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(viewport.Right - 1, viewport.Y, 1, viewport.Height), mapBorder);
        float scaleX = viewport.Height / (float)CampaignRaidWorld.WorldHeight;
        float scaleY = scaleX;
        foreach (CampaignMapFeature feature in _campaignRaid.MapFeatures)
        {
            _spriteBatch.Draw(
                _pixel,
                ScaleCampaignMapRectangle(feature.Bounds, viewport, scaleX, scaleY),
                feature.Color * 0.72f);
        }
        foreach (Rectangle wall in _campaignRaid.Walls)
        {
            _spriteBatch.Draw(
                _pixel,
                ScaleCampaignMapRectangle(wall, viewport, scaleX, scaleY),
                new Color(35, 39, 45));
        }
        foreach (CampaignRaidExtraction extraction in _campaignRaid.Extractions)
        {
            Point point = ScaleCampaignMapPoint(extraction.Position, viewport, scaleX, scaleY);
            _spriteBatch.Draw(_pixel, new Rectangle(point.X - 7, point.Y - 7, 14, 14), UiTheme.Green);
            float labelW = _font.Measure(extraction.Name, 0.62f).X;
            float labelX = point.X + 10 + labelW > viewport.Right - 6
                ? MathF.Max(viewport.X + 6, point.X - 10 - labelW)
                : point.X + 10;
            _font.Draw(
                _spriteBatch,
                extraction.Name,
                new Vector2(labelX, point.Y - 6),
                0.62f,
                UiTheme.Green,
                false,
                true);
        }
        foreach (CampaignRaidActor actor in _campaignRaid.Actors.Where(actor => actor.Alive))
        {
            Point point = ScaleCampaignMapPoint(actor.Position, viewport, scaleX, scaleY);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(point.X - 3, point.Y - 3, 7, 7),
                CampaignFactionColor(actor.Faction));
        }
        Point playerPoint = ScaleCampaignMapPoint(
            _campaignRaid.PlayerPosition,
            viewport,
            scaleX,
            scaleY);
        _spriteBatch.Draw(
            _glow,
            playerPoint.ToVector2(),
            null,
            UiTheme.SoulCyan * 0.7f,
            0f,
            new Vector2(64f),
            0.28f,
            SpriteEffects.None,
            0f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(playerPoint.X - 6, playerPoint.Y - 6, 13, 13),
            UiTheme.BoneWhite);

        CampaignChapter? task = _campaignRaid.Chapter;
        DrawCampaignIconLabel(
            _uiSkin.GetFactionEmblem(GetActiveCampaignFaction()),
            task == null
                ? "当前任务：无"
                : "当前任务：" + task.Name +
                  "    目标地图：" + CampaignMapInfo.Name(task.MapStyle),
            new Vector2(panel.X + 26, panel.Bottom - 30),
            0.72f,
            task != null && task.MapStyle == style
                ? UiTheme.Green
                : UiTheme.TarnishedGold,
            18);
    }

    private static Rectangle ScaleCampaignMapRectangle(
        Rectangle rectangle,
        Rectangle viewport,
        float scaleX,
        float scaleY)
    {
        return new Rectangle(
            viewport.X + (int)(rectangle.X * scaleX),
            viewport.Y + (int)(rectangle.Y * scaleY),
            Math.Max(1, (int)(rectangle.Width * scaleX)),
            Math.Max(1, (int)(rectangle.Height * scaleY)));
    }

    private static Point ScaleCampaignMapPoint(
        Vector2 position,
        Rectangle viewport,
        float scaleX,
        float scaleY)
    {
        return new Point(
            viewport.X + (int)(position.X * scaleX),
            viewport.Y + (int)(position.Y * scaleY));
    }

    private void DrawCampaignTaskOverlay()
    {
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.75f));
        Rectangle panel = UiAnimator.ScaleRectCentered(new Rectangle(140, 62, 1000, 596), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f, borderPixels: 20);
        CampaignChapter? task = _campaignRaid.Chapter;
        _font.Draw(
            _spriteBatch,
            "任务日志",
            new Vector2(panel.X + 28, panel.Y + 20),
            1.65f,
            UiTheme.BoneWhite,
            false,
            true);
        DrawTextRightAligned(
            "F1 / ESC 关闭",
            panel.Right - 26,
            panel.Y + 27,
            0.78f,
            UiTheme.TextMuted,
            true);
        if (task == null)
        {
            _font.Draw(
                _spriteBatch,
                "当前没有追踪任务",
                panel.Center.ToVector2(),
                1.1f,
                UiTheme.TextMuted,
                true,
                true);
            return;
        }

        Texture2D? emblem = _uiSkin.GetFactionEmblem(GetActiveCampaignFaction());
        DrawCampaignIconLabel(
            emblem,
            task.Name,
            new Vector2(panel.X + 30, panel.Y + 76),
            1.35f,
            UiTheme.BoneWhite,
            26);
        _font.Draw(
            _spriteBatch,
            "目标地图：" + CampaignMapInfo.Name(task.MapStyle) +
            "    当前地图：" + CampaignMapInfo.Name(_campaignRaid.SelectedMapStyle),
            new Vector2(panel.X + 30, panel.Y + 116),
            0.82f,
            _campaignRaid.TaskMapMatches ? UiTheme.TarnishedGold : UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.BoneWhite, 0.25f),
            false,
            true);
        DrawWrappedText(
            task.Objective,
            new Vector2(panel.X + 30, panel.Y + 154),
            panel.Width - 60,
            0.92f,
            UiTheme.Text,
            3);

        Rectangle progress = new(panel.X + 28, panel.Y + 252, panel.Width - 56, 116);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, progress, 0.95f, borderPixels: 14);
        _font.Draw(
            _spriteBatch,
            "当前进度",
            new Vector2(progress.X + 18, progress.Y + 14),
            0.84f,
            UiTheme.TarnishedGold,
            false,
            true);
        DrawWrappedText(
            _campaignRaid.GetObjectiveText(),
            new Vector2(progress.X + 18, progress.Y + 44),
            progress.Width - 36,
            0.95f,
            _campaignRaid.MissionComplete ? UiTheme.Green : UiTheme.BoneWhite,
            2);
        _font.Draw(
            _spriteBatch,
            "撤离点：" + task.ExtractionName +
            "    奖励：" + task.ExperienceReward + " EXP",
            new Vector2(progress.X + 18, progress.Bottom - 28),
            0.74f,
            UiTheme.TextMuted,
            false,
            true);

        CampaignDefinition? campaign = _campaignRaid.Campaign;
        if (campaign != null)
        {
            DrawCampaignIconLabel(
                _uiSkin.GetFactionEmblem(campaign.Faction),
                "同阵营任务状态",
                new Vector2(panel.X + 30, panel.Y + 396),
                0.84f,
                UiTheme.TarnishedGold,
                18);
            for (int i = 0; i < campaign.Chapters.Count; i++)
            {
                CampaignChapter item = campaign.Chapters[i];
                bool completed = _campaignProgress.IsMissionCompleted(item.Id);
                bool active = item.Id == task.Id;
                _font.DrawFitted(
                    _spriteBatch,
                    (completed ? "[完成] " : active ? "[追踪] " : "[可接] ") + item.Name,
                    new Vector2(panel.X + 42 + (i % 2) * 470, panel.Y + 432 + (i / 2) * 30),
                    448f,
                    0.72f,
                    completed ? UiTheme.Green : active ? UiTheme.TarnishedGold : UiTheme.TextMuted,
                    false,
                    true);
            }
        }
    }

    private void DrawCampaignRaidResult()
    {
        bool success = _campaignRaid.Phase == CampaignRaidPhase.Extracted;
        string title = success ? "撤离完成" : "行动失败";
        Color accent = success
            ? UiTheme.TarnishedGold
            : UiTheme.Mix(UiTheme.CrimsonBlood, UiTheme.BoneWhite, 0.22f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.75f));
        Rectangle panel = new(190, 96, 900, 530);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f, borderPixels: 20);

        Rectangle titleBanner = new(panel.Center.X - 310, panel.Y + 22, 620, 62);
        float resultUnfurl = GetCampaignBannerUnfurl(_campaignResultBannerElapsed);
        float titleAlpha = Math.Clamp((resultUnfurl - 0.2f) / 0.8f, 0f, 1f);
        _uiSkin.DrawEventBannerUnfurl(
            _spriteBatch,
            _pixel,
            titleBanner,
            resultUnfurl,
            0.94f,
            success
                ? UiTheme.Mix(Color.White, UiTheme.TarnishedGold, 0.2f)
                : UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.35f));
        if (titleAlpha > 0.01f)
        {
            _font.DrawInBox(
                _spriteBatch,
                title,
                titleBanner,
                2.2f,
                accent * titleAlpha,
                TextAlign.Center,
                paddingX: 20f,
                shadow: true);
        }

        RaidFaction faction = GetActiveCampaignFaction();
        Texture2D? emblem = _uiSkin.GetFactionEmblem(faction);
        string chapterTitle = _campaignRaid.Chapter?.Name ?? "战役任务";
        if (emblem != null)
        {
            float chapterW = _font.Measure(chapterTitle, 1.1f).X;
            int emblemX = (int)MathF.Max(panel.X + 36, panel.Center.X - chapterW / 2f - 30f);
            _uiSkin.DrawIconFit(
                _spriteBatch,
                emblem,
                new Rectangle(emblemX, panel.Y + 95, 22, 22),
                Color.White);
        }
        _font.DrawFitted(
            _spriteBatch,
            chapterTitle,
            new Vector2(panel.Center.X, panel.Y + 106),
            panel.Width - 120,
            1.1f,
            UiTheme.BoneWhite,
            true,
            true);

        string[] lines = _campaignRaid.ResultMessage.Split('\n');
        float y = panel.Y + 140;
        float resultBottomLimit = panel.Y + 314;
        foreach (string line in lines)
        {
            if (y >= resultBottomLimit)
            {
                break;
            }
            int drawn = _font.DrawWrapped(
                _spriteBatch,
                line,
                new Vector2(panel.X + 68, y),
                panel.Width - 136,
                0.92f,
                UiTheme.Text,
                2,
                lineSpacing: 3f,
                shadow: true);
            y += Math.Max(1, drawn) * (_font.GetLineHeight(0.92f) + 3f) + 6f;
        }

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 48, panel.Y + 324, panel.Width - 96, 1),
            UiTheme.WithAlpha(UiTheme.Border, 0.55f));
        DrawCampaignIconLabel(
            _uiSkin.IconSupplyCrate,
            "击败 " + _campaignRaid.EnemyDefeats +
            "    搜刮 " + _campaignRaid.Inventory.Count +
            "    数据价值 " + _campaignRaid.InventoryValue,
            new Vector2(panel.X + 96, panel.Y + 340),
            0.96f,
            UiTheme.TarnishedGold,
            20);
        DrawCampaignResourceStrip(
            new Vector2(panel.X + 168, panel.Y + 374),
            0.9f,
            UiTheme.BoneWhite,
            true,
            18);

        _font.Draw(
            _spriteBatch,
            success ? "按回车返回撤离准备" : "按回车重新配装",
            new Vector2(panel.Center.X, panel.Y + 432),
            1.28f,
            success ? UiTheme.Green : UiTheme.TarnishedGold,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "按 ESC 返回主菜单",
            new Vector2(panel.Center.X, panel.Y + 478),
            0.92f,
            UiTheme.TextMuted,
            true,
            true);
    }
}
