using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Builds rich, properly-normaled 3D procedural meshes for characters, gothic architecture,
/// weapons, spells, and loot effects.
/// </summary>
public static class ProceduralMeshFactory
{
    public static MeshData CreateBox(GraphicsDevice device, float width = 1f, float height = 1f, float depth = 1f, float uvScale = 1f)
    {
        float hx = width * 0.5f;
        float hy = height * 0.5f;
        float hz = depth * 0.5f;

        var verts = new List<VertexPositionNormalTexture>(24);
        var indices = new List<int>(36);

        void AddFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, float uMax, float vMax)
        {
            int start = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, normal, new Vector2(0, vMax)));
            verts.Add(new VertexPositionNormalTexture(p1, normal, new Vector2(uMax, vMax)));
            verts.Add(new VertexPositionNormalTexture(p2, normal, new Vector2(uMax, 0)));
            verts.Add(new VertexPositionNormalTexture(p3, normal, new Vector2(0, 0)));
            indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
        }

        AddFace(new(-hx, -hy, hz), new(hx, -hy, hz), new(hx, hy, hz), new(-hx, hy, hz), Vector3.Backward, width * uvScale, height * uvScale);
        AddFace(new(hx, -hy, -hz), new(-hx, -hy, -hz), new(-hx, hy, -hz), new(hx, hy, -hz), Vector3.Forward, width * uvScale, height * uvScale);
        AddFace(new(-hx, -hy, -hz), new(-hx, -hy, hz), new(-hx, hy, hz), new(-hx, hy, -hz), Vector3.Left, depth * uvScale, height * uvScale);
        AddFace(new(hx, -hy, hz), new(hx, -hy, -hz), new(hx, hy, -hz), new(hx, hy, hz), Vector3.Right, depth * uvScale, height * uvScale);
        AddFace(new(-hx, hy, hz), new(hx, hy, hz), new(hx, hy, -hz), new(-hx, hy, -hz), Vector3.Up, width * uvScale, depth * uvScale);
        AddFace(new(-hx, -hy, -hz), new(hx, -hy, -hz), new(hx, -hy, hz), new(-hx, -hy, hz), Vector3.Down, width * uvScale, depth * uvScale);

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateFloorQuad(GraphicsDevice device, float size, float uvRepeat)
    {
        float h = size * 0.5f;
        var verts = new[]
        {
            new VertexPositionNormalTexture(new Vector3(-h, 0f, h), Vector3.Up, new Vector2(0f, uvRepeat)),
            new VertexPositionNormalTexture(new Vector3(h, 0f, h), Vector3.Up, new Vector2(uvRepeat, uvRepeat)),
            new VertexPositionNormalTexture(new Vector3(h, 0f, -h), Vector3.Up, new Vector2(uvRepeat, 0f)),
            new VertexPositionNormalTexture(new Vector3(-h, 0f, -h), Vector3.Up, new Vector2(0f, 0f)),
        };
        int[] indices = [0, 1, 2, 0, 2, 3];
        return new MeshData(device, verts, indices);
    }

    public static MeshData CreateCylinder(GraphicsDevice device, float bottomRadius, float topRadius, float height, int segments = 16, bool capped = true)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        float halfH = height * 0.5f;
        float slope = (bottomRadius - topRadius) / MathF.Max(0.001f, height);

        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float angle = u * MathHelper.TwoPi;
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            var normal = Vector3.Normalize(new Vector3(cos, slope, sin));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * bottomRadius, -halfH, sin * bottomRadius), normal, new Vector2(u * 2f, 1f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * topRadius, halfH, sin * topRadius), normal, new Vector2(u * 2f, 0f)));
        }

        for (int i = 0; i < segments; i++)
        {
            int b0 = i * 2;
            int t0 = b0 + 1;
            int b1 = b0 + 2;
            int t1 = b0 + 3;
            indices.AddRange([b0, b1, t1, b0, t1, t0]);
        }

        if (capped)
        {
            if (topRadius > 0.001f)
            {
                int centerIdx = verts.Count;
                verts.Add(new VertexPositionNormalTexture(new Vector3(0f, halfH, 0f), Vector3.Up, new Vector2(0.5f, 0.5f)));
                int ringStart = verts.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (i / (float)segments) * MathHelper.TwoPi;
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);
                    verts.Add(new VertexPositionNormalTexture(
                        new Vector3(cos * topRadius, halfH, sin * topRadius),
                        Vector3.Up,
                        new Vector2(0.5f + cos * 0.5f, 0.5f + sin * 0.5f)));
                }
                for (int i = 0; i < segments; i++)
                {
                    indices.AddRange([centerIdx, ringStart + i + 1, ringStart + i]);
                }
            }

            if (bottomRadius > 0.001f)
            {
                int centerIdx = verts.Count;
                verts.Add(new VertexPositionNormalTexture(new Vector3(0f, -halfH, 0f), Vector3.Down, new Vector2(0.5f, 0.5f)));
                int ringStart = verts.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (i / (float)segments) * MathHelper.TwoPi;
                    float cos = MathF.Cos(angle);
                    float sin = MathF.Sin(angle);
                    verts.Add(new VertexPositionNormalTexture(
                        new Vector3(cos * bottomRadius, -halfH, sin * bottomRadius),
                        Vector3.Down,
                        new Vector2(0.5f + cos * 0.5f, 0.5f + sin * 0.5f)));
                }
                for (int i = 0; i < segments; i++)
                {
                    indices.AddRange([centerIdx, ringStart + i, ringStart + i + 1]);
                }
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateSphere(GraphicsDevice device, float radius = 0.5f, int slices = 16, int stacks = 12)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        for (int stack = 0; stack <= stacks; stack++)
        {
            float v = stack / (float)stacks;
            float phi = v * MathHelper.Pi;
            float y = MathF.Cos(phi);
            float r = MathF.Sin(phi);

            for (int slice = 0; slice <= slices; slice++)
            {
                float u = slice / (float)slices;
                float theta = u * MathHelper.TwoPi;
                float x = r * MathF.Cos(theta);
                float z = r * MathF.Sin(theta);

                var normal = new Vector3(x, y, z);
                verts.Add(new VertexPositionNormalTexture(normal * radius, normal, new Vector2(u, v)));
            }
        }

        int stride = slices + 1;
        for (int stack = 0; stack < stacks; stack++)
        {
            for (int slice = 0; slice < slices; slice++)
            {
                int a = stack * stride + slice;
                int b = a + stride;
                int c = b + 1;
                int d = a + 1;
                indices.AddRange([a, b, d, d, b, c]);
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateFlatRing(GraphicsDevice device, float innerRadius, float outerRadius, int segments = 32)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float angle = u * MathHelper.TwoPi;
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * innerRadius, 0f, sin * innerRadius), Vector3.Up, new Vector2(u, 0f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * outerRadius, 0f, sin * outerRadius), Vector3.Up, new Vector2(u, 1f)));
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = i * 2;
            int o0 = i0 + 1;
            int i1 = i0 + 2;
            int o1 = i0 + 3;
            indices.AddRange([i0, o0, o1, i0, o1, i1]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateCrescentArc(GraphicsDevice device, float innerRadius, float outerRadius, float arcAngleRadians, int segments = 18)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        float halfArc = arcAngleRadians * 0.5f;

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float angle = -halfArc + t * arcAngleRadians;
            float taper = MathF.Sin(t * MathF.PI);
            float rIn = MathHelper.Lerp(outerRadius, innerRadius, taper);
            float cos = MathF.Cos(angle);
            float sin = MathF.Sin(angle);

            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * rIn, 0f, sin * rIn), Vector3.Up, new Vector2(t, 0f)));
            verts.Add(new VertexPositionNormalTexture(new Vector3(cos * outerRadius, 0.08f * taper, sin * outerRadius), Vector3.Up, new Vector2(t, 1f)));
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = i * 2;
            int o0 = i0 + 1;
            int i1 = i0 + 2;
            int o1 = i0 + 3;
            indices.AddRange([i0, o0, o1, i0, o1, i1]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    public static MeshData CreateCrystalShard(GraphicsDevice device, float radius = 0.25f, float height = 1.2f)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        int sides = 6;
        float midY = height * 0.35f;

        Vector3 top = new(0f, height, 0f);
        Vector3 bottom = Vector3.Zero;

        for (int i = 0; i < sides; i++)
        {
            float a0 = (i / (float)sides) * MathHelper.TwoPi;
            float a1 = ((i + 1) / (float)sides) * MathHelper.TwoPi;

            Vector3 p0 = new(MathF.Cos(a0) * radius, midY, MathF.Sin(a0) * radius);
            Vector3 p1 = new(MathF.Cos(a1) * radius, midY, MathF.Sin(a1) * radius);

            Vector3 nTop = Vector3.Normalize(Vector3.Cross(p1 - top, p0 - top));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(top, nTop, new Vector2(0.5f, 0f)));
            verts.Add(new VertexPositionNormalTexture(p1, nTop, new Vector2(1f, 0.6f)));
            verts.Add(new VertexPositionNormalTexture(p0, nTop, new Vector2(0f, 0.6f)));
            indices.AddRange([s, s + 1, s + 2]);

            Vector3 nBot = Vector3.Normalize(Vector3.Cross(p0 - bottom, p1 - bottom));
            int s2 = verts.Count;
            verts.Add(new VertexPositionNormalTexture(bottom, nBot, new Vector2(0.5f, 1f)));
            verts.Add(new VertexPositionNormalTexture(p0, nBot, new Vector2(0f, 0.6f)));
            verts.Add(new VertexPositionNormalTexture(p1, nBot, new Vector2(1f, 0.6f)));
            indices.AddRange([s2, s2 + 1, s2 + 2]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Sculpted anatomical torso (broad chest, tapered waist, flared hip) using lofted elliptical rings.
    /// Centered vertically from Y = -0.5 to +0.5.
    /// </summary>
    public static MeshData CreateTaperedTorso(GraphicsDevice device, int radialSegments = 16)
    {
        (float y, float rx, float rz)[] profile =
        [
            (-0.50f, 0.28f, 0.22f),
            (-0.36f, 0.36f, 0.26f),
            (-0.14f, 0.31f, 0.23f),
            (0.16f, 0.44f, 0.31f),
            (0.38f, 0.48f, 0.29f),
            (0.50f, 0.24f, 0.20f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0f, pleatFrequency: 0);
    }

    /// <summary>
    /// Smoothly rounded, slightly tapered capsule for armored or muscular limbs.
    /// Runs vertically from Y = -0.5 to +0.5.
    /// </summary>
    public static MeshData CreateLimbCapsule(GraphicsDevice device, float bottomRadius = 0.28f, float topRadius = 0.38f, int radialSegments = 12)
    {
        (float y, float rx, float rz)[] profile =
        [
            (-0.50f, 0.04f, 0.04f),
            (-0.42f, bottomRadius * 0.85f, bottomRadius * 0.85f),
            (-0.24f, bottomRadius, bottomRadius),
            (0.18f, topRadius, topRadius * 0.96f),
            (0.42f, topRadius * 0.82f, topRadius * 0.82f),
            (0.50f, 0.04f, 0.04f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0f, pleatFrequency: 0);
    }

    /// <summary>
    /// Flared medieval robe / battle skirt with organic vertical cloth drapery pleats.
    /// Runs from Y = 0 (hem) to Y = 1 (waist).
    /// </summary>
    public static MeshData CreatePleatedRobe(GraphicsDevice device, float hemRadius = 0.58f, float waistRadius = 0.30f, int radialSegments = 24)
    {
        (float y, float rx, float rz)[] profile =
        [
            (0.00f, hemRadius, hemRadius * 0.96f),
            (0.22f, MathHelper.Lerp(hemRadius, waistRadius, 0.22f), MathHelper.Lerp(hemRadius, waistRadius, 0.22f) * 0.95f),
            (0.52f, MathHelper.Lerp(hemRadius, waistRadius, 0.55f), MathHelper.Lerp(hemRadius, waistRadius, 0.55f) * 0.94f),
            (0.82f, MathHelper.Lerp(hemRadius, waistRadius, 0.85f), MathHelper.Lerp(hemRadius, waistRadius, 0.85f) * 0.92f),
            (1.00f, waistRadius, waistRadius * 0.90f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0.045f, pleatFrequency: 7);
    }

    /// <summary>
    /// Curved domed gothic shoulder pauldron shell.
    /// </summary>
    public static MeshData CreateSculptedPauldron(GraphicsDevice device, int radialSegments = 14)
    {
        (float y, float rx, float rz)[] profile =
        [
            (-0.34f, 0.56f, 0.50f),
            (-0.12f, 0.50f, 0.46f),
            (0.12f, 0.42f, 0.40f),
            (0.32f, 0.24f, 0.24f),
            (0.42f, 0.03f, 0.03f)
        ];

        return BuildLoftedMesh(device, profile, radialSegments, pleatAmplitude: 0f, pleatFrequency: 0);
    }

    /// <summary>
    /// Smoothly sweeping tapered 3D horn curving upward and outward (+X, +Y).
    /// </summary>
    public static MeshData CreateCurvedHorn(GraphicsDevice device, int lengthSteps = 10, int radialSegments = 10)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        for (int i = 0; i <= lengthSteps; i++)
        {
            float t = i / (float)lengthSteps;
            float r = MathHelper.Lerp(0.16f, 0.015f, MathF.Pow(t, 0.85f));
            Vector3 center = new(MathF.Sin(t * 1.35f) * 0.42f, t * 0.78f, -MathF.Pow(t, 2f) * 0.22f);

            float tNext = Math.Min(1f, t + 0.05f);
            Vector3 next = new(MathF.Sin(tNext * 1.35f) * 0.42f, tNext * 0.78f, -MathF.Pow(tNext, 2f) * 0.22f);
            Vector3 tangent = Vector3.Normalize(next - center + new Vector3(0.0001f, 0.01f, 0f));
            Vector3 right = Vector3.Normalize(Vector3.Cross(tangent, Vector3.Forward));
            Vector3 up = Vector3.Normalize(Vector3.Cross(right, tangent));

            for (int j = 0; j <= radialSegments; j++)
            {
                float u = j / (float)radialSegments;
                float a = u * MathHelper.TwoPi;
                Vector3 normal = Vector3.Normalize(right * MathF.Cos(a) + up * MathF.Sin(a));
                verts.Add(new VertexPositionNormalTexture(center + normal * r, normal, new Vector2(u, t)));
            }
        }

        int stride = radialSegments + 1;
        for (int i = 0; i < lengthSteps; i++)
        {
            for (int j = 0; j < radialSegments; j++)
            {
                int a = i * stride + j;
                int b = a + stride;
                int c = b + 1;
                int d = a + 1;
                indices.AddRange([a, b, d, d, b, c]);
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Forged 3D greatsword blade (diamond cross-section tapering to a sharp point along +Y).
    /// Origin at base of blade (Y = 0), tip at Y = 1.85.
    /// </summary>
    public static MeshData CreateGreatswordBlade(GraphicsDevice device)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        (float y, float hw, float ht)[] stations =
        [
            (0.00f, 0.115f, 0.038f),
            (0.35f, 0.105f, 0.036f),
            (1.42f, 0.075f, 0.028f),
            (1.85f, 0.004f, 0.004f)
        ];

        void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float v0, float v1)
        {
            Vector3 n = Vector3.Normalize(Vector3.Cross(p1 - p0, p3 - p0));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, n, new Vector2(0f, v0)));
            verts.Add(new VertexPositionNormalTexture(p1, n, new Vector2(1f, v0)));
            verts.Add(new VertexPositionNormalTexture(p2, n, new Vector2(1f, v1)));
            verts.Add(new VertexPositionNormalTexture(p3, n, new Vector2(0f, v1)));
            indices.AddRange([s, s + 1, s + 2, s, s + 2, s + 3]);
        }

        for (int i = 0; i < stations.Length - 1; i++)
        {
            var a = stations[i];
            var b = stations[i + 1];
            float v0 = a.y / 1.85f;
            float v1 = b.y / 1.85f;

            Vector3 aL = new(-a.hw, a.y, 0f);
            Vector3 aR = new(a.hw, a.y, 0f);
            Vector3 aF = new(0f, a.y, a.ht);
            Vector3 aB = new(0f, a.y, -a.ht);

            Vector3 bL = new(-b.hw, b.y, 0f);
            Vector3 bR = new(b.hw, b.y, 0f);
            Vector3 bF = new(0f, b.y, b.ht);
            Vector3 bB = new(0f, b.y, -b.ht);

            AddQuad(aL, aF, bF, bL, v0, v1);
            AddQuad(aF, aR, bR, bF, v0, v1);
            AddQuad(aR, aB, bB, bR, v0, v1);
            AddQuad(aB, aL, bL, bB, v0, v1);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Sculpted medieval heater / kite shield facing +X (outer convex face along +X).
    /// </summary>
    public static MeshData CreateKiteShield(GraphicsDevice device)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        Vector2[] contour =
        [
            new(0.00f, -0.52f),
            new(-0.26f, -0.14f),
            new(-0.32f, 0.30f),
            new(-0.24f, 0.44f),
            new(0.24f, 0.44f),
            new(0.32f, 0.30f),
            new(0.26f, -0.14f)
        ];

        Vector3 frontCenter = new(0.09f, 0.05f, 0f);
        Vector3 backCenter = new(-0.04f, 0.05f, 0f);

        int nCount = contour.Length;
        for (int i = 0; i < nCount; i++)
        {
            Vector2 c0 = contour[i];
            Vector2 c1 = contour[(i + 1) % nCount];

            Vector3 f0 = new(0.03f, c0.Y, c0.X);
            Vector3 f1 = new(0.03f, c1.Y, c1.X);
            Vector3 b0 = new(-0.04f, c0.Y, c0.X);
            Vector3 b1 = new(-0.04f, c1.Y, c1.X);

            Vector3 nf = Vector3.Normalize(Vector3.Cross(f1 - frontCenter, f0 - frontCenter));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(frontCenter, nf, new Vector2(0.5f, 0.5f)));
            verts.Add(new VertexPositionNormalTexture(f1, nf, new Vector2(0.5f + c1.X, 0.5f - c1.Y)));
            verts.Add(new VertexPositionNormalTexture(f0, nf, new Vector2(0.5f + c0.X, 0.5f - c0.Y)));
            indices.AddRange([s, s + 1, s + 2]);

            Vector3 nb = Vector3.Normalize(Vector3.Cross(b0 - backCenter, b1 - backCenter));
            int sb = verts.Count;
            verts.Add(new VertexPositionNormalTexture(backCenter, nb, new Vector2(0.5f, 0.5f)));
            verts.Add(new VertexPositionNormalTexture(b0, nb, new Vector2(0.5f + c0.X, 0.5f - c0.Y)));
            verts.Add(new VertexPositionNormalTexture(b1, nb, new Vector2(0.5f + c1.X, 0.5f - c1.Y)));
            indices.AddRange([sb, sb + 1, sb + 2]);

            Vector3 nr = Vector3.Normalize(Vector3.Cross(f0 - b0, b1 - b0));
            int sr = verts.Count;
            verts.Add(new VertexPositionNormalTexture(b0, nr, new Vector2(0f, 0f)));
            verts.Add(new VertexPositionNormalTexture(f0, nr, new Vector2(1f, 0f)));
            verts.Add(new VertexPositionNormalTexture(f1, nr, new Vector2(1f, 1f)));
            verts.Add(new VertexPositionNormalTexture(b1, nr, new Vector2(0f, 1f)));
            indices.AddRange([sr, sr + 1, sr + 2, sr, sr + 2, sr + 3]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    /// <summary>
    /// Gothic spiked crown ring for the Crypt Warden Boss.
    /// </summary>
    public static MeshData CreateSpikedCrown(GraphicsDevice device, int spikes = 8)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();
        float rBase = 0.34f;
        float rTop = 0.38f;
        int steps = spikes * 2;

        for (int i = 0; i < steps; i++)
        {
            float a0 = (i / (float)steps) * MathHelper.TwoPi;
            float a1 = ((i + 1) / (float)steps) * MathHelper.TwoPi;
            float h0 = (i % 2 == 0) ? 0.32f : 0.14f;
            float h1 = ((i + 1) % 2 == 0) ? 0.32f : 0.14f;

            Vector3 p0 = new(MathF.Cos(a0) * rBase, 0f, MathF.Sin(a0) * rBase);
            Vector3 p1 = new(MathF.Cos(a1) * rBase, 0f, MathF.Sin(a1) * rBase);
            Vector3 p2 = new(MathF.Cos(a1) * rTop, h1, MathF.Sin(a1) * rTop);
            Vector3 p3 = new(MathF.Cos(a0) * rTop, h0, MathF.Sin(a0) * rTop);

            Vector3 nOut = Vector3.Normalize(new Vector3(MathF.Cos((a0 + a1) * 0.5f), 0.15f, MathF.Sin((a0 + a1) * 0.5f)));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(p0, nOut, new Vector2(0f, 1f)));
            verts.Add(new VertexPositionNormalTexture(p1, nOut, new Vector2(1f, 1f)));
            verts.Add(new VertexPositionNormalTexture(p2, nOut, new Vector2(1f, 0f)));
            verts.Add(new VertexPositionNormalTexture(p3, nOut, new Vector2(0f, 0f)));
            indices.AddRange([s, s + 1, s + 2, s, s + 2, s + 3]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }

    private static MeshData BuildLoftedMesh(
        GraphicsDevice device,
        (float y, float rx, float rz)[] profile,
        int radialSegments,
        float pleatAmplitude,
        int pleatFrequency)
    {
        var verts = new List<VertexPositionNormalTexture>();
        var indices = new List<int>();

        int ringCount = profile.Length;
        for (int r = 0; r < ringCount; r++)
        {
            float v = r / (float)(ringCount - 1);
            var (y, rx, rz) = profile[r];

            int rPrev = Math.Max(0, r - 1);
            int rNext = Math.Min(ringCount - 1, r + 1);
            float dy = MathF.Max(0.001f, profile[rNext].y - profile[rPrev].y);
            float dr = ((profile[rNext].rx + profile[rNext].rz) - (profile[rPrev].rx + profile[rPrev].rz)) * 0.5f;
            float ny = -dr / dy;

            float pleatWeight = 1f - v * 0.8f;

            for (int s = 0; s <= radialSegments; s++)
            {
                float u = s / (float)radialSegments;
                float angle = u * MathHelper.TwoPi;
                float pleat = pleatFrequency > 0 ? MathF.Sin(angle * pleatFrequency) * pleatAmplitude * pleatWeight : 0f;

                float cos = MathF.Cos(angle);
                float sin = MathF.Sin(angle);
                float x = cos * (rx + pleat);
                float z = sin * (rz + pleat);

                Vector3 normal = Vector3.Normalize(new Vector3(cos / MathF.Max(0.05f, rx), ny, sin / MathF.Max(0.05f, rz)));
                verts.Add(new VertexPositionNormalTexture(new Vector3(x, y, z), normal, new Vector2(u * 2f, 1f - v)));
            }
        }

        int stride = radialSegments + 1;
        for (int r = 0; r < ringCount - 1; r++)
        {
            for (int s = 0; s < radialSegments; s++)
            {
                int a = r * stride + s;
                int b = a + stride;
                int c = b + 1;
                int d = a + 1;
                indices.AddRange([a, d, c, a, c, b]);
            }
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }
}
