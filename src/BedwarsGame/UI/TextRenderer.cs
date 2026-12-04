using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BedwarsGame;

public sealed class TextRenderer : IDisposable
{
    private const int GlyphWidth = 5;
    private const int GlyphHeight = 7;
    private const int Columns = 16;
    private const float BaseSystemFontSize = 20f;
    private const float MinSystemFontSize = 8f;
    private const float MaxSystemFontSize = 128f;

    private static readonly (char Ch, string[] Rows)[] Glyphs =
    {
        ('A', new[]{"01110","10001","10001","11111","10001","10001","10001"}),
        ('B', new[]{"11110","10001","10001","11110","10001","10001","11110"}),
        ('C', new[]{"01110","10001","10000","10000","10000","10001","01110"}),
        ('D', new[]{"11110","10001","10001","10001","10001","10001","11110"}),
        ('E', new[]{"11111","10000","10000","11110","10000","10000","11111"}),
        ('F', new[]{"11111","10000","10000","11110","10000","10000","10000"}),
        ('G', new[]{"01110","10001","10000","10111","10001","10001","01111"}),
        ('H', new[]{"10001","10001","10001","11111","10001","10001","10001"}),
        ('I', new[]{"01110","00100","00100","00100","00100","00100","01110"}),
        ('J', new[]{"00111","00010","00010","00010","10010","10010","01100"}),
        ('K', new[]{"10001","10010","10100","11000","10100","10010","10001"}),
        ('L', new[]{"10000","10000","10000","10000","10000","10000","11111"}),
        ('M', new[]{"10001","11011","10101","10101","10001","10001","10001"}),
        ('N', new[]{"10001","11001","10101","10011","10001","10001","10001"}),
        ('O', new[]{"01110","10001","10001","10001","10001","10001","01110"}),
        ('P', new[]{"11110","10001","10001","11110","10000","10000","10000"}),
        ('Q', new[]{"01110","10001","10001","10001","10101","10010","01101"}),
        ('R', new[]{"11110","10001","10001","11110","10100","10010","10001"}),
        ('S', new[]{"01111","10000","10000","01110","00001","00001","11110"}),
        ('T', new[]{"11111","00100","00100","00100","00100","00100","00100"}),
        ('U', new[]{"10001","10001","10001","10001","10001","10001","01110"}),
        ('V', new[]{"10001","10001","10001","10001","10001","01010","00100"}),
        ('W', new[]{"10001","10001","10001","10101","10101","11011","10001"}),
        ('X', new[]{"10001","10001","01010","00100","01010","10001","10001"}),
        ('Y', new[]{"10001","10001","01010","00100","00100","00100","00100"}),
        ('Z', new[]{"11111","00001","00010","00100","01000","10000","11111"}),
        ('0', new[]{"01110","10001","10011","10101","11001","10001","01110"}),
        ('1', new[]{"00100","01100","00100","00100","00100","00100","01110"}),
        ('2', new[]{"01110","10001","00001","00110","01000","10000","11111"}),
        ('3', new[]{"11110","00001","00001","01110","00001","00001","11110"}),
        ('4', new[]{"00010","00110","01010","10010","11111","00010","00010"}),
        ('5', new[]{"11111","10000","11110","00001","00001","10001","01110"}),
        ('6', new[]{"00110","01000","10000","11110","10001","10001","01110"}),
        ('7', new[]{"11111","00001","00010","00100","01000","01000","01000"}),
        ('8', new[]{"01110","10001","10001","01110","10001","10001","01110"}),
        ('9', new[]{"01110","10001","10001","01111","00001","00010","01100"}),
        (' ', new[]{"00000","00000","00000","00000","00000","00000","00000"}),
        ('.', new[]{"00000","00000","00000","00000","00000","01100","01100"}),
        (',', new[]{"00000","00000","00000","00000","00100","00100","01000"}),
        (':', new[]{"00000","01100","01100","00000","01100","01100","00000"}),
        (';', new[]{"00000","01100","01100","00000","00100","00100","01000"}),
        ('!', new[]{"00100","00100","00100","00100","00100","00000","00100"}),
        ('?', new[]{"01110","10001","00001","00010","00100","00000","00100"}),
        ('-', new[]{"00000","00000","00000","01110","00000","00000","00000"}),
        ('+', new[]{"00000","00100","00100","11111","00100","00100","00000"}),
        ('=', new[]{"00000","00000","11111","00000","11111","00000","00000"}),
        ('/', new[]{"00001","00010","00010","00100","01000","01000","10000"}),
        ('(', new[]{"00010","00100","01000","01000","01000","00100","00010"}),
        (')', new[]{"01000","00100","00010","00010","00010","00100","01000"}),
        ('[', new[]{"01110","01000","01000","01000","01000","01000","01110"}),
        (']', new[]{"01110","00010","00010","00010","00010","00010","01110"}),
        ('<', new[]{"00010","00100","01000","10000","01000","00100","00010"}),
        ('>', new[]{"01000","00100","00010","00001","00010","00100","01000"}),
        ('*', new[]{"00000","10101","01110","11111","01110","10101","00000"}),
        ('#', new[]{"01010","01010","11111","01010","11111","01010","01010"}),
        ('$', new[]{"00100","01111","10100","01110","00101","11110","00100"}),
        ('%', new[]{"11001","11010","00010","00100","01000","01011","10011"}),
        ('_', new[]{"00000","00000","00000","00000","00000","00000","11111"}),
        ('\'', new[]{"00100","00100","01000","00000","00000","00000","00000"}),
        ('"', new[]{"01010","01010","00000","00000","00000","00000","00000"}),
        ('\\', new[]{"10000","01000","01000","00100","00010","00010","00001"}),
        ('|', new[]{"00100","00100","00100","00100","00100","00100","00100"}),
        ('@', new[]{"01110","10001","10111","10101","10111","10000","01110"}),
        ('~', new[]{"00000","01010","10101","00000","00000","00000","00000"}),
        ('^', new[]{"00100","01010","10001","00000","00000","00000","00000"}),
    };

