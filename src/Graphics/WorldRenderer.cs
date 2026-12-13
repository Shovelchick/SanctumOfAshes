using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshes.Core;
using SanctumOfAshes.Gameplay;
using SanctumOfAshes.World;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Full 3D renderer for the gothic cathedral arena, sculpted anatomical hero and enemies,
/// flickering brazier lighting, atmospheric fog, telegraphs, spells, and Diablo-style loot beams.
/// </summary>
public sealed class WorldRenderer : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _litEffect;
    private readonly BasicEffect _unlitEffect;

    // Reusable 3D procedural meshes (architecture & VFX)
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

    // Sculpted character & equipment meshes
    private readonly MeshData _torsoMesh;
    private readonly MeshData _limbMesh;
    private readonly MeshData _robeMesh;
    private readonly MeshData _pauldronMesh;
    private readonly MeshData _hornMesh;
    private readonly MeshData _greatswordBladeMesh;
    private readonly MeshData _kiteShieldMesh;
    private readonly MeshData _crownMesh;
    private readonly MeshData _knightHelmMesh;
    private readonly MeshData _skullMesh;
    private readonly MeshData _cultistHoodMesh;
    private readonly MeshData _demonHeadMesh;

    // Procedural textures
    private readonly Texture2D _whiteTex;
    private readonly Texture2D _floorTex;
    private readonly Texture2D _wallTex;
    private readonly Texture2D _runeTex;
    private readonly Texture2D _metalTex;
    private readonly Texture2D _clothTex;
    private readonly Texture2D _boneTex;
    private readonly Texture2D _magmaSkinTex;
    private readonly Texture2D _radialGlowTex;

    public WorldRenderer(GraphicsDevice device)
    {
        _device = device;

        _whiteTex = ProceduralTextureFactory.CreateWhitePixel(device);
        _floorTex = ProceduralTextureFactory.CreateDungeonFloor(device, 512);
        _wallTex = ProceduralTextureFactory.CreateStoneWall(device, 256);
        _runeTex = ProceduralTextureFactory.CreateSanctuaryRuneDisc(device, 512);
        _metalTex = ProceduralTextureFactory.CreateMetalArmor(device, 256);
        _clothTex = ProceduralTextureFactory.CreateClothFabric(device, 256);
        _boneTex = ProceduralTextureFactory.CreateAgedBone(device, 256);
        _magmaSkinTex = ProceduralTextureFactory.CreateDemonMagmaSkin(device, 256);
        _radialGlowTex = ProceduralTextureFactory.CreateRadialGlow(device, 128, 2.0f);

        _floorMesh = ProceduralMeshFactory.CreateFloorQuad(device, GameConfig.ArenaHalfSize * 2f + 8f, 12f);
        _boxMesh = ProceduralMeshFactory.CreateBox(device, 1f, 1f, 1f);
        _cylinderMesh = ProceduralMeshFactory.CreateCylinder(device, 0.5f, 0.5f, 1f, 16, true);
        _coneMesh = ProceduralMeshFactory.CreateCylinder(device, 0.5f, 0.08f, 1f, 14, true);
        _sphereMesh = ProceduralMeshFactory.CreateSphere(device, 0.5f, 16, 12);
        _ringMesh = ProceduralMeshFactory.CreateFlatRing(device, 0.86f, 1.0f, 36);
        _slashMesh = ProceduralMeshFactory.CreateCrescentArc(device, 0.38f, 1.0f, MathHelper.ToRadians(145f), 20);
        _crystalMesh = ProceduralMeshFactory.CreateCrystalShard(device, 0.28f, 1.25f);
        _sanctuaryDiscMesh = ProceduralMeshFactory.CreateCylinder(device, GameConfig.SanctuaryRadius + 0.5f, GameConfig.SanctuaryRadius, GameConfig.SanctuaryHeight, 32, true);
        _beamCylinderMesh = ProceduralMeshFactory.CreateCylinder(device, 0.24f, 0.06f, 1f, 14, false);
        _quadDiscMesh = ProceduralMeshFactory.CreateFloorQuad(device, 2f, 1f);

        _torsoMesh = ProceduralMeshFactory.CreateTaperedTorso(device, 18);
        _limbMesh = ProceduralMeshFactory.CreateLimbCapsule(device, 0.26f, 0.36f, 12);
        _robeMesh = ProceduralMeshFactory.CreatePleatedRobe(device, 0.58f, 0.30f, 24);
        _pauldronMesh = ProceduralMeshFactory.CreateSculptedPauldron(device, 14);
        _hornMesh = ProceduralMeshFactory.CreateCurvedHorn(device, 10, 10);
        _greatswordBladeMesh = ProceduralMeshFactory.CreateGreatswordBlade(device);
        _kiteShieldMesh = ProceduralMeshFactory.CreateKiteShield(device);
        _crownMesh = ProceduralMeshFactory.CreateSpikedCrown(device, 8);
        _knightHelmMesh = ProceduralMeshFactory.CreateKnightHelm(device);
        _skullMesh = ProceduralMeshFactory.CreateSculptedSkull(device);
        _cultistHoodMesh = ProceduralMeshFactory.CreateCultistHood(device);
        _demonHeadMesh = ProceduralMeshFactory.CreateDemonHead(device);

        _litEffect = new BasicEffect(device)
        {
            LightingEnabled = true,
            TextureEnabled = true,
            PreferPerPixelLighting = true,
            FogEnabled = true,
            FogStart = 36f,
            FogEnd = 86f,
            FogColor = GameConfig.FogColor.ToVector3()
        };

        _unlitEffect = new BasicEffect(device)
        {
            LightingEnabled = false,
            TextureEnabled = true,
            FogEnabled = true,
            FogStart = 40f,
            FogEnd = 92f,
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

        // 2. Opaque 3D Sculpted Characters, Monsters, Loot Models, Meteors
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
        float flicker = 0.95f + MathF.Sin(totalTime * 11.3f) * 0.03f + MathF.Sin(totalTime * 19.7f) * 0.02f;

        _litEffect.View = camera.View;
        _litEffect.Projection = camera.Projection;
        _litEffect.AmbientLightColor = GameConfig.AmbientLightColor.ToVector3();

        // Key light: brighter warm gothic torchlight with restrained specular to avoid plastic glare
        _litEffect.DirectionalLight0.Enabled = true;
        _litEffect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-0.55f, -0.82f, -0.42f));
        _litEffect.DirectionalLight0.DiffuseColor = new Vector3(1.22f, 1.02f, 0.82f) * flicker;
        _litEffect.DirectionalLight0.SpecularColor = new Vector3(0.32f, 0.27f, 0.22f) * flicker;

        // Rim light: brighter cool moonlit fill from behind with subtle specular
        _litEffect.DirectionalLight1.Enabled = true;
        _litEffect.DirectionalLight1.Direction = Vector3.Normalize(new Vector3(0.62f, -0.45f, 0.64f));
        _litEffect.DirectionalLight1.DiffuseColor = new Vector3(0.50f, 0.60f, 0.90f);
        _litEffect.DirectionalLight1.SpecularColor = new Vector3(0.14f, 0.18f, 0.30f);

        // Warm ground bounce to lift shadowed undersides
        _litEffect.DirectionalLight2.Enabled = true;
        _litEffect.DirectionalLight2.Direction = Vector3.Normalize(new Vector3(0.1f, 0.95f, -0.25f));
        _litEffect.DirectionalLight2.DiffuseColor = new Vector3(0.32f, 0.26f, 0.26f);
        _litEffect.DirectionalLight2.SpecularColor = Vector3.Zero;

        _unlitEffect.View = camera.View;
        _unlitEffect.Projection = camera.Projection;
    }

    private void DrawArena(ArenaMap map, float totalTime)
    {
        DrawLit(_floorMesh, Matrix.Identity, _floorTex, new Color(248, 245, 252), specularPower: 14f);

        float daisY = GameConfig.SanctuaryHeight * 0.5f;
        DrawLit(_sanctuaryDiscMesh, Matrix.CreateTranslation(0f, daisY, 0f), _wallTex, new Color(224, 220, 234), specularPower: 16f);

        float runePulse = 0.85f + MathF.Sin(totalTime * 2.2f) * 0.15f;
        DrawLit(
            _quadDiscMesh,
            Matrix.CreateScale(GameConfig.SanctuaryRadius * 0.96f, 1f, GameConfig.SanctuaryRadius * 0.96f)
            * Matrix.CreateTranslation(0f, GameConfig.SanctuaryHeight + 0.02f, 0f),
            _runeTex,
            Color.White,
            emissive: new Vector3(0.36f, 0.24f, 0.09f) * runePulse,
            specularPower: 18f);

        foreach (var wall in map.Walls)
        {
            Matrix world = Matrix.CreateScale(wall.Size) * Matrix.CreateTranslation(wall.Center);
            DrawLit(_boxMesh, world, _wallTex, new Color(214, 212, 226), specularPower: 12f);
        }

        foreach (var p in map.Pillars)
        {
            DrawLit(_boxMesh,
                Matrix.CreateScale(p.Radius * 2.15f, 0.7f, p.Radius * 2.15f) * Matrix.CreateTranslation(p.Position + Vector3.Up * 0.35f),
                _wallTex, new Color(206, 204, 218), specularPower: 14f);

            DrawLit(_cylinderMesh,
                Matrix.CreateScale(p.Radius * 1.65f, p.Height, p.Radius * 1.65f) * Matrix.CreateTranslation(p.Position + Vector3.Up * (p.Height * 0.5f)),
                _wallTex, new Color(228, 226, 238), specularPower: 16f);

            if (!p.Broken)
            {
                DrawLit(_boxMesh,
                    Matrix.CreateScale(p.Radius * 2.25f, 0.65f, p.Radius * 2.25f) * Matrix.CreateTranslation(p.Position + Vector3.Up * (p.Height + 0.25f)),
                    _wallTex, new Color(218, 216, 230), specularPower: 14f);
            }
            else
            {
                DrawLit(_boxMesh,
                    Matrix.CreateScale(0.95f, 0.62f, 0.85f)
                    * Matrix.CreateRotationY(0.6f)
                    * Matrix.CreateRotationZ(0.22f)
                    * Matrix.CreateTranslation(p.Position + new Vector3(p.Radius * 1.15f, 0.28f, p.Radius * 0.4f)),
                    _wallTex, new Color(196, 194, 208), specularPower: 14f);
            }
        }

        foreach (var b in map.Braziers)
        {
            DrawLit(_cylinderMesh,
                Matrix.CreateScale(0.95f, 1.05f, 0.95f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 0.52f),
                _metalTex, new Color(96, 94, 106), specularPower: 42f);

            DrawLit(_cylinderMesh,
                Matrix.CreateScale(1.38f, 0.42f, 1.38f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.18f),
                _metalTex, new Color(82, 78, 88), specularPower: 46f);

            DrawLit(_sphereMesh,
                Matrix.CreateScale(0.95f, 0.35f, 0.95f) * Matrix.CreateTranslation(b.Position + Vector3.Up * 1.36f),
                _whiteTex, new Color(255, 115, 36), emissive: new Vector3(0.95f, 0.40f, 0.10f));
        }

        foreach (var prop in map.Props)
        {
            Matrix baseRot = Matrix.CreateRotationY(prop.Yaw);
            Vector3 p = prop.Position;
            DrawLit(_boxMesh,
                Matrix.CreateScale(2.1f * prop.Scale, 0.95f * prop.Scale, 1.15f * prop.Scale) * baseRot * Matrix.CreateTranslation(p + Vector3.Up * (0.48f * prop.Scale)),
                _wallTex, new Color(188, 190, 204), specularPower: 14f);
            DrawLit(_boxMesh,
                Matrix.CreateScale(2.25f * prop.Scale, 0.24f * prop.Scale, 1.28f * prop.Scale) * baseRot * Matrix.CreateTranslation(p + Vector3.Up * (1.02f * prop.Scale)),
                _wallTex, new Color(212, 214, 226), specularPower: 14f);
        }
    }

    private void DrawHero(CombatSystem combat, float totalTime)
    {
        var p = combat.Player;
        float yaw = p.IsWhirlwinding ? p.WhirlwindAngle : p.FacingYaw;
        float speed = p.Velocity.Length();
        bool moving = speed > 0.3f;
        float walkBob = moving ? MathF.Abs(MathF.Sin(p.WalkCycle)) * 0.09f : MathF.Sin(totalTime * 2.4f) * 0.025f;
        float stride = moving ? MathF.Sin(p.WalkCycle) * 0.52f : 0f;
        float torsoTwist = moving ? MathF.Sin(p.WalkCycle) * 0.08f : 0f;

        Matrix root = Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(p.Position + Vector3.Up * walkBob);
        Matrix upperBody = Matrix.CreateRotationY(torsoTwist) * Matrix.CreateTranslation(0f, 0.92f, 0f) * root;

        bool hitFlash = p.HitFlashTimer > 0f;
        Color steel = hitFlash ? new Color(255, 130, 130) : new Color(156, 166, 186);
        Color darkSteel = hitFlash ? new Color(255, 100, 100) : new Color(76, 82, 98);
        Color leather = new(72, 52, 42);
        Color crimson = hitFlash ? Color.White : new Color(148, 26, 36);
        Color goldTrim = new(216, 174, 88);
        Color weaponGlow = combat.GetWeaponGlowColor();
        Vector3 hitEmissive = hitFlash ? new Vector3(0.55f, 0.1f, 0.1f) : Vector3.Zero;

        // Articulated Legs: Thigh + Knee Guard + Shin Greave + Sabaton Boot
        void DrawArmoredLeg(float sideX, float hipAngle)
        {
            float kneeBend = MathF.Max(0f, -hipAngle) * 0.65f;
            Matrix hip = Matrix.CreateRotationX(hipAngle) * Matrix.CreateTranslation(sideX, 0.84f, 0f) * root;
            // Thigh cuisse
            DrawLit(_limbMesh, Matrix.CreateScale(0.36f, 0.44f, 0.36f) * Matrix.CreateTranslation(0f, -0.20f, 0f) * hip, _metalTex, darkSteel, hitEmissive, 54f);
            // Knee poleyn
            Matrix knee = Matrix.CreateRotationX(kneeBend) * Matrix.CreateTranslation(0f, -0.42f, 0.03f) * hip;
            DrawLit(_sphereMesh, Matrix.CreateScale(0.24f, 0.22f, 0.26f) * knee, _metalTex, steel, hitEmissive, 72f);
            // Shin greave
            DrawLit(_limbMesh, Matrix.CreateScale(0.30f, 0.42f, 0.30f) * Matrix.CreateTranslation(0f, -0.21f, -0.02f) * knee, _metalTex, steel, hitEmissive, 64f);
            // Sabaton boot
            DrawLit(_sphereMesh, Matrix.CreateScale(0.24f, 0.14f, 0.38f) * Matrix.CreateTranslation(0f, -0.40f, 0.08f) * knee, _metalTex, darkSteel, hitEmissive, 52f);
        }

        DrawArmoredLeg(-0.19f, stride);
        DrawArmoredLeg(0.19f, -stride);

        // Armored Waist Belt + Battle Tasset Skirt (Pleated dark tabard under plate belt)
        DrawLit(_robeMesh, Matrix.CreateScale(0.68f, 0.46f, 0.62f) * Matrix.CreateTranslation(0f, 0.52f, 0f) * root, _clothTex, crimson, hitEmissive, 14f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.62f, 0.14f, 0.48f) * Matrix.CreateTranslation(0f, 0.92f, 0f) * root, _metalTex, leather, hitEmissive, 22f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.18f, 0.15f, 0.10f) * Matrix.CreateTranslation(0f, 0.92f, 0.23f) * root, _metalTex, goldTrim, new Vector3(0.22f, 0.16f, 0.05f), 78f);

        // Sculpted V-Tapered Breastplate Cuirass + Gorget Collar
        DrawLit(_torsoMesh, Matrix.CreateScale(0.92f, 0.84f, 0.88f) * Matrix.CreateTranslation(0f, 0.34f, 0f) * upperBody, _metalTex, steel, hitEmissive, 76f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.42f, 0.18f, 0.42f) * Matrix.CreateTranslation(0f, 0.74f, 0f) * upperBody, _metalTex, darkSteel, hitEmissive, 64f);
        // Ornate Chest Rune Insignia
        DrawLit(_crystalMesh, Matrix.CreateScale(0.32f, 0.22f, 0.12f) * Matrix.CreateTranslation(0f, 0.30f, 0.27f) * upperBody, _whiteTex, goldTrim, new Vector3(0.62f, 0.44f, 0.14f), 88f);

        // Layered Sculpted Gothic Pauldrons (left & right) with gilded rims
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.56f, 0.50f, 0.56f) * Matrix.CreateRotationZ(0.34f) * Matrix.CreateTranslation(-0.48f, 0.62f, 0f) * upperBody, _metalTex, steel, hitEmissive, 80f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.56f, 0.50f, 0.56f) * Matrix.CreateRotationZ(-0.34f) * Matrix.CreateTranslation(0.48f, 0.62f, 0f) * upperBody, _metalTex, steel, hitEmissive, 80f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.42f, 0.36f, 0.42f) * Matrix.CreateRotationZ(0.42f) * Matrix.CreateTranslation(-0.52f, 0.54f, 0f) * upperBody, _metalTex, goldTrim, hitEmissive, 86f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.42f, 0.36f, 0.42f) * Matrix.CreateRotationZ(-0.42f) * Matrix.CreateTranslation(0.52f, 0.54f, 0f) * upperBody, _metalTex, goldTrim, hitEmissive, 86f);

        // Sculpted Gothic Armet / Sallet Knight Helm + Neck + Crest Fin + Angled V-Visor
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.24f, 0.18f, 0.24f) * Matrix.CreateTranslation(0f, 0.83f, 0.01f) * upperBody, _metalTex, darkSteel, hitEmissive, 54f);
        Matrix head = Matrix.CreateTranslation(0f, 1.00f, 0.02f) * upperBody;
        DrawLit(_knightHelmMesh, Matrix.CreateScale(1.06f) * head, _metalTex, steel, hitEmissive, 84f);
        // Gilded crest fin sweeping along the helm's crown keel
        DrawLit(_boxMesh, Matrix.CreateScale(0.045f, 0.15f, 0.44f) * Matrix.CreateRotationX(-0.14f) * Matrix.CreateTranslation(0f, 0.27f, -0.03f) * head, _metalTex, goldTrim, hitEmissive, 88f);
        // Angled glowing V-visor slits nestled inside the recessed eye channel
        DrawLit(_boxMesh, Matrix.CreateScale(0.14f, 0.038f, 0.045f) * Matrix.CreateRotationY(0.32f) * Matrix.CreateTranslation(-0.065f, 0.028f, 0.215f) * head, _whiteTex, new Color(120, 232, 255), new Vector3(0.42f, 0.85f, 1.0f));
        DrawLit(_boxMesh, Matrix.CreateScale(0.14f, 0.038f, 0.045f) * Matrix.CreateRotationY(-0.32f) * Matrix.CreateTranslation(0.065f, 0.028f, 0.215f) * head, _whiteTex, new Color(120, 232, 255), new Vector3(0.42f, 0.85f, 1.0f));

        // 3-Segment Flowing Crimson Cape (natural multi-hinge cloth wave)
        float capeBase = 0.18f + (moving ? 0.24f : 0f);
        float wave1 = MathF.Sin(moving ? p.WalkCycle * 1.1f : totalTime * 2.6f) * 0.08f;
        float wave2 = MathF.Sin((moving ? p.WalkCycle * 1.1f : totalTime * 2.6f) - 1.1f) * 0.12f;
        Matrix cape1 = Matrix.CreateRotationX(-(capeBase + wave1)) * Matrix.CreateTranslation(0f, 0.68f, -0.26f) * upperBody;
        DrawLit(_boxMesh, Matrix.CreateScale(0.64f, 0.44f, 0.05f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * cape1, _clothTex, crimson, hitEmissive, 12f);
        Matrix cape2 = Matrix.CreateRotationX(-(0.12f + wave2)) * Matrix.CreateTranslation(0f, -0.42f, 0f) * cape1;
        DrawLit(_boxMesh, Matrix.CreateScale(0.74f, 0.46f, 0.045f) * Matrix.CreateTranslation(0f, -0.23f, 0f) * cape2, _clothTex, crimson, hitEmissive, 12f);
        Matrix cape3 = Matrix.CreateRotationX(-(0.10f + wave2 * 1.2f)) * Matrix.CreateTranslation(0f, -0.44f, 0f) * cape2;
        DrawLit(_boxMesh, Matrix.CreateScale(0.84f, 0.36f, 0.04f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * cape3, _clothTex, crimson, hitEmissive, 12f);

        // Left Arm (Upper Arm + Elbow + Vambrace) + Sculpted Heater Kite Shield
        Matrix leftShoulder = Matrix.CreateRotationX(0.32f - stride * 0.2f) * Matrix.CreateTranslation(-0.48f, 0.54f, 0.04f) * upperBody;
        DrawLit(_limbMesh, Matrix.CreateScale(0.28f, 0.38f, 0.28f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * leftShoulder, _metalTex, darkSteel, hitEmissive, 56f);
        Matrix leftForearm = Matrix.CreateRotationX(0.65f) * Matrix.CreateTranslation(0f, -0.34f, 0f) * leftShoulder;
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.34f, 0.24f) * Matrix.CreateTranslation(0f, -0.16f, 0f) * leftForearm, _metalTex, steel, hitEmissive, 68f);

        Matrix shieldWorld = Matrix.CreateScale(1.05f)
            * Matrix.CreateRotationY(MathHelper.Pi + 0.35f)
            * Matrix.CreateTranslation(-0.14f, -0.18f, 0.14f)
            * leftForearm;
        DrawLit(_kiteShieldMesh, shieldWorld, _metalTex, new Color(98, 106, 126), hitEmissive, 76f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.05f, 0.62f, 0.09f) * Matrix.CreateTranslation(0.08f, 0.02f, 0f) * shieldWorld, _metalTex, goldTrim, new Vector3(0.24f, 0.18f, 0.05f), 84f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.05f, 0.09f, 0.42f) * Matrix.CreateTranslation(0.08f, 0.14f, 0f) * shieldWorld, _metalTex, goldTrim, new Vector3(0.24f, 0.18f, 0.05f), 84f);

        // Right Arm + Forged Runic Greatsword (diamond blade + arched crossguard + pommel)
        float swingProgress = p.SwingTimer > 0f ? 1f - (p.SwingTimer / MathF.Max(0.01f, p.SwingDuration)) : 0f;
        float armPitch = p.IsWhirlwinding
            ? 1.48f
            : p.SwingTimer > 0f
                ? MathHelper.Lerp(-1.15f, 1.45f, swingProgress)
                : 0.36f + stride * 0.2f;
        float armYaw = p.IsWhirlwinding
            ? 0.22f
            : p.SwingTimer > 0f
                ? (p.SwingCombo == 0 ? MathHelper.Lerp(-1.25f, 1.25f, swingProgress) : MathHelper.Lerp(1.25f, -1.25f, swingProgress))
                : -0.16f;

        Matrix rightShoulder = Matrix.CreateRotationX(armPitch) * Matrix.CreateRotationY(armYaw) * Matrix.CreateTranslation(0.48f, 0.54f, 0.06f) * upperBody;
        DrawLit(_limbMesh, Matrix.CreateScale(0.28f, 0.38f, 0.28f) * Matrix.CreateTranslation(0f, -0.16f, 0f) * rightShoulder, _metalTex, darkSteel, hitEmissive, 56f);
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.32f, 0.24f) * Matrix.CreateTranslation(0f, -0.44f, 0.04f) * rightShoulder, _metalTex, steel, hitEmissive, 70f);

        Matrix weaponPivot = Matrix.CreateRotationX(0.35f) * Matrix.CreateTranslation(0f, -0.56f, 0.08f) * rightShoulder;
        // Pommel + Leather Grip + Gothic Crossguard + Forged Diamond Blade
        DrawLit(_sphereMesh, Matrix.CreateScale(0.14f) * Matrix.CreateTranslation(0f, -0.28f, 0f) * weaponPivot, _metalTex, goldTrim, specularPower: 82f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.075f, 0.42f, 0.075f) * Matrix.CreateTranslation(0f, -0.06f, 0f) * weaponPivot, _clothTex, leather, specularPower: 18f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.58f, 0.085f, 0.10f) * Matrix.CreateTranslation(0f, 0.16f, 0f) * weaponPivot, _metalTex, goldTrim, specularPower: 86f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateTranslation(0f, 0.18f, 0f) * weaponPivot, _metalTex, weaponGlow, weaponGlow.ToVector3() * 0.36f, 96f);
    }

    private void DrawEnemy(EnemyEntity e, bool isHovered, float totalTime)
    {
        float deathProgress = e.IsDead ? 1f - Math.Clamp(e.DeathTimer / 0.45f, 0f, 1f) : 0f;
        float riseOffset = e.SpawnRiseTimer > 0f ? -(e.SpawnRiseTimer / 0.45f) * 1.4f : 0f;
        float bob = !e.IsDead ? MathF.Abs(MathF.Sin(e.WalkCycle)) * 0.07f * e.Scale : 0f;
        float stride = !e.IsDead ? MathF.Sin(e.WalkCycle) * 0.48f : 0f;

        Matrix deathTilt = e.IsDead ? Matrix.CreateRotationX(deathProgress * MathHelper.PiOver2) : Matrix.Identity;
        Matrix root = Matrix.CreateScale(e.Scale)
            * deathTilt
            * Matrix.CreateRotationY(e.FacingYaw)
            * Matrix.CreateTranslation(e.Position + Vector3.Up * (bob + riseOffset));

        bool flash = e.HitFlashTimer > 0f;
        bool chilled = e.ChillTimer > 0f;

        Vector3 emissive = flash
            ? new Vector3(0.85f, 0.25f, 0.2f)
            : chilled
                ? new Vector3(0.08f, 0.34f, 0.58f)
                : isHovered
                    ? new Vector3(0.24f, 0.12f, 0.08f)
                    : Vector3.Zero;

        Color Tint(Color c)
        {
            if (flash) return Color.White;
            if (chilled) return Color.Lerp(c, new Color(110, 215, 255), 0.52f);
            return c;
        }

        float attackSwing = e.AttackAnimTimer > 0f ? MathF.Sin((e.AttackAnimTimer / 0.35f) * MathF.PI) * 1.35f : 0f;

        switch (e.Kind)
        {
            case EnemyKind.SkeletonWarrior:
                DrawSkeletonWarrior(root, stride, attackSwing, e.IsElite, Tint, emissive);
                break;

            case EnemyKind.CultistWarlock:
                DrawCultistWarlock(root, attackSwing, e.Id, totalTime, Tint, emissive);
                break;

            case EnemyKind.AbyssalBrute:
                DrawAbyssalBrute(root, stride, attackSwing, Tint, emissive);
                break;

            case EnemyKind.CryptWardenBoss:
                DrawCryptWardenBoss(root, stride, attackSwing, totalTime, Tint, emissive);
                break;
        }
    }

    private void DrawSkeletonWarrior(Matrix root, float stride, float attackSwing, bool isElite, Func<Color, Color> tint, Vector3 emissive)
    {
        Color bone = tint(isElite ? new Color(235, 212, 168) : new Color(218, 210, 192));
        Color darkBone = tint(new Color(142, 134, 120));
        Color rustMetal = tint(isElite ? new Color(196, 152, 78) : new Color(128, 118, 114));
        Color rag = tint(new Color(74, 58, 52));

        // Articulated bony legs (femur + knobby knee + tibia)
        void DrawBoneLeg(float sideX, float angle)
        {
            Matrix hip = Matrix.CreateRotationX(angle) * Matrix.CreateTranslation(sideX, 0.80f, 0f) * root;
            DrawLit(_limbMesh, Matrix.CreateScale(0.18f, 0.42f, 0.18f) * Matrix.CreateTranslation(0f, -0.20f, 0f) * hip, _boneTex, bone, emissive, 20f);
            DrawLit(_sphereMesh, Matrix.CreateScale(0.16f) * Matrix.CreateTranslation(0f, -0.40f, 0f) * hip, _boneTex, darkBone, emissive, 18f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.15f, 0.40f, 0.15f) * Matrix.CreateTranslation(0f, -0.60f, 0f) * hip, _boneTex, bone, emissive, 20f);
        }

        DrawBoneLeg(-0.17f, stride);
        DrawBoneLeg(0.17f, -stride);

        // Pelvis + tattered loincloth + spine column + 3 sculpted rib rings + clavicles
        DrawLit(_sphereMesh, Matrix.CreateScale(0.46f, 0.22f, 0.30f) * Matrix.CreateTranslation(0f, 0.82f, 0f) * root, _boneTex, darkBone, emissive, 18f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.32f, 0.42f, 0.06f) * Matrix.CreateRotationX(0.14f) * Matrix.CreateTranslation(0f, 0.64f, 0.16f) * root, _clothTex, rag, emissive, 8f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.14f, 0.66f, 0.14f) * Matrix.CreateTranslation(0f, 1.14f, -0.05f) * root, _boneTex, darkBone, emissive, 22f);

        for (int r = 0; r < 3; r++)
        {
            float y = 1.04f + r * 0.14f;
            float w = 0.50f + r * 0.06f;
            DrawLit(_cylinderMesh, Matrix.CreateScale(w, 0.08f, 0.32f) * Matrix.CreateTranslation(0f, y, 0.02f) * root, _boneTex, bone, emissive, 24f);
        }
        // Shoulder pauldrons (rusted scrap on one shoulder)
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.38f, 0.32f, 0.38f) * Matrix.CreateRotationZ(0.35f) * Matrix.CreateTranslation(-0.36f, 1.42f, 0f) * root, _metalTex, rustMetal, emissive, 48f);

        // Cervical spine + Sculpted Anatomical Skull (brow, recessed eye sockets, cheekbones, tapered mandible)
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.11f, 0.18f, 0.11f) * Matrix.CreateTranslation(0f, 1.50f, -0.02f) * root, _boneTex, darkBone, emissive, 20f);
        Matrix skull = Matrix.CreateTranslation(0f, 1.68f, 0.04f) * root;
        DrawLit(_skullMesh, Matrix.CreateScale(1.04f) * skull, _boneTex, bone, emissive, 30f);
        // Glowing emerald eyes recessed inside the sculpted orbital sockets
        DrawLit(_sphereMesh, Matrix.CreateScale(0.068f) * Matrix.CreateTranslation(-0.068f, 0.015f, 0.165f) * skull, _whiteTex, new Color(110, 255, 130), new Vector3(0.3f, 0.95f, 0.35f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.068f) * Matrix.CreateTranslation(0.068f, 0.015f, 0.165f) * skull, _whiteTex, new Color(110, 255, 130), new Vector3(0.3f, 0.95f, 0.35f));

        // Left arm + Iron-rimmed Buckler
        Matrix leftArm = Matrix.CreateRotationX(0.35f) * Matrix.CreateTranslation(-0.36f, 1.32f, 0.06f) * root;
        DrawLit(_limbMesh, Matrix.CreateScale(0.14f, 0.56f, 0.14f) * Matrix.CreateTranslation(0f, -0.24f, 0f) * leftArm, _boneTex, bone, emissive);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.56f, 0.09f, 0.56f) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateTranslation(-0.12f, -0.26f, 0.16f) * leftArm, _metalTex, rustMetal, emissive, 52f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.18f, 0.18f, 0.12f) * Matrix.CreateTranslation(-0.18f, -0.26f, 0.16f) * leftArm, _metalTex, new Color(175, 165, 150), emissive, 68f);

        // Right arm + Forged Notched Broadsword
        Matrix rightArm = Matrix.CreateRotationX(0.38f + attackSwing) * Matrix.CreateTranslation(0.36f, 1.32f, 0.08f) * root;
        DrawLit(_limbMesh, Matrix.CreateScale(0.14f, 0.56f, 0.14f) * Matrix.CreateTranslation(0f, -0.24f, 0f) * rightArm, _boneTex, bone, emissive);
        Matrix sword = Matrix.CreateScale(0.74f) * Matrix.CreateRotationX(0.3f) * Matrix.CreateTranslation(0f, -0.44f, 0.06f) * rightArm;
        DrawLit(_boxMesh, Matrix.CreateScale(0.42f, 0.08f, 0.08f) * Matrix.CreateTranslation(0f, 0.06f, 0f) * sword, _metalTex, rustMetal, emissive, 48f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateTranslation(0f, 0.08f, 0f) * sword, _metalTex, rustMetal, emissive, 62f);
    }

    private void DrawCultistWarlock(Matrix root, float attackSwing, int id, float totalTime, Func<Color, Color> tint, Vector3 emissive)
    {
        Color robe = tint(new Color(88, 28, 108));
        Color darkRobe = tint(new Color(46, 16, 62));
        Color goldTrim = new(215, 172, 84);
        Color arcane = new(215, 88, 255);

        // Flowing Pleated Cultist Robe + Waist Sash
        DrawLit(_robeMesh, Matrix.CreateScale(1.08f, 1.18f, 1.08f) * root, _clothTex, robe, emissive, 14f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.64f, 0.14f, 0.58f) * Matrix.CreateTranslation(0f, 1.06f, 0f) * root, _clothTex, goldTrim, emissive, 22f);

        // Upper Robed Torso + Layered Draped Shoulder Mantle/Cowl
        DrawLit(_torsoMesh, Matrix.CreateScale(0.76f, 0.64f, 0.72f) * Matrix.CreateTranslation(0f, 1.28f, 0f) * root, _clothTex, robe, emissive, 14f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.86f, 0.50f, 0.80f) * Matrix.CreateTranslation(0f, 1.44f, 0f) * root, _clothTex, darkRobe, emissive, 16f);

        // Sculpted Gothic Pointed Hood/Cowl + Recessed Shadowed Face + Glowing Violet Eyes
        Matrix hood = Matrix.CreateTranslation(0f, 1.74f, 0.02f) * root;
        DrawLit(_cultistHoodMesh, Matrix.CreateScale(1.12f) * hood, _clothTex, darkRobe, emissive, 14f);
        DrawLit(_skullMesh, Matrix.CreateScale(0.72f) * Matrix.CreateTranslation(0f, -0.02f, 0.04f) * hood, _whiteTex, new Color(10, 7, 16), specularPower: 8f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.065f) * Matrix.CreateTranslation(-0.062f, 0.005f, 0.185f) * hood, _whiteTex, arcane, new Vector3(0.85f, 0.28f, 1.0f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.065f) * Matrix.CreateTranslation(0.062f, 0.005f, 0.185f) * hood, _whiteTex, arcane, new Vector3(0.85f, 0.28f, 1.0f));

        // Sleeved Arms
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.56f, 0.24f) * Matrix.CreateRotationX(0.45f) * Matrix.CreateTranslation(-0.42f, 1.18f, 0.12f) * root, _clothTex, robe, emissive);
        Matrix staffArm = Matrix.CreateRotationX(0.25f + attackSwing * 0.5f) * Matrix.CreateTranslation(0.44f, 1.24f, 0.14f) * root;
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.56f, 0.24f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * staffArm, _clothTex, robe, emissive);

        // Gnarled Arcane Staff + Twin Horn Cradle + Levitating Faceted Crystal Orb
        Matrix staff = Matrix.CreateTranslation(0.06f, -0.12f, 0.16f) * staffArm;
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.085f, 2.05f, 0.085f) * Matrix.CreateTranslation(0f, 0.22f, 0f) * staff, _metalTex, new Color(78, 62, 54), emissive, 34f);
        DrawLit(_hornMesh, Matrix.CreateScale(0.45f) * Matrix.CreateTranslation(0f, 1.16f, 0f) * staff, _metalTex, goldTrim, emissive, 68f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.45f, 0.45f, 0.45f) * Matrix.CreateTranslation(0f, 1.16f, 0f) * staff, _metalTex, goldTrim, emissive, 68f);

        float orbBob = MathF.Sin(totalTime * 5f + id) * 0.07f;
        DrawLit(_crystalMesh,
            Matrix.CreateScale(0.42f) * Matrix.CreateRotationY(totalTime * 2.5f) * Matrix.CreateTranslation(0f, 1.22f + orbBob, 0f) * staff,
            _whiteTex, arcane, new Vector3(0.82f, 0.26f, 1.0f), 90f);
    }

    private void DrawAbyssalBrute(Matrix root, float stride, float attackSwing, Func<Color, Color> tint, Vector3 emissive)
    {
        Color hide = tint(new Color(175, 160, 165)); // Multiplied with dark magma-veined texture
        Color iron = tint(new Color(72, 68, 78));
        Color hornColor = tint(new Color(110, 88, 76));
        Vector3 magmaEmissive = emissive + new Vector3(0.22f, 0.07f, 0.02f);

        // Massive Muscular Legs + Spiked Iron Greaves
        void DrawBruteLeg(float sideX, float angle)
        {
            Matrix hip = Matrix.CreateRotationX(angle) * Matrix.CreateTranslation(sideX, 0.80f, 0f) * root;
            DrawLit(_limbMesh, Matrix.CreateScale(0.52f, 0.48f, 0.52f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * hip, _magmaSkinTex, hide, magmaEmissive, 22f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.44f, 0.44f, 0.44f) * Matrix.CreateTranslation(0f, -0.58f, 0.04f) * hip, _metalTex, iron, emissive, 48f);
        }

        DrawBruteLeg(-0.30f, stride * 0.8f);
        DrawBruteLeg(0.30f, -stride * 0.8f);

        // Hunched Hulking Torso (pitched forward slightly for menacing silhouette)
        Matrix torso = Matrix.CreateRotationX(0.18f) * Matrix.CreateTranslation(0f, 1.18f, 0.06f) * root;
        DrawLit(_torsoMesh, Matrix.CreateScale(1.48f, 1.10f, 1.32f) * torso, _magmaSkinTex, hide, magmaEmissive, 28f);
        // Iron war-belt
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.92f, 0.22f, 0.72f) * Matrix.CreateTranslation(0f, -0.36f, 0f) * torso, _metalTex, iron, emissive, 54f);
        // Dorsal obsidian spikes along hunched back
        DrawLit(_crystalMesh, Matrix.CreateScale(0.42f, 0.48f, 0.42f) * Matrix.CreateRotationX(-0.65f) * Matrix.CreateTranslation(-0.22f, 0.36f, -0.32f) * torso, _metalTex, iron, magmaEmissive);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.42f, 0.48f, 0.42f) * Matrix.CreateRotationX(-0.65f) * Matrix.CreateTranslation(0.22f, 0.36f, -0.32f) * torso, _metalTex, iron, magmaEmissive);

        // Sculpted Feral Demon Head (sloped sagittal crest, V-brow, jutting underbite, tusks, sweeping horns)
        Matrix head = Matrix.CreateTranslation(0f, 0.62f, 0.26f) * torso;
        DrawLit(_demonHeadMesh, Matrix.CreateScale(1.14f) * head, _magmaSkinTex, hide, magmaEmissive, 26f);
        // Glowing molten eyes set deep beneath the V-shaped brow
        DrawLit(_sphereMesh, Matrix.CreateScale(0.078f) * Matrix.CreateTranslation(-0.095f, 0.02f, 0.235f) * head, _whiteTex, new Color(255, 168, 48), new Vector3(1.0f, 0.48f, 0.10f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.078f) * Matrix.CreateTranslation(0.095f, 0.02f, 0.235f) * head, _whiteTex, new Color(255, 168, 48), new Vector3(1.0f, 0.48f, 0.10f));
        // Lower bone tusks jutting from the underbite jaw
        DrawLit(_hornMesh, Matrix.CreateScale(0.24f) * Matrix.CreateRotationX(0.32f) * Matrix.CreateTranslation(0.095f, -0.16f, 0.27f) * head, _boneTex, hornColor, emissive, 28f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.24f, 0.24f, 0.24f) * Matrix.CreateRotationX(0.32f) * Matrix.CreateTranslation(-0.095f, -0.16f, 0.27f) * head, _boneTex, hornColor, emissive, 28f);
        // Sweeping Twin Curved Demon Horns
        DrawLit(_hornMesh, Matrix.CreateScale(0.95f) * Matrix.CreateRotationZ(-0.22f) * Matrix.CreateTranslation(0.18f, 0.14f, 0.02f) * head, _boneTex, hornColor, emissive, 34f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.95f, 0.95f, 0.95f) * Matrix.CreateRotationZ(0.22f) * Matrix.CreateTranslation(-0.18f, 0.14f, 0.02f) * head, _boneTex, hornColor, emissive, 34f);

        // Massive Muscular Arms + Iron Wrist Shackles + Flanged Obsidian War-Maul
        Matrix leftArm = Matrix.CreateRotationX(0.22f - stride * 0.4f) * Matrix.CreateTranslation(-0.74f, 0.34f, 0.06f) * torso;
        DrawLit(_limbMesh, Matrix.CreateScale(0.46f, 0.52f, 0.46f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * leftArm, _magmaSkinTex, hide, magmaEmissive);
        DrawLit(_limbMesh, Matrix.CreateScale(0.40f, 0.48f, 0.40f) * Matrix.CreateTranslation(0f, -0.62f, 0.06f) * leftArm, _metalTex, iron, emissive, 54f);

        Matrix rightArm = Matrix.CreateRotationX(0.28f + attackSwing) * Matrix.CreateTranslation(0.74f, 0.34f, 0.08f) * torso;
        DrawLit(_limbMesh, Matrix.CreateScale(0.46f, 0.52f, 0.46f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * rightArm, _magmaSkinTex, hide, magmaEmissive);
        DrawLit(_limbMesh, Matrix.CreateScale(0.40f, 0.48f, 0.40f) * Matrix.CreateTranslation(0f, -0.62f, 0.06f) * rightArm, _metalTex, iron, emissive, 54f);

        Matrix maul = Matrix.CreateRotationX(0.42f) * Matrix.CreateTranslation(0f, -0.78f, 0.14f) * rightArm;
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.14f, 1.72f, 0.14f) * Matrix.CreateTranslation(0f, 0.48f, 0f) * maul, _metalTex, iron, emissive, 52f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.56f, 0.54f, 0.56f) * Matrix.CreateTranslation(0f, 1.38f, 0f) * maul, _magmaSkinTex, hide, new Vector3(0.55f, 0.18f, 0.05f), 40f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.45f, 0.45f, 0.45f) * Matrix.CreateTranslation(0f, 1.62f, 0f) * maul, _metalTex, iron, new Vector3(0.45f, 0.14f, 0.04f));
    }

    private void DrawCryptWardenBoss(Matrix root, float stride, float attackSwing, float totalTime, Func<Color, Color> tint, Vector3 emissive)
    {
        Color plate = tint(new Color(66, 62, 82));
        Color gold = tint(new Color(235, 184, 78));
        Color crimsonCloth = tint(new Color(132, 22, 32));
        Color skullBone = tint(new Color(224, 214, 196));
        Color bladeGlow = new(255, 78, 48);

        // Pleated Royal Battle-Skirt over armored boots
        DrawLit(_robeMesh, Matrix.CreateScale(1.18f, 1.12f, 1.12f) * root, _clothTex, crimsonCloth, emissive, 14f);
        DrawLit(_limbMesh, Matrix.CreateScale(0.32f, 0.52f, 0.32f) * Matrix.CreateRotationX(stride * 0.6f) * Matrix.CreateTranslation(-0.24f, 0.38f, 0.06f) * root, _metalTex, plate, emissive, 64f);
        DrawLit(_limbMesh, Matrix.CreateScale(0.32f, 0.52f, 0.32f) * Matrix.CreateRotationX(-stride * 0.6f) * Matrix.CreateTranslation(0.24f, 0.38f, 0.06f) * root, _metalTex, plate, emissive, 64f);

        // Towering Sculpted Dread-Plate Cuirass + Gilded Chest Emblem
        Matrix upper = Matrix.CreateTranslation(0f, 1.06f, 0f) * root;
        DrawLit(_torsoMesh, Matrix.CreateScale(1.24f, 1.04f, 1.12f) * Matrix.CreateTranslation(0f, 0.38f, 0f) * upper, _metalTex, plate, emissive, 80f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.48f, 0.36f, 0.18f) * Matrix.CreateTranslation(0f, 0.34f, 0.36f) * upper, _whiteTex, bladeGlow, new Vector3(0.95f, 0.25f, 0.12f), 90f);

        // Massive Tiered Spiked Pauldrons
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.82f, 0.70f, 0.82f) * Matrix.CreateRotationZ(0.38f) * Matrix.CreateTranslation(-0.68f, 0.76f, 0f) * upper, _metalTex, plate, emissive, 82f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.82f, 0.70f, 0.82f) * Matrix.CreateRotationZ(-0.38f) * Matrix.CreateTranslation(0.68f, 0.76f, 0f) * upper, _metalTex, plate, emissive, 82f);
        DrawLit(_hornMesh, Matrix.CreateScale(0.75f) * Matrix.CreateRotationZ(-0.4f) * Matrix.CreateTranslation(0.76f, 0.86f, 0f) * upper, _metalTex, gold, emissive, 88f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.75f, 0.75f, 0.75f) * Matrix.CreateRotationZ(0.4f) * Matrix.CreateTranslation(-0.76f, 0.86f, 0f) * upper, _metalTex, gold, emissive, 88f);

        // Armored Gorget + Sculpted Dread Skull + Gilded Spiked Crown + Burning Crimson Eyes
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.36f, 0.20f, 0.36f) * Matrix.CreateTranslation(0f, 0.94f, 0.02f) * upper, _metalTex, plate, emissive, 74f);
        Matrix head = Matrix.CreateTranslation(0f, 1.16f, 0.04f) * upper;
        DrawLit(_skullMesh, Matrix.CreateScale(1.24f, 1.28f, 1.24f) * head, _boneTex, skullBone, emissive, 34f);
        DrawLit(_crownMesh, Matrix.CreateScale(0.80f) * Matrix.CreateTranslation(0f, 0.17f, -0.01f) * head, _metalTex, gold, new Vector3(0.42f, 0.28f, 0.06f), 92f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.085f) * Matrix.CreateTranslation(-0.085f, 0.02f, 0.205f) * head, _whiteTex, bladeGlow, new Vector3(1.0f, 0.24f, 0.14f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.085f) * Matrix.CreateTranslation(0.085f, 0.02f, 0.205f) * head, _whiteTex, bladeGlow, new Vector3(1.0f, 0.24f, 0.14f));

        // Billowing Tattered Royal Mantle
        float capeWave = MathF.Sin(totalTime * 3.2f) * 0.10f;
        Matrix cape = Matrix.CreateRotationX(-(0.28f + capeWave)) * Matrix.CreateTranslation(0f, 0.74f, -0.34f) * upper;
        DrawLit(_boxMesh, Matrix.CreateScale(1.08f, 1.25f, 0.06f) * Matrix.CreateTranslation(0f, -0.62f, 0f) * cape, _clothTex, crimsonCloth, emissive, 14f);

        // Left Armored Arm
        Matrix leftArm = Matrix.CreateRotationX(0.30f) * Matrix.CreateTranslation(-0.68f, 0.58f, 0.06f) * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.34f, 0.68f, 0.34f) * Matrix.CreateTranslation(0f, -0.30f, 0f) * leftArm, _metalTex, plate, emissive, 74f);

        // Right Arm + Giant Runic Executioner Greatsword
        Matrix rightArm = Matrix.CreateRotationX(0.32f + attackSwing) * Matrix.CreateTranslation(0.68f, 0.58f, 0.10f) * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.34f, 0.68f, 0.34f) * Matrix.CreateTranslation(0f, -0.30f, 0f) * rightArm, _metalTex, plate, emissive, 74f);

        Matrix sword = Matrix.CreateScale(1.38f) * Matrix.CreateRotationX(0.32f) * Matrix.CreateTranslation(0f, -0.64f, 0.12f) * rightArm;
        DrawLit(_boxMesh, Matrix.CreateScale(0.68f, 0.10f, 0.12f) * Matrix.CreateTranslation(0f, 0.14f, 0f) * sword, _metalTex, gold, new Vector3(0.35f, 0.22f, 0.05f), 88f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateTranslation(0f, 0.16f, 0f) * sword, _metalTex, bladeGlow, new Vector3(0.88f, 0.22f, 0.12f), 96f);
    }

    private void DrawLootModels(CombatSystem combat, float totalTime)
    {
        foreach (var drop in combat.LootDrops)
        {
            float hover = drop.Landed ? MathF.Sin(totalTime * 3.4f + drop.Position.X) * 0.12f + 0.36f : 0.26f;
            float spin = totalTime * 1.9f + drop.Position.Z;
            Color c = drop.Item.RarityColor;

            Matrix world = Matrix.CreateRotationY(spin) * Matrix.CreateTranslation(drop.Position + Vector3.Up * hover);

            switch (drop.Item.Slot)
            {
                case EquipSlot.Weapon:
                    DrawLit(_greatswordBladeMesh, Matrix.CreateScale(0.55f) * Matrix.CreateRotationZ(0.65f) * world, _metalTex, c, c.ToVector3() * 0.45f, 88f);
                    break;
                case EquipSlot.Armor:
                    DrawLit(_torsoMesh, Matrix.CreateScale(0.52f) * world, _metalTex, c, c.ToVector3() * 0.42f, 76f);
                    break;
                default:
                    DrawLit(_crystalMesh, Matrix.CreateScale(0.58f) * world, _whiteTex, c, c.ToVector3() * 0.60f, 92f);
                    break;
            }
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

            DrawLit(_sphereMesh, world, _magmaSkinTex, new Color(255, 138, 52), new Vector3(1.0f, 0.45f, 0.12f), 20f);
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

            DrawUnlit(_ringMesh, Matrix.CreateScale(z.Radius) * Matrix.CreateTranslation(z.Position.X, y, z.Position.Z), _whiteTex, z.Color, 0.85f);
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
            float pulse = 0.88f + MathF.Sin(totalTime * 13f + b.Position.X) * 0.12f;

            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(5.6f * pulse, 1f, 5.6f * pulse) * Matrix.CreateTranslation(b.Position.X, b.Position.Y + 0.06f, b.Position.Z),
                _radialGlowTex, new Color(255, 152, 64), 0.46f);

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
        DrawUnlit(_ringMesh,
            Matrix.CreateScale(0.95f) * Matrix.CreateTranslation(combat.Player.Position + Vector3.Up * 0.07f),
            _whiteTex, new Color(110, 195, 255), 0.42f);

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
        foreach (var slash in combat.SlashArcs)
        {
            float t = slash.Elapsed / slash.Duration;
            float scale = slash.Scale * MathHelper.Lerp(0.75f, 1.15f, t);
            Matrix world = Matrix.CreateScale(scale)
                * Matrix.CreateRotationY(slash.Yaw - MathHelper.PiOver2)
                * Matrix.CreateTranslation(slash.Position);
            DrawUnlit(_slashMesh, world, _whiteTex, slash.Color, (1f - t) * 0.88f);
        }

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

            DrawUnlit(_quadDiscMesh,
                Matrix.CreateScale(1.15f * beamWidth, 1f, 1.15f * beamWidth) * Matrix.CreateTranslation(drop.Position.X, drop.GroundY + 0.06f, drop.Position.Z),
                _radialGlowTex, c, 0.55f * pulse);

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

    private void DrawLit(MeshData mesh, Matrix world, Texture2D texture, Color diffuse, Vector3? emissive = null, float specularPower = 24f, float? specularIntensity = null)
    {
        // Scale specular reflectance by surface roughness so cloth, bone, stone, and skin stay matte
        // while steel and gilded metal retain only a restrained metallic sheen.
        float spec = specularIntensity ?? specularPower switch
        {
            <= 20f => 0.025f,
            <= 40f => 0.07f,
            <= 75f => 0.22f,
            _ => 0.36f
        };

        _litEffect.World = world;
        _litEffect.Texture = texture;
        _litEffect.DiffuseColor = diffuse.ToVector3();
        _litEffect.EmissiveColor = emissive ?? Vector3.Zero;
        _litEffect.SpecularColor = new Vector3(spec);
        _litEffect.SpecularPower = MathF.Max(specularPower, 24f);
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

        _torsoMesh.Dispose();
        _limbMesh.Dispose();
        _robeMesh.Dispose();
        _pauldronMesh.Dispose();
        _hornMesh.Dispose();
        _greatswordBladeMesh.Dispose();
        _kiteShieldMesh.Dispose();
        _crownMesh.Dispose();
        _knightHelmMesh.Dispose();
        _skullMesh.Dispose();
        _cultistHoodMesh.Dispose();
        _demonHeadMesh.Dispose();

        _whiteTex.Dispose();
        _floorTex.Dispose();
        _wallTex.Dispose();
        _runeTex.Dispose();
        _metalTex.Dispose();
        _clothTex.Dispose();
        _boneTex.Dispose();
        _magmaSkinTex.Dispose();
        _radialGlowTex.Dispose();
    }
}
