using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshes.Core;
using SanctumOfAshes.Gameplay;
using SanctumOfAshes.World;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Modern dark-glass ARPG HUD renderer: frosted obsidian panels with 9-slice rounded
/// corners and drop shadows, animated glass health/mana orbs, procedural skill icons
/// with keycap badges and hover tooltips, circular radar minimap, sleek target/boss bar,
/// modern loot nameplates, interactive hero/gear drawer, and framed modal overlays.
/// </summary>
public sealed class HudRenderer : IDisposable
{
    private const int NineSliceTexSize = 64;
    private const int NineSliceCorner = 16;
    private const int ShadowTexSize = 64;
    private const int ShadowCorner = 24;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly Texture2D _circleTex;
    private readonly Texture2D _ringTex;
    private readonly Texture2D _glowTex;
    private readonly Texture2D _roundedTex;
    private readonly Texture2D _roundedBorderTex;
    private readonly Texture2D _shadowTex;
    private readonly Texture2D _glassSheenTex;
    private readonly Texture2D _barSheenTex;
    private readonly Texture2D _orbGlassTex;
    private readonly Texture2D _radarFrameTex;
    private readonly Dictionary<ProceduralTextureFactory.SkillIconKind, Texture2D> _skillIcons;
    private readonly BitmapFont _font;

    private readonly List<(Rectangle Rect, int BackpackIndex)> _backpackHitboxes = [];

    // Modern dark-glass palette
    private static readonly Color GlassFill = new(12, 14, 21, 218);
    private static readonly Color GlassFillDeep = new(9, 11, 17, 236);
    private static readonly Color GlassCardFill = new(20, 23, 34, 218);
    private static readonly Color GlassCardHover = new(32, 37, 54, 236);
    private static readonly Color BorderSubtle = new(82, 92, 116, 138);
    private static readonly Color BorderAccent = new(214, 168, 92, 185);
    private static readonly Color TextPrimary = new(242, 244, 250);
    private static readonly Color TextMuted = new(148, 156, 176);
    private static readonly Color GoldAccent = new(242, 198, 108);
    private static readonly Color EmberAccent = new(240, 126, 58);