    private static readonly string[] SupportedFontExtensions = { ".ttf", ".otf", ".ttc" };

    private readonly Texture2D _atlas;
    private readonly Dictionary<char, int> _lookup = new();
    private readonly FontSystem? _fontSystem;
    private bool _disposed;

    public TextRenderer(GraphicsDevice device)
    {
        _fontSystem = CreateSystemFont();

        int rows = (Glyphs.Length + Columns - 1) / Columns;
        _atlas = new Texture2D(device, GlyphWidth * Columns, GlyphHeight * rows);
        var pixels = new Color[GlyphWidth * Columns * GlyphHeight * rows];
        Array.Fill(pixels, Color.Transparent);

        for (int i = 0; i < Glyphs.Length; i++)
        {
            var (ch, rowsData) = Glyphs[i];
            _lookup[ch] = i;
            int baseX = (i % Columns) * GlyphWidth;
            int baseY = (i / Columns) * GlyphHeight;

            for (int y = 0; y < GlyphHeight; y++)
            {
                string row = rowsData[y];
                for (int x = 0; x < GlyphWidth; x++)
                {
                    if (x < row.Length && row[x] == '1')
                    {
                        pixels[(baseY + y) * _atlas.Width + (baseX + x)] = Color.White;
                    }
                }
            }
        }

        _atlas.SetData(pixels);
    }

    public Vector2 Measure(string text, float scale)
    {
        if (string.IsNullOrEmpty(text) || scale <= 0f)
        {
            return Vector2.Zero;
        }

        if (ContainsNonAscii(text) && GetSystemFont(scale) is { } systemFont)
        {
            return systemFont.MeasureString(text);
        }

        return MeasureAscii(text, scale);
    }

