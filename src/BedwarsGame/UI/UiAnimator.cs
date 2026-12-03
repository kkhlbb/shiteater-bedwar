using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BedwarsGame;

/// <summary>
/// Centralized lightweight UI & frontend animation controller (zero per-frame allocations).
/// Drives menu page transitions, staggered entrance, ambient menu particles,
/// delayed HP damage trails, screen shake, hotbar selection pop, and dialogue typewriter.
/// </summary>
public sealed class UiAnimator
{
    private const float PageTransitionDuration = 0.24f;
    private const float HotbarPopDuration = 0.18f;
    private const float DialogueCharsPerSecond = 38f;
    private const float DialogueEnterDuration = 0.22f;

    private readonly struct MenuMote
    {
        public readonly float X;
        public readonly float Y;
        public readonly float SpeedY;
        public readonly float DriftX;
        public readonly float Size;
        public readonly float Phase;
        public readonly int ColorKind;

        public MenuMote(float x, float y, float speedY, float driftX, float size, float phase, int colorKind)
        {
            X = x;
            Y = y;
            SpeedY = speedY;
            DriftX = driftX;
            Size = size;
            Phase = phase;
            ColorKind = colorKind;
        }
    }

    private readonly MenuMote[] _menuMotes;
    private float _pageTimer = PageTransitionDuration;
    private int _lastHotbarSlot = -1;
    private float _hotbarPopTimer;
    private int _lastCampaignHotbarSlot = -1;
    private float _campaignHotbarPopTimer;

    private float _bedwarsPrevHp = 1f;
    private float _bedwarsTrailHold;
    private float _campaignPrevHp = 1f;
    private float _campaignTrailHold;

    private float _shakeTimer;
    private float _shakeDuration;
    private float _shakeIntensity;

    private float _dialogueElapsed;
    private bool _dialogueForcedFull;

    public float UiTime { get; private set; }
    public float BedwarsHpTrail { get; private set; } = 1f;
    public float CampaignHpTrail { get; private set; } = 1f;

    public float PageProgress => EaseOutCubic(Math.Clamp(_pageTimer / PageTransitionDuration, 0f, 1f));
    public float DialogueEnterProgress => EaseOutCubic(Math.Clamp(_dialogueElapsed / DialogueEnterDuration, 0f, 1f));

    public UiAnimator(int screenWidth = 1280, int screenHeight = 720)
    {
        var rng = new Random(20261205);
        _menuMotes = new MenuMote[56];
        for (int i = 0; i < _menuMotes.Length; i++)
        {
            _menuMotes[i] = new MenuMote(
                (float)rng.NextDouble() * screenWidth,
                (float)rng.NextDouble() * screenHeight,
                10f + (float)rng.NextDouble() * 24f,
                (float)(rng.NextDouble() * 14.0 - 7.0),
                1.5f + (float)rng.NextDouble() * 2.2f,
                (float)rng.NextDouble() * MathHelper.TwoPi,
                i % 3);
        }
    }

    public void Update(float dt)
    {
        float clamped = Math.Clamp(dt, 0f, 0.1f);
        UiTime += clamped;

        if (_pageTimer < PageTransitionDuration)
        {
            _pageTimer = Math.Min(PageTransitionDuration, _pageTimer + clamped);
        }

        if (_hotbarPopTimer > 0f)
        {
            _hotbarPopTimer = Math.Max(0f, _hotbarPopTimer - clamped);
        }

        if (_campaignHotbarPopTimer > 0f)
        {
            _campaignHotbarPopTimer = Math.Max(0f, _campaignHotbarPopTimer - clamped);
        }

        if (_shakeTimer > 0f)
        {
            _shakeTimer = Math.Max(0f, _shakeTimer - clamped);
        }

        _dialogueElapsed += clamped;
    }

    public void TriggerPageTransition()
    {
        _pageTimer = 0f;
    }

    public float GetStaggerProgress(int index, float stepDelay = 0.028f, float itemDuration = 0.20f)
    {
        float local = (_pageTimer - index * stepDelay) / Math.Max(0.01f, itemDuration);
        return EaseOutCubic(Math.Clamp(local, 0f, 1f));
    }

    public int GetStaggerOffsetX(int index, float distance = 20f)
    {
        float p = GetStaggerProgress(index);
        return (int)MathF.Round((1f - p) * distance);
    }

    public void TriggerScreenShake(float intensity, float duration = 0.15f)
    {
        if (intensity <= 0f || duration <= 0f)
        {
            return;
        }

        if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
        {
            _shakeIntensity = intensity;
            _shakeDuration = duration;
            _shakeTimer = duration;
        }
    }

    public Vector2 GetScreenShakeOffset()
    {
        if (_shakeTimer <= 0f || _shakeDuration <= 0f)
        {
            return Vector2.Zero;
        }

        float ratio = _shakeTimer / _shakeDuration;
        float mag = _shakeIntensity * ratio * ratio;
        float ox = MathF.Sin(UiTime * 68f) * mag;
        float oy = MathF.Cos(UiTime * 57f + 1.3f) * mag * 0.85f;
        return new Vector2(ox, oy);
    }

