using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshes.Core;
using SanctumOfAshes.Gameplay;
using SanctumOfAshes.World;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Full 3D renderer for the gothic cathedral arena, articulated hero and enemies,
/// flickering brazier lighting, atmospheric fog, telegraphs, spells, and Diablo-style loot beams.
/// </summary>
public sealed class WorldRenderer : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _litEffect;
    private readonly BasicEffect _unlitEffect;

    // Reusable 3D procedural meshes
    private readonly MeshData _floorMesh;
    private readonly MeshData _boxMesh;
    private readonly MeshData _cylinderMesh;
    private readonly MeshData _coneMesh;
    private readonly MeshData _sphereMesh;
    private readonly MeshData _ringMesh;
    private readonly MeshData _slashMesh;
    private readonly MeshData _crystalMesh;
    private readonly MeshData _sanctuaryDiscMesh;
    private readonly MeshData _beamCylinderMesh;
    private readonly MeshData _quadDiscMesh;

    // Procedural textures
    private readonly Texture2D _whiteTex;
    private readonly Texture2D _floorTex;
    private readonly Texture2D _wallTex;
    private readonly Texture2D _runeTex;
    private readonly Texture2D _metalTex;
    private readonly Texture2D _radialGlowTex;

    public WorldRenderer(GraphicsDevice device)
    {
        _device = device;

        _whiteTex = ProceduralTextureFactory.CreateWhitePixel(device);
        _floorTex = ProceduralTextureFactory.CreateDungeonFloor(device, 512);
        _wallTex = ProceduralTextureFactory.CreateStoneWall(device, 256);
        _runeTex = ProceduralTextureFactory.CreateSanctuaryRuneDisc(device, 512);
        _metalTex = ProceduralTextureFactory.CreateMetalArmor(device, 128);
        _radialGlowTex = ProceduralTextureFactory.CreateRadialGlow(device, 128, 2.0f);

        _floorMesh = ProceduralMeshFactory.CreateFloorQuad(device, GameConfig.ArenaHalfSize * 2f + 8f, 12f);
        _boxMesh = ProceduralMeshFactory.CreateBox(device, 1f, 1f, 1f);
        _cylinderMesh = ProceduralMeshFactory.CreateCylinder(device, 0.5f, 0.5f, 1f, 16, true);
        _coneMesh = ProceduralMeshFactory.CreateCylinder(device, 0.5f, 0.08f, 1f, 14, true);
        _sphereMesh = ProceduralMeshFactory.CreateSphere(device, 0.5f, 14, 10);
        _ringMesh = ProceduralMeshFactory.CreateFlatRing(device, 0.86f, 1.0f, 36);
        _slashMesh = ProceduralMeshFactory.CreateCrescentArc(device, 0.38f, 1.0f, MathHelper.ToRadians(145f), 20);
        _crystalMesh = ProceduralMeshFactory.CreateCrystalShard(device, 0.28f, 1.25f);
        _sanctuaryDiscMesh = ProceduralMeshFactory.CreateCylinder(device, GameConfig.SanctuaryRadius + 0.5f, GameConfig.SanctuaryRadius, GameConfig.SanctuaryHeight, 32, true);
        _beamCylinderMesh = ProceduralMeshFactory.CreateCylinder(device, 0.24f, 0.06f, 1f, 14, false);
        _quadDiscMesh = ProceduralMeshFactory.CreateFloorQuad(device, 2f, 1f);

        _litEffect = new BasicEffect(device)
        {
            LightingEnabled = true,
            TextureEnabled = true,
            PreferPerPixelLighting = true,
            FogEnabled = true,
            FogStart = 28f,
            FogEnd = 68f,
            FogColor = GameConfig.FogColor.ToVector3()
        };

        _unlitEffect = new BasicEffect(device)
        {
            LightingEnabled = false,
            TextureEnabled = true,
            FogEnabled = true,
            FogStart = 32f,
            FogEnd = 74f,
            FogColor = GameConfig.FogColor.ToVector3()
        };
    }

    public void DrawWorld(IsometricCamera camera, ArenaMap map, CombatSystem combat, float totalTime)
    {
        ConfigureLighting(camera, totalTime);

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;
        _device.SamplerStates[0] = SamplerState.AnisotropicWrap;

        // 1. Opaque 3D Architecture
        DrawArena(map, totalTime);

        // 2. Opaque 3D Characters, Monsters, Loot Models, Meteors
        DrawHero(combat, totalTime);
        foreach (var enemy in combat.Enemies)
        {
            DrawEnemy(enemy, enemy == combat.HoveredEnemy, totalTime);
        }
        DrawLootModels(combat, totalTime);
        DrawHealthGlobes(combat, totalTime);
        DrawMeteors(combat, totalTime);

        // 3. Soft Grounded Shadows & Telegraphs (Alpha Blended, No Depth Write)
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearClamp;

        DrawGroundedShadows(map, combat);
        DrawTelegraphsAndRipples(combat, map, totalTime);

        // 4. Additive Emissive VFX (Brazier Flames, Light Pools, Slash Arcs, Frost Nova, Loot Beams, Particles)
        _device.BlendState = BlendState.Additive;
        DrawBrazierFlamesAndPools(map, totalTime);
        DrawHeroAuraAndSelection(combat, totalTime);
        DrawCombatEffects(combat, totalTime);
        DrawLootBeams(combat, totalTime);
        DrawParticles(combat);

        // Restore defaults for 2D SpriteBatch HUD
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;
    }

    private void ConfigureLighting(IsometricCamera camera, float totalTime)
    {
        float flicker = 0.92f + MathF.Sin(totalTime * 11.3f) * 0.05f + MathF.Sin(totalTime * 19.7f) * 0.03f;

        _litEffect.View = camera.View;
        _litEffect.Projection = camera.Projection;
        _litEffect.AmbientLightColor = GameConfig.AmbientLightColor.ToVector3();

        // Key light: warm gothic torchlight from upper front-left
        _litEffect.DirectionalLight0.Enabled = true;
        _litEffect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-0.55f, -0.82f, -0.42f));
        _litEffect.DirectionalLight0.DiffuseColor = new Vector3(1.02f, 0.78f, 0.56f) * flicker;
        _litEffect.DirectionalLight0.SpecularColor = new Vector3(0.75f, 0.60f, 0.45f) * flicker;

        // Rim light: cool moonlit blue-violet from behind
        _litEffect.DirectionalLight1.Enabled = true;
        _litEffect.DirectionalLight1.Direction = Vector3.Normalize(new Vector3(0.62f, -0.45f, 0.64f));
        _litEffect.DirectionalLight1.DiffuseColor = new Vector3(0.32f, 0.44f, 0.78f);
        _litEffect.DirectionalLight1.SpecularColor = new Vector3(0.35f, 0.48f, 0.85f);

        // Subtle warm bounce from below
        _litEffect.DirectionalLight2.Enabled = true;
        _litEffect.DirectionalLight2.Direction = Vector3.Normalize(new Vector3(0.1f, 0.95f, -0.25f));
        _litEffect.DirectionalLight2.DiffuseColor = new Vector3(0.18f, 0.12f, 0.14f);
        _litEffect.DirectionalLight2.SpecularColor = Vector3.Zero;

        _unlitEffect.View = camera.View;
        _unlitEffect.Projection = camera.Projection;
    }

    private void DrawArena(ArenaMap map, float totalTime)
    {
        // Main flagstone courtyard floor
        DrawLit(_floorMesh, Matrix.Identity, _floorTex, new Color(215, 215, 225), specularPower: 18f);

        // Raised central sanctuary dais + glowing carved rune top
        float daisY = GameConfig.SanctuaryHeight * 0.5f;
        DrawLit(_sanctuaryDiscMesh, Matrix.CreateTranslation(0f, daisY, 0f), _wallTex, new Color(175, 172, 188), specularPower: 22f);

        float runePulse = 0.78f + MathF.Sin(totalTime * 2.2f) * 0.18f;
        DrawLit(
            _quadDiscMesh,
            Matrix.CreateScale(GameConfig.SanctuaryRadius * 0.96f, 1f, GameConfig.SanctuaryRadius * 0.96f)
            * Matrix.CreateTranslation(0f, GameConfig.SanctuaryHeight + 0.02f, 0f),
            _runeTex,
            Color.White,
            emissive: new Vector3(0.28f, 0.18f, 0.06f) * runePulse,
            specularPower: 32f);

        // Perimeter fortress walls + gothic crenellations
        foreach (var wall in map.Walls)
        {
            Matrix world = Matrix.CreateScale(wall.Size) * Matrix.CreateTranslation(wall.Center);
            DrawLit(_boxMesh, world, _wallTex, new Color(165, 165, 182), specularPower: 14f);
        }

        // Pillars (pedestal + fluted column + capital or jagged broken top)
        foreach (var p in map.Pillars)
        {
            // Plinth base
            DrawLit(_boxMesh,
                Matrix.CreateScale(p.Radius * 2.15f, 0.7f, p.Radius * 2.15f) * Matrix.CreateTranslation(p.Position + Vector3.Up * 0.35f),
                _wallTex, new Color(158, 156, 172));

            // Column shaft
            DrawLit(_cylinderMesh,
                Matrix.CreateScale(p.Radius * 1.65f, p.Height, p.Radius * 1.65f) * Matrix.CreateTranslation(p.Position + Vector3.Up * (p.Height * 0.5f)),
                _wallTex, new Color(184, 182, 198), specularPower: 24f);

            if (!p.Broken)
            {
                // Ornate gothic capital
                DrawLit(_boxMesh,
                    Matrix.CreateScale(p.Radius * 2.25f, 0.65f, p.Radius * 2.25f) * Matrix.CreateTranslation(p.Position + Vector3.Up * (p.Height + 0.25f)),
                    _wallTex, new Color(172, 170, 188));
            }
            else
            {
                // Fallen rubble chunk next to broken column
                DrawLit(_boxMesh,
                    Matrix.CreateScale(0.95f, 0.62f, 0.85f)
                    * Matrix.CreateRotationY(0.6f)
                    * Matrix.CreateRotationZ(0.22f)
                    * Matrix.CreateTranslation(p.Position + new Vector3(p.Radius * 1.15f, 0.28f, p.Radius * 0.4f)),
                    _wallTex, new Color(148, 146, 162));
            }
        }

        // Iron Braziers
        foreach (var b in map.Braziers)
        {
            // Pedestal
            DrawLit(_cylinderMesh,
                Matrix.CreateScale(0.95f, 1.05f, 0.95f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 0.52f),
                _metalTex, new Color(68, 66, 76), specularPower: 48f);

            // Iron fire bowl
            DrawLit(_cylinderMesh,
                Matrix.CreateScale(1.38f, 0.42f, 1.38f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.18f),
                _metalTex, new Color(54, 50, 58), specularPower: 52f);

            // Glowing coal bed
            DrawLit(_sphereMesh,
                Matrix.CreateScale(0.95f, 0.35f, 0.95f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.36f),
                _whiteTex, new Color(255, 115, 36), emissive: new Vector3(0.9f, 0.36f, 0.08f));
        }

        // Stone Crypt Sarcophagi
        foreach (var prop in map.Props)
        {
            Matrix baseRot = Matrix.CreateRotationY(prop.Yaw);
            Vector3 p = prop.Position;
            DrawLit(_boxMesh,
                Matrix.CreateScale(2.1f * prop.Scale, 0.95f * prop.Scale, 1.15f * prop.Scale) * baseRot * Matrix.CreateTranslation(p + Vector3.Up * (0.48f * prop.Scale)),
                _wallTex, new Color(138, 140, 155));
            DrawLit(_boxMesh,
                Matrix.CreateScale(2.25f * prop.Scale, 0.24f * prop.Scale, 1.28f * prop.Scale) * baseRot * Matrix.CreateTranslation(p + Vector3.Up * (1.02f * prop.Scale)),
                _wallTex, new Color(162, 164, 178));
        }
    }

    private void DrawHero(CombatSystem combat, float totalTime)
    {
        var p = combat.Player;
        float yaw = p.IsWhirlwinding ? p.WhirlwindAngle : p.FacingYaw;
        float speed = p.Velocity.Length();
        float walkBob = speed > 0.3f ? MathF.Abs(MathF.Sin(p.WalkCycle)) * 0.10f : MathF.Sin(totalTime * 2.5f) * 0.03f;
        float legSwing = speed > 0.3f ? MathF.Sin(p.WalkCycle) * 0.52f : 0f;

        Matrix root = Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(p.Position + Vector3.Up * walkBob);

        bool hitFlash = p.HitFlashTimer > 0f;
        Color steel = hitFlash ? new Color(255, 120, 120) : new Color(152, 162, 182);
        Color darkSteel = hitFlash ? new Color(255, 95, 95) : new Color(78, 84, 102);
        Color crimson = hitFlash ? Color.White : new Color(158, 28, 36);
        Color goldTrim = new(218, 176, 86);
        Color weaponGlow = combat.GetWeaponGlowColor();
        Vector3 hitEmissive = hitFlash ? new Vector3(0.55f, 0.1f, 0.1f) : Vector3.Zero;

        // Animated armored legs
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.28f, 0.72f, 0.30f) * Matrix.CreateRotationX(legSwing) * Matrix.CreateTranslation(-0.20f, 0.38f, 0f) * root,
            _metalTex, darkSteel, hitEmissive, 48f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.28f, 0.72f, 0.30f) * Matrix.CreateRotationX(-legSwing) * Matrix.CreateTranslation(0.20f, 0.38f, 0f) * root,
            _metalTex, darkSteel, hitEmissive, 48f);

        // Torso cuirass
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.76f, 0.84f, 0.46f) * Matrix.CreateTranslation(0f, 1.12f, 0f) * root,
            _metalTex, steel, hitEmissive, 64f);

        // Glowing chest rune crest
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.22f, 0.28f, 0.08f) * Matrix.CreateTranslation(0f, 1.16f, 0.24f) * root,
            _whiteTex, goldTrim, new Vector3(0.55f, 0.42f, 0.14f));

        // Layered gothic pauldrons
        DrawLit(_sphereMesh,
            Matrix.CreateScale(0.46f, 0.40f, 0.46f) * Matrix.CreateTranslation(-0.50f, 1.44f, 0f) * root,
            _metalTex, steel, hitEmissive, 72f);
        DrawLit(_sphereMesh,
            Matrix.CreateScale(0.46f, 0.40f, 0.46f) * Matrix.CreateTranslation(0.50f, 1.44f, 0f) * root,
            _metalTex, steel, hitEmissive, 72f);

        // Helmet + glowing visor slit + crest
        DrawLit(_sphereMesh,
            Matrix.CreateScale(0.48f, 0.52f, 0.50f) * Matrix.CreateTranslation(0f, 1.80f, 0.02f) * root,
            _metalTex, steel, hitEmissive, 70f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.32f, 0.08f, 0.14f) * Matrix.CreateTranslation(0f, 1.80f, 0.22f) * root,
            _whiteTex, new Color(120, 230, 255), new Vector3(0.35f, 0.78f, 0.95f));

        // Flowing crimson cape (sways with movement)
        float capeSway = 0.24f + (speed > 0.3f ? 0.22f + MathF.Sin(p.WalkCycle * 1.2f) * 0.10f : MathF.Sin(totalTime * 3f) * 0.04f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.68f, 1.12f, 0.08f) * Matrix.CreateRotationX(-capeSway) * Matrix.CreateTranslation(0f, 0.94f, -0.34f) * root,
            _whiteTex, crimson, hitEmissive, 12f);

        // Left arm + Kite Shield
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.24f, 0.62f, 0.24f) * Matrix.CreateTranslation(-0.52f, 1.08f, 0.14f) * root,
            _metalTex, darkSteel, hitEmissive, 48f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.12f, 0.86f, 0.64f) * Matrix.CreateRotationY(0.35f) * Matrix.CreateTranslation(-0.68f, 1.06f, 0.28f) * root,
            _metalTex, new Color(112, 118, 138), hitEmissive, 64f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.14f, 0.56f, 0.12f) * Matrix.CreateRotationY(0.35f) * Matrix.CreateTranslation(-0.70f, 1.08f, 0.28f) * root,
            _whiteTex, goldTrim, new Vector3(0.25f, 0.18f, 0.05f));

        // Right arm + Runic Greatsword (animated swing & whirlwind)
        float swingProgress = p.SwingTimer > 0f ? 1f - (p.SwingTimer / MathF.Max(0.01f, p.SwingDuration)) : 0f;
        float armPitch = p.IsWhirlwinding
            ? 1.45f
            : p.SwingTimer > 0f
                ? MathHelper.Lerp(-1.1f, 1.4f, swingProgress)
                : 0.32f;
        float armYaw = p.IsWhirlwinding
            ? 0.2f
            : p.SwingTimer > 0f
                ? (p.SwingCombo == 0 ? MathHelper.Lerp(-1.2f, 1.25f, swingProgress) : MathHelper.Lerp(1.25f, -1.2f, swingProgress))
                : -0.18f;

        Matrix weaponPivot = Matrix.CreateRotationX(armPitch)
            * Matrix.CreateRotationY(armYaw)
            * Matrix.CreateTranslation(0.54f, 1.24f, 0.18f)
            * root;

        // Hilt + crossguard + glowing blade
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.10f, 0.42f, 0.10f) * Matrix.CreateTranslation(0f, 0.12f, 0f) * weaponPivot,
            _metalTex, goldTrim, specularPower: 60f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.56f, 0.10f, 0.12f) * Matrix.CreateTranslation(0f, 0.34f, 0f) * weaponPivot,
            _metalTex, goldTrim, specularPower: 64f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.16f, 1.75f, 0.06f) * Matrix.CreateTranslation(0f, 1.24f, 0f) * weaponPivot,
            _metalTex, weaponGlow, weaponGlow.ToVector3() * 0.42f, 88f);
    }

    private void DrawEnemy(EnemyEntity e, bool isHovered, float totalTime)
    {
        float deathProgress = e.IsDead ? 1f - Math.Clamp(e.DeathTimer / 0.45f, 0f, 1f) : 0f;
        float riseOffset = e.SpawnRiseTimer > 0f ? -(e.SpawnRiseTimer / 0.45f) * 1.4f : 0f;
        float bob = !e.IsDead ? MathF.Abs(MathF.Sin(e.WalkCycle)) * 0.08f * e.Scale : 0f;

        Matrix deathTilt = e.IsDead ? Matrix.CreateRotationX(deathProgress * MathHelper.PiOver2) : Matrix.Identity;
        Matrix root = Matrix.CreateScale(e.Scale)
            * deathTilt
            * Matrix.CreateRotationY(e.FacingYaw)
            * Matrix.CreateTranslation(e.Position + Vector3.Up * (bob + riseOffset));

        bool flash = e.HitFlashTimer > 0f;
        bool chilled = e.ChillTimer > 0f;

        Vector3 emissive = flash
            ? new Vector3(0.8f, 0.25f, 0.2f)
            : chilled
                ? new Vector3(0.08f, 0.32f, 0.55f)
                : isHovered
                    ? new Vector3(0.24f, 0.12f, 0.08f)
                    : Vector3.Zero;

        Color Tint(Color c)
        {
            if (flash) return Color.White;
            if (chilled) return Color.Lerp(c, new Color(110, 215, 255), 0.52f);
            return c;
        }

        float attackSwing = e.AttackAnimTimer > 0f ? MathF.Sin((e.AttackAnimTimer / 0.35f) * MathF.PI) * 1.25f : 0f;

        switch (e.Kind)
        {
            case EnemyKind.SkeletonWarrior:
                Color bone = Tint(e.IsElite ? new Color(235, 214, 168) : new Color(210, 206, 192));
                DrawLit(_boxMesh, Matrix.CreateScale(0.18f, 0.68f, 0.18f) * Matrix.CreateTranslation(-0.18f, 0.34f, 0f) * root, _whiteTex, bone, emissive);
                DrawLit(_boxMesh, Matrix.CreateScale(0.18f, 0.68f, 0.18f) * Matrix.CreateTranslation(0.18f, 0.34f, 0f) * root, _whiteTex, bone, emissive);
                DrawLit(_boxMesh, Matrix.CreateScale(0.56f, 0.68f, 0.32f) * Matrix.CreateTranslation(0f, 1.04f, 0f) * root, _whiteTex, bone, emissive);
                DrawLit(_sphereMesh, Matrix.CreateScale(0.42f, 0.45f, 0.42f) * Matrix.CreateTranslation(0f, 1.64f, 0.04f) * root, _whiteTex, bone, emissive);
                // Glowing eerie eyes
                DrawLit(_boxMesh, Matrix.CreateScale(0.22f, 0.07f, 0.12f) * Matrix.CreateTranslation(0f, 1.66f, 0.20f) * root,
                    _whiteTex, new Color(110, 255, 120), new Vector3(0.3f, 0.9f, 0.3f));
                // Rusty sword
                DrawLit(_boxMesh,
                    Matrix.CreateScale(0.10f, 1.15f, 0.05f) * Matrix.CreateRotationX(0.45f + attackSwing) * Matrix.CreateTranslation(0.42f, 1.15f, 0.38f) * root,
                    _metalTex, Tint(new Color(145, 130, 125)), emissive, 40f);
                // Round buckler
                DrawLit(_cylinderMesh,
                    Matrix.CreateScale(0.56f, 0.10f, 0.56f) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateTranslation(-0.42f, 1.02f, 0.18f) * root,
                    _metalTex, Tint(new Color(108, 86, 72)), emissive);
                break;

            case EnemyKind.CultistWarlock:
                Color robe = Tint(new Color(98, 32, 118));
                DrawLit(_coneMesh, Matrix.CreateScale(0.95f, 1.48f, 0.95f) * Matrix.CreateTranslation(0f, 0.74f, 0f) * root, _whiteTex, robe, emissive);
                DrawLit(_coneMesh, Matrix.CreateScale(0.58f, 0.56f, 0.58f) * Matrix.CreateTranslation(0f, 1.68f, 0f) * root, _whiteTex, Tint(new Color(62, 20, 78)), emissive);
                DrawLit(_boxMesh, Matrix.CreateScale(0.20f, 0.07f, 0.10f) * Matrix.CreateTranslation(0f, 1.58f, 0.20f) * root,
                    _whiteTex, new Color(225, 95, 255), new Vector3(0.75f, 0.22f, 0.95f));
                // Arcane Staff + Floating Orb
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.10f, 2.05f, 0.10f) * Matrix.CreateTranslation(0.48f, 1.05f, 0.22f) * root,
                    _metalTex, new Color(74, 58, 52), emissive);
                float orbBob = MathF.Sin(totalTime * 5f + e.Id) * 0.08f;
                DrawLit(_sphereMesh, Matrix.CreateScale(0.32f) * Matrix.CreateTranslation(0.48f, 2.18f + orbBob, 0.22f) * root,
                    _whiteTex, new Color(210, 95, 255), new Vector3(0.78f, 0.24f, 0.95f));
                break;

            case EnemyKind.AbyssalBrute:
                Color skin = Tint(new Color(64, 48, 56));
                Color magma = new(255, 102, 34);
                DrawLit(_boxMesh, Matrix.CreateScale(0.38f, 0.72f, 0.38f) * Matrix.CreateTranslation(-0.30f, 0.36f, 0f) * root, _wallTex, skin, emissive);
                DrawLit(_boxMesh, Matrix.CreateScale(0.38f, 0.72f, 0.38f) * Matrix.CreateTranslation(0.30f, 0.36f, 0f) * root, _wallTex, skin, emissive);
                DrawLit(_boxMesh, Matrix.CreateScale(1.18f, 0.96f, 0.74f) * Matrix.CreateTranslation(0f, 1.18f, 0f) * root, _wallTex, skin, emissive);
                // Glowing magma chest core
                DrawLit(_sphereMesh, Matrix.CreateScale(0.42f, 0.42f, 0.24f) * Matrix.CreateTranslation(0f, 1.22f, 0.34f) * root,
                    _whiteTex, magma, new Vector3(0.95f, 0.36f, 0.08f));
                // Head + curved horns
                DrawLit(_sphereMesh, Matrix.CreateScale(0.50f, 0.48f, 0.50f) * Matrix.CreateTranslation(0f, 1.84f, 0.10f) * root, _wallTex, skin, emissive);
                DrawLit(_coneMesh, Matrix.CreateScale(0.18f, 0.48f, 0.18f) * Matrix.CreateRotationZ(0.55f) * Matrix.CreateTranslation(-0.32f, 2.08f, 0.10f) * root, _whiteTex, magma, new Vector3(0.5f, 0.15f, 0.04f));
                DrawLit(_coneMesh, Matrix.CreateScale(0.18f, 0.48f, 0.18f) * Matrix.CreateRotationZ(-0.55f) * Matrix.CreateTranslation(0.32f, 2.08f, 0.10f) * root, _whiteTex, magma, new Vector3(0.5f, 0.15f, 0.04f));
                // Giant obsidian maul
                Matrix maul = Matrix.CreateRotationX(0.35f + attackSwing) * Matrix.CreateTranslation(0.78f, 1.20f, 0.25f) * root;
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.14f, 1.65f, 0.14f) * Matrix.CreateTranslation(0f, 0.55f, 0f) * maul, _metalTex, new Color(55, 52, 62), emissive);
                DrawLit(_boxMesh, Matrix.CreateScale(0.52f, 0.48f, 0.52f) * Matrix.CreateTranslation(0f, 1.42f, 0f) * maul, _wallTex, new Color(46, 42, 52), new Vector3(0.35f, 0.1f, 0.04f));
                break;

            case EnemyKind.CryptWardenBoss:
                Color bossArmor = Tint(new Color(62, 58, 76));
                Color bossGold = new(240, 186, 72);
                Color bossCrimson = new(220, 42, 48);
                DrawLit(_coneMesh, Matrix.CreateScale(1.15f, 1.55f, 1.15f) * Matrix.CreateTranslation(0f, 0.78f, 0f) * root, _metalTex, bossArmor, emissive, 64f);
                DrawLit(_boxMesh, Matrix.CreateScale(1.10f, 0.92f, 0.62f) * Matrix.CreateTranslation(0f, 1.42f, 0f) * root, _metalTex, bossArmor, emissive, 72f);
                // Spiked Pauldrons
                DrawLit(_sphereMesh, Matrix.CreateScale(0.62f, 0.52f, 0.62f) * Matrix.CreateTranslation(-0.74f, 1.78f, 0f) * root, _metalTex, bossGold, emissive, 80f);
                DrawLit(_sphereMesh, Matrix.CreateScale(0.62f, 0.52f, 0.62f) * Matrix.CreateTranslation(0.74f, 1.78f, 0f) * root, _metalTex, bossGold, emissive, 80f);
                // Crowned Skull Head
                DrawLit(_sphereMesh, Matrix.CreateScale(0.54f, 0.58f, 0.54f) * Matrix.CreateTranslation(0f, 2.15f, 0.04f) * root, _whiteTex, Tint(new Color(220, 212, 198)), emissive);
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.60f, 0.24f, 0.60f) * Matrix.CreateTranslation(0f, 2.46f, 0.04f) * root, _metalTex, bossGold, new Vector3(0.4f, 0.26f, 0.06f));
                DrawLit(_boxMesh, Matrix.CreateScale(0.30f, 0.09f, 0.14f) * Matrix.CreateTranslation(0f, 2.16f, 0.26f) * root, _whiteTex, bossCrimson, new Vector3(1.0f, 0.2f, 0.15f));
                // Massive Runeblade
                Matrix bossBlade = Matrix.CreateRotationX(0.3f + attackSwing) * Matrix.CreateTranslation(0.84f, 1.48f, 0.34f) * root;
                DrawLit(_boxMesh, Matrix.CreateScale(0.22f, 2.15f, 0.08f) * Matrix.CreateTranslation(0f, 1.1f, 0f) * bossBlade,
                    _metalTex, bossCrimson, new Vector3(0.85f, 0.22f, 0.12f), 90f);
                break;
        }
    }

    private void DrawLootModels(CombatSystem combat, float totalTime)
    {
        foreach (var drop in combat.LootDrops)
        {
            float hover = drop.Landed ? MathF.Sin(totalTime * 3.4f + drop.Position.X) * 0.12f + 0.34f : 0.25f;
            float spin = totalTime * 1.9f + drop.Position.Z;
            Color c = drop.Item.RarityColor;

            Matrix world = Matrix.CreateScale(0.52f, 0.38f, 0.38f)
                * Matrix.CreateRotationY(spin)
                * Matrix.CreateTranslation(drop.Position + Vector3.Up * hover);

            DrawLit(_boxMesh, world, _metalTex, c, c.ToVector3() * 0.45f, 72f);
        }
    }

    private void DrawHealthGlobes(CombatSystem combat, float totalTime)
    {
        foreach (var g in combat.HealthGlobes)
        {
            float hover = g.Landed ? MathF.Sin(totalTime * 4.2f + g.Position.X) * 0.10f + 0.44f : 0.35f;
            Matrix world = Matrix.CreateScale(0.62f) * Matrix.CreateTranslation(g.Position + Vector3.Up * hover);
            DrawLit(_sphereMesh, world, _whiteTex, new Color(245, 36, 56), new Vector3(0.82f, 0.12f, 0.18f), 85f);
        }
    }

    private void DrawMeteors(CombatSystem combat, float totalTime)
    {
        foreach (var m in combat.Meteors)
        {
            Matrix world = Matrix.CreateScale(1.85f)
                * Matrix.CreateRotationX(totalTime * 4f)
                * Matrix.CreateRotationY(totalTime * 3.2f)
                * Matrix.CreateTranslation(m.CurrentPosition);

            DrawLit(_sphereMesh, world, _wallTex, new Color(255, 118, 36), new Vector3(1.0f, 0.45f, 0.12f), 20f);
        }
    }

    private void DrawGroundedShadows(ArenaMap map, CombatSystem combat)
    {
        DrawGroundDecal(combat.Player.Position, 1.05f, new Color(0, 0, 0, 165));

        foreach (var e in combat.Enemies)
        {
            float alpha = e.IsDead ? 140f * Math.Clamp(e.DeathTimer / 0.45f, 0f, 1f) : 160f;
            DrawGroundDecal(e.Position, e.Radius * 1.65f, new Color(0, 0, 0, (int)alpha));
        }

        foreach (var drop in combat.LootDrops)
        {
            DrawGroundDecal(new Vector3(drop.Position.X, drop.GroundY, drop.Position.Z), 0.65f, new Color(0, 0, 0, 145));
        }
    }

    private void DrawTelegraphsAndRipples(CombatSystem combat, ArenaMap map, float totalTime)
    {
        foreach (var z in combat.Telegraphs)
        {
            float progress = Math.Clamp(z.Elapsed / z.Duration, 0f, 1f);
            float y = map.GetGroundHeight(z.Position.X, z.Position.Z) + 0.08f;

            // Outer boundary ring
            DrawUnlit(_ringMesh, Matrix.CreateScale(z.Radius) * Matrix.CreateTranslation(z.Position.X, y, z.Position.Z), _whiteTex, z.Color, 0.85f);

            // Inner expanding fill disc showing exact detonation timing
            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(z.Radius * progress, 1f, z.Radius * progress) * Matrix.CreateTranslation(z.Position.X, y - 0.02f, z.Position.Z),
                _radialGlowTex, z.Color, 0.36f + progress * 0.25f);
        }

        foreach (var ripple in combat.ClickRipples)
        {
            float t = ripple.Elapsed / ripple.Duration;
            float radius = MathHelper.Lerp(0.25f, 1.35f, t);
            DrawUnlit(_ringMesh, Matrix.CreateScale(radius) * Matrix.CreateTranslation(ripple.Position), _whiteTex, ripple.Color, (1f - t) * 0.85f);
        }
    }

    private void DrawBrazierFlamesAndPools(ArenaMap map, float totalTime)
    {
        foreach (var b in map.Braziers)
        {
            float pulse = 0.85f + MathF.Sin(totalTime * 13f + b.Position.X) * 0.15f;

            // Warm torchlight pool on dungeon floor around brazier
            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(4.4f * pulse, 1f, 4.4f * pulse) * Matrix.CreateTranslation(b.Position.X, b.Position.Y + 0.06f, b.Position.Z),
                _radialGlowTex, new Color(255, 138, 48), 0.34f);

            // Layered 3D flickering flame cones
            DrawUnlit(_coneMesh,
                Matrix.CreateScale(0.75f * pulse, 1.45f * pulse, 0.75f * pulse) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.95f),
                _whiteTex, new Color(255, 110, 28), 0.72f);
            DrawUnlit(_coneMesh,
                Matrix.CreateScale(0.42f * pulse, 1.05f * pulse, 0.42f * pulse) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.82f),
                _whiteTex, new Color(255, 224, 112), 0.85f);
        }
    }

    private void DrawHeroAuraAndSelection(CombatSystem combat, float totalTime)
    {
        // Subtle player hero ground ring
        DrawUnlit(_ringMesh,
            Matrix.CreateScale(0.95f) * Matrix.CreateTranslation(combat.Player.Position + Vector3.Up * 0.07f),
            _whiteTex, new Color(110, 195, 255), 0.42f);

        // Elite / Boss pulsing ground auras
        foreach (var e in combat.Enemies)
        {
            if (e.IsDead) continue;

            if (e.Kind == EnemyKind.CryptWardenBoss || e.IsElite)
            {
                Color aura = e.Kind == EnemyKind.CryptWardenBoss ? new Color(255, 68, 52) : new Color(255, 196, 64);
                float pulse = 1f + MathF.Sin(totalTime * 5f) * 0.08f;
                DrawUnlit(_ringMesh,
                    Matrix.CreateScale(e.Radius * 1.45f * pulse) * Matrix.CreateTranslation(e.Position + Vector3.Up * 0.07f),
                    _whiteTex, aura, 0.65f);
            }

            if (e == combat.HoveredEnemy)
            {
                DrawUnlit(_ringMesh,
                    Matrix.CreateScale(e.Radius * 1.32f) * Matrix.CreateTranslation(e.Position + Vector3.Up * 0.09f),
                    _whiteTex, new Color(255, 84, 72), 0.85f);
            }
        }
    }

    private void DrawCombatEffects(CombatSystem combat, float totalTime)
    {
        // 3D Crescent Sword Slash Arcs
        foreach (var slash in combat.SlashArcs)
        {
            float t = slash.Elapsed / slash.Duration;
            float scale = slash.Scale * MathHelper.Lerp(0.75f, 1.15f, t);
            Matrix world = Matrix.CreateScale(scale)
                * Matrix.CreateRotationY(slash.Yaw - MathHelper.PiOver2)
                * Matrix.CreateTranslation(slash.Position);
            DrawUnlit(_slashMesh, world, _whiteTex, slash.Color, (1f - t) * 0.88f);
        }

        // Frost Nova Expanding 3D Ring + Crystal Spikes
        foreach (var nova in combat.FrostRings)
        {
            float t = nova.Elapsed / nova.Duration;
            float r = MathHelper.Lerp(0.8f, nova.MaxRadius, 1f - MathF.Pow(1f - t, 2f));
            float alpha = (1f - t) * 0.9f;

            DrawUnlit(_ringMesh, Matrix.CreateScale(r) * Matrix.CreateTranslation(nova.Position), _whiteTex, new Color(115, 228, 255), alpha);
            DrawUnlit(_quadDiscMesh, Matrix.CreateScale(r * 0.92f, 1f, r * 0.92f) * Matrix.CreateTranslation(nova.Position), _radialGlowTex, new Color(85, 200, 255), alpha * 0.45f);

            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * MathHelper.TwoPi + t * 0.4f;
                Vector3 spikePos = nova.Position + new Vector3(MathF.Cos(a) * r * 0.85f, 0f, MathF.Sin(a) * r * 0.85f);
                DrawUnlit(_crystalMesh,
                    Matrix.CreateScale(0.95f * (1f - t * 0.5f)) * Matrix.CreateRotationY(a) * Matrix.CreateTranslation(spikePos),
                    _whiteTex, new Color(150, 240, 255), alpha * 0.85f);
            }
        }

        // Glowing 3D Projectiles
        foreach (var proj in combat.Projectiles)
        {
            float pulse = 0.85f + MathF.Sin(totalTime * 18f) * 0.15f;
            DrawUnlit(_sphereMesh, Matrix.CreateScale(0.78f * pulse) * Matrix.CreateTranslation(proj.Position), _whiteTex, proj.Color, 0.92f);
            DrawUnlit(_sphereMesh, Matrix.CreateScale(0.42f) * Matrix.CreateTranslation(proj.Position), _whiteTex, Color.White, 0.95f);
        }
    }

    private void DrawLootBeams(CombatSystem combat, float totalTime)
    {
        foreach (var drop in combat.LootDrops)
        {
            if (!drop.Landed) continue;

            Color c = drop.Item.RarityColor;
            float beamHeight = drop.Item.Rarity switch
            {
                ItemRarity.Legendary => 11.5f,
                ItemRarity.Rare => 7.2f,
                ItemRarity.Magic => 4.2f,
                _ => 2.2f
            };
            float beamWidth = drop.Item.Rarity == ItemRarity.Legendary ? 1.55f : 1.0f;
            float pulse = 0.85f + MathF.Sin(totalTime * 4.5f + drop.Position.X) * 0.15f;

            // Ground glow pool
            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(1.15f * beamWidth, 1f, 1.15f * beamWidth) * Matrix.CreateTranslation(drop.Position.X, drop.GroundY + 0.06f, drop.Position.Z),
                _radialGlowTex, c, 0.55f * pulse);

            // Vertical Diablo-style light pillar
            DrawUnlit(_beamCylinderMesh,
                Matrix.CreateScale(beamWidth, beamHeight, beamWidth) * Matrix.CreateTranslation(drop.Position.X, drop.GroundY + beamHeight * 0.5f, drop.Position.Z),
                _whiteTex, c, (drop.Item.Rarity == ItemRarity.Legendary ? 0.52f : 0.34f) * pulse);
        }
    }

    private void DrawParticles(CombatSystem combat)
    {
        foreach (var pt in combat.Particles)
        {
            float lifeFrac = 1f - Math.Clamp(pt.Age / pt.Lifetime, 0f, 1f);
            float scale = pt.Size * (0.4f + lifeFrac * 0.85f);
            DrawUnlit(_sphereMesh, Matrix.CreateScale(scale) * Matrix.CreateTranslation(pt.Position), _whiteTex, pt.Color, lifeFrac * 0.9f);
        }
    }

    private void DrawGroundDecal(Vector3 pos, float radius, Color color)
    {
        DrawUnlit(_quadDiscMesh,
            Matrix.CreateScale(radius, 1f, radius) * Matrix.CreateTranslation(pos.X, pos.Y + 0.04f, pos.Z),
            _radialGlowTex, color, color.A / 255f);
    }

    private void DrawLit(MeshData mesh, Matrix world, Texture2D texture, Color diffuse, Vector3? emissive = null, float specularPower = 24f)
    {
        _litEffect.World = world;
        _litEffect.Texture = texture;
        _litEffect.DiffuseColor = diffuse.ToVector3();
        _litEffect.EmissiveColor = emissive ?? Vector3.Zero;
        _litEffect.SpecularPower = specularPower;
        _litEffect.Alpha = 1f;
        mesh.Draw(_device, _litEffect);
    }

    private void DrawUnlit(MeshData mesh, Matrix world, Texture2D texture, Color color, float alpha)
    {
        _unlitEffect.World = world;
        _unlitEffect.Texture = texture;
        _unlitEffect.DiffuseColor = color.ToVector3();
        _unlitEffect.Alpha = Math.Clamp(alpha, 0f, 1f);
        mesh.Draw(_device, _unlitEffect);
    }

    public void Dispose()
    {
        _litEffect.Dispose();
        _unlitEffect.Dispose();

        _floorMesh.Dispose();
        _boxMesh.Dispose();
        _cylinderMesh.Dispose();
        _coneMesh.Dispose();
        _sphereMesh.Dispose();
        _ringMesh.Dispose();
        _slashMesh.Dispose();
        _crystalMesh.Dispose();
        _sanctuaryDiscMesh.Dispose();
        _beamCylinderMesh.Dispose();
        _quadDiscMesh.Dispose();

        _whiteTex.Dispose();
        _floorTex.Dispose();
        _wallTex.Dispose();
        _runeTex.Dispose();
        _metalTex.Dispose();
        _radialGlowTex.Dispose();
    }
}
