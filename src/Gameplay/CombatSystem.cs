using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshes.Core;
using SanctumOfAshes.Graphics;
using SanctumOfAshes.World;

namespace SanctumOfAshes.Gameplay;

/// <summary>
/// Authoritative ARPG simulation: Diablo/PoE movement, skills, telegraphed combat,
/// enemy AI, escalating dungeon waves, loot drops, and 3D combat VFX.
/// </summary>
public sealed class CombatSystem
{
    private readonly ArenaMap _map;
    private readonly AudioSynth _audio;
    private readonly Random _rng = new();
    private int _nextEnemyId = 1;

    public PlayerEntity Player { get; } = new();
    public List<EnemyEntity> Enemies { get; } = [];
    public List<ProjectileEntity> Projectiles { get; } = [];
    public List<TelegraphZone> Telegraphs { get; } = [];
    public List<MeteorStrike> Meteors { get; } = [];
    public List<SlashArcEffect> SlashArcs { get; } = [];
    public List<FrostRingEffect> FrostRings { get; } = [];
    public List<ClickRippleEffect> ClickRipples { get; } = [];
    public List<LootDropEntity> LootDrops { get; } = [];
    public List<HealthGlobeEntity> HealthGlobes { get; } = [];
    public List<Particle3D> Particles { get; } = [];
    public List<FloatingText> FloatingTexts { get; } = [];

    public EnemyEntity? HoveredEnemy { get; private set; }
    public LootDropEntity? HoveredLoot { get; private set; }
    public EnemyEntity? ActiveBoss { get; private set; }

    public int CurrentWave { get; private set; } = 1;
    public float WaveBannerTimer { get; private set; }
    public string WaveBannerText { get; private set; } = string.Empty;
    public float LevelUpBannerTimer { get; private set; }
    public bool ShowLootLabels { get; private set; }

    private float _waveClearDelay;
    private float _ambientParticleTimer;

    public CombatSystem(ArenaMap map, AudioSynth audio)
    {
        _map = map;
        _audio = audio;
        ResetRun();
    }

    public void ResetRun()
    {
        Enemies.Clear();
        Projectiles.Clear();
        Telegraphs.Clear();
        Meteors.Clear();
        SlashArcs.Clear();
        FrostRings.Clear();
        ClickRipples.Clear();
        LootDrops.Clear();
        HealthGlobes.Clear();
        Particles.Clear();
        FloatingTexts.Clear();

        Player.Stats.Level = 1;
        Player.Stats.Experience = 0;
        Player.Stats.Gold = 0;
        Player.Stats.Kills = 0;
        Player.Stats.Weapon = new LootItem("SANCTUM IRON BLADE", EquipSlot.Weapon, ItemRarity.Common, 6, 0, 0, 0.02f, 0f, 30);
        Player.Stats.Armor = new LootItem("WARDEN MAIL", EquipSlot.Armor, ItemRarity.Common, 0, 5, 20, 0f, 0f, 25);
        Player.Stats.Amulet = null;
        Player.Backpack.Clear();

        Player.Position = new Vector3(0f, _map.GetGroundHeight(0f, 0f), 0f);
        Player.Velocity = Vector3.Zero;
        Player.FacingYaw = MathHelper.PiOver4;
        Player.Health = Player.Stats.MaxHealth;
        Player.Mana = Player.Stats.MaxMana;
        Player.DashCharges = GameConfig.MaxDashCharges;
        Player.DashRechargeTimer = 0f;
        Player.PotionCharges = GameConfig.MaxPotionCharges;
        Player.PotionCooldownTimer = 0f;
        Player.BasicCooldown = 0f;
        Player.CleaveCooldown = 0f;
        Player.MeteorCooldown = 0f;
        Player.FrostNovaCooldown = 0f;
        Player.MoveDestination = null;
        Player.AttackTarget = null;
        Player.LootTarget = null;
        Player.IsWhirlwinding = false;
        Player.HitFlashTimer = 0f;

        CurrentWave = 1;
        ActiveBoss = null;
        SpawnWave(CurrentWave);
    }

    public bool Update(float dt, InputState input, IsometricCamera camera, bool uiConsumedMouse)
    {
        ShowLootLabels = input.IsKeyDown(Keys.LeftAlt) || input.IsKeyDown(Keys.RightAlt);

        if (WaveBannerTimer > 0f) WaveBannerTimer = MathF.Max(0f, WaveBannerTimer - dt);
        if (LevelUpBannerTimer > 0f) LevelUpBannerTimer = MathF.Max(0f, LevelUpBannerTimer - dt);

        UpdateAmbientParticles(dt);
        UpdateHoverTargets(input, uiConsumedMouse);
        UpdatePlayer(dt, input, camera, uiConsumedMouse);
        UpdateEnemies(dt, camera);
        UpdateProjectiles(dt, camera);
        UpdateTelegraphsAndMeteors(dt, camera);
        UpdateLootAndGlobes(dt);
        UpdateVisualEffects(dt);
        UpdateWaveProgression(dt);

        return Player.Health > 0f;
    }

    private void UpdateHoverTargets(InputState input, bool uiConsumedMouse)
    {
        HoveredEnemy = null;
        HoveredLoot = null;

        if (uiConsumedMouse || !input.HasMouseWorldPoint)
        {
            return;
        }

        Vector3 cursor = input.MouseWorldPoint;

        float bestEnemyDist = 2.15f;
        foreach (var enemy in Enemies)
        {
            if (enemy.IsDead) continue;
            float d = DistanceXZ(cursor, enemy.Position) - enemy.Radius * 0.65f;
            if (d < bestEnemyDist)
            {
                bestEnemyDist = d;
                HoveredEnemy = enemy;
            }
        }

        if (HoveredEnemy is null)
        {
            float bestLootDist = 1.65f;
            foreach (var drop in LootDrops)
            {
                float d = DistanceXZ(cursor, drop.Position);
                if (d < bestLootDist)
                {
                    bestLootDist = d;
                    HoveredLoot = drop;
                }
            }
        }
    }

