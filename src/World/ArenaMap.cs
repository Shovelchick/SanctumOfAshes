using Microsoft.Xna.Framework;
using SanctumOfAshes.Core;

namespace SanctumOfAshes.World;

public readonly record struct PillarProp(Vector3 Position, float Radius, float Height, bool Broken);
public readonly record struct BrazierProp(Vector3 Position, float Radius);
public readonly record struct WallSegment(Vector3 Center, Vector3 Size);
public readonly record struct CratesProp(Vector3 Position, float Yaw, float Scale);

/// <summary>
/// Defines the 3D ruined cathedral courtyard layout, static architecture, braziers,
/// ground elevation (central raised sanctuary), and circle-vs-world collision resolution.
/// </summary>
public sealed class ArenaMap
{
    public float HalfSize => GameConfig.ArenaHalfSize;
    public IReadOnlyList<PillarProp> Pillars => _pillars;
    public IReadOnlyList<BrazierProp> Braziers => _braziers;
    public IReadOnlyList<WallSegment> Walls => _walls;
    public IReadOnlyList<CratesProp> Props => _props;
    public IReadOnlyList<Vector3> SpawnPoints => _spawnPoints;

    private readonly List<PillarProp> _pillars = [];
    private readonly List<BrazierProp> _braziers = [];
    private readonly List<WallSegment> _walls = [];
    private readonly List<CratesProp> _props = [];
    private readonly List<Vector3> _spawnPoints = [];

    public ArenaMap()
    {
        BuildLayout();
    }

    private void BuildLayout()
    {
        // Inner ring of gothic pillars framing the central sanctuary
        float innerRing = 11.2f;
        for (int i = 0; i < 8; i++)
        {
            float angle = MathHelper.ToRadians(i * 45f + 22.5f);
            bool broken = i % 3 == 1;
            var pos = new Vector3(MathF.Cos(angle) * innerRing, 0f, MathF.Sin(angle) * innerRing);
            _pillars.Add(new PillarProp(pos, 1.05f, broken ? 3.2f : 6.6f, broken));
        }

        // Outer ring of weathered cathedral columns
        float outerRing = 21.5f;
        for (int i = 0; i < 8; i++)
        {
            float angle = MathHelper.ToRadians(i * 45f);
            bool broken = i % 2 == 0;
            var pos = new Vector3(MathF.Cos(angle) * outerRing, 0f, MathF.Sin(angle) * outerRing);
            _pillars.Add(new PillarProp(pos, 1.25f, broken ? 3.6f : 7.8f, broken));
        }

        // Flaming iron braziers around the central dais and cardinal gates
        for (int i = 0; i < 4; i++)
        {
            float angle = MathHelper.ToRadians(i * 90f + 45f);
            _braziers.Add(new BrazierProp(new Vector3(MathF.Cos(angle) * 6.5f, GameConfig.SanctuaryHeight, MathF.Sin(angle) * 6.5f), 0.72f));
        }

        for (int i = 0; i < 4; i++)
        {
            float angle = MathHelper.ToRadians(i * 90f);
            _braziers.Add(new BrazierProp(new Vector3(MathF.Cos(angle) * 16.2f, 0f, MathF.Sin(angle) * 16.2f), 0.78f));
        }

        // Perimeter stone fortress walls with buttress rhythm
        float wallDist = HalfSize + 0.8f;
        float wallLen = HalfSize * 2f + 2.6f;
        _walls.Add(new WallSegment(new Vector3(0f, 2.6f, -wallDist), new Vector3(wallLen, 5.2f, 1.8f)));
        _walls.Add(new WallSegment(new Vector3(0f, 2.6f, wallDist), new Vector3(wallLen, 5.2f, 1.8f)));
        _walls.Add(new WallSegment(new Vector3(-wallDist, 2.6f, 0f), new Vector3(1.8f, 5.2f, wallLen)));
        _walls.Add(new WallSegment(new Vector3(wallDist, 2.6f, 0f), new Vector3(1.8f, 5.2f, wallLen)));

        // Stone tombstones / crypt sarcophagi clusters for visual storytelling
        _props.Add(new CratesProp(new Vector3(-15f, 0f, -13f), 0.35f, 1.1f));
        _props.Add(new CratesProp(new Vector3(14.5f, 0f, -15.5f), -0.45f, 1.0f));
        _props.Add(new CratesProp(new Vector3(-16.5f, 0f, 14f), 0.75f, 1.15f));
        _props.Add(new CratesProp(new Vector3(15.5f, 0f, 15f), -0.25f, 1.05f));

        // Enemy spawn alcoves around outer courtyard
        for (int i = 0; i < 12; i++)
        {
            float angle = MathHelper.ToRadians(i * 30f + 15f);
            float dist = 24.5f;
            _spawnPoints.Add(new Vector3(MathF.Cos(angle) * dist, 0f, MathF.Sin(angle) * dist));
        }
    }

    public float GetGroundHeight(float x, float z)
    {
        float distSq = x * x + z * z;
        float outerR = GameConfig.SanctuaryRadius + 1.1f;
        float innerR = GameConfig.SanctuaryRadius - 0.3f;
        if (distSq <= innerR * innerR)
        {
            return GameConfig.SanctuaryHeight;
        }
        if (distSq >= outerR * outerR)
        {
            return 0f;
        }
        float dist = MathF.Sqrt(distSq);
        float t = 1f - Math.Clamp((dist - innerR) / (outerR - innerR), 0f, 1f);
        return t * GameConfig.SanctuaryHeight;
    }

    public Vector3 ResolveWorldCollision(Vector3 pos, float entityRadius)
    {
        float limit = HalfSize - entityRadius - 0.35f;
        pos.X = Math.Clamp(pos.X, -limit, limit);
        pos.Z = Math.Clamp(pos.Z, -limit, limit);

        foreach (var pillar in _pillars)
        {
            pos = PushOutCircle(pos, entityRadius, pillar.Position, pillar.Radius);
        }

        foreach (var brazier in _braziers)
        {
            pos = PushOutCircle(pos, entityRadius, brazier.Position, brazier.Radius);
        }

        foreach (var prop in _props)
        {
            pos = PushOutCircle(pos, entityRadius, prop.Position, 1.05f * prop.Scale);
        }

        pos.Y = GetGroundHeight(pos.X, pos.Z);
        return pos;
    }

    public bool IsBlocked(Vector3 pos, float radius)
    {
        float limit = HalfSize - radius - 0.35f;
        if (MathF.Abs(pos.X) > limit || MathF.Abs(pos.Z) > limit)
        {
            return true;
        }

        foreach (var pillar in _pillars)
        {
            float minDist = radius + pillar.Radius;
            float dx = pos.X - pillar.Position.X;
            float dz = pos.Z - pillar.Position.Z;
            if (dx * dx + dz * dz < minDist * minDist)
            {
                return true;
            }
        }
        return false;
    }

    private static Vector3 PushOutCircle(Vector3 pos, float radius, Vector3 obstaclePos, float obstacleRadius)
    {
        float dx = pos.X - obstaclePos.X;
        float dz = pos.Z - obstaclePos.Z;
        float minDist = radius + obstacleRadius;
        float distSq = dx * dx + dz * dz;

        if (distSq < minDist * minDist)
        {
            float dist = MathF.Sqrt(distSq);
            if (dist < 0.0001f)
            {
                pos.X += minDist;
            }
            else
            {
                float push = minDist - dist;
                pos.X += (dx / dist) * push;
                pos.Z += (dz / dist) * push;
            }
        }
        return pos;
    }
}
