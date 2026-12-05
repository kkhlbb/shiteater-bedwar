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
    private const float ConfirmPulseDuration = 0.12f;
    private const float RejectShakeDuration = 0.18f;
    private const float ModalOpenDuration = 0.18f;
    private const float SceneTransitionInDuration = 0.14f;
    private const float SceneTransitionOutDuration = 0.16f;
    private const float SceneTransitionTotalDuration = SceneTransitionInDuration + SceneTransitionOutDuration;
    private const float ResourcePopDuration = 0.35f;
    private const float CardLiftTarget = 8f;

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

    // Smooth sliding selection cursor
    private bool _hasSelectionCursor;
    private float _cursorX;
    private float _cursorY;
    private float _cursorW;
    private float _cursorH;

    // Confirm gold pulse & reject horizontal shake
    private float _confirmPulseTimer;
    private Rectangle _confirmPulseBounds;
    private float _rejectShakeTimer;
    private Rectangle _rejectShakeBounds;

    // Modal micro-scale pop-in
    private float _modalTimer = ModalOpenDuration;

    // Scene black-gold transition curtain
    private bool _sceneTransitionActive;
    private float _sceneTransitionElapsed;
    private bool _sceneTransitionMidpointFired;
    private Action? _sceneTransitionOnMidpoint;

    // Resource counter smooth rolling & delta pop
    private bool _resourcesInitialized;
    private int _targetIron;
    private int _targetGold;
    private int _targetDiamond;
    private float _smoothIron;
    private float _smoothGold;
    private float _smoothDiamond;

    // Card smooth lifts (faction 3-card & model 4-card, zero per-frame allocations)
    private readonly float[] _cardLifts = new float[16];

    public float UiTime { get; private set; }
    public float BedwarsHpTrail { get; private set; } = 1f;
    public float CampaignHpTrail { get; private set; } = 1f;

    public float PageProgress => EaseOutCubic(Math.Clamp(_pageTimer / PageTransitionDuration, 0f, 1f));
    public float DialogueEnterProgress => EaseOutCubic(Math.Clamp(_dialogueElapsed / DialogueEnterDuration, 0f, 1f));

    public bool HasSelectionCursor => _hasSelectionCursor;
    public Rectangle SelectionCursorRect => _hasSelectionCursor
        ? new Rectangle(
            (int)MathF.Round(_cursorX),
            (int)MathF.Round(_cursorY),
            Math.Max(0, (int)MathF.Round(_cursorW)),
            Math.Max(0, (int)MathF.Round(_cursorH)))
        : Rectangle.Empty;

    public float ConfirmPulseAlpha
    {
        get
        {
            if (_confirmPulseTimer <= 0f)
            {
                return 0f;
            }

            float elapsedRatio = 1f - Math.Clamp(_confirmPulseTimer / ConfirmPulseDuration, 0f, 1f);
            return 1f - EaseOutCubic(elapsedRatio);
        }
    }

    public Rectangle ConfirmPulseBounds
    {
        get
        {
            if (_confirmPulseTimer <= 0f || _confirmPulseBounds.Width <= 0 || _confirmPulseBounds.Height <= 0)
            {
                return _confirmPulseBounds;
            }

            float p = 1f - Math.Clamp(_confirmPulseTimer / ConfirmPulseDuration, 0f, 1f);
            int expand = (int)MathF.Round(MathF.Sin(p * MathF.PI) * 3f);
            return new Rectangle(
                _confirmPulseBounds.X - expand,
                _confirmPulseBounds.Y - expand,
                _confirmPulseBounds.Width + expand * 2,
                _confirmPulseBounds.Height + expand * 2);
        }
    }

    public float ModalProgress => EaseOutCubic(Math.Clamp(_modalTimer / ModalOpenDuration, 0f, 1f));
    public float ModalScale => 0.94f + 0.06f * ModalProgress;

    public bool IsSceneTransitionActive => _sceneTransitionActive;

    public float SceneTransitionAlpha
    {
        get
        {
            if (!_sceneTransitionActive)
            {
                return 0f;
            }

            if (_sceneTransitionElapsed <= SceneTransitionInDuration)
            {
                return EaseOutCubic(Math.Clamp(_sceneTransitionElapsed / SceneTransitionInDuration, 0f, 1f));
            }

            float outT = Math.Clamp(
                (_sceneTransitionElapsed - SceneTransitionInDuration) / SceneTransitionOutDuration,
                0f,
                1f);
            return 1f - EaseOutCubic(outT);
        }
    }

    public float SceneTransitionLineProgress
    {
        get
        {
            if (!_sceneTransitionActive)
            {
                return 0f;
            }

            if (_sceneTransitionElapsed <= SceneTransitionInDuration)
            {
                return EaseOutCubic(Math.Clamp(_sceneTransitionElapsed / SceneTransitionInDuration, 0f, 1f));
            }

            float outT = Math.Clamp(
                (_sceneTransitionElapsed - SceneTransitionInDuration) / SceneTransitionOutDuration,
                0f,
                1f);
            return 1f - EaseOutCubic(outT);
        }
    }

    public int DisplayIron => (int)MathF.Round(_smoothIron);
    public int DisplayGold => (int)MathF.Round(_smoothGold);
    public int DisplayDiamond => (int)MathF.Round(_smoothDiamond);

    public float IronPopTimer { get; private set; }
    public float GoldPopTimer { get; private set; }
    public float DiamondPopTimer { get; private set; }

    public int IronLastDelta { get; private set; }
    public int GoldLastDelta { get; private set; }
    public int DiamondLastDelta { get; private set; }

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

        if (_confirmPulseTimer > 0f)
        {
            _confirmPulseTimer = Math.Max(0f, _confirmPulseTimer - clamped);
        }

        if (_rejectShakeTimer > 0f)
        {
            _rejectShakeTimer = Math.Max(0f, _rejectShakeTimer - clamped);
        }

        if (_modalTimer < ModalOpenDuration)
        {
            _modalTimer = Math.Min(ModalOpenDuration, _modalTimer + clamped);
        }

        if (_sceneTransitionActive)
        {
            _sceneTransitionElapsed += clamped;
            if (!_sceneTransitionMidpointFired && _sceneTransitionElapsed >= SceneTransitionInDuration)
            {
                _sceneTransitionMidpointFired = true;
                Action? callback = _sceneTransitionOnMidpoint;
                _sceneTransitionOnMidpoint = null;
                callback?.Invoke();
            }

            if (_sceneTransitionElapsed >= SceneTransitionTotalDuration)
            {
                _sceneTransitionActive = false;
                _sceneTransitionElapsed = SceneTransitionTotalDuration;
                _sceneTransitionOnMidpoint = null;
            }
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

    public void UpdateSelectionCursor(float dt, Rectangle target, bool snap = false)
    {
        if (target.Width <= 0 || target.Height <= 0)
        {
            _hasSelectionCursor = false;
            return;
        }

        if (snap || !_hasSelectionCursor)
        {
            _cursorX = target.X;
            _cursorY = target.Y;
            _cursorW = target.Width;
            _cursorH = target.Height;
            _hasSelectionCursor = true;
            return;
        }

        float clamped = Math.Clamp(dt, 0f, 0.1f);
        float t = 1f - MathF.Exp(-clamped * 18f);
        _cursorX = MathHelper.Lerp(_cursorX, target.X, t);
        _cursorY = MathHelper.Lerp(_cursorY, target.Y, t);
        _cursorW = MathHelper.Lerp(_cursorW, target.Width, t);
        _cursorH = MathHelper.Lerp(_cursorH, target.Height, t);

        if (MathF.Abs(_cursorX - target.X) < 0.25f) _cursorX = target.X;
        if (MathF.Abs(_cursorY - target.Y) < 0.25f) _cursorY = target.Y;
        if (MathF.Abs(_cursorW - target.Width) < 0.25f) _cursorW = target.Width;
        if (MathF.Abs(_cursorH - target.Height) < 0.25f) _cursorH = target.Height;
    }

    public void TriggerConfirmPulse(Rectangle bounds)
    {
        _confirmPulseBounds = bounds;
        _confirmPulseTimer = ConfirmPulseDuration;
    }

    public void TriggerRejectShake(Rectangle bounds)
    {
        _rejectShakeBounds = bounds;
        _rejectShakeTimer = RejectShakeDuration;
    }

    public int GetRejectShakeOffsetX(Rectangle bounds)
    {
        if (!IsRejectTarget(bounds))
        {
            return 0;
        }

        float elapsed = RejectShakeDuration - _rejectShakeTimer;
        float remaining = Math.Clamp(_rejectShakeTimer / RejectShakeDuration, 0f, 1f);
        return (int)MathF.Round(MathF.Sin(elapsed * 55f) * 7f * remaining);
    }

    public float GetRejectFlashAlpha(Rectangle bounds)
    {
        if (!IsRejectTarget(bounds))
        {
            return 0f;
        }

        return Math.Clamp(_rejectShakeTimer / RejectShakeDuration, 0f, 1f);
    }

    private bool IsRejectTarget(Rectangle bounds)
    {
        if (_rejectShakeTimer <= 0f || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return false;
        }

        return Math.Abs(_rejectShakeBounds.X - bounds.X) <= 2
            && Math.Abs(_rejectShakeBounds.Y - bounds.Y) <= 2
            && _rejectShakeBounds.Width == bounds.Width
            && _rejectShakeBounds.Height == bounds.Height;
    }

    public void TriggerModalOpen()
    {
        _modalTimer = 0f;
    }

    public static Rectangle ScaleRectCentered(Rectangle rect, float scale)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return rect;
        }

        float s = Math.Max(0f, scale);
        int newW = Math.Max(1, (int)MathF.Round(rect.Width * s));
        int newH = Math.Max(1, (int)MathF.Round(rect.Height * s));
        int newX = rect.X + (rect.Width - newW) / 2;
        int newY = rect.Y + (rect.Height - newH) / 2;
        return new Rectangle(newX, newY, newW, newH);
    }

    public void TriggerSceneTransition(Action? onMidpoint = null)
    {
        _sceneTransitionActive = true;
        _sceneTransitionElapsed = 0f;
        _sceneTransitionMidpointFired = false;
        _sceneTransitionOnMidpoint = onMidpoint;
    }

    public void ResetResources(int iron, int gold, int diamond)
    {
        _resourcesInitialized = true;
        _targetIron = iron;
        _targetGold = gold;
        _targetDiamond = diamond;
        _smoothIron = iron;
        _smoothGold = gold;
        _smoothDiamond = diamond;
        IronPopTimer = 0f;
        GoldPopTimer = 0f;
        DiamondPopTimer = 0f;
        IronLastDelta = 0;
        GoldLastDelta = 0;
        DiamondLastDelta = 0;
    }

    public void UpdateResources(float dt, int iron, int gold, int diamond)
    {
        float clamped = Math.Clamp(dt, 0f, 0.1f);
        if (!_resourcesInitialized)
        {
            ResetResources(iron, gold, diamond);
            return;
        }

        if (iron > _targetIron)
        {
            int delta = iron - _targetIron;
            IronLastDelta = IronPopTimer > 0f ? IronLastDelta + delta : delta;
            IronPopTimer = ResourcePopDuration;
        }
        _targetIron = iron;
        _smoothIron = StepSmoothResource(_smoothIron, _targetIron, clamped);
        if (IronPopTimer > 0f)
        {
            IronPopTimer = Math.Max(0f, IronPopTimer - clamped);
            if (IronPopTimer <= 0f)
            {
                IronLastDelta = 0;
            }
        }

        if (gold > _targetGold)
        {
            int delta = gold - _targetGold;
            GoldLastDelta = GoldPopTimer > 0f ? GoldLastDelta + delta : delta;
            GoldPopTimer = ResourcePopDuration;
        }
        _targetGold = gold;
        _smoothGold = StepSmoothResource(_smoothGold, _targetGold, clamped);
        if (GoldPopTimer > 0f)
        {
            GoldPopTimer = Math.Max(0f, GoldPopTimer - clamped);
            if (GoldPopTimer <= 0f)
            {
                GoldLastDelta = 0;
            }
        }

        if (diamond > _targetDiamond)
        {
            int delta = diamond - _targetDiamond;
            DiamondLastDelta = DiamondPopTimer > 0f ? DiamondLastDelta + delta : delta;
            DiamondPopTimer = ResourcePopDuration;
        }
        _targetDiamond = diamond;
        _smoothDiamond = StepSmoothResource(_smoothDiamond, _targetDiamond, clamped);
        if (DiamondPopTimer > 0f)
        {
            DiamondPopTimer = Math.Max(0f, DiamondPopTimer - clamped);
            if (DiamondPopTimer <= 0f)
            {
                DiamondLastDelta = 0;
            }
        }
    }

    private static float StepSmoothResource(float current, int target, float dt)
    {
        float diff = target - current;
        if (MathF.Abs(diff) < 0.05f)
        {
            return target;
        }

        float expStep = diff * (1f - MathF.Exp(-dt * 14f));
        float minStep = MathF.Sign(diff) * MathF.Min(MathF.Abs(diff), dt * 20f);
        float step = MathF.Abs(expStep) >= MathF.Abs(minStep) ? expStep : minStep;
        float next = current + step;
        if ((diff > 0f && next >= target) || (diff < 0f && next <= target))
        {
            return target;
        }

        return next;
    }

    public void UpdateCardLifts(float dt, int activeIndex, int maxCards = 6)
    {
        float clamped = Math.Clamp(dt, 0f, 0.1f);
        float t = 1f - MathF.Exp(-clamped * 16f);
        int count = Math.Clamp(maxCards, 0, _cardLifts.Length);
        for (int i = 0; i < count; i++)
        {
            float target = i == activeIndex ? CardLiftTarget : 0f;
            float next = MathHelper.Lerp(_cardLifts[i], target, t);
            _cardLifts[i] = MathF.Abs(next - target) < 0.05f ? target : next;
        }
    }

    public float GetCardLift(int index)
    {
        if (index < 0 || index >= _cardLifts.Length)
        {
            return 0f;
        }

        return _cardLifts[index];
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
