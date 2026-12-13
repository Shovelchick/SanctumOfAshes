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
    private readonly MeshData _townFloorMesh;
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
    private readonly MeshData _townWallBayMesh;
    private readonly MeshData _outerWallBayMesh;
    private readonly MeshData _wallButtressMesh;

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

    // Procedural textures (always available as default / fallback)
    private readonly Texture2D _whiteTex;
    private readonly Texture2D _procFloorTex;
    private readonly Texture2D _procWildernessTex;
    private readonly Texture2D _procTimberTex;
    private readonly Texture2D _procWallTex;
    private readonly Texture2D _procRuneTex;
    private readonly Texture2D _procMetalTex;
    private readonly Texture2D _procClothTex;
    private readonly Texture2D _procBoneTex;
    private readonly Texture2D _procMagmaSkinTex;
    private readonly Texture2D _radialGlowTex;

    // Optional Fancy image textures loaded from Assets/Fancy/
    private readonly Texture2D? _fancyFloorTex;
    private readonly Texture2D? _fancyWildernessTex;
    private readonly Texture2D? _fancyTimberTex;
    private readonly Texture2D? _fancyHouseWallTex;
    private readonly Texture2D? _fancyRoofTex;
    private readonly Texture2D? _fancyWallTex;
    private readonly Texture2D? _fancyRuneTex;
    private readonly Texture2D? _fancyMetalTex;
    private readonly Texture2D? _fancyClothTex;
    private readonly Texture2D? _fancyLeatherTex;
    private readonly Texture2D? _fancySkinTex;
    private readonly Texture2D? _fancyBoneTex;
    private readonly Texture2D? _fancyMagmaSkinTex;

    // Active texture pointers switched live between Procedural and Fancy modes
    private bool _isFancyMode;
    private Texture2D _floorTex;
    private Texture2D _wildernessTex;
    private Texture2D _timberTex;
    private Texture2D _houseWallTex;
    private Texture2D _roofTex;
    private Texture2D _wallTex;
    private Texture2D _runeTex;
    private Texture2D _metalTex;
    private Texture2D _clothTex;
    private Texture2D _leatherTex;
    private Texture2D _skinTex;
    private Texture2D _boneTex;
    private Texture2D _magmaSkinTex;

    public WorldRenderer(GraphicsDevice device)
    {
        _device = device;

        _whiteTex = ProceduralTextureFactory.CreateWhitePixel(device);
        _procFloorTex = ProceduralTextureFactory.CreateDungeonFloor(device, 512);
        _procWildernessTex = ProceduralTextureFactory.CreateWildernessFloor(device, 512);
        _procTimberTex = ProceduralTextureFactory.CreateTimberPlanks(device, 256);
        _procWallTex = ProceduralTextureFactory.CreateStoneWall(device, 512);
        _procRuneTex = ProceduralTextureFactory.CreateSanctuaryRuneDisc(device, 512);
        _procMetalTex = ProceduralTextureFactory.CreateMetalArmor(device, 256);
        _procClothTex = ProceduralTextureFactory.CreateClothFabric(device, 256);
        _procBoneTex = ProceduralTextureFactory.CreateAgedBone(device, 256);
        _procMagmaSkinTex = ProceduralTextureFactory.CreateDemonMagmaSkin(device, 256);
        _radialGlowTex = ProceduralTextureFactory.CreateRadialGlow(device, 128, 2.0f);

        _fancyFloorTex = FancyAssetLoader.TryLoadTexture(device, "floor.png");
        _fancyWildernessTex = FancyAssetLoader.TryLoadTexture(device, "wilderness.png");
        _fancyTimberTex = FancyAssetLoader.TryLoadTexture(device, "timber.png");
        _fancyHouseWallTex = FancyAssetLoader.TryLoadTexture(device, "house_wall.png");
        _fancyRoofTex = FancyAssetLoader.TryLoadTexture(device, "roof.png");
        _fancyWallTex = FancyAssetLoader.TryLoadTexture(device, "wall.png");
        _fancyRuneTex = FancyAssetLoader.TryLoadTexture(device, "rune.png");
        _fancyMetalTex = FancyAssetLoader.TryLoadTexture(device, "metal.png");
        _fancyClothTex = FancyAssetLoader.TryLoadTexture(device, "cloth.png");
        _fancyLeatherTex = FancyAssetLoader.TryLoadTexture(device, "leather.png");
        _fancySkinTex = FancyAssetLoader.TryLoadTexture(device, "skin.png");
        _fancyBoneTex = FancyAssetLoader.TryLoadTexture(device, "bone.png");
        _fancyMagmaSkinTex = FancyAssetLoader.TryLoadTexture(device, "magma_skin.png");

        _floorTex = _procFloorTex;
        _wildernessTex = _procWildernessTex;
        _timberTex = _procTimberTex;
        _houseWallTex = _procTimberTex;
        _roofTex = _procTimberTex;
        _wallTex = _procWallTex;
        _runeTex = _procRuneTex;
        _metalTex = _procMetalTex;
        _clothTex = _procClothTex;
        _leatherTex = _procClothTex;
        _skinTex = _procClothTex;
        _boneTex = _procBoneTex;
        _magmaSkinTex = _procMagmaSkinTex;

        _floorMesh = ProceduralMeshFactory.CreateFloorQuad(device, GameConfig.WorldHalfSize * 2f + 16f, 44f);
        _townFloorMesh = ProceduralMeshFactory.CreateFloorQuad(device, 46f, 9f);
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
        _townWallBayMesh = ProceduralMeshFactory.CreateReliefStoneWallBay(device, length: 4.65f, height: 4.0f, thickness: 1.6f, withBattlements: true);
        _outerWallBayMesh = ProceduralMeshFactory.CreateReliefStoneWallBay(device, length: 6.0f, height: 6.0f, thickness: 2.2f, withBattlements: false);
        _wallButtressMesh = ProceduralMeshFactory.CreateStoneButtress(device, width: 0.92f, height: 4.18f, depth: 2.26f);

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

    private void SelectActiveTextures(GraphicsStyleOption style)
    {
        bool fancy = style == GraphicsStyleOption.Fancy;
        _isFancyMode = fancy;
        _floorTex = (fancy ? _fancyFloorTex : null) ?? _procFloorTex;
        _wildernessTex = (fancy ? _fancyWildernessTex : null) ?? _procWildernessTex;
        _timberTex = (fancy ? _fancyTimberTex : null) ?? _procTimberTex;
        _houseWallTex = (fancy ? _fancyHouseWallTex : null) ?? _timberTex;
        _roofTex = (fancy ? _fancyRoofTex : null) ?? _timberTex;
        _wallTex = (fancy ? _fancyWallTex : null) ?? _procWallTex;
        _runeTex = (fancy ? _fancyRuneTex : null) ?? _procRuneTex;
        _metalTex = (fancy ? _fancyMetalTex : null) ?? _procMetalTex;
        _clothTex = (fancy ? _fancyClothTex : null) ?? _procClothTex;
        _leatherTex = (fancy ? _fancyLeatherTex : null) ?? _procClothTex;
        _skinTex = (fancy ? _fancySkinTex : null) ?? _procClothTex;
        _boneTex = (fancy ? _fancyBoneTex : null) ?? _procBoneTex;
        _magmaSkinTex = (fancy ? _fancyMagmaSkinTex : null) ?? _procMagmaSkinTex;
    }

    public void DrawWorld(IsometricCamera camera, ArenaMap map, CombatSystem combat, GameSettings settings, float totalTime)
    {
        SelectActiveTextures(settings.GraphicsStyle);
        ConfigureLighting(camera, settings, totalTime);
        Vector3 focus = camera.Target;

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;
        _device.SamplerStates[0] = SamplerState.AnisotropicWrap;

        // 1. Opaque 3D Overworld, Town Architecture, Roads, Forest & Ruins
        DrawArena(map, focus, totalTime);

        // 2. Opaque 3D Sculpted Characters, Town NPCs, Monsters, Loot Models, Meteors
        DrawHero(combat, totalTime);
        DrawTownNpcs(map, combat, focus, totalTime);
        foreach (var enemy in combat.Enemies)
        {
            if (!IsVisible(enemy.Position, focus, 66f)) continue;
            DrawEnemy(enemy, enemy == combat.HoveredEnemy, totalTime);
        }
        DrawLootModels(combat, focus, totalTime);
        DrawHealthGlobes(combat, focus, totalTime);
        DrawMeteors(combat, totalTime);

        // 3. Soft Grounded Shadows & Telegraphs (Alpha Blended, No Depth Write)
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.SamplerStates[0] = SamplerState.LinearClamp;

        DrawGroundedShadows(map, combat, focus);
        DrawTelegraphsAndRipples(combat, map, totalTime);

        // 4. Additive Emissive VFX (Brazier Flames, Light Pools, Slash Arcs, Frost Nova, Loot Beams, Particles)
        _device.BlendState = BlendState.Additive;
        DrawBrazierFlamesAndPools(map, focus, totalTime);
        DrawHeroAuraAndSelection(map, combat, focus, totalTime);
        DrawCombatEffects(combat, totalTime);
        DrawLootBeams(combat, focus, totalTime);
        DrawParticles(combat, focus);

        // Restore defaults for 2D SpriteBatch HUD
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullCounterClockwise;
    }

    private static bool IsVisible(Vector3 pos, Vector3 focus, float maxDist = 68f)
    {
        float dx = pos.X - focus.X;
        float dz = pos.Z - focus.Z;
        return dx * dx + dz * dz <= maxDist * maxDist;
    }

    private void ConfigureLighting(IsometricCamera camera, GameSettings settings, float totalTime)
    {
        float flicker = 0.95f + MathF.Sin(totalTime * 11.3f) * 0.03f + MathF.Sin(totalTime * 19.7f) * 0.02f;
        float brightness = settings.Brightness;

        _litEffect.View = camera.View;
        _litEffect.Projection = camera.Projection;
        _litEffect.FogEnabled = settings.AtmosphericFog;
        _litEffect.AmbientLightColor = GameConfig.AmbientLightColor.ToVector3() * brightness;

        // Key light: brighter warm gothic torchlight with restrained specular to avoid plastic glare
        _litEffect.DirectionalLight0.Enabled = true;
        _litEffect.DirectionalLight0.Direction = Vector3.Normalize(new Vector3(-0.55f, -0.82f, -0.42f));
        _litEffect.DirectionalLight0.DiffuseColor = new Vector3(1.22f, 1.02f, 0.82f) * flicker * brightness;
        _litEffect.DirectionalLight0.SpecularColor = new Vector3(0.32f, 0.27f, 0.22f) * flicker;

        // Rim light: brighter cool moonlit fill from behind with subtle specular
        _litEffect.DirectionalLight1.Enabled = true;
        _litEffect.DirectionalLight1.Direction = Vector3.Normalize(new Vector3(0.62f, -0.45f, 0.64f));
        _litEffect.DirectionalLight1.DiffuseColor = new Vector3(0.50f, 0.60f, 0.90f) * brightness;
        _litEffect.DirectionalLight1.SpecularColor = new Vector3(0.14f, 0.18f, 0.30f);

        // Warm ground bounce to lift shadowed undersides
        _litEffect.DirectionalLight2.Enabled = true;
        _litEffect.DirectionalLight2.Direction = Vector3.Normalize(new Vector3(0.1f, 0.95f, -0.25f));
        _litEffect.DirectionalLight2.DiffuseColor = new Vector3(0.32f, 0.26f, 0.26f) * brightness;
        _litEffect.DirectionalLight2.SpecularColor = Vector3.Zero;

        _unlitEffect.View = camera.View;
        _unlitEffect.Projection = camera.Projection;
        _unlitEffect.FogEnabled = settings.AtmosphericFog;
    }

    private void DrawArena(ArenaMap map, Vector3 focus, float totalTime)
    {
        // 1. Expansive wilderness ground
        DrawLit(_floorMesh, Matrix.Identity, _wildernessTex, new Color(230, 232, 226), specularPower: 12f);

        // 2. Cobblestone town square of Ashehaven + glowing Waypoint pad at (0, 0)
        if (IsVisible(Vector3.Zero, focus, 94f))
        {
            DrawLit(_townFloorMesh, Matrix.CreateTranslation(0f, 0.018f, 0f), _floorTex, new Color(242, 238, 246), specularPower: 14f);

            float wpPulse = 0.85f + MathF.Sin(totalTime * 2.6f) * 0.15f;
            DrawLit(_cylinderMesh,
                Matrix.CreateScale(GameConfig.WaypointRadius * 2.05f, 0.14f, GameConfig.WaypointRadius * 2.05f) * Matrix.CreateTranslation(0f, 0.07f, 0f),
                _wallTex, new Color(204, 206, 220), specularPower: 16f);
            DrawLit(_quadDiscMesh,
                Matrix.CreateScale(GameConfig.WaypointRadius * 0.94f, 1f, GameConfig.WaypointRadius * 0.94f) * Matrix.CreateTranslation(0f, 0.155f, 0f),
                _runeTex, new Color(155, 228, 255),
                emissive: new Vector3(0.16f, 0.42f, 0.62f) * wpPulse,
                specularPower: 18f);
        }

        // 3. Interconnecting roads
        foreach (var road in map.Roads)
        {
            float cullR = MathF.Max(road.Size.X, road.Size.Z) * 0.5f + 68f;
            if (!IsVisible(road.Center, focus, cullR)) continue;
            DrawLit(_boxMesh,
                Matrix.CreateScale(road.Size.X, 0.04f, road.Size.Z) * Matrix.CreateTranslation(road.Center.X, 0.012f, road.Center.Z),
                _floorTex, road.Tint, specularPower: 12f);
        }

        // 4. Northern Ruined Cathedral raised stone dais + crimson-gold boss rune disc
        Vector3 cathedral = map.CathedralCenter;
        if (IsVisible(cathedral, focus, 80f))
        {
            float daisY = GameConfig.SanctuaryHeight * 0.5f;
            DrawLit(_sanctuaryDiscMesh, Matrix.CreateTranslation(cathedral.X, daisY, cathedral.Z), _wallTex, new Color(224, 220, 234), specularPower: 16f);

            float runePulse = 0.85f + MathF.Sin(totalTime * 2.2f) * 0.15f;
            DrawLit(
                _quadDiscMesh,
                Matrix.CreateScale(GameConfig.SanctuaryRadius * 0.96f, 1f, GameConfig.SanctuaryRadius * 0.96f)
                * Matrix.CreateTranslation(cathedral.X, GameConfig.SanctuaryHeight + 0.02f, cathedral.Z),
                _runeTex,
                Color.White,
                emissive: new Vector3(0.42f, 0.22f, 0.09f) * runePulse,
                specularPower: 18f);
        }

        // 5. Fortified town walls & outer world perimeter walls (3D carved masonry relief bays + mortar core + buttresses)
        foreach (var wall in map.Walls)
        {
            float cullR = MathF.Max(wall.Size.X, wall.Size.Z) * 0.5f + 72f;
            if (!IsVisible(wall.Center, focus, cullR)) continue;
            DrawReliefWallSegment(wall, focus);
        }

        // 6. Ashehaven medieval town buildings
        foreach (var b in map.Buildings)
        {
            if (!IsVisible(b.Position, focus, 72f)) continue;
            DrawBuilding(b);
        }

        // 7. Wilderness pine forests & gnarled dead trees
        foreach (var tree in map.Trees)
        {
            if (!IsVisible(tree.Position, focus, 68f)) continue;
            DrawTree(tree);
        }

        // 8. Gatehouse pillars, forest shrine columns, and cathedral colonnade
        foreach (var p in map.Pillars)
        {
            if (!IsVisible(p.Position, focus, 68f)) continue;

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

        // 9. Flaming braziers
        foreach (var b in map.Braziers)
        {
            if (!IsVisible(b.Position, focus, 68f)) continue;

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

        // 10. Graveyard sarcophagi & stone props
        foreach (var prop in map.Props)
        {
            if (!IsVisible(prop.Position, focus, 68f)) continue;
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

    private void DrawReliefWallSegment(WallSegment wall, Vector3 focus)
    {
        bool alongX = wall.Size.X >= wall.Size.Z;
        float totalLen = alongX ? wall.Size.X : wall.Size.Z;
        float wallThick = alongX ? wall.Size.Z : wall.Size.X;
        float wallH = wall.Size.Y;
        Matrix rot = alongX ? Matrix.Identity : Matrix.CreateRotationY(MathHelper.PiOver2);

        // 1. Solid recessed mortar core strictly bounded between plinth top and coping bottom (zero coplanar Z-fighting)
        float coreBottomY = MathF.Min(0.64f, wallH * 0.16f) - 0.02f;
        float coreTopY = wallH - 0.30f;
        float coreH = MathF.Max(0.4f, coreTopY - coreBottomY);
        float coreThick = MathF.Max(0.2f, wallThick - 0.22f);
        Vector3 coreSize = alongX
            ? new Vector3(wall.Size.X - 0.04f, coreH, coreThick)
            : new Vector3(coreThick, coreH, wall.Size.Z - 0.04f);
        Color mortarTint = wall.IsTownWall ? new Color(134, 132, 144) : new Color(122, 120, 134);
        DrawLit(_boxMesh, Matrix.CreateScale(coreSize) * Matrix.CreateTranslation(wall.Center.X, coreBottomY + coreH * 0.5f, wall.Center.Z), _wallTex, mortarTint, specularPower: 10f);

        // 2. Tile 3D relief masonry bays along the wall span with per-bay visibility culling
        MeshData bayMesh = wall.IsTownWall ? _townWallBayMesh : _outerWallBayMesh;
        float refLen = wall.IsTownWall ? 4.65f : 6.0f;
        float refH = wall.IsTownWall ? 4.0f : 6.0f;
        float refThick = wall.IsTownWall ? 1.6f : 2.2f;

        int bayCount = Math.Max(1, (int)MathF.Round(totalLen / refLen));
        float bayLen = totalLen / bayCount;
        Matrix bayScale = Matrix.CreateScale(bayLen / refLen, wallH / refH, wallThick / refThick);

        for (int i = 0; i < bayCount; i++)
        {
            float offset = -totalLen * 0.5f + (i + 0.5f) * bayLen;
            Vector3 bayPos = alongX
                ? new Vector3(wall.Center.X + offset, 0f, wall.Center.Z)
                : new Vector3(wall.Center.X, 0f, wall.Center.Z + offset);

            if (!IsVisible(bayPos, focus, 72f)) continue;

            Color stoneTint = wall.IsTownWall
                ? (i % 2 == 0 ? new Color(228, 224, 232) : new Color(216, 214, 224))
                : (i % 2 == 0 ? new Color(198, 196, 210) : new Color(188, 186, 202));
            DrawLit(bayMesh, bayScale * rot * Matrix.CreateTranslation(bayPos), _wallTex, stoneTint, specularPower: 14f);
        }

        // 3. Carved stone buttress piers at regular intervals along Ashehaven's town walls
        if (wall.IsTownWall && bayCount >= 2)
        {
            for (int i = 2; i < bayCount; i += 2)
            {
                float jointOffset = -totalLen * 0.5f + i * bayLen;
                Vector3 pierPos = alongX
                    ? new Vector3(wall.Center.X + jointOffset, 0f, wall.Center.Z)
                    : new Vector3(wall.Center.X, 0f, wall.Center.Z + jointOffset);

                if (!IsVisible(pierPos, focus, 72f)) continue;
                DrawLit(_wallButtressMesh, rot * Matrix.CreateTranslation(pierPos), _wallTex, new Color(210, 208, 220), specularPower: 14f);
            }
        }
    }

    private void DrawBuilding(BuildingProp b)
    {
        Matrix rot = Matrix.CreateRotationY(b.Yaw);
        Vector3 pos = b.Position;
        float w = b.Size.X;
        float h = b.Size.Y;
        float d = b.Size.Z;

        // Stone foundation base
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 0.42f, 0.78f, d + 0.42f) * rot * Matrix.CreateTranslation(pos + Vector3.Up * 0.39f),
            _wallTex, new Color(188, 186, 198), specularPower: 12f);

        bool fancyHouseWalls = _houseWallTex == _fancyHouseWallTex && _fancyHouseWallTex is not null;
        bool fancyRoof = _roofTex == _fancyRoofTex && _fancyRoofTex is not null;
        bool fancyTimber = _timberTex == _fancyTimberTex && _fancyTimberTex is not null;

        // Main timber-framed walls (dedicated Tudor plaster/timber texture in Fancy mode)
        float wallH = h - 0.65f;
        Color wallColor = fancyHouseWalls ? Color.Lerp(Color.White, b.WallTint, 0.22f) : b.WallTint;
        DrawLit(_boxMesh,
            Matrix.CreateScale(w, wallH, d) * rot * Matrix.CreateTranslation(pos + Vector3.Up * (0.72f + wallH * 0.5f)),
            _houseWallTex, wallColor, specularPower: 12f);

        // Dark oak corner posts
        Color beamCol = fancyTimber ? new Color(188, 168, 152) : new Color(78, 56, 44);
        float hx = w * 0.5f;
        float hz = d * 0.5f;
        Vector3[] corners = [new(-hx, 0, -hz), new(hx, 0, -hz), new(-hx, 0, hz), new(hx, 0, hz)];
        foreach (var c in corners)
        {
            DrawLit(_boxMesh,
                Matrix.CreateScale(0.32f, h, 0.32f) * Matrix.CreateTranslation(c + Vector3.Up * (h * 0.5f)) * rot * Matrix.CreateTranslation(pos),
                _timberTex, beamCol, specularPower: 12f);
        }

        // Pitched gable roof (dedicated slate shingle texture in Fancy mode)
        float roofBaseY = h + 0.05f;
        float slopeSpan = d * 0.64f;
        float slopePitch = 0.46f;
        Color roofColor = fancyRoof ? Color.Lerp(Color.White, b.RoofTint, 0.28f) : b.RoofTint;
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 0.9f, 0.28f, slopeSpan)
            * Matrix.CreateRotationX(slopePitch)
            * Matrix.CreateTranslation(0f, roofBaseY + d * 0.14f, d * 0.27f)
            * rot * Matrix.CreateTranslation(pos),
            _roofTex, roofColor, specularPower: 16f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 0.9f, 0.28f, slopeSpan)
            * Matrix.CreateRotationX(-slopePitch)
            * Matrix.CreateTranslation(0f, roofBaseY + d * 0.14f, -d * 0.27f)
            * rot * Matrix.CreateTranslation(pos),
            _roofTex, roofColor, specularPower: 16f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(w + 1.05f, 0.34f, 0.38f)
            * Matrix.CreateTranslation(0f, roofBaseY + d * 0.28f, 0f)
            * rot * Matrix.CreateTranslation(pos),
            _timberTex, beamCol, specularPower: 14f);

        // Stone chimney
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.95f, 2.3f, 0.95f)
            * Matrix.CreateTranslation(w * 0.28f, roofBaseY + 0.9f, -d * 0.16f)
            * rot * Matrix.CreateTranslation(pos),
            _wallTex, new Color(218, 216, 224), specularPower: 12f);

        // Door & warm glowing windows facing Ashehaven plaza
        float frontSign = pos.Z < 0f ? 1f : -1f;
        float frontZ = frontSign * (d * 0.5f + 0.05f);
        Color doorColor = fancyTimber ? new Color(192, 166, 144) : new Color(86, 56, 38);
        DrawLit(_boxMesh,
            Matrix.CreateScale(1.35f, 2.15f, 0.14f)
            * Matrix.CreateTranslation(0f, 1.15f, frontZ)
            * rot * Matrix.CreateTranslation(pos),
            _timberTex, doorColor, specularPower: 14f);

        Vector3 winEmissive = b.WindowGlow.ToVector3() * 0.78f;
        float winOffsetX = MathF.Max(1.65f, w * 0.28f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.92f, 0.95f, 0.12f)
            * Matrix.CreateTranslation(-winOffsetX, 2.15f, frontZ)
            * rot * Matrix.CreateTranslation(pos),
            _whiteTex, b.WindowGlow, emissive: winEmissive, specularPower: 18f);
        DrawLit(_boxMesh,
            Matrix.CreateScale(0.92f, 0.95f, 0.12f)
            * Matrix.CreateTranslation(winOffsetX, 2.15f, frontZ)
            * rot * Matrix.CreateTranslation(pos),
            _whiteTex, b.WindowGlow, emissive: winEmissive, specularPower: 18f);
    }

    private void DrawTree(TreeProp tree)
    {
        Matrix root = Matrix.CreateScale(tree.Scale) * Matrix.CreateRotationY(tree.Yaw) * Matrix.CreateTranslation(tree.Position);

        if (tree.Dead)
        {
            Color deadBark = new(104, 96, 92);
            DrawLit(_cylinderMesh, Matrix.CreateScale(0.46f, 3.6f, 0.46f) * Matrix.CreateRotationZ(0.08f) * Matrix.CreateTranslation(0f, 1.75f, 0f) * root, _timberTex, deadBark, specularPower: 12f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 1.9f, 0.24f) * Matrix.CreateRotationZ(-0.68f) * Matrix.CreateTranslation(0.65f, 2.85f, 0.1f) * root, _timberTex, deadBark, specularPower: 12f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.22f, 1.7f, 0.22f) * Matrix.CreateRotationZ(0.62f) * Matrix.CreateRotationY(0.9f) * Matrix.CreateTranslation(-0.55f, 2.55f, -0.15f) * root, _timberTex, deadBark, specularPower: 12f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.18f, 1.4f, 0.18f) * Matrix.CreateRotationX(0.58f) * Matrix.CreateTranslation(0.05f, 3.25f, 0.45f) * root, _timberTex, deadBark, specularPower: 12f);
            return;
        }

        // Living northern pine tree (trunk + 3 layered conifer bough tiers)
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.48f, 2.4f, 0.48f) * Matrix.CreateTranslation(0f, 1.2f, 0f) * root, _timberTex, new Color(112, 82, 58), specularPower: 12f);
        DrawLit(_coneMesh, Matrix.CreateScale(3.2f, 2.5f, 3.2f) * Matrix.CreateTranslation(0f, 2.7f, 0f) * root, _clothTex, new Color(56, 86, 62), specularPower: 12f);
        DrawLit(_coneMesh, Matrix.CreateScale(2.55f, 2.3f, 2.55f) * Matrix.CreateTranslation(0f, 4.1f, 0f) * root, _clothTex, new Color(64, 98, 70), specularPower: 12f);
        DrawLit(_coneMesh, Matrix.CreateScale(1.85f, 2.1f, 1.85f) * Matrix.CreateTranslation(0f, 5.4f, 0f) * root, _clothTex, new Color(72, 110, 78), specularPower: 12f);
    }

    private void DrawTownNpcs(ArenaMap map, CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var npc in map.Npcs)
        {
            if (!IsVisible(npc.Position, focus, 66f)) continue;

            bool hovered = combat.HoveredNpc == npc;
            float breathe = MathF.Sin(totalTime * 2.2f + npc.Position.X);
            Vector3 emissive = hovered ? npc.AccentColor.ToVector3() * 0.34f : Vector3.Zero;

            Matrix root = Matrix.CreateRotationY(npc.FacingYaw) * Matrix.CreateTranslation(npc.Position);
            Matrix upper = Matrix.CreateTranslation(0f, 1.02f + breathe * 0.015f, 0f) * root;

            // Robe / tunic base
            DrawLit(_robeMesh, Matrix.CreateScale(0.92f, 1.06f, 0.88f) * root, _clothTex, npc.CloakColor, emissive, 14f);
            DrawLit(_torsoMesh, Matrix.CreateScale(0.84f, 0.72f, 0.78f) * Matrix.CreateTranslation(0f, 0.24f, 0f) * upper, _clothTex, npc.CloakColor, emissive, 14f);
            DrawLit(_pauldronMesh, Matrix.CreateScale(0.76f, 0.42f, 0.72f) * Matrix.CreateTranslation(0f, 0.44f, 0f) * upper, _clothTex, npc.AccentColor, emissive, 20f);

            // Head / Hood
            Matrix head = Matrix.CreateRotationY(MathF.Sin(totalTime * 0.9f + npc.Position.Z) * 0.14f) * Matrix.CreateTranslation(0f, 0.74f, 0.02f) * upper;
            if (npc.Kind == TownNpcKind.Blacksmith)
            {
                DrawLit(_knightHelmMesh, Matrix.CreateScale(0.96f) * head, _metalTex, new Color(138, 128, 122), emissive, 48f);
            }
            else
            {
                DrawLit(_cultistHoodMesh, Matrix.CreateScale(1.04f) * head, _clothTex, npc.CloakColor, emissive, 14f);
                bool hasFancySkin = _isFancyMode && _fancySkinTex is not null;
                DrawLit(_sphereMesh, Matrix.CreateScale(0.26f, 0.30f, 0.24f) * Matrix.CreateTranslation(0f, -0.02f, 0.07f) * head, _skinTex, hasFancySkin ? new Color(242, 232, 224) : new Color(214, 182, 158), emissive, 16f);
            }

            // Arms & signature town profession props
            Matrix rightArm = Matrix.CreateRotationX(0.32f + breathe * 0.04f) * Matrix.CreateTranslation(0.40f, 0.36f, 0.08f) * upper;
            DrawLit(_limbMesh, Matrix.CreateScale(0.22f, 0.50f, 0.22f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * rightArm, _clothTex, npc.CloakColor, emissive, 14f);
            Matrix leftArm = Matrix.CreateRotationX(0.24f - breathe * 0.03f) * Matrix.CreateTranslation(-0.40f, 0.36f, 0.06f) * upper;
            DrawLit(_limbMesh, Matrix.CreateScale(0.22f, 0.50f, 0.22f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * leftArm, _clothTex, npc.CloakColor, emissive, 14f);

            if (npc.Kind == TownNpcKind.Blacksmith)
            {
                // Forge hammer + iron anvil beside Blacksmith Goren
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.08f, 0.95f, 0.08f) * Matrix.CreateTranslation(0f, 0.10f, 0.16f) * rightArm, _timberTex, new Color(108, 76, 52), emissive, 14f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.36f, 0.22f, 0.22f) * Matrix.CreateTranslation(0f, 0.58f, 0.16f) * rightArm, _metalTex, new Color(110, 114, 126), new Vector3(0.35f, 0.14f, 0.04f), 62f);

                Vector3 anvilPos = npc.Position + new Vector3(-1.35f, 0f, 0.45f);
                DrawLit(_boxMesh, Matrix.CreateScale(0.95f, 0.62f, 0.55f) * Matrix.CreateTranslation(anvilPos + Vector3.Up * 0.31f), _metalTex, new Color(84, 86, 98), specularPower: 48f);
                DrawLit(_boxMesh, Matrix.CreateScale(1.28f, 0.28f, 0.64f) * Matrix.CreateTranslation(anvilPos + Vector3.Up * 0.74f), _metalTex, new Color(112, 116, 128), specularPower: 64f);
            }
            else
            {
                // Healer lantern staff / Elder rune staff
                DrawLit(_cylinderMesh, Matrix.CreateScale(0.075f, 2.05f, 0.075f) * Matrix.CreateTranslation(0.04f, 0.22f, 0.16f) * rightArm, _timberTex, new Color(108, 84, 64), emissive, 18f);
                DrawLit(_crystalMesh, Matrix.CreateScale(0.38f) * Matrix.CreateRotationY(totalTime * 1.8f) * Matrix.CreateTranslation(0.04f, 1.24f, 0.16f) * rightArm, _whiteTex, npc.AccentColor, npc.AccentColor.ToVector3() * 0.85f, 88f);
            }
        }
    }

    private static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// 3-phase combat swing curve: smooth anticipation wind-up (0..-0.38),
    /// explosive snap-through strike (-0.38..+1.0), and smooth follow-through recovery (+1.0..0).
    /// </summary>
    private static float EvaluateSwingCurve(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (t < 0.24f)
        {
            return -0.38f * SmoothStep(t / 0.24f);
        }
        if (t < 0.56f)
        {
            float p = (t - 0.24f) / 0.32f;
            float ease = 1f - MathF.Pow(1f - p, 3f);
            return MathHelper.Lerp(-0.38f, 1.0f, ease);
        }
        return 1.0f - SmoothStep((t - 0.56f) / 0.44f);
    }

    /// <summary>
    /// Heavy overhead slam curve: prolonged high wind-up (0..-1.0),
    /// crashing downward impact (-1.0..+1.15), and weighted recovery (+1.15..0).
    /// </summary>
    private static float EvaluateSlamCurve(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (t < 0.48f)
        {
            return -1.0f * SmoothStep(t / 0.48f);
        }
        if (t < 0.68f)
        {
            float p = (t - 0.48f) / 0.20f;
            return MathHelper.Lerp(-1.0f, 1.15f, p * p);
        }
        return 1.15f * (1f - SmoothStep((t - 0.68f) / 0.32f));
    }

    private void DrawHero(CombatSystem combat, float totalTime)
    {
        var p = combat.Player;
        float yaw = p.IsWhirlwinding ? p.WhirlwindAngle : p.FacingYaw;
        float move = p.MoveBlend;
        float breathe = MathF.Sin(totalTime * 2.5f);
        float dashBlend = p.DashTimer > 0f ? MathF.Sin(Math.Clamp(p.DashTimer / GameConfig.DashDuration, 0f, 1f) * MathF.PI) : 0f;
        float recoil = p.HitRecoilTimer > 0f ? MathF.Sin(Math.Clamp(p.HitRecoilTimer / 0.20f, 0f, 1f) * MathF.PI) : 0f;

        // Smooth combat swing & spell cast curves
        float swingT = p.SwingTimer > 0f ? 1f - (p.SwingTimer / MathF.Max(0.01f, p.SwingDuration)) : 0f;
        float swingCurve = p.SwingTimer > 0f ? EvaluateSwingCurve(swingT) : 0f;
        float castT = p.CastAnimTimer > 0f ? 1f - (p.CastAnimTimer / MathF.Max(0.01f, p.CastAnimDuration)) : 0f;
        float castPulse = p.CastAnimTimer > 0f ? MathF.Sin(SmoothStep(castT) * MathF.PI) : 0f;

        // Fluid locomotion: weight-shifting bob, hip sway, run lean, dash crouch, and whirlwind crouch
        float stridePhase = MathF.Sin(p.WalkCycle);
        float liftPhase = MathF.Cos(p.WalkCycle);
        float stride = stridePhase * 0.56f * move;
        float walkBob = MathF.Abs(stridePhase) * 0.085f * move + breathe * 0.018f * (1f - move);
        float crouchOffset = -(dashBlend * 0.14f + (p.IsWhirlwinding ? 0.11f : 0f) + MathF.Max(0f, swingCurve) * (p.IsCleaveSwing ? 0.09f : 0.03f));
        float hipSwayX = stridePhase * 0.045f * move;
        float hipRoll = stridePhase * 0.048f * move;

        // Full-body upper torso commitment (counter-twist while running, dynamic twist into slashes, lean on dash/cleave, recoil on hit)
        float swingDir = p.SwingCombo == 0 ? 1f : -1f;
        float swingTwist = p.SwingTimer > 0f
            ? swingCurve * (p.IsCleaveSwing ? 0.62f : 0.44f) * swingDir
            : 0f;
        float torsoTwist = -stridePhase * 0.12f * move + swingTwist;
        float torsoPitch = 0.14f * move
            + dashBlend * 0.34f
            + (p.IsWhirlwinding ? 0.18f : 0f)
            + (p.IsCleaveSwing ? swingCurve * 0.24f : swingCurve * 0.10f)
            - castPulse * 0.16f
            - recoil * 0.24f;
        float torsoRoll = -hipRoll * 0.65f + (p.SwingTimer > 0f ? swingCurve * 0.08f * swingDir : 0f);

        Matrix root = Matrix.CreateRotationZ(hipRoll)
            * Matrix.CreateRotationY(yaw)
            * Matrix.CreateTranslation(p.Position + new Vector3(0f, walkBob + crouchOffset, 0f))
            * Matrix.CreateTranslation(Vector3.Transform(new Vector3(hipSwayX, 0f, 0f), Matrix.CreateRotationY(yaw)));
        Matrix upperBody = Matrix.CreateRotationZ(torsoRoll)
            * Matrix.CreateRotationX(torsoPitch)
            * Matrix.CreateRotationY(torsoTwist)
            * Matrix.CreateTranslation(0f, 0.92f + breathe * 0.014f, 0f)
            * root;

        bool hitFlash = p.HitFlashTimer > 0f;
        bool fancyChar = _isFancyMode && _fancyMetalTex is not null;
        bool fancyLeather = _isFancyMode && _fancyLeatherTex is not null;
        Color steel = hitFlash ? new Color(255, 130, 130) : fancyChar ? new Color(214, 218, 228) : new Color(156, 166, 186);
        Color darkSteel = hitFlash ? new Color(255, 100, 100) : fancyChar ? new Color(138, 142, 154) : new Color(76, 82, 98);
        Color leather = fancyLeather ? new Color(218, 200, 184) : new Color(72, 52, 42);
        Color crimson = hitFlash ? Color.White : fancyChar ? new Color(172, 34, 44) : new Color(148, 26, 36);
        Color goldTrim = new(226, 184, 96);
        Color weaponGlow = combat.GetWeaponGlowColor();
        Vector3 hitEmissive = hitFlash ? new Vector3(0.55f, 0.1f, 0.1f) : Vector3.Zero;

        // Articulated Legs: Hip + Thigh + Realistic Knee-Lift/Stance Bend + Shin Greave + Ground-Level Sabaton
        void DrawArmoredLeg(float sideX, float phaseSign)
        {
            float hipAngle = stride * phaseSign + (dashBlend * 0.32f * phaseSign) + (p.IsWhirlwinding ? 0.16f * phaseSign : 0f);
            float forwardLift = MathF.Max(0f, liftPhase * phaseSign) * move;
            float kneeBend = (MathF.Max(0f, -hipAngle) * 0.62f) + forwardLift * 0.42f + dashBlend * 0.32f + (p.IsWhirlwinding ? 0.28f : 0.06f);
            float anklePitch = -(hipAngle + kneeBend) * 0.48f;

            Matrix hip = Matrix.CreateRotationX(hipAngle) * Matrix.CreateTranslation(sideX, 0.84f, 0f) * root;
            DrawLit(_limbMesh, Matrix.CreateScale(0.36f, 0.44f, 0.36f) * Matrix.CreateTranslation(0f, -0.20f, 0f) * hip, fancyLeather ? _leatherTex : _metalTex, fancyLeather ? leather : darkSteel, hitEmissive, fancyLeather ? 22f : 54f);

            Matrix knee = Matrix.CreateRotationX(kneeBend) * Matrix.CreateTranslation(0f, -0.42f, 0.03f) * hip;
            DrawLit(_sphereMesh, Matrix.CreateScale(0.24f, 0.22f, 0.26f) * knee, _metalTex, steel, hitEmissive, 72f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.30f, 0.42f, 0.30f) * Matrix.CreateTranslation(0f, -0.21f, -0.02f) * knee, _metalTex, steel, hitEmissive, 64f);

            Matrix ankle = Matrix.CreateRotationX(anklePitch) * Matrix.CreateTranslation(0f, -0.40f, 0.07f) * knee;
            DrawLit(_sphereMesh, Matrix.CreateScale(0.24f, 0.14f, 0.38f) * ankle, fancyLeather ? _leatherTex : _metalTex, fancyLeather ? leather : darkSteel, hitEmissive, fancyLeather ? 24f : 52f);
        }

        DrawArmoredLeg(-0.19f, 1f);
        DrawArmoredLeg(0.19f, -1f);

        // Armored Waist Belt + Battle Tasset Skirt (subtle sway with stride)
        DrawLit(_robeMesh, Matrix.CreateScale(0.68f, 0.46f, 0.62f) * Matrix.CreateRotationX(-torsoPitch * 0.35f) * Matrix.CreateTranslation(0f, 0.52f, 0f) * root, _clothTex, crimson, hitEmissive, 14f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.62f, 0.15f, 0.48f) * Matrix.CreateTranslation(0f, 0.92f, 0f) * root, _leatherTex, leather, hitEmissive, 22f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.18f, 0.15f, 0.10f) * Matrix.CreateTranslation(0f, 0.92f, 0.23f) * root, _metalTex, goldTrim, new Vector3(0.22f, 0.16f, 0.05f), 78f);

        // Sculpted V-Tapered Breastplate Cuirass + Gorget Collar
        DrawLit(_torsoMesh, Matrix.CreateScale(0.92f, 0.84f, 0.88f) * Matrix.CreateTranslation(0f, 0.34f, 0f) * upperBody, _metalTex, steel, hitEmissive, 76f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.42f, 0.18f, 0.42f) * Matrix.CreateTranslation(0f, 0.74f, 0f) * upperBody, _metalTex, darkSteel, hitEmissive, 64f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.32f, 0.22f, 0.12f) * Matrix.CreateTranslation(0f, 0.30f, 0.27f) * upperBody, _whiteTex, goldTrim, new Vector3(0.62f, 0.44f, 0.14f), 88f);

        // Layered Sculpted Gothic Pauldrons (lift slightly with breathing & weapon raises)
        float shoulderLift = breathe * 0.015f + castPulse * 0.06f;
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.56f, 0.50f, 0.56f) * Matrix.CreateRotationZ(0.34f) * Matrix.CreateTranslation(-0.48f, 0.62f + shoulderLift, 0f) * upperBody, _metalTex, steel, hitEmissive, 80f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.56f, 0.50f, 0.56f) * Matrix.CreateRotationZ(-0.34f) * Matrix.CreateTranslation(0.48f, 0.62f + shoulderLift, 0f) * upperBody, _metalTex, steel, hitEmissive, 80f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.42f, 0.36f, 0.42f) * Matrix.CreateRotationZ(0.42f) * Matrix.CreateTranslation(-0.52f, 0.54f + shoulderLift, 0f) * upperBody, _metalTex, goldTrim, hitEmissive, 86f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.42f, 0.36f, 0.42f) * Matrix.CreateRotationZ(-0.42f) * Matrix.CreateTranslation(0.52f, 0.54f + shoulderLift, 0f) * upperBody, _metalTex, goldTrim, hitEmissive, 86f);

        // Sculpted Gothic Armet / Sallet Knight Helm with subtle gaze stabilization & breathing nod
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.24f, 0.18f, 0.24f) * Matrix.CreateTranslation(0f, 0.83f, 0.01f) * upperBody, _metalTex, darkSteel, hitEmissive, 54f);
        float headYaw = -torsoTwist * 0.55f + MathF.Sin(totalTime * 1.1f) * 0.04f * (1f - move);
        float headPitch = -torsoPitch * 0.45f - recoil * 0.20f + breathe * 0.025f;
        Matrix head = Matrix.CreateRotationX(headPitch) * Matrix.CreateRotationY(headYaw) * Matrix.CreateTranslation(0f, 1.00f, 0.02f) * upperBody;
        DrawLit(_knightHelmMesh, Matrix.CreateScale(1.06f) * head, _metalTex, steel, hitEmissive, 84f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.045f, 0.15f, 0.44f) * Matrix.CreateRotationX(-0.14f) * Matrix.CreateTranslation(0f, 0.27f, -0.03f) * head, _metalTex, goldTrim, hitEmissive, 88f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.14f, 0.038f, 0.045f) * Matrix.CreateRotationY(0.32f) * Matrix.CreateTranslation(-0.065f, 0.028f, 0.215f) * head, _whiteTex, new Color(120, 232, 255), new Vector3(0.42f, 0.85f, 1.0f));
        DrawLit(_boxMesh, Matrix.CreateScale(0.14f, 0.038f, 0.045f) * Matrix.CreateRotationY(-0.32f) * Matrix.CreateTranslation(0.065f, 0.028f, 0.215f) * head, _whiteTex, new Color(120, 232, 255), new Vector3(0.42f, 0.85f, 1.0f));

        // 3-Segment Fluid Crimson Cape (overlapping phase lag responding to walk, dash, whirlwind, and breeze)
        float capePhase = p.WalkCycle * 1.05f + totalTime * 2.4f;
        float capeFlare = 0.16f + move * 0.30f + dashBlend * 0.62f + (p.IsWhirlwinding ? 0.55f : 0f);
        float waveAmp = 0.06f + move * 0.08f + dashBlend * 0.07f;
        float w1 = MathF.Sin(capePhase) * waveAmp;
        float w2 = MathF.Sin(capePhase - 1.15f) * (waveAmp * 1.35f);
        float w3 = MathF.Sin(capePhase - 2.30f) * (waveAmp * 1.65f);

        Matrix cape1 = Matrix.CreateRotationX(-(capeFlare + w1)) * Matrix.CreateTranslation(0f, 0.68f, -0.26f) * upperBody;
        DrawLit(_boxMesh, Matrix.CreateScale(0.64f, 0.44f, 0.05f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * cape1, _clothTex, crimson, hitEmissive, 12f);
        Matrix cape2 = Matrix.CreateRotationX(-(0.12f + dashBlend * 0.18f + w2)) * Matrix.CreateTranslation(0f, -0.42f, 0f) * cape1;
        DrawLit(_boxMesh, Matrix.CreateScale(0.74f, 0.46f, 0.045f) * Matrix.CreateTranslation(0f, -0.23f, 0f) * cape2, _clothTex, crimson, hitEmissive, 12f);
        Matrix cape3 = Matrix.CreateRotationX(-(0.10f + dashBlend * 0.14f + w3)) * Matrix.CreateTranslation(0f, -0.44f, 0f) * cape2;
        DrawLit(_boxMesh, Matrix.CreateScale(0.84f, 0.36f, 0.04f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * cape3, _clothTex, crimson, hitEmissive, 12f);

        // Left Arm (Articulated Shoulder + Elbow) + Sculpted Heater Kite Shield (braces on combat/recoil/dash)
        float leftArmPitch = 0.28f - stride * 0.34f + recoil * 0.45f + castPulse * 0.65f - swingCurve * 0.25f + dashBlend * 0.40f;
        float leftArmYaw = 0.16f + recoil * 0.35f + (p.IsWhirlwinding ? -0.45f : 0f);
        float leftElbowBend = 0.68f + recoil * 0.25f + move * 0.14f;

        Matrix leftShoulder = Matrix.CreateRotationX(leftArmPitch) * Matrix.CreateRotationY(leftArmYaw) * Matrix.CreateTranslation(-0.48f, 0.54f, 0.04f) * upperBody;
        DrawLit(_limbMesh, Matrix.CreateScale(0.28f, 0.38f, 0.28f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * leftShoulder, _metalTex, darkSteel, hitEmissive, 56f);
        Matrix leftForearm = Matrix.CreateRotationX(leftElbowBend) * Matrix.CreateTranslation(0f, -0.34f, 0f) * leftShoulder;
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.34f, 0.24f) * Matrix.CreateTranslation(0f, -0.16f, 0f) * leftForearm, _metalTex, steel, hitEmissive, 68f);

        Matrix shieldWorld = Matrix.CreateScale(1.05f)
            * Matrix.CreateRotationY(MathHelper.Pi + 0.35f)
            * Matrix.CreateTranslation(-0.14f, -0.18f, 0.14f)
            * leftForearm;
        DrawLit(_kiteShieldMesh, shieldWorld, _metalTex, new Color(98, 106, 126), hitEmissive, 76f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.05f, 0.62f, 0.09f) * Matrix.CreateTranslation(0.08f, 0.02f, 0f) * shieldWorld, _metalTex, goldTrim, new Vector3(0.24f, 0.18f, 0.05f), 84f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.05f, 0.09f, 0.42f) * Matrix.CreateTranslation(0.08f, 0.14f, 0f) * shieldWorld, _metalTex, goldTrim, new Vector3(0.24f, 0.18f, 0.05f), 84f);

        // Right Arm (Articulated Shoulder + Elbow + Wrist Snap) + Forged Runic Greatsword
        float rightShoulderPitch;
        float rightShoulderYaw;
        float rightElbowBend;
        float wristSnap;

        if (p.IsWhirlwinding)
        {
            rightShoulderPitch = 1.48f;
            rightShoulderYaw = 0.24f;
            rightElbowBend = 0.18f;
            wristSnap = 0.42f;
        }
        else if (p.SwingTimer > 0f)
        {
            float cleaveScale = p.IsCleaveSwing ? 1.25f : 1.0f;
            rightShoulderPitch = 0.35f + swingCurve * 1.15f * cleaveScale;
            rightShoulderYaw = (-0.18f + swingCurve * 1.18f * cleaveScale) * swingDir;
            rightElbowBend = MathHelper.Lerp(0.55f, 0.12f, Math.Clamp(swingCurve + 0.35f, 0f, 1f));
            wristSnap = 0.28f + swingCurve * 0.55f;
        }
        else if (p.CastAnimTimer > 0f)
        {
            rightShoulderPitch = 0.36f + castPulse * 2.15f;
            rightShoulderYaw = -0.18f + castPulse * 0.25f;
            rightElbowBend = 0.38f - castPulse * 0.20f;
            wristSnap = 0.32f - castPulse * 0.25f;
        }
        else
        {
            rightShoulderPitch = 0.32f + stride * 0.34f - dashBlend * 0.65f + breathe * 0.04f;
            rightShoulderYaw = -0.18f - dashBlend * 0.15f;
            rightElbowBend = 0.42f + move * 0.16f - dashBlend * 0.22f;
            wristSnap = 0.34f + move * 0.12f;
        }

        Matrix rightShoulder = Matrix.CreateRotationX(rightShoulderPitch)
            * Matrix.CreateRotationY(rightShoulderYaw)
            * Matrix.CreateTranslation(0.48f, 0.54f, 0.06f)
            * upperBody;
        DrawLit(_limbMesh, Matrix.CreateScale(0.28f, 0.38f, 0.28f) * Matrix.CreateTranslation(0f, -0.16f, 0f) * rightShoulder, _metalTex, darkSteel, hitEmissive, 56f);

        Matrix rightForearm = Matrix.CreateRotationX(rightElbowBend) * Matrix.CreateTranslation(0f, -0.34f, 0f) * rightShoulder;
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.32f, 0.24f) * Matrix.CreateTranslation(0f, -0.14f, 0.02f) * rightForearm, _metalTex, steel, hitEmissive, 70f);

        Matrix weaponPivot = Matrix.CreateRotationX(wristSnap) * Matrix.CreateTranslation(0f, -0.28f, 0.04f) * rightForearm;
        DrawLit(_sphereMesh, Matrix.CreateScale(0.14f) * Matrix.CreateTranslation(0f, -0.28f, 0f) * weaponPivot, _metalTex, goldTrim, specularPower: 82f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.075f, 0.42f, 0.075f) * Matrix.CreateTranslation(0f, -0.06f, 0f) * weaponPivot, _leatherTex, leather, specularPower: 18f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.58f, 0.085f, 0.10f) * Matrix.CreateTranslation(0f, 0.16f, 0f) * weaponPivot, _metalTex, goldTrim, specularPower: 86f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateTranslation(0f, 0.18f, 0f) * weaponPivot, _metalTex, weaponGlow, weaponGlow.ToVector3() * 0.36f, 96f);
    }

    private void DrawEnemy(EnemyEntity e, bool isHovered, float totalTime)
    {
        float deathProgress = e.IsDead ? 1f - Math.Clamp(e.DeathTimer / 0.56f, 0f, 1f) : 0f;
        float deathFall = deathProgress * deathProgress; // Accelerating gravity collapse
        float riseT = e.SpawnRiseTimer > 0f ? Math.Clamp(e.SpawnRiseTimer / 0.45f, 0f, 1f) : 0f;
        float riseOffset = -(riseT * riseT) * 1.45f; // Ease-out emerge from crypt floor

        float move = e.IsDead ? 0f : e.MoveBlend;
        float phase = e.Id * 1.73f;
        float breathe = !e.IsDead ? MathF.Sin(totalTime * 2.6f + phase) : 0f;
        float stridePhase = !e.IsDead ? MathF.Sin(e.WalkCycle) : 0f;
        float liftPhase = !e.IsDead ? MathF.Cos(e.WalkCycle) : 0f;
        float stride = stridePhase * 0.52f * move;
        float bob = !e.IsDead
            ? (MathF.Abs(stridePhase) * 0.075f * move + breathe * 0.018f * (1f - move)) * e.Scale
            : -deathFall * 0.24f * e.Scale;
        float recoil = !e.IsDead && e.HitRecoilTimer > 0f
            ? MathF.Sin(Math.Clamp(e.HitRecoilTimer / 0.24f, 0f, 1f) * MathF.PI)
            : 0f;

        // Crumpling fall with randomized side roll instead of stiff board tilt
        Matrix deathTransform = e.IsDead
            ? Matrix.CreateRotationZ(deathFall * 0.38f * e.DeathRollSign)
              * Matrix.CreateRotationX(deathFall * (MathHelper.PiOver2 * 0.94f))
            : Matrix.CreateRotationX(-riseT * 0.35f);

        Matrix root = Matrix.CreateScale(e.Scale)
            * deathTransform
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

        float attackT = !e.IsDead && e.AttackAnimTimer > 0f
            ? 1f - (e.AttackAnimTimer / MathF.Max(0.01f, e.AttackAnimDuration))
            : 0f;
        bool attacking = !e.IsDead && e.AttackAnimTimer > 0f;

        switch (e.Kind)
        {
            case EnemyKind.SkeletonWarrior:
                DrawSkeletonWarrior(root, stride, liftPhase, move, breathe, recoil, attacking ? EvaluateSwingCurve(attackT) : 0f, deathFall, e.IsElite, Tint, emissive);
                break;

            case EnemyKind.CultistWarlock:
                DrawCultistWarlock(root, stridePhase, move, breathe, recoil, attacking ? EvaluateSwingCurve(attackT) : 0f, e.Id, totalTime, Tint, emissive);
                break;

            case EnemyKind.AbyssalBrute:
                DrawAbyssalBrute(root, stride, liftPhase, move, breathe, recoil, attacking ? EvaluateSlamCurve(attackT) : 0f, deathFall, Tint, emissive);
                break;

            case EnemyKind.CryptWardenBoss:
                DrawCryptWardenBoss(root, stride, liftPhase, move, breathe, recoil, attacking, attackT, e.IsSpecialAttack, totalTime, Tint, emissive);
                break;
        }
    }

    private void DrawSkeletonWarrior(Matrix root, float stride, float liftPhase, float move, float breathe, float recoil, float swingCurve, float deathFall, bool isElite, Func<Color, Color> tint, Vector3 emissive)
    {
        Color bone = tint(isElite ? new Color(235, 212, 168) : new Color(218, 210, 192));
        Color darkBone = tint(new Color(142, 134, 120));
        Color rustMetal = tint(isElite ? new Color(196, 152, 78) : new Color(128, 118, 114));
        Color rag = tint(new Color(74, 58, 52));

        // Articulated bony legs with knee bend & undead shuffle
        void DrawBoneLeg(float sideX, float phaseSign)
        {
            float hipAngle = stride * phaseSign + deathFall * 0.45f * phaseSign;
            float kneeBend = MathF.Max(0f, -hipAngle) * 0.55f + MathF.Max(0f, liftPhase * phaseSign) * 0.35f * move + deathFall * 0.65f + 0.08f;
            Matrix hip = Matrix.CreateRotationX(hipAngle) * Matrix.CreateTranslation(sideX, 0.80f, 0f) * root;
            DrawLit(_limbMesh, Matrix.CreateScale(0.18f, 0.42f, 0.18f) * Matrix.CreateTranslation(0f, -0.20f, 0f) * hip, _boneTex, bone, emissive, 20f);
            Matrix knee = Matrix.CreateRotationX(kneeBend) * Matrix.CreateTranslation(0f, -0.40f, 0f) * hip;
            DrawLit(_sphereMesh, Matrix.CreateScale(0.16f) * knee, _boneTex, darkBone, emissive, 18f);
            DrawLit(_limbMesh, Matrix.CreateScale(0.15f, 0.40f, 0.15f) * Matrix.CreateTranslation(0f, -0.20f, 0f) * knee, _boneTex, bone, emissive, 20f);
        }

        DrawBoneLeg(-0.17f, 1f);
        DrawBoneLeg(0.17f, -1f);

        // Pelvis + tattered loincloth
        DrawLit(_sphereMesh, Matrix.CreateScale(0.46f, 0.22f, 0.30f) * Matrix.CreateTranslation(0f, 0.82f, 0f) * root, _boneTex, darkBone, emissive, 18f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.32f, 0.42f, 0.06f) * Matrix.CreateRotationX(0.14f + move * 0.18f) * Matrix.CreateTranslation(0f, 0.64f, 0.16f) * root, _clothTex, rag, emissive, 8f);

        // Hunched undead upper torso with shuffle roll, slash twist, and hit recoil
        float upperPitch = 0.12f + move * 0.12f + swingCurve * 0.18f - recoil * 0.32f;
        float upperTwist = -stride * 0.22f + swingCurve * 0.48f;
        float upperRoll = stride * 0.10f;
        Matrix upper = Matrix.CreateRotationZ(upperRoll)
            * Matrix.CreateRotationX(upperPitch)
            * Matrix.CreateRotationY(upperTwist)
            * Matrix.CreateTranslation(0f, 0.88f + breathe * 0.015f, 0f)
            * root;

        DrawLit(_cylinderMesh, Matrix.CreateScale(0.14f, 0.66f, 0.14f) * Matrix.CreateTranslation(0f, 0.26f, -0.05f) * upper, _boneTex, darkBone, emissive, 22f);
        for (int r = 0; r < 3; r++)
        {
            float y = 0.16f + r * 0.14f;
            float w = 0.50f + r * 0.06f;
            DrawLit(_cylinderMesh, Matrix.CreateScale(w, 0.08f, 0.32f) * Matrix.CreateTranslation(0f, y, 0.02f) * upper, _boneTex, bone, emissive, 24f);
        }
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.38f, 0.32f, 0.38f) * Matrix.CreateRotationZ(0.35f) * Matrix.CreateTranslation(-0.36f, 0.54f, 0f) * upper, _metalTex, rustMetal, emissive, 48f);

        // Cervical spine + Sculpted Anatomical Skull (counter-stabilized + rattle tilt)
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.11f, 0.18f, 0.11f) * Matrix.CreateTranslation(0f, 0.62f, -0.02f) * upper, _boneTex, darkBone, emissive, 20f);
        Matrix skull = Matrix.CreateRotationX(-upperPitch * 0.45f - recoil * 0.22f + breathe * 0.04f)
            * Matrix.CreateRotationY(-upperTwist * 0.45f)
            * Matrix.CreateTranslation(0f, 0.80f, 0.04f)
            * upper;
        DrawLit(_skullMesh, Matrix.CreateScale(1.04f) * skull, _boneTex, bone, emissive, 30f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.068f) * Matrix.CreateTranslation(-0.068f, 0.015f, 0.165f) * skull, _whiteTex, new Color(110, 255, 130), new Vector3(0.3f, 0.95f, 0.35f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.068f) * Matrix.CreateTranslation(0.068f, 0.015f, 0.165f) * skull, _whiteTex, new Color(110, 255, 130), new Vector3(0.3f, 0.95f, 0.35f));

        // Left arm + Iron-rimmed Buckler (raises into guard when advancing, splays on death)
        Matrix leftArm = Matrix.CreateRotationZ(-deathFall * 0.85f)
            * Matrix.CreateRotationX(0.38f + move * 0.22f - stride * 0.25f - swingCurve * 0.22f + recoil * 0.35f)
            * Matrix.CreateTranslation(-0.36f, 0.44f, 0.06f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.14f, 0.56f, 0.14f) * Matrix.CreateTranslation(0f, -0.24f, 0f) * leftArm, _boneTex, bone, emissive);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.56f, 0.09f, 0.56f) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateTranslation(-0.12f, -0.26f, 0.16f) * leftArm, _metalTex, rustMetal, emissive, 52f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.18f, 0.18f, 0.12f) * Matrix.CreateTranslation(-0.18f, -0.26f, 0.16f) * leftArm, _metalTex, new Color(175, 165, 150), emissive, 68f);

        // Right arm + Forged Notched Broadsword (eased hack swing + wrist snap)
        Matrix rightArm = Matrix.CreateRotationZ(deathFall * 0.85f)
            * Matrix.CreateRotationX(0.36f + stride * 0.32f + swingCurve * 1.42f)
            * Matrix.CreateRotationY(-0.12f + swingCurve * 0.65f)
            * Matrix.CreateTranslation(0.36f, 0.44f, 0.08f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.14f, 0.56f, 0.14f) * Matrix.CreateTranslation(0f, -0.24f, 0f) * rightArm, _boneTex, bone, emissive);
        Matrix sword = Matrix.CreateScale(0.74f) * Matrix.CreateRotationX(0.30f + swingCurve * 0.48f) * Matrix.CreateTranslation(0f, -0.44f, 0.06f) * rightArm;
        DrawLit(_boxMesh, Matrix.CreateScale(0.42f, 0.08f, 0.08f) * Matrix.CreateTranslation(0f, 0.06f, 0f) * sword, _metalTex, rustMetal, emissive, 48f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateTranslation(0f, 0.08f, 0f) * sword, _metalTex, rustMetal, emissive, 62f);
    }

    private void DrawCultistWarlock(Matrix root, float stridePhase, float move, float breathe, float recoil, float castCurve, int id, float totalTime, Func<Color, Color> tint, Vector3 emissive)
    {
        Color robe = tint(new Color(88, 28, 108));
        Color darkRobe = tint(new Color(46, 16, 62));
        Color goldTrim = new(215, 172, 84);
        Color arcane = new(215, 88, 255);

        // Eerie gliding robe sway + subtle arcane hover when moving
        float robeSway = stridePhase * 0.065f * move + MathF.Sin(totalTime * 2.0f + id) * 0.02f;
        float glideLean = move * 0.12f - recoil * 0.28f + castCurve * 0.16f;
        Matrix body = Matrix.CreateRotationZ(robeSway) * Matrix.CreateRotationX(glideLean) * root;

        DrawLit(_robeMesh, Matrix.CreateScale(1.08f, 1.18f, 1.08f) * body, _clothTex, robe, emissive, 14f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.64f, 0.14f, 0.58f) * Matrix.CreateTranslation(0f, 1.06f, 0f) * body, _clothTex, goldTrim, emissive, 22f);

        Matrix upper = Matrix.CreateRotationY(castCurve * 0.34f - robeSway * 0.8f)
            * Matrix.CreateTranslation(0f, 1.28f + breathe * 0.02f, 0f)
            * body;
        DrawLit(_torsoMesh, Matrix.CreateScale(0.76f, 0.64f, 0.72f) * upper, _clothTex, robe, emissive, 14f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.86f, 0.50f, 0.80f) * Matrix.CreateTranslation(0f, 0.16f, 0f) * upper, _clothTex, darkRobe, emissive, 16f);

        // Sculpted Gothic Pointed Hood/Cowl with eerie head tilt & recoil
        Matrix hood = Matrix.CreateRotationX(-glideLean * 0.5f - recoil * 0.25f + breathe * 0.04f)
            * Matrix.CreateRotationY(-castCurve * 0.20f)
            * Matrix.CreateTranslation(0f, 0.46f, 0.02f)
            * upper;
        DrawLit(_cultistHoodMesh, Matrix.CreateScale(1.12f) * hood, _clothTex, darkRobe, emissive, 14f);
        DrawLit(_skullMesh, Matrix.CreateScale(0.72f) * Matrix.CreateTranslation(0f, -0.02f, 0.04f) * hood, _whiteTex, new Color(10, 7, 16), specularPower: 8f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.065f) * Matrix.CreateTranslation(-0.062f, 0.005f, 0.185f) * hood, _whiteTex, arcane, new Vector3(0.85f, 0.28f, 1.0f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.065f) * Matrix.CreateTranslation(0.062f, 0.005f, 0.185f) * hood, _whiteTex, arcane, new Vector3(0.85f, 0.28f, 1.0f));

        // Left gesturing arcane arm (lifts during spellcast)
        Matrix leftArm = Matrix.CreateRotationX(0.45f + castCurve * 0.85f + breathe * 0.06f)
            * Matrix.CreateRotationZ(-0.12f - MathF.Max(0f, castCurve) * 0.22f)
            * Matrix.CreateTranslation(-0.42f, -0.04f, 0.12f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.56f, 0.24f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * leftArm, _clothTex, robe, emissive);

        // Staff arm: raises staff high during wind-up, thrusts forward on release
        Matrix staffArm = Matrix.CreateRotationX(0.22f + castCurve * 1.15f + breathe * 0.05f)
            * Matrix.CreateTranslation(0.44f, 0.00f, 0.14f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.24f, 0.56f, 0.24f) * Matrix.CreateTranslation(0f, -0.18f, 0f) * staffArm, _clothTex, robe, emissive);

        // Gnarled Arcane Staff + Twin Horn Cradle + Levitating Faceted Crystal Orb
        Matrix staff = Matrix.CreateRotationX(castCurve * 0.35f) * Matrix.CreateTranslation(0.06f, -0.12f, 0.16f) * staffArm;
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.085f, 2.05f, 0.085f) * Matrix.CreateTranslation(0f, 0.22f, 0f) * staff, _metalTex, new Color(78, 62, 54), emissive, 34f);
        DrawLit(_hornMesh, Matrix.CreateScale(0.45f) * Matrix.CreateTranslation(0f, 1.16f, 0f) * staff, _metalTex, goldTrim, emissive, 68f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.45f, 0.45f, 0.45f) * Matrix.CreateTranslation(0f, 1.16f, 0f) * staff, _metalTex, goldTrim, emissive, 68f);

        float orbBob = MathF.Sin(totalTime * 5f + id) * 0.07f + MathF.Abs(castCurve) * 0.12f;
        DrawLit(_crystalMesh,
            Matrix.CreateScale(0.42f + MathF.Max(0f, castCurve) * 0.14f) * Matrix.CreateRotationY(totalTime * (2.5f + MathF.Abs(castCurve) * 6f)) * Matrix.CreateTranslation(0f, 1.22f + orbBob, 0f) * staff,
            _whiteTex, arcane, new Vector3(0.82f, 0.26f, 1.0f), 90f);
    }

    private void DrawAbyssalBrute(Matrix root, float stride, float liftPhase, float move, float breathe, float recoil, float slamCurve, float deathFall, Func<Color, Color> tint, Vector3 emissive)
    {
        Color hide = tint(new Color(175, 160, 165));
        Color iron = tint(new Color(72, 68, 78));
        Color hornColor = tint(new Color(110, 88, 76));
        Vector3 magmaEmissive = emissive + new Vector3(0.22f, 0.07f, 0.02f);

        // Heavy stomping muscular legs with knee-bend & weight shift
        void DrawBruteLeg(float sideX, float phaseSign)
        {
            float hipAngle = stride * 0.78f * phaseSign + deathFall * 0.35f * phaseSign;
            float kneeBend = MathF.Max(0f, -hipAngle) * 0.48f + MathF.Max(0f, liftPhase * phaseSign) * 0.32f * move + 0.12f;
            Matrix hip = Matrix.CreateRotationX(hipAngle) * Matrix.CreateTranslation(sideX, 0.80f, 0f) * root;
            DrawLit(_limbMesh, Matrix.CreateScale(0.52f, 0.48f, 0.52f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * hip, _magmaSkinTex, hide, magmaEmissive, 22f);
            Matrix knee = Matrix.CreateRotationX(kneeBend) * Matrix.CreateTranslation(0f, -0.42f, 0.03f) * hip;
            DrawLit(_limbMesh, Matrix.CreateScale(0.44f, 0.44f, 0.44f) * Matrix.CreateTranslation(0f, -0.18f, 0.02f) * knee, _metalTex, iron, emissive, 48f);
        }

        DrawBruteLeg(-0.30f, 1f);
        DrawBruteLeg(0.30f, -1f);

        // Hunched hulking torso: heavy shoulder roll when stomping, rears back on slam wind-up, crashes forward on impact
        float torsoPitch = 0.20f + move * 0.10f + slamCurve * 0.38f - recoil * 0.16f + breathe * 0.03f;
        float torsoRoll = stride * 0.16f;
        float torsoTwist = -stride * 0.18f + slamCurve * 0.26f;
        Matrix torso = Matrix.CreateRotationZ(torsoRoll)
            * Matrix.CreateRotationX(torsoPitch)
            * Matrix.CreateRotationY(torsoTwist)
            * Matrix.CreateTranslation(0f, 1.18f + breathe * 0.025f, 0.06f)
            * root;
        DrawLit(_torsoMesh, Matrix.CreateScale(1.48f, 1.10f, 1.32f) * torso, _magmaSkinTex, hide, magmaEmissive, 28f);
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.92f, 0.22f, 0.72f) * Matrix.CreateTranslation(0f, -0.36f, 0f) * torso, _metalTex, iron, emissive, 54f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.42f, 0.48f, 0.42f) * Matrix.CreateRotationX(-0.65f) * Matrix.CreateTranslation(-0.22f, 0.36f, -0.32f) * torso, _metalTex, iron, magmaEmissive);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.42f, 0.48f, 0.42f) * Matrix.CreateRotationX(-0.65f) * Matrix.CreateTranslation(0.22f, 0.36f, -0.32f) * torso, _metalTex, iron, magmaEmissive);

        // Sculpted Feral Demon Head (roars back during slam wind-up, snaps forward on impact)
        Matrix head = Matrix.CreateRotationX(-torsoPitch * 0.45f - recoil * 0.18f + breathe * 0.04f)
            * Matrix.CreateRotationY(-torsoTwist * 0.45f)
            * Matrix.CreateTranslation(0f, 0.62f, 0.26f)
            * torso;
        DrawLit(_demonHeadMesh, Matrix.CreateScale(1.14f) * head, _magmaSkinTex, hide, magmaEmissive, 26f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.078f) * Matrix.CreateTranslation(-0.095f, 0.02f, 0.235f) * head, _whiteTex, new Color(255, 168, 48), new Vector3(1.0f, 0.48f, 0.10f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.078f) * Matrix.CreateTranslation(0.095f, 0.02f, 0.235f) * head, _whiteTex, new Color(255, 168, 48), new Vector3(1.0f, 0.48f, 0.10f));
        DrawLit(_hornMesh, Matrix.CreateScale(0.24f) * Matrix.CreateRotationX(0.32f) * Matrix.CreateTranslation(0.095f, -0.16f, 0.27f) * head, _boneTex, hornColor, emissive, 28f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.24f, 0.24f, 0.24f) * Matrix.CreateRotationX(0.32f) * Matrix.CreateTranslation(-0.095f, -0.16f, 0.27f) * head, _boneTex, hornColor, emissive, 28f);
        DrawLit(_hornMesh, Matrix.CreateScale(0.95f) * Matrix.CreateRotationZ(-0.22f) * Matrix.CreateTranslation(0.18f, 0.14f, 0.02f) * head, _boneTex, hornColor, emissive, 34f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.95f, 0.95f, 0.95f) * Matrix.CreateRotationZ(0.22f) * Matrix.CreateTranslation(-0.18f, 0.14f, 0.02f) * head, _boneTex, hornColor, emissive, 34f);

        // Massive Articulated Arms (upper arm + bent forearm) + Heavy Overhead War-Maul Slam
        Matrix leftArm = Matrix.CreateRotationZ(-deathFall * 0.7f)
            * Matrix.CreateRotationX(0.22f - stride * 0.42f - MathF.Min(0f, slamCurve) * 0.95f)
            * Matrix.CreateTranslation(-0.74f, 0.34f, 0.06f)
            * torso;
        DrawLit(_limbMesh, Matrix.CreateScale(0.46f, 0.52f, 0.46f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * leftArm, _magmaSkinTex, hide, magmaEmissive);
        Matrix leftForearm = Matrix.CreateRotationX(0.38f + move * 0.14f) * Matrix.CreateTranslation(0f, -0.44f, 0.02f) * leftArm;
        DrawLit(_limbMesh, Matrix.CreateScale(0.40f, 0.48f, 0.40f) * Matrix.CreateTranslation(0f, -0.20f, 0.02f) * leftForearm, _metalTex, iron, emissive, 54f);

        // Right arm: raises high overhead when slamCurve < 0, crashes down when slamCurve > 0
        float rightArmPitch = 0.26f + stride * 0.38f + (slamCurve < 0f ? slamCurve * -2.2f : slamCurve * 1.15f);
        Matrix rightArm = Matrix.CreateRotationZ(deathFall * 0.7f)
            * Matrix.CreateRotationX(rightArmPitch)
            * Matrix.CreateTranslation(0.74f, 0.34f, 0.08f)
            * torso;
        DrawLit(_limbMesh, Matrix.CreateScale(0.46f, 0.52f, 0.46f) * Matrix.CreateTranslation(0f, -0.22f, 0f) * rightArm, _magmaSkinTex, hide, magmaEmissive);
        Matrix rightForearm = Matrix.CreateRotationX(0.32f + MathF.Max(0f, -slamCurve) * 0.35f) * Matrix.CreateTranslation(0f, -0.44f, 0.02f) * rightArm;
        DrawLit(_limbMesh, Matrix.CreateScale(0.40f, 0.48f, 0.40f) * Matrix.CreateTranslation(0f, -0.20f, 0.02f) * rightForearm, _metalTex, iron, emissive, 54f);

        Matrix maul = Matrix.CreateRotationX(0.42f + slamCurve * 0.45f) * Matrix.CreateTranslation(0f, -0.34f, 0.08f) * rightForearm;
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.14f, 1.72f, 0.14f) * Matrix.CreateTranslation(0f, 0.48f, 0f) * maul, _metalTex, iron, emissive, 52f);
        DrawLit(_boxMesh, Matrix.CreateScale(0.56f, 0.54f, 0.56f) * Matrix.CreateTranslation(0f, 1.38f, 0f) * maul, _magmaSkinTex, hide, new Vector3(0.55f, 0.18f, 0.05f), 40f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.45f, 0.45f, 0.45f) * Matrix.CreateTranslation(0f, 1.62f, 0f) * maul, _metalTex, iron, new Vector3(0.45f, 0.14f, 0.04f));
    }

    private void DrawCryptWardenBoss(Matrix root, float stride, float liftPhase, float move, float breathe, float recoil, bool attacking, float attackT, bool isSpecial, float totalTime, Func<Color, Color> tint, Vector3 emissive)
    {
        Color plate = tint(new Color(66, 62, 82));
        Color gold = tint(new Color(235, 184, 78));
        Color crimsonCloth = tint(new Color(132, 22, 32));
        Color skullBone = tint(new Color(224, 214, 196));
        Color bladeGlow = new(255, 78, 48);

        float swingCurve = attacking && !isSpecial ? EvaluateSwingCurve(attackT) : 0f;
        float ritualPulse = attacking && isSpecial ? MathF.Sin(SmoothStep(attackT) * MathF.PI) : 0f;

        // Pleated Royal Battle-Skirt over marching armored greaves
        DrawLit(_robeMesh, Matrix.CreateScale(1.18f, 1.12f, 1.12f) * Matrix.CreateRotationZ(stride * 0.05f) * root, _clothTex, crimsonCloth, emissive, 14f);
        DrawLit(_limbMesh, Matrix.CreateScale(0.32f, 0.52f, 0.32f) * Matrix.CreateRotationX(stride * 0.62f + MathF.Max(0f, liftPhase) * 0.22f * move) * Matrix.CreateTranslation(-0.24f, 0.38f, 0.06f) * root, _metalTex, plate, emissive, 64f);
        DrawLit(_limbMesh, Matrix.CreateScale(0.32f, 0.52f, 0.32f) * Matrix.CreateRotationX(-stride * 0.62f + MathF.Max(0f, -liftPhase) * 0.22f * move) * Matrix.CreateTranslation(0.24f, 0.38f, 0.06f) * root, _metalTex, plate, emissive, 64f);

        // Towering Sculpted Dread-Plate Cuirass (arches back on ritual cast, twists into greatsword sweep)
        float upperPitch = 0.08f * move + swingCurve * 0.22f - ritualPulse * 0.24f - recoil * 0.14f;
        float upperTwist = -stride * 0.14f + swingCurve * 0.54f;
        Matrix upper = Matrix.CreateRotationX(upperPitch)
            * Matrix.CreateRotationY(upperTwist)
            * Matrix.CreateTranslation(0f, 1.06f + breathe * 0.025f, 0f)
            * root;
        DrawLit(_torsoMesh, Matrix.CreateScale(1.24f, 1.04f, 1.12f) * Matrix.CreateTranslation(0f, 0.38f, 0f) * upper, _metalTex, plate, emissive, 80f);
        DrawLit(_crystalMesh, Matrix.CreateScale(0.48f, 0.36f, 0.18f) * Matrix.CreateTranslation(0f, 0.34f, 0.36f) * upper, _whiteTex, bladeGlow, new Vector3(0.95f, 0.25f, 0.12f) * (1f + ritualPulse * 0.6f), 90f);

        // Massive Tiered Spiked Pauldrons
        float pLift = breathe * 0.02f + ritualPulse * 0.08f;
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.82f, 0.70f, 0.82f) * Matrix.CreateRotationZ(0.38f) * Matrix.CreateTranslation(-0.68f, 0.76f + pLift, 0f) * upper, _metalTex, plate, emissive, 82f);
        DrawLit(_pauldronMesh, Matrix.CreateScale(0.82f, 0.70f, 0.82f) * Matrix.CreateRotationZ(-0.38f) * Matrix.CreateTranslation(0.68f, 0.76f + pLift, 0f) * upper, _metalTex, plate, emissive, 82f);
        DrawLit(_hornMesh, Matrix.CreateScale(0.75f) * Matrix.CreateRotationZ(-0.4f) * Matrix.CreateTranslation(0.76f, 0.86f + pLift, 0f) * upper, _metalTex, gold, emissive, 88f);
        DrawLit(_hornMesh, Matrix.CreateScale(-0.75f, 0.75f, 0.75f) * Matrix.CreateRotationZ(0.4f) * Matrix.CreateTranslation(-0.76f, 0.86f + pLift, 0f) * upper, _metalTex, gold, emissive, 88f);

        // Armored Gorget + Sculpted Dread Skull + Gilded Spiked Crown + Burning Crimson Eyes
        DrawLit(_cylinderMesh, Matrix.CreateScale(0.36f, 0.20f, 0.36f) * Matrix.CreateTranslation(0f, 0.94f, 0.02f) * upper, _metalTex, plate, emissive, 74f);
        Matrix head = Matrix.CreateRotationX(-upperPitch * 0.45f - recoil * 0.18f - ritualPulse * 0.15f)
            * Matrix.CreateRotationY(-upperTwist * 0.50f)
            * Matrix.CreateTranslation(0f, 1.16f, 0.04f)
            * upper;
        DrawLit(_skullMesh, Matrix.CreateScale(1.24f, 1.28f, 1.24f) * head, _boneTex, skullBone, emissive, 34f);
        DrawLit(_crownMesh, Matrix.CreateScale(0.80f) * Matrix.CreateTranslation(0f, 0.17f, -0.01f) * head, _metalTex, gold, new Vector3(0.42f, 0.28f, 0.06f), 92f);
        DrawLit(_sphereMesh, Matrix.CreateScale(0.085f) * Matrix.CreateTranslation(-0.085f, 0.02f, 0.205f) * head, _whiteTex, bladeGlow, new Vector3(1.0f, 0.24f, 0.14f));
        DrawLit(_sphereMesh, Matrix.CreateScale(0.085f) * Matrix.CreateTranslation(0.085f, 0.02f, 0.205f) * head, _whiteTex, bladeGlow, new Vector3(1.0f, 0.24f, 0.14f));

        // 2-Segment Billowing Royal Mantle
        float mantlePhase = totalTime * 3.0f + move * 2.5f;
        float mWave1 = MathF.Sin(mantlePhase) * (0.08f + move * 0.06f + ritualPulse * 0.14f);
        float mWave2 = MathF.Sin(mantlePhase - 1.2f) * (0.12f + move * 0.08f + ritualPulse * 0.18f);
        Matrix cape1 = Matrix.CreateRotationX(-(0.24f + move * 0.18f + ritualPulse * 0.35f + mWave1)) * Matrix.CreateTranslation(0f, 0.74f, -0.34f) * upper;
        DrawLit(_boxMesh, Matrix.CreateScale(1.06f, 0.66f, 0.06f) * Matrix.CreateTranslation(0f, -0.33f, 0f) * cape1, _clothTex, crimsonCloth, emissive, 14f);
        Matrix cape2 = Matrix.CreateRotationX(-(0.10f + mWave2)) * Matrix.CreateTranslation(0f, -0.64f, 0f) * cape1;
        DrawLit(_boxMesh, Matrix.CreateScale(1.18f, 0.64f, 0.055f) * Matrix.CreateTranslation(0f, -0.32f, 0f) * cape2, _clothTex, crimsonCloth, emissive, 14f);

        // Left Armored Arm (flares wide during fire-orb ritual, counter-swings on walk/slash)
        Matrix leftArm = Matrix.CreateRotationX(0.28f - stride * 0.30f + ritualPulse * 1.45f - swingCurve * 0.35f)
            * Matrix.CreateRotationZ(-ritualPulse * 0.55f)
            * Matrix.CreateTranslation(-0.68f, 0.58f, 0.06f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.34f, 0.68f, 0.34f) * Matrix.CreateTranslation(0f, -0.30f, 0f) * leftArm, _metalTex, plate, emissive, 74f);

        // Right Arm + Giant Runic Executioner Greatsword (skyward raise on ritual, heavy arc on melee)
        float rightPitch = 0.30f + stride * 0.28f + swingCurve * 1.38f + ritualPulse * 2.15f;
        float rightYaw = -0.14f + swingCurve * 0.78f;
        Matrix rightArm = Matrix.CreateRotationX(rightPitch)
            * Matrix.CreateRotationY(rightYaw)
            * Matrix.CreateRotationZ(ritualPulse * 0.35f)
            * Matrix.CreateTranslation(0.68f, 0.58f, 0.10f)
            * upper;
        DrawLit(_limbMesh, Matrix.CreateScale(0.34f, 0.68f, 0.34f) * Matrix.CreateTranslation(0f, -0.30f, 0f) * rightArm, _metalTex, plate, emissive, 74f);

        Matrix sword = Matrix.CreateScale(1.38f) * Matrix.CreateRotationX(0.32f + swingCurve * 0.52f - ritualPulse * 0.35f) * Matrix.CreateTranslation(0f, -0.64f, 0.12f) * rightArm;
        DrawLit(_boxMesh, Matrix.CreateScale(0.68f, 0.10f, 0.12f) * Matrix.CreateTranslation(0f, 0.14f, 0f) * sword, _metalTex, gold, new Vector3(0.35f, 0.22f, 0.05f), 88f);
        DrawLit(_greatswordBladeMesh, Matrix.CreateTranslation(0f, 0.16f, 0f) * sword, _metalTex, bladeGlow, new Vector3(0.88f, 0.22f, 0.12f), 96f);
    }

    private void DrawLootModels(CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var drop in combat.LootDrops)
        {
            if (!IsVisible(drop.Position, focus, 66f)) continue;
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

    private void DrawHealthGlobes(CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var g in combat.HealthGlobes)
        {
            if (!IsVisible(g.Position, focus, 66f)) continue;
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

    private void DrawGroundedShadows(ArenaMap map, CombatSystem combat, Vector3 focus)
    {
        DrawGroundDecal(combat.Player.Position, 1.05f, new Color(0, 0, 0, 165));

        foreach (var npc in map.Npcs)
        {
            if (!IsVisible(npc.Position, focus, 66f)) continue;
            DrawGroundDecal(npc.Position, 1.0f, new Color(0, 0, 0, 155));
        }

        foreach (var e in combat.Enemies)
        {
            if (!IsVisible(e.Position, focus, 66f)) continue;
            float alpha = e.IsDead ? 140f * Math.Clamp(e.DeathTimer / 0.45f, 0f, 1f) : 160f;
            DrawGroundDecal(e.Position, e.Radius * 1.65f, new Color(0, 0, 0, (int)alpha));
        }

        foreach (var drop in combat.LootDrops)
        {
            if (!IsVisible(drop.Position, focus, 66f)) continue;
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

    private void DrawBrazierFlamesAndPools(ArenaMap map, Vector3 focus, float totalTime)
    {
        foreach (var b in map.Braziers)
        {
            if (!IsVisible(b.Position, focus, 68f)) continue;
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

    private void DrawHeroAuraAndSelection(ArenaMap map, CombatSystem combat, Vector3 focus, float totalTime)
    {
        DrawUnlit(_ringMesh,
            Matrix.CreateScale(0.95f) * Matrix.CreateTranslation(combat.Player.Position + Vector3.Up * 0.07f),
            _whiteTex, new Color(110, 195, 255), 0.42f);

        // Town NPC friendly aura & hover selection ring
        foreach (var npc in map.Npcs)
        {
            if (!IsVisible(npc.Position, focus, 66f)) continue;
            bool hovered = combat.HoveredNpc == npc;
            float pulse = 1f + MathF.Sin(totalTime * 3.2f + npc.Position.X) * 0.06f;
            DrawUnlit(_ringMesh,
                Matrix.CreateScale((hovered ? 1.32f : 1.05f) * pulse) * Matrix.CreateTranslation(npc.Position + Vector3.Up * 0.08f),
                _whiteTex, npc.AccentColor, hovered ? 0.88f : 0.45f);
        }

        foreach (var e in combat.Enemies)
        {
            if (e.IsDead || !IsVisible(e.Position, focus, 66f)) continue;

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

    private void DrawLootBeams(CombatSystem combat, Vector3 focus, float totalTime)
    {
        foreach (var drop in combat.LootDrops)
        {
            if (!drop.Landed || !IsVisible(drop.Position, focus, 66f)) continue;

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

    private void DrawParticles(CombatSystem combat, Vector3 focus)
    {
        foreach (var pt in combat.Particles)
        {
            if (!IsVisible(pt.Position, focus, 66f)) continue;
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
        _townFloorMesh.Dispose();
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
        _townWallBayMesh.Dispose();
        _outerWallBayMesh.Dispose();
        _wallButtressMesh.Dispose();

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
        _procFloorTex.Dispose();
        _procWildernessTex.Dispose();
        _procTimberTex.Dispose();
        _procWallTex.Dispose();
        _procRuneTex.Dispose();
        _procMetalTex.Dispose();
        _procClothTex.Dispose();
        _procBoneTex.Dispose();
        _procMagmaSkinTex.Dispose();
        _radialGlowTex.Dispose();

        _fancyFloorTex?.Dispose();
        _fancyWildernessTex?.Dispose();
        _fancyTimberTex?.Dispose();
        _fancyHouseWallTex?.Dispose();
        _fancyRoofTex?.Dispose();
        _fancyWallTex?.Dispose();
        _fancyRuneTex?.Dispose();
        _fancyMetalTex?.Dispose();
        _fancyClothTex?.Dispose();
        _fancyLeatherTex?.Dispose();
        _fancySkinTex?.Dispose();
        _fancyBoneTex?.Dispose();
        _fancyMagmaSkinTex?.Dispose();
    }
}
