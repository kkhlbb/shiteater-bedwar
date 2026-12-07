using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;

namespace BedwarsGame;

public partial class Game1 : Game
{
    private const float IntroTotalDuration = 20.5f;
    private const float IntroSkipGuardSeconds = 0.45f;
    private const int IntroCinemaBarHeight = 54;

    private readonly struct IntroVoxelParticle
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Speed;
        public readonly float Size;
        public readonly float Phase;

        public IntroVoxelParticle(float x, float y, float speed, float size, float phase)
        {
            X = x;
            Y = y;
            Speed = speed;
            Size = size;
            Phase = phase;
        }
    }

    private static readonly Color IntroMcXpGreen = new(128, 224, 96);
    private static readonly Color IntroMcRedstone = new(224, 58, 52);
    private static readonly Color IntroMcStone = new(132, 138, 146);
    private static readonly Color IntroEmberOrange = new(255, 138, 56);

    private bool _introActive = true;
    private bool _introFinishing;
    private float _introTimer;
    private Texture2D? _introBridgeTexture;
    private Texture2D? _introBedRaidTexture;
    private IntroVoxelParticle[] _introParticles = Array.Empty<IntroVoxelParticle>();

    private void LoadIntroAssets()
    {
        _introBridgeTexture = TryLoadIntroTexture("intro/intro_bridge_beacon");
        _introBedRaidTexture = TryLoadIntroTexture("intro/intro_bed_raid");

        var rng = new Random(20261204);
        _introParticles = new IntroVoxelParticle[80];
        for (int i = 0; i < _introParticles.Length; i++)
        {
            _introParticles[i] = new IntroVoxelParticle(
                (float)rng.NextDouble() * ScreenWidth,
                (float)rng.NextDouble() * ScreenHeight,
                20f + (float)rng.NextDouble() * 52f,
                2.5f + (float)rng.NextDouble() * 3.0f,
                (float)rng.NextDouble() * MathHelper.TwoPi);
        }
    }

    private Texture2D? TryLoadIntroTexture(string assetName)
    {
        try
        {
            return Content.Load<Texture2D>(assetName);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Game1.Intro] Failed to load '{assetName}': {ex.Message}");
            return null;
        }
    }

    private void StartIntroSequence()
    {
        _introActive = true;
        _introFinishing = false;
        _introTimer = 0f;
        Song? introSong = _finalMusic ?? _menuMusic;
        if (introSong != null)
        {
            try
            {
                _currentMusicIndex = -4;
                MediaPlayer.IsRepeating = false;
                MediaPlayer.Volume = _musicVolume;
                MediaPlayer.Play(introSong);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Game1.Intro] Failed to play intro music: {ex.Message}");
            }
        }
    }

    private void FinishIntroSequence()
    {
        if (!_introActive || _introFinishing)
        {
            return;
        }

        _introFinishing = true;
        MenuAudio.PlayConfirm();
        _uiAnim.TriggerSceneTransition(() =>
        {
            _introActive = false;
            _introFinishing = false;
            _introTimer = 0f;
            _menuBackgroundFade = 0f;
            _uiAnim.TriggerPageTransition();
            _uiAnim.TriggerModalOpen();
            PlayMenuMusic();
        });
    }

    private void UpdateIntro(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
    {
        float dt = Math.Clamp((float)gameTime.ElapsedGameTime.TotalSeconds, 0f, 0.1f);
        _introTimer += dt;

        // Smooth fade out intro music during final 1.2s
        if (_introTimer > IntroTotalDuration - 1.2f)
        {
            float remain = Math.Clamp((IntroTotalDuration - _introTimer) / 1.2f, 0f, 1f);
            try
            {
                MediaPlayer.Volume = _musicVolume * remain;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Game1.Intro] Volume fade failed: {ex.Message}");
            }
        }

        if (_introTimer >= IntroTotalDuration)
        {
            FinishIntroSequence();
            return;
        }

        if (_introTimer >= IntroSkipGuardSeconds)
        {
            bool anyKeyJustPressed = false;
            Keys[] pressed = keyboard.GetPressedKeys();
            for (int i = 0; i < pressed.Length; i++)
            {
                if (!_previousKeyboard.IsKeyDown(pressed[i]))
                {
                    anyKeyJustPressed = true;
                    break;
                }
            }

            bool mouseClicked =
                (mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released) ||
                (mouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released);

            if (anyKeyJustPressed || mouseClicked)
            {
                FinishIntroSequence();
            }
        }
    }

    private void DrawIntro()
    {
        float t = _introTimer;
        Texture2D? bg1 = _menuBackgrounds.Count > 0 ? _menuBackgrounds[0] : _menuBackground;
        Texture2D? bg2 = _menuBackgrounds.Count > 1 ? _menuBackgrounds[1] : bg1;
        Texture2D? bridgeTex = _introBridgeTexture ?? bg1;
        Texture2D? bedRaidTex = _introBedRaidTexture ?? bg2;

        GraphicsDevice.Clear(UiTheme.VoidBlack);
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

        if (t < 4.5f)
        {
            // Act 1: Floating Voxel Sky Isles + Resource Forges (Iron / Gold / Diamond)
            float local = t / 4.5f;
            DrawIntroKenBurns(bg1, IntroEaseInOut(local), 1.02f, 1.15f, 0.50f, 0.52f, 0.48f, 0.42f, 0.75f);
            DrawIntroVoxelParticles(t, UiTheme.SoulCyan, UiTheme.TarnishedGold, IntroMcStone, -0.75f, 0.22f, 0.62f);

            float txtA = Math.Min(IntroEaseOutCubic((t - 0.55f) / 0.85f), IntroClamp01((4.3f - t) / 0.55f));
            DrawIntroFloatingIcon(_uiSkin.IconIronIngot, ScreenWidth / 2 - 104, 114, 58, t, 0f, txtA * 0.90f);
            DrawIntroFloatingIcon(_uiSkin.IconGoldIngot, ScreenWidth / 2, 114, 58, t, 1.4f, txtA * 0.90f);
            DrawIntroFloatingIcon(_uiSkin.IconDiamond, ScreenWidth / 2 + 104, 114, 58, t, 2.8f, txtA * 0.90f);

            DrawIntroVoxelRule(ScreenHeight - 188, (int)(240f * IntroEaseOutCubic((t - 0.5f) / 0.95f)), txtA * 0.90f, UiTheme.TarnishedGold);
            DrawIntroSubtitle(ScreenHeight - 166, "空岛拾矿，垒石越渊", "FORGE IRON, GOLD & DIAMOND  ·  BRIDGE THE VOID", UiTheme.TarnishedGold, txtA);
        }
        else if (t < 9.0f)
        {
            // Act 2: Minecraft Voxel Speed-Bridging & Beacon Pyramid
            float local = (t - 4.5f) / 4.5f;
            DrawIntroKenBurns(bridgeTex, IntroEaseInOut(local), 1.02f, 1.15f, 0.45f, 0.62f, 0.55f, 0.36f, 0.84f);
            DrawIntroVoxelParticles(t, UiTheme.SoulCyan, UiTheme.BoneWhite, IntroMcXpGreen, -1.8f, 0.10f, 0.76f);

            float txtA = Math.Min(IntroEaseOutCubic((t - 4.95f) / 0.75f), IntroClamp01((8.8f - t) / 0.50f));
            DrawIntroSpeedBridgeBlocks((t - 4.8f) / 2.6f, ScreenHeight - 222, txtA * 0.92f);
            DrawIntroVoxelRule(ScreenHeight - 186, (int)(250f * IntroEaseOutCubic((t - 4.9f) / 0.90f)), txtA * 0.88f, UiTheme.SoulCyan);
            DrawIntroSubtitle(ScreenHeight - 164, "搭桥跨海，点亮冲天信标", "SPEED-BRIDGE THE ABYSS  ·  IGNITE THE BEACON PYRAMID", UiTheme.SoulCyan, txtA);
        }
        else if (t < 13.5f)
        {
            // Act 3: Voxel Bed Fortress, TNT & Cloaked Spy
            float local = (t - 9.0f) / 4.5f;
            DrawIntroKenBurns(bedRaidTex, IntroEaseInOut(local), 1.03f, 1.16f, 0.38f, 0.52f, 0.62f, 0.48f, 0.80f);

            // Pixelated square radar scan pulse
            float ringP = (t * 0.78f) % 1.0f;
            int rr = (int)(36f + ringP * 290f);
            float ra = (1f - ringP) * 0.38f;
            DrawIntroRectOutline(new Rectangle(ScreenWidth / 2 - rr, ScreenHeight / 2 - rr, rr * 2, rr * 2), UiTheme.SoulCyan * ra, 2);

            DrawIntroVoxelParticles(t, IntroMcRedstone, UiTheme.CrimsonBlood, UiTheme.TarnishedGold, -0.60f, -0.35f, 0.68f);

            float txtA = Math.Min(IntroEaseOutCubic((t - 9.45f) / 0.75f), IntroClamp01((13.3f - t) / 0.50f));
            DrawIntroFloatingIcon(_uiSkin.IconTnt, ScreenWidth / 2 - 108, 118, 70, t, 0f, txtA * 0.92f);
            DrawIntroFloatingIcon(_uiSkin.IconSpyMask, ScreenWidth / 2, 116, 74, t, 1.2f, txtA * 0.94f);
            DrawIntroFloatingIcon(_uiSkin.IconBedCrest, ScreenWidth / 2 + 108, 118, 70, t, 2.4f, txtA * 0.92f);

            DrawIntroVoxelRule(ScreenHeight - 186, (int)(260f * IntroEaseOutCubic((t - 9.4f) / 0.90f)), txtA * 0.88f, IntroMcRedstone);
            DrawIntroSubtitle(ScreenHeight - 164, "爆破羊毛防线，伪装直取敌床", "BREACH WITH TNT  ·  INFILTRATE  ·  DESTROY THE BED", UiTheme.TarnishedGold, txtA);
        }
        else if (t < 17.0f)
        {
            // Act 4: Final Battle Nether + Three Campaign Factions
            float local = (t - 13.5f) / 3.5f;
            DrawIntroKenBurns(bg2, IntroEaseOutCubic(local), 1.02f, 1.19f, 0.50f, 0.55f, 0.50f, 0.44f, 0.76f);
            DrawIntroVoxelParticles(t, IntroEmberOrange, IntroMcRedstone, UiTheme.TarnishedGold, -2.6f, 0.95f, 0.84f);

            float txtA = Math.Min(IntroEaseOutCubic((t - 13.85f) / 0.65f), IntroClamp01((16.85f - t) / 0.45f));
            DrawIntroFloatingIcon(_uiSkin.FactionLiquidators, ScreenWidth / 2 - 185, 168, 96, t, 0f, txtA * 0.94f);
            DrawIntroFloatingIcon(_uiSkin.FactionFurryGuard, ScreenWidth / 2, 168, 96, t, 1.0f, txtA * 0.94f);
            DrawIntroFloatingIcon(_uiSkin.FactionScavengers, ScreenWidth / 2 + 185, 168, 96, t, 2.0f, txtA * 0.94f);

            DrawIntroVoxelRule(ScreenHeight - 186, (int)(260f * IntroEaseOutCubic((t - 13.8f) / 0.80f)), txtA * 0.90f, UiTheme.TarnishedGold);
            DrawIntroSubtitle(ScreenHeight - 164, "陨火焚桥，最终决战降临", "THE FINAL BATTLE AWAKENS  ·  OFFLINE INCIDENT", IntroMcRedstone, txtA);
        }
        else
        {
            // Act 5: Title Reveal + Minecraft XP Bar & 7-Slot Hotbar
            float local = (t - 17.0f) / 3.5f;
            DrawIntroKenBurns(bridgeTex, 0.65f + 0.35f * local, 1.08f, 1.16f, 0.50f, 0.48f, 0.50f, 0.42f, 0.30f);
            DrawIntroVoxelParticles(t, UiTheme.TarnishedGold, UiTheme.SoulCyan, IntroMcXpGreen, -0.95f, 0.18f, 0.65f);

            float rev = IntroEaseOutCubic((t - 17.15f) / 0.90f);
            int bw = (int)(920f * (0.88f + 0.12f * rev));
            int bh = Math.Max(1, (int)(196f * (0.92f + 0.08f * rev)));
            Rectangle bannerRect = new((ScreenWidth - bw) / 2, 206, bw, bh);
            _uiSkin.DrawEventBanner(_spriteBatch, _pixel, bannerRect, rev * 0.94f);

            DrawIntroFloatingIcon(_uiSkin.IconDiamondSword, ScreenWidth / 2 - 126, 138, 76, t, 0f, rev * 0.95f);
            DrawIntroFloatingIcon(_uiSkin.IconBeacon, ScreenWidth / 2, 134, 78, t, 1.2f, rev * 0.96f);
            DrawIntroFloatingIcon(_uiSkin.IconBedCrest, ScreenWidth / 2 + 126, 138, 74, t, 2.4f, rev * 0.95f);

            if (rev > 0.02f)
            {
                _font.DrawFitted(_spriteBatch, "赤 石 起 床", new Vector2(ScreenWidth / 2f, 266f), bannerRect.Width - 60, 4.0f, UiTheme.BoneWhite * rev, centered: true, shadow: true);
                _font.DrawFitted(_spriteBatch, "BED WARS : BEACON & SPY", new Vector2(ScreenWidth / 2f, 348f), bannerRect.Width - 60, 1.45f, UiTheme.TarnishedGold * (rev * 0.98f), centered: true, shadow: true);
            }

            DrawIntroMcHotbarAndXp(rev);

            float promptA = IntroClamp01((t - 18.0f) / 0.65f) * (0.68f + 0.32f * MathF.Sin(t * 4.2f));
            if (promptA > 0.02f)
            {
                _font.DrawFitted(_spriteBatch, "按 任 意 键 进 入  ·  PRESS ANY KEY TO ENTER", new Vector2(ScreenWidth / 2f, ScreenHeight - 92f), ScreenWidth - 80, 1.25f, UiTheme.BoneWhite * promptA, centered: true, shadow: true);
            }
        }

        DrawIntroCinemaBars();

        // Skip hint in bottom-right cinema bar
        if (t >= IntroSkipGuardSeconds && t < 17.5f)
        {
            float skipA = IntroClamp01((t - IntroSkipGuardSeconds) / 0.5f) * 0.72f;
            DrawTextRightAligned("[任意键 / 点击] 跳过开场", ScreenWidth - 24f, ScreenHeight - IntroCinemaBarHeight / 2f, 1.0f, UiTheme.TextMuted * skipA, true, verticallyCentered: true);
        }

        // Gold transition flash at scene cuts
        float flashGold = 0f;
        float[] cuts = { 4.5f, 9.0f, 13.5f, 17.0f };
        for (int i = 0; i < cuts.Length; i++)
        {
            float dist = MathF.Abs(t - cuts[i]);
            if (dist < 0.22f)
            {
                flashGold = Math.Max(flashGold, (1f - dist / 0.22f) * 0.52f);
            }
        }
        if (flashGold > 0.01f)
        {
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), UiTheme.TarnishedGold * flashGold);
        }

        // Intro fade in / fade out
        float fadeBlack = 0f;
        if (t < 0.7f)
        {
            fadeBlack = 1f - IntroEaseOutCubic(t / 0.7f);
        }
        else if (t > 19.75f)
        {
            fadeBlack = IntroEaseInOut((t - 19.75f) / 0.75f);
        }
        if (fadeBlack > 0.01f)
        {
            _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), UiTheme.VoidBlack * fadeBlack);
        }

        _spriteBatch.End();
    }

    private void DrawIntroKenBurns(
        Texture2D? tex,
        float progress,
        float zoomStart,
        float zoomEnd,
        float panX0,
        float panY0,
        float panX1,
        float panY1,
        float brightness)
    {
        if (tex == null)
        {
            return;
        }

        float zoom = zoomStart + (zoomEnd - zoomStart) * progress;
        float srcRatio = (float)tex.Width / tex.Height;
        float dstRatio = (float)ScreenWidth / ScreenHeight;

        float baseW;
        float baseH;
        if (srcRatio > dstRatio)
        {
            baseH = ScreenHeight * zoom;
            baseW = baseH * srcRatio;
        }
        else
        {
            baseW = ScreenWidth * zoom;
            baseH = baseW / srcRatio;
        }

        float px = panX0 + (panX1 - panX0) * progress;
        float py = panY0 + (panY1 - panY0) * progress;
        int drawX = (int)(-(baseW - ScreenWidth) * IntroClamp01(px));
        int drawY = (int)(-(baseH - ScreenHeight) * IntroClamp01(py));

        byte lum = (byte)Math.Clamp((int)(brightness * 255f), 0, 255);
        _spriteBatch.Draw(tex, new Rectangle(drawX, drawY, (int)baseW, (int)baseH), new Color(lum, lum, lum, (byte)255));
    }

    private void DrawIntroCinemaBars()
    {
        Color barBg = new(6, 7, 10, 238);
        _spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, IntroCinemaBarHeight), barBg);
        _spriteBatch.Draw(_pixel, new Rectangle(0, ScreenHeight - IntroCinemaBarHeight, ScreenWidth, IntroCinemaBarHeight), barBg);

        Color goldTrim = new(199, 169, 103, 95);
        Color notchColor = new(199, 169, 103, 128);
        _spriteBatch.Draw(_pixel, new Rectangle(0, IntroCinemaBarHeight, ScreenWidth, 2), goldTrim);
        _spriteBatch.Draw(_pixel, new Rectangle(0, ScreenHeight - IntroCinemaBarHeight - 2, ScreenWidth, 2), goldTrim);

        for (int x = 16; x < ScreenWidth; x += 32)
        {
            _spriteBatch.Draw(_pixel, new Rectangle(x, IntroCinemaBarHeight - 3, 4, 4), notchColor);
            _spriteBatch.Draw(_pixel, new Rectangle(x, ScreenHeight - IntroCinemaBarHeight - 1, 4, 4), notchColor);
        }
    }

    private void DrawIntroVoxelParticles(float t, Color c0, Color c1, Color c2, float speedY, float driftX, float alphaScale)
    {
        for (int i = 0; i < _introParticles.Length; i++)
        {
            IntroVoxelParticle p = _introParticles[i];
            float y = ((p.Y + speedY * p.Speed * t) % ScreenHeight + ScreenHeight) % ScreenHeight;
            float x = ((p.X + MathF.Sin(t * 1.5f + p.Phase) * 22f + driftX * p.Speed * t * 0.45f) % ScreenWidth + ScreenWidth) % ScreenWidth;
            float twinkle = 0.45f + 0.55f * MathF.Sin(t * 3.6f + p.Phase);
            float a = alphaScale * twinkle;
            Color c = (i % 3) switch
            {
                0 => c0,
                1 => c1,
                _ => c2
            };
            int s = Math.Max(2, (int)p.Size);
            int ix = (int)x;
            int iy = (int)y;
            _spriteBatch.Draw(_pixel, new Rectangle(ix - s, iy - s, s * 2, s * 2), c * a);
            if (s >= 3)
            {
                Color hi = new(
                    (byte)Math.Min(255, c.R + 55),
                    (byte)Math.Min(255, c.G + 55),
                    (byte)Math.Min(255, c.B + 55));
                _spriteBatch.Draw(_pixel, new Rectangle(ix - s, iy - s, s * 2, 1), hi * (a * 0.8f));
                _spriteBatch.Draw(_pixel, new Rectangle(ix - s, iy - s, 1, s * 2), hi * (a * 0.8f));
            }
        }
    }

    private void DrawIntroFloatingIcon(Texture2D? icon, int centerX, int centerY, int size, float t, float phase, float alpha)
    {
        if (icon == null || alpha <= 0.02f)
        {
            return;
        }

        int dy = (int)(MathF.Sin(t * 3.0f + phase) * 5f);
        Rectangle rect = new(centerX - size / 2, centerY - size / 2 + dy, size, size);
        _uiSkin.DrawIconFit(_spriteBatch, icon, rect, Color.White * alpha);
    }

    private void DrawIntroVoxelRule(int y, int halfWidth, float alpha, Color color)
    {
        if (alpha <= 0.02f || halfWidth <= 8)
        {
            return;
        }

        int cx = ScreenWidth / 2;
        _spriteBatch.Draw(_pixel, new Rectangle(cx - halfWidth, y - 1, halfWidth * 2, 2), color * alpha);
        _spriteBatch.Draw(_pixel, new Rectangle(cx - 5, y - 5, 10, 10), UiTheme.VoidBlack * alpha);
        DrawIntroRectOutline(new Rectangle(cx - 5, y - 5, 10, 10), color * alpha, 2);
        _spriteBatch.Draw(_pixel, new Rectangle(cx - 2, y - 2, 4, 4), color * alpha);
        _spriteBatch.Draw(_pixel, new Rectangle(cx - halfWidth - 4, y - 3, 4, 6), color * alpha);
        _spriteBatch.Draw(_pixel, new Rectangle(cx + halfWidth, y - 3, 4, 6), color * alpha);
    }

    private void DrawIntroSubtitle(int y, string cn, string en, Color enColor, float alpha)
    {
        if (alpha <= 0.02f)
        {
            return;
        }

        _font.DrawFitted(_spriteBatch, cn, new Vector2(ScreenWidth / 2f, y), ScreenWidth - 120, 2.5f, UiTheme.BoneWhite * alpha, centered: true, shadow: true);
        _font.DrawFitted(_spriteBatch, en, new Vector2(ScreenWidth / 2f, y + 52f), ScreenWidth - 120, 1.05f, enColor * (alpha * 0.94f), centered: true, shadow: true);
    }

    private void DrawIntroSpeedBridgeBlocks(float progress, int y, float alpha)
    {
        if (alpha <= 0.02f)
        {
            return;
        }

        const int blockCount = 14;
        const int blockSize = 20;
        const int gap = 6;
        int totalW = blockCount * blockSize + (blockCount - 1) * gap;
        int startX = (ScreenWidth - totalW) / 2;
        float litF = IntroClamp01(progress) * blockCount;

        for (int i = 0; i < blockCount; i++)
        {
            if (i > litF)
            {
                break;
            }

            float pop = IntroEaseOutCubic(IntroClamp01(litF - i));
            int bx = startX + i * (blockSize + gap);
            int by = y + (int)((1f - pop) * 14f);
            float ba = alpha * pop;

            Color fill = i % 2 == 0 ? new Color(198, 184, 148) : new Color(168, 154, 122);
            _spriteBatch.Draw(_pixel, new Rectangle(bx, by, blockSize, blockSize), fill * (ba * 0.85f));
            DrawIntroRectOutline(new Rectangle(bx, by, blockSize, blockSize), new Color(28, 26, 24) * ba, 2);
            _spriteBatch.Draw(_pixel, new Rectangle(bx + 2, by + 2, blockSize - 4, 2), UiTheme.BoneWhite * (ba * 0.85f));
            _spriteBatch.Draw(_pixel, new Rectangle(bx + 2, by + blockSize - 4, blockSize - 4, 2), new Color(54, 48, 38) * ba);
        }
    }

    private void DrawIntroMcHotbarAndXp(float rev)
    {
        if (rev <= 0.02f)
        {
            return;
        }

        const int slotSize = 56;
        const int gap = 8;
        Texture2D?[] icons =
        {
            _uiSkin.IconDiamondSword,
            _uiSkin.IconBlock,
            _uiSkin.IconScissors,
            _uiSkin.IconBeacon,
            _uiSkin.IconTnt,
            _uiSkin.IconGoldenApple,
            _uiSkin.IconSpyMask
        };

        int n = icons.Length;
        int totalW = n * slotSize + (n - 1) * gap;
        int sx = (ScreenWidth - totalW) / 2;
        int sy = 468;

        // Glowing Minecraft XP bar
        int xpY = sy - 18;
        int xpH = 8;
        int xpFill = (int)(totalW * IntroClamp01(0.18f + 0.72f * rev));
        _spriteBatch.Draw(_pixel, new Rectangle(sx, xpY, totalW, xpH), new Color(12, 16, 14) * (rev * 0.88f));
        DrawIntroRectOutline(new Rectangle(sx, xpY, totalW, xpH), new Color(42, 48, 42) * (rev * 0.88f), 1);
        if (xpFill > 2)
        {
            _spriteBatch.Draw(_pixel, new Rectangle(sx + 1, xpY + 1, xpFill - 2, xpH - 2), IntroMcXpGreen * (rev * 0.90f));
        }
        for (int k = 1; k < 10; k++)
        {
            int tx = sx + totalW * k / 10;
            _spriteBatch.Draw(_pixel, new Rectangle(tx, xpY, 1, xpH), new Color(10, 12, 14) * (rev * 0.70f));
        }

        // 7-slot pixel hotbar
        for (int i = 0; i < n; i++)
        {
            int x = sx + i * (slotSize + gap);
            Rectangle slotRect = new(x, sy, slotSize, slotSize);
            UiSlotStyle style = i == 0 ? UiSlotStyle.Selected : UiSlotStyle.Normal;
            _uiSkin.DrawSlot(_spriteBatch, _pixel, slotRect, style, icons[i], rev * 0.95f, iconPadding: 10);
            _font.Draw(_spriteBatch, (i + 1).ToString(), new Vector2(x + 6f, sy + 3f), 0.72f, UiTheme.TarnishedGold * (rev * 0.88f), false, true);
        }
    }

    private static float IntroClamp01(float v) => Math.Clamp(v, 0f, 1f);

    private static float IntroEaseOutCubic(float t)
    {
        t = IntroClamp01(t);
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private static float IntroEaseInOut(float t)
    {
        t = IntroClamp01(t);
        return t * t * (3f - 2f * t);
    }

    private void DrawIntroRectOutline(Rectangle rect, Color color, int thickness)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || thickness <= 0)
        {
            return;
        }

        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        _spriteBatch.Draw(_pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        _spriteBatch.Draw(_pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
    }
}
