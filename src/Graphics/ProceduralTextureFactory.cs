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

    public static Texture2D CreateWildernessFloor(GraphicsDevice device, int size = 512)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float macro = ValueNoise(x * 0.025f, y * 0.025f);
                float mid = ValueNoise(x * 0.085f + 17.3f, y * 0.085f + 9.1f);
                float fine = ValueNoise(x * 0.28f + 3.7f, y * 0.28f + 21.4f);
                float tuft = ValueNoise(x * 0.62f, y * 0.62f);

                // Dark-fantasy moss, weathered moor grass, and muted damp earth
                float mossMix = Math.Clamp((macro * 0.65f + mid * 0.35f - 0.32f) * 1.9f, 0f, 1f);

                float earthR = 64f + (mid - 0.5f) * 20f + (fine - 0.5f) * 12f;
                float earthG = 58f + (mid - 0.5f) * 18f + (fine - 0.5f) * 10f;
                float earthB = 54f + (mid - 0.5f) * 14f + (fine - 0.5f) * 8f;

                float grassR = 46f + (fine - 0.5f) * 16f + (tuft - 0.5f) * 10f;
                float grassG = 66f + (fine - 0.5f) * 20f + (tuft - 0.5f) * 12f;
                float grassB = 48f + (fine - 0.5f) * 12f + (tuft - 0.5f) * 8f;

                float r = MathHelper.Lerp(earthR, grassR, mossMix);
                float g = MathHelper.Lerp(earthG, grassG, mossMix);
                float b = MathHelper.Lerp(earthB, grassB, mossMix);

                // Occasional tiny pale pebbles
                if (tuft > 0.88f && fine > 0.65f)
                {
                    r += 24f;
                    g += 22f;
                    b += 20f;
                }

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    public static Texture2D CreateTimberPlanks(GraphicsDevice device, int size = 256)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        int plankH = size / 8;

        for (int y = 0; y < size; y++)
        {
            int plank = y / plankH;
            int ly = y % plankH;
            float seam = Math.Min(ly, plankH - 1 - ly) < 2 ? 0.42f : 1f;
            float plankTone = Hash2D(plank * 13 + 5, 19) * 26f;

            for (int x = 0; x < size; x++)
            {
                float grain = ValueNoise(x * 0.04f + plank * 7f, y * 0.45f) * 26f;
                float fine = ValueNoise(x * 0.22f, y * 0.75f) * 10f;
                float tone = (92f + plankTone + grain + fine) * seam;

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(tone * 1.12f, 0f, 255f),
                    (byte)Math.Clamp(tone * 0.86f, 0f, 255f),
                    (byte)Math.Clamp(tone * 0.66f, 0f, 255f));
            }
        }

        tex.SetData(data);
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

    public static Texture2D CreateStoneWall(GraphicsDevice device, int size = 512)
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

                // Subtle organic wobble along mortar seams so stones feel hand-dressed
                float seamWobble = (ValueNoise(x * 0.09f + 7.1f, y * 0.09f + 3.4f) - 0.5f) * 3.0f;
                float edgeX = Math.Min(lx, colW - 1 - lx) + seamWobble;
                float edgeY = Math.Min(ly, rowH - 1 - ly) + seamWobble;
                float edge = MathF.Max(0f, MathF.Min(edgeX, edgeY));

                float mortarWidth = size * 0.011f;
                float mortar = edge < mortarWidth ? edge / mortarWidth : 1f;

                float blockToneHash = Hash2D(col * 19 + row * 7, row * 23 + 3);
                float blockWarmth = Hash2D(col * 31 + 11, row * 17 + 19);

                // Multi-octave pitted limestone/granite texture + horizontal chisel marks
                float macro = ValueNoise(x * 0.045f + blockToneHash * 17f, y * 0.045f);
                float mid = ValueNoise(x * 0.14f + 5.2f, y * 0.14f + 13.7f);
                float fine = ValueNoise(x * 0.42f, y * 0.42f);
                float chisel = (ValueNoise(x * 0.06f, y * 0.55f) - 0.5f) * 10f;
                float pit = ValueNoise(x * 0.72f + 19f, y * 0.72f + 7f);

                float tone = 72f
                    + blockToneHash * 34f
                    + (macro - 0.5f) * 26f
                    + (mid - 0.5f) * 18f
                    + (fine - 0.5f) * 11f
                    + chisel;

                // Fine stone pitting & hairline fractures
                if (pit < 0.18f)
                {
                    tone -= (0.18f - pit) * 70f;
                }
                float crackNoise = MathF.Abs(ValueNoise(x * 0.12f + blockToneHash * 21f, y * 0.12f + 9f) - 0.5f);
                if (crackNoise < 0.014f && macro > 0.42f)
                {
                    tone *= 0.64f;
                }

                // Crisp baked directional bevel lighting (top-left catchlight, bottom-right undercut shadow)
                float bevelBand = size * 0.024f;
                if (edge >= mortarWidth && edge < mortarWidth + bevelBand)
                {
                    float bevelT = 1f - (edge - mortarWidth) / bevelBand;
                    bool topOrLeft = ly < rowH / 2 && edgeY <= edgeX || lx < colW / 2 && edgeX < edgeY;
                    tone += topOrLeft ? bevelT * 24f : -bevelT * 26f;
                }

                // Subtle warm/cool mineral variation across individual blocks
                float warmShift = (blockWarmth - 0.5f) * 0.12f;
                float r = tone * (0.97f + warmShift);
                float g = tone * (0.96f + warmShift * 0.4f);
                float b = tone * (1.03f - warmShift * 0.7f);

                // Weathered damp moss & soot creeping near mortar joints
                float mossNoise = ValueNoise(x * 0.038f + 37f, y * 0.038f + 14f);
                if (edge < mortarWidth * 3.2f && mossNoise > 0.62f)
                {
                    float m = (mossNoise - 0.62f) * 1.45f * (1f - edge / (mortarWidth * 3.2f));
                    r = MathHelper.Lerp(r, 38f, m);
                    g = MathHelper.Lerp(g, 60f, m);
                    b = MathHelper.Lerp(b, 40f, m);
                }

                // Deep dark recessed mortar crease
                float mortarShade = MathHelper.Lerp(0.24f, 1f, mortar * mortar);
                r *= mortarShade;
                g *= mortarShade;
                b *= mortarShade;

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f));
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

    public enum SkillIconKind
    {
        Cleave,
        Whirlwind,
        Meteor,
        FrostNova,
        Dash,
        Potion
    }

    /// <summary>
    /// Creates an anti-aliased white rounded rectangle texture suitable for 9-slice panel rendering.
    /// </summary>
    public static Texture2D CreateRoundedRect(GraphicsDevice device, int size = 64, float radius = 14f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;
        float bx = half - radius - 1f;
        float by = half - radius - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = MathF.Abs(x + 0.5f - half) - bx;
                float py = MathF.Abs(y + 0.5f - half) - by;
                float d = MathF.Sqrt(MathF.Max(px, 0f) * MathF.Max(px, 0f) + MathF.Max(py, 0f) * MathF.Max(py, 0f))
                    + MathF.Min(MathF.Max(px, py), 0f) - radius;

                float alpha = Math.Clamp(0.5f - d, 0f, 1f);
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates an anti-aliased white rounded border outline texture suitable for 9-slice rendering.
    /// </summary>
    public static Texture2D CreateRoundedBorder(GraphicsDevice device, int size = 64, float radius = 14f, float thickness = 1.6f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;
        float bx = half - radius - 1f;
        float by = half - radius - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = MathF.Abs(x + 0.5f - half) - bx;
                float py = MathF.Abs(y + 0.5f - half) - by;
                float d = MathF.Sqrt(MathF.Max(px, 0f) * MathF.Max(px, 0f) + MathF.Max(py, 0f) * MathF.Max(py, 0f))
                    + MathF.Min(MathF.Max(px, py), 0f) - radius;

                // Crisp ring sitting right inside the outer edge
                float outer = Math.Clamp(0.5f - d, 0f, 1f);
                float inner = Math.Clamp(0.5f - (-d - thickness), 0f, 1f);
                float alpha = outer * inner;
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a soft SDF drop-shadow texture suitable for 9-slice elevation under floating cards.
    /// </summary>
    public static Texture2D CreateDropShadow(GraphicsDevice device, int size = 64, float radius = 12f, float blur = 12f)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];
        float half = size * 0.5f;
        float inset = blur + 2f;
        float bx = half - inset - radius;
        float by = half - inset - radius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = MathF.Abs(x + 0.5f - half) - bx;
                float py = MathF.Abs(y + 0.5f - half) - by;
                float d = MathF.Sqrt(MathF.Max(px, 0f) * MathF.Max(px, 0f) + MathF.Max(py, 0f) * MathF.Max(py, 0f))
                    + MathF.Min(MathF.Max(px, py), 0f) - radius;

                float t = Math.Clamp(1f - d / blur, 0f, 1f);
                float alpha = t * t * (3f - 2f * t);
                data[y * size + x] = new Color((byte)0, (byte)0, (byte)0, (byte)(alpha * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a smooth vertical 1xN gradient texture for glass sheens, bars, and panel depth.
    /// </summary>
    public static Texture2D CreateVerticalGradient(GraphicsDevice device, int height = 64, Color? top = null, Color? bottom = null)
    {
        Color cTop = top ?? new Color(255, 255, 255, 255);
        Color cBot = bottom ?? new Color(255, 255, 255, 0);
        var tex = new Texture2D(device, 1, height);
        var data = new Color[height];
        for (int y = 0; y < height; y++)
        {
            float t = height > 1 ? y / (float)(height - 1) : 0f;
            data[y] = Color.Lerp(cTop, cBot, t);
        }
        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a modern glass dome overlay with inner rim shading and curved specular crescent.
    /// </summary>
    public static Texture2D CreateGlassOrbOverlay(GraphicsDevice device, int size = 128)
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

                if (dist >= 0.98f)
                {
                    data[y * size + x] = Color.Transparent;
                    continue;
                }

                float edgeMask = Math.Clamp((0.98f - dist) * 24f, 0f, 1f);

                // Curved top-left specular crescent
                float sdx = (dx + 0.28f) / 0.52f;
                float sdy = (dy + 0.42f) / 0.26f;
                float specDist = MathF.Sqrt(sdx * sdx + sdy * sdy);
                float spec = MathF.Pow(Math.Clamp(1f - specDist, 0f, 1f), 2.1f) * 0.58f;

                // Subtle bottom-right bounce rim
                float bdx = (dx - 0.16f) / 0.65f;
                float bdy = (dy - 0.62f) / 0.22f;
                float bounceDist = MathF.Sqrt(bdx * bdx + bdy * bdy);
                float bounce = MathF.Pow(Math.Clamp(1f - bounceDist, 0f, 1f), 2.2f) * 0.16f;

                // Soft inner dark vignette near the rim for 3D curvature
                float vignette = MathF.Pow(Math.Clamp((dist - 0.52f) / 0.46f, 0f, 1f), 2.0f) * 0.62f;

                float highlight = Math.Clamp(spec + bounce, 0f, 1f);
                if (highlight > vignette * 0.45f)
                {
                    float a = Math.Clamp(highlight * edgeMask, 0f, 1f);
                    data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(a * 255f));
                }
                else
                {
                    float a = Math.Clamp(vignette * edgeMask, 0f, 1f);
                    data[y * size + x] = new Color((byte)6, (byte)8, (byte)14, (byte)(a * 255f));
                }
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates a sleek circular radar minimap backdrop with concentric range rings and cardinal ticks.
    /// </summary>
    public static Texture2D CreateRadarFrame(GraphicsDevice device, int size = 192)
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

                if (dist > 1f)
                {
                    data[y * size + x] = Color.Transparent;
                    continue;
                }

                float outerAA = Math.Clamp((1f - dist) * (size * 0.45f), 0f, 1f);

                // Base dark obsidian radar glass with subtle radial depth
                float shade = MathHelper.Lerp(18f, 10f, dist * dist);
                float r = shade * 0.85f;
                float g = shade * 0.95f;
                float b = shade * 1.35f;
                float a = 0.84f;

                // Subtle concentric range rings at 0.35 and 0.68
                float ring1 = Math.Clamp(1f - MathF.Abs(dist - 0.35f) * 85f, 0f, 1f);
                float ring2 = Math.Clamp(1f - MathF.Abs(dist - 0.68f) * 85f, 0f, 1f);
                float grid = MathF.Max(ring1, ring2) * 0.16f;

                // Subtle cardinal crosshairs near outer edge
                bool onAxis = (MathF.Abs(dx) < 0.015f || MathF.Abs(dy) < 0.015f) && dist > 0.82f && dist < 0.94f;
                if (onAxis) grid = MathF.Max(grid, 0.38f);

                // Sleek outer metallic bezel ring
                float bezel = Math.Clamp(1f - MathF.Abs(dist - 0.965f) * 42f, 0f, 1f);
                float innerHighlight = Math.Clamp(1f - MathF.Abs(dist - 0.935f) * 75f, 0f, 1f) * 0.25f;

                r = MathHelper.Lerp(r, 148f, grid);
                g = MathHelper.Lerp(g, 162f, grid);
                b = MathHelper.Lerp(b, 195f, grid);

                if (bezel > 0.01f)
                {
                    // Subtle top-to-bottom metallic sheen on rim
                    float sheen = MathHelper.Lerp(1.18f, 0.72f, (dy + 1f) * 0.5f);
                    r = MathHelper.Lerp(r, 132f * sheen, bezel);
                    g = MathHelper.Lerp(g, 140f * sheen, bezel);
                    b = MathHelper.Lerp(b, 164f * sheen, bezel);
                    a = MathHelper.Lerp(a, 0.96f, bezel);
                }

                r += innerHighlight * 120f;
                g += innerHighlight * 128f;
                b += innerHighlight * 150f;

                data[y * size + x] = new Color(
                    (byte)Math.Clamp(r, 0f, 255f),
                    (byte)Math.Clamp(g, 0f, 255f),
                    (byte)Math.Clamp(b, 0f, 255f),
                    (byte)Math.Clamp(a * outerAA * 255f, 0f, 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    /// <summary>
    /// Creates crisp anti-aliased white SDF skill icons for the modern action bar.
    /// </summary>
    public static Texture2D CreateSkillIcon(GraphicsDevice device, SkillIconKind kind, int size = 64)
    {
        var tex = new Texture2D(device, size, size);
        var data = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Normalized [-1, 1] coordinates
                float u = ((x + 0.5f) / size) * 2f - 1f;
                float v = ((y + 0.5f) / size) * 2f - 1f;
                float alpha = EvaluateSkillIconAlpha(kind, u, v, 2.2f / size);
                data[y * size + x] = new Color((byte)255, (byte)255, (byte)255, (byte)(Math.Clamp(alpha, 0f, 1f) * 255f));
            }
        }

        tex.SetData(data);
        return tex;
    }

    private static float EvaluateSkillIconAlpha(SkillIconKind kind, float u, float v, float aa)
    {
        static float Smooth(float d, float aa) => Math.Clamp(0.5f - d / aa, 0f, 1f);

        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Math.Clamp(Vector2.Dot(pa, ba) / MathF.Max(Vector2.Dot(ba, ba), 1e-6f), 0f, 1f);
            return (pa - ba * h).Length() - r;
        }

        var p = new Vector2(u, v);

        switch (kind)
        {
            case SkillIconKind.Cleave:
            {
                // Sweeping crescent slash + diagonal blade handle
                float outer = (p - new Vector2(0.08f, 0.14f)).Length() - 0.72f;
                float inner = (p - new Vector2(-0.12f, 0.30f)).Length() - 0.62f;
                float crescent = MathF.Max(outer, -inner);
                float clip = -(u * 0.45f - v * 0.88f + 0.18f);
                float slash = MathF.Max(crescent, clip);
                float hilt = Seg(p, new Vector2(-0.56f, 0.56f), new Vector2(-0.18f, 0.18f), 0.065f);
                float guard = Seg(p, new Vector2(-0.44f, 0.24f), new Vector2(-0.20f, 0.48f), 0.045f);
                return Smooth(MathF.Min(slash, MathF.Min(hilt, guard)), aa);
            }

            case SkillIconKind.Whirlwind:
            {
                // Dual swirling vortex arcs around a core
                float r = p.Length();
                float ang = MathF.Atan2(v, u);
                float d = 1f;
                for (int arm = 0; arm < 2; arm++)
                {
                    float baseAng = ang + arm * MathF.PI;
                    float spiralR = 0.20f + (((baseAng + MathF.PI * 2f) % (MathF.PI * 2f)) / (MathF.PI * 2f)) * 0.56f;
                    float ring = MathF.Abs(r - spiralR) - 0.068f;
                    if (r > 0.14f && r < 0.78f)
                    {
                        d = MathF.Min(d, ring);
                    }
                }
                float core = r - 0.15f;
                return Smooth(MathF.Min(d, core), aa);
            }

            case SkillIconKind.Meteor:
            {
                // Blazing comet head at bottom-left + 3 diagonal fiery tail streaks toward top-right
                float core = (p - new Vector2(-0.22f, 0.24f)).Length() - 0.30f;
                float tail1 = Seg(p, new Vector2(-0.12f, 0.14f), new Vector2(0.58f, -0.56f), 0.085f);
                float tail2 = Seg(p, new Vector2(-0.34f, -0.02f), new Vector2(0.28f, -0.64f), 0.055f);
                float tail3 = Seg(p, new Vector2(0.06f, 0.36f), new Vector2(0.64f, -0.22f), 0.055f);
                return Smooth(MathF.Min(MathF.Min(core, tail1), MathF.Min(tail2, tail3)), aa);
            }

            case SkillIconKind.FrostNova:
            {
                // 6-point crystalline snowflake star
                float d = 1f;
                for (int i = 0; i < 3; i++)
                {
                    float a = i * (MathF.PI / 3f) + MathF.PI / 6f;
                    Vector2 dir = new(MathF.Cos(a), MathF.Sin(a));
                    Vector2 perp = new(-dir.Y, dir.X);
                    d = MathF.Min(d, Seg(p, -dir * 0.68f, dir * 0.68f, 0.055f));
                    // Crystal barbs near tips
                    foreach (float sign in new[] { -1f, 1f })
                    {
                        Vector2 tip = dir * (0.42f * sign);
                        d = MathF.Min(d, Seg(p, tip, tip + (dir * sign + perp * 0.85f) * 0.18f, 0.042f));
                        d = MathF.Min(d, Seg(p, tip, tip + (dir * sign - perp * 0.85f) * 0.18f, 0.042f));
                    }
                }
                float hexCore = p.Length() - 0.16f;
                return Smooth(MathF.Min(d, hexCore), aa);
            }

            case SkillIconKind.Dash:
            {
                // Double forward motion chevrons + trailing speed line
                float c1Top = Seg(p, new Vector2(-0.08f, -0.44f), new Vector2(0.38f, 0f), 0.075f);
                float c1Bot = Seg(p, new Vector2(-0.08f, 0.44f), new Vector2(0.38f, 0f), 0.075f);
                float c2Top = Seg(p, new Vector2(-0.48f, -0.36f), new Vector2(-0.08f, 0f), 0.062f);
                float c2Bot = Seg(p, new Vector2(-0.48f, 0.36f), new Vector2(-0.08f, 0f), 0.062f);
                float streak = Seg(p, new Vector2(-0.68f, 0f), new Vector2(-0.24f, 0f), 0.045f);
                return Smooth(MathF.Min(MathF.Min(c1Top, c1Bot), MathF.Min(MathF.Min(c2Top, c2Bot), streak)), aa);
            }

            case SkillIconKind.Potion:
            {
                // Rounded ruby flask body + neck + rim + cork
                float bulb = (p - new Vector2(0f, 0.22f)).Length() - 0.42f;
                float neck = Seg(p, new Vector2(0f, -0.18f), new Vector2(0f, -0.44f), 0.13f);
                float lip = Seg(p, new Vector2(-0.18f, -0.46f), new Vector2(0.18f, -0.46f), 0.055f);
                float cork = Seg(p, new Vector2(0f, -0.58f), new Vector2(0f, -0.62f), 0.095f);
                float flask = MathF.Min(MathF.Min(bulb, neck), MathF.Min(lip, cork));
                // Small crescent shine cutout inside bulb for glass readability
                float shine = (p - new Vector2(-0.16f, 0.16f)).Length() - 0.08f;
                return Smooth(MathF.Max(flask, -shine), aa);
            }

            default:
                return 0f;
        }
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