    private void UpdatePlayer(float dt, InputState input, IsometricCamera camera, bool uiConsumedMouse)
    {
        var p = Player;

        p.BasicCooldown = MathF.Max(0f, p.BasicCooldown - dt);
        p.CleaveCooldown = MathF.Max(0f, p.CleaveCooldown - dt);
        p.MeteorCooldown = MathF.Max(0f, p.MeteorCooldown - dt);
        p.FrostNovaCooldown = MathF.Max(0f, p.FrostNovaCooldown - dt);
        p.PotionCooldownTimer = MathF.Max(0f, p.PotionCooldownTimer - dt);
        p.SwingTimer = MathF.Max(0f, p.SwingTimer - dt);
        p.HitFlashTimer = MathF.Max(0f, p.HitFlashTimer - dt);
        p.InvulnTimer = MathF.Max(0f, p.InvulnTimer - dt);

        if (p.DashCharges < GameConfig.MaxDashCharges)
        {
            p.DashRechargeTimer += dt;
            if (p.DashRechargeTimer >= GameConfig.DashCooldown)
            {
                p.DashRechargeTimer -= GameConfig.DashCooldown;
                p.DashCharges++;
            }
        }

        // Mana regeneration when not channelling Whirlwind
        if (!p.IsWhirlwinding)
        {
            p.Mana = MathF.Min(p.Stats.MaxMana, p.Mana + p.Stats.ManaRegenPerSecond * dt);
        }

        // Health Potion (R or F)
        if ((input.IsKeyPressed(Keys.R) || input.IsKeyPressed(Keys.F)) && p.PotionCharges > 0 && p.PotionCooldownTimer <= 0f && p.Health < p.Stats.MaxHealth)
        {
            UsePotion();
        }

        // Dash / Evade (Spacebar)
        if (input.IsKeyPressed(Keys.Space) && p.DashCharges > 0 && p.DashTimer <= 0f)
        {
            Vector3 dir = GetAimDirection(input, camera);
            p.DashCharges--;
            p.DashTimer = GameConfig.DashDuration;
            p.DashDirection = dir;
            p.InvulnTimer = GameConfig.DashDuration + 0.08f;
            p.FacingYaw = MathF.Atan2(dir.X, dir.Z);
            p.MoveDestination = null;
            _audio.Play("dash", 0.55f);
            SpawnBurst(p.Position + Vector3.Up * 0.7f, new Color(170, 210, 255), 14, 5.5f, 0.32f, additive: true);
        }

        // Handle active Dash
        if (p.DashTimer > 0f)
        {
            p.DashTimer -= dt;
            p.Position += p.DashDirection * GameConfig.DashSpeed * dt;
            p.Position = _map.ResolveWorldCollision(p.Position, GameConfig.PlayerRadius);
            SpawnBurst(p.Position + Vector3.Up * 0.5f, new Color(120, 170, 240), 2, 2.2f, 0.22f, additive: true);
            return;
        }

        // Whirlwind (Hold 2 or Q)
        bool wantWhirlwind = (input.IsKeyDown(Keys.D2) || input.IsKeyDown(Keys.Q)) && p.Mana > 4f;
        if (wantWhirlwind)
        {
            p.IsWhirlwinding = true;
            p.Mana = MathF.Max(0f, p.Mana - GameConfig.WhirlwindManaPerSecond * dt);
            p.WhirlwindAngle += dt * 16.5f;
            p.WhirlwindTickTimer -= dt;

            if (p.WhirlwindTickTimer <= 0f)
            {
                p.WhirlwindTickTimer = GameConfig.WhirlwindTickInterval;
                PerformWhirlwindTick(camera);
            }
        }
        else
        {
            p.IsWhirlwinding = false;
        }

        // Cleave (Right-click or 1)
        if (!uiConsumedMouse && (input.IsRightMousePressed || input.IsKeyPressed(Keys.D1)) && p.CleaveCooldown <= 0f)
        {
            if (p.Mana >= GameConfig.CleaveManaCost)
            {
                PerformCleave(input, camera);
            }
            else
            {
                AddFloatingText(p.Position + Vector3.Up * 2.1f, "NO MANA", new Color(90, 165, 255), 1.6f);
            }
        }

        // Meteor Strike (3 or E)
        if ((input.IsKeyPressed(Keys.D3) || input.IsKeyPressed(Keys.E)) && p.MeteorCooldown <= 0f)
        {
            if (p.Mana >= GameConfig.MeteorManaCost)
            {
                CastMeteor(input);
            }
            else
            {
                AddFloatingText(p.Position + Vector3.Up * 2.1f, "NO MANA", new Color(90, 165, 255), 1.6f);
            }
        }

        // Frost Nova (4 or C)
        if ((input.IsKeyPressed(Keys.D4) || input.IsKeyPressed(Keys.C)) && p.FrostNovaCooldown <= 0f)
        {
            if (p.Mana >= GameConfig.FrostNovaManaCost)
            {
                CastFrostNova(camera);
            }
            else
            {
                AddFloatingText(p.Position + Vector3.Up * 2.1f, "NO MANA", new Color(90, 165, 255), 1.6f);
            }
        }

        // Movement: WASD takes immediate priority; otherwise Diablo click-to-move / click-to-attack
        Vector2 wasd = input.GetMovementAxis();
        Vector3 moveVec = Vector3.Zero;

        if (wasd.LengthSquared() > 0.01f)
        {
            // Map WASD to isometric camera screen directions
            Vector3 worldDir = camera.RightFlat * wasd.X - camera.ForwardFlat * wasd.Y;
            if (worldDir.LengthSquared() > 0.001f)
            {
                worldDir.Normalize();
                moveVec = worldDir;
            }
            p.MoveDestination = null;
            p.AttackTarget = null;
            p.LootTarget = null;
        }

        // Left-click interactions (move, attack hovered enemy, or pick up hovered loot)
        if (!uiConsumedMouse && input.IsLeftMouseDown && input.HasMouseWorldPoint)
        {
            if (input.IsLeftMousePressed && HoveredLoot is not null)
            {
                p.LootTarget = HoveredLoot;
                p.AttackTarget = null;
                p.MoveDestination = HoveredLoot.Position;
            }
            else if (HoveredEnemy is not null && !HoveredEnemy.IsDead)
            {
                p.AttackTarget = HoveredEnemy;
                p.LootTarget = null;
                p.MoveDestination = null;
            }
            else if (wasd.LengthSquared() < 0.01f)
            {
                p.AttackTarget = null;
                p.LootTarget = null;
                p.MoveDestination = input.MouseWorldPoint;

                if (input.IsLeftMousePressed)
                {
                    ClickRipples.Add(new ClickRippleEffect
                    {
                        Position = new Vector3(input.MouseWorldPoint.X, _map.GetGroundHeight(input.MouseWorldPoint.X, input.MouseWorldPoint.Z) + 0.05f, input.MouseWorldPoint.Z)
                    });
                }
            }
        }

        // Attack target pursuit or strike
        if (p.AttackTarget is not null)
        {
            if (p.AttackTarget.IsDead)
            {
                p.AttackTarget = null;
            }
            else
            {
                float dist = DistanceXZ(p.Position, p.AttackTarget.Position);
                if (dist <= GameConfig.BasicAttackRange + p.AttackTarget.Radius)
                {
                    Vector3 toEnemy = p.AttackTarget.Position - p.Position;
                    toEnemy.Y = 0f;
                    if (toEnemy.LengthSquared() > 0.001f)
                    {
                        p.FacingYaw = MathF.Atan2(toEnemy.X, toEnemy.Z);
                    }
                    if (p.BasicCooldown <= 0f && !p.IsWhirlwinding)
                    {
                        PerformBasicAttack(p.AttackTarget, camera);
                    }
                }
                else if (moveVec == Vector3.Zero)
                {
                    Vector3 dir = p.AttackTarget.Position - p.Position;
                    dir.Y = 0f;
                    if (dir.LengthSquared() > 0.001f)
                    {
                        dir.Normalize();
                        moveVec = dir;
                    }
                }
            }
        }
        else if (moveVec == Vector3.Zero && p.MoveDestination is Vector3 dest)
        {
            Vector3 toDest = dest - p.Position;
            toDest.Y = 0f;
            float dist = toDest.Length();
            if (dist < 0.35f)
            {
                p.MoveDestination = null;
            }
            else
            {
                moveVec = toDest / dist;
            }
        }

        // Apply movement
        float speedMult = p.IsWhirlwinding ? 0.72f : 1f;
        p.Velocity = moveVec * (p.Stats.MoveSpeed * speedMult);
        if (p.Velocity.LengthSquared() > 0.01f)
        {
            p.Position += p.Velocity * dt;
            p.Position = _map.ResolveWorldCollision(p.Position, GameConfig.PlayerRadius);
            p.WalkCycle += dt * 11.5f;

            if (!p.IsWhirlwinding)
            {
                float targetYaw = MathF.Atan2(moveVec.X, moveVec.Z);
                p.FacingYaw = LerpAngle(p.FacingYaw, targetYaw, 1f - MathF.Exp(-16f * dt));
            }
        }

        // Pick up targeted loot when close
        if (p.LootTarget is not null)
        {
            if (!LootDrops.Contains(p.LootTarget))
            {
                p.LootTarget = null;
            }
            else if (DistanceXZ(p.Position, p.LootTarget.Position) < 1.9f)
            {
                PickupLoot(p.LootTarget);
                p.LootTarget = null;
                p.MoveDestination = null;
            }
        }
    }

