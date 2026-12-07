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
    private bool _bedwarsResourcesInitialized;
    private UiMode _lastBedwarsUiMode = UiMode.None;
    private bool _lastBedwarsScoreboardVisible;
    private bool _lastFinalBattleStarted;
    private float _finalBattleBannerUnfurl = 1f;
    private float _announcementBannerUnfurl;
    private string _lastAnnouncementText = string.Empty;
    private float _lastAnnouncementTimer;
    private float _mapEventBannerUnfurl;
    private int _lastMapEventBannerKey;
    private bool _shopPrevLeftDown;
    private int _shopPrevKeyMask;
    private int _shopPrevIron;
    private int _shopPrevGold;
    private int _shopPrevDiamond;
    private int _shopPrevPage;

    private void UpdateBedwarsRenderAnimations(float dt)
    {
        float clamped = Math.Clamp(dt, 0f, 0.1f);
        if (_world.Mode != GameMode.Playing || _world.Controlled == null)
        {
            _bedwarsResourcesInitialized = false;
            _lastBedwarsUiMode = UiMode.None;
            _lastBedwarsScoreboardVisible = false;
            _lastFinalBattleStarted = false;
            _finalBattleBannerUnfurl = 1f;
            _announcementBannerUnfurl = 0f;
            _lastAnnouncementText = string.Empty;
            _lastAnnouncementTimer = 0f;
            _mapEventBannerUnfurl = 0f;
            _lastMapEventBannerKey = 0;
            _shopPrevLeftDown = false;
            _shopPrevKeyMask = 0;
            return;
        }

        Player player = _world.Controlled;
        if (!_bedwarsResourcesInitialized)
        {
            _uiAnim.ResetResources(player.Iron, player.Gold, player.Diamond);
            _bedwarsResourcesInitialized = true;
            _finalBattleBannerUnfurl = 0f;
        }
        else
        {
            _uiAnim.UpdateResources(clamped, player.Iron, player.Gold, player.Diamond);
        }

        if (_world.Ui != _lastBedwarsUiMode)
        {
            if (IsModalUi(_world.Ui))
            {
                _uiAnim.TriggerModalOpen();
            }

            _lastBedwarsUiMode = _world.Ui;
        }

        if (_scoreboardVisible != _lastBedwarsScoreboardVisible)
        {
            if (_scoreboardVisible)
            {
                _uiAnim.TriggerModalOpen();
            }

            _lastBedwarsScoreboardVisible = _scoreboardVisible;
        }

        if (_world.FinalBattleStarted && !_lastFinalBattleStarted)
        {
            _finalBattleBannerUnfurl = 0f;
        }
        _lastFinalBattleStarted = _world.FinalBattleStarted;
        _finalBattleBannerUnfurl = Math.Min(1f, _finalBattleBannerUnfurl + clamped / 0.30f);

        if (_world.AnnouncementTimer > 0f)
        {
            if (!string.Equals(_world.Announcement, _lastAnnouncementText, StringComparison.Ordinal) ||
                _world.AnnouncementTimer > _lastAnnouncementTimer + 0.15f)
            {
                _announcementBannerUnfurl = 0f;
            }

            _announcementBannerUnfurl = Math.Min(1f, _announcementBannerUnfurl + clamped / 0.24f);
            _lastAnnouncementText = _world.Announcement;
            _lastAnnouncementTimer = _world.AnnouncementTimer;
        }
        else
        {
            _announcementBannerUnfurl = 0f;
            _lastAnnouncementText = string.Empty;
            _lastAnnouncementTimer = 0f;
        }

        int bannerKey = GetActiveDisasterBannerKey(player);
        if (bannerKey != _lastMapEventBannerKey)
        {
            _mapEventBannerUnfurl = 0f;
            _lastMapEventBannerKey = bannerKey;
        }
        if (bannerKey != 0)
        {
            _mapEventBannerUnfurl = Math.Min(1f, _mapEventBannerUnfurl + clamped / 0.24f);
        }

        UpdateShopPurchaseFeedback(player);
    }

    private int GetActiveDisasterBannerKey(Player player)
    {
        if (!player.Alive)
        {
            return 0;
        }

        if (player.IsFalling)
        {
            return 1;
        }

        if (_world.ActiveMapEvent != MapEventKind.None &&
            _world.MapEventPhase != MapEventPhase.None)
        {
            int eventBase = _world.ActiveMapEvent == MapEventKind.Sandstorm ? 3 : 5;
            return _world.MapEventPhase == MapEventPhase.Warning ? eventBase : eventBase + 1;
        }

        return TryGetIncomingMeteorFuse(out _) ? 2 : 0;
    }

    private void UpdateShopPurchaseFeedback(Player player)
    {
        MouseState mouse = Mouse.GetState();
        KeyboardState keyboard = Keyboard.GetState();
        bool leftDown = mouse.LeftButton == ButtonState.Pressed;

        int keyMask = 0;
        Keys[] shopKeys =
        {
            Keys.D1, Keys.D2, Keys.D3, Keys.D4,
            Keys.D5, Keys.D6, Keys.D7, Keys.D8
        };
        for (int i = 0; i < shopKeys.Length; i++)
        {
            if (keyboard.IsKeyDown(shopKeys[i]))
            {
                keyMask |= 1 << i;
            }
        }

        if (_world.Ui == UiMode.Shop)
        {
            int page = _world.ShopPage;
            int itemCount = GetShopItemCount(page);
            int attemptedIndex = -1;

            if (leftDown && !_shopPrevLeftDown)
            {
                Point pos = new(mouse.X, mouse.Y);
                for (int i = 0; i < itemCount; i++)
                {
                    if (GetShopItemBounds(i).Contains(pos))
                    {
                        attemptedIndex = i;
                        break;
                    }
                }
            }

            if (attemptedIndex < 0)
            {
                for (int i = 0; i < itemCount && i < shopKeys.Length; i++)
                {
                    int bit = 1 << i;
                    if ((keyMask & bit) != 0 && (_shopPrevKeyMask & bit) == 0)
                    {
                        attemptedIndex = i;
                        break;
                    }
                }
            }

            if (attemptedIndex >= 0 && page == _shopPrevPage)
            {
                Rectangle bounds = GetShopItemBounds(attemptedIndex);
                bool spent = player.Iron < _shopPrevIron ||
                             player.Gold < _shopPrevGold ||
                             player.Diamond < _shopPrevDiamond;
                bool rejected = _lanClient
                    ? !CanAffordShopItem(player, page, attemptedIndex)
                    : !spent;

                if (rejected)
                {
                    _uiAnim.TriggerRejectShake(bounds);
                }
                else
                {
                    _uiAnim.TriggerConfirmPulse(bounds);
                }
            }
        }

        _shopPrevLeftDown = leftDown;
        _shopPrevKeyMask = keyMask;
        _shopPrevIron = player.Iron;
        _shopPrevGold = player.Gold;
        _shopPrevDiamond = player.Diamond;
        _shopPrevPage = _world.ShopPage;
    }

    private static bool CanAffordShopItem(Player player, int page, int index)
    {
        return page switch
        {
            0 => index switch
            {
                0 => player.Iron >= Balance.IronCostPerBlockPack,
                1 => player.Iron >= Balance.IronCostPerBeaconKit,
                2 => player.Gold >= Balance.GoldCostPerDetectorPack,
                3 => player.Gold >= Balance.GoldCostPerDisguise && player.Team != TeamColor.Blue,
                4 => player.Gold >= Balance.GoldCostPerDisguise && player.Team != TeamColor.Green,
                5 => player.Gold >= Balance.GoldCostPerDisguise && player.Team != TeamColor.Yellow,
                6 => player.MaxHealthUpgrades < Player.MaxHealthUpgradeLimit && player.Diamond >= Balance.DiamondCostPerHealthUpgrade,
                _ => false
            },
            1 => index switch
            {
                0 => player.SwordLevel < 1 && player.Iron >= Balance.IronCostSword1,
                1 => player.SwordLevel < 2 && player.Gold >= Balance.GoldCostSword2,
                2 => player.SwordLevel < 3 && player.Diamond >= Balance.DiamondCostSword3,
                3 => player.ArmorLevel < 1 && player.Gold >= Balance.GoldCostArmor1,
                4 => player.ArmorLevel < 2 && player.Diamond >= Balance.DiamondCostArmor2,
                5 => player.Gold >= Balance.GoldCostGoldenApple,
                6 => player.Gold >= Balance.GoldCostSpeedPotion,
                7 => !player.HasScissors && player.Iron >= Balance.IronCostScissors,
                _ => false
            },
            _ => index switch
            {
                0 => !player.HasBow && player.Iron >= Balance.IronCostBow,
                1 => player.Iron >= Balance.IronCostPerArrowPack,
                2 => player.Gold >= Balance.GoldCostTnt,
                3 => player.Gold >= Balance.GoldCostPerFireballPack,
                _ => false
            }
        };
    }

    private void UpdateRain(GameTime gameTime)
    {
        if (!_world.FinalBattleStarted)
        {
            _rainInitialized = false;
            return;
        }

        if (!_rainInitialized)
        {
            _rainDrops.Clear();
            int particleCount = _world.SelectedMapStyle switch
            {
                MapStyle.Desert => 72,
                MapStyle.Frozen => 88,
                MapStyle.Nether => 64,
                _ => 95
            };
            for (int i = 0; i < particleCount; i++)
            {
                _rainDrops.Add(new Vector2(_musicRandom.Next(ScreenWidth), _musicRandom.Next(ScreenHeight)));
            }
            _rainInitialized = true;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        for (int i = 0; i < _rainDrops.Count; i++)
        {
            Vector2 drop = _rainDrops[i];
            switch (_world.SelectedMapStyle)
            {
                case MapStyle.Desert:
                    drop.X += 245f * dt;
                    drop.Y += 52f * dt;
                    if (drop.X > ScreenWidth + 18f || drop.Y > ScreenHeight + 8f)
                    {
                        drop.X = -18f;
                        drop.Y = _musicRandom.Next(ScreenHeight);
                    }
                    break;
                case MapStyle.Frozen:
                    drop.X += 46f * dt;
                    drop.Y += 330f * dt;
                    if (drop.Y > ScreenHeight + 10f || drop.X > ScreenWidth + 10f)
                    {
                        drop.Y = -10f;
                        drop.X = _musicRandom.Next(ScreenWidth);
                    }
                    break;
                case MapStyle.Nether:
                    drop.X += -18f * dt;
                    drop.Y -= 125f * dt;
                    if (drop.Y < -14f || drop.X < -10f)
                    {
                        drop.Y = ScreenHeight + 10f;
                        drop.X = _musicRandom.Next(ScreenWidth);
                    }
                    break;
                default:
                    drop.X += 45f * dt;
                    drop.Y += 520f * dt;
                    if (drop.Y > ScreenHeight)
                    {
                        drop.Y = -12f;
                        drop.X = _musicRandom.Next(ScreenWidth);
                    }
                    if (drop.X > ScreenWidth)
                    {
                        drop.X = -12f;
                    }
                    break;
            }
            _rainDrops[i] = drop;
        }
    }

    private void UpdateAmbient(GameTime gameTime)
    {
        UpdateBedwarsRenderAnimations((float)gameTime.ElapsedGameTime.TotalSeconds);

        if (_world.Mode == GameMode.Menu)
        {
            _ambientInitialized = false;
            return;
        }

        if (!_ambientInitialized || _ambientMapStyle != _world.SelectedMapStyle)
        {
            InitializeAmbientParticles();
            _ambientMapStyle = _world.SelectedMapStyle;
            _ambientInitialized = true;
        }

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (AmbientParticle particle in _ambientParticles)
        {
            particle.Phase += dt;
            Vector2 position = particle.Position + particle.Velocity * dt;

            switch (_world.SelectedMapStyle)
            {
                case MapStyle.Meadow:
                    position.X += MathF.Sin(particle.Phase * 2.2f) * 18f * dt;
                    if (position.X > ScreenWidth + 12f)
                    {
                        position.X = -12f;
                        position.Y = _ambientRandom.Next(ScreenHeight);
                    }
                    if (position.Y > ScreenHeight + 12f)
                    {
                        position.Y = -12f;
                    }
                    break;
                case MapStyle.Desert:
                    if (position.X > ScreenWidth + 18f)
                    {
                        position.X = -18f;
                        position.Y = _ambientRandom.Next(ScreenHeight);
                    }
                    break;
                case MapStyle.Frozen:
                    position.X += MathF.Sin(particle.Phase * 1.6f) * 22f * dt;
                    if (position.Y > ScreenHeight + 8f)
                    {
                        position.Y = -8f;
                        position.X = _ambientRandom.Next(ScreenWidth);
                    }
                    break;
                case MapStyle.Nether:
                    position.X += MathF.Sin(particle.Phase * 2.8f) * 30f * dt;
                    if (position.Y < -12f)
                    {
                        position.Y = ScreenHeight + 12f;
                        position.X = _ambientRandom.Next(ScreenWidth);
                    }
                    break;
            }

            particle.Position = position;
        }
    }

    private void InitializeAmbientParticles()
    {
        _ambientParticles.Clear();
        int count = _world.SelectedMapStyle switch
        {
            MapStyle.Desert => 0,
            MapStyle.Frozen => 0,
            MapStyle.Nether => 0,
            _ => 14
        };

        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = _world.SelectedMapStyle switch
            {
                MapStyle.Meadow => new Vector2(16f + _ambientRandom.NextSingle() * 14f, 12f + _ambientRandom.NextSingle() * 12f),
                MapStyle.Desert => new Vector2(72f + _ambientRandom.NextSingle() * 52f, 5f + _ambientRandom.NextSingle() * 8f),
                MapStyle.Frozen => new Vector2(-4f + _ambientRandom.NextSingle() * 8f, 28f + _ambientRandom.NextSingle() * 30f),
                MapStyle.Nether => new Vector2(-6f + _ambientRandom.NextSingle() * 12f, -30f - _ambientRandom.NextSingle() * 28f),
                _ => new Vector2(28f, 24f)
            };

            _ambientParticles.Add(new AmbientParticle
            {
                Position = new Vector2(_ambientRandom.Next(ScreenWidth), _ambientRandom.Next(ScreenHeight)),
                Velocity = velocity,
                Size = 1.2f + _ambientRandom.NextSingle() * 1.8f,
                Phase = _ambientRandom.NextSingle() * MathF.PI * 2f
            });
        }
    }

    private void DrawRain()
    {
        if (!_world.FinalBattleStarted || _rainDrops.Count == 0)
        {
            return;
        }

        foreach (Vector2 drop in _rainDrops)
        {
            switch (_world.SelectedMapStyle)
            {
                case MapStyle.Desert:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)drop.X, (int)drop.Y, 13, 2), new Color(232, 187, 106, 72));
                    break;
                case MapStyle.Frozen:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)drop.X, (int)drop.Y, 2, 7), new Color(232, 246, 255, 88));
                    break;
                case MapStyle.Nether:
                    _spriteBatch.Draw(_glow, drop, null, new Color(255, 70, 30) * 0.12f, 0f, new Vector2(64, 64), 0.07f, SpriteEffects.None, 0f);
                    _spriteBatch.Draw(_pixel, new Rectangle((int)drop.X, (int)drop.Y, 3, 6), new Color(255, 112, 35, 96));
                    break;
                default:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)drop.X, (int)drop.Y, 2, 9), new Color(170, 200, 220, 78));
                    break;
            }
        }
    }

    private void DrawAmbient()
    {
        if (!_ambientInitialized)
        {
            return;
        }

        DrawAmbientVignette();
        DrawMapEventWeather();
        if (_ambientParticles.Count == 0)
        {
            return;
        }

        foreach (AmbientParticle particle in _ambientParticles)
        {
            switch (_world.SelectedMapStyle)
            {
                case MapStyle.Meadow:
                    _spriteBatch.Draw(_pixel, particle.Position, null, new Color(98, 190, 92) * 0.28f, particle.Phase, Vector2.Zero, new Vector2(particle.Size + 1.2f, 1.2f), SpriteEffects.None, 0f);
                    break;
                case MapStyle.Desert:
                    _spriteBatch.Draw(_pixel, particle.Position, null, new Color(238, 200, 124) * 0.16f, 0f, Vector2.Zero, new Vector2(particle.Size + 3f, 1.2f), SpriteEffects.None, 0f);
                    break;
                case MapStyle.Frozen:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)particle.Position.X, (int)particle.Position.Y, Math.Max(1, (int)particle.Size), Math.Max(1, (int)particle.Size)), new Color(240, 250, 255) * 0.38f);
                    break;
                case MapStyle.Nether:
                    _spriteBatch.Draw(_glow, particle.Position, null, new Color(255, 92, 35) * 0.08f, 0f, new Vector2(64, 64), 0.06f, SpriteEffects.None, 0f);
                    _spriteBatch.Draw(_pixel, new Rectangle((int)particle.Position.X, (int)particle.Position.Y, 2, Math.Max(2, (int)particle.Size + 2)), new Color(255, 145, 45) * 0.38f);
                    break;
            }
        }
    }

    private void DrawAmbientVignette()
    {
        Color? edgeColor = _world.SelectedMapStyle switch
        {
            MapStyle.Desert => new Color(74, 42, 18),
            MapStyle.Frozen => new Color(20, 48, 76),
            MapStyle.Nether => new Color(72, 8, 12),
            _ => null
        };

        if (!edgeColor.HasValue)
        {
            return;
        }

        const int bandCount = 8;
        const int bandThickness = 10;
        Color color = edgeColor.Value;
        for (int i = 0; i < bandCount; i++)
        {
            int inset = i * bandThickness;
            int alpha = 42 - i * 5;
            Color band = new(color.R, color.G, color.B, alpha);
            _spriteBatch.Draw(_pixel, new Rectangle(0, inset, ScreenWidth, bandThickness), band);
            _spriteBatch.Draw(_pixel, new Rectangle(0, ScreenHeight - inset - bandThickness, ScreenWidth, bandThickness), band);
            _spriteBatch.Draw(_pixel, new Rectangle(inset, 0, bandThickness, ScreenHeight), band);
            _spriteBatch.Draw(_pixel, new Rectangle(ScreenWidth - inset - bandThickness, 0, bandThickness, ScreenHeight), band);
        }
    }

    private void DrawMapEventWeather()
    {
        if (_world.ActiveMapEvent == MapEventKind.None ||
            _world.MapEventPhase == MapEventPhase.None)
        {
            return;
        }

        bool warning = _world.MapEventPhase == MapEventPhase.Warning;
        float intensity = warning ? 0.38f : 1f;
        float time = (float)_world.Time;
        if (_world.ActiveMapEvent == MapEventKind.Sandstorm)
        {
            DrawMapEventVignette(new Color(176, 112, 42), intensity);
            int count = warning ? 12 : 34;
            float direction = _world.MapEventDirection.X >= 0f ? 1f : -1f;
            for (int i = 0; i < count; i++)
            {
                float speed = 520f + (i % 9) * 34f;
                float span = ScreenWidth + 260f;
                float travel = (time * speed + i * 91f) % span;
                float x = direction > 0f ? travel - 130f : ScreenWidth + 130f - travel;
                float y = (i * 137f) % ScreenHeight + MathF.Sin(time * 2.2f + i) * 24f;
                float length = 7f + (i % 5) * 4f;
                DrawHotbarLine(
                    new Vector2(x, y),
                    new Vector2(x + direction * length, y + 2f),
                    new Color(238, 190, 105, (int)(82f * intensity)),
                    1f);
            }
            return;
        }

        if (_world.ActiveMapEvent == MapEventKind.ColdSnap)
        {
            DrawMapEventVignette(new Color(86, 150, 215), intensity);
            int count = warning ? 14 : 38;
            for (int i = 0; i < count; i++)
            {
                float speed = 270f + (i % 8) * 28f;
                float span = ScreenHeight + 180f;
                float travel = (time * speed + i * 73f) % span;
                float x = (i * 149f) % (ScreenWidth + 120) - 60f;
                float y = travel - 90f;
                float length = 5f + (i % 4) * 3f;
                DrawHotbarLine(
                    new Vector2(x, y),
                    new Vector2(x - length * 0.45f, y + length),
                    new Color(235, 248, 255, (int)(105f * intensity)),
                    1f);
            }
        }
    }

    private void DrawMapEventVignette(Color edgeColor, float intensity)
    {
        const int bandCount = 6;
        const int bandThickness = 8;
        for (int i = 0; i < bandCount; i++)
        {
            int inset = i * bandThickness;
            int alpha = Math.Max(2, (int)(36f * intensity) - i * 4);
            Color band = new(edgeColor.R, edgeColor.G, edgeColor.B, alpha);
            _spriteBatch.Draw(_pixel, new Rectangle(0, inset, ScreenWidth, bandThickness), band);
            _spriteBatch.Draw(_pixel, new Rectangle(0, ScreenHeight - inset - bandThickness, ScreenWidth, bandThickness), band);
            _spriteBatch.Draw(_pixel, new Rectangle(inset, 0, bandThickness, ScreenHeight), band);
            _spriteBatch.Draw(_pixel, new Rectangle(ScreenWidth - inset - bandThickness, 0, bandThickness, ScreenHeight), band);
        }
    }

    private void DrawDamageVignette()
    {
        float intensity = MathHelper.Clamp(_world.Controlled.HitFlashTimer / 0.18f, 0f, 1f);
        if (intensity <= 0f)
        {
            return;
        }

        const int bandCount = 9;
        const int bandThickness = 12;
        for (int i = 0; i < bandCount; i++)
        {
            float falloff = 1f - i / (float)bandCount;
            int alpha = (int)(72f * intensity * falloff);
            Color tint = new(190, 18, 24, alpha);
            int inset = i * bandThickness;
            _spriteBatch.Draw(_pixel, new Rectangle(0, inset, ScreenWidth, bandThickness), tint);
            _spriteBatch.Draw(_pixel, new Rectangle(0, ScreenHeight - inset - bandThickness, ScreenWidth, bandThickness), tint);
            _spriteBatch.Draw(_pixel, new Rectangle(inset, 0, bandThickness, ScreenHeight), tint);
            _spriteBatch.Draw(_pixel, new Rectangle(ScreenWidth - inset - bandThickness, 0, bandThickness, ScreenHeight), tint);
        }
    }

    private void DrawWorld()
    {
        DrawSky();
        DrawPieces();
        DrawDrops();
        DrawBeacons();
        DrawPlayers();
        DrawFloatingTexts();
        DrawParticles();
        DrawProjectiles();
        DrawRangedAimIndicator();
    }

    private void DrawRangedAimIndicator()
    {
        Player player = _world.Controlled;
        if (!UsesMouseAim(player) || _world.Ui != UiMode.None)
        {
            return;
        }

        MouseState mouse = Mouse.GetState();
        Vector2 camera = GetCameraPosition();
        Vector2 target = new(mouse.X + camera.X, mouse.Y + camera.Y);
        Vector2 direction = target - player.Position;
        if (direction.LengthSquared() < 1f)
        {
            return;
        }

        direction.Normalize();
        bool fireball = player.CurrentItem == ItemType.Fireball;
        Color color = fireball
            ? new Color(255, 150, 55)
            : new Color(235, 245, 255);
        color *= 0.8f;
        for (float distance = 28f; distance <= 96f; distance += 17f)
        {
            Vector2 point = player.Position + direction * distance;
            _spriteBatch.Draw(_pixel, new Rectangle((int)point.X - 2, (int)point.Y - 2, 4, 4), color);
        }

        _spriteBatch.Draw(
            _glow,
            target,
            null,
            fireball ? new Color(255, 110, 30, 90) : new Color(255, 255, 255, 70),
            0f,
            new Vector2(64f),
            fireball ? 0.24f : 0.18f,
            SpriteEffects.None,
            0f);
        DrawMapRing(target, 18, fireball ? new Color(255, 180, 80) : Color.White * 0.85f);
    }

    private void DrawSky()
    {
        Color cloudColor = MapTheme.Cloud(_world.SelectedMapStyle);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, GameWorld.WorldWidth, GameWorld.WorldHeight), MapTheme.Sky(_world.SelectedMapStyle));
        Color celestialColor = _world.SelectedMapStyle == MapStyle.Nether
            ? new Color(210, 72, 45)
            : new Color(255, 235, 170);
        _spriteBatch.Draw(_glow, new Vector2(190f, 120f), null, celestialColor * 0.9f, 0f, new Vector2(64, 64), 4f, SpriteEffects.None, 0f);

        Vector2[] clouds =
        {
            new(420f, 300f),
            new(1050f, 520f),
            new(1750f, 240f),
            new(2100f, 900f),
            new(700f, 1250f),
            new(1400f, 1250f),
            new(1950f, 1300f)
        };

        foreach (Vector2 cloud in clouds)
        {
            _spriteBatch.Draw(_glow, cloud, null, cloudColor * 0.88f, 0f, new Vector2(64, 64), 2.4f, SpriteEffects.None, 0f);
            _spriteBatch.Draw(_glow, cloud + new Vector2(95f, 25f), null, cloudColor * 0.7f, 0f, new Vector2(64, 64), 1.8f, SpriteEffects.None, 0f);
            _spriteBatch.Draw(_glow, cloud + new Vector2(-75f, 35f), null, cloudColor * 0.65f, 0f, new Vector2(64, 64), 1.6f, SpriteEffects.None, 0f);
        }

        if (_world.FinalBattleStarted)
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(0, 0, GameWorld.WorldWidth, GameWorld.WorldHeight),
                MapTheme.FinalOverlay(_world.SelectedMapStyle));
        }
    }

    private void DrawPieces()
    {
        foreach (MapPiece piece in _world.Pieces)
        {
            if (piece.Kind == PieceKind.Ground)
            {
                _spriteBatch.Draw(_pixel, piece.Bounds, piece.Color);
                continue;
            }

            switch (piece.Kind)
            {
                case PieceKind.Bed:
                    DrawBed(piece);
                    break;
                case PieceKind.Shop:
                    DrawBlock(piece, new Color(45, 90, 110));
                    _font.Draw(_spriteBatch, "$", piece.Center, 1.4f, Color.White, true, true);
                    break;
                case PieceKind.Teleporter:
                    DrawTeleporter(piece);
                    break;
                case PieceKind.Generator:
                    DrawBlock(piece, new Color(105, 80, 18));
                    _font.Draw(_spriteBatch, "资源", piece.Center, 1.4f, Color.White, true, true);
                    break;
                case PieceKind.Warehouse:
                    DrawBlock(piece, new Color(110, 85, 45));
                    _font.Draw(_spriteBatch, "仓", piece.Center, 1.4f, Color.White, true, true);
                    break;
                default:
                {
                    Color tint = piece.Color;
                    if (_world.SelectedMapStyle == MapStyle.Nether &&
                        piece.IsPlaced &&
                        piece.BurnTimer > 0f)
                    {
                        float urgency = 1f - MathHelper.Clamp(
                            piece.BurnTimer / 5f,
                            0f,
                            1f);
                        tint = Color.Lerp(tint, new Color(118, 48, 28), urgency * 0.72f);
                        if (piece.BurnTimer <= 5f)
                        {
                            float pulse = 0.45f + 0.25f * MathF.Sin((float)_world.Time * 11f + piece.Center.X);
                            _spriteBatch.Draw(
                                _glow,
                                piece.Center,
                                null,
                                new Color(255, 105, 30) * pulse,
                                0f,
                                new Vector2(64f),
                                0.28f,
                                SpriteEffects.None,
                                0f);
                        }
                    }

                    DrawBlock(piece, tint);
                    break;
                }
            }
        }
    }

    private void DrawBed(MapPiece piece)
    {
        Color baseColor = TeamPalette.Dark(piece.Team ?? TeamColor.Red);
        Color blanket = TeamPalette.Color(piece.Team ?? TeamColor.Red);
        _spriteBatch.Draw(_pixel, piece.Bounds, baseColor);
        _spriteBatch.Draw(_pixel, new Rectangle(piece.Bounds.X, piece.Bounds.Y, piece.Bounds.Width, piece.Bounds.Height - 16), blanket);
        _spriteBatch.Draw(_pixel, new Rectangle(piece.Bounds.X + 6, piece.Bounds.Bottom - 10, piece.Bounds.Width - 12, 4), Color.White * 0.65f);
        _font.Draw(_spriteBatch, "床", piece.Center + new Vector2(0f, 12f), 1.3f, Color.White, true, true);
    }

    private void DrawBlock(MapPiece piece, Color tint)
    {
        _spriteBatch.Draw(_tile, piece.Bounds, tint);
        _spriteBatch.Draw(_pixel, new Rectangle(piece.Bounds.X, piece.Bounds.Y, piece.Bounds.Width, 3), Color.White * 0.28f);
        _spriteBatch.Draw(_pixel, new Rectangle(piece.Bounds.X, piece.Bounds.Bottom - 3, piece.Bounds.Width, 3), Color.Black * 0.42f);
    }

    private void DrawTeleporter(MapPiece piece)
    {
        float pulse = 0.55f + 0.2f * MathF.Sin((float)_world.Time * 5f);
        Color ring = new Color(200, 130, 255) * pulse;
        _spriteBatch.Draw(_pixel, piece.Bounds, new Color(45, 35, 75));
        Rectangle inner = new(piece.Bounds.X + 8, piece.Bounds.Y + 8, piece.Bounds.Width - 16, piece.Bounds.Height - 16);
        _spriteBatch.Draw(_pixel, inner, ring);
        _spriteBatch.Draw(_glow, piece.Center, null, new Color(180, 110, 255) * 0.6f, 0f, new Vector2(64, 64), 0.45f, SpriteEffects.None, 0f);
        _font.Draw(_spriteBatch, "传送", piece.Center, 1f, Color.White, true, true);
    }

    private void DrawDrops()
    {
        foreach (ResourceDrop drop in _world.Drops)
        {
            Color color = drop.Kind switch
            {
                ResourceKind.Iron => new Color(220, 225, 235),
                ResourceKind.Gold => new Color(255, 210, 70),
                _ => new Color(110, 240, 255)
            };

            _spriteBatch.Draw(_glow, drop.Position, null, color * 0.32f, 0f, new Vector2(64, 64), 0.28f, SpriteEffects.None, 0f);
            Rectangle rect = new((int)drop.Position.X - 6, (int)drop.Position.Y - 6, 12, 12);
            _spriteBatch.Draw(_pixel, rect, color);
            _spriteBatch.Draw(_pixel, new Rectangle(rect.X + 2, rect.Y + 2, 8, 8), Color.White * 0.35f);
        }
    }

    private void DrawBeacons()
    {
        foreach (Beacon beacon in _world.Beacons)
        {
            Color teamColor = TeamPalette.Color(beacon.Team);
            float pulse = 0.55f + 0.25f * MathF.Sin((float)_world.Time * 4f + beacon.Id);

            if (beacon.Active)
            {
                Color beamColor = teamColor * (beacon.Disrupted ? 0.22f : pulse);
                Rectangle beam = new((int)beacon.Position.X - 13, (int)beacon.Position.Y - 190, 26, 190);
                _spriteBatch.Draw(_pixel, beam, beamColor);
                _spriteBatch.Draw(_glow, beacon.Position, null, beamColor * 0.8f, 0f, new Vector2(64, 64), 1.05f, SpriteEffects.None, 0f);

                Rectangle top = new((int)beacon.Position.X - 14, (int)beacon.Position.Y - 190, 28, 26);
                _spriteBatch.Draw(_pixel, top, teamColor);
                _spriteBatch.Draw(_pixel, new Rectangle(top.X + 5, top.Y + 5, top.Width - 10, top.Height - 10), Color.White * 0.4f);
            }
            else
            {
                float progress = 1f - MathHelper.Clamp(beacon.DeployTimer / 3f, 0f, 1f);
                Color deployColor = Color.Lerp(Color.DimGray, teamColor, progress);
                int height = (int)(26f + 150f * progress);
                Rectangle beam = new((int)beacon.Position.X - 10, (int)beacon.Position.Y - height, 20, height);
                _spriteBatch.Draw(_pixel, beam, deployColor * 0.35f);
                _spriteBatch.Draw(_glow, beacon.Position, null, deployColor * 0.45f, 0f, new Vector2(64, 64), 0.8f, SpriteEffects.None, 0f);
                _font.Draw(_spriteBatch, beacon.DeployTimer.ToString("0.0"), beacon.Position - new Vector2(0f, 36f), 1.2f, Color.White, true, true);
            }

            Rectangle pad = new((int)beacon.Position.X - 15, (int)beacon.Position.Y - 15, 30, 30);
            _spriteBatch.Draw(_pixel, pad, new Color(40, 46, 58));
            _spriteBatch.Draw(_pixel, new Rectangle(pad.X + 4, pad.Y + 4, 22, 22), teamColor);

            if (beacon.Disrupted)
            {
                _font.Draw(_spriteBatch, "已干扰", beacon.Position - new Vector2(0f, 34f), 1.4f, Color.OrangeRed, true, true);
            }

            if (_world.Controlled.RespawnBeaconId == beacon.Id)
            {
                _font.Draw(_spriteBatch, "重生", beacon.Position - new Vector2(0f, 48f), 1.3f, Color.White, true, true);
            }
        }
    }

    private void DrawPlayers()
    {
        _alivePlayersBuffer.Clear();
        for (int i = 0; i < _world.Players.Count; i++)
        {
            Player candidate = _world.Players[i];
            if (candidate.Alive)
            {
                _alivePlayersBuffer.Add(candidate);
            }
        }
        _alivePlayersBuffer.Sort(ComparePlayersByY);

        for (int playerIndex = 0; playerIndex < _alivePlayersBuffer.Count; playerIndex++)
        {
            DrawPlayer(_alivePlayersBuffer[playerIndex]);
        }
    }

    private void DrawPlayer(Player player)
    {
        Color teamColor = TeamPalette.Color(player.DisplayTeam);
        Color body = player.HitFlashTimer > 0f ? Color.Red : teamColor;
        Vector2 direction = player.Facing.LengthSquared() > 0.01f
            ? Vector2.Normalize(player.Facing)
            : new Vector2(1f, 0f);

        float speed = player.Velocity.Length();
        bool isMoving = speed > 8f;
        float bobY = isMoving
            ? MathF.Abs(MathF.Sin(_uiAnim.UiTime * 13f + player.Position.X * 0.05f)) * 3.5f
            : 0f;
        float breathScaleY = isMoving
            ? 1f
            : 1.0f + 0.03f * (0.5f + 0.5f * MathF.Sin(_uiAnim.UiTime * 3.2f + player.Position.X * 0.04f));

        // Soft team aura & contact shadow at feet (uses DisplayTeam for disguise/reveal compatibility)
        Vector2 footCenter = player.Position + new Vector2(0f, 15f);
        float auraPulse = 0.86f + 0.14f * MathF.Sin(_uiAnim.UiTime * 3.6f + player.Position.Y * 0.03f);
        _spriteBatch.Draw(
            _glow,
            footCenter,
            null,
            teamColor * (0.42f * auraPulse),
            0f,
            new Vector2(64f, 64f),
            new Vector2(0.38f, 0.20f),
            SpriteEffects.None,
            0f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)player.Position.X - 13, (int)player.Position.Y + 12, 26, 6),
            Color.Black * 0.42f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)player.Position.X - 12, (int)player.Position.Y + 15, 24, 2),
            teamColor * (0.70f * auraPulse));

        // Lightweight foot dust pixels while moving
        if (isMoving)
        {
            Vector2 moveDir = player.Velocity / speed;
            Vector2 dustSide = new(-moveDir.Y, moveDir.X);
            for (int d = 0; d < 3; d++)
            {
                float dustPhase = (_uiAnim.UiTime * 4.8f + d * 0.33f + player.Position.X * 0.01f) % 1f;
                float trailDist = 7f + dustPhase * 15f;
                float sideOffset = (d - 1) * 4.5f;
                Vector2 dustPos = footCenter - moveDir * trailDist + dustSide * sideOffset - new Vector2(0f, dustPhase * 4f);
                int dustSize = dustPhase < 0.5f ? 3 : 2;
                float dustAlpha = (1f - dustPhase) * 0.40f;
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle((int)dustPos.X - dustSize / 2, (int)dustPos.Y - dustSize / 2, dustSize, dustSize),
                    UiTheme.WithAlpha(UiTheme.BoneWhite, dustAlpha));
            }
        }

        Texture2D? sprite = _uiSkin.GetPlayerModelSprite(player.Model);
        SpriteEffects flip = player.Facing.X < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Color armorGlow = player.ArmorLevel == 1 ? new Color(220, 230, 242) : UiTheme.SoulCyan;
        float armorPulse = 0.55f + 0.45f * MathF.Sin(_uiAnim.UiTime * 4.2f + player.Position.Y * 0.05f);
        Rectangle characterBounds;

        if (sprite != null)
        {
            const float baseSize = 40f;
            int drawW = (int)MathF.Round(baseSize);
            int drawH = Math.Max(1, (int)MathF.Round(baseSize * breathScaleY));
            float footY = player.Position.Y + 16f - bobY;
            characterBounds = new Rectangle(
                (int)MathF.Round(player.Position.X - drawW * 0.5f),
                (int)MathF.Round(footY - drawH),
                drawW,
                drawH);

            if (player.ArmorLevel > 0)
            {
                _spriteBatch.Draw(
                    _glow,
                    new Vector2(characterBounds.Center.X, characterBounds.Center.Y),
                    null,
                    armorGlow * (0.22f + 0.14f * armorPulse),
                    0f,
                    new Vector2(64f, 64f),
                    0.40f,
                    SpriteEffects.None,
                    0f);

                Color rimColor = armorGlow * (0.36f + 0.18f * armorPulse);
                _spriteBatch.Draw(sprite, new Rectangle(characterBounds.X - 1, characterBounds.Y, characterBounds.Width, characterBounds.Height), null, rimColor, 0f, Vector2.Zero, flip, 0f);
                _spriteBatch.Draw(sprite, new Rectangle(characterBounds.X + 1, characterBounds.Y, characterBounds.Width, characterBounds.Height), null, rimColor, 0f, Vector2.Zero, flip, 0f);
                _spriteBatch.Draw(sprite, new Rectangle(characterBounds.X, characterBounds.Y - 1, characterBounds.Width, characterBounds.Height), null, rimColor, 0f, Vector2.Zero, flip, 0f);
                _spriteBatch.Draw(sprite, new Rectangle(characterBounds.X, characterBounds.Y + 1, characterBounds.Width, characterBounds.Height), null, rimColor, 0f, Vector2.Zero, flip, 0f);
            }

            Color spriteTint = player.HitFlashTimer > 0f
                ? UiTheme.Mix(Color.White, Color.Red, 0.78f)
                : UiTheme.Mix(Color.White, teamColor, 0.22f);
            _spriteBatch.Draw(sprite, characterBounds, null, spriteTint, 0f, Vector2.Zero, flip, 0f);
        }
        else
        {
            int rectH = Math.Max(1, (int)MathF.Round(30f * breathScaleY));
            int rectY = (int)MathF.Round(player.Position.Y + 15f - bobY - rectH);
            characterBounds = new Rectangle((int)player.Position.X - 15, rectY, 30, rectH);

            if (player.ArmorLevel > 0)
            {
                Rectangle glowRect = new(characterBounds.X - 2, characterBounds.Y - 2, characterBounds.Width + 4, characterBounds.Height + 4);
                _spriteBatch.Draw(_pixel, glowRect, armorGlow * (0.36f + 0.18f * armorPulse));
            }

            _spriteBatch.Draw(_pixel, characterBounds, body);
            _spriteBatch.Draw(_pixel, new Rectangle(characterBounds.X + 2, characterBounds.Y + 2, characterBounds.Width - 4, Math.Max(1, characterBounds.Height - 4)), Color.White * 0.22f);

            Rectangle visor = new(
                (int)(player.Position.X + direction.X * 9f) - 4,
                (int)(characterBounds.Center.Y + direction.Y * 9f) - 4,
                8,
                8);
            _spriteBatch.Draw(_pixel, visor, new Color(20, 24, 32));
        }

        // Top-right small armor icon badge
        if (player.ArmorLevel > 0)
        {
            Rectangle badgeRect = new(characterBounds.Right - 11, characterBounds.Y - 3, 14, 14);
            _spriteBatch.Draw(_pixel, badgeRect, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.78f));
            Color borderColor = armorGlow * (0.75f + 0.25f * armorPulse);
            _spriteBatch.Draw(_pixel, new Rectangle(badgeRect.X, badgeRect.Y, badgeRect.Width, 1), borderColor);
            _spriteBatch.Draw(_pixel, new Rectangle(badgeRect.X, badgeRect.Bottom - 1, badgeRect.Width, 1), borderColor);
            _spriteBatch.Draw(_pixel, new Rectangle(badgeRect.X, badgeRect.Y, 1, badgeRect.Height), borderColor);
            _spriteBatch.Draw(_pixel, new Rectangle(badgeRect.Right - 1, badgeRect.Y, 1, badgeRect.Height), borderColor);

            Texture2D? armorIcon = _uiSkin.GetArmorIcon(player.ArmorLevel);
            if (armorIcon != null)
            {
                _uiSkin.DrawIconFit(
                    _spriteBatch,
                    armorIcon,
                    new Rectangle(badgeRect.X + 1, badgeRect.Y + 1, badgeRect.Width - 2, badgeRect.Height - 2),
                    Color.White);
            }
            else
            {
                _spriteBatch.Draw(_pixel, new Rectangle(badgeRect.X + 3, badgeRect.Y + 3, 8, 8), armorGlow);
            }
        }

        DrawPlayerHeldItem(player, direction, bobY);

        float hpRatio = player.MaxHealth > 0f ? MathHelper.Clamp(player.Health / player.MaxHealth, 0f, 1f) : 0f;
        float healthWidth = 34f * hpRatio;
        int barY = characterBounds.Y - 12;
        Rectangle bar = new((int)player.Position.X - 17, barY, 34, 5);
        _spriteBatch.Draw(_pixel, bar, Color.Black * 0.75f);
        _spriteBatch.Draw(_pixel, new Rectangle(bar.X, bar.Y, (int)healthWidth, bar.Height), Color.Lerp(Color.Red, Color.Green, hpRatio));

        _font.Draw(_spriteBatch, player.Name, new Vector2(player.Position.X, barY - 14f), 1.25f, body, true, true);
        if (player.IsDisguised)
        {
            _font.Draw(_spriteBatch, "?", player.Position + new Vector2(0f, 24f), 1.1f, body, true, true);
        }

        if (player.IsControlled)
        {
            string item = player.CurrentItem switch
            {
                ItemType.SpyDetector => "识破",
                ItemType.GoldenApple => "金苹果",
                ItemType.Scissors => "剪刀",
                ItemType.Bow => "弓",
                ItemType.Tnt => "TNT",
                ItemType.Fireball => "烈焰弹",
                _ => "剑"
            };
            _font.Draw(_spriteBatch, item, player.Position + new Vector2(0f, 26f), 1.2f, Color.White, true, true);
        }
    }

    private void DrawPlayerHeldItem(Player player, Vector2 direction, float bobY)
    {
        Vector2 side = new(-direction.Y, direction.X);
        float baseAngle = MathF.Atan2(direction.Y, direction.X);
        float swingRatio = MathHelper.Clamp(player.SwingTime / Balance.PlayerSwingTime, 0f, 1f);
        float swingProgress = 1f - swingRatio;
        float swingAngleOffset = player.SwingTime > 0f
            ? MathHelper.Lerp(-0.95f, 1.05f, swingProgress)
            : 0f;

        Texture2D? itemIcon = _uiSkin.GetBedwarsItemIcon(player.CurrentItem, player.SwordLevel);
        if (itemIcon != null)
        {
            float reach = player.SwingTime > 0f ? 19f : 14f;
            Vector2 handPos = player.Position + new Vector2(0f, -bobY * 0.65f) + direction * reach + side * 4f;
            if (player.CurrentItem == ItemType.Fireball)
            {
                _spriteBatch.Draw(_glow, handPos, null, new Color(255, 120, 40) * 0.68f, 0f, new Vector2(64f), 0.24f, SpriteEffects.None, 0f);
            }

            float maxDim = Math.Max(1, Math.Max(itemIcon.Width, itemIcon.Height));
            float targetSize = player.CurrentItem == ItemType.Sword ? 22f : 18f;
            float iconScale = targetSize / maxDim;
            SpriteEffects weaponFlip = direction.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
            float drawRotation = baseAngle + (direction.X < 0f ? -swingAngleOffset : swingAngleOffset) + MathHelper.PiOver4;
            _spriteBatch.Draw(
                itemIcon,
                handPos,
                null,
                Color.White,
                drawRotation,
                new Vector2(itemIcon.Width * 0.5f, itemIcon.Height * 0.5f),
                iconScale,
                weaponFlip,
                0f);

            if (player.CurrentItem == ItemType.Sword && player.SwingTime > 0f)
            {
                DrawSwordSlashArc(player, baseAngle, swingProgress, swingRatio);
            }

            return;
        }

        // Missing-texture primitive fallback
        if (player.CurrentItem == ItemType.Sword)
        {
            Color swordColor = GetSwordSlashColor(player.SwordLevel);
            Vector2 hand = player.Position + direction * 9f + side * 5f;
            float swordLength = 18f + player.SwordLevel * 4f;
            _spriteBatch.Draw(
                _pixel,
                hand,
                null,
                swordColor,
                baseAngle + swingAngleOffset,
                Vector2.Zero,
                new Vector2(swordLength, 3f),
                SpriteEffects.None,
                0f);

            if (player.SwingTime > 0f)
            {
                DrawSwordSlashArc(player, baseAngle, swingProgress, swingRatio);
            }
        }
        else
        {
            Vector2 hand = player.Position + direction * 18f;
            switch (player.CurrentItem)
            {
                case ItemType.SpyDetector:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 5, (int)hand.Y - 5, 10, 10), new Color(120, 220, 255));
                    break;
                case ItemType.GoldenApple:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 5, (int)hand.Y - 4, 10, 10), Color.Red);
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 1, (int)hand.Y - 8, 5, 3), Color.Green);
                    break;
                case ItemType.Blocks:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 5, (int)hand.Y - 5, 10, 10), player.DisplayColor);
                    break;
                case ItemType.BeaconKit:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 5, (int)hand.Y - 5, 10, 10), Color.Gold);
                    break;
                case ItemType.Scissors:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 6, (int)hand.Y - 2, 12, 4), new Color(190, 190, 200));
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 2, (int)hand.Y - 6, 4, 12), new Color(190, 190, 200));
                    break;
                case ItemType.Bow:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 8, (int)hand.Y - 2, 16, 3), new Color(150, 110, 60));
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 6, (int)hand.Y - 6, 2, 12), new Color(220, 220, 220));
                    break;
                case ItemType.Tnt:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 6, (int)hand.Y - 6, 12, 12), Color.Red);
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 4, (int)hand.Y - 4, 8, 3), Color.White);
                    break;
                case ItemType.Fireball:
                    _spriteBatch.Draw(_glow, hand, null, new Color(255, 120, 40) * 0.7f, 0f, new Vector2(64, 64), 0.25f, SpriteEffects.None, 0f);
                    _spriteBatch.Draw(_pixel, new Rectangle((int)hand.X - 4, (int)hand.Y - 4, 8, 8), new Color(255, 150, 50));
                    break;
            }
        }
    }

    private void DrawSwordSlashArc(Player player, float baseAngle, float swingProgress, float slashAlpha)
    {
        Color swordColor = GetSwordSlashColor(player.SwordLevel);
        float startAngle = baseAngle - 0.65f;
        float endAngle = startAngle + swingProgress * 1.3f;

        for (int i = 0; i < 7; i++)
        {
            float t = i / 6f;
            float angle = startAngle + (endAngle - startAngle) * t;
            _spriteBatch.Draw(
                _pixel,
                player.Position,
                null,
                swordColor * slashAlpha * 0.72f,
                angle,
                new Vector2(0f, 0.5f),
                new Vector2(44f, 6f),
                SpriteEffects.None,
                0f);
        }
    }

    private static Color GetSwordSlashColor(int swordLevel)
    {
        return swordLevel switch
        {
            1 => new Color(150, 150, 150),
            2 => new Color(220, 220, 255),
            3 => new Color(80, 220, 255),
            _ => new Color(150, 110, 60)
        };
    }

    private void DrawFloatingTexts()
    {
        foreach (FloatingText text in _world.Texts)
        {
            float alpha = 1f - text.Age / text.Duration;
            _font.Draw(_spriteBatch, text.Text, text.Position, 1.2f, text.Color * alpha, true, true);
        }
    }

    private void DrawParticles()
    {
        foreach (Particle particle in _world.Particles)
        {
            float alpha = 1f - particle.Age / particle.Duration;
            int size = Math.Max(1, (int)particle.Size);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)particle.Position.X - size / 2, (int)particle.Position.Y - size / 2, size, size),
                particle.Color * alpha);
        }
    }

    private void DrawProjectiles()
    {
        foreach (Projectile projectile in _world.Projectiles)
        {
            switch (projectile.Kind)
            {
                case ProjectileKind.Meteor:
                    if (projectile.Fuse > 0f)
                    {
                        float progress = 1f - MathHelper.Clamp(
                            projectile.Fuse / Balance.NetherMeteorWarningTime,
                            0f,
                            1f);
                        float pulse = 0.55f + 0.3f * MathF.Sin((float)_world.Time * 10f);
                        int warningSize = 34 + (int)(progress * 28f);
                        _spriteBatch.Draw(
                            _glow,
                            projectile.Position,
                            null,
                            new Color(255, 80, 25) * (0.2f + progress * 0.35f),
                            0f,
                            new Vector2(64f),
                            0.55f,
                            SpriteEffects.None,
                            0f);
                        DrawMapRing(projectile.Position, warningSize, new Color(255, 145, 55) * pulse);
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle(
                                (int)projectile.Position.X - warningSize / 2,
                                (int)projectile.Position.Y - 2,
                                warningSize,
                                4),
                            new Color(255, 205, 90) * progress);
                    }
                    else
                    {
                        Vector2 direction = projectile.Velocity.LengthSquared() > 0.01f
                            ? Vector2.Normalize(projectile.Velocity)
                            : new Vector2(0f, 1f);
                        Vector2 tail = projectile.Position - direction * 82f;
                        DrawHotbarLine(tail, projectile.Position, new Color(255, 78, 20) * 0.6f, 12f);
                        DrawHotbarLine(tail + direction * 20f, projectile.Position, new Color(255, 170, 45) * 0.75f, 6f);
                        _spriteBatch.Draw(
                            _glow,
                            projectile.Position,
                            null,
                            new Color(255, 95, 24) * 0.9f,
                            0f,
                            new Vector2(64f),
                            0.8f,
                            SpriteEffects.None,
                            0f);
                        _spriteBatch.Draw(
                            _pixel,
                            new Rectangle((int)projectile.Position.X - 10, (int)projectile.Position.Y - 10, 20, 20),
                            new Color(255, 130, 35));
                    }
                    break;
                case ProjectileKind.Arrow:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)projectile.Position.X - 1, (int)projectile.Position.Y - 7, 2, 14), Color.White);
                    break;
                case ProjectileKind.Fireball:
                    _spriteBatch.Draw(_glow, projectile.Position, null, new Color(255, 120, 40) * 0.8f, 0f, new Vector2(64, 64), 0.6f, SpriteEffects.None, 0f);
                    _spriteBatch.Draw(_pixel, new Rectangle((int)projectile.Position.X - 5, (int)projectile.Position.Y - 5, 10, 10), new Color(255, 150, 50));
                    break;
                case ProjectileKind.Tnt:
                    _spriteBatch.Draw(_pixel, new Rectangle((int)projectile.Position.X - 8, (int)projectile.Position.Y - 8, 16, 16), Color.Red);
                    _spriteBatch.Draw(_pixel, new Rectangle((int)projectile.Position.X - 5, (int)projectile.Position.Y - 6, 10, 4), Color.White);
                    _font.Draw(_spriteBatch, "TNT", projectile.Position, 0.7f, Color.White, true, true);
                    break;
            }
        }
    }

    private void DrawHud()
    {
        if (IsModalUi(_world.Ui))
        {
            DrawActiveModalUi();
            return;
        }

        Player player = _world.Controlled;
        if (player.Alive && player.MaxHealth > 0f)
        {
            float lowHpRatio = MathHelper.Clamp(player.Health / player.MaxHealth, 0f, 1f);
            if (lowHpRatio < 0.30f)
            {
                _uiSkin.DrawLowHealthVignette(_spriteBatch, _pixel, ScreenWidth, ScreenHeight, lowHpRatio, _hudOpacity);
            }
        }

        int topRightX = ScreenWidth - HudMargin - TopHudPanelWidth;

        DrawPlayerStatusPanel(player);
        DrawBedStatusPanel(player, topRightX);

        if (_world.FinalBattleStarted)
        {
            int alivePanelY = HudMargin + TopHudPanelHeight + 10;
            Rectangle alivePanel = new(topRightX, alivePanelY, TopHudPanelWidth, 104);
            _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, alivePanel, _hudOpacity, borderPixels: 16);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(alivePanel.X + 12, alivePanel.Y + 4, alivePanel.Width - 24, 2),
                UiTheme.WithAlpha(UiTheme.CrimsonBlood, _hudOpacity * 0.85f));
            _font.Draw(_spriteBatch, "剩余人数", new Vector2(topRightX + TopHudPanelWidth / 2f, alivePanelY + 22), 1.05f, UiTheme.WithAlpha(UiTheme.TarnishedGold, _hudOpacity), true, true);
            int teamColWidth = (TopHudPanelWidth - 32) / TeamPalette.All.Length;
            for (int ti = 0; ti < TeamPalette.All.Length; ti++)
            {
                TeamColor team = TeamPalette.All[ti];
                string segment = TeamPalette.Name(team)[0].ToString() + _world.Players.Count(p => p.Alive && p.Team == team);
                float colCenterX = topRightX + 16 + ti * teamColWidth + teamColWidth / 2f;
                _font.DrawFitted(_spriteBatch, segment, new Vector2(colCenterX, alivePanelY + 66), teamColWidth - 6, 1.25f, UiTheme.WithAlpha(TeamPalette.Color(team), _hudOpacity), true, true);
            }
        }

        float countdownSeconds = Balance.FinalBattleTime - _world.Time;
        TimeSpan remaining = TimeSpan.FromSeconds(Math.Max(0f, countdownSeconds));
        string centerText = _world.SessionType == GameSessionType.Tutorial
            ? "新手教程"
            : _world.FinalBattleStarted
                ? "最终决战中"
                : "最终决战 " + remaining.Minutes.ToString("00") + ":" + remaining.Seconds.ToString("00");
        float centerTextScale = _world.FinalBattleStarted ? 1.15f : 1.05f;
        int centerPanelWidth = Math.Max(
            236,
            (int)_font.Measure(centerText, centerTextScale).X + 64);
        int centerPanelX = (ScreenWidth - centerPanelWidth) / 2;
        Rectangle centerBanner = new(centerPanelX, 12, centerPanelWidth, 44);
        float centerUnfurl = UiAnimator.EaseOutCubic(_finalBattleBannerUnfurl);
        float centerTextAlpha = Math.Clamp((centerUnfurl - 0.25f) / 0.75f, 0f, 1f) * _hudOpacity;
        if (_world.FinalBattleStarted && _world.SessionType != GameSessionType.Tutorial)
        {
            _uiSkin.DrawEventBannerUnfurl(
                _spriteBatch,
                _pixel,
                centerBanner,
                centerUnfurl,
                _hudOpacity,
                UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.35f));
            if (centerTextAlpha > 0.01f)
            {
                _font.DrawInBox(_spriteBatch, centerText, centerBanner, centerTextScale, UiTheme.WithAlpha(UiTheme.TarnishedGold, centerTextAlpha), TextAlign.Center, paddingX: 20f, shadow: true);
            }
        }
        else
        {
            Color? bannerTint = _world.SessionType == GameSessionType.Tutorial
                ? (Color?)UiTheme.Mix(Color.White, UiTheme.Green, 0.25f)
                : null;
            _uiSkin.DrawEventBannerUnfurl(_spriteBatch, _pixel, centerBanner, centerUnfurl, _hudOpacity, bannerTint);
            Color centerColor = _world.SessionType == GameSessionType.Tutorial
                ? UiTheme.Green
                : UiTheme.BoneWhite;
            if (centerTextAlpha > 0.01f)
            {
                _font.DrawInBox(_spriteBatch, centerText, centerBanner, centerTextScale, UiTheme.WithAlpha(centerColor, centerTextAlpha), TextAlign.Center, paddingX: 20f, shadow: true);
            }
        }

        DrawHotbar(player);
        DrawVoidWarning(player);
        DrawMapEventBanner(player);

        if (!player.Alive)
        {
            Rectangle deathPanel = new(340, 190, 600, 170);
            _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, deathPanel, 0.96f, UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.18f));
            if (_world.IsBedAlive(player.Team))
            {
                _font.DrawFitted(_spriteBatch, "你已死亡", new Vector2(ScreenWidth / 2f, 248f), deathPanel.Width - 48, 2.2f, UiTheme.CrimsonBlood, true, true);
                _font.DrawFitted(_spriteBatch, "重生倒计时 " + Math.Max(0f, player.RespawnTimer).ToString("0.0"), new Vector2(ScreenWidth / 2f, 312f), deathPanel.Width - 48, 1.55f, UiTheme.SoulCyan, true, true);
            }
            else
            {
                _font.DrawFitted(_spriteBatch, "你的床已被摧毁", new Vector2(ScreenWidth / 2f, 248f), deathPanel.Width - 48, 2.0f, UiTheme.CrimsonBlood, true, true);
                _font.DrawFitted(_spriteBatch, "无法重生，等待队伍淘汰", new Vector2(ScreenWidth / 2f, 312f), deathPanel.Width - 48, 1.45f, UiTheme.TextMuted, true, true);
            }
        }

        if (_world.Ui == UiMode.Pause)
        {
            DrawPauseMenu();
        }

        if (_world.SessionType == GameSessionType.Tutorial && _world.Ui != UiMode.Pause)
        {
            DrawTutorialOverlay();
        }
    }

    private void DrawPlayerStatusPanel(Player player)
    {
        Rectangle panel = new(HudMargin, HudMargin, TopHudPanelWidth, ResourceHudPanelHeight);
        Color teamColor = TeamPalette.Color(player.Team);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, _hudOpacity, borderPixels: 16);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 12, panel.Y + 4, panel.Width - 24, 2),
            UiTheme.WithAlpha(UiTheme.Mix(UiTheme.TarnishedGold, teamColor, 0.35f), _hudOpacity * 0.85f));
        _font.DrawInBox(
            _spriteBatch,
            "资源",
            new Rectangle(panel.X + 14, panel.Y + 8, 56, 26),
            0.88f,
            UiTheme.WithAlpha(UiTheme.TarnishedGold, _hudOpacity),
            TextAlign.Left,
            paddingX: 0f,
            shadow: true);

        float hpRatio = player.MaxHealth > 0f ? MathHelper.Clamp(player.Health / player.MaxHealth, 0f, 1f) : 0f;
        Rectangle hpBar = new(panel.X + 74, panel.Y + 13, 240, 16);
        _uiSkin.DrawHpBar(_spriteBatch, _pixel, hpBar, hpRatio, _uiAnim.BedwarsHpTrail, _hudOpacity);
        _font.DrawInBox(
            _spriteBatch,
            (int)Math.Ceiling(player.Health) + "/" + (int)player.MaxHealth,
            hpBar,
            0.72f,
            UiTheme.WithAlpha(UiTheme.BoneWhite, _hudOpacity),
            TextAlign.Center,
            paddingX: 4f,
            shadow: true);

        DrawTextRightAligned(
            TeamPalette.Name(player.Team),
            panel.Right - 14,
            panel.Y + 21,
            0.88f,
            UiTheme.WithAlpha(teamColor, _hudOpacity),
            true,
            verticallyCentered: true,
            maxWidth: 96f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 14, panel.Y + 37, panel.Width - 28, 1),
            UiTheme.WithAlpha(UiTheme.Border, _hudOpacity * 0.45f));

        DrawHudStat(
            panel.X + 14,
            panel.Y + 47,
            _uiSkin.GetResourceIcon(ResourceKind.Iron),
            Color.White,
            UiTheme.TextMuted,
            "铁",
            _uiAnim.DisplayIron.ToString(),
            _uiAnim.IronPopTimer,
            _uiAnim.IronLastDelta,
            UiTheme.BoneWhite);
        DrawHudStat(
            panel.X + 114,
            panel.Y + 47,
            _uiSkin.GetResourceIcon(ResourceKind.Gold),
            Color.White,
            UiTheme.TarnishedGold,
            "金",
            _uiAnim.DisplayGold.ToString(),
            _uiAnim.GoldPopTimer,
            _uiAnim.GoldLastDelta,
            UiTheme.TarnishedGold);
        DrawHudStat(
            panel.X + 214,
            panel.Y + 47,
            _uiSkin.GetResourceIcon(ResourceKind.Diamond),
            Color.White,
            UiTheme.SoulCyan,
            "钻",
            _uiAnim.DisplayDiamond.ToString(),
            _uiAnim.DiamondPopTimer,
            _uiAnim.DiamondLastDelta,
            UiTheme.SoulCyan);
        DrawHudStat(panel.X + 314, panel.Y + 47, _uiSkin.IconBlock, Color.White, UiTheme.SoulCyan, "方块", player.Blocks.ToString());

        Texture2D? armorIcon = _uiSkin.GetArmorIcon(player.ArmorLevel) ?? _uiSkin.IconIronArmor;
        Color armorIconTint = player.ArmorLevel > 0 ? Color.White : UiTheme.WithAlpha(UiTheme.TextMuted, 0.45f);
        DrawHudStat(
            panel.X + 14,
            panel.Y + 75,
            armorIcon,
            armorIconTint,
            player.ArmorLevel > 0 ? UiTheme.BoneWhite : UiTheme.TextMuted,
            "甲",
            "Lv" + player.ArmorLevel);
        DrawHudStat(
            panel.X + 114,
            panel.Y + 75,
            _uiSkin.IconBeacon,
            player.BeaconKits > 0 ? Color.White : UiTheme.WithAlpha(UiTheme.TextMuted, 0.45f),
            player.BeaconKits > 0 ? UiTheme.TarnishedGold : UiTheme.TextMuted,
            "信标",
            player.BeaconKits.ToString());
        DrawHudStat(
            panel.X + 214,
            panel.Y + 75,
            _uiSkin.IconSpyMask,
            player.IsDisguised ? UiTheme.Mix(Color.White, player.DisplayColor, 0.45f) : UiTheme.WithAlpha(UiTheme.TextMuted, 0.42f),
            player.IsDisguised ? player.DisplayColor : UiTheme.TextMuted,
            "伪装",
            player.IsDisguised ? TeamPalette.Name(player.DisplayTeam) : "关");
        DrawHudStat(
            panel.X + 314,
            panel.Y + 75,
            _uiSkin.IconSpeedPotion,
            player.SpeedBoostTimer > 0f ? Color.White : UiTheme.WithAlpha(UiTheme.TextMuted, 0.42f),
            player.SpeedBoostTimer > 0f ? UiTheme.Green : UiTheme.TextMuted,
            "加速",
            player.SpeedBoostTimer > 0f
                ? player.SpeedBoostTimer.ToString("0.0") + "s"
                : "--");
    }

    private void DrawHudStat(
        float x,
        float y,
        Texture2D? icon,
        Color iconTint,
        Color accent,
        string label,
        string value,
        float popTimer = 0f,
        int popDelta = 0,
        Color? popHighlightColor = null)
    {
        if (icon != null)
        {
            _uiSkin.DrawIconFit(
                _spriteBatch,
                icon,
                new Rectangle((int)x, (int)y + 1, 16, 16),
                UiTheme.WithAlpha(iconTint, _hudOpacity));
        }
        else
        {
            _spriteBatch.Draw(_pixel, new Rectangle((int)x + 5, (int)y + 6, 6, 6), UiTheme.WithAlpha(accent, _hudOpacity));
        }

        const float labelScale = 0.78f;
        float popNorm = Math.Clamp(popTimer / 0.35f, 0f, 1f);
        float popBump = popNorm > 0f ? MathF.Sin(popNorm * MathF.PI) : 0f;
        float valueScale = 0.86f * (1f + 0.22f * popBump);
        Vector2 labelSize = _font.Measure(label, labelScale);
        float rowCenter = y + 9f;
        float labelX = x + 19f;
        float valueX = MathF.Max(labelX + labelSize.X + 4f, label.Length > 1 ? x + 52f : x + 38f);
        float maxValueWidth = MathF.Max(28f, 96f - (valueX - x));
        (string fittedValue, float fittedValueScale) = _font.FitTextToWidth(value, maxValueWidth, valueScale, minScale: 0.56f, ellipsis: true);
        Vector2 valueSize = _font.Measure(fittedValue, fittedValueScale);
        Color highlightTarget = popHighlightColor ?? UiTheme.TarnishedGold;
        Color valueColor = popNorm > 0f
            ? UiTheme.Mix(UiTheme.BoneWhite, highlightTarget, 0.45f + 0.40f * popBump)
            : UiTheme.BoneWhite;
        _font.Draw(
            _spriteBatch,
            label,
            new Vector2(labelX, rowCenter - labelSize.Y / 2f),
            labelScale,
            UiTheme.WithAlpha(UiTheme.TextMuted, _hudOpacity),
            false,
            true);
        _font.Draw(
            _spriteBatch,
            fittedValue,
            new Vector2(valueX, rowCenter - valueSize.Y / 2f),
            fittedValueScale,
            UiTheme.WithAlpha(valueColor, _hudOpacity),
            false,
            true);

        if (popNorm > 0f && popDelta > 0)
        {
            float rise = (1f - popNorm) * 14f;
            float deltaAlpha = Math.Clamp(popNorm * 1.4f, 0f, 1f) * _hudOpacity;
            _font.Draw(
                _spriteBatch,
                "+" + popDelta,
                new Vector2(valueX + valueSize.X * 0.5f, rowCenter - 14f - rise),
                0.78f,
                UiTheme.WithAlpha(highlightTarget, deltaAlpha),
                true,
                true);
        }
    }

    private void DrawBedStatusPanel(Player player, int x)
    {
        Rectangle panel = new(x, HudMargin, TopHudPanelWidth, TopHudPanelHeight);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, _hudOpacity, borderPixels: 16);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 12, panel.Y + 4, panel.Width - 24, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, _hudOpacity * 0.75f));
        _font.DrawInBox(
            _spriteBatch,
            "队伍床耐久",
            new Rectangle(panel.X + 14, panel.Y + 8, 220, 26),
            0.88f,
            UiTheme.WithAlpha(UiTheme.TarnishedGold, _hudOpacity),
            TextAlign.Left,
            paddingX: 0f,
            shadow: true);
        DrawTextRightAligned(
            "击杀 " + player.KillCount,
            panel.Right - 14,
            panel.Y + 21,
            0.84f,
            UiTheme.WithAlpha(UiTheme.BoneWhite, _hudOpacity),
            true,
            verticallyCentered: true,
            maxWidth: 140f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 14, panel.Y + 37, panel.Width - 28, 1),
            UiTheme.WithAlpha(UiTheme.Border, _hudOpacity * 0.45f));

        for (int i = 0; i < TeamPalette.All.Length; i++)
        {
            TeamColor team = TeamPalette.All[i];
            float hp = _world.BedHealth.TryGetValue(team, out float value) ? value : 0f;
            bool bedAlive = hp > 0f;
            float ratio = MathHelper.Clamp(hp / 180f, 0f, 1f);
            int cellX = panel.X + 16 + (i % 2) * 202;
            int cellY = panel.Y + 45 + (i / 2) * 38;
            Color color = TeamPalette.Color(team);

            Rectangle crestRect = new(cellX, cellY - 1, 16, 16);
            Color crestTint = bedAlive
                ? UiTheme.WithAlpha(UiTheme.Mix(color, UiTheme.BoneWhite, 0.25f), _hudOpacity)
                : UiTheme.WithAlpha(UiTheme.CrimsonBlood * 0.45f, _hudOpacity);
            _uiSkin.DrawIconFit(_spriteBatch, _uiSkin.IconBedCrest, crestRect, crestTint);

            _font.Draw(
                _spriteBatch,
                TeamPalette.Name(team),
                new Vector2(cellX + 20, cellY),
                0.82f,
                UiTheme.WithAlpha(bedAlive ? color : UiTheme.TextMuted, _hudOpacity),
                false,
                true);
            string healthText = bedAlive ? ((int)Math.Ceiling(hp)).ToString() : "破";
            DrawTextRightAligned(
                healthText,
                cellX + 176,
                cellY,
                0.78f,
                UiTheme.WithAlpha(bedAlive ? UiTheme.BoneWhite : UiTheme.CrimsonBlood, _hudOpacity),
                true);

            Rectangle bar = new(cellX, cellY + 18, 176, 10);
            _uiSkin.DrawBedBar(_spriteBatch, _pixel, bar, ratio, bedAlive ? _hudOpacity : _hudOpacity * 0.55f);
        }
    }

    private void DrawHotbar(Player player)
    {
        MouseState mouse = Mouse.GetState();
        int hovered = GetHotbarHoveredIndex(mouse);
        Rectangle firstSlot = GetHotbarSlotBounds(0);
        Rectangle lastSlot = GetHotbarSlotBounds(6);
        Rectangle hotbarBackdrop = new(
            firstSlot.X - 8,
            firstSlot.Y - 8,
            lastSlot.Right - firstSlot.Left + 16,
            firstSlot.Height + 16);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, hotbarBackdrop, _hudOpacity * 0.94f, borderPixels: 16);

        for (int i = 0; i < 7; i++)
        {
            Rectangle baseBounds = GetHotbarSlotBounds(i);
            int lift = _uiAnim.GetBedwarsHotbarLift(i);
            Rectangle bounds = new(baseBounds.X, baseBounds.Y - lift, baseBounds.Width, baseBounds.Height);
            bool unlocked = IsHotbarSlotUnlocked(player, i);
            bool selected = unlocked && player.SelectedItem == i;
            bool hover = hovered == i;
            ItemType item = GetHotbarItemType(i);
            UiSlotStyle slotStyle = selected
                ? (item == ItemType.SpyDetector ? UiSlotStyle.Soul : UiSlotStyle.Selected)
                : (hover && unlocked ? UiSlotStyle.Soul : UiSlotStyle.Normal);

            Texture2D? icon = _uiSkin.GetBedwarsItemIcon(item, player.SwordLevel);
            Color iconTint = unlocked ? Color.White : UiTheme.WithAlpha(UiTheme.TextMuted, 0.35f);
            _uiSkin.DrawSlot(
                _spriteBatch,
                _pixel,
                bounds,
                slotStyle,
                icon,
                _hudOpacity,
                iconPadding: 9,
                iconTint: iconTint);

            if (icon == null)
            {
                DrawHotbarItemIcon(player, i, bounds, unlocked ? _hudOpacity : 0.24f * _hudOpacity);
            }

            float cooldownRatio = GetHotbarSlotCooldownRatio(player, i, item, unlocked);
            if (cooldownRatio > 0.001f)
            {
                _uiSkin.DrawCooldownWipe(_spriteBatch, _pixel, bounds, cooldownRatio);
            }

            Color keyColor = selected
                ? UiTheme.TarnishedGold
                : (unlocked ? UiTheme.BoneWhite : UiTheme.TextMuted * 0.65f);
            _font.Draw(
                _spriteBatch,
                (i + 1).ToString(),
                new Vector2(bounds.X + 5, bounds.Y + 2),
                0.68f,
                UiTheme.WithAlpha(keyColor, _hudOpacity),
                false,
                true);

            string? count = GetHotbarCountText(player, i);
            if (!string.IsNullOrEmpty(count))
            {
                float scale = count.Length > 2 ? 0.66f : 0.82f;
                Vector2 size = _font.Measure(count, scale);
                Color countColor = selected
                    ? UiTheme.TarnishedGold
                    : (unlocked ? UiTheme.BoneWhite : UiTheme.TextMuted * 0.65f);
                _font.Draw(
                    _spriteBatch,
                    count,
                    new Vector2(bounds.Right - size.X - 5, bounds.Bottom - size.Y - 4),
                    scale,
                    UiTheme.WithAlpha(countColor, _hudOpacity),
                    false,
                    true);
            }
        }

        int hotbarWidth = lastSlot.Right - firstSlot.Left;
        Rectangle health = new(firstSlot.X, firstSlot.Y - 28, hotbarWidth, 20);
        float healthRatio = player.MaxHealth > 0f ? MathHelper.Clamp(player.Health / player.MaxHealth, 0f, 1f) : 0f;
        _uiSkin.DrawHpBar(_spriteBatch, _pixel, health, healthRatio, _uiAnim.BedwarsHpTrail, _hudOpacity);
        string healthText = (int)Math.Ceiling(player.Health) + " / " + (int)player.MaxHealth;
        if (player.TeleportCooldown > 0f)
        {
            healthText += "   传送 " + player.TeleportCooldown.ToString("0.0");
        }
        _font.DrawInBox(_spriteBatch, healthText, health, 0.92f, UiTheme.WithAlpha(UiTheme.BoneWhite, _hudOpacity), TextAlign.Center, paddingX: 12f, shadow: true);
    }

    private static float GetHotbarSlotCooldownRatio(Player player, int slotIndex, ItemType item, bool unlocked)
    {
        if (!unlocked)
        {
            return 0f;
        }

        return item switch
        {
            ItemType.Sword when player.AttackCooldown > 0f => Math.Clamp(player.AttackCooldown / 0.55f, 0f, 1f),
            ItemType.SpyDetector when player.SelectedItem == slotIndex && player.AttackCooldown > 0f => Math.Clamp(player.AttackCooldown / 0.55f, 0f, 1f),
            ItemType.Scissors when player.SelectedItem == slotIndex && player.AttackCooldown > 0f => Math.Clamp(player.AttackCooldown / 0.45f, 0f, 1f),
            ItemType.Bow when player.RangedCooldown > 0f => Math.Clamp(player.RangedCooldown / 0.7f, 0f, 1f),
            ItemType.Tnt when player.RangedCooldown > 0f => Math.Clamp(player.RangedCooldown / 1.2f, 0f, 1f),
            ItemType.Fireball when player.RangedCooldown > 0f => Math.Clamp(player.RangedCooldown / 1.5f, 0f, 1f),
            _ => 0f
        };
    }

    private static ItemType GetHotbarItemType(int slot)
    {
        return slot switch
        {
            0 => ItemType.Sword,
            1 => ItemType.SpyDetector,
            2 => ItemType.GoldenApple,
            3 => ItemType.Scissors,
            4 => ItemType.Bow,
            5 => ItemType.Tnt,
            6 => ItemType.Fireball,
            _ => ItemType.Sword
        };
    }

    private void DrawVoidWarning(Player player)
    {
        if (!player.Alive || !player.IsFalling)
        {
            return;
        }

        float remaining = Math.Max(0f, Balance.VoidFallDelay - player.FallTimer);
        float pulse = 0.76f + 0.24f * MathF.Sin((float)_world.Time * 10f);
        float unfurl = UiAnimator.EaseOutCubic(_mapEventBannerUnfurl);
        float textAlpha = Math.Clamp((unfurl - 0.25f) / 0.75f, 0f, 1f) * pulse * _hudOpacity;
        Rectangle warning = new(ScreenWidth / 2 - 230, 148, 460, 72);
        _uiSkin.DrawEventBannerUnfurl(
            _spriteBatch,
            _pixel,
            warning,
            unfurl,
            pulse * _hudOpacity,
            UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.45f));
        if (textAlpha > 0.01f)
        {
            _font.Draw(
                _spriteBatch,
                "虚空警告",
                new Vector2(warning.Center.X, warning.Y + 23),
                1.85f,
                UiTheme.WithAlpha(UiTheme.BoneWhite, textAlpha),
                true,
                true);
            _font.Draw(
                _spriteBatch,
                "坠落倒计时 " + remaining.ToString("0.0") + "s",
                new Vector2(warning.Center.X, warning.Y + 52),
                1.15f,
                UiTheme.WithAlpha(UiTheme.TarnishedGold, textAlpha),
                true,
                true);
        }
    }

    private bool TryGetIncomingMeteorFuse(out float minFuse)
    {
        minFuse = float.MaxValue;
        for (int i = 0; i < _world.Projectiles.Count; i++)
        {
            Projectile projectile = _world.Projectiles[i];
            if (projectile.Kind == ProjectileKind.Meteor && projectile.Fuse > 0f && projectile.Fuse < minFuse)
            {
                minFuse = projectile.Fuse;
            }
        }

        return minFuse < float.MaxValue;
    }

    private void DrawMapEventBanner(Player player)
    {
        if (!player.Alive || player.IsFalling)
        {
            return;
        }

        float unfurl = UiAnimator.EaseOutCubic(_mapEventBannerUnfurl);
        float textAlpha = Math.Clamp((unfurl - 0.25f) / 0.75f, 0f, 1f) * _hudOpacity;

        if (_world.ActiveMapEvent == MapEventKind.None ||
            _world.MapEventPhase == MapEventPhase.None)
        {
            if (TryGetIncomingMeteorFuse(out float meteorFuse))
            {
                Rectangle meteorBanner = new(ScreenWidth / 2 - 210, 148, 420, 64);
                _uiSkin.DrawEventBannerUnfurl(
                    _spriteBatch,
                    _pixel,
                    meteorBanner,
                    unfurl,
                    _hudOpacity,
                    UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.42f));
                if (textAlpha > 0.01f)
                {
                    _font.Draw(
                        _spriteBatch,
                        "陨石警告",
                        new Vector2(meteorBanner.Center.X, meteorBanner.Y + 19),
                        1.5f,
                        UiTheme.WithAlpha(UiTheme.TarnishedGold, textAlpha),
                        true,
                        true);
                    _font.Draw(
                        _spriteBatch,
                        "落点锁定  " + Math.Max(0f, meteorFuse).ToString("0.0") + "s",
                        new Vector2(meteorBanner.Center.X, meteorBanner.Y + 46),
                        1.0f,
                        UiTheme.WithAlpha(UiTheme.BoneWhite, textAlpha),
                        true,
                        true);
                }
            }

            return;
        }

        bool sandstorm = _world.ActiveMapEvent == MapEventKind.Sandstorm;
        string name = sandstorm ? "沙尘暴" : "极寒风暴";
        string status = _world.MapEventPhase == MapEventPhase.Warning
            ? "即将来袭  " + Math.Max(0f, _world.MapEventTimer).ToString("0.0") + "s"
            : "持续中  " + Math.Max(0f, _world.MapEventTimer).ToString("0.0") + "s";
        Color accent = sandstorm ? UiTheme.TarnishedGold : UiTheme.SoulCyan;
        Color bannerTint = sandstorm
            ? UiTheme.Mix(Color.White, UiTheme.TarnishedGold, 0.32f)
            : UiTheme.Mix(Color.White, UiTheme.SoulCyan, 0.32f);
        Rectangle banner = new(ScreenWidth / 2 - 210, 148, 420, 64);
        _uiSkin.DrawEventBannerUnfurl(_spriteBatch, _pixel, banner, unfurl, _hudOpacity, bannerTint);
        if (textAlpha > 0.01f)
        {
            _font.Draw(
                _spriteBatch,
                name,
                new Vector2(banner.Center.X, banner.Y + 19),
                1.55f,
                UiTheme.WithAlpha(accent, textAlpha),
                true,
                true);
            _font.Draw(
                _spriteBatch,
                status,
                new Vector2(banner.Center.X, banner.Y + 46),
                1.0f,
                UiTheme.WithAlpha(UiTheme.BoneWhite, textAlpha),
                true,
                true);
        }
    }

    private void DrawHotbarItemIcon(Player player, int slot, Rectangle bounds, float alpha)
    {
        Vector2 center = bounds.Center.ToVector2();
        switch (slot)
        {
            case 0:
            {
                Color blade = player.SwordLevel switch
                {
                    >= 3 => new Color(90, 225, 245),
                    2 => new Color(205, 213, 220),
                    _ => new Color(145, 150, 155)
                };
                DrawHotbarLine(center + new Vector2(-8f, 10f), center + new Vector2(9f, -11f), blade * alpha, 4f);
                DrawHotbarLine(center + new Vector2(-11f, 4f), center + new Vector2(-2f, 12f), new Color(210, 180, 90) * alpha, 4f);
                DrawHotbarLine(center + new Vector2(-5f, 12f), center + new Vector2(1f, 17f), new Color(125, 82, 42) * alpha, 4f);
                break;
            }
            case 1:
            {
                Color lens = new Color(105, 220, 255) * alpha;
                _spriteBatch.Draw(_glow, center, null, lens * 0.65f, 0f, new Vector2(64f), 0.2f, SpriteEffects.None, 0f);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - 11, (int)center.Y - 7, 22, 14), new Color(24, 55, 75) * alpha);
                DrawMapRing(center, 18, lens);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - 3, (int)center.Y - 3, 6, 6), Color.White * alpha);
                break;
            }
            case 2:
            {
                Color apple = new Color(255, 205, 55) * alpha;
                _spriteBatch.Draw(_glow, center, null, apple * 0.55f, 0f, new Vector2(64f), 0.22f, SpriteEffects.None, 0f);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - 10, (int)center.Y - 8, 20, 17), apple);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - 1, (int)center.Y - 14, 4, 7), new Color(112, 82, 35) * alpha);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X + 3, (int)center.Y - 14, 8, 4), new Color(80, 205, 95) * alpha);
                break;
            }
            case 3:
            {
                Color metal = new Color(205, 210, 220) * alpha;
                DrawHotbarLine(center + new Vector2(-12f, -9f), center + new Vector2(10f, 11f), metal, 4f);
                DrawHotbarLine(center + new Vector2(12f, -9f), center + new Vector2(-10f, 11f), metal, 4f);
                DrawMapRing(center, 18, new Color(120, 128, 140) * alpha);
                break;
            }
            case 4:
            {
                Color wood = new Color(160, 115, 60) * alpha;
                Vector2[] arc =
                {
                    center + new Vector2(-10f, -14f),
                    center + new Vector2(-15f, -7f),
                    center + new Vector2(-16f, 0f),
                    center + new Vector2(-15f, 7f),
                    center + new Vector2(-10f, 14f)
                };
                for (int i = 0; i < arc.Length - 1; i++)
                {
                    DrawHotbarLine(arc[i], arc[i + 1], wood, 3f);
                }
                DrawHotbarLine(arc[0], arc[^1], new Color(225, 225, 225) * alpha, 2f);
                DrawHotbarLine(center + new Vector2(-13f, 0f), center + new Vector2(13f, 0f), new Color(210, 180, 90) * alpha, 2f);
                break;
            }
            case 5:
            {
                Color red = new Color(205, 55, 45) * alpha;
                Rectangle body = new((int)center.X - 11, (int)center.Y - 9, 22, 18);
                _spriteBatch.Draw(_pixel, body, red);
                _spriteBatch.Draw(_pixel, new Rectangle(body.X, body.Y + 6, body.Width, 5), new Color(235, 230, 215) * alpha);
                _font.Draw(_spriteBatch, "TNT", center, 0.58f, Color.White * alpha, true, true);
                break;
            }
            case 6:
            {
                Color fire = new Color(255, 135, 45) * alpha;
                _spriteBatch.Draw(_glow, center, null, fire * 0.75f, 0f, new Vector2(64f), 0.28f, SpriteEffects.None, 0f);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - 7, (int)center.Y - 7, 14, 14), fire);
                _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - 3, (int)center.Y - 3, 6, 6), new Color(255, 230, 120) * alpha);
                break;
            }
        }
    }

    private void DrawHotbarLine(Vector2 start, Vector2 end, Color color, float thickness)
    {
        Vector2 delta = end - start;
        float length = delta.Length();
        if (length <= 0.01f)
        {
            return;
        }

        _spriteBatch.Draw(
            _pixel,
            start,
            null,
            color,
            MathF.Atan2(delta.Y, delta.X),
            new Vector2(0f, 0.5f),
            new Vector2(length, thickness),
            SpriteEffects.None,
            0f);
    }

    private static bool IsHotbarSlotUnlocked(Player player, int slot)
    {
        return slot switch
        {
            0 => true,
            1 => player.SpyDetectorUses > 0,
            2 => player.GoldenApples > 0,
            3 => player.HasScissors,
            4 => player.HasBow,
            5 => player.Tnt > 0,
            6 => player.Fireballs > 0,
            _ => false
        };
    }

    private static string? GetHotbarCountText(Player player, int slot)
    {
        return slot switch
        {
            0 => "L" + player.SwordLevel,
            1 => player.SpyDetectorUses.ToString(),
            2 => player.GoldenApples.ToString(),
            3 => player.HasScissors ? "1" : string.Empty,
            4 => player.Arrows.ToString(),
            5 => player.Tnt.ToString(),
            6 => player.Fireballs.ToString(),
            _ => null
        };
    }

    private static Rectangle GetHotbarSlotBounds(int index)
    {
        int width = 7 * HotbarSlotSize + 6 * HotbarSlotGap;
        int startX = (ScreenWidth - width) / 2;
        return new Rectangle(
            startX + index * (HotbarSlotSize + HotbarSlotGap),
            ScreenHeight - HotbarSlotSize - 16,
            HotbarSlotSize,
            HotbarSlotSize);
    }

    private static int GetHotbarHoveredIndex(MouseState mouse)
    {
        Point position = new(mouse.X, mouse.Y);
        for (int i = 0; i < 7; i++)
        {
            if (GetHotbarSlotBounds(i).Contains(position))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsModalUi(UiMode ui)
    {
        return ui is UiMode.Shop or UiMode.Beacon or UiMode.Teleport or UiMode.Warehouse;
    }

    private void DrawActiveModalUi()
    {
        float backdropAlpha = 0.56f * Math.Clamp(_uiAnim.ModalProgress, 0.25f, 1f);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), UiTheme.WithAlpha(UiTheme.VoidBlack, backdropAlpha));
        switch (_world.Ui)
        {
            case UiMode.Shop:
                DrawShop();
                break;
            case UiMode.Beacon:
                DrawBeaconUi();
                break;
            case UiMode.Teleport:
                DrawTeleportUi();
                break;
            case UiMode.Warehouse:
                DrawWarehouseUi();
                break;
        }
    }

    private void DrawTutorialOverlay()
    {
        Rectangle panel = new(ScreenWidth - 296, 170, 282, 206);
        Color accent = _tutorialStepFlashTimer > 0f
            ? UiTheme.Green
            : UiTheme.SoulCyan;
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, _hudOpacity, borderPixels: 16);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 12, panel.Y + 4, panel.Width - 24, 2),
            UiTheme.WithAlpha(accent, _hudOpacity * 0.85f));

        int stepNumber = Math.Min(12, (int)_tutorialStep + 1);
        _font.Draw(_spriteBatch, "新手教程  " + stepNumber + "/12", new Vector2(panel.X + 16, panel.Y + 14), 1.05f, UiTheme.WithAlpha(accent, _hudOpacity), false, true);
        DrawWrappedText(GetTutorialObjective(), new Vector2(panel.X + 16, panel.Y + 46), panel.Width - 32, 0.92f, UiTheme.WithAlpha(UiTheme.BoneWhite, _hudOpacity), 3);
        DrawWrappedText(GetTutorialHint(), new Vector2(panel.X + 16, panel.Y + 120), panel.Width - 32, 0.82f, UiTheme.WithAlpha(UiTheme.TextMuted, _hudOpacity), 3);

        if (_tutorialStepFlashTimer > 0f)
        {
            DrawTextRightAligned("目标完成", panel.Right - 16, panel.Y + 16, 0.85f, UiTheme.WithAlpha(UiTheme.Green, _hudOpacity), true);
        }
    }

    private (Texture2D? Icon, Color Tint) GetShopEntryIcon(int page, int index)
    {
        return page switch
        {
            0 => index switch
            {
                0 => (_uiSkin.IconBlock, Color.White),
                1 => (_uiSkin.IconBeacon, Color.White),
                2 => (_uiSkin.IconSpyDetector, Color.White),
                3 => (_uiSkin.IconSpyMask, UiTheme.Mix(Color.White, TeamPalette.Color(TeamColor.Blue), 0.45f)),
                4 => (_uiSkin.IconSpyMask, UiTheme.Mix(Color.White, TeamPalette.Color(TeamColor.Green), 0.45f)),
                5 => (_uiSkin.IconSpyMask, UiTheme.Mix(Color.White, TeamPalette.Color(TeamColor.Yellow), 0.45f)),
                6 => (_uiSkin.IconBedCrest, UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.35f)),
                _ => (null, Color.White)
            },
            1 => index switch
            {
                0 => (_uiSkin.IconStoneSword, Color.White),
                1 => (_uiSkin.IconIronSword, Color.White),
                2 => (_uiSkin.IconDiamondSword, Color.White),
                3 => (_uiSkin.IconIronArmor, Color.White),
                4 => (_uiSkin.IconDiamondArmor, Color.White),
                5 => (_uiSkin.IconGoldenApple, Color.White),
                6 => (_uiSkin.IconSpeedPotion, Color.White),
                7 => (_uiSkin.IconScissors, Color.White),
                _ => (null, Color.White)
            },
            _ => index switch
            {
                0 => (_uiSkin.IconBow, Color.White),
                1 => (_uiSkin.IconArrows, Color.White),
                2 => (_uiSkin.IconTnt, Color.White),
                3 => (_uiSkin.IconFireball, Color.White),
                _ => (null, Color.White)
            }
        };
    }

    private void DrawShop()
    {
        Rectangle basePanel = new(320, 14, 640, 692);
        Rectangle panel = UiAnimator.ScaleRectCentered(basePanel, _uiAnim.ModalScale);
        float modalAlpha = Math.Clamp(_uiAnim.ModalProgress, 0.25f, 1f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f * modalAlpha);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 18, panel.Y + 6, Math.Max(1, panel.Width - 36), 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.8f * modalAlpha));
        int page = _world.ShopPage;
        string category = page switch
        {
            0 => "基础物资",
            1 => "装备消耗",
            _ => "战斗道具"
        };
        string title = "基地商店 - " + category + "  (页 " + (page + 1) + "/3)";
        _font.DrawFitted(_spriteBatch, title, new Vector2(panel.Center.X, panel.Y + 34), panel.Width - 48, 1.4f, UiTheme.WithAlpha(UiTheme.TarnishedGold, modalAlpha), true, true);

        (string Name, string Cost)[] lines = page switch
        {
            0 => new[]
            {
                ("[1] 方块 +32", "6 铁"),
                ("[2] 信标工具包 +1", "6 铁"),
                ("[3] 间谍识破器 +3", "8 金"),
                ("[4] 蓝队伪装", "10 金"),
                ("[5] 绿队伪装", "10 金"),
                ("[6] 黄队伪装", "10 金"),
                ("[7] 生命上限 +20 (最多3次)", "6 钻")
            },
            1 => new[]
            {
                ("[1] 石剑 Lv1", "10 铁"),
                ("[2] 铁剑 Lv2", "15 金"),
                ("[3] 钻石剑 Lv3", "10 钻"),
                ("[4] 铁护甲 Lv1", "20 金"),
                ("[5] 钻石护甲 Lv2", "20 钻"),
                ("[6] 金苹果 +1", "5 金"),
                ("[7] 速度药水 10秒", "10 金"),
                ("[8] 剪刀", "10 铁")
            },
            _ => new[]
            {
                ("[1] 弓", "15 铁"),
                ("[2] 箭矢 +16", "8 铁"),
                ("[3] TNT +1", "10 金"),
                ("[4] 烈焰弹 +2", "8 金")
            }
        };

        MouseState mouse = Mouse.GetState();
        Point mousePosition = new(mouse.X, mouse.Y);
        int itemCount = GetShopItemCount(page);
        for (int i = 0; i < itemCount; i++)
        {
            Rectangle itemBounds = GetShopItemBounds(i);
            bool hovered = itemBounds.Contains(mousePosition);
            int rejectOffsetX = _uiAnim.GetRejectShakeOffsetX(itemBounds);
            float rejectFlash = _uiAnim.GetRejectFlashAlpha(itemBounds);
            Rectangle drawBounds = new(
                itemBounds.X + rejectOffsetX,
                itemBounds.Y,
                itemBounds.Width,
                itemBounds.Height);
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, drawBounds, hovered, 0.96f * modalAlpha);

            if (rejectFlash > 0.01f)
            {
                _spriteBatch.Draw(
                    _pixel,
                    drawBounds,
                    UiTheme.WithAlpha(UiTheme.CrimsonBlood, rejectFlash * 0.42f));
                Color rejectBorder = UiTheme.WithAlpha(UiTheme.CrimsonBlood, rejectFlash * 0.9f);
                _spriteBatch.Draw(_pixel, new Rectangle(drawBounds.X, drawBounds.Y, drawBounds.Width, 2), rejectBorder);
                _spriteBatch.Draw(_pixel, new Rectangle(drawBounds.X, drawBounds.Bottom - 2, drawBounds.Width, 2), rejectBorder);
                _spriteBatch.Draw(_pixel, new Rectangle(drawBounds.X, drawBounds.Y, 2, drawBounds.Height), rejectBorder);
                _spriteBatch.Draw(_pixel, new Rectangle(drawBounds.Right - 2, drawBounds.Y, 2, drawBounds.Height), rejectBorder);
            }

            (Texture2D? icon, Color iconTint) = GetShopEntryIcon(page, i);
            Rectangle iconBounds = new(drawBounds.X + 12, drawBounds.Y + 6, 28, 28);
            if (icon != null)
            {
                _uiSkin.DrawIconFit(
                    _spriteBatch,
                    icon,
                    iconBounds,
                    UiTheme.WithAlpha(hovered ? iconTint : UiTheme.WithAlpha(iconTint, 0.88f), modalAlpha));
            }

            Color lineColor = rejectFlash > 0.01f
                ? UiTheme.Mix(UiTheme.BoneWhite, UiTheme.CrimsonBlood, rejectFlash * 0.65f)
                : (hovered ? UiTheme.TarnishedGold : UiTheme.BoneWhite);
            _font.DrawInBox(
                _spriteBatch,
                lines[i].Name,
                new Rectangle(drawBounds.X + 48, drawBounds.Y, drawBounds.Width - 150, drawBounds.Height),
                1.12f,
                UiTheme.WithAlpha(lineColor, modalAlpha),
                TextAlign.Left,
                paddingX: 0f,
                shadow: true);
            _font.DrawInBox(
                _spriteBatch,
                lines[i].Cost,
                new Rectangle(drawBounds.Right - 96, drawBounds.Y, 82, drawBounds.Height),
                1.08f,
                UiTheme.WithAlpha(hovered ? UiTheme.TarnishedGold : UiTheme.SoulCyan, modalAlpha),
                TextAlign.Right,
                paddingX: 0f,
                shadow: true);
        }

        if (_uiAnim.ConfirmPulseAlpha > 0.01f)
        {
            Rectangle pulseBounds = _uiAnim.ConfirmPulseBounds;
            if (pulseBounds.Width > 0 && pulseBounds.Height > 0)
            {
                Color goldPulse = UiTheme.WithAlpha(UiTheme.TarnishedGold, _uiAnim.ConfirmPulseAlpha * 0.35f);
                _spriteBatch.Draw(_pixel, pulseBounds, goldPulse);
            }
        }

        Rectangle previousButton = GetShopPreviousButtonBounds();
        Rectangle nextButton = GetShopNextButtonBounds();
        bool canGoPrevious = page > 0;
        bool canGoNext = page < 2;
        bool prevHovered = canGoPrevious && previousButton.Contains(mousePosition);
        bool nextHovered = canGoNext && nextButton.Contains(mousePosition);
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, previousButton, prevHovered, canGoPrevious ? 0.96f : 0.45f);
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, nextButton, nextHovered, canGoNext ? 0.96f : 0.45f);
        _font.DrawInBox(_spriteBatch, "Q / ← 上一页", previousButton, 0.92f, canGoPrevious ? (prevHovered ? UiTheme.TarnishedGold : UiTheme.BoneWhite) : UiTheme.TextMuted * 0.55f, TextAlign.Center, paddingX: 10f, shadow: true);
        _font.DrawInBox(_spriteBatch, "E / → 下一页", nextButton, 0.92f, canGoNext ? (nextHovered ? UiTheme.TarnishedGold : UiTheme.BoneWhite) : UiTheme.TextMuted * 0.55f, TextAlign.Center, paddingX: 10f, shadow: true);
        _font.DrawFitted(_spriteBatch, "鼠标悬停后点击商品购买   ESC 关闭", new Vector2(panel.Center.X, panel.Bottom - 22), panel.Width - 40, 0.88f, UiTheme.TextMuted, true, true);
    }

    private void DrawBeaconUi()
    {
        Beacon? beacon = _world.ActiveBeacon;
        if (beacon == null)
        {
            return;
        }

        Rectangle basePanel = new(340, 120, 600, 440);
        Rectangle panel = UiAnimator.ScaleRectCentered(basePanel, _uiAnim.ModalScale);
        float modalAlpha = Math.Clamp(_uiAnim.ModalProgress, 0.25f, 1f);
        Color teamColor = TeamPalette.Color(beacon.Team);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f * modalAlpha);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 18, panel.Y + 6, Math.Max(1, panel.Width - 36), 2),
            UiTheme.WithAlpha(teamColor, 0.85f * modalAlpha));
        _uiSkin.DrawIconFit(
            _spriteBatch,
            _uiSkin.IconBeacon,
            new Rectangle(panel.Center.X - 138, panel.Y + 22, 30, 30),
            UiTheme.Mix(Color.White, teamColor, 0.35f));
        _font.Draw(_spriteBatch, "信标 · " + TeamPalette.Name(beacon.Team), new Vector2(panel.Center.X + 12, panel.Y + 38), 2f, teamColor, true, true);

        List<string> lines = new();
        if (beacon.Team != _world.Controlled.Team)
        {
            lines.Add("[1] 抢走信标");
            lines.Add("[2] 干扰信标");
            lines.Add("  需要信标工具包");
        }
        else if (!beacon.Active)
        {
            lines.Add("[1] 激活信标");
            lines.Add("[2] 拾取信标（返还工具包）");
        }
        else
        {
            lines.Add("[1] 设置重生点");
            lines.Add("[2] 回城");
            lines.Add("[3] 舍弃信标（转为未激活）");
        }

        int optionCount = GetBeaconOptionCount();
        MouseState mouse = Mouse.GetState();
        Point mousePosition = new(mouse.X, mouse.Y);
        for (int i = 0; i < lines.Count; i++)
        {
            bool clickable = i < optionCount;
            bool hovered = clickable && GetBeaconOptionBounds(i).Contains(mousePosition);
            if (clickable)
            {
                Rectangle bounds = GetBeaconOptionBounds(i);
                _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, hovered, 0.96f, hovered ? (Color?)UiTheme.Mix(Color.White, teamColor, 0.25f) : null);
            }
            Color lineColor = clickable
                ? (hovered ? UiTheme.TarnishedGold : UiTheme.BoneWhite)
                : UiTheme.TextMuted;
            if (clickable)
            {
                _font.DrawInBox(_spriteBatch, lines[i], GetBeaconOptionBounds(i), 1.25f, lineColor, TextAlign.Center, paddingX: 16f, shadow: true);
            }
            else
            {
                _font.DrawFitted(_spriteBatch, lines[i], new Vector2(panel.Center.X, panel.Y + 110 + i * 48), panel.Width - 80, 1.15f, lineColor, true, true);
            }
        }

        Rectangle closeButton = GetBeaconCloseButtonBounds();
        bool closeHovered = closeButton.Contains(mousePosition);
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, closeButton, closeHovered, 0.96f);
        _font.DrawInBox(_spriteBatch, "关闭 / ESC", closeButton, 1.0f, closeHovered ? UiTheme.TarnishedGold : UiTheme.TextMuted, TextAlign.Center, paddingX: 12f, shadow: true);
    }

    private void DrawTeleportUi()
    {
        Rectangle basePanel = new(220, 50, 840, 620);
        Rectangle panel = UiAnimator.ScaleRectCentered(basePanel, _uiAnim.ModalScale);
        float modalAlpha = Math.Clamp(_uiAnim.ModalProgress, 0.25f, 1f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f * modalAlpha);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 18, panel.Y + 6, Math.Max(1, panel.Width - 36), 2),
            UiTheme.WithAlpha(UiTheme.SoulCyan, 0.8f * modalAlpha));
        _font.Draw(_spriteBatch, "基地传送器", new Vector2(panel.Center.X, panel.Y + 40), 2f, UiTheme.SoulCyan, true, true);

        List<Beacon> beacons = _world.GetUsableTeleportBeacons(_world.Controlled);
        MouseState mouse = Mouse.GetState();
        Point mousePosition = new(mouse.X, mouse.Y);
        int hoveredIndex = GetTeleportHoveredIndex(mousePosition, beacons);
        _font.Draw(
            _spriteBatch,
            "选择信标进行传送",
            new Vector2(panel.X + 40, panel.Y + 92),
            1.15f,
            UiTheme.TextMuted,
            false,
            true);

        Rectangle mapBounds = GetTeleportMapBounds();
        DrawTeleportMiniMap(mapBounds, beacons, hoveredIndex);
        DrawTeleportSelectionInfo(hoveredIndex, beacons);

        if (beacons.Count == 0)
        {
            _font.Draw(
                _spriteBatch,
                "没有可用信标",
                new Vector2(panel.X + 255, panel.Y + 250),
                1.45f,
                UiTheme.BoneWhite,
                true,
                true);
        }
        else
        {
            for (int i = 0; i < beacons.Count && i < 9; i++)
            {
                Beacon beacon = beacons[i];
                Rectangle itemBounds = GetTeleportItemBounds(i);
                bool hovered = i == hoveredIndex;
                Color teamColor = TeamPalette.Color(beacon.Team);
                _uiSkin.DrawMenuItem(_spriteBatch, _pixel, itemBounds, hovered, 0.95f, hovered ? (Color?)UiTheme.Mix(Color.White, teamColor, 0.25f) : null);
                _uiSkin.DrawIconFit(
                    _spriteBatch,
                    _uiSkin.IconBeacon,
                    new Rectangle(itemBounds.X + 8, itemBounds.Y + 6, 22, 22),
                    UiTheme.Mix(Color.White, teamColor, 0.35f));
                string owner = beacon.Team == _world.Controlled.Team ? "己方" : "突袭";
                int distance = (int)Vector2.Distance(_world.Controlled.Position, beacon.Position);
                string line = "[" + (i + 1) + "] " + TeamPalette.Name(beacon.Team) + "  " + owner + "  " + distance;
                _font.DrawInBox(_spriteBatch, line, new Rectangle(itemBounds.X + 36, itemBounds.Y, itemBounds.Width - 46, itemBounds.Height), 1.05f, hovered ? UiTheme.TarnishedGold : teamColor, TextAlign.Left, paddingX: 0f, shadow: true);
            }
        }

        _font.Draw(
            _spriteBatch,
            "白点=你  信标点=可传送",
            new Vector2(panel.X + 40, panel.Y + 526),
            0.95f,
            UiTheme.SoulCyan,
            false,
            true);
        Rectangle closeButton = GetTeleportCloseButtonBounds();
        bool closeHovered = closeButton.Contains(mousePosition);
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, closeButton, closeHovered, 0.96f);
        _font.DrawInBox(_spriteBatch, "关闭 / ESC", closeButton, 1.0f, closeHovered ? UiTheme.TarnishedGold : UiTheme.TextMuted, TextAlign.Center, paddingX: 12f, shadow: true);
    }

    private void DrawTeleportMiniMap(
        Rectangle bounds,
        IReadOnlyList<Beacon> usableBeacons,
        int hoveredIndex)
    {
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, bounds, 0.96f, borderPixels: 14);
        Rectangle content = new(bounds.X + 10, bounds.Y + 10, bounds.Width - 20, bounds.Height - 20);
        _spriteBatch.Draw(_pixel, content, MapTheme.Sky(_world.SelectedMapStyle));

        foreach (TeamColor team in TeamPalette.All)
        {
            Vector2 basePosition = _world.BaseSpawns[team];
            Rectangle baseBounds = WorldToTeleportMap(
                new Rectangle((int)basePosition.X - 70, (int)basePosition.Y - 48, 140, 96),
                content);
            _spriteBatch.Draw(
                _pixel,
                baseBounds,
                TeamPalette.Color(team) * 0.38f);
        }

        Rectangle middle = WorldToTeleportMap(new Rectangle(1080, 720, 240, 160), content);
        _spriteBatch.Draw(_pixel, middle, MapTheme.MidAccent(_world.SelectedMapStyle) * 0.65f);

        Vector2 playerPoint = WorldToTeleportMap(_world.Controlled.Position, content);
        for (int i = 0; i < _world.Beacons.Count; i++)
        {
            Beacon beacon = _world.Beacons[i];
            int usableIndex = -1;
            for (int usable = 0; usable < usableBeacons.Count; usable++)
            {
                if (usableBeacons[usable] == beacon)
                {
                    usableIndex = usable;
                    break;
                }
            }

            bool ownBeacon = beacon.Team == _world.Controlled.Team;
            if (!ownBeacon && usableIndex < 0)
            {
                continue;
            }

            Vector2 point = WorldToTeleportMap(beacon.Position, content);
            float alpha = beacon.Active ? (beacon.Disrupted ? 0.65f : 0.9f) : 0.28f;
            Color color = TeamPalette.Color(beacon.Team) * alpha;
            _spriteBatch.Draw(_glow, point, null, color * 0.5f, 0f, new Vector2(64f), 0.17f, SpriteEffects.None, 0f);
            _spriteBatch.Draw(_pixel, new Rectangle((int)point.X - 4, (int)point.Y - 4, 8, 8), color);

            if (beacon.Disrupted)
            {
                _spriteBatch.Draw(_pixel, new Rectangle((int)point.X - 6, (int)point.Y - 1, 13, 2), UiTheme.CrimsonBlood);
                _spriteBatch.Draw(_pixel, new Rectangle((int)point.X - 1, (int)point.Y - 6, 2, 13), UiTheme.CrimsonBlood);
            }

            if (usableIndex >= 0)
            {
                Color ring = usableIndex == hoveredIndex ? UiTheme.BoneWhite : color;
                int ringSize = usableIndex == hoveredIndex ? 18 : 12;
                DrawMapRing(point, ringSize, ring);
            }
        }

        _spriteBatch.Draw(_pixel, new Rectangle((int)playerPoint.X - 3, (int)playerPoint.Y - 3, 6, 6), UiTheme.BoneWhite);
    }

    private void DrawTeleportSelectionInfo(int hoveredIndex, IReadOnlyList<Beacon> beacons)
    {
        Rectangle bounds = GetTeleportInfoBounds();
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, bounds, 0.96f, borderPixels: 14);

        if (hoveredIndex < 0 || hoveredIndex >= beacons.Count)
        {
            _font.Draw(_spriteBatch, "未选择信标", bounds.Center.ToVector2(), 1.1f, UiTheme.TextMuted, true, true);
            return;
        }

        Beacon beacon = beacons[hoveredIndex];
        string owner = beacon.Team == _world.Controlled.Team ? "己方信标" : "敌方突袭信标";
        int distance = (int)Vector2.Distance(_world.Controlled.Position, beacon.Position);
        Color color = TeamPalette.Color(beacon.Team);
        _font.Draw(_spriteBatch, TeamPalette.Name(beacon.Team) + " · " + owner, new Vector2(bounds.X + 16, bounds.Y + 18), 1.05f, color, false, true);
        _font.Draw(_spriteBatch, "距离 " + distance, new Vector2(bounds.X + 16, bounds.Y + 54), 1.0f, UiTheme.BoneWhite, false, true);
    }

    private void DrawMapRing(Vector2 center, int size, Color color)
    {
        int half = size / 2;
        int thickness = 2;
        _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - half, (int)center.Y - half, size, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - half, (int)center.Y + half - thickness, size, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle((int)center.X - half, (int)center.Y - half, thickness, size), color);
        _spriteBatch.Draw(_pixel, new Rectangle((int)center.X + half - thickness, (int)center.Y - half, thickness, size), color);
    }

    private static Vector2 WorldToTeleportMap(Vector2 position, Rectangle bounds)
    {
        return new Vector2(
            bounds.X + MathHelper.Clamp(position.X / GameWorld.WorldWidth, 0f, 1f) * bounds.Width,
            bounds.Y + MathHelper.Clamp(position.Y / GameWorld.WorldHeight, 0f, 1f) * bounds.Height);
    }

    private static Rectangle WorldToTeleportMap(Rectangle source, Rectangle bounds)
    {
        int x = bounds.X + (int)(source.X / (float)GameWorld.WorldWidth * bounds.Width);
        int y = bounds.Y + (int)(source.Y / (float)GameWorld.WorldHeight * bounds.Height);
        int width = Math.Max(2, (int)(source.Width / (float)GameWorld.WorldWidth * bounds.Width));
        int height = Math.Max(2, (int)(source.Height / (float)GameWorld.WorldHeight * bounds.Height));
        return new Rectangle(x, y, width, height);
    }

    private int GetTeleportHoveredIndex(Point mousePosition, IReadOnlyList<Beacon> beacons)
    {
        for (int i = 0; i < beacons.Count && i < 9; i++)
        {
            if (GetTeleportItemBounds(i).Contains(mousePosition))
            {
                return i;
            }
        }

        return FindTeleportBeaconAt(mousePosition, beacons);
    }

    private int FindTeleportBeaconAt(Point mousePosition, IReadOnlyList<Beacon> beacons)
    {
        Rectangle map = GetTeleportMapBounds();
        if (!map.Contains(mousePosition))
        {
            return -1;
        }

        Rectangle content = new(map.X + 10, map.Y + 10, map.Width - 20, map.Height - 20);
        int result = -1;
        float bestDistance = 12f * 12f;
        for (int i = 0; i < beacons.Count; i++)
        {
            Vector2 point = WorldToTeleportMap(beacons[i].Position, content);
            float distance = Vector2.DistanceSquared(point, mousePosition.ToVector2());
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                result = i;
            }
        }

        return result;
    }

    private void DrawWarehouseUi()
    {
        Player player = _world.Controlled;
        Rectangle basePanel = new(360, 110, 560, 420);
        Rectangle panel = UiAnimator.ScaleRectCentered(basePanel, _uiAnim.ModalScale);
        float modalAlpha = Math.Clamp(_uiAnim.ModalProgress, 0.25f, 1f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f * modalAlpha);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 18, panel.Y + 6, Math.Max(1, panel.Width - 36), 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.85f * modalAlpha));
        _font.Draw(_spriteBatch, "队伍仓库", new Vector2(panel.Center.X, panel.Y + 40), 2.2f, UiTheme.TarnishedGold, true, true);

        int stockY = panel.Y + 108;
        _uiSkin.DrawIconFit(_spriteBatch, _uiSkin.GetResourceIcon(ResourceKind.Iron), new Rectangle(panel.X + 108, stockY, 22, 22), Color.White);
        _font.Draw(_spriteBatch, "铁 " + _world.TeamIronStorage[player.Team], new Vector2(panel.X + 136, stockY + 2), 1.25f, UiTheme.BoneWhite, false, true);

        _uiSkin.DrawIconFit(_spriteBatch, _uiSkin.GetResourceIcon(ResourceKind.Gold), new Rectangle(panel.X + 244, stockY, 22, 22), Color.White);
        _font.Draw(_spriteBatch, "金 " + _world.TeamGoldStorage[player.Team], new Vector2(panel.X + 272, stockY + 2), 1.25f, UiTheme.TarnishedGold, false, true);

        _uiSkin.DrawIconFit(_spriteBatch, _uiSkin.GetResourceIcon(ResourceKind.Diamond), new Rectangle(panel.X + 380, stockY, 22, 22), Color.White);
        _font.Draw(_spriteBatch, "钻 " + _world.TeamDiamondStorage[player.Team], new Vector2(panel.X + 408, stockY + 2), 1.25f, UiTheme.SoulCyan, false, true);

        MouseState mouse = Mouse.GetState();
        Point mousePosition = new(mouse.X, mouse.Y);
        bool option0Hovered = GetWarehouseOptionBounds(0).Contains(mousePosition);
        bool option1Hovered = GetWarehouseOptionBounds(1).Contains(mousePosition);
        for (int i = 0; i < 2; i++)
        {
            Rectangle bounds = GetWarehouseOptionBounds(i);
            bool hovered = i == 0 ? option0Hovered : option1Hovered;
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, hovered, 0.96f);
        }

        Rectangle opt0 = GetWarehouseOptionBounds(0);
        Rectangle opt1 = GetWarehouseOptionBounds(1);
        _font.DrawInBox(_spriteBatch, "[1] 存入多余资源", opt0, 1.35f, option0Hovered ? UiTheme.TarnishedGold : UiTheme.BoneWhite, TextAlign.Center, paddingX: 16f, shadow: true);
        _font.DrawFitted(_spriteBatch, "将身上所有铁 / 金 / 钻存入队伍仓库", new Vector2(panel.Center.X, opt0.Bottom + 16), panel.Width - 48, 0.98f, UiTheme.TextMuted, true, true);
        _font.DrawInBox(_spriteBatch, "[2] 取出资源", opt1, 1.35f, option1Hovered ? UiTheme.TarnishedGold : UiTheme.BoneWhite, TextAlign.Center, paddingX: 16f, shadow: true);
        _font.DrawFitted(_spriteBatch, "每次最多取出 16 铁 / 8 金 / 2 钻", new Vector2(panel.Center.X, opt1.Bottom + 16), panel.Width - 48, 0.98f, UiTheme.TextMuted, true, true);
        Rectangle closeButton = GetWarehouseCloseButtonBounds();
        bool closeHovered = closeButton.Contains(mousePosition);
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, closeButton, closeHovered, 0.96f);
        _font.DrawInBox(_spriteBatch, "关闭 / ESC", closeButton, 1.0f, closeHovered ? UiTheme.TarnishedGold : UiTheme.TextMuted, TextAlign.Center, paddingX: 12f, shadow: true);
    }

    private static Rectangle GetShopItemBounds(int index)
    {
        return new Rectangle(348, 82 + index * 46, 584, 40);
    }

    private static Rectangle GetShopPreviousButtonBounds()
    {
        return new Rectangle(350, 642, 166, 38);
    }

    private static Rectangle GetShopNextButtonBounds()
    {
        return new Rectangle(764, 642, 166, 38);
    }

    private static Rectangle GetBeaconOptionBounds(int index)
    {
        return new Rectangle(380, 210 + index * 48, 520, 40);
    }

    private static Rectangle GetBeaconCloseButtonBounds()
    {
        return new Rectangle(510, 492, 260, 40);
    }

    private static Rectangle GetTeleportItemBounds(int index)
    {
        return new Rectangle(260, 170 + index * 40, 430, 34);
    }

    private static Rectangle GetTeleportCloseButtonBounds()
    {
        return new Rectangle(500, 610, 280, 36);
    }

    private static Rectangle GetTeleportMapBounds()
    {
        return new Rectangle(714, 170, 314, 210);
    }

    private static Rectangle GetTeleportInfoBounds()
    {
        return new Rectangle(714, 402, 314, 108);
    }

    private static Rectangle GetWarehouseOptionBounds(int index)
    {
        return new Rectangle(400, 286 + index * 90, 480, 52);
    }

    private static Rectangle GetWarehouseCloseButtonBounds()
    {
        return new Rectangle(500, 472, 280, 36);
    }

    private void DrawSpectatorOverlay()
    {
        if (_spectatorPromptHidden)
        {
            string text = _lanClient
                ? "观战模式 - 回车返回主菜单   V 自由视角"
                : "观战模式 - 回车重开   V 自由视角";
            Rectangle banner = new(ScreenWidth / 2 - 260, 10, 520, 38);
            _uiSkin.DrawEventBanner(_spriteBatch, _pixel, banner, _hudOpacity * 0.92f);
            _font.DrawInBox(_spriteBatch, text, banner, 1.08f, UiTheme.WithAlpha(UiTheme.BoneWhite, _hudOpacity), TextAlign.Center, paddingX: 16f, shadow: true);
            return;
        }

        Rectangle panel = new(300, 140, 680, 360);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.96f, UiTheme.Mix(Color.White, UiTheme.CrimsonBlood, 0.14f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 18, panel.Y + 6, panel.Width - 36, 2),
            UiTheme.WithAlpha(UiTheme.CrimsonBlood, 0.85f));
        _font.DrawFitted(_spriteBatch, "你的队伍已被淘汰", new Vector2(ScreenWidth / 2f, 210f), panel.Width - 48, 2.35f, UiTheme.CrimsonBlood, true, true);
        _font.DrawFitted(_spriteBatch, _world.ResultMessage, new Vector2(ScreenWidth / 2f, 280f), panel.Width - 48, 1.15f, UiTheme.SoulCyan, true, true);
        _font.DrawFitted(
            _spriteBatch,
            _lanClient ? "按回车 返回主菜单" : "按回车 重开游戏",
            new Vector2(ScreenWidth / 2f, 356f),
            panel.Width - 48,
            1.45f,
            UiTheme.TarnishedGold,
            true,
            true);
        _font.DrawFitted(_spriteBatch, "按 S 隐藏提示   按 V 切换自由视角", new Vector2(ScreenWidth / 2f, 416f), panel.Width - 48, 1.25f, UiTheme.TextMuted, true, true);
        _font.DrawFitted(_spriteBatch, "按 ESC 返回主菜单", new Vector2(ScreenWidth / 2f, 464f), panel.Width - 48, 1.1f, UiTheme.TextMuted, true, true);
    }

    private void DrawAnnouncement()
    {
        if (_world.AnnouncementTimer <= 0f)
        {
            return;
        }

        float alpha = MathHelper.Clamp(_world.AnnouncementTimer / 1f, 0f, 1f) * _hudOpacity;
        float unfurl = UiAnimator.EaseOutCubic(_announcementBannerUnfurl);
        float textAlpha = Math.Clamp((unfurl - 0.25f) / 0.75f, 0f, 1f) * alpha;
        Rectangle banner = new(416, 58, 448, 46);
        _uiSkin.DrawEventBannerUnfurl(_spriteBatch, _pixel, banner, unfurl, alpha);
        if (textAlpha > 0.01f)
        {
            _font.DrawInBox(
                _spriteBatch,
                _world.Announcement,
                banner,
                1.08f,
                UiTheme.WithAlpha(UiTheme.BoneWhite, textAlpha),
                TextAlign.Center,
                paddingX: 20f,
                shadow: true);
        }
    }

    private void DrawScoreboard()
    {
        if (!_scoreboardVisible)
        {
            return;
        }

        float modalAlpha = Math.Clamp(_uiAnim.ModalProgress, 0.25f, 1f);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), UiTheme.WithAlpha(UiTheme.VoidBlack, 0.78f * modalAlpha));
        Rectangle basePanel = new(140, 42, 1000, 626);
        Rectangle panel = UiAnimator.ScaleRectCentered(basePanel, _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f * modalAlpha);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 18, panel.Y + 6, Math.Max(1, panel.Width - 36), 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.85f * modalAlpha));
        _font.Draw(_spriteBatch, "记分板", new Vector2(panel.Center.X, panel.Y + 34), 2.2f, UiTheme.TarnishedGold, true, true);
        DrawTextRightAligned(
            "按住 TAB 查看  松开关闭",
            panel.Right - 26,
            panel.Y + 30,
            0.9f,
            UiTheme.TextMuted,
            true);

        int[] columnX = { 170, 645 };
        int[] rowY = { 138, 358 };
        for (int teamIndex = 0; teamIndex < TeamPalette.All.Length; teamIndex++)
        {
            TeamColor team = TeamPalette.All[teamIndex];
            int column = teamIndex % 2;
            int row = teamIndex / 2;
            Rectangle teamPanel = new(columnX[column], rowY[row], 455, 196);
            Color teamColor = TeamPalette.Color(team);
            bool eliminated = _world.IsTeamEliminated(team);
            _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, teamPanel, eliminated ? 0.74f : 0.94f, borderPixels: 14);
            _spriteBatch.Draw(_pixel, new Rectangle(teamPanel.X + 8, teamPanel.Y + 4, teamPanel.Width - 16, 3), eliminated ? UiTheme.TextMuted * 0.5f : teamColor);

            int aliveCount = _world.Players.Count(p => p.Team == team && p.Alive);
            float bedHealth = _world.BedHealth.TryGetValue(team, out float hp) ? hp : 0f;
            bool bedAlive = _world.IsBedAlive(team);
            string bedText = bedAlive ? "床 " + (int)Math.Ceiling(bedHealth) : "床 已毁";
            _uiSkin.DrawIconFit(
                _spriteBatch,
                _uiSkin.IconBedCrest,
                new Rectangle(teamPanel.X + 16, teamPanel.Y + 14, 18, 18),
                bedAlive ? UiTheme.Mix(teamColor, UiTheme.BoneWhite, 0.25f) : UiTheme.CrimsonBlood * 0.45f);
            _font.Draw(_spriteBatch, TeamPalette.Name(team), new Vector2(teamPanel.X + 40, teamPanel.Y + 14), 1.35f, eliminated ? UiTheme.TextMuted : teamColor, false, true);
            DrawTextRightAligned(
                aliveCount + "/4  " + bedText,
                teamPanel.Right - 16,
                teamPanel.Y + 14,
                1.0f,
                eliminated ? UiTheme.TextMuted : (bedAlive ? UiTheme.BoneWhite : UiTheme.CrimsonBlood),
                true);
            _font.Draw(_spriteBatch, "玩家", new Vector2(teamPanel.X + 16, teamPanel.Y + 42), 0.85f, UiTheme.TextMuted, false, false);
            _font.Draw(_spriteBatch, "状态", new Vector2(teamPanel.X + 150, teamPanel.Y + 42), 0.85f, UiTheme.TextMuted, false, false);
            _font.Draw(_spriteBatch, "生命", new Vector2(teamPanel.X + 246, teamPanel.Y + 42), 0.85f, UiTheme.TextMuted, false, false);
            _font.Draw(_spriteBatch, "击杀", new Vector2(teamPanel.X + 312, teamPanel.Y + 42), 0.85f, UiTheme.TextMuted, false, false);
            _font.Draw(_spriteBatch, "死亡", new Vector2(teamPanel.X + 372, teamPanel.Y + 42), 0.85f, UiTheme.TextMuted, false, false);

            List<Player> teamPlayers = _world.Players
                .Where(p => p.Team == team)
                .OrderBy(p => p.IsControlled ? 0 : 1)
                .ThenBy(p => p.Name)
                .ToList();

            for (int i = 0; i < teamPlayers.Count && i < 4; i++)
            {
                Player member = teamPlayers[i];
                int y = teamPanel.Y + 66 + i * 27;
                if (member.IsControlled)
                {
                    _spriteBatch.Draw(_pixel, new Rectangle(teamPanel.X + 8, y - 4, teamPanel.Width - 16, 25), UiTheme.WithAlpha(UiTheme.Mix(teamColor, UiTheme.TarnishedGold, 0.3f), 0.22f));
                }

                string status;
                if (eliminated)
                {
                    status = "已淘汰";
                }
                else if (member.Alive)
                {
                    status = "存活";
                }
                else if (bedAlive)
                {
                    status = "重生 " + Math.Max(0f, member.RespawnTimer).ToString("0.0");
                }
                else
                {
                    status = "无法重生";
                }

                Color nameColor = eliminated ? UiTheme.TextMuted : member.DisplayColor;
                _font.DrawFitted(_spriteBatch, member.Name, new Vector2(teamPanel.X + 16, y), 126f, 0.9f, nameColor, false, false);
                _font.DrawFitted(_spriteBatch, status, new Vector2(teamPanel.X + 150, y), 90f, 0.88f, member.Alive ? UiTheme.Green : UiTheme.TextMuted, false, false);
                _font.Draw(_spriteBatch, ((int)Math.Max(0f, member.Health)).ToString(), new Vector2(teamPanel.X + 252, y), 0.9f, UiTheme.BoneWhite, false, false);
                _font.Draw(_spriteBatch, member.KillCount.ToString(), new Vector2(teamPanel.X + 322, y), 0.9f, UiTheme.TarnishedGold, false, false);
                _font.Draw(_spriteBatch, member.DeathCount.ToString(), new Vector2(teamPanel.X + 382, y), 0.9f, UiTheme.TextMuted, false, false);
            }
        }
    }

    private void DrawKillFeed()
    {
        if (_world.KillFeed.Count == 0)
        {
            return;
        }

        int height = _world.KillFeed.Count * 26 + 12;
        bool hasMapEvent = _world.ActiveMapEvent != MapEventKind.None &&
                           _world.MapEventPhase != MapEventPhase.None;
        bool eventBannerVisible = (hasMapEvent || TryGetIncomingMeteorFuse(out _)) &&
                                  _world.Controlled.Alive &&
                                  !_world.Controlled.IsFalling;
        int panelY = eventBannerVisible ? 224 : 164;
        Rectangle panel = new(14, panelY, 460, height);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, _hudOpacity * 0.9f, borderPixels: 14);
        int y = panelY + 9;
        foreach (KillFeedEntry entry in _world.KillFeed)
        {
            float enterT = Math.Clamp(entry.Age / 0.26f, 0f, 1f);
            float remaining = Math.Max(0f, entry.Duration - entry.Age);
            float exitT = remaining < 0.5f ? (1f - Math.Clamp(remaining / 0.5f, 0f, 1f)) : 0f;
            float enterOffset = (1f - UiAnimator.EaseOutCubic(enterT)) * 92f - MathF.Sin(enterT * MathF.PI) * 7f * (1f - enterT);
            float exitOffset = exitT * exitT * 64f;
            float slideOffsetX = enterOffset + exitOffset;

            float enterAlpha = Math.Clamp(enterT * 1.6f, 0f, 1f);
            float exitAlpha = 1f - exitT;
            float alpha = enterAlpha * exitAlpha * _hudOpacity;
            float x = 24f + slideOffsetX;
            const float feedScale = 0.9f;
            float maxRowWidth = MathF.Max(120f, panel.Right - 14f - x);
            float verbWidth = _font.Measure(" 击杀 ", feedScale).X;
            float maxNameWidth = MathF.Max(48f, (maxRowWidth - verbWidth) * 0.5f);
            (string killerText, float killerScale) = _font.FitTextToWidth(entry.KillerName, maxNameWidth, feedScale, minScale: 0.65f);
            _font.Draw(_spriteBatch, killerText, new Vector2(x, y), killerScale, entry.KillerColor * alpha, false, true);
            x += _font.Measure(killerText, killerScale).X;
            _font.Draw(_spriteBatch, " 击杀 ", new Vector2(x, y), feedScale, UiTheme.WithAlpha(UiTheme.TextMuted, alpha), false, true);
            x += verbWidth;
            float remainingWidth = MathF.Max(40f, panel.Right - 14f - x);
            _font.DrawFitted(_spriteBatch, entry.TargetName, new Vector2(x, y), remainingWidth, feedScale, entry.TargetColor * alpha, false, true, minScale: 0.65f);
            y += 26;
        }
    }

    private void DrawGameOver()
    {
        Rectangle panel = new(250, 150, 780, 420);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 20, panel.Y + 6, panel.Width - 40, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.85f));
        _font.DrawFitted(_spriteBatch, "游戏结束", new Vector2(ScreenWidth / 2f, 220f), panel.Width - 60, 3.0f, UiTheme.TarnishedGold, true, true);
        _font.DrawFitted(_spriteBatch, _world.ResultMessage, new Vector2(ScreenWidth / 2f, 330f), panel.Width - 60, 1.4f, UiTheme.SoulCyan, true, true);
        _font.DrawFitted(_spriteBatch, "按回车重新开始", new Vector2(ScreenWidth / 2f, 436f), panel.Width - 60, 1.48f, UiTheme.BoneWhite, true, true);
        _font.DrawFitted(_spriteBatch, "按 ESC 返回主菜单", new Vector2(ScreenWidth / 2f, 496f), panel.Width - 60, 1.2f, UiTheme.TextMuted, true, true);
    }
}
