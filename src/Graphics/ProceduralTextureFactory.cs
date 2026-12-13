using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Generates high-contrast procedural gothic textures at startup (dungeon flagstones,
/// carved stonework, sanctuary rune circle, brushed dark steel, radial shadows/glows).
/// </summary>
public static class ProceduralTextureFactory
{
    public static Texture2D CreateWhitePixel(GraphicsDevice device)
    {
        var tex = new Texture2D(device, 1, 1);
        tex.SetData([Color.White]);
        return tex;
    }

    public static Texture2D CreateDungeonFloor(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        int tiles = 4;
        int tileSize = size / tiles;

        for (int y = 0; y < size; y++)
        {
            int row = y / tileSize;
            int localY = y % tileSize;
            int xShift = (row % 2) * (tileSize / 2);

            for (int x = 0; x < size; x++)
            {
                int sx = (x + xShift) % size;
                int col = sx / tileSize;
                int localX = sx % tileSize;

                float edgeX = Math.Min(localX, tileSize - 1 - localX);
                float edgeY = Math.Min(localY, tileSize - 1 - localY);
                float edge = Math.Min(edgeX, edgeY);

                // Deterministic tile variation
                float tileHash = Hash2D(col + row * 17, row * 31 + 7);
                float noise1 = ValueNoise(x * 0.08f, y * 0.08f);
                float noise2 = ValueNoise(x * 0.24f + 13.7f, y * 0.24f + 5.2f);
                float micro = ValueNoise(x * 0.65f, y * 0.65f);

                float baseTone = 48f + tileHash * 22f + (noise1 - 0.5f) * 20f + (noise2 - 0.5f) * 12f + (micro - 0.5f) * 7f;

                // Subtle beveled stone highlight near top-left of each slab
                if (localX is >= 3 and <= 7 || localY is >= 3 and <= 7)
                {
                    baseTone += 7f;
                }
                if (localX >= tileSize - 7 && localX <= tileSize - 3 || localY >= tileSize - 7 && localY <= tileSize - 3)
                {
                    baseTone -= 8f;
                }

                // Deep dark mortar seam
                float mortar = edge < 3.5f ? edge / 3.5f : 1f;
                float moss = ValueNoise(x * 0.045f + 41f, y * 0.045f + 19f);

                float r = baseTone * (0.94f + tileHash * 0.08f);
                float g = baseTone * 0.96f;
                float b = baseTone * 1.08f;

                // Faint crypt moss in mortar cracks
                if (edge < 7f && moss > 0.58f)
                {
                    float m = (moss - 0.58f) * 1.6f * (1f - edge / 7f);
                    r = MathHelper.Lerp(r, 34f, m);
                    g = MathHelper.Lerp(g, 58f, m);
                    b = MathHelper.Lerp(b, 38f, m);
                }

                r *= MathHelper.Lerp(0.28f, 1f, mortar);
                g *= MathHelper.Lerp(0.28f, 1f, mortar);
                b *= MathHelper.Lerp(0.32f, 1f, mortar);

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateStoneWall(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        int rows = 6;
        int rowH = size / rows;
        int colW = size / 3;

        for (int y = 0; y < size; y++)
        {
            int row = y / rowH;
            int ly = y % rowH;
            int xShift = (row % 2) * (colW / 2);

            for (int x = 0; x < size; x++)
            {
                int sx = (x + xShift) % size;
                int col = sx / colW;
                int lx = sx % colW;

                float edge = Math.Min(Math.Min(lx, colW - 1 - lx), Math.Min(ly, rowH - 1 - ly));
                float mortar = edge < 2.5f ? edge / 2.5f : 1f;
                float h = Hash2D(col * 19 + row, row * 23 + 3);
                float n = ValueNoise(x * 0.14f, y * 0.14f) * 18f + ValueNoise(x * 0.45f, y * 0.45f) * 8f;

                float tone = (60f + h * 24f + n) * MathHelper.Lerp(0.3f, 1f, mortar);
                data[y * size + x] = new Color(
                    (byte)Math.Clamp(tone * 0.96f, 0f, 255f),
                    (byte)Math.Clamp(tone * 0.95f, 0f, 255f),
                    (byte)Math.Clamp(tone * 1.04f, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateSanctuaryRuneDisc(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float angle = MathF.Atan2(dy, dx);

                float stone = 52f + ValueNoise(x * 0.08f, y * 0.08f) * 18f;
                float r = stone * 0.92f;
                float g = stone * 0.90f;
                float b = stone * 1.04f;

                // Concentric carved rings + radial spokes
                float outerRing = MathF.Abs(dist - 0.88f);
                float midRing = MathF.Abs(dist - 0.62f);
                float innerRing = MathF.Abs(dist - 0.30f);

                bool runeBand = dist > 0.64f && dist < 0.85f;
                float runePattern = MathF.Sin(angle * 16f) * MathF.Cos(dist * 34f);
                float spokes = MathF.Abs(MathF.Sin(angle * 4f));

                float glow = 0f;
                if (outerRing < 0.024f) glow = MathF.Max(glow, 1f - outerRing / 0.024f);
                if (midRing < 0.022f) glow = MathF.Max(glow, 1f - midRing / 0.022f);
                if (innerRing < 0.025f) glow = MathF.Max(glow, 1f - innerRing / 0.025f);
                if (runeBand && runePattern > 0.45f) glow = MathF.Max(glow, (runePattern - 0.45f) * 1.4f);
                if (dist > 0.30f && dist < 0.62f && spokes < 0.045f) glow = MathF.Max(glow, 0.7f);

                glow = Math.Clamp(glow, 0f, 1f);
                r = MathHelper.Lerp(r, 235f, glow * 0.85f);
                g = MathHelper.Lerp(g, 165f, glow * 0.82f);
                b = MathHelper.Lerp(b, 72f, glow * 0.75f);

                data[y * size + x] = new Color((byte)r, (byte)g, (byte)b, (byte)255);
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateMetalArmor(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            bool trimBand = y < 14 || y > size - 14;
            for (int x = 0; x < size; x++)
            {
                float hammered = ValueNoise(x * 0.11f, y * 0.11f);
                float streak = ValueNoise(x * 0.05f, y * 0.45f);
                float scratch = ValueNoise(x * 0.62f + y * 0.25f, y * 0.12f);
                float tone = 152f + (hammered - 0.5f) * 34f + (streak - 0.5f) * 42f + (scratch > 0.78f ? 28f : 0f);

                if (trimBand)
                {
                    tone -= 16f;
                    int rx = x % 32 - 16;
                    int ry = (y < 14 ? y : y - (size - 14)) - 7;
                    if (rx * rx + ry * ry < 9)
                    {
                        tone += 48f;
                    }
                }

                byte v = (byte)Math.Clamp(tone, 62f, 248f);
                data[y * size + x] = new Color(v, v, (byte)Math.Clamp(v + 10, 0, 255));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateClothFabric(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float hemFade = y > size - 26 ? 1f - (y - (size - 26)) / 26f * 0.35f : 1f;
            bool goldTrim = y >= size - 24 && y <= size - 18;

            for (int x = 0; x < size; x++)
            {
                float weave = ((x + y) % 2 == 0 ? 1f : -1f) * 6f;
                float fold = MathF.Sin(x * 0.18f + ValueNoise(x * 0.05f, y * 0.05f) * 2f) * 18f;
                float grit = (ValueNoise(x * 0.22f, y * 0.22f) - 0.5f) * 24f;
                float tone = (168f + weave + fold + grit) * hemFade;

                if (goldTrim)
                {
                    data[y * size + x] = new Color(225, 186, 98);
                }
                else
                {
                    byte v = (byte)Math.Clamp(tone, 64f, 235f);
                    data[y * size + x] = new Color(v, (byte)(v * 0.96f), (byte)(v * 0.96f));
                }
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateAgedBone(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float grain = ValueNoise(x * 0.08f, y * 0.36f);
                float mottling = ValueNoise(x * 0.14f + 11f, y * 0.14f + 7f);
                float crack = MathF.Abs(ValueNoise(x * 0.19f + 3f, y * 0.19f + 17f) - 0.5f);

                float tone = 192f + (grain - 0.5f) * 32f + (mottling - 0.5f) * 38f;
                if (crack < 0.022f)
                {
                    tone *= 0.55f;
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(tone * 1.02f, 55f, 245f),
                    (byte)Math.Clamp(tone * 0.97f, 50f, 235f),
                    (byte)Math.Clamp(tone * 0.85f, 45f, 212f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateDemonMagmaSkin(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float scaleNoise = ValueNoise(x * 0.18f, y * 0.18f);
                float ridge = MathF.Abs(ValueNoise(x * 0.09f + 5f, y * 0.09f + 13f) - 0.5f);
                float vein = Math.Clamp(1f - ridge / 0.075f, 0f, 1f);

                float rock = 48f + scaleNoise * 38f;
                float r = MathHelper.Lerp(rock * 1.05f, 255f, vein * vein);
                float g = MathHelper.Lerp(rock * 0.88f, 118f, vein * vein);
                float b = MathHelper.Lerp(rock * 0.96f, 28f, vein * vein);

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateRadialGlow(GraphicsDevice device, int size = 128, float falloff = 2.2f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float alpha = MathF.Pow(Math.Clamp(1f - dist, 0f, 1f), falloff);
                byte a = (byte)(alpha * 255f);
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, a);
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateCircleDisc(GraphicsDevice device, int size = 128, bool ringOnly = false)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half + 0.5f) / half;
                float dy = (y - half + 0.5f) / half;
                float dist = MathF.Sqrt(dx * dx + dy * dy);

                float alpha;
                if (ringOnly)
                {
                    float ringDist = MathF.Abs(dist - 0.88f);
                    alpha = Math.Clamp(1f - ringDist / 0.12f, 0f, 1f);
                }
                else
                {
                    alpha = Math.Clamp((1f - dist) * 16f, 0f, 1f);
                }

                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    private static float Hash2D(int x, int y)
    {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (float)0x7FFFFFFF;
    }

    private static float ValueNoise(float x, float y)
    {
        int x0 = (int)MathF.Floor(x);
        int y0 = (int)MathF.Floor(y);
        float tx = x - x0;
        float ty = y - y0;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);

        float v00 = Hash2D(x0, y0);
        float v10 = Hash2D(x0 + 1, y0);
        float v01 = Hash2D(x0, y0 + 1);
        float v11 = Hash2D(x0 + 1, y0 + 1);

        float a = MathHelper.Lerp(v00, v10, tx);
        float b = MathHelper.Lerp(v01, v11, tx);
        return MathHelper.Lerp(a, b, ty);
    }
}