    private void PerformBasicAttack(EnemyEntity target, IsometricCamera camera)
    {
        var p = Player;
        p.BasicCooldown = GameConfig.BasicAttackCooldown;
        p.SwingTimer = p.SwingDuration;
        p.SwingCombo = (p.SwingCombo + 1) % 2;

        _audio.Play("slash", 0.5f, (float)(_rng.NextDouble() * 0.2 - 0.1));

        SlashArcs.Add(new SlashArcEffect
        {
            Position = p.Position + Vector3.Up * 1.15f,
            Yaw = p.FacingYaw,
            Scale = 2.15f,
            Duration = 0.18f,
            Color = GetWeaponGlowColor()
        });

        // Hit primary target plus any close enemy in the front arc
        Vector3 forward = new(MathF.Sin(p.FacingYaw), 0f, MathF.Cos(p.FacingYaw));
        foreach (var enemy in Enemies)
        {
            if (enemy.IsDead) continue;
            float dist = DistanceXZ(p.Position, enemy.Position);
            if (dist > GameConfig.BasicAttackRange + enemy.Radius + 0.35f) continue;

            Vector3 toE = enemy.Position - p.Position;
            toE.Y = 0f;
            if (toE.LengthSquared() > 0.001f) toE.Normalize();
            if (enemy == target || Vector3.Dot(forward, toE) > 0.35f)
            {
                DealDamageToEnemy(enemy, p.Stats.BaseDamage * (enemy == target ? 1f : 0.7f), camera, knockback: 5.5f);
            }
        }
    }

    private void PerformCleave(InputState input, IsometricCamera camera)
    {
        var p = Player;
        p.Mana -= GameConfig.CleaveManaCost;
        p.CleaveCooldown = GameConfig.CleaveCooldown;
        p.SwingTimer = 0.34f;

        Vector3 aimDir = GetAimDirection(input, camera);
        p.FacingYaw = MathF.Atan2(aimDir.X, aimDir.Z);

        _audio.Play("cleave", 0.65f);
        camera.AddShake(0.28f, 0.16f);

        SlashArcs.Add(new SlashArcEffect
        {
            Position = p.Position + Vector3.Up * 1.15f,
            Yaw = p.FacingYaw,
            Scale = 3.7f,
            Duration = 0.28f,
            Color = new Color(255, 130, 50)
        });

        SpawnBurst(p.Position + aimDir * 2.2f + Vector3.Up * 1.0f, new Color(255, 160, 60), 18, 8.5f, 0.35f, additive: true);

        foreach (var enemy in Enemies)
        {
            if (enemy.IsDead) continue;
            float dist = DistanceXZ(p.Position, enemy.Position);
            if (dist > GameConfig.CleaveRange + enemy.Radius) continue;

            Vector3 toE = enemy.Position - p.Position;
            toE.Y = 0f;
            if (toE.LengthSquared() > 0.001f) toE.Normalize();

            if (Vector3.Dot(aimDir, toE) > 0.1f || dist < 1.8f)
            {
                DealDamageToEnemy(enemy, p.Stats.BaseDamage * 2.15f, camera, knockback: 11.5f);
            }
        }
    }

    private void PerformWhirlwindTick(IsometricCamera camera)
    {
        var p = Player;
        _audio.Play("slash", 0.32f, 0.18f);

        SlashArcs.Add(new SlashArcEffect
        {
            Position = p.Position + Vector3.Up * 1.05f,
            Yaw = p.WhirlwindAngle,
            Scale = 3.15f,
            Duration = 0.16f,
            Color = new Color(210, 228, 255)
        });

        foreach (var enemy in Enemies)
        {
            if (enemy.IsDead) continue;
            float dist = DistanceXZ(p.Position, enemy.Position);
            if (dist <= GameConfig.WhirlwindRadius + enemy.Radius)
            {
                DealDamageToEnemy(enemy, p.Stats.BaseDamage * 0.68f, camera, knockback: 2.5f);
            }
        }
    }