    public void Draw(
        SpriteBatch spriteBatch,
        string text,
        Vector2 position,
        float scale,
        Color color,
        bool centered = false,
        bool shadow = false)
    {
        if (string.IsNullOrEmpty(text) || scale <= 0f)
        {
            return;
        }

        if (ContainsNonAscii(text) && GetSystemFont(scale) is { } systemFont)
        {
            DrawSystemText(spriteBatch, systemFont, text, position, scale, color, centered, shadow);
            return;
        }

        if (centered)
        {
            Vector2 size = MeasureAscii(text, scale);
            position -= new Vector2(size.X / 2f, size.Y / 2f);
        }

        if (shadow)
        {
            DrawCore(
                spriteBatch,
                text,
                position + new Vector2(2f * scale, 2f * scale),
                scale,
                new Color(0, 0, 0, (int)(180f * color.A / 255f)));
        }

        DrawCore(spriteBatch, text, position, scale, color);
    }

    private Vector2 MeasureAscii(string text, float scale)
    {
        float width = 0f;
        float maxLineWidth = 0f;
        int lines = 1;
        foreach (char ch in text)
        {
            if (ch == '\n')
            {
                maxLineWidth = Math.Max(maxLineWidth, width);
                width = 0f;
                lines++;
                continue;
            }

            width += GetWidth(ch) + 1f;
        }

        maxLineWidth = Math.Max(maxLineWidth, width);
        float height = GlyphHeight + (GlyphHeight + 2f) * (lines - 1);
        return new Vector2(Math.Max(0f, maxLineWidth - 1f) * scale, height * scale);
    }

    private void DrawCore(SpriteBatch spriteBatch, string text, Vector2 position, float scale, Color color)
    {
        float cursorX = position.X;
        foreach (char ch in text)
        {
            if (ch == '\n')
            {
                position.Y += (GlyphHeight + 2) * scale;
                cursorX = position.X;
                continue;
            }

            char glyph = char.ToUpperInvariant(ch);
            if (_lookup.TryGetValue(glyph, out int index))
            {
                int x = (index % Columns) * GlyphWidth;
                int y = (index / Columns) * GlyphHeight;
                spriteBatch.Draw(
                    _atlas,
                    new Vector2(cursorX, position.Y),
                    new Rectangle(x, y, GlyphWidth, GlyphHeight),
                    color,
                    0f,
                    Vector2.Zero,
                    scale,
                    SpriteEffects.None,
                    0f);
            }

            cursorX += GetWidth(glyph) * scale + scale;
        }
    }

    private float GetWidth(char ch)
    {
        char glyph = char.ToUpperInvariant(ch);
        if (glyph == ' ')
        {
            return 3f;
        }

        if (glyph == 'I' || glyph == '!' || glyph == '.' || glyph == ',' || glyph == ':' || glyph == ';' || glyph == '|')
        {
            return 3f;
        }

        return GlyphWidth;
    }

    private static bool ContainsNonAscii(string text)
    {
        foreach (char ch in text)
        {
            if (ch > 127)
            {
                return true;
            }
        }

        return false;
    }

    private SpriteFontBase? GetSystemFont(float scale)
    {
        if (_fontSystem == null)
        {
            return null;
        }

        float fontSize = Math.Clamp(MathF.Round(BaseSystemFontSize * scale), MinSystemFontSize, MaxSystemFontSize);
        return _fontSystem.GetFont(fontSize);
    }

    private static void DrawSystemText(
        SpriteBatch spriteBatch,
        SpriteFontBase font,
        string text,
        Vector2 position,
        float scale,
        Color color,
        bool centered,
        bool shadow)
    {
        if (centered)
        {
            Vector2 size = font.MeasureString(text);
            position -= new Vector2(size.X / 2f, size.Y / 2f);
        }

        var drawPosition = new Vector2(MathF.Round(position.X), MathF.Round(position.Y));

        if (shadow)
        {
            float shadowOffset = MathF.Max(1f, MathF.Round(2f * scale));
            spriteBatch.DrawString(
                font,
                text,
                drawPosition + new Vector2(shadowOffset, shadowOffset),
                new Color(0, 0, 0, (int)(190f * color.A / 255f)));
        }

        spriteBatch.DrawString(font, text, drawPosition, color);
    }

