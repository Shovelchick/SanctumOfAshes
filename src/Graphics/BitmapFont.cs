using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Crisp built-in 5x7 bitmap font renderer with drop shadows and text measurement,
/// avoiding MGCB / SpriteFont compilation issues across macOS .NET 11 setups.
/// </summary>
public sealed class BitmapFont
{
    private const int GlyphWidth = 5;
    private const int GlyphHeight = 7;
    private const int GlyphAdvance = 6;
    private const int LineAdvance = 9;

    private readonly Texture2D _pixel;

    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        [' '] = [".....", ".....", ".....", ".....", ".....", ".....", "....."],
        ['!'] = ["..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.."],
        ['%'] = ["##..#", "##.#.", "..#..", ".#...", "#..##", "...##", "....."],
        ['('] = ["...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#."],
        [')'] = [".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..."],
        ['+'] = [".....", "..#..", "..#..", "#####", "..#..", "..#..", "....."],
        [','] = [".....", ".....", ".....", ".....", "..#..", "..#..", ".#..."],
        ['-'] = [".....", ".....", ".....", "#####", ".....", ".....", "....."],
        ['.'] = [".....", ".....", ".....", ".....", ".....", "..#..", "..#.."],
        ['/'] = ["....#", "...#.", "...#.", "..#..", ".#...", ".#...", "#...."],
        [':'] = [".....", "..#..", "..#..", ".....", "..#..", "..#..", "....."],
        ['['] = [".###.", ".#...", ".#...", ".#...", ".#...", ".#...", ".###."],
        [']'] = [".###.", "...#.", "...#.", "...#.", "...#.", "...#.", ".###."],
        ['0'] = [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."],
        ['1'] = ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."],
        ['2'] = [".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####"],
        ['3'] = ["####.", "....#", "....#", ".###.", "....#", "....#", "####."],
        ['4'] = ["#...#", "#...#", "#...#", "#####", "....#", "....#", "....#"],
        ['5'] = ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
        ['6'] = [".###.", "#....", "####.", "#...#", "#...#", "#...#", ".###."],
        ['7'] = ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."],
        ['8'] = [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
        ['9'] = [".###.", "#...#", "#...#", ".####", "....#", "....#", ".###."],
        ['A'] = [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
        ['B'] = ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."],
        ['C'] = [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."],
        ['D'] = ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."],
        ['E'] = ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
        ['F'] = ["#####", "#....", "#....", "####.", "#....", "#....", "#...."],
        ['G'] = [".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###."],
        ['H'] = ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
        ['I'] = [".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###."],
        ['J'] = ["..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.."],
        ['K'] = ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"],
        ['L'] = ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
        ['M'] = ["#...#", "##.##", "#.#.#", "#...#", "#...#", "#...#", "#...#"],
        ['N'] = ["#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#"],
        ['O'] = [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
        ['P'] = ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
        ['Q'] = [".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#"],
        ['R'] = ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
        ['S'] = [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
        ['T'] = ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
        ['U'] = ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
        ['V'] = ["#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."],
        ['W'] = ["#...#", "#...#", "#...#", "#...#", "#.#.#", "##.##", "#...#"],
        ['X'] = ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"],
        ['Y'] = ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."],
        ['Z'] = ["#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"],
        ['|'] = ["..#..", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
        ['\''] = ["..#..", "..#..", ".....", ".....", ".....", ".....", "....."],
    };

    public BitmapFont(Texture2D whitePixel)
    {
        _pixel = whitePixel;
    }

    public Vector2 Measure(string text, float scale = 2f)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Vector2.Zero;
        }

        int maxCols = 0;
        int currentCols = 0;
        int lines = 1;

        foreach (char c in text)
        {
            if (c == '\n')
            {
                maxCols = Math.Max(maxCols, currentCols);
                currentCols = 0;
                lines++;
            }
            else
            {
                currentCols++;
            }
        }
        maxCols = Math.Max(maxCols, currentCols);
        float width = Math.Max(0, maxCols * GlyphAdvance - 1) * scale;
        float height = (lines * LineAdvance - 2) * scale;
        return new Vector2(width, height);
    }

    public void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale = 2f, bool shadow = true)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (shadow)
        {
            DrawRaw(spriteBatch, text, position + new Vector2(scale, scale), new Color(0, 0, 0, (int)(color.A * 0.85f)), scale);
        }
        DrawRaw(spriteBatch, text, position, color, scale);
    }

    public void DrawCentered(SpriteBatch spriteBatch, string text, Vector2 center, Color color, float scale = 2f, bool shadow = true)
    {
        Vector2 size = Measure(text, scale);
        Draw(spriteBatch, text, new Vector2(MathF.Round(center.X - size.X * 0.5f), MathF.Round(center.Y - size.Y * 0.5f)), color, scale, shadow);
    }

    private void DrawRaw(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale)
    {
        int px = Math.Max(1, (int)MathF.Round(scale));
        int cursorX = (int)MathF.Round(position.X);
        int cursorY = (int)MathF.Round(position.Y);
        int startX = cursorX;

        foreach (char raw in text)
        {
            if (raw == '\n')
            {
                cursorX = startX;
                cursorY += LineAdvance * px;
                continue;
            }

            char c = char.ToUpperInvariant(raw);
            if (!Glyphs.TryGetValue(c, out string[]? rows))
            {
                cursorX += GlyphAdvance * px;
                continue;
            }

            for (int r = 0; r < GlyphHeight; r++)
            {
                string row = rows[r];
                for (int col = 0; col < GlyphWidth; col++)
                {
                    if (row[col] == '#')
                    {
                        spriteBatch.Draw(_pixel, new Rectangle(cursorX + col * px, cursorY + r * px, px, px), color);
                    }
                }
            }

            cursorX += GlyphAdvance * px;
        }
    }
}