    private void CastMeteor(InputState input)
    {
        var p = Player;
        p.Mana -= GameConfig.MeteorManaCost;
        p.MeteorCooldown = GameConfig.MeteorCooldown;

        Vector3 target = input.HasMouseWorldPoint
            ? input.MouseWorldPoint
            : p.Position + new Vector3(MathF.Sin(p.FacingYaw), 0f, MathF.Cos(p.FacingYaw)) * 7f;

        target.X = Math.Clamp(target.X, -_map.HalfSize + 1.5f, _map.HalfSize - 1.5f);
        target.Z = Math.Clamp(target.Z, -_map.HalfSize + 1.5f, _map.HalfSize - 1.5f);
        target.Y = _map.GetGroundHeight(target.X, target.Z);

        Vector3 toTarget = target - p.Position;
        toTarget.Y = 0f;
        if (toTarget.LengthSquared() > 0.01f)
        {
            p.FacingYaw = MathF.Atan2(toTarget.X, toTarget.Z);
        }

        _audio.Play("cast", 0.55f);

        Telegraphs.Add(new TelegraphZone
        {
            Position = target,
            Radius = GameConfig.MeteorRadius,
            Duration = GameConfig.MeteorDelay,
            Damage = 0f,
            Color = new Color(255, 110, 32),
            FromPlayer = true
        });

        Meteors.Add(new MeteorStrike
        {
            TargetPosition = target,
            CurrentPosition = target + new Vector3(-5f, 22f, -4f),
            Duration = GameConfig.MeteorDelay,
            Radius = GameConfig.MeteorRadius,
            Damage = p.Stats.BaseDamage * 3.8f
        });
    }

    private void CastFrostNova(IsometricCamera camera)
    {
        var p = Player;
        p.Mana -= GameConfig.FrostNovaManaCost;
        p.FrostNovaCooldown = GameConfig.FrostNovaCooldown;

        _audio.Play("frost", 0.65f);
        camera.AddShake(0.32f, 0.22f);

        FrostRings.Add(new FrostRingEffect
        {
            Position = p.Position + Vector3.Up * 0.22f,
            MaxRadius = GameConfig.FrostNovaRadius,
            Duration = 0.48f
        });

        SpawnBurst(p.Position + Vector3.Up * 1.0f, new Color(110, 225, 255), 34, 11.5f, 0.55f, additive: true);

        foreach (var enemy in Enemies)
        {
            if (enemy.IsDead) continue;
            float dist = DistanceXZ(p.Position, enemy.Position);
            if (dist <= GameConfig.FrostNovaRadius + enemy.Radius)
            {
                enemy.ChillTimer = GameConfig.FrostChillDuration;
                DealDamageToEnemy(enemy, p.Stats.BaseDamage * 1.55f, camera, knockback: 9f, customColor: new Color(115, 225, 255));
            }
        }
    }

    private void UsePotion()
    {
        var p = Player;
        p.PotionCharges--;
        p.PotionCooldownTimer = GameConfig.PotionCooldown;
        float heal = p.Stats.MaxHealth * GameConfig.PotionHealFraction;
        p.Health = MathF.Min(p.Stats.MaxHealth, p.Health + heal);

        _audio.Play("potion", 0.6f);
        SpawnBurst(p.Position + Vector3.Up * 1.0f, new Color(255, 70, 90), 22, 5.2f, 0.55f, additive: true);
        AddFloatingText(p.Position + Vector3.Up * 2.2f, $"+{(int)heal} HP", new Color(110, 255, 130), 2.1f);
    }

    private void DealDamageToEnemy(EnemyEntity enemy, float rawDamage, IsometricCamera camera, float knockback, Color? customColor = null)
    {
        bool isCrit = _rng.NextDouble() < Player.Stats.CritChance;
        float variance = 0.88f + (float)_rng.NextDouble() * 0.24f;
        float dmg = rawDamage * variance * (isCrit ? Player.Stats.CritMultiplier : 1f);

        enemy.Health -= dmg;
        enemy.HitFlashTimer = 0.14f;

        Vector3 pushDir = enemy.Position - Player.Position;
        pushDir.Y = 0f;
        if (pushDir.LengthSquared() > 0.001f)
        {
            pushDir.Normalize();
            float kbResist = enemy.Kind is EnemyKind.AbyssalBrute or EnemyKind.CryptWardenBoss ? 0.28f : 1f;
            enemy.KnockbackVelocity += pushDir * knockback * kbResist;
        }

        if (isCrit)
        {
            _audio.Play("crit", 0.62f);
            camera.AddShake(0.24f, 0.14f);
            AddFloatingText(enemy.Position + Vector3.Up * (2.0f * enemy.Scale), $"{(int)dmg}!", new Color(255, 208, 64), 2.7f);
            SpawnBurst(enemy.Position + Vector3.Up * 1.1f, new Color(255, 195, 75), 14, 7.5f, 0.38f, additive: true);
        }
        else
        {
            _audio.Play("hit", 0.45f, (float)(_rng.NextDouble() * 0.25 - 0.12));
            AddFloatingText(enemy.Position + Vector3.Up * (1.8f * enemy.Scale), $"{(int)dmg}", customColor ?? Color.White, 1.9f);
            SpawnBurst(enemy.Position + Vector3.Up * 1.0f, new Color(210, 48, 52), 8, 5.5f, 0.32f, additive: false);
        }

        if (enemy.Health <= 0f && !enemy.IsDead)
        {
            KillEnemy(enemy, camera);
        }
    }

    private void KillEnemy(EnemyEntity enemy, IsometricCamera camera)
    {
        enemy.IsDead = true;
        enemy.DeathTimer = 0.45f;
        Player.Stats.Kills++;
        Player.KillsTowardPotion++;

        if (Player.KillsTowardPotion >= 6 && Player.PotionCharges < GameConfig.MaxPotionCharges)
        {
            Player.KillsTowardPotion = 0;
            Player.PotionCharges++;
        }

        int xp = enemy.Kind switch
        {
            EnemyKind.SkeletonWarrior => 24,
            EnemyKind.CultistWarlock => 34,
            EnemyKind.AbyssalBrute => 55,
            EnemyKind.CryptWardenBoss => 180,
            _ => 20
        };
        if (enemy.IsElite) xp = (int)(xp * 1.6f);

        GrantExperience(xp);

        int gold = _rng.Next(12, 28) * CurrentWave * (enemy.Kind == EnemyKind.CryptWardenBoss ? 4 : 1);
        Player.Stats.Gold += gold;

        SpawnBurst(enemy.Position + Vector3.Up * 1.0f, new Color(235, 65, 55), enemy.Kind == EnemyKind.CryptWardenBoss ? 42 : 18, 8.5f, 0.55f, additive: true);

        if (enemy.Kind == EnemyKind.CryptWardenBoss)
        {
            camera.AddShake(0.65f, 0.42f);
            ActiveBoss = null;
            DropLootItem(enemy.Position, ItemRarity.Legendary);
            DropLootItem(enemy.Position, ItemRarity.Rare);
            SpawnHealthGlobe(enemy.Position);
        }
        else
        {
            double dropChance = enemy.IsElite ? 0.72 : 0.24;
            if (_rng.NextDouble() < dropChance)
            {
                DropLootItem(enemy.Position, enemy.IsElite ? ItemRarity.Rare : null);
            }
            if (_rng.NextDouble() < (enemy.IsElite ? 0.65 : 0.22))
            {
                SpawnHealthGlobe(enemy.Position);
            }
        }
    }