    public HudRenderer(GraphicsDevice device)
    {
        _device = device;
        _spriteBatch = new SpriteBatch(device);
        _pixel = ProceduralTextureFactory.CreateWhitePixel(device);
        _circleTex = ProceduralTextureFactory.CreateCircleDisc(device, 128, ringOnly: false);
        _ringTex = ProceduralTextureFactory.CreateCircleDisc(device, 128, ringOnly: true);
        _glowTex = ProceduralTextureFactory.CreateRadialGlow(device, 128, 2.0f);
        _roundedTex = ProceduralTextureFactory.CreateRoundedRect(device, NineSliceTexSize, 13f);
        _roundedBorderTex = ProceduralTextureFactory.CreateRoundedBorder(device, NineSliceTexSize, 13f, 1.6f);
        _shadowTex = ProceduralTextureFactory.CreateDropShadow(device, ShadowTexSize, 12f, 12f);
        _glassSheenTex = ProceduralTextureFactory.CreateVerticalGradient(
            device,
            64,
            new Color(255, 255, 255, 16),
            new Color(0, 0, 0, 18));
        _barSheenTex = ProceduralTextureFactory.CreateVerticalGradient(
            device,
            32,
            new Color(255, 255, 255, 64),
            new Color(0, 0, 0, 38));
        _orbGlassTex = ProceduralTextureFactory.CreateGlassOrbOverlay(device, 128);
        _radarFrameTex = ProceduralTextureFactory.CreateRadarFrame(device, 192);

        _skillIcons = new Dictionary<ProceduralTextureFactory.SkillIconKind, Texture2D>
        {
            [ProceduralTextureFactory.SkillIconKind.Cleave] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Cleave),
            [ProceduralTextureFactory.SkillIconKind.Whirlwind] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Whirlwind),
            [ProceduralTextureFactory.SkillIconKind.Meteor] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Meteor),
            [ProceduralTextureFactory.SkillIconKind.FrostNova] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.FrostNova),
            [ProceduralTextureFactory.SkillIconKind.Dash] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Dash),
            [ProceduralTextureFactory.SkillIconKind.Potion] = ProceduralTextureFactory.CreateSkillIcon(device, ProceduralTextureFactory.SkillIconKind.Potion),
        };

        _font = new BitmapFont(device);
    }

    public bool TryHandleInventoryClick(Vector2 mousePos, CombatSystem combat)
    {
        foreach (var (rect, index) in _backpackHitboxes)
        {
            if (rect.Contains((int)mousePos.X, (int)mousePos.Y))
            {
                combat.EquipFromBackpack(index);
                return true;
            }
        }
        return false;
    }

    public void Draw(
        GameScreenState screenState,
        CombatSystem combat,
        ArenaMap map,
        IsometricCamera camera,
        bool inventoryOpen,
        float totalTime)
    {
        var vp = _device.Viewport;
        var mouse = Mouse.GetState();
        var mousePoint = new Point(mouse.X, mouse.Y);

        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp);

        if (screenState == GameScreenState.Title)
        {
            DrawTitleOverlay(vp, totalTime, mousePoint);
            _spriteBatch.End();
            return;
        }

        // World-projected overlays (NPC nameplates, floating damage numbers, loot nameplates, enemy health bars)
        DrawWorldOverlays(vp, combat, map, camera);

        // Modern ARPG HUD
        DrawRunStatsPill(combat);
        DrawTopTargetBar(vp, combat);
        DrawMinimap(vp, combat, map, totalTime);
        DrawBottomActionBar(vp, combat, totalTime, mousePoint);
        DrawBanners(vp, combat);

        if (inventoryOpen)
        {
            DrawInventoryOverlay(vp, combat, mousePoint);
        }

        if (screenState == GameScreenState.Paused)
        {
            DrawModalBanner(
                vp,
                "GAME PAUSED",
                "ESC  RESUME     •     R  RESTART RUN",
                GoldAccent,
                combat);
        }
        else if (screenState == GameScreenState.Dead)
        {
            DrawModalBanner(
                vp,
                "YOU HAVE FALLEN",
                "ENTER OR SPACE  RISE AGAIN",
                new Color(238, 76, 76),
                combat);
        }

        _spriteBatch.End();
    }

    private void DrawWorldOverlays(Viewport vp, CombatSystem combat, ArenaMap map, IsometricCamera camera)
    {
        // Town NPC glass nameplates (name + service role)
        foreach (var npc in map.Npcs)
        {
            bool hovered = combat.HoveredNpc == npc;
            float dx = npc.Position.X - combat.Player.Position.X;
            float dz = npc.Position.Z - combat.Player.Position.Z;
            if (!hovered && dx * dx + dz * dz > 28f * 28f) continue;
            if (!camera.TryWorldToScreen(npc.Position + Vector3.Up * 2.55f, vp, out var screenPos)) continue;

            Vector2 nameSize = _font.Measure(npc.Name, 1.65f);
            Vector2 roleSize = _font.Measure(npc.Role, 1.38f);
            int boxW = (int)MathF.Max(nameSize.X, roleSize.X) + 28;
            int boxH = 44;
            int lift = hovered ? 4 : 0;
            var box = new Rectangle((int)(screenPos.X - boxW * 0.5f), (int)(screenPos.Y - boxH * 0.5f) - lift, boxW, boxH);

            DrawGlassCard(
                box,
                hovered ? new Color(24, 30, 44, 240) : new Color(11, 14, 22, 214),
                hovered ? npc.AccentColor : WithAlpha(npc.AccentColor, 155),
                corner: 8,
                shadowAlpha: hovered ? 145 : 95);

            DrawNineSlice(_roundedTex, new Rectangle(box.X + 4, box.Y + 6, 3, box.Height - 12), npc.AccentColor, 2);
            _font.Draw(_spriteBatch, npc.Name, new Vector2(box.X + 14, box.Y + 6), hovered ? Color.White : npc.AccentColor, 1.65f);
            _font.Draw(_spriteBatch, npc.Role, new Vector2(box.X + 14, box.Y + 25), TextMuted, 1.38f, shadow: false);
        }

        // Sleek rounded health bars above damaged enemies
        foreach (var e in combat.Enemies)
        {
            if (e.IsDead || e.Health >= e.MaxHealth) continue;
            if (!camera.TryWorldToScreen(e.Position + Vector3.Up * (2.45f * e.Scale), vp, out var screenPos)) continue;

            int w = e.Kind == EnemyKind.CryptWardenBoss ? 98 : e.IsElite ? 64 : 50;
            int h = e.Kind == EnemyKind.CryptWardenBoss ? 8 : 6;
            var bg = new Rectangle((int)screenPos.X - w / 2, (int)screenPos.Y, w, h);

            DrawNineSlice(_roundedTex, bg, new Color(8, 10, 15, 220), 3);

            float pct = Math.Clamp(e.Health / e.MaxHealth, 0f, 1f);
            int fillW = Math.Max(2, (int)((w - 2) * pct));
            var fillRect = new Rectangle(bg.X + 1, bg.Y + 1, fillW, h - 2);
            Color fill = e.Kind == EnemyKind.CryptWardenBoss
                ? new Color(242, 96, 46)
                : e.IsElite
                    ? new Color(242, 182, 54)
                    : new Color(224, 58, 66);

            DrawNineSlice(_roundedTex, fillRect, fill, 2);
            _spriteBatch.Draw(_barSheenTex, fillRect, new Color(255, 255, 255, 110));
        }

        // Modern glass loot nameplates with left rarity accent stripe
        foreach (var drop in combat.LootDrops)
        {
            if (!drop.Landed) continue;
            bool show = combat.ShowLootLabels
                || drop == combat.HoveredLoot
                || drop.Item.Rarity >= ItemRarity.Rare;
            if (!show) continue;

            if (!camera.TryWorldToScreen(drop.Position + Vector3.Up * 1.18f, vp, out var screenPos)) continue;

            bool hovered = drop == combat.HoveredLoot;
            float fontScale = hovered ? 1.75f : 1.6f;
            string label = drop.Item.Name;
            Vector2 size = _font.Measure(label, fontScale);

            int padLeft = 15;
            int padRight = 12;
            int padY = 6;
            int lift = hovered ? 3 : 0;

            var box = new Rectangle(
                (int)(screenPos.X - (size.X + padLeft + padRight) * 0.5f),
                (int)(screenPos.Y - size.Y * 0.5f - padY) - lift,
                (int)size.X + padLeft + padRight,
                (int)size.Y + padY * 2);

            DrawGlassCard(
                box,
                hovered ? new Color(28, 30, 44, 240) : new Color(12, 14, 22, 212),
                hovered ? drop.Item.RarityColor : WithAlpha(drop.Item.RarityColor, 165),
                corner: 7,
                shadowAlpha: hovered ? 150 : 95);

            // Rarity accent bar on the left edge
            var stripe = new Rectangle(box.X + 4, box.Y + 4, 3, box.Height - 8);
            DrawNineSlice(_roundedTex, stripe, drop.Item.RarityColor, 2);

            _font.Draw(
                _spriteBatch,
                label,
                new Vector2(box.X + padLeft, MathF.Round(box.Center.Y - size.Y * 0.5f)),
                hovered ? Color.White : drop.Item.RarityColor,
                fontScale);
        }

        // Crisp anti-aliased floating damage & status numbers
        foreach (var ft in combat.FloatingTexts)
        {
            if (!camera.TryWorldToScreen(ft.WorldPosition, vp, out var screenPos)) continue;
            float t = Math.Clamp(ft.Age / ft.Lifetime, 0f, 1f);
            float alpha = 1f - t * t;
            float pop = t < 0.14f ? MathHelper.Lerp(1.22f, 1f, t / 0.14f) : 1f;
            var col = new Color(ft.Color.R, ft.Color.G, ft.Color.B, (int)(alpha * 255f));
            _font.DrawCentered(_spriteBatch, ft.Text, screenPos, col, ft.Scale * pop);
        }
    }

    private void DrawRunStatsPill(CombatSystem combat)
    {
        var stats = combat.Player.Stats;
        var rect = new Rectangle(20, 20, 496, 62);
        Color accent = combat.IsPlayerInTown ? new Color(110, 238, 198) : GoldAccent;
        DrawGlassCard(rect, GlassFill, combat.IsPlayerInTown ? WithAlpha(accent, 145) : BorderSubtle, corner: 12, shadowAlpha: 125);

        // Subtle top highlight accent
        DrawRect(new Rectangle(rect.X + 14, rect.Y + 1, rect.Width - 28, 1), WithAlpha(accent, 80));

        // Left zone readout
        int zoneW = 236;
        string zoneLabel = combat.IsPlayerInTown ? "SAFE ZONE" : "REGION";
        string zoneName = ArenaMap.GetRegionDisplayName(combat.CurrentRegion);
        _font.Draw(_spriteBatch, zoneLabel, new Vector2(rect.X + 16, rect.Y + 10), combat.IsPlayerInTown ? accent : TextMuted, 1.38f, shadow: false);
        _font.Draw(_spriteBatch, zoneName, new Vector2(rect.X + 16, rect.Y + 30), combat.IsPlayerInTown ? Color.White : GoldAccent, 1.8f);

        // Right 3 numeric columns
        int statX = rect.X + zoneW;
        int colW = (rect.Width - zoneW) / 3;
        DrawStatColumn(statX + colW * 0, rect.Y, colW, rect.Height, "LVL", $"{stats.Level}", TextPrimary, showDivider: true);
        DrawStatColumn(statX + colW * 1, rect.Y, colW, rect.Height, "SLAIN", $"{stats.Kills}", new Color(238, 118, 118), showDivider: true);
        DrawStatColumn(statX + colW * 2, rect.Y, colW, rect.Height, "GOLD", $"{stats.Gold}", new Color(246, 206, 98), showDivider: true);
    }

    private void DrawStatColumn(int x, int y, int w, int h, string label, string value, Color valueColor, bool showDivider)
    {
        if (showDivider)
        {
            DrawRect(new Rectangle(x, y + 12, 1, h - 24), new Color(255, 255, 255, 24));
        }

        float cx = x + w * 0.5f;
        _font.DrawCentered(_spriteBatch, label, new Vector2(cx, y + 16), TextMuted, 1.4f, shadow: false);
        _font.DrawCentered(_spriteBatch, value, new Vector2(cx, y + 40), valueColor, 2.15f);
    }

    private void DrawTopTargetBar(Viewport vp, CombatSystem combat)
    {
        EnemyEntity? featured = combat.HoveredEnemy is { IsDead: false } ? combat.HoveredEnemy : combat.ActiveBoss;
        if (featured is null || featured.IsDead)
        {
            return;
        }

        bool isBoss = featured.Kind == EnemyKind.CryptWardenBoss;
        int w = isBoss ? 520 : 456;
        int h = 62;
        var rect = new Rectangle((vp.Width - w) / 2, 20, w, h);

        Color accent = isBoss
            ? new Color(248, 112, 52)
            : featured.IsElite
                ? new Color(246, 198, 72)
                : new Color(216, 72, 78);

        // Soft ambient glow behind boss bar
        if (isBoss)
        {
            _spriteBatch.Draw(_glowTex, new Rectangle(rect.X - 30, rect.Y - 18, rect.Width + 60, rect.Height + 36), WithAlpha(accent, 42));
        }

        DrawGlassCard(rect, GlassFillDeep, WithAlpha(accent, 190), corner: 12, shadowAlpha: 145);

        // Top accent bar gleam
        DrawRect(new Rectangle(rect.X + 16, rect.Y + 1, rect.Width - 32, 2), WithAlpha(accent, 150));

        // Optional Boss / Elite tag pill on left
        int titleX = rect.X + 14;
        if (isBoss || featured.IsElite)
        {
            string tag = isBoss ? "BOSS" : "ELITE";
            Vector2 tagSize = _font.Measure(tag, 1.4f);
            var tagRect = new Rectangle(titleX, rect.Y + 9, (int)tagSize.X + 14, 20);
            DrawNineSlice(_roundedTex, tagRect, WithAlpha(accent, 52), 5);
            DrawNineSlice(_roundedBorderTex, tagRect, WithAlpha(accent, 185), 5);
            _font.DrawCentered(_spriteBatch, tag, new Vector2(tagRect.Center.X, tagRect.Center.Y), accent, 1.4f, shadow: false);
            titleX = tagRect.Right + 10;
        }

        _font.Draw(_spriteBatch, featured.DisplayName, new Vector2(titleX, rect.Y + 11), TextPrimary, 1.75f);

        // Numeric HP on top-right
        string hpText = $"{MathF.Ceiling(featured.Health)} / {MathF.Ceiling(featured.MaxHealth)}";
        Vector2 hpSize = _font.Measure(hpText, 1.5f);
        _font.Draw(_spriteBatch, hpText, new Vector2(rect.Right - 14 - hpSize.X, rect.Y + 13), TextMuted, 1.5f);

        // Rounded glossy health bar
        var track = new Rectangle(rect.X + 14, rect.Y + 39, rect.Width - 28, 12);
        DrawNineSlice(_roundedTex, track, new Color(28, 16, 22, 235), 5);

        float pct = Math.Clamp(featured.Health / featured.MaxHealth, 0f, 1f);
        int fillW = (int)((track.Width - 2) * pct);
        if (fillW > 2)
        {
            var fillRect = new Rectangle(track.X + 1, track.Y + 1, fillW, track.Height - 2);
            Color fillCol = isBoss ? new Color(236, 76, 46) : new Color(216, 46, 56);
            DrawNineSlice(_roundedTex, fillRect, fillCol, 4);
            _spriteBatch.Draw(_barSheenTex, fillRect, new Color(255, 255, 255, 130));
        }

        DrawNineSlice(_roundedBorderTex, track, new Color(255, 255, 255, 32), 5);
    }

    private void DrawMinimap(Viewport vp, CombatSystem combat, ArenaMap map, float totalTime)
    {
        int size = 176;
        var rect = new Rectangle(vp.Width - size - 20, 20, size, size);
        Vector2 center = new(rect.Center.X, rect.Center.Y);
        float maxBlipRadius = size * 0.43f;
        const float radarWorldRadius = 64f;
        float scale = maxBlipRadius / radarWorldRadius;
        Vector3 playerPos = combat.Player.Position;

        // Soft circular drop shadow beneath radar
        _spriteBatch.Draw(_glowTex, new Rectangle(rect.X - 10, rect.Y - 6, size + 20, size + 22), new Color(0, 0, 0, 145));

        // Sleek circular radar frame
        _spriteBatch.Draw(_radarFrameTex, rect, Color.White);

        bool TryToRadar(Vector3 pos, out Vector2 pt)
        {
            var offset = new Vector2((pos.X - playerPos.X) * scale, (pos.Z - playerPos.Z) * scale);
            if (offset.LengthSquared() > maxBlipRadius * maxBlipRadius)
            {
                pt = default;
                return false;
            }
            pt = center + offset;
            return true;
        }

        Vector2 ToRadarClamped(Vector3 pos)
        {
            var offset = new Vector2((pos.X - playerPos.X) * scale, (pos.Z - playerPos.Z) * scale);
            float len = offset.Length();
            if (len > maxBlipRadius)
            {
                offset *= maxBlipRadius / len;
            }
            return center + offset;
        }

        // Ashehaven town marker (waypoint ring if nearby, or emerald beacon on radar rim)
        Vector2 townPt = ToRadarClamped(Vector3.Zero);
        if (TryToRadar(Vector3.Zero, out var townCenter))
        {
            int townR = (int)(GameConfig.TownRadius * scale);
            _spriteBatch.Draw(
                _ringTex,
                new Rectangle((int)townCenter.X - townR, (int)townCenter.Y - townR, townR * 2, townR * 2),
                new Color(102, 232, 192, 72));
            DrawDot(townCenter, 6, new Color(110, 228, 255, 195));
        }
        else
        {
            DrawDot(townPt, 6, new Color(102, 232, 192, 185));
        }

        // Northern Ruined Cathedral dais marker
        if (TryToRadar(map.CathedralCenter, out var cathPt))
        {
            int cathR = (int)(GameConfig.SanctuaryRadius * scale);
            _spriteBatch.Draw(
                _ringTex,
                new Rectangle((int)cathPt.X - cathR, (int)cathPt.Y - cathR, cathR * 2, cathR * 2),
                new Color(238, 112, 62, 110));
        }

        // Town buildings (subtle warm-slate blocks)
        foreach (var b in map.Buildings)
        {
            if (!TryToRadar(b.Position, out var bPt)) continue;
            int bw = Math.Max(4, (int)(b.Size.X * scale));
            int bd = Math.Max(4, (int)(b.Size.Z * scale));
            DrawRect(new Rectangle((int)(bPt.X - bw * 0.5f), (int)(bPt.Y - bd * 0.5f), bw, bd), new Color(146, 134, 122, 155));
        }

        // Pillars (subtle slate dots within radar range)
        foreach (var p in map.Pillars)
        {
            if (!TryToRadar(p.Position, out var pt)) continue;
            DrawDot(pt, 4, new Color(118, 128, 152, 155));
        }

        // Town NPC blips
        foreach (var npc in map.Npcs)
        {
            if (!TryToRadar(npc.Position, out var pt)) continue;
            DrawDot(pt, 6, npc.AccentColor);
        }

        // Loot blips with subtle glow
        foreach (var d in combat.LootDrops)
        {
            if (!TryToRadar(d.Position, out var pt)) continue;
            bool leg = d.Item.Rarity == ItemRarity.Legendary;
            if (leg)
            {
                _spriteBatch.Draw(_glowTex, new Rectangle((int)pt.X - 9, (int)pt.Y - 9, 18, 18), WithAlpha(d.Item.RarityColor, 145));
            }
            DrawDot(pt, leg ? 6 : 4, d.Item.RarityColor);
        }

        // Enemy blips (boss always tracked on radar rim if alive)
        foreach (var e in combat.Enemies)
        {
            if (e.IsDead) continue;
            if (e.Kind == EnemyKind.CryptWardenBoss)
            {
                Vector2 bossPt = ToRadarClamped(e.Position);
                float pulse = 0.7f + MathF.Sin(totalTime * 5f) * 0.3f;
                _spriteBatch.Draw(_glowTex, new Rectangle((int)bossPt.X - 11, (int)bossPt.Y - 11, 22, 22), new Color(255, 112, 42, (int)(175 * pulse)));
                DrawDot(bossPt, 9, new Color(255, 124, 48));
                continue;
            }

            if (!TryToRadar(e.Position, out var pt)) continue;
            if (e.IsElite)
            {
                DrawDot(pt, 7, new Color(252, 202, 72));
            }
            else
            {
                DrawDot(pt, 5, new Color(238, 66, 68));
            }
        }

        // Player centered at radar origin + directional facing pip
        Vector2 facing = new(MathF.Sin(combat.Player.FacingYaw), MathF.Cos(combat.Player.FacingYaw));
        _spriteBatch.Draw(_glowTex, new Rectangle((int)center.X - 10, (int)center.Y - 10, 20, 20), new Color(96, 220, 255, 130));
        DrawDot(center + facing * 6f, 4, new Color(190, 245, 255, 220));
        DrawDot(center, 7, new Color(110, 232, 255));
        DrawDot(center, 3, Color.White);

        // Subtle north indicator
        _font.DrawCentered(_spriteBatch, "N", new Vector2(center.X, rect.Y + 14), new Color(196, 208, 232, 210), 1.45f, shadow: false);
    }

    private void DrawBottomActionBar(Viewport vp, CombatSystem combat, float totalTime, Point mousePoint)
    {
        var p = combat.Player;
        int dockW = 556;
        int dockH = 104;
        int dockX = (vp.Width - dockW) / 2;
        int dockY = vp.Height - dockH - 32;

        // Floating dark-glass action dock
        var dockRect = new Rectangle(dockX, dockY, dockW, dockH);
        DrawGlassCard(dockRect, GlassFillDeep, BorderSubtle, corner: 14, shadowAlpha: 165);
        DrawRect(new Rectangle(dockRect.X + 20, dockRect.Y + 1, dockRect.Width - 40, 1), new Color(255, 255, 255, 42));

        // Flanking Crimson Health Orb (left) & Sapphire Mana Orb (right)
        int orbSize = 118;
        int orbY = vp.Height - orbSize - 24;
        DrawResourceOrb(
            new Rectangle(dockX - orbSize + 10, orbY, orbSize, orbSize),
            p.Health / p.Stats.MaxHealth,
            new Color(216, 36, 54),
            new Color(255, 96, 96),
            $"{(int)MathF.Ceiling(p.Health)}",
            "HP",
            totalTime);

        DrawResourceOrb(
            new Rectangle(dockX + dockW - 10, orbY, orbSize, orbSize),
            p.Mana / p.Stats.MaxMana,
            new Color(34, 114, 238),
            new Color(98, 192, 255),
            $"{(int)MathF.Ceiling(p.Mana)}",
            "MP",
            totalTime + 1.7f);

        // 6 Modern Skill Tiles with procedural icons, keycap badges, and hover tooltips
        int slotSize = 64;
        int gap = 10;
        int totalSlotsW = 6 * slotSize + 5 * gap;
        int startX = dockX + (dockW - totalSlotsW) / 2;
        int slotY = dockY + 13;

        string? hoveredTitle = null;
        string? hoveredMeta = null;
        Rectangle hoveredRect = Rectangle.Empty;

        void DrawSlot(
            int idx,
            ProceduralTextureFactory.SkillIconKind icon,
            string hotkey,
            string title,
            string meta,
            float cooldown,
            float maxCooldown,
            Color accent,
            bool available,
            bool active = false,
            string? badge = null)
        {
            var r = new Rectangle(startX + idx * (slotSize + gap), slotY, slotSize, slotSize);
            bool hovered = r.Contains(mousePoint);
            DrawSkillSlot(r, icon, hotkey, cooldown, maxCooldown, accent, available, active, hovered, badge, totalTime);
            if (hovered)
            {
                hoveredTitle = title;
                hoveredMeta = meta;
                hoveredRect = r;
            }
        }

        DrawSlot(0, ProceduralTextureFactory.SkillIconKind.Cleave, "RMB", "ASHEN CLEAVE", $"{(int)GameConfig.CleaveManaCost} MP  •  ARC SLASH", p.CleaveCooldown, GameConfig.CleaveCooldown, new Color(244, 128, 56), p.Mana >= GameConfig.CleaveManaCost);
        DrawSlot(1, ProceduralTextureFactory.SkillIconKind.Whirlwind, "Q", "WHIRLWIND", "CHANNEL  •  SPINNING AOE", 0f, 1f, new Color(162, 206, 252), p.Mana > 4f, active: p.IsWhirlwinding);
        DrawSlot(2, ProceduralTextureFactory.SkillIconKind.Meteor, "E", "METEOR STRIKE", $"{(int)GameConfig.MeteorManaCost} MP  •  HEAVY BURST", p.MeteorCooldown, GameConfig.MeteorCooldown, new Color(255, 94, 48), p.Mana >= GameConfig.MeteorManaCost);
        DrawSlot(3, ProceduralTextureFactory.SkillIconKind.FrostNova, "C", "FROST NOVA", $"{(int)GameConfig.FrostNovaManaCost} MP  •  CHILL RING", p.FrostNovaCooldown, GameConfig.FrostNovaCooldown, new Color(92, 218, 255), p.Mana >= GameConfig.FrostNovaManaCost);
        DrawSlot(4, ProceduralTextureFactory.SkillIconKind.Dash, "SPC", "SHADOW DASH", $"{p.DashCharges}/{GameConfig.MaxDashCharges} CHARGES  •  EVADE", p.DashCharges == 0 ? GameConfig.DashCooldown - p.DashRechargeTimer : 0f, GameConfig.DashCooldown, new Color(172, 192, 245), p.DashCharges > 0, badge: $"{p.DashCharges}");
        DrawSlot(5, ProceduralTextureFactory.SkillIconKind.Potion, "R", "CRIMSON FLASK", $"{p.PotionCharges}/{GameConfig.MaxPotionCharges} LEFT  •  HEAL", p.PotionCooldownTimer, GameConfig.PotionCooldown, new Color(238, 62, 86), p.PotionCharges > 0, badge: $"×{p.PotionCharges}");

        // Sleek segmented XP bar along bottom of dock
        var xpTrack = new Rectangle(dockX + 20, dockY + dockH - 16, dockW - 40, 7);
        DrawNineSlice(_roundedTex, xpTrack, new Color(20, 22, 32, 240), 3);

        float xpPct = Math.Clamp(p.Stats.Experience / (float)p.Stats.ExperienceToNext, 0f, 1f);
        int xpFillW = (int)((xpTrack.Width - 2) * xpPct);
        if (xpFillW > 2)
        {
            var xpFill = new Rectangle(xpTrack.X + 1, xpTrack.Y + 1, xpFillW, xpTrack.Height - 2);
            DrawNineSlice(_roundedTex, xpFill, new Color(238, 186, 68), 3);
            _spriteBatch.Draw(_barSheenTex, xpFill, new Color(255, 255, 255, 120));
        }

        // 10 crisp subtle segment ticks across XP track
        for (int seg = 1; seg < 10; seg++)
        {
            int sx = xpTrack.X + (xpTrack.Width * seg) / 10;
            DrawRect(new Rectangle(sx, xpTrack.Y + 1, 1, xpTrack.Height - 2), new Color(8, 10, 16, 150));
        }

        // Minimalist controls strip centered underneath the dock
        _font.DrawCentered(
            _spriteBatch,
            "LMB MOVE/ATTACK   •   WASD MOVE   •   T TOWN PORTAL   •   TAB GEAR   •   ALT LOOT   •   SCROLL ZOOM",
            new Vector2(vp.Width * 0.5f, vp.Height - 15),
            new Color(172, 180, 202, 210),
            1.45f,
            shadow: false);

        // Floating tooltip above hovered skill tile
        if (hoveredTitle is not null && hoveredMeta is not null)
        {
            Vector2 tSize = _font.Measure(hoveredTitle, 1.75f);
            Vector2 mSize = _font.Measure(hoveredMeta, 1.45f);
            int tipW = (int)MathF.Max(tSize.X, mSize.X) + 30;
            int tipH = 52;
            var tipRect = new Rectangle(
                Math.Clamp(hoveredRect.Center.X - tipW / 2, 12, vp.Width - tipW - 12),
                hoveredRect.Y - tipH - 12,
                tipW,
                tipH);

            DrawGlassCard(tipRect, GlassFillDeep, BorderAccent, corner: 9, shadowAlpha: 155);
            _font.DrawCentered(_spriteBatch, hoveredTitle, new Vector2(tipRect.Center.X, tipRect.Y + 16), TextPrimary, 1.75f);
            _font.DrawCentered(_spriteBatch, hoveredMeta, new Vector2(tipRect.Center.X, tipRect.Y + 36), TextMuted, 1.45f, shadow: false);
        }
    }

    private void DrawResourceOrb(
        Rectangle bounds,
        float fillFraction,
        Color deepLiquid,
        Color brightLiquid,
        string valueText,
        string subLabel,
        float animTime)
    {
        fillFraction = Math.Clamp(fillFraction, 0f, 1f);

        // Ambient colored halo behind orb
        _spriteBatch.Draw(
            _glowTex,
            new Rectangle(bounds.X - 18, bounds.Y - 18, bounds.Width + 36, bounds.Height + 36),
            WithAlpha(deepLiquid, (int)(52 + 48 * fillFraction)));

        // Dark glass sphere interior
        _spriteBatch.Draw(_circleTex, bounds, new Color(11, 13, 20, 245));

        // Multi-tone animated liquid fill
        int fillHeight = (int)(bounds.Height * fillFraction);
        if (fillHeight > 2)
        {
            int srcY = (int)((1f - fillFraction) * _circleTex.Height);
            var src = new Rectangle(0, srcY, _circleTex.Width, Math.Max(1, _circleTex.Height - srcY));
            var dst = new Rectangle(bounds.X, bounds.Y + (bounds.Height - fillHeight), bounds.Width, fillHeight);
            _spriteBatch.Draw(_circleTex, dst, src, deepLiquid);

            // Soft shimmering upper liquid glow band
            int waveShift = (int)(MathF.Sin(animTime * 2.6f) * 3f);
            int glowH = Math.Min(fillHeight, 26);
            int glowSrcH = Math.Max(1, (int)(_circleTex.Height * (glowH / (float)bounds.Height)));
            var topSrc = new Rectangle(0, srcY, _circleTex.Width, Math.Min(_circleTex.Height - srcY, glowSrcH));
            var topDst = new Rectangle(bounds.X, dst.Y + Math.Max(0, waveShift / 2), bounds.Width, glowH);
            _spriteBatch.Draw(_circleTex, topDst, topSrc, WithAlpha(brightLiquid, 135));
        }

        // Curved glass dome specular highlight + inner rim vignette
        _spriteBatch.Draw(_orbGlassTex, bounds, Color.White);

        // Sleek brushed metallic rim
        _spriteBatch.Draw(_ringTex, bounds, new Color(138, 148, 174, 215));
        _spriteBatch.Draw(
            _ringTex,
            new Rectangle(bounds.X + 2, bounds.Y + 2, bounds.Width - 4, bounds.Height - 4),
            WithAlpha(brightLiquid, 85));

        // Clean centered numeric value + micro-label
        _font.DrawCentered(_spriteBatch, valueText, new Vector2(bounds.Center.X, bounds.Center.Y - 6), Color.White, 2.45f);
        _font.DrawCentered(_spriteBatch, subLabel, new Vector2(bounds.Center.X, bounds.Center.Y + 20), new Color(216, 224, 242, 215), 1.45f, shadow: false);
    }

    private void DrawSkillSlot(
        Rectangle rect,
        ProceduralTextureFactory.SkillIconKind iconKind,
        string hotkey,
        float cooldown,
        float maxCooldown,
        Color accent,
        bool available,
        bool active,
        bool hovered,
        string? badge,
        float totalTime)
    {
        bool onCooldown = cooldown > 0.05f && maxCooldown > 0.01f;

        Color fill = active
            ? new Color(46, 42, 68, 240)
            : hovered
                ? GlassCardHover
                : GlassCardFill;

        Color border = active
            ? Color.White
            : hovered
                ? accent
                : available && !onCooldown
                    ? WithAlpha(accent, 145)
                    : new Color(62, 68, 84, 140);

        // Subtle pulse glow when active (e.g., Whirlwind channeling) or hovered
        if (active || (hovered && available))
        {
            float pulse = active ? 0.72f + MathF.Sin(totalTime * 8f) * 0.28f : 0.55f;
            _spriteBatch.Draw(
                _glowTex,
                new Rectangle(rect.X - 10, rect.Y - 10, rect.Width + 20, rect.Height + 20),
                WithAlpha(accent, (int)(115 * pulse)));
        }

        DrawNineSlice(_roundedTex, rect, fill, 10);
        _spriteBatch.Draw(_glassSheenTex, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height / 2), Color.White);

        // Subtle radial color tint behind the icon
        if (available && !onCooldown)
        {
            _spriteBatch.Draw(
                _glowTex,
                new Rectangle(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8),
                WithAlpha(accent, active ? 115 : 58));
        }

        // Centered crisp procedural skill icon
        int iconPad = 13;
        var iconRect = new Rectangle(rect.X + iconPad, rect.Y + iconPad + 2, rect.Width - iconPad * 2, rect.Height - iconPad * 2);
        Color iconColor = !available || onCooldown
            ? new Color(112, 118, 134, 150)
            : active
                ? Color.White
                : Color.Lerp(accent, Color.White, 0.35f);

        _spriteBatch.Draw(_skillIcons[iconKind], iconRect, iconColor);

        // Cooldown curtain + bold countdown readout
        if (onCooldown)
        {
            float pct = Math.Clamp(cooldown / maxCooldown, 0f, 1f);
            int curH = Math.Max(4, (int)((rect.Height - 2) * pct));
            var curtain = new Rectangle(rect.X + 1, rect.Bottom - 1 - curH, rect.Width - 2, curH);
            DrawNineSlice(_roundedTex, curtain, new Color(7, 9, 15, 195), 6);
            _font.DrawCentered(_spriteBatch, $"{cooldown:0.0}", new Vector2(rect.Center.X, rect.Center.Y + 3), GoldAccent, 1.9f);
        }

        DrawNineSlice(_roundedBorderTex, rect, border, 10);

        // Modern keycap pill badge in top-left corner
        Vector2 hkSize = _font.Measure(hotkey, 1.38f);
        var keyPill = new Rectangle(rect.X + 3, rect.Y + 3, (int)hkSize.X + 10, 18);
        DrawNineSlice(_roundedTex, keyPill, new Color(8, 10, 16, 225), 4);
        DrawNineSlice(_roundedBorderTex, keyPill, new Color(130, 142, 172, 125), 4);
        _font.DrawCentered(_spriteBatch, hotkey, new Vector2(keyPill.Center.X, keyPill.Center.Y), new Color(226, 232, 246), 1.38f, shadow: false);

        // Optional charge/count pill in bottom-right corner
        if (badge is not null)
        {
            Vector2 bSize = _font.Measure(badge, 1.4f);
            var badgeRect = new Rectangle(rect.Right - (int)bSize.X - 13, rect.Bottom - 21, (int)bSize.X + 10, 18);
            DrawNineSlice(_roundedTex, badgeRect, new Color(10, 12, 18, 230), 4);
            _font.DrawCentered(_spriteBatch, badge, new Vector2(badgeRect.Center.X, badgeRect.Center.Y), available ? TextPrimary : TextMuted, 1.4f, shadow: false);
        }
    }

    private void DrawBanners(Viewport vp, CombatSystem combat)
    {
        if (combat.WaveBannerTimer > 0f)
        {
            float alpha = Math.Clamp(combat.WaveBannerTimer, 0f, 1f);
            string text = combat.WaveBannerText;
            Vector2 size = _font.Measure(text, 2.6f);
            var pill = new Rectangle((int)(vp.Width * 0.5f - size.X * 0.5f - 28), 88, (int)size.X + 56, 48);

            DrawGlassCard(
                pill,
                WithAlpha(GlassFillDeep, (int)(220 * alpha)),
                WithAlpha(GoldAccent, (int)(175 * alpha)),
                corner: 12,
                shadowAlpha: (int)(130 * alpha));

            _font.DrawCentered(_spriteBatch, text, new Vector2(pill.Center.X, pill.Center.Y), WithAlpha(GoldAccent, (int)(255 * alpha)), 2.6f);
        }

        if (combat.LevelUpBannerTimer > 0f)
        {
            float alpha = Math.Clamp(combat.LevelUpBannerTimer, 0f, 1f);
            string text = $"LEVEL UP  •  LEVEL {combat.Player.Stats.Level}";
            Vector2 size = _font.Measure(text, 2.0f);
            var pill = new Rectangle((int)(vp.Width * 0.5f - size.X * 0.5f - 24), 146, (int)size.X + 48, 38);

            DrawGlassCard(
                pill,
                WithAlpha(new Color(28, 24, 14), (int)(225 * alpha)),
                WithAlpha(new Color(255, 224, 112), (int)(210 * alpha)),
                corner: 10,
                shadowAlpha: (int)(120 * alpha));

            _font.DrawCentered(_spriteBatch, text, new Vector2(pill.Center.X, pill.Center.Y), WithAlpha(new Color(255, 234, 138), (int)(255 * alpha)), 2.0f);
        }
    }

    private void DrawInventoryOverlay(Viewport vp, CombatSystem combat, Point mousePoint)
    {
        _backpackHitboxes.Clear();

        int w = 468;
        int h = Math.Min(600, vp.Height - 220);
        var panel = new Rectangle(vp.Width - w - 20, 210, w, h);

        DrawGlassCard(panel, GlassFillDeep, BorderAccent, corner: 14, shadowAlpha: 170);
        DrawRect(new Rectangle(panel.X + 18, panel.Y + 1, panel.Width - 36, 2), WithAlpha(GoldAccent, 130));

        int y = panel.Y + 16;
        _font.Draw(_spriteBatch, "HERO & GEAR", new Vector2(panel.X + 18, y), GoldAccent, 2.1f);

        // TAB close badge on top-right
        var tabBadge = new Rectangle(panel.Right - 66, y - 2, 48, 24);
        DrawNineSlice(_roundedTex, tabBadge, GlassCardFill, 6);
        DrawNineSlice(_roundedBorderTex, tabBadge, BorderSubtle, 6);
        _font.DrawCentered(_spriteBatch, "TAB", new Vector2(tabBadge.Center.X, tabBadge.Center.Y), TextMuted, 1.4f, shadow: false);
        y += 34;

        // 4 Stat Pill Cards in a neat row
        var s = combat.Player.Stats;
        int statGap = 8;
        int statW = (w - 36 - statGap * 3) / 4;
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 0, y, statW, 50), "DMG", $"{(int)s.BaseDamage}", EmberAccent);
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 1, y, statW, 50), "ARMOR", $"{(int)s.ArmorRating}", new Color(138, 192, 248));
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 2, y, statW, 50), "CRIT", $"{(int)(s.CritChance * 100f)}%", GoldAccent);
        DrawMiniStatCard(new Rectangle(panel.X + 18 + (statW + statGap) * 3, y, statW, 50), "SPD", $"{s.MoveSpeed:0.0}", new Color(124, 228, 184));
        y += 64;

        _font.Draw(_spriteBatch, "EQUIPPED", new Vector2(panel.X + 18, y), TextMuted, 1.5f, shadow: false);
        y += 22;

        DrawGearRow(new Rectangle(panel.X + 16, y, w - 32, 48), "WEAPON", s.Weapon, hovered: false, equipHint: false); y += 54;
        DrawGearRow(new Rectangle(panel.X + 16, y, w - 32, 48), "ARMOR", s.Armor, hovered: false, equipHint: false); y += 54;
        DrawGearRow(new Rectangle(panel.X + 16, y, w - 32, 48), "AMULET", s.Amulet, hovered: false, equipHint: false); y += 60;

        _font.Draw(_spriteBatch, $"BACKPACK ({combat.Player.Backpack.Count})", new Vector2(panel.X + 18, y), TextMuted, 1.5f, shadow: false);
        string equipHintText = "CLICK TO EQUIP";
        Vector2 hintSize = _font.Measure(equipHintText, 1.38f);
        _font.Draw(_spriteBatch, equipHintText, new Vector2(panel.Right - 18 - hintSize.X, y + 1), new Color(140, 150, 174), 1.38f, shadow: false);
        y += 24;

        if (combat.Player.Backpack.Count == 0)
        {
            var emptyBox = new Rectangle(panel.X + 16, y, w - 32, 50);
            DrawNineSlice(_roundedTex, emptyBox, new Color(16, 18, 28, 165), 8);
            DrawNineSlice(_roundedBorderTex, emptyBox, new Color(64, 72, 92, 90), 8);
            _font.DrawCentered(_spriteBatch, "SLAY MONSTERS TO FIND LOOT", new Vector2(emptyBox.Center.X, emptyBox.Center.Y), TextMuted, 1.5f, shadow: false);
            return;
        }

        for (int i = 0; i < combat.Player.Backpack.Count && y + 46 < panel.Bottom - 10; i++)
        {
            var item = combat.Player.Backpack[i];
            var row = new Rectangle(panel.X + 16, y, w - 32, 46);
            _backpackHitboxes.Add((row, i));
            bool hovered = row.Contains(mousePoint);
            DrawGearRow(row, item.Slot.ToString().ToUpperInvariant(), item, hovered, equipHint: hovered);
            y += 51;
        }
    }

    private void DrawMiniStatCard(Rectangle rect, string label, string value, Color accent)
    {
        DrawNineSlice(_roundedTex, rect, GlassCardFill, 8);
        DrawNineSlice(_roundedBorderTex, rect, BorderSubtle, 8);
        _font.DrawCentered(_spriteBatch, label, new Vector2(rect.Center.X, rect.Y + 14), TextMuted, 1.38f, shadow: false);
        _font.DrawCentered(_spriteBatch, value, new Vector2(rect.Center.X, rect.Y + 34), accent, 1.95f);
    }

    private void DrawGearRow(Rectangle rect, string slotLabel, LootItem? item, bool hovered, bool equipHint)
    {
        Color rarityCol = item?.RarityColor ?? new Color(78, 84, 102);
        Color fill = hovered ? GlassCardHover : GlassCardFill;
        Color border = hovered ? rarityCol : WithAlpha(rarityCol, item is null ? 75 : 135);

        DrawNineSlice(_roundedTex, rect, fill, 9);
        DrawNineSlice(_roundedBorderTex, rect, border, 9);

        // Left rarity accent stripe
        DrawNineSlice(_roundedTex, new Rectangle(rect.X + 4, rect.Y + 6, 3, rect.Height - 12), rarityCol, 2);

        if (item is null)
        {
            _font.Draw(_spriteBatch, $"{slotLabel}  •  EMPTY", new Vector2(rect.X + 15, rect.Center.Y - 6), new Color(124, 132, 154), 1.5f, shadow: false);
            return;
        }

        _font.Draw(_spriteBatch, item.Name, new Vector2(rect.X + 15, rect.Y + 8), item.RarityColor, 1.65f);
        _font.Draw(_spriteBatch, item.ShortSummary(), new Vector2(rect.X + 15, rect.Y + 27), TextMuted, 1.4f, shadow: false);

        // Slot pill or EQUIP pill on the right
        string rightTag = equipHint ? "EQUIP" : slotLabel;
        Vector2 tagSize = _font.Measure(rightTag, 1.35f);
        var pill = new Rectangle(rect.Right - (int)tagSize.X - 20, rect.Center.Y - 11, (int)tagSize.X + 14, 22);
        DrawNineSlice(_roundedTex, pill, equipHint ? WithAlpha(GoldAccent, 55) : new Color(10, 12, 18, 195), 5);
        DrawNineSlice(_roundedBorderTex, pill, equipHint ? GoldAccent : new Color(92, 102, 126, 95), 5);
        _font.DrawCentered(_spriteBatch, rightTag, new Vector2(pill.Center.X, pill.Center.Y), equipHint ? GoldAccent : TextMuted, 1.35f, shadow: false);
    }

    private void DrawTitleOverlay(Viewport vp, float totalTime, Point mousePoint)
    {
        // Soft atmospheric dark scrim
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(7, 9, 15, 148));

        // Ambient warm ember glow behind title card
        _spriteBatch.Draw(
            _glowTex,
            new Rectangle(vp.Width / 2 - 360, (int)(vp.Height * 0.22f) - 90, 720, 380),
            new Color(235, 134, 52, 46));

        int cardW = Math.Min(740, vp.Width - 48);
        int cardH = 330;
        var card = new Rectangle((vp.Width - cardW) / 2, (vp.Height - cardH) / 2 - 16, cardW, cardH);

        DrawGlassCard(card, new Color(11, 13, 21, 224), BorderAccent, corner: 16, shadowAlpha: 185);
        DrawRect(new Rectangle(card.X + 28, card.Y + 1, card.Width - 56, 2), WithAlpha(GoldAccent, 165));

        // Small version pill at top of title card
        var verPill = new Rectangle(card.Center.X - 148, card.Y + 24, 296, 28);
        DrawNineSlice(_roundedTex, verPill, new Color(242, 198, 108, 28), 8);
        DrawNineSlice(_roundedBorderTex, verPill, new Color(242, 198, 108, 115), 8);
        _font.DrawCentered(_spriteBatch, "ACTION RPG PROTOTYPE  •  V0.0.4", new Vector2(verPill.Center.X, verPill.Center.Y), GoldAccent, 1.45f, shadow: false);

        // Hero title
        _font.DrawCentered(_spriteBatch, "SANCTUM OF ASHES", new Vector2(card.Center.X, card.Y + 100), Color.White, 4.4f);
        _font.DrawCentered(_spriteBatch, "ASHEHAVEN & THE OUTER WILDS  •  SLAY THE WARDEN", new Vector2(card.Center.X, card.Y + 146), TextMuted, 1.75f);

        // Modern animated CTA pill button
        var startBtn = new Rectangle(card.Center.X - 180, card.Y + 190, 360, 54);
        bool hovered = startBtn.Contains(mousePoint);
        float pulse = 0.84f + MathF.Sin(totalTime * 3.2f) * 0.16f;

        _spriteBatch.Draw(
            _glowTex,
            new Rectangle(startBtn.X - 24, startBtn.Y - 18, startBtn.Width + 48, startBtn.Height + 36),
            WithAlpha(EmberAccent, (int)((hovered ? 115 : 75) * pulse)));

        DrawNineSlice(_roundedTex, startBtn, hovered ? new Color(235, 128, 54, 245) : new Color(212, 104, 42, 232), 12);
        _spriteBatch.Draw(_barSheenTex, new Rectangle(startBtn.X + 2, startBtn.Y + 2, startBtn.Width - 4, startBtn.Height / 2), new Color(255, 255, 255, 120));
        DrawNineSlice(_roundedBorderTex, startBtn, new Color(255, 222, 160, hovered ? 245 : 185), 12);
        _font.DrawCentered(_spriteBatch, "ENTER ASHEHAVEN", new Vector2(startBtn.Center.X, startBtn.Center.Y), Color.White, 2.05f);

        _font.DrawCentered(_spriteBatch, "PRESS ENTER, SPACE, OR CLICK TO BEGIN", new Vector2(card.Center.X, card.Bottom - 32), TextMuted, 1.48f, shadow: false);

        // Clean bottom controls pill
        var ctrlPill = new Rectangle((vp.Width - 920) / 2, card.Bottom + 24, Math.Min(920, vp.Width - 36), 42);
        ctrlPill.X = (vp.Width - ctrlPill.Width) / 2;
        DrawGlassCard(ctrlPill, new Color(12, 14, 22, 195), BorderSubtle, corner: 10, shadowAlpha: 110);
        _font.DrawCentered(
            _spriteBatch,
            "LMB MOVE/ATTACK  •  WASD MOVE  •  RMB CLEAVE  •  Q SPIN  •  E METEOR  •  C FROST  •  SPC DASH",
            new Vector2(ctrlPill.Center.X, ctrlPill.Center.Y),
            new Color(196, 204, 224),
            1.45f,
            shadow: false);
    }

    private void DrawModalBanner(Viewport vp, string title, string subtitle, Color accent, CombatSystem combat)
    {
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(6, 8, 14, 175));

        int w = 580;
        int h = 236;
        var box = new Rectangle((vp.Width - w) / 2, (vp.Height - h) / 2, w, h);

        _spriteBatch.Draw(_glowTex, new Rectangle(box.X - 40, box.Y - 30, box.Width + 80, box.Height + 60), WithAlpha(accent, 42));
        DrawGlassCard(box, GlassFillDeep, WithAlpha(accent, 195), corner: 16, shadowAlpha: 190);
        DrawRect(new Rectangle(box.X + 24, box.Y + 1, box.Width - 48, 2), WithAlpha(accent, 185));

        _font.DrawCentered(_spriteBatch, title, new Vector2(box.Center.X, box.Y + 48), accent, 3.2f);

        // Run summary pill row
        var stats = combat.Player.Stats;
        int pillW = 120;
        int pillGap = 12;
        int rowW = pillW * 4 + pillGap * 3;
        int startX = box.Center.X - rowW / 2;
        int rowY = box.Y + 90;

        string shortZone = combat.CurrentRegion switch
        {
            WorldRegion.Ashehaven => "TOWN",
            WorldRegion.AshenMoors => "MOORS",
            WorldRegion.WhisperingWoods => "WOODS",
            WorldRegion.SunkenGraveyard => "CRYPT",
            WorldRegion.RuinedCathedral => "BOSS",
            _ => "WILDS"
        };
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 0, rowY, pillW, 50), "ZONE", shortZone, GoldAccent);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 1, rowY, pillW, 50), "LEVEL", $"{stats.Level}", TextPrimary);
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 2, rowY, pillW, 50), "SLAIN", $"{stats.Kills}", new Color(238, 118, 118));
        DrawMiniStatCard(new Rectangle(startX + (pillW + pillGap) * 3, rowY, pillW, 50), "GOLD", $"{stats.Gold}", new Color(246, 206, 98));

        // Action prompt pill
        var promptPill = new Rectangle(box.Center.X - 240, box.Bottom - 58, 480, 40);
        DrawNineSlice(_roundedTex, promptPill, GlassCardFill, 9);
        DrawNineSlice(_roundedBorderTex, promptPill, BorderSubtle, 9);
        _font.DrawCentered(_spriteBatch, subtitle, new Vector2(promptPill.Center.X, promptPill.Center.Y), TextPrimary, 1.58f, shadow: false);
    }

    private void DrawGlassCard(Rectangle rect, Color fill, Color border, int corner = 12, int shadowAlpha = 140)
    {
        if (shadowAlpha > 0)
        {
            var shadowRect = new Rectangle(rect.X - 10, rect.Y - 6, rect.Width + 20, rect.Height + 18);
            DrawNineSlice(_shadowTex, shadowRect, new Color(255, 255, 255, shadowAlpha), ShadowCorner, ShadowTexSize);
        }

        DrawNineSlice(_roundedTex, rect, fill, corner);

        // Subtle glass sheen across upper half
        var sheenRect = new Rectangle(rect.X + 2, rect.Y + 2, Math.Max(1, rect.Width - 4), Math.Max(1, rect.Height - 4));
        _spriteBatch.Draw(_glassSheenTex, sheenRect, Color.White);

        DrawNineSlice(_roundedBorderTex, rect, border, corner);
    }

    private void DrawNineSlice(Texture2D tex, Rectangle dst, Color color, int corner, int texSize = NineSliceTexSize)
    {
        if (dst.Width <= 0 || dst.Height <= 0 || color.A == 0)
        {
            return;
        }

        int c = Math.Min(corner, Math.Min(dst.Width / 2, dst.Height / 2));
        int srcC = Math.Min(texSize == ShadowTexSize ? ShadowCorner : NineSliceCorner, texSize / 2);

        if (c <= 1)
        {
            _spriteBatch.Draw(tex, dst, color);
            return;
        }

        int srcMid = texSize - srcC * 2;
        int dstMidW = dst.Width - c * 2;
        int dstMidH = dst.Height - c * 2;

        // Corners
        _spriteBatch.Draw(tex, new Rectangle(dst.X, dst.Y, c, c), new Rectangle(0, 0, srcC, srcC), color);
        _spriteBatch.Draw(tex, new Rectangle(dst.Right - c, dst.Y, c, c), new Rectangle(texSize - srcC, 0, srcC, srcC), color);
        _spriteBatch.Draw(tex, new Rectangle(dst.X, dst.Bottom - c, c, c), new Rectangle(0, texSize - srcC, srcC, srcC), color);
        _spriteBatch.Draw(tex, new Rectangle(dst.Right - c, dst.Bottom - c, c, c), new Rectangle(texSize - srcC, texSize - srcC, srcC, srcC), color);

        // Top & bottom edges
        if (dstMidW > 0)
        {
            _spriteBatch.Draw(tex, new Rectangle(dst.X + c, dst.Y, dstMidW, c), new Rectangle(srcC, 0, srcMid, srcC), color);
            _spriteBatch.Draw(tex, new Rectangle(dst.X + c, dst.Bottom - c, dstMidW, c), new Rectangle(srcC, texSize - srcC, srcMid, srcC), color);
        }

        // Left & right edges
        if (dstMidH > 0)
        {
            _spriteBatch.Draw(tex, new Rectangle(dst.X, dst.Y + c, c, dstMidH), new Rectangle(0, srcC, srcC, srcMid), color);
            _spriteBatch.Draw(tex, new Rectangle(dst.Right - c, dst.Y + c, c, dstMidH), new Rectangle(texSize - srcC, srcC, srcC, srcMid), color);
        }

        // Center
        if (dstMidW > 0 && dstMidH > 0)
        {
            _spriteBatch.Draw(tex, new Rectangle(dst.X + c, dst.Y + c, dstMidW, dstMidH), new Rectangle(srcC, srcC, srcMid, srcMid), color);
        }
    }

    private void DrawDot(Vector2 center, int diameter, Color color)
    {
        int r = diameter / 2;
        _spriteBatch.Draw(_circleTex, new Rectangle((int)MathF.Round(center.X - r), (int)MathF.Round(center.Y - r), diameter, diameter), color);
    }

    private static Color WithAlpha(Color color, int alpha)
        => new(color.R, color.G, color.B, Math.Clamp(alpha, 0, 255));

    private void DrawRect(Rectangle rect, Color color) => _spriteBatch.Draw(_pixel, rect, color);

    public void Dispose()
    {
        _spriteBatch.Dispose();
        _pixel.Dispose();
        _circleTex.Dispose();
        _ringTex.Dispose();
        _glowTex.Dispose();
        _roundedTex.Dispose();
        _roundedBorderTex.Dispose();
        _shadowTex.Dispose();
        _glassSheenTex.Dispose();
        _barSheenTex.Dispose();
        _orbGlassTex.Dispose();
        _radarFrameTex.Dispose();
        foreach (var icon in _skillIcons.Values)
        {
            icon.Dispose();
        }
        _font.Dispose();
    }
}
