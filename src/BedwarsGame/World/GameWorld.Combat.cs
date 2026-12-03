using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed partial class GameWorld
{
    public void PredictLocalNetworkMovement(Player player, Vector2 direction, float dt)
    {
        if (direction.LengthSquared() < 0.01f)
        {
            return;
        }

        if (direction.LengthSquared() > 1f)
        {
            direction.Normalize();
        }

        Vector2 next = player.Position + direction * GetMovementSpeed(player) * dt;
        if (IsBodySupported(next))
        {
            player.Position = next;
        }
        player.Facing = direction;
    }

    private void TryPlayerAttack(Player attacker)
    {
        if (attacker.CurrentItem == ItemType.GoldenApple)
        {
            TryUseGoldenApple(attacker);
            return;
        }

        if (attacker.CurrentItem == ItemType.SpyDetector)
        {
            TryUseSpyDetector(attacker);
            return;
        }

        if (attacker.CurrentItem == ItemType.Bow)
        {
            TryShootBow(attacker);
            return;
        }

        if (attacker.CurrentItem == ItemType.Fireball)
        {
            TryThrowFireball(attacker);
            return;
        }

        if (attacker.CurrentItem == ItemType.Tnt)
        {
            TryPlaceTnt(attacker);
            return;
        }

        Player? target = Players
            .Where(p => p != attacker && p.Alive && p.Team != attacker.Team)
            .OrderBy(p => Vector2.DistanceSquared(p.Position, attacker.Position))
            .FirstOrDefault();

        if (target != null && Vector2.Distance(attacker.Position, target.Position) <= AttackRange)
        {
            AttackTarget(attacker, target);
            return;
        }

        TryAttackBed(attacker);
        TryBreakBlock(attacker);
    }

    private bool UsesAiPlayerStats(Player player)
    {
        return player.IsBot || Difficulty == GameDifficulty.Hard;
    }

    private float GetMovementSpeed(Player player)
    {
        float multiplier = GetMapEventSpeedMultiplier(player);
        if (UsesAiPlayerStats(player))
        {
            return Balance.BotSpeed * multiplier;
        }

        float speed = player.SpeedBoostTimer > 0f
            ? Balance.PlayerSpeed * Balance.SpeedPotionMultiplier
            : Balance.PlayerSpeed;
        return speed * multiplier;
    }

    private float GetMapEventSpeedMultiplier(Player player)
    {
        if (MapEventPhase != MapEventPhase.Active || IsInMapEventSafeZone(player))
        {
            return 1f;
        }

        if (ActiveMapEvent == MapEventKind.Sandstorm)
        {
            return 0.78f;
        }

        if (ActiveMapEvent == MapEventKind.ColdSnap)
        {
            float progress = MapEventDuration > 0f
                ? 1f - MathHelper.Clamp(MapEventTimer / MapEventDuration, 0f, 1f)
                : 1f;
            return MathHelper.Lerp(0.92f, 0.7f, progress);
        }

        return 1f;
    }

    private void AttackTarget(Player attacker, Player target)
    {
        if (attacker.AttackCooldown > 0f)
        {
            return;
        }

        if (target.Team == attacker.Team)
        {
            return;
        }

        if (target.IsDisguised && (TeamColor)target.DisguiseTeam == attacker.Team)
        {
            AddText(attacker.Position + new Vector2(0f, -28f), "伪装中！友方伤害关闭", Color.LightCyan);
            attacker.AttackCooldown = 0.45f;
            attacker.SwingTime = Balance.PlayerSwingTime;
            return;
        }

        if (attacker.IsDisguised && (TeamColor)attacker.DisguiseTeam == target.Team)
        {
            if (HasWitness(target.Team, target, attacker.Position))
            {
                attacker.ExposeSpy();
                AddText(attacker.Position + new Vector2(0f, -38f), "间谍已暴露！", new Color(255, 120, 120));
            }
        }

        bool useAiStats = UsesAiPlayerStats(attacker);
        float damage = (useAiStats ? 18f : 24f) + attacker.SwordLevel * 4f;
        DealDamage(attacker, target, damage);
        ApplyKnockback(attacker, target, useAiStats ? 18f : 26f);
        attacker.AttackCooldown = useAiStats ? 0.75f : 0.55f;
        attacker.SwingTime = Balance.PlayerSwingTime;
    }

    private void TryUseGoldenApple(Player player)
    {
        if (!player.Alive)
        {
            return;
        }

        if (player.GoldenApples <= 0)
        {
            AddText(player.Position + new Vector2(0f, -36f), "金苹果数量不足", Color.Orange);
            return;
        }

        if (player.Health >= player.MaxHealth - 0.5f)
        {
            AddText(player.Position + new Vector2(0f, -36f), "生命已满", Color.Orange);
            return;
        }

        player.GoldenApples--;
        player.Health = MathHelper.Clamp(player.Health + 20f, 0f, player.MaxHealth);
        AddText(player.Position + new Vector2(0f, -36f), "使用了金苹果，回复 20 生命", Color.White);
    }

    private void TryShootBow(Player player)
    {
        if (!player.HasBow)
        {
            AddText(player.Position + new Vector2(0f, -36f), "需要先购买弓", Color.Orange);
            return;
        }
        if (player.Arrows <= 0)
        {
            AddText(player.Position + new Vector2(0f, -36f), "箭矢不足", Color.Orange);
            return;
        }
        if (player.RangedCooldown > 0f)
        {
            return;
        }

        player.Arrows--;
        player.RangedCooldown = 0.7f;
        SpawnArrow(player, player.Facing);
    }

    private void TryThrowFireball(Player player)
    {
        if (player.Fireballs <= 0)
        {
            AddText(player.Position + new Vector2(0f, -36f), "烈焰弹不足", Color.Orange);
            return;
        }
        if (player.RangedCooldown > 0f)
        {
            return;
        }

        player.Fireballs--;
        player.RangedCooldown = 1.2f;
        SpawnFireball(player, player.Facing);
    }

    private void TryPlaceTnt(Player player)
    {
        if (player.Tnt <= 0)
        {
            AddText(player.Position + new Vector2(0f, -36f), "TNT 数量不足", Color.Orange);
            return;
        }
        if (player.RangedCooldown > 0f)
        {
            return;
        }

        player.Tnt--;
        player.RangedCooldown = 1.5f;
        SpawnTnt(player, player.Position + player.Facing * 42f);
    }

    private void TryUseSpyDetector(Player attacker)
    {
        if (attacker.AttackCooldown > 0f)
        {
            return;
        }

        if (attacker.SpyDetectorUses <= 0)
        {
            AddText(attacker.Position + new Vector2(0f, -30f), "识破器次数不足", Color.Orange);
            attacker.AttackCooldown = 0.5f;
            return;
        }

        Player? target = Players
            .Where(p => p != attacker && p.Alive && p.DisplayTeam == attacker.Team)
            .OrderBy(p => Vector2.DistanceSquared(p.Position, attacker.Position))
            .FirstOrDefault();

        if (target == null || Vector2.Distance(attacker.Position, target.Position) > AttackRange)
        {
            AddText(attacker.Position + new Vector2(0f, -30f), "附近没有队友", Color.LightGray);
            attacker.AttackCooldown = 0.5f;
            return;
        }

        attacker.SwingTime = Balance.PlayerSwingTime;
        attacker.AttackCooldown = 0.55f;

        if (target.IsDisguised && (TeamColor)target.DisguiseTeam == attacker.Team)
        {
            target.CannotHide = true;
            target.ExposeSpy();
            attacker.SpyDetectorUses--;
            AddText(target.Position + new Vector2(0f, -36f), "识破间谍！已永久标记", Color.OrangeRed);
        }
        else
        {
            AddText(target.Position + new Vector2(0f, -30f), "无间谍信号", Color.LightGray);
        }
    }

    private bool HasWitness(TeamColor team, Player target, Vector2 attackPosition)
    {
        foreach (Player witness in Players)
        {
            if (witness == target || witness == Controlled)
            {
                continue;
            }

            if (witness.Team != team || !witness.Alive)
            {
                continue;
            }

            if (Vector2.DistanceSquared(witness.Position, attackPosition) <= 360f * 360f)
            {
                return true;
            }
        }

        return false;
    }

    private void TryAttackBed(Player attacker)
    {
        if (attacker.AttackCooldown > 0f)
        {
            return;
        }

        if (SessionType == GameSessionType.Tutorial && !TrainingBedDestroyed &&
            Vector2.Distance(attacker.Position, TrainingBedPosition) <= Balance.ShopRadius)
        {
            TrainingBedHealth -= Balance.BedDamagePlayer;
            attacker.AttackCooldown = 0.55f;
            attacker.SwingTime = Balance.PlayerSwingTime;
            AddText(TrainingBedPosition + new Vector2(0f, -34f), "训练敌床受到攻击", Color.White);

            if (TrainingBedHealth <= 0f)
            {
                TrainingBedDestroyed = true;
                _pieceGridDirty = true;
                Pieces.RemoveAll(piece => piece.Kind == PieceKind.Bed && piece.Label == "训练敌床");
                Announcement = "训练敌床已摧毁";
                AnnouncementTimer = 3f;
            }
            return;
        }

        foreach (TeamColor team in TeamPalette.All)
        {
            if (team == attacker.Team || !IsBedAlive(team))
            {
                continue;
            }

            Vector2 bedPos = BaseSpawns[team] + new Vector2(0f, -68f);
            if (Vector2.Distance(attacker.Position, bedPos) <= Balance.ShopRadius)
            {
                bool useAiStats = UsesAiPlayerStats(attacker);
                float bedDamage = useAiStats ? Balance.BedDamageBot : Balance.BedDamagePlayer;
                BedHealth[team] -= bedDamage;
                attacker.AttackCooldown = useAiStats ? 1f : 0.55f;
                attacker.SwingTime = Balance.PlayerSwingTime;
                AddText(bedPos + new Vector2(0f, -42f), "床受到攻击", Color.White);

                if (BedHealth[team] <= 0f)
                {
                    Beds[team] = false;
                    AddText(bedPos + new Vector2(0f, -56f), TeamPalette.Name(team) + "的床被摧毁！", new Color(255, 220, 100));
                    Announcement = TeamPalette.Name(team) + "的床被摧毁！";
                    AnnouncementTimer = 4f;
                }

                return;
            }
        }
    }

    private void DealDamage(Player attacker, Player target, float damage)
    {
        if (target.Team == attacker.Team || target.GodMode)
        {
            return;
        }

        float reduction = target.ArmorLevel == 1 ? 0.2f : target.ArmorLevel == 2 ? 0.4f : 0f;
        damage *= 1f - reduction;
        target.HitFlashTimer = 0.18f;
        SpawnDamageParticles(target.Position, attacker.Position, damage);

        target.Health -= damage;
        AddText(target.Position + new Vector2(0f, -34f), "-" + (int)damage, Color.White);

        if (target.Health <= 0f)
        {
            KillPlayer(target, attacker);
        }
    }

    private void KillPlayer(Player target, Player killer)
    {
        if (!target.Alive)
        {
            return;
        }

        target.Alive = false;
        target.Health = 0f;
        target.RespawnTimer = 5f;
        target.DeathCount++;
        killer.KillCount++;
        killer.Iron += target.Iron;
        killer.Gold += target.Gold;
        killer.Diamond += target.Diamond;
        killer.Gold += 8;
        killer.Diamond += 1;
        target.Iron = 0;
        target.Gold = 0;
        target.Diamond = 0;
        ClearInventoryOnDeath(target);
        AddKillFeed(killer.Name, target.Name, TeamPalette.Color(killer.Team), TeamPalette.Color(target.Team));
        AddText(target.Position + new Vector2(0f, -50f), "被淘汰！", new Color(255, 90, 90));
    }

    private void ClearInventoryOnDeath(Player player)
    {
        player.Blocks = 0;
        player.BeaconKits = 0;
        player.GoldenApples = 0;
        player.SpyDetectorUses = 0;
        player.SwordLevel = 0;
        player.HasScissors = false;
        player.HasBow = false;
        player.Arrows = 0;
        player.Tnt = 0;
        player.Fireballs = 0;
        player.RangedCooldown = 0f;
        player.SpeedBoostTimer = 0f;
        player.SelectedItem = 0;
    }

    private void UpdateRespawns(float dt)
    {
        foreach (Player player in Players)
        {
            if (player.NoRespawn)
            {
                continue;
            }

            if (player.Alive)
            {
                continue;
            }

            player.RespawnTimer -= dt;
            if (player.RespawnTimer > 0f)
            {
                continue;
            }

            if (!TryFindRespawnPoint(player, out Vector2 spawn))
            {
                continue;
            }

            player.Alive = true;
            player.Health = player.MaxHealth;
            player.Position = spawn;
            player.SpawnGraceTimer = 1.5f;
            player.Velocity = Vector2.Zero;
            player.AttackCooldown = 1f;
            player.BuildCooldown = 0f;
            player.IsFalling = false;
            player.FallTimer = 0f;
            AddText(spawn + new Vector2(0f, -34f), player.Name + " 已重生", Color.LightCyan);
        }
    }

    private bool TryFindRespawnPoint(Player player, out Vector2 spawn)
    {
        spawn = FindNearestSafePosition(BaseSpawns[player.Team]);
        if (!IsBedAlive(player.Team))
        {
            return false;
        }

        if (player.RespawnBeaconId >= 0)
        {
            Beacon? beacon = Beacons.FirstOrDefault(b => b.Id == player.RespawnBeaconId);
            if (beacon != null && beacon.Active && beacon.IsUsableByTeam(player.Team))
            {
                spawn = FindNearestSafePosition(beacon.Position);
                return true;
            }
        }

        return true;
    }

    private void RegenerateNearBase(Player player, float dt)
    {
        if (!player.Alive)
        {
            return;
        }

        if (Vector2.DistanceSquared(player.Position, BaseSpawns[player.Team]) <= 160f * 160f)
        {
            player.Health = MathHelper.Clamp(player.Health + 7f * dt, 0f, player.MaxHealth);
        }
    }

    private void UpdateCombatTimers(float dt)
    {
        foreach (Player player in Players)
        {
            player.AttackCooldown = Math.Max(0f, player.AttackCooldown - dt);
            player.SwingTime = Math.Max(0f, player.SwingTime - dt);
            player.TeleportCooldown = Math.Max(0f, player.TeleportCooldown - dt);
            player.BuildCooldown = Math.Max(0f, player.BuildCooldown - dt);
            player.SpeedBoostTimer = Math.Max(0f, player.SpeedBoostTimer - dt);
            player.HitFlashTimer = Math.Max(0f, player.HitFlashTimer - dt);
            player.AiWarehouseCooldown = Math.Max(0f, player.AiWarehouseCooldown - dt);
            player.AiShopCooldown = Math.Max(0f, player.AiShopCooldown - dt);
            player.RangedCooldown = Math.Max(0f, player.RangedCooldown - dt);
        }

        foreach (TeamColor team in TeamPalette.All)
        {
            TeamWarehouseCooldowns[team] = Math.Max(0f, TeamWarehouseCooldowns[team] - dt);
        }
    }

    private void UpdateProjectiles(float dt)
    {
        for (int i = Projectiles.Count - 1; i >= 0; i--)
        {
            Projectile projectile = Projectiles[i];
            if (projectile.Kind == ProjectileKind.Meteor)
            {
                if (projectile.Fuse > 0f)
                {
                    projectile.Fuse -= dt;
                    projectile.Life = Math.Max(0f, projectile.Fuse);
                    if (projectile.Fuse <= 0f)
                    {
                        float fallSpeed = 650f;
                        projectile.Position += new Vector2(0f, -fallSpeed * Balance.NetherMeteorFallTime);
                        projectile.Velocity = new Vector2(0f, fallSpeed);
                        projectile.Life = Balance.NetherMeteorFallTime;
                    }
                    continue;
                }

                projectile.Position += projectile.Velocity * dt;
                projectile.Life -= dt;
                if (projectile.Life <= 0f)
                {
                    ExplodeNetherMeteor(projectile.Position);
                    Projectiles.RemoveAt(i);
                }
                continue;
            }

            if (projectile.Kind == ProjectileKind.Tnt)
            {
                projectile.Fuse -= dt;
                if (projectile.Fuse <= 0f)
                {
                    ExplodeProjectile(projectile);
                    Projectiles.RemoveAt(i);
                }
                continue;
            }

            projectile.Position += projectile.Velocity * dt;
            projectile.Life -= dt;
            if (projectile.Life <= 0f)
            {
                if (projectile.Kind == ProjectileKind.Fireball)
                {
                    ExplodeProjectile(projectile);
                }
                Projectiles.RemoveAt(i);
                continue;
            }

            Player? hit = Players.FirstOrDefault(p =>
                p != projectile.Owner && p.Alive && p.Team != projectile.Team &&
                Vector2.DistanceSquared(p.Position, projectile.Position) <= 22f * 22f);
            if (hit != null)
            {
                if (projectile.Kind == ProjectileKind.Arrow)
                {
                    DealDamage(projectile.Owner!, hit, 12f);
                }
                else
                {
                    ExplodeProjectile(projectile);
                }
                Projectiles.RemoveAt(i);
            }
        }
    }

    private void ExplodeProjectile(Projectile projectile)
    {
        float radius = projectile.Kind == ProjectileKind.Tnt ? 130f : 100f;
        float damage = projectile.Kind == ProjectileKind.Tnt ? 50f : 30f;

        foreach (Player player in Players)
        {
            if (!player.Alive || player.Team == projectile.Team)
            {
                continue;
            }

            if (Vector2.DistanceSquared(player.Position, projectile.Position) <= radius * radius)
            {
                DealDamage(projectile.Owner!, player, damage);
                Vector2 knockbackDirection = player.Position - projectile.Position;
                if (knockbackDirection.LengthSquared() > 0.01f)
                {
                    knockbackDirection.Normalize();
                    float knockbackForce = projectile.Kind == ProjectileKind.Fireball ? 80f : 40f;
                    player.Position += knockbackDirection * knockbackForce;
                    ResolveCollisions(player);
                    player.Position.X = MathHelper.Clamp(player.Position.X, Player.Radius, WorldWidth - Player.Radius);
                    player.Position.Y = MathHelper.Clamp(player.Position.Y, Player.Radius, WorldHeight - Player.Radius);
                }
            }
        }

        if (projectile.Kind == ProjectileKind.Tnt)
        {
            for (int i = Pieces.Count - 1; i >= 0; i--)
            {
                if (Pieces[i].IsPlaced &&
                    Vector2.DistanceSquared(Pieces[i].Center, projectile.Position) <= radius * radius)
                {
                    RemoveMapPiece(Pieces[i]);
                    PlacedBlockRevision++;
                }
            }
        }

        SpawnDamageParticles(projectile.Position, projectile.Position - projectile.Velocity, damage);
        SpawnExplosionParticles(
            projectile.Position,
            radius,
            projectile.Kind == ProjectileKind.Tnt ? new Color(255, 80, 20) : new Color(255, 150, 40));
    }

    private void DealEnvironmentalDamage(
        Player target,
        float damage,
        Vector2 source,
        string sourceName,
        Color sourceColor)
    {
        if (!target.Alive || target.GodMode)
        {
            return;
        }

        float reduction = target.ArmorLevel == 1 ? 0.2f : target.ArmorLevel == 2 ? 0.4f : 0f;
        damage *= 1f - reduction;
        target.HitFlashTimer = 0.22f;
        SpawnDamageParticles(target.Position, source, damage);
        target.Health -= damage;
        AddText(target.Position + new Vector2(0f, -34f), "-" + (int)damage, Color.White);
        if (target.Health <= 0f)
        {
            KillPlayerByEnvironment(target, sourceName, sourceColor);
        }
    }

    private void KillPlayerByEnvironment(Player target, string sourceName, Color sourceColor)
    {
        if (!target.Alive)
        {
            return;
        }

        target.Alive = false;
        target.Health = 0f;
        target.RespawnTimer = 5f;
        target.DeathCount++;
        target.Iron = 0;
        target.Gold = 0;
        target.Diamond = 0;
        ClearInventoryOnDeath(target);
        AddKillFeed(sourceName, target.Name, sourceColor, TeamPalette.Color(target.Team));
        AddText(target.Position + new Vector2(0f, -50f), "被" + sourceName + "淘汰！", sourceColor);
    }

    private void SpawnArrow(Player owner, Vector2 direction)
    {
        Projectiles.Add(new Projectile
        {
            Position = owner.Position + direction * 16f,
            Velocity = direction * 380f,
            Team = owner.Team,
            Owner = owner,
            Kind = ProjectileKind.Arrow,
            Life = 2.5f
        });
    }

    private void SpawnFireball(Player owner, Vector2 direction)
    {
        Projectiles.Add(new Projectile
        {
            Position = owner.Position + direction * 18f,
            Velocity = direction * 310f,
            Team = owner.Team,
            Owner = owner,
            Kind = ProjectileKind.Fireball,
            Life = 2.2f
        });
    }

    private void SpawnTnt(Player owner, Vector2 position)
    {
        Projectiles.Add(new Projectile
        {
            Position = position,
            Team = owner.Team,
            Owner = owner,
            Kind = ProjectileKind.Tnt,
            Fuse = 1.5f
        });
    }

    private void MovePlayer(Player player, Vector2 direction, float speed, float dt)
    {
        if (player.SpawnGraceTimer > 0f)
        {
            player.SpawnGraceTimer = Math.Max(0f, player.SpawnGraceTimer - dt);
            if (!IsSafePosition(player.Position))
            {
                player.Position = FindNearestSafePosition(BaseSpawns[player.Team]);
                player.Velocity = Vector2.Zero;
                return;
            }
        }

        Vector2 delta = direction * speed * dt;
        Vector2 next = player.Position + delta;

        if (player.IsBot)
        {
            if (!IsBodySupported(player.Position))
            {
                player.IsFalling = true;
                player.FallTimer += dt;
                if (player.FallTimer >= Balance.VoidFallDelay)
                {
                    FallIntoVoid(player);
                }
                return;
            }

            if (!IsBodySupported(next) && !IsNearSafePlatform(next, 30f))
            {
                player.IsFalling = false;
                player.FallTimer = 0f;
                return;
            }
        }

        player.Position = next;
        ResolveCollisions(player);

        player.Position.X = MathHelper.Clamp(player.Position.X, Player.Radius, WorldWidth - Player.Radius);
        player.Position.Y = MathHelper.Clamp(player.Position.Y, Player.Radius, WorldHeight - Player.Radius);

        bool supported = player.IsBot ? IsBodySupported(player.Position) : IsSafePosition(player.Position);
        if (supported)
        {
            player.IsFalling = false;
            player.FallTimer = 0f;
        }
        else
        {
            player.IsFalling = true;
            player.FallTimer += dt;
            if (player.FallTimer >= Balance.VoidFallDelay)
            {
                FallIntoVoid(player);
            }
        }
    }

    private bool IsBodySupported(Vector2 position)
    {
        Rectangle body = new(
            (int)(position.X - Player.Radius),
            (int)(position.Y - Player.Radius),
            (int)(Player.Radius * 2f),
            (int)(Player.Radius * 2f));

        foreach (MapPiece piece in QueryPieces(body))
        {
            if (IsWalkableSurface(piece) && piece.Bounds.Intersects(body))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsNearSafePlatform(Vector2 position, float radius)
    {
        Point point = new((int)position.X, (int)position.Y);
        Rectangle query = new(
            point.X - (int)radius,
            point.Y - (int)radius,
            (int)(radius * 2f),
            (int)(radius * 2f));
        foreach (MapPiece piece in QueryPieces(query))
        {
            if (!IsWalkableSurface(piece))
            {
                continue;
            }

            Rectangle expanded = piece.Bounds;
            expanded.Inflate((int)radius, (int)radius);
            if (expanded.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    private void ResolvePlayerCollisions()
    {
        for (int i = 0; i < Players.Count; i++)
        {
            Player a = Players[i];
            if (!a.Alive)
            {
                continue;
            }

            for (int j = i + 1; j < Players.Count; j++)
            {
                Player b = Players[j];
                if (!b.Alive)
                {
                    continue;
                }

                Vector2 delta = b.Position - a.Position;
                float distanceSquared = delta.LengthSquared();
                float minDistance = Player.Radius * 2f;
                if (distanceSquared >= minDistance * minDistance)
                {
                    continue;
                }

                float distance = MathF.Sqrt(distanceSquared);
                if (distance < 0.01f)
                {
                    delta = new Vector2(1f, 0f);
                    distance = 0.01f;
                }

                Vector2 normal = delta / distance;
                float overlap = (minDistance - distance) * 0.5f;
                a.Position -= normal * overlap;
                b.Position += normal * overlap;
            }
        }
    }

    private void ApplyKnockback(Player attacker, Player target, float force)
    {
        if (!target.Alive)
        {
            return;
        }

        Vector2 direction = target.Position - attacker.Position;
        if (direction.LengthSquared() < 0.01f)
        {
            direction = attacker.Facing;
        }
        if (direction.LengthSquared() < 0.01f)
        {
            direction = new Vector2(1f, 0f);
        }

        direction.Normalize();
        target.Position += direction * force;
        ResolveCollisions(target);
        target.Position.X = MathHelper.Clamp(target.Position.X, Player.Radius, WorldWidth - Player.Radius);
        target.Position.Y = MathHelper.Clamp(target.Position.Y, Player.Radius, WorldHeight - Player.Radius);
    }

    private bool IsSafePosition(Vector2 position)
    {
        Point point = new((int)position.X, (int)position.Y);
        foreach (MapPiece piece in QueryPieces(new Rectangle(point.X - 1, point.Y - 1, 2, 2)))
        {
            if (IsWalkableSurface(piece) && piece.Bounds.Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    private Vector2 FindNearestSafePosition(Vector2 preferred)
    {
        if (IsSafePosition(preferred))
        {
            return preferred;
        }

        for (int radius = 20; radius <= 220; radius += 20)
        {
            for (int step = 0; step < 16; step++)
            {
                float angle = MathF.PI * 2f * step / 16f;
                Vector2 candidate = preferred + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
                if (IsSafePosition(candidate))
                {
                    return candidate;
                }
            }
        }

        return preferred;
    }

    private MapPiece? FindSupportPiece(Vector2 position)
    {
        Point point = new((int)position.X, (int)position.Y);
        foreach (MapPiece piece in QueryPieces(new Rectangle(point.X - 1, point.Y - 1, 2, 2)))
        {
            if (IsWalkableSurface(piece) && piece.Bounds.Contains(point))
            {
                return piece;
            }
        }

        return null;
    }

    private bool IsWalkableSurface(MapPiece piece)
    {
        return piece.Kind == PieceKind.Ground ||
               piece.IsPlaced ||
               piece.Kind == PieceKind.Shop ||
               piece.Kind == PieceKind.Teleporter ||
               piece.Kind == PieceKind.Generator ||
               piece.Kind == PieceKind.Bed ||
               piece.Kind == PieceKind.Warehouse;
    }

    private void FallIntoVoid(Player player)
    {
        if (!player.Alive)
        {
            return;
        }

        player.Alive = false;
        player.Health = 0f;
        player.RespawnTimer = 5f;
        player.DeathCount++;
        player.IsFalling = false;
        player.FallTimer = 0f;
        player.Iron = 0;
        player.Gold = 0;
        player.Diamond = 0;
        ClearInventoryOnDeath(player);
        AddText(player.Position + new Vector2(0f, -44f), "坠入虚空", Color.Purple);
    }

    private void ResolveCollisions(Player player)
    {
        foreach (MapPiece piece in QueryPieces(new Rectangle(
            (int)(player.Position.X - Player.Radius * 2f),
            (int)(player.Position.Y - Player.Radius * 2f),
            (int)(Player.Radius * 4f),
            (int)(Player.Radius * 4f))))
        {
            if (!piece.IsSolid || IsWalkableSurface(piece))
            {
                continue;
            }

            Rectangle expanded = new(
                piece.Bounds.X - (int)Player.Radius,
                piece.Bounds.Y - (int)Player.Radius,
                piece.Bounds.Width + (int)Player.Radius * 2,
                piece.Bounds.Height + (int)Player.Radius * 2);

            Point pos = new((int)player.Position.X, (int)player.Position.Y);
            if (!expanded.Contains(pos))
            {
                continue;
            }

            float left = player.Position.X - piece.Bounds.Left;
            float right = piece.Bounds.Right - player.Position.X;
            float top = player.Position.Y - piece.Bounds.Top;
            float bottom = piece.Bounds.Bottom - player.Position.Y;
            float min = Math.Min(Math.Min(left, right), Math.Min(top, bottom));

            if (min == left)
            {
                player.Position.X = piece.Bounds.Left - Player.Radius;
            }
            else if (min == right)
            {
                player.Position.X = piece.Bounds.Right + Player.Radius;
            }
            else if (min == top)
            {
                player.Position.Y = piece.Bounds.Top - Player.Radius;
            }
            else
            {
                player.Position.Y = piece.Bounds.Bottom + Player.Radius;
            }
        }
    }

    private void ToggleDisguise(Player player)
    {
        if (player.DisguiseTeam < 0)
        {
            AddText(player.Position + new Vector2(0f, -38f), "没有伪装", Color.Orange);
            return;
        }

        if (player.CannotHide)
        {
            AddText(player.Position + new Vector2(0f, -38f), "已被标记，无法伪装", Color.OrangeRed);
            return;
        }

        if (player.SpyExposed)
        {
            AddText(player.Position + new Vector2(0f, -38f), "已暴露，需重新购买伪装", Color.OrangeRed);
            return;
        }

        player.SpyExposed = true;
        AddText(
            player.Position + new Vector2(0f, -38f),
            "伪装已关闭",
            Color.Gray);
    }
}