    private void GrantExperience(int xp)
    {
        Player.Stats.Experience += xp;
        while (Player.Stats.Experience >= Player.Stats.ExperienceToNext)
        {
            Player.Stats.Experience -= Player.Stats.ExperienceToNext;
            Player.Stats.Level++;
            Player.Health = Player.Stats.MaxHealth;
            Player.Mana = Player.Stats.MaxMana;
            Player.PotionCharges = GameConfig.MaxPotionCharges;
            LevelUpBannerTimer = 2.6f;

            _audio.Play("levelup", 0.7f);
            SpawnBurst(Player.Position + Vector3.Up * 1.0f, new Color(255, 224, 96), 44, 9.5f, 0.85f, additive: true);
            AddFloatingText(Player.Position + Vector3.Up * 2.6f, $"LEVEL {Player.Stats.Level}!", new Color(255, 224, 96), 3.0f);
        }
    }

    private void DropLootItem(Vector3 origin, ItemRarity? forcedRarity)
    {
        LootItem item = LootGenerator.Generate(_rng, CurrentWave, forcedRarity);
        float angle = (float)(_rng.NextDouble() * MathHelper.TwoPi);
        float horizSpeed = 2.6f + (float)_rng.NextDouble() * 2.4f;

        LootDrops.Add(new LootDropEntity
        {
            Item = item,
            Position = origin + Vector3.Up * 0.9f,
            Velocity = new Vector3(MathF.Cos(angle) * horizSpeed, 6.2f + (float)_rng.NextDouble() * 2.2f, MathF.Sin(angle) * horizSpeed),
            GroundY = _map.GetGroundHeight(origin.X, origin.Z)
        });

        if (item.Rarity == ItemRarity.Legendary)
        {
            _audio.Play("legendary", 0.72f);
        }
        else if (item.Rarity == ItemRarity.Rare)
        {
            _audio.Play("loot", 0.45f);
        }
    }

    private void SpawnHealthGlobe(Vector3 origin)
    {
        float angle = (float)(_rng.NextDouble() * MathHelper.TwoPi);
        HealthGlobes.Add(new HealthGlobeEntity
        {
            Position = origin + Vector3.Up * 0.8f,
            Velocity = new Vector3(MathF.Cos(angle) * 2.5f, 5.2f, MathF.Sin(angle) * 2.5f),
            GroundY = _map.GetGroundHeight(origin.X, origin.Z),
            HealAmount = Player.Stats.MaxHealth * 0.22f
        });
    }

    public void PickupLoot(LootDropEntity drop)
    {
        LootDrops.Remove(drop);
        LootItem item = drop.Item;
        _audio.Play(item.Rarity == ItemRarity.Legendary ? "legendary" : "loot", 0.52f);

        LootItem? current = Player.Stats.GetEquipped(item.Slot);
        if (current is null || item.ItemPower > current.ItemPower)
        {
            LootItem? old = Player.Stats.Equip(item);
            if (old is not null)
            {
                StoreInBackpack(old);
            }
            Player.Health = MathF.Min(Player.Stats.MaxHealth, Player.Health + item.BonusMaxHealth);
            AddFloatingText(Player.Position + Vector3.Up * 2.4f, $"EQUIPPED {item.Name}", item.RarityColor, 1.8f);
        }
        else
        {
            StoreInBackpack(item);
            AddFloatingText(Player.Position + Vector3.Up * 2.2f, $"STORED {item.Name}", item.RarityColor, 1.5f);
        }
    }

    private void StoreInBackpack(LootItem item)
    {
        if (Player.Backpack.Count >= 12)
        {
            Player.Backpack.RemoveAt(0);
        }
        Player.Backpack.Add(item);
    }

    public void EquipFromBackpack(int index)
    {
        if (index < 0 || index >= Player.Backpack.Count)
        {
            return;
        }
        LootItem item = Player.Backpack[index];
        Player.Backpack.RemoveAt(index);
        LootItem? previous = Player.Stats.Equip(item);
        if (previous is not null)
        {
            Player.Backpack.Insert(index, previous);
        }
        Player.Health = MathF.Min(Player.Stats.MaxHealth, Player.Health);
        _audio.Play("loot", 0.5f);
    }

