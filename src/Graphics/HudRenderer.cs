using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SanctumOfAshes.Core;
using SanctumOfAshes.Gameplay;
using SanctumOfAshes.World;

namespace SanctumOfAshes.Graphics;

/// <summary>
/// Renders the Diablo/PoE gothic HUD: crimson health orb, sapphire mana orb,
/// skill bar with cooldown sweeps, top enemy/boss bar, floating 3D damage numbers,
/// loot nameplates, minimap, inventory overlay, and title/pause/death screens.
/// </summary>
public sealed class HudRenderer : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly Texture2D _circleTex;
    private readonly Texture2D _ringTex;
    private readonly Texture2D _glowTex;
    private readonly BitmapFont _font;

    private readonly List<(Rectangle Rect, int BackpackIndex)> _backpackHitboxes = [];

    public HudRenderer(GraphicsDevice device)
    {
        _device = device;
        _spriteBatch = new SpriteBatch(device);
        _pixel = ProceduralTextureFactory.CreateWhitePixel(device);
        _circleTex = ProceduralTextureFactory.CreateCircleDisc(device, 128, ringOnly: false);
        _ringTex = ProceduralTextureFactory.CreateCircleDisc(device, 128, ringOnly: true);
        _glowTex = ProceduralTextureFactory.CreateRadialGlow(device, 128, 1.8f);
        _font = new BitmapFont(_pixel);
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
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

        if (screenState == GameScreenState.Title)
        {
            DrawTitleOverlay(vp, totalTime);
            _spriteBatch.End();
            return;
        }

        // World-projected overlays (floating damage numbers, loot labels, enemy mini health bars)
        DrawWorldOverlays(vp, combat, camera);

        // Core gothic ARPG HUD
        DrawTopTargetBar(vp, combat);
        DrawMinimap(vp, combat, map);
        DrawBottomActionBar(vp, combat);
        DrawBanners(vp, combat);

        if (inventoryOpen)
        {
            DrawInventoryOverlay(vp, combat);
        }

        if (screenState == GameScreenState.Paused)
        {
            DrawModalBanner(vp, "PAUSED", "PRESS ESC TO RESUME   |   R TO RESTART", new Color(235, 200, 120));
        }
        else if (screenState == GameScreenState.Dead)
        {
            DrawModalBanner(vp, "YOU HAVE FALLEN", $"WAVE {combat.CurrentWave}  -  {combat.Player.Stats.Kills} SLAIN   |   PRESS ENTER TO RISE AGAIN", new Color(235, 68, 64));
        }

        _spriteBatch.End();
    }

    private void DrawWorldOverlays(Viewport vp, CombatSystem combat, IsometricCamera camera)
    {
        // Mini health bars over damaged enemies
        foreach (var e in combat.Enemies)
        {
            if (e.IsDead || e.Health >= e.MaxHealth) continue;
            if (!camera.TryWorldToScreen(e.Position + Vector3.Up * (2.4f * e.Scale), vp, out var screenPos)) continue;

            int w = e.Kind == EnemyKind.CryptWardenBoss ? 92 : 48;
            int h = 6;
            var bg = new Rectangle((int)screenPos.X - w / 2, (int)screenPos.Y, w, h);
            DrawRect(bg, new Color(12, 10, 16, 215));
            float pct = Math.Clamp(e.Health / e.MaxHealth, 0f, 1f);
            Color fill = e.IsElite ? new Color(245, 168, 42) : new Color(215, 45, 48);
            DrawRect(new Rectangle(bg.X + 1, bg.Y + 1, (int)((w - 2) * pct), h - 2), fill);
        }

        // Diablo-style Loot Nameplates
        foreach (var drop in combat.LootDrops)
        {
            if (!drop.Landed) continue;
            bool show = combat.ShowLootLabels
                || drop == combat.HoveredLoot
                || drop.Item.Rarity >= ItemRarity.Rare;
            if (!show) continue;

            if (!camera.TryWorldToScreen(drop.Position + Vector3.Up * 1.15f, vp, out var screenPos)) continue;

            string label = drop.Item.Name;
            Vector2 size = _font.Measure(label, 1.5f);
            int padX = 8;
            int padY = 4;
            var box = new Rectangle(
                (int)(screenPos.X - size.X * 0.5f - padX),
                (int)(screenPos.Y - size.Y * 0.5f - padY),
                (int)size.X + padX * 2,
                (int)size.Y + padY * 2);

            bool hovered = drop == combat.HoveredLoot;
            DrawPanel(box, hovered ? new Color(36, 30, 44, 235) : new Color(14, 14, 22, 210), drop.Item.RarityColor, hovered ? 2 : 1);
            _font.DrawCentered(_spriteBatch, label, new Vector2(box.Center.X, box.Center.Y), drop.Item.RarityColor, 1.5f);
        }

        // Floating Damage & Status Numbers
        foreach (var ft in combat.FloatingTexts)
        {
            if (!camera.TryWorldToScreen(ft.WorldPosition, vp, out var screenPos)) continue;
            float alpha = 1f - MathF.Pow(Math.Clamp(ft.Age / ft.Lifetime, 0f, 1f), 2f);
            var col = new Color(ft.Color.R, ft.Color.G, ft.Color.B, (int)(alpha * 255f));
            _font.DrawCentered(_spriteBatch, ft.Text, screenPos, col, ft.Scale);
        }
    }

    private void DrawTopTargetBar(Viewport vp, CombatSystem combat)
    {
        EnemyEntity? featured = combat.HoveredEnemy is { IsDead: false } ? combat.HoveredEnemy : combat.ActiveBoss;
        if (featured is not null && !featured.IsDead)
        {
            int w = 440;
            int h = 44;
            var rect = new Rectangle((vp.Width - w) / 2, 18, w, h);
            Color border = featured.Kind == EnemyKind.CryptWardenBoss
                ? new Color(255, 118, 48)
                : featured.IsElite
                    ? new Color(255, 204, 72)
                    : new Color(150, 56, 62);

            DrawPanel(rect, new Color(14, 12, 20, 225), border, 2);

            var bar = new Rectangle(rect.X + 10, rect.Y + 24, rect.Width - 20, 12);
            DrawRect(bar, new Color(34, 16, 20, 240));
            float pct = Math.Clamp(featured.Health / featured.MaxHealth, 0f, 1f);
            DrawRect(new Rectangle(bar.X + 1, bar.Y + 1, (int)((bar.Width - 2) * pct), bar.Height - 2), new Color(210, 38, 46));

            _font.DrawCentered(_spriteBatch, featured.DisplayName, new Vector2(rect.Center.X, rect.Y + 12), border, 1.7f);
        }

        // Top-left run stats badge
        var statsRect = new Rectangle(18, 18, 250, 62);
        DrawPanel(statsRect, new Color(14, 14, 22, 205), new Color(96, 84, 68), 2);
        _font.Draw(_spriteBatch, $"WAVE {combat.CurrentWave}   LVL {combat.Player.Stats.Level}", new Vector2(statsRect.X + 12, statsRect.Y + 10), new Color(242, 208, 128), 2f);
        _font.Draw(_spriteBatch, $"SLAIN {combat.Player.Stats.Kills}   GOLD {combat.Player.Stats.Gold}", new Vector2(statsRect.X + 12, statsRect.Y + 36), new Color(195, 202, 218), 1.6f);
    }

    private void DrawMinimap(Viewport vp, CombatSystem combat, ArenaMap map)
    {
        int size = 168;
        var rect = new Rectangle(vp.Width - size - 18, 18, size, size);
        DrawPanel(rect, new Color(12, 13, 20, 195), new Color(108, 92, 72), 2);

        float scale = (size - 16f) / (map.HalfSize * 2f);
        Vector2 center = new(rect.Center.X, rect.Center.Y);

        Vector2 ToMap(Vector3 pos) => center + new Vector2(pos.X * scale, pos.Z * scale);

        // Central sanctuary circle
        int sancR = (int)(GameConfig.SanctuaryRadius * scale);
        _spriteBatch.Draw(_ringTex, new Rectangle((int)center.X - sancR, (int)center.Y - sancR, sancR * 2, sancR * 2), new Color(195, 152, 78, 120));

        // Pillars
        foreach (var p in map.Pillars)
        {
            Vector2 pt = ToMap(p.Position);
            DrawRect(new Rectangle((int)pt.X - 2, (int)pt.Y - 2, 5, 5), new Color(110, 114, 132));
        }

        // Loot stars
        foreach (var d in combat.LootDrops)
        {
            Vector2 pt = ToMap(d.Position);
            int s = d.Item.Rarity == ItemRarity.Legendary ? 6 : 4;
            DrawRect(new Rectangle((int)pt.X - s / 2, (int)pt.Y - s / 2, s, s), d.Item.RarityColor);
        }

        // Enemies
        foreach (var e in combat.Enemies)
        {
            if (e.IsDead) continue;
            Vector2 pt = ToMap(e.Position);
            int s = e.Kind == EnemyKind.CryptWardenBoss ? 8 : 5;
            Color c = e.Kind == EnemyKind.CryptWardenBoss ? new Color(255, 118, 42) : new Color(235, 56, 56);
            DrawRect(new Rectangle((int)pt.X - s / 2, (int)pt.Y - s / 2, s, s), c);
        }

        // Player dot
        Vector2 pPt = ToMap(combat.Player.Position);
        DrawRect(new Rectangle((int)pPt.X - 3, (int)pPt.Y - 3, 7, 7), new Color(110, 225, 255));
    }

    private void DrawBottomActionBar(Viewport vp, CombatSystem combat)
    {
        var p = combat.Player;
        int barW = 540;
        int barH = 92;
        int barX = (vp.Width - barW) / 2;
        int barY = vp.Height - barH - 18;

        // Backing gothic panel
        DrawPanel(new Rectangle(barX, barY, barW, barH), new Color(16, 15, 24, 232), new Color(128, 106, 74), 2);

        // Crimson Health Orb (left) & Sapphire Mana Orb (right)
        int orbSize = 114;
        DrawResourceOrb(new Rectangle(barX - orbSize + 14, vp.Height - orbSize - 14, orbSize, orbSize), p.Health / p.Stats.MaxHealth, new Color(212, 32, 46), $"{(int)p.Health}");
        DrawResourceOrb(new Rectangle(barX + barW - 14, vp.Height - orbSize - 14, orbSize, orbSize), p.Mana / p.Stats.MaxMana, new Color(38, 116, 232), $"{(int)p.Mana}");

        // 6 Skill / Flask Slots
        int slotSize = 58;
        int gap = 10;
        int totalSlotsW = 6 * slotSize + 5 * gap;
        int startX = barX + (barW - totalSlotsW) / 2;
        int slotY = barY + 12;

        DrawSkillSlot(new Rectangle(startX + 0 * (slotSize + gap), slotY, slotSize, slotSize), "1/RMB", "CLEAVE", p.CleaveCooldown, GameConfig.CleaveCooldown, new Color(235, 118, 48), p.Mana >= GameConfig.CleaveManaCost);
        DrawSkillSlot(new Rectangle(startX + 1 * (slotSize + gap), slotY, slotSize, slotSize), "2/Q", "SPIN", 0f, 1f, new Color(185, 210, 245), p.Mana > 4f, active: p.IsWhirlwinding);
        DrawSkillSlot(new Rectangle(startX + 2 * (slotSize + gap), slotY, slotSize, slotSize), "3/E", "METEOR", p.MeteorCooldown, GameConfig.MeteorCooldown, new Color(255, 86, 36), p.Mana >= GameConfig.MeteorManaCost);
        DrawSkillSlot(new Rectangle(startX + 3 * (slotSize + gap), slotY, slotSize, slotSize), "4/C", "FROST", p.FrostNovaCooldown, GameConfig.FrostNovaCooldown, new Color(96, 218, 255), p.Mana >= GameConfig.FrostNovaManaCost);
        DrawSkillSlot(new Rectangle(startX + 4 * (slotSize + gap), slotY, slotSize, slotSize), "SPC", $"DASH {p.DashCharges}", p.DashCharges == 0 ? GameConfig.DashCooldown - p.DashRechargeTimer : 0f, GameConfig.DashCooldown, new Color(155, 175, 220), p.DashCharges > 0);
        DrawSkillSlot(new Rectangle(startX + 5 * (slotSize + gap), slotY, slotSize, slotSize), "R/F", $"HP x{p.PotionCharges}", p.PotionCooldownTimer, GameConfig.PotionCooldown, new Color(225, 48, 68), p.PotionCharges > 0);

        // Experience bar along bottom of action panel
        var xpBar = new Rectangle(barX + 16, barY + barH - 15, barW - 32, 8);
        DrawRect(xpBar, new Color(28, 24, 34));
        float xpPct = Math.Clamp(p.Stats.Experience / (float)p.Stats.ExperienceToNext, 0f, 1f);
        DrawRect(new Rectangle(xpBar.X + 1, xpBar.Y + 1, (int)((xpBar.Width - 2) * xpPct), xpBar.Height - 2), new Color(235, 188, 68));

        // Subtle controls hint line under/beside HUD
        _font.DrawCentered(_spriteBatch, "LMB MOVE/ATTACK   WASD MOVE   TAB GEAR   ALT LOOT   WHEEL ZOOM", new Vector2(vp.Width * 0.5f, vp.Height - 9), new Color(150, 152, 168), 1.3f);
    }

    private void DrawResourceOrb(Rectangle bounds, float fillFraction, Color liquidColor, string valueText)
    {
        fillFraction = Math.Clamp(fillFraction, 0f, 1f);

        // Dark glass sphere background
        _spriteBatch.Draw(_circleTex, bounds, new Color(18, 16, 26, 245));

        // Clipped liquid level
        int fillHeight = (int)(bounds.Height * fillFraction);
        if (fillHeight > 0)
        {
            int srcY = (int)((1f - fillFraction) * _circleTex.Height);
            var src = new Rectangle(0, srcY, _circleTex.Width, _circleTex.Height - srcY);
            var dst = new Rectangle(bounds.X, bounds.Y + (bounds.Height - fillHeight), bounds.Width, fillHeight);
            _spriteBatch.Draw(_circleTex, dst, src, liquidColor);
        }

        // Inner highlight glow
        _spriteBatch.Draw(_glowTex, new Rectangle(bounds.X + 14, bounds.Y + 12, bounds.Width / 2, bounds.Height / 2), new Color(255, 255, 255, 62));

        // Ornate bronze rim
        _spriteBatch.Draw(_ringTex, bounds, new Color(168, 138, 92));

        _font.DrawCentered(_spriteBatch, valueText, new Vector2(bounds.Center.X, bounds.Center.Y), Color.White, 2.2f);
    }

    private void DrawSkillSlot(Rectangle rect, string hotkey, string label, float cooldown, float maxCooldown, Color accent, bool available, bool active = false)
    {
        Color bg = active ? new Color(56, 48, 76, 245) : new Color(24, 22, 34, 240);
        Color border = active ? Color.White : available ? accent : new Color(72, 70, 84);
        DrawPanel(rect, bg, border, active ? 2 : 1);

        // Colored icon accent bar at top
        DrawRect(new Rectangle(rect.X + 3, rect.Y + 3, rect.Width - 6, 6), available ? accent : new Color(75, 75, 86));

        _font.DrawCentered(_spriteBatch, label, new Vector2(rect.Center.X, rect.Center.Y + 2), available ? Color.White : new Color(125, 125, 138), 1.3f);
        _font.Draw(_spriteBatch, hotkey, new Vector2(rect.X + 4, rect.Y + 11), new Color(220, 200, 145), 1.2f);

        if (cooldown > 0.05f && maxCooldown > 0.01f)
        {
            float pct = Math.Clamp(cooldown / maxCooldown, 0f, 1f);
            int h = (int)(rect.Height * pct);
            DrawRect(new Rectangle(rect.X + 1, rect.Bottom - h, rect.Width - 2, h), new Color(8, 8, 14, 185));
            _font.DrawCentered(_spriteBatch, $"{cooldown:0.0}", new Vector2(rect.Center.X, rect.Center.Y + 4), new Color(255, 220, 120), 1.8f);
        }
    }

    private void DrawBanners(Viewport vp, CombatSystem combat)
    {
        if (combat.WaveBannerTimer > 0f)
        {
            float alpha = Math.Clamp(combat.WaveBannerTimer, 0f, 1f);
            var col = new Color(255, 208, 118, (int)(alpha * 255f));
            _font.DrawCentered(_spriteBatch, combat.WaveBannerText, new Vector2(vp.Width * 0.5f, 94), col, 2.8f);
        }

        if (combat.LevelUpBannerTimer > 0f)
        {
            float alpha = Math.Clamp(combat.LevelUpBannerTimer, 0f, 1f);
            var col = new Color(255, 232, 110, (int)(alpha * 255f));
            _font.DrawCentered(_spriteBatch, $"LEVEL UP! REACHED LEVEL {combat.Player.Stats.Level}", new Vector2(vp.Width * 0.5f, 140), col, 2.4f);
        }
    }

    private void DrawInventoryOverlay(Viewport vp, CombatSystem combat)
    {
        _backpackHitboxes.Clear();

        int w = 420;
        int h = 520;
        var panel = new Rectangle(vp.Width - w - 22, 204, w, h);
        DrawPanel(panel, new Color(14, 13, 22, 238), new Color(152, 122, 78), 2);

        int y = panel.Y + 14;
        _font.Draw(_spriteBatch, "HERO SHEET & GEAR (TAB)", new Vector2(panel.X + 16, y), new Color(245, 208, 126), 2f);
        y += 28;

        var s = combat.Player.Stats;
        _font.Draw(_spriteBatch, $"DMG {(int)s.BaseDamage}   ARMOR {(int)s.ArmorRating}   CRIT {(int)(s.CritChance * 100f)}%   SPD {s.MoveSpeed:0.0}", new Vector2(panel.X + 16, y), new Color(210, 216, 232), 1.5f);
        y += 28;

        _font.Draw(_spriteBatch, "EQUIPPED:", new Vector2(panel.X + 16, y), new Color(165, 152, 130), 1.5f);
        y += 20;

        DrawGearRow(new Rectangle(panel.X + 14, y, w - 28, 36), "WEAPON", s.Weapon); y += 42;
        DrawGearRow(new Rectangle(panel.X + 14, y, w - 28, 36), "ARMOR", s.Armor); y += 42;
        DrawGearRow(new Rectangle(panel.X + 14, y, w - 28, 36), "AMULET", s.Amulet); y += 50;

        _font.Draw(_spriteBatch, "BACKPACK (CLICK ITEM TO EQUIP):", new Vector2(panel.X + 16, y), new Color(165, 152, 130), 1.5f);
        y += 22;

        if (combat.Player.Backpack.Count == 0)
        {
            _font.Draw(_spriteBatch, "SLAY MONSTERS TO FIND LOOT", new Vector2(panel.X + 16, y + 6), new Color(115, 118, 132), 1.4f);
            return;
        }

        for (int i = 0; i < combat.Player.Backpack.Count && y + 34 < panel.Bottom - 10; i++)
        {
            var item = combat.Player.Backpack[i];
            var row = new Rectangle(panel.X + 14, y, w - 28, 34);
            _backpackHitboxes.Add((row, i));
            DrawGearRow(row, item.Slot.ToString().ToUpperInvariant(), item);
            y += 38;
        }
    }

    private void DrawGearRow(Rectangle rect, string slotLabel, LootItem? item)
    {
        Color border = item?.RarityColor ?? new Color(68, 68, 82);
        DrawPanel(rect, new Color(22, 20, 32, 225), border, 1);

        if (item is null)
        {
            _font.Draw(_spriteBatch, $"{slotLabel}: EMPTY", new Vector2(rect.X + 8, rect.Y + 11), new Color(110, 112, 128), 1.4f);
            return;
        }

        _font.Draw(_spriteBatch, item.Name, new Vector2(rect.X + 8, rect.Y + 5), item.RarityColor, 1.4f);
        _font.Draw(_spriteBatch, item.ShortSummary(), new Vector2(rect.X + 8, rect.Y + 20), new Color(190, 196, 212), 1.2f);
    }

    private void DrawTitleOverlay(Viewport vp, float totalTime)
    {
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(8, 8, 14, 150));

        float pulse = 0.85f + MathF.Sin(totalTime * 3f) * 0.15f;
        _font.DrawCentered(_spriteBatch, "SANCTUM OF ASHES", new Vector2(vp.Width * 0.5f, vp.Height * 0.34f), new Color(245, 186, 86), 5.0f);
        _font.DrawCentered(_spriteBatch, "3D ISOMETRIC ACTION RPG PROTOTYPE  -  MONOGAME + .NET 11 + C# 15", new Vector2(vp.Width * 0.5f, vp.Height * 0.43f), new Color(195, 202, 222), 2.0f);

        var startBox = new Rectangle(vp.Width / 2 - 220, (int)(vp.Height * 0.54f), 440, 56);
        DrawPanel(startBox, new Color(28, 18, 22, 230), new Color(235, 148, 56), 2);
        _font.DrawCentered(_spriteBatch, "PRESS ENTER OR CLICK TO ENTER THE CRYPT", new Vector2(startBox.Center.X, startBox.Center.Y), new Color(255, 226, 150, (int)(pulse * 255f)), 2.0f);

        _font.DrawCentered(_spriteBatch, "LMB MOVE/ATTACK  |  WASD MOVE  |  RMB CLEAVE  |  Q WHIRLWIND  |  E METEOR  |  C FROST  |  SPACE DASH", new Vector2(vp.Width * 0.5f, vp.Height * 0.68f), new Color(165, 170, 188), 1.5f);
    }

    private void DrawModalBanner(Viewport vp, string title, string subtitle, Color accent)
    {
        DrawRect(new Rectangle(0, 0, vp.Width, vp.Height), new Color(8, 8, 14, 165));
        var box = new Rectangle(vp.Width / 2 - 340, vp.Height / 2 - 76, 680, 152);
        DrawPanel(box, new Color(18, 14, 22, 240), accent, 2);
        _font.DrawCentered(_spriteBatch, title, new Vector2(box.Center.X, box.Y + 48), accent, 3.8f);
        _font.DrawCentered(_spriteBatch, subtitle, new Vector2(box.Center.X, box.Y + 106), new Color(220, 222, 234), 1.8f);
    }

    private void DrawPanel(Rectangle rect, Color fill, Color border, int thickness)
    {
        DrawRect(rect, fill);
        DrawRect(new Rectangle(rect.X, rect.Y, rect.Width, thickness), border);
        DrawRect(new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), border);
        DrawRect(new Rectangle(rect.X, rect.Y, thickness, rect.Height), border);
        DrawRect(new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), border);
    }

    private void DrawRect(Rectangle rect, Color color) => _spriteBatch.Draw(_pixel, rect, color);

    public void Dispose()
    {
        _spriteBatch.Dispose();
        _pixel.Dispose();
        _circleTex.Dispose();
        _ringTex.Dispose();
        _glowTex.Dispose();
    }
}
