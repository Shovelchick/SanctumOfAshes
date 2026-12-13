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

        // Front (+Z)
        AddFace(new(-hx, -hy, hz), new(hx, -hy, hz), new(hx, hy, hz), new(-hx, hy, hz), Vector3.Backward, width * uvScale, height * uvScale);
        // Back (-Z)
        AddFace(new(hx, -hy, -hz), new(-hx, -hy, -hz), new(-hx, hy, -hz), new(hx, hy, -hz), Vector3.Forward, width * uvScale, height * uvScale);
        // Left (-X)
        AddFace(new(-hx, -hy, -hz), new(-hx, -hy, hz), new(-hx, hy, hz), new(-hx, hy, -hz), Vector3.Left, depth * uvScale, height * uvScale);
        // Right (+X)
        AddFace(new(hx, -hy, hz), new(hx, -hy, -hz), new(hx, hy, -hz), new(hx, hy, hz), Vector3.Right, depth * uvScale, height * uvScale);
        // Top (+Y)
        AddFace(new(-hx, hy, hz), new(hx, hy, hz), new(hx, hy, -hz), new(-hx, hy, -hz), Vector3.Up, width * uvScale, depth * uvScale);
        // Bottom (-Y)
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
            float taper = MathF.Sin(t * MathF.PI); // Taper tips to a sharp crescent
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

            // Upper pyramid facet
            Vector3 nTop = Vector3.Normalize(Vector3.Cross(p1 - top, p0 - top));
            int s = verts.Count;
            verts.Add(new VertexPositionNormalTexture(top, nTop, new Vector2(0.5f, 0f)));
            verts.Add(new VertexPositionNormalTexture(p1, nTop, new Vector2(1f, 0.6f)));
            verts.Add(new VertexPositionNormalTexture(p0, nTop, new Vector2(0f, 0.6f)));
            indices.AddRange([s, s + 1, s + 2]);

            // Lower pyramid facet
            Vector3 nBot = Vector3.Normalize(Vector3.Cross(p0 - bottom, p1 - bottom));
            int s2 = verts.Count;
            verts.Add(new VertexPositionNormalTexture(bottom, nBot, new Vector2(0.5f, 1f)));
            verts.Add(new VertexPositionNormalTexture(p0, nBot, new Vector2(0f, 0.6f)));
            verts.Add(new VertexPositionNormalTexture(p1, nBot, new Vector2(1f, 0.6f)));
            indices.AddRange([s2, s2 + 1, s2 + 2]);
        }

        return new MeshData(device, [.. verts], [.. indices]);
    }
}
