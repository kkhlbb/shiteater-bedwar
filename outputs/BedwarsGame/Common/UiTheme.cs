using Microsoft.Xna.Framework;

namespace BedwarsGame;

public static class UiTheme
{
    public static readonly Color VoidBlack = new(10, 11, 15);
    public static readonly Color BoneWhite = new(237, 231, 217);
    public static readonly Color TarnishedGold = new(199, 169, 103);
    public static readonly Color CrimsonBlood = new(166, 30, 43);
    public static readonly Color SoulCyan = new(142, 220, 230);

    public static readonly Color Background = VoidBlack;
    public static readonly Color Shadow = new(4, 5, 8, 165);
    public static readonly Color Panel = new(14, 16, 22);
    public static readonly Color PanelRaised = new(22, 25, 34);
    public static readonly Color Border = new(126, 107, 68);
    public static readonly Color Text = BoneWhite;
    public static readonly Color TextMuted = new(156, 150, 140);
    public static readonly Color Gold = TarnishedGold;
    public static readonly Color Cyan = SoulCyan;
    public static readonly Color Green = new(118, 178, 134);
    public static readonly Color Danger = CrimsonBlood;

    public static Color WithAlpha(Color color, float opacity)
    {
        return new Color(
            color.R,
            color.G,
            color.B,
            (byte)MathHelper.Clamp(color.A * opacity, 0f, 255f));
    }

    public static Color Mix(Color from, Color to, float amount)
    {
        return Color.Lerp(from, to, MathHelper.Clamp(amount, 0f, 1f));
    }
}