    private void UpdateEnemies(float dt, IsometricCamera camera)
    {
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            var e = Enemies[i];

            if (e.IsDead)
            {
                e.DeathTimer -= dt;
                if (e.DeathTimer <= 0f)
                {
                    Enemies.RemoveAt(i);
                }
                continue;
            }

            if (e.SpawnRiseTimer > 0f)
            {
                e.SpawnRiseTimer = MathF.Max(0f, e.SpawnRiseTimer - dt);
            }

            e.HitFlashTimer = MathF.Max(0f, e.HitFlashTimer - dt);
            e.AttackAnimTimer = MathF.Max(0f, e.AttackAnimTimer - dt);
            e.AttackTimer = MathF.Max(0f, e.AttackTimer - dt);
            e.SpecialTimer = MathF.Max(0f, e.SpecialTimer - dt);
            e.ChillTimer = MathF.Max(0f, e.ChillTimer - dt);

            // Apply knockback decay
            if (e.KnockbackVelocity.LengthSquared() > 0.05f)
            {
                e.Position += e.KnockbackVelocity * dt;
                e.KnockbackVelocity *= MathF.Exp(-9f * dt);
            }

            Vector3 toPlayer = Player.Position - e.Position;
            toPlayer.Y = 0f;
            float dist = toPlayer.Length();
            Vector3 dir = dist > 0.001f ? toPlayer / dist : Vector3.UnitZ;

            e.FacingYaw = LerpAngle(e.FacingYaw, MathF.Atan2(dir.X, dir.Z), 1f - MathF.Exp(-10f * dt));

            float chillMult = e.ChillTimer > 0f ? 0.52f : 1f;

            // Movement & separation
            bool shouldMove = e.Kind switch
            {
                EnemyKind.CultistWarlock => dist > e.AttackRange * 0.88f,
                _ => dist > e.AttackRange + GameConfig.PlayerRadius * 0.8f
            };

            Vector3 move = shouldMove ? dir * (e.MoveSpeed * chillMult) : Vector3.Zero;

            // Soft separation from other enemies
            foreach (var other in Enemies)
            {
                if (other == e || other.IsDead) continue;
                Vector3 away = e.Position - other.Position;
                away.Y = 0f;
                float dSq = away.LengthSquared();
                float minSep = e.Radius + other.Radius + 0.25f;
                if (dSq > 0.0001f && dSq < minSep * minSep)
                {
                    float d = MathF.Sqrt(dSq);
                    move += (away / d) * (minSep - d) * 4.5f;
                }
            }

            if (move.LengthSquared() > 0.05f)
            {
                e.Position += move * dt;
                e.WalkCycle += dt * 8.5f * chillMult;
            }

            e.Position = _map.ResolveWorldCollision(e.Position, e.Radius);

            // Attacks
            if (e.AttackTimer <= 0f && e.SpawnRiseTimer <= 0f)
            {
                switch (e.Kind)
                {
                    case EnemyKind.SkeletonWarrior:
                        if (dist <= e.AttackRange + GameConfig.PlayerRadius + 0.35f)
                        {
                            e.AttackTimer = e.AttackCooldown / chillMult;
                            e.AttackAnimTimer = 0.28f;
                            DamagePlayer(e.Damage, camera);
                        }
                        break;

                    case EnemyKind.CultistWarlock:
                        if (dist <= e.AttackRange + 1.5f)
                        {
                            e.AttackTimer = e.AttackCooldown / chillMult;
                            e.AttackAnimTimer = 0.32f;
                            Projectiles.Add(new ProjectileEntity
                            {
                                Position = e.Position + Vector3.Up * 1.25f + dir * 0.8f,
                                Velocity = dir * 13.5f,
                                Damage = e.Damage,
                                Lifetime = 3.2f,
                                Color = new Color(195, 75, 255),
                                FromPlayer = false
                            });
                            _audio.Play("cast", 0.28f, -0.2f);
                        }
                        break;

                    case EnemyKind.AbyssalBrute:
                        if (dist <= e.AttackRange + 1.4f)
                        {
                            e.AttackTimer = e.AttackCooldown / chillMult;
                            e.AttackAnimTimer = 0.45f;
                            Telegraphs.Add(new TelegraphZone
                            {
                                Position = e.Position + dir * 1.4f,
                                Radius = 3.2f,
                                Duration = 0.85f,
                                Damage = e.Damage * 1.45f,
                                Color = new Color(255, 58, 42),
                                FromPlayer = false
                            });
                        }
                        break;

                    case EnemyKind.CryptWardenBoss:
                        if (e.SpecialTimer <= 0f)
                        {
                            e.SpecialTimer = 5.2f;
                            e.AttackAnimTimer = 0.5f;
                            // Ring of 8 arcane-fire orbs + slam telegraph on player
                            for (int k = 0; k < 8; k++)
                            {
                                float a = (k / 8f) * MathHelper.TwoPi + e.FacingYaw;
                                Vector3 orbDir = new(MathF.Sin(a), 0f, MathF.Cos(a));
                                Projectiles.Add(new ProjectileEntity
                                {
                                    Position = e.Position + Vector3.Up * 1.6f + orbDir * 1.1f,
                                    Velocity = orbDir * 11.5f,
                                    Damage = e.Damage * 0.85f,
                                    Lifetime = 3.6f,
                                    Color = new Color(255, 85, 45),
                                    FromPlayer = false
                                });
                            }
                            Telegraphs.Add(new TelegraphZone
                            {
                                Position = Player.Position,
                                Radius = 3.8f,
                                Duration = 1.05f,
                                Damage = e.Damage * 1.55f,
                                Color = new Color(255, 48, 48),
                                FromPlayer = false
                            });
                            _audio.Play("cast", 0.55f, -0.35f);
                        }
                        else if (dist <= e.AttackRange + GameConfig.PlayerRadius + 0.5f)
                        {
                            e.AttackTimer = e.AttackCooldown / chillMult;
                            e.AttackAnimTimer = 0.36f;
                            DamagePlayer(e.Damage, camera);
                        }
                        break;
                }
            }
        }
    }

    private void DamagePlayer(float rawDamage, IsometricCamera camera)
    {
        if (Player.InvulnTimer > 0f || Player.Health <= 0f)
        {
            return;
        }

        float mitigated = MathF.Max(2f, rawDamage * (1f - Player.Stats.DamageReduction));
        Player.Health = MathF.Max(0f, Player.Health - mitigated);
        Player.HitFlashTimer = 0.16f;
        _audio.Play("hurt", 0.55f);
        camera.AddShake(0.28f, 0.16f);

        AddFloatingText(Player.Position + Vector3.Up * 2.2f, $"-{(int)mitigated}", new Color(255, 76, 76), 2.1f);
        SpawnBurst(Player.Position + Vector3.Up * 1.1f, new Color(235, 45, 55), 10, 5.2f, 0.32f, additive: false);
    }

    private void UpdateProjectiles(float dt, IsometricCamera camera)
    {
        for (int i = Projectiles.Count - 1; i >= 0; i--)
        {
            var proj = Projectiles[i];
            proj.Lifetime -= dt;
            proj.Position += proj.Velocity * dt;

            if (_rng.NextDouble() < 0.45)
            {
                Particles.Add(new Particle3D
                {
                    Position = proj.Position,
                    Velocity = new Vector3((float)_rng.NextDouble() - 0.5f, 0.8f, (float)_rng.NextDouble() - 0.5f),
                    Color = proj.Color,
                    Size = 0.22f,
                    Lifetime = 0.24f,
                    Gravity = 0f,
                    Additive = true
                });
            }

            if (proj.Lifetime <= 0f || _map.IsBlocked(proj.Position, proj.Radius * 0.6f))
            {
                SpawnBurst(proj.Position, proj.Color, 8, 4.5f, 0.26f, additive: true);
                Projectiles.RemoveAt(i);
                continue;
            }

            if (!proj.FromPlayer && DistanceXZ(proj.Position, Player.Position) < proj.Radius + GameConfig.PlayerRadius)
            {
                DamagePlayer(proj.Damage, camera);
                SpawnBurst(proj.Position, proj.Color, 12, 5.5f, 0.30f, additive: true);
                Projectiles.RemoveAt(i);
            }
        }
    }

    private void UpdateTelegraphsAndMeteors(float dt, IsometricCamera camera)
    {
        for (int i = Telegraphs.Count - 1; i >= 0; i--)
        {
            var z = Telegraphs[i];
            z.Elapsed += dt;
            if (z.Elapsed >= z.Duration)
            {
                if (!z.FromPlayer && !z.Detonated)
                {
                    z.Detonated = true;
                    _audio.Play("meteor", 0.45f, 0.1f);
                    camera.AddShake(0.38f, 0.24f);
                    SpawnBurst(z.Position + Vector3.Up * 0.4f, new Color(255, 95, 42), 26, 9.5f, 0.48f, additive: true);

                    if (DistanceXZ(z.Position, Player.Position) <= z.Radius + GameConfig.PlayerRadius * 0.5f)
                    {
                        DamagePlayer(z.Damage, camera);
                    }
                }
                Telegraphs.RemoveAt(i);
            }
        }

        for (int i = Meteors.Count - 1; i >= 0; i--)
        {
            var m = Meteors[i];
            m.Elapsed += dt;
            float t = Math.Clamp(m.Elapsed / m.Duration, 0f, 1f);
            Vector3 start = m.TargetPosition + new Vector3(-5f, 22f, -4f);
            m.CurrentPosition = Vector3.Lerp(start, m.TargetPosition, t * t);

            // Fiery meteor trail
            SpawnBurst(m.CurrentPosition, new Color(255, 130, 38), 3, 3.2f, 0.28f, additive: true);

            if (m.Elapsed >= m.Duration && !m.Impacted)
            {
                m.Impacted = true;
                _audio.Play("meteor", 0.78f);
                camera.AddShake(0.62f, 0.36f);
                SpawnBurst(m.TargetPosition + Vector3.Up * 0.6f, new Color(255, 125, 36), 48, 13.5f, 0.68f, additive: true);
                SpawnBurst(m.TargetPosition + Vector3.Up * 0.4f, new Color(255, 220, 110), 22, 8.5f, 0.45f, additive: true);

                foreach (var enemy in Enemies)
                {
                    if (enemy.IsDead) continue;
                    if (DistanceXZ(m.TargetPosition, enemy.Position) <= m.Radius + enemy.Radius)
                    {
                        DealDamageToEnemy(enemy, m.Damage, camera, knockback: 14f, customColor: new Color(255, 145, 55));
                    }
                }

                Meteors.RemoveAt(i);
            }
        }
    }

    private void UpdateLootAndGlobes(float dt)
    {
        foreach (var drop in LootDrops)
        {
            drop.Age += dt;
            if (!drop.Landed)
            {
                drop.Velocity.Y -= 20f * dt;
                drop.Position += drop.Velocity * dt;
                drop.Position = _map.ResolveWorldCollision(drop.Position, 0.35f);
                float ground = _map.GetGroundHeight(drop.Position.X, drop.Position.Z);
                if (drop.Position.Y <= ground)
                {
                    drop.Position.Y = ground;
                    drop.Landed = true;
                }
            }
        }

        for (int i = HealthGlobes.Count - 1; i >= 0; i--)
        {
            var g = HealthGlobes[i];
            g.Age += dt;
            if (!g.Landed)
            {
                g.Velocity.Y -= 18f * dt;
                g.Position += g.Velocity * dt;
                float ground = _map.GetGroundHeight(g.Position.X, g.Position.Z);
                if (g.Position.Y <= ground)
                {
                    g.Position.Y = ground;
                    g.Landed = true;
                }
            }

            float dist = DistanceXZ(g.Position, Player.Position);
            if (dist < 2.8f && Player.Health < Player.Stats.MaxHealth)
            {
                Vector3 pull = Player.Position - g.Position;
                pull.Y = 0f;
                if (pull.LengthSquared() > 0.001f)
                {
                    pull.Normalize();
                    g.Position += pull * 10f * dt;
                }
            }

            if (dist < 1.25f)
            {
                Player.Health = MathF.Min(Player.Stats.MaxHealth, Player.Health + g.HealAmount);
                _audio.Play("potion", 0.35f, 0.25f);
                AddFloatingText(Player.Position + Vector3.Up * 2.0f, $"+{(int)g.HealAmount}", new Color(115, 255, 130), 1.8f);
                HealthGlobes.RemoveAt(i);
            }
            else if (g.Age > 25f)
            {
                HealthGlobes.RemoveAt(i);
            }
        }
    }

    private void UpdateVisualEffects(float dt)
    {
        for (int i = SlashArcs.Count - 1; i >= 0; i--)
        {
            SlashArcs[i].Elapsed += dt;
            if (SlashArcs[i].Elapsed >= SlashArcs[i].Duration) SlashArcs.RemoveAt(i);
        }

        for (int i = FrostRings.Count - 1; i >= 0; i--)
        {
            FrostRings[i].Elapsed += dt;
            if (FrostRings[i].Elapsed >= FrostRings[i].Duration) FrostRings.RemoveAt(i);
        }

        for (int i = ClickRipples.Count - 1; i >= 0; i--)
        {
            ClickRipples[i].Elapsed += dt;
            if (ClickRipples[i].Elapsed >= ClickRipples[i].Duration) ClickRipples.RemoveAt(i);
        }

        for (int i = Particles.Count - 1; i >= 0; i--)
        {
            var pt = Particles[i];
            pt.Age += dt;
            if (pt.Age >= pt.Lifetime)
            {
                Particles.RemoveAt(i);
                continue;
            }
            pt.Velocity.Y -= pt.Gravity * dt;
            pt.Position += pt.Velocity * dt;
        }

        for (int i = FloatingTexts.Count - 1; i >= 0; i--)
        {
            var ft = FloatingTexts[i];
            ft.Age += dt;
            ft.WorldPosition.Y += 1.65f * dt;
            if (ft.Age >= ft.Lifetime) FloatingTexts.RemoveAt(i);
        }
    }

    private void UpdateAmbientParticles(float dt)
    {
        _ambientParticleTimer -= dt;
        if (_ambientParticleTimer > 0f) return;
        _ambientParticleTimer = 0.06f;

        // Rising embers from every flaming brazier
        foreach (var b in _map.Braziers)
        {
            if (_rng.NextDouble() < 0.45)
            {
                Particles.Add(new Particle3D
                {
                    Position = b.Position + new Vector3(((float)_rng.NextDouble() - 0.5f) * 0.45f, 1.45f, ((float)_rng.NextDouble() - 0.5f) * 0.45f),
                    Velocity = new Vector3(((float)_rng.NextDouble() - 0.5f) * 0.6f, 2.2f + (float)_rng.NextDouble() * 1.4f, ((float)_rng.NextDouble() - 0.5f) * 0.6f),
                    Color = _rng.NextDouble() < 0.5 ? new Color(255, 165, 52) : new Color(255, 95, 32),
                    Size = 0.14f + (float)_rng.NextDouble() * 0.08f,
                    Lifetime = 0.9f + (float)_rng.NextDouble() * 0.6f,
                    Gravity = -0.3f,
                    Additive = true
                });
            }
        }
    }

    private void UpdateWaveProgression(float dt)
    {
        bool anyAlive = false;
        foreach (var e in Enemies)
        {
            if (!e.IsDead)
            {
                anyAlive = true;
                break;
            }
        }

        if (!anyAlive)
        {
            _waveClearDelay += dt;
            if (_waveClearDelay >= 2.1f)
            {
                _waveClearDelay = 0f;
                CurrentWave++;
                SpawnWave(CurrentWave);
            }
        }
    }

    private void SpawnWave(int wave)
    {
        WaveBannerText = wave % 3 == 0 ? $"WAVE {wave} - CRYPT WARDEN AWAKENS" : $"WAVE {wave} - THE HORDE RISES";
        WaveBannerTimer = 3.2f;

        int skeletons = 4 + wave * 2;
        int cultists = 1 + wave;
        int brutes = wave >= 2 ? 1 + (wave - 1) / 2 : 0;

        for (int i = 0; i < skeletons; i++)
        {
            SpawnEnemy(EnemyKind.SkeletonWarrior, wave, isElite: i == 0 && wave >= 2);
        }
        for (int i = 0; i < cultists; i++)
        {
            SpawnEnemy(EnemyKind.CultistWarlock, wave, isElite: false);
        }
        for (int i = 0; i < brutes; i++)
        {
            SpawnEnemy(EnemyKind.AbyssalBrute, wave, isElite: i == 0 && wave >= 4);
        }

        if (wave % 3 == 0)
        {
            ActiveBoss = SpawnEnemy(EnemyKind.CryptWardenBoss, wave, isElite: true);
        }
    }

    private EnemyEntity SpawnEnemy(EnemyKind kind, int wave, bool isElite)
    {
        Vector3 baseSpawn = _map.SpawnPoints[_rng.Next(_map.SpawnPoints.Count)];
        Vector3 pos = baseSpawn + new Vector3(((float)_rng.NextDouble() - 0.5f) * 3.5f, 0f, ((float)_rng.NextDouble() - 0.5f) * 3.5f);
        pos = _map.ResolveWorldCollision(pos, 1.0f);

        float scaleMult = 1f + (wave - 1) * 0.24f;
        float eliteMult = isElite ? 1.65f : 1f;

        EnemyEntity enemy = kind switch
        {
            EnemyKind.SkeletonWarrior => new EnemyEntity
            {
                Id = _nextEnemyId++,
                Kind = kind,
                DisplayName = isElite ? "ELITE BONE REAVER" : "SKELETON WARRIOR",
                IsElite = isElite,
                Position = pos,
                Radius = isElite ? 0.78f : 0.62f,
                Scale = isElite ? 1.24f : 1.0f,
                MaxHealth = 58f * scaleMult * eliteMult,
                MoveSpeed = 4.6f,
                Damage = 11f * scaleMult * (isElite ? 1.3f : 1f),
                AttackRange = 1.65f,
                AttackCooldown = 1.15f
            },
            EnemyKind.CultistWarlock => new EnemyEntity
            {
                Id = _nextEnemyId++,
                Kind = kind,
                DisplayName = isElite ? "ARCH-CULTIST" : "ABYSSAL WARLOCK",
                IsElite = isElite,
                Position = pos,
                Radius = 0.64f,
                Scale = isElite ? 1.18f : 1.0f,
                MaxHealth = 48f * scaleMult * eliteMult,
                MoveSpeed = 3.8f,
                Damage = 14f * scaleMult,
                AttackRange = 12.0f,
                AttackCooldown = 2.15f
            },
            EnemyKind.AbyssalBrute => new EnemyEntity
            {
                Id = _nextEnemyId++,
                Kind = kind,
                DisplayName = isElite ? "INFERNAL JUGGERNAUT" : "ABYSSAL BRUTE",
                IsElite = isElite,
                Position = pos,
                Radius = 1.05f,
                Scale = isElite ? 1.48f : 1.32f,
                MaxHealth = 145f * scaleMult * eliteMult,
                MoveSpeed = 3.2f,
                Damage = 20f * scaleMult,
                AttackRange = 2.4f,
                AttackCooldown = 2.35f
            },
            _ => new EnemyEntity
            {
                Id = _nextEnemyId++,
                Kind = EnemyKind.CryptWardenBoss,
                DisplayName = $"MALAKOR, CRYPT WARDEN (W{wave})",
                IsElite = true,
                Position = new Vector3(0f, _map.GetGroundHeight(0f, -18f), -18f),
                Radius = 1.35f,
                Scale = 1.72f,
                MaxHealth = 480f * scaleMult,
                MoveSpeed = 3.9f,
                Damage = 24f * scaleMult,
                AttackRange = 2.9f,
                AttackCooldown = 1.65f,
                SpecialTimer = 2.5f
            }
        };

        enemy.Health = enemy.MaxHealth;
        Enemies.Add(enemy);
        return enemy;
    }

    public Color GetWeaponGlowColor() => Player.Stats.Weapon?.Rarity switch
    {
        ItemRarity.Magic => new Color(95, 185, 255),
        ItemRarity.Rare => new Color(255, 215, 78),
        ItemRarity.Legendary => new Color(255, 118, 36),
        _ => new Color(205, 222, 245)
    };

    private Vector3 GetAimDirection(InputState input, IsometricCamera camera)
    {
        if (input.HasMouseWorldPoint)
        {
            Vector3 d = input.MouseWorldPoint - Player.Position;
            d.Y = 0f;
            if (d.LengthSquared() > 0.01f)
            {
                d.Normalize();
                return d;
            }
        }
        return new Vector3(MathF.Sin(Player.FacingYaw), 0f, MathF.Cos(Player.FacingYaw));
    }

    private void SpawnBurst(Vector3 origin, Color color, int count, float speed, float life, bool additive)
    {
        for (int i = 0; i < count; i++)
        {
            float yaw = (float)(_rng.NextDouble() * MathHelper.TwoPi);
            float pitch = (float)(_rng.NextDouble() * 0.9 + 0.15);
            float spd = speed * (0.4f + (float)_rng.NextDouble() * 0.75f);
            Particles.Add(new Particle3D
            {
                Position = origin,
                Velocity = new Vector3(MathF.Cos(yaw) * MathF.Cos(pitch) * spd, MathF.Sin(pitch) * spd, MathF.Sin(yaw) * MathF.Cos(pitch) * spd),
                Color = color,
                Size = 0.14f + (float)_rng.NextDouble() * 0.16f,
                Lifetime = life * (0.65f + (float)_rng.NextDouble() * 0.6f),
                Gravity = additive ? 3.5f : 12f,
                Additive = additive
            });
        }
    }

    private void AddFloatingText(Vector3 pos, string text, Color color, float scale)
    {
        FloatingTexts.Add(new FloatingText
        {
            WorldPosition = pos + new Vector3(((float)_rng.NextDouble() - 0.5f) * 0.5f, 0f, ((float)_rng.NextDouble() - 0.5f) * 0.5f),
            Text = text,
            Color = color,
            Scale = scale,
            Lifetime = 0.95f
        });
    }

    private static float DistanceXZ(Vector3 a, Vector3 b)
    {
        float dx = a.X - b.X;
        float dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    private static float LerpAngle(float from, float to, float t)
    {
        float diff = MathHelper.WrapAngle(to - from);
        return from + diff * t;
    }
}