    public void UpdateBedwarsHp(float dt, float currentRatio, bool allowShake = true)
    {
        float clamped = Math.Clamp(currentRatio, 0f, 1f);
        if (clamped < _bedwarsPrevHp - 0.015f)
        {
            _bedwarsTrailHold = 0.26f;
            if (allowShake)
            {
                float drop = _bedwarsPrevHp - clamped;
                TriggerScreenShake(Math.Clamp(2.5f + drop * 16f, 2.5f, 7.5f), 0.16f);
            }
        }
        else if (clamped > _bedwarsPrevHp + 0.02f)
        {
            BedwarsHpTrail = Math.Max(BedwarsHpTrail, clamped);
        }

        _bedwarsPrevHp = clamped;
        if (BedwarsHpTrail < clamped)
        {
            BedwarsHpTrail = clamped;
        }
        else if (_bedwarsTrailHold > 0f)
        {
            _bedwarsTrailHold = Math.Max(0f, _bedwarsTrailHold - dt);
        }
        else
        {
            BedwarsHpTrail = Math.Max(clamped, BedwarsHpTrail - dt * 0.42f);
        }
    }

    public void ResetBedwarsHp(float ratio = 1f)
    {
        float clamped = Math.Clamp(ratio, 0f, 1f);
        _bedwarsPrevHp = clamped;
        BedwarsHpTrail = clamped;
        _bedwarsTrailHold = 0f;
    }

    public void UpdateCampaignHp(float dt, float currentRatio, bool allowShake = true)
    {
        float clamped = Math.Clamp(currentRatio, 0f, 1f);
        if (clamped < _campaignPrevHp - 0.015f)
        {
            _campaignTrailHold = 0.26f;
            if (allowShake)
            {
                float drop = _campaignPrevHp - clamped;
                TriggerScreenShake(Math.Clamp(2.5f + drop * 16f, 2.5f, 7.5f), 0.16f);
            }
        }
        else if (clamped > _campaignPrevHp + 0.02f)
        {
            CampaignHpTrail = Math.Max(CampaignHpTrail, clamped);
        }

        _campaignPrevHp = clamped;
        if (CampaignHpTrail < clamped)
        {
            CampaignHpTrail = clamped;
        }
        else if (_campaignTrailHold > 0f)
        {
            _campaignTrailHold = Math.Max(0f, _campaignTrailHold - dt);
        }
        else
        {
            CampaignHpTrail = Math.Max(clamped, CampaignHpTrail - dt * 0.42f);
        }
    }

    public void UpdateBedwarsHotbar(int selectedSlot)
    {
        if (selectedSlot != _lastHotbarSlot)
        {
            _lastHotbarSlot = selectedSlot;
            _hotbarPopTimer = HotbarPopDuration;
        }
    }

    public int GetBedwarsHotbarLift(int slotIndex)
    {
        if (slotIndex != _lastHotbarSlot || _hotbarPopTimer <= 0f)
        {
            return 0;
        }

        float p = 1f - (_hotbarPopTimer / HotbarPopDuration);
        return (int)MathF.Round(MathF.Sin(p * MathF.PI) * 5f);
    }

    public void UpdateCampaignHotbar(int selectedSlot)
    {
        if (selectedSlot != _lastCampaignHotbarSlot)
        {
            _lastCampaignHotbarSlot = selectedSlot;
            _campaignHotbarPopTimer = HotbarPopDuration;
        }
    }

    public int GetCampaignHotbarLift(int slotIndex)
    {
        if (slotIndex != _lastCampaignHotbarSlot || _campaignHotbarPopTimer <= 0f)
        {
            return 0;
        }

        float p = 1f - (_campaignHotbarPopTimer / HotbarPopDuration);
        return (int)MathF.Round(MathF.Sin(p * MathF.PI) * 5f);
    }

    public void ResetDialogueReveal()
    {
        _dialogueElapsed = 0f;
        _dialogueForcedFull = false;
    }

    public void CompleteDialogueReveal()
    {
        _dialogueForcedFull = true;
    }

    public int GetDialogueVisibleChars(int totalChars)
    {
        if (_dialogueForcedFull || totalChars <= 0)
        {
            return totalChars;
        }

        return Math.Clamp((int)(_dialogueElapsed * DialogueCharsPerSecond), 1, totalChars);
    }

    public bool IsDialogueFullyRevealed(int totalChars)
    {
        return _dialogueForcedFull || totalChars <= 0 || _dialogueElapsed * DialogueCharsPerSecond >= totalChars;
    }

    public void DrawMenuAtmosphereParticles(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        int screenWidth,
        int screenHeight,
        Vector2 parallax,
        float opacity = 1f)
    {
        if (opacity <= 0.01f)
        {
            return;
        }

        for (int i = 0; i < _menuMotes.Length; i++)
        {
            MenuMote m = _menuMotes[i];
            float y = ((m.Y - m.SpeedY * UiTime) % screenHeight + screenHeight) % screenHeight;
            float x = ((m.X + MathF.Sin(UiTime * 0.9f + m.Phase) * 18f + m.DriftX * UiTime - parallax.X * 0.6f) % screenWidth + screenWidth) % screenWidth;
            float twinkle = 0.25f + 0.75f * (0.5f + 0.5f * MathF.Sin(UiTime * 2.4f + m.Phase));
            float a = opacity * twinkle * 0.42f;

            Color c = m.ColorKind switch
            {
                0 => UiTheme.TarnishedGold,
                1 => UiTheme.SoulCyan,
                _ => UiTheme.BoneWhite
            };

            int sz = Math.Max(2, (int)MathF.Round(m.Size));
            spriteBatch.Draw(pixel, new Rectangle((int)x, (int)y, sz, sz), c * a);
        }
    }

    public static float EaseOutCubic(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    public static float Pulse(float time, float speed = 3.2f)
    {
        return 0.5f + 0.5f * MathF.Sin(time * speed);
    }
}