    private static FontSystem? CreateSystemFont()
    {
        foreach (string path in EnumerateCandidateFontPaths())
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                continue;
            }

            FontSystem? fontSystem = null;
            try
            {
                byte[] fontBytes = File.ReadAllBytes(path);
                if (fontBytes.Length == 0)
                {
                    continue;
                }

                fontSystem = new FontSystem();
                fontSystem.AddFont(fontBytes);
                Debug.WriteLine($"[TextRenderer] Loaded font: {path}");
                return fontSystem;
            }
            catch (Exception ex)
            {
                fontSystem?.Dispose();
                Debug.WriteLine($"[TextRenderer] Failed to load font '{path}': {ex.Message}");
            }
        }

        Debug.WriteLine("[TextRenderer] No TrueType/OpenType font found; falling back to built-in 5x7 ASCII pixel font.");
        return null;
    }

    private static IEnumerable<string> EnumerateCandidateFontPaths()
    {
        var yielded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string customDir in GetCustomFontDirectories())
        {
            if (!Directory.Exists(customDir))
            {
                continue;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(customDir);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[TextRenderer] Unable to scan custom font directory '{customDir}': {ex.Message}");
                continue;
            }

            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                string ext = Path.GetExtension(file);
                if (IsSupportedFontExtension(ext) && yielded.Add(file))
                {
                    yield return file;
                }
            }
        }

        if (OperatingSystem.IsMacOS())
        {
            string[] macFonts =
            {
                "/System/Library/Fonts/PingFang.ttc",
                "/System/Library/Fonts/STHeiti Medium.ttc",
                "/System/Library/Fonts/Hiragino Sans GB.ttc",
                "/Library/Fonts/Arial Unicode.ttf",
            };

            foreach (string path in macFonts)
            {
                if (yielded.Add(path))
                {
                    yield return path;
                }
            }
        }
        else if (OperatingSystem.IsWindows())
        {
            string winDir = Environment.GetEnvironmentVariable("WINDIR") ?? @"C:\Windows";
            string fontsDir = Path.Combine(winDir, "Fonts");
            string[] winFonts =
            {
                Path.Combine(fontsDir, "msyh.ttc"),
                Path.Combine(fontsDir, "msyh.ttf"),
                Path.Combine(fontsDir, "simhei.ttf"),
                Path.Combine(fontsDir, "simsun.ttc"),
                Path.Combine(fontsDir, "segoeui.ttf"),
            };

            foreach (string path in winFonts)
            {
                if (yielded.Add(path))
                {
                    yield return path;
                }
            }
        }
        else if (OperatingSystem.IsLinux())
        {
            string[] linuxFonts =
            {
                "/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc",
                "/usr/share/fonts/truetype/wqy/wqy-zenhei.ttc",
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            };

            foreach (string path in linuxFonts)
            {
                if (yielded.Add(path))
                {
                    yield return path;
                }
            }
        }
    }

    private static IEnumerable<string> GetCustomFontDirectories()
    {
        yield return Path.Combine(AppContext.BaseDirectory, "Content", "Fonts");

        string cwd = Directory.GetCurrentDirectory();
        if (!string.IsNullOrWhiteSpace(cwd))
        {
            yield return Path.Combine(cwd, "Content", "Fonts");
        }
    }

    private static bool IsSupportedFontExtension(string extension)
    {
        foreach (string supported in SupportedFontExtensions)
        {
            if (string.Equals(extension, supported, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _atlas.Dispose();
        _fontSystem?.Dispose();
    }
}
