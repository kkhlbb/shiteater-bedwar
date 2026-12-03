using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed partial class GameWorld
{
    public void ApplyNetworkMapEvent(
        MapEventKind kind,
        MapEventPhase phase,
        float timer,
        float duration,
        Vector2 direction)
    {
        ActiveMapEvent = kind;
        MapEventPhase = phase;
        MapEventTimer = timer;
        MapEventDuration = duration;
        MapEventDirection = direction;
    }

    private void UpdateDrops(float dt)
    {
        ResourceTimer -= dt;
        if (ResourceTimer <= 0f)
        {
            bool tutorial = SessionType == GameSessionType.Tutorial;
            int ironAmount = tutorial ? 5 : 3;
            int goldAmount = tutorial ? 3 : 1;
            ResourceTimer = tutorial ? 1.4f : 2.4f;
            foreach (KeyValuePair<TeamColor, Vector2> entry in BaseGenerators)
            {
                bool anyRecipient = false;
                for (int i = 0; i < Players.Count; i++)
                {
                    Player recipient = Players[i];
                    if (recipient.Alive && Vector2.DistanceSquared(recipient.Position, entry.Value) <= 88f * 88f)
                    {
                        anyRecipient = true;
                        recipient.Iron += ironAmount;
                        recipient.Gold += goldAmount;
                        if (recipient.IsControlled)
                        {
                            AddText(recipient.Position + new Vector2(0f, -36f), "家中资源 +" + ironAmount + "铁 +" + goldAmount + "金", Color.LightCyan);
                        }
                    }
                }

                if (!anyRecipient)
                {
                    SpawnDrop(entry.Value + new Vector2(_random.Next(-18, 19), _random.Next(-18, 19)), ResourceKind.Iron, ironAmount);
                    SpawnDrop(entry.Value + new Vector2(_random.Next(-14, 15), _random.Next(-14, 15)), ResourceKind.Gold, goldAmount);
                }
            }

            if (MidResourcePoints.Count > 0)
            {
                Vector2 diamondPoint = MidResourcePoints[_random.Next(MidResourcePoints.Count)];
                SpawnDrop(diamondPoint + new Vector2(_random.Next(-34, 35), _random.Next(-30, 31)), ResourceKind.Diamond, 1);
                SpawnDrop(diamondPoint + new Vector2(_random.Next(-48, 49), _random.Next(-42, 43)), ResourceKind.Gold, 2);
            }
        }

        for (int i = Drops.Count - 1; i >= 0; i--)
        {
            Drops[i].Life -= dt;
            if (Drops[i].Life <= 0f)
            {
                Drops.RemoveAt(i);
            }
        }

        for (int i = 0; i < Players.Count; i++)
        {
            Player player = Players[i];
            if (player.Alive)
            {
                PickupResources(player, dt);
            }
        }
    }

    private void UpdateNetherMeteors(float dt)
    {
        if (SelectedMapStyle != MapStyle.Nether)
        {
            return;
        }

        _netherMeteorTimer -= dt;
        if (_netherMeteorTimer > 0f)
        {
            return;
        }

        SpawnNetherMeteor();
        _netherMeteorTimer = NextNetherMeteorDelay(false);
    }

    private void ResetMapEventState(MapStyle mapStyle)
    {
        ActiveMapEvent = MapEventKind.None;
        MapEventPhase = MapEventPhase.None;
        MapEventTimer = 0f;
        MapEventDuration = 0f;
        MapEventDirection = Vector2.Zero;
        _mapEventDamageTimer = 0f;
        _mapEventScheduleTimer = mapStyle switch
        {
            MapStyle.Desert => Balance.DesertSandstormFirstDelayMin +
                               _random.NextSingle() *
                               (Balance.DesertSandstormFirstDelayMax - Balance.DesertSandstormFirstDelayMin),
            MapStyle.Frozen => Balance.FrozenColdSnapFirstDelayMin +
                               _random.NextSingle() *
                               (Balance.FrozenColdSnapFirstDelayMax - Balance.FrozenColdSnapFirstDelayMin),
            _ => float.PositiveInfinity
        };
    }

    private void UpdateMapEvents(float dt)
    {
        if (SelectedMapStyle is not (MapStyle.Desert or MapStyle.Frozen))
        {
            return;
        }

        if (MapEventPhase == MapEventPhase.None)
        {
            _mapEventScheduleTimer -= dt;
            if (_mapEventScheduleTimer <= 0f)
            {
                StartMapEventWarning();
            }
            return;
        }

        MapEventTimer -= dt;
        if (MapEventPhase == MapEventPhase.Warning)
        {
            if (MapEventTimer <= 0f)
            {
                MapEventPhase = MapEventPhase.Active;
                MapEventTimer = MapEventDuration;
                _mapEventDamageTimer = 0.5f;
            }
            return;
        }

        ApplyMapEventEffects(dt);
        if (MapEventTimer > 0f)
        {
            return;
        }

        ActiveMapEvent = MapEventKind.None;
        MapEventPhase = MapEventPhase.None;
        MapEventTimer = 0f;
        MapEventDuration = 0f;
        MapEventDirection = Vector2.Zero;
        _mapEventScheduleTimer = SelectedMapStyle == MapStyle.Desert
            ? Balance.DesertSandstormRepeatDelayMin +
              _random.NextSingle() *
              (Balance.DesertSandstormRepeatDelayMax - Balance.DesertSandstormRepeatDelayMin)
            : Balance.FrozenColdSnapRepeatDelayMin +
              _random.NextSingle() *
              (Balance.FrozenColdSnapRepeatDelayMax - Balance.FrozenColdSnapRepeatDelayMin);
    }

    private void StartMapEventWarning()
    {
        if (SelectedMapStyle == MapStyle.Desert)
        {
            float horizontal = _random.Next(2) == 0 ? -1f : 1f;
            MapEventDirection = new Vector2(horizontal, _random.NextSingle() * 0.3f - 0.15f);
            if (MapEventDirection.LengthSquared() > 0.01f)
            {
                MapEventDirection.Normalize();
            }

            ActiveMapEvent = MapEventKind.Sandstorm;
            MapEventDuration = Balance.DesertSandstormDuration;
            MapEventTimer = Balance.DesertSandstormWarningTime;
        }
        else
        {
            ActiveMapEvent = MapEventKind.ColdSnap;
            MapEventDuration = Balance.FrozenColdSnapDuration;
            MapEventTimer = Balance.FrozenColdSnapWarningTime;
        }

        MapEventPhase = MapEventPhase.Warning;
    }

    private void ApplyMapEventEffects(float dt)
    {
        if (ActiveMapEvent == MapEventKind.Sandstorm)
        {
            foreach (Player player in Players.Where(p => p.Alive && !IsInMapEventSafeZone(p)))
            {
                player.Position += MapEventDirection * 36f * dt;
                ResolveCollisions(player);
                player.Position.X = MathHelper.Clamp(player.Position.X, Player.Radius, WorldWidth - Player.Radius);
                player.Position.Y = MathHelper.Clamp(player.Position.Y, Player.Radius, WorldHeight - Player.Radius);
            }
            return;
        }

        if (ActiveMapEvent != MapEventKind.ColdSnap)
        {
            return;
        }

        _mapEventDamageTimer -= dt;
        if (_mapEventDamageTimer > 0f)
        {
            return;
        }

        _mapEventDamageTimer = 0.5f;
        foreach (Player player in Players.Where(p => p.Alive && !IsInMapEventSafeZone(p)))
        {
            DealEnvironmentalDamage(
                player,
                1.5f,
                player.Position + new Vector2(0f, -80f),
                "极寒",
                new Color(115, 205, 255));
        }
    }

    private bool IsInMapEventSafeZone(Player player)
    {
        return Vector2.DistanceSquared(player.Position, BaseSpawns[player.Team]) <=
               Balance.MapEventSafeRadius * Balance.MapEventSafeRadius;
    }

    private float NextNetherMeteorDelay(bool first)
    {
        float minimum = first
            ? Balance.NetherMeteorFirstDelayMin
            : Balance.NetherMeteorRepeatDelayMin;
        float maximum = first
            ? Balance.NetherMeteorFirstDelayMax
            : Balance.NetherMeteorRepeatDelayMax;
        return minimum + _random.NextSingle() * (maximum - minimum);
    }

    private void SpawnNetherMeteor()
    {
        var anchors = BaseSpawns.Values.ToList();
        anchors.Add(new Vector2(1200f, 800f));
        Vector2 anchor = anchors[_random.Next(anchors.Count)];
        Vector2 target = anchor + new Vector2(
            _random.Next(-150, 151),
            _random.Next(-120, 121));
        target.X = MathHelper.Clamp(target.X, 80f, WorldWidth - 80f);
        target.Y = MathHelper.Clamp(target.Y, 80f, WorldHeight - 80f);

        Projectiles.Add(new Projectile
        {
            Position = target,
            Velocity = Vector2.Zero,
            Team = TeamColor.Red,
            Kind = ProjectileKind.Meteor,
            Life = Balance.NetherMeteorWarningTime,
            Fuse = Balance.NetherMeteorWarningTime
        });
        AddText(target + new Vector2(0f, -54f), "陨石预警", new Color(255, 145, 60));
    }

    private void UpdateNetherBlocks(float dt)
    {
        if (SelectedMapStyle != MapStyle.Nether)
        {
            return;
        }

        for (int i = Pieces.Count - 1; i >= 0; i--)
        {
            MapPiece piece = Pieces[i];
            if (!piece.IsPlaced || piece.BurnTimer <= 0f)
            {
                continue;
            }

            piece.BurnTimer -= dt;
            if (piece.BurnTimer <= 5f && _random.NextSingle() < dt * 1.6f)
            {
                Vector2 ember = piece.Center + new Vector2(
                    _random.Next(-piece.Bounds.Width / 2, piece.Bounds.Width / 2 + 1),
                    _random.Next(-piece.Bounds.Height / 2, piece.Bounds.Height / 2 + 1));
                Particles.Add(new Particle
                {
                    Position = ember,
                    Velocity = new Vector2(
                        _random.NextSingle() * 24f - 12f,
                        -26f - _random.NextSingle() * 24f),
                    Color = _random.Next(2) == 0
                        ? new Color(255, 120, 35)
                        : new Color(255, 196, 72),
                    Size = 2f + _random.NextSingle() * 3f,
                    Duration = 0.7f + _random.NextSingle() * 0.45f
                });
            }

            if (piece.BurnTimer > 0f)
            {
                continue;
            }

            Vector2 position = piece.Center;
            RemoveMapPiece(piece);
            PlacedBlockRevision++;
            for (int particleIndex = 0; particleIndex < 9; particleIndex++)
            {
                Vector2 direction = new(
                    _random.NextSingle() * 2f - 1f,
                    -0.35f - _random.NextSingle() * 0.9f);
                if (direction.LengthSquared() > 0.01f)
                {
                    direction.Normalize();
                }

                Particles.Add(new Particle
                {
                    Position = position + new Vector2(
                        _random.Next(-14, 15),
                        _random.Next(-14, 15)),
                    Velocity = direction * (35f + _random.NextSingle() * 70f),
                    Color = particleIndex % 3 == 0
                        ? new Color(90, 82, 78)
                        : new Color(255, 112, 32),
                    Size = 3f + _random.NextSingle() * 5f,
                    Duration = 0.8f + _random.NextSingle() * 0.6f
                });
            }

            AddText(position + new Vector2(0f, -30f), "方块烧毁", new Color(255, 155, 70));
        }
    }

    private void SpawnDrop(Vector2 position, ResourceKind kind, int amount)
    {
        Drops.Add(new ResourceDrop
        {
            Position = position,
            Kind = kind,
            Amount = amount
        });
    }

    private void PickupResources(Player player, float dt)
    {
        if (!player.Alive)
        {
            return;
        }

        for (int i = Drops.Count - 1; i >= 0; i--)
        {
            if (Vector2.DistanceSquared(Drops[i].Position, player.Position) <= 34f * 34f)
            {
                switch (Drops[i].Kind)
                {
                    case ResourceKind.Iron:
                        player.Iron += Drops[i].Amount;
                        break;
                    case ResourceKind.Gold:
                        player.Gold += Drops[i].Amount;
                        break;
                    case ResourceKind.Diamond:
                        player.Diamond += Drops[i].Amount;
                        break;
                }

                Drops.RemoveAt(i);
            }
        }
    }

    private void UpdateParticles(float dt)
    {
        for (int i = Particles.Count - 1; i >= 0; i--)
        {
            Particle particle = Particles[i];
            particle.Age += dt;
            particle.Position += particle.Velocity * dt;
            particle.Velocity *= Math.Max(0f, 1f - dt * 2.2f);
            if (particle.Age >= particle.Duration)
            {
                Particles.RemoveAt(i);
            }
        }
    }

    private void UpdateKillFeed(float dt)
    {
        for (int i = KillFeed.Count - 1; i >= 0; i--)
        {
            KillFeed[i].Age += dt;
            if (KillFeed[i].Age >= KillFeed[i].Duration)
            {
                KillFeed.RemoveAt(i);
            }
        }
    }

    private void AddKillFeed(string killerName, string targetName, Color killerColor, Color targetColor)
    {
        KillFeed.Add(new KillFeedEntry
        {
            KillerName = killerName,
            TargetName = targetName,
            KillerColor = killerColor,
            TargetColor = targetColor
        });
        if (KillFeed.Count > 5)
        {
            KillFeed.RemoveAt(0);
        }
    }

    private void ExplodeNetherMeteor(Vector2 position)
    {
        float radius = Balance.NetherMeteorRadius;
        foreach (Player player in Players)
        {
            if (!player.Alive || player.GodMode)
            {
                continue;
            }

            if (Vector2.DistanceSquared(player.Position, position) > radius * radius)
            {
                continue;
            }

            DealEnvironmentalDamage(
                player,
                Balance.NetherMeteorDamage,
                position,
                "陨石",
                new Color(255, 122, 40));
            Vector2 knockback = player.Position - position;
            if (knockback.LengthSquared() < 0.01f)
            {
                knockback = new Vector2(0f, -1f);
            }

            knockback.Normalize();
            player.Position += knockback * 90f;
            ResolveCollisions(player);
            player.Position.X = MathHelper.Clamp(player.Position.X, Player.Radius, WorldWidth - Player.Radius);
            player.Position.Y = MathHelper.Clamp(player.Position.Y, Player.Radius, WorldHeight - Player.Radius);
        }

        bool removedBlock = false;
        for (int i = Pieces.Count - 1; i >= 0; i--)
        {
            MapPiece piece = Pieces[i];
            if (piece.IsPlaced && Vector2.DistanceSquared(piece.Center, position) <= radius * radius)
            {
                RemoveMapPiece(piece);
                removedBlock = true;
            }
        }

        if (removedBlock)
        {
            PlacedBlockRevision++;
        }

        SpawnExplosionParticles(position, radius, new Color(255, 92, 24));
        for (int i = 0; i < 24; i++)
        {
            Vector2 direction = new(
                _random.NextSingle() * 2f - 1f,
                -0.2f - _random.NextSingle() * 1.1f);
            direction.Normalize();
            Particles.Add(new Particle
            {
                Position = position + new Vector2(
                    _random.Next(-28, 29),
                    _random.Next(-28, 29)),
                Velocity = direction * (70f + _random.NextSingle() * 130f),
                Color = i % 4 == 0
                    ? new Color(85, 78, 72)
                    : new Color(255, 115, 28),
                Size = 4f + _random.NextSingle() * 7f,
                Duration = 0.9f + _random.NextSingle() * 0.8f
            });
        }

        AddText(position + new Vector2(0f, -64f), "陨石坠落！", new Color(255, 132, 48));
    }

    private void SpawnExplosionParticles(Vector2 position, float radius, Color color)
    {
        for (int i = 0; i < 36; i++)
        {
            float angle = _random.NextSingle() * MathF.PI * 2f;
            float speed = 80f + _random.NextSingle() * radius * 1.3f;
            Vector2 direction = new(MathF.Cos(angle), MathF.Sin(angle));
            Color particleColor = _random.Next(3) switch
            {
                0 => color,
                1 => Color.White,
                _ => new Color(255, 220, 80)
            };
            Particles.Add(new Particle
            {
                Position = position,
                Velocity = direction * speed,
                Color = particleColor,
                Size = 6f + _random.NextSingle() * 9f,
                Duration = 0.85f
            });
        }
    }

    private void SpawnDamageParticles(Vector2 targetPosition, Vector2 attackerPosition, float damage)
    {
        int count = Math.Min(10, 4 + (int)(damage / 4f));
        Vector2 baseDirection = targetPosition - attackerPosition;
        if (baseDirection.LengthSquared() < 0.01f)
        {
            baseDirection = new Vector2(1f, 0f);
        }
        baseDirection.Normalize();

        for (int i = 0; i < count; i++)
        {
            float angleOffset = (_random.NextSingle() - 0.5f) * 1.6f;
            float speed = 60f + _random.NextSingle() * 110f;
            Vector2 direction = Vector2.Transform(
                baseDirection,
                Microsoft.Xna.Framework.Matrix.CreateRotationZ(angleOffset));
            Color color = _random.Next(3) switch
            {
                0 => new Color(255, 70, 70),
                1 => new Color(255, 160, 60),
                _ => Color.White
            };
            Particles.Add(new Particle
            {
                Position = targetPosition + new Vector2(_random.Next(-8, 9), _random.Next(-8, 9)),
                Velocity = direction * speed,
                Color = color,
                Size = 2.5f + _random.NextSingle() * 3f
            });
        }
    }

    private void UpdateFloatingTexts(float dt)
    {
        if (_textLimitTimer > 0f)
        {
            _textLimitTimer -= dt;
        }
        else
        {
            _textCountInWindow = 0;
        }

        if (AnnouncementTimer > 0f)
        {
            AnnouncementTimer -= dt;
        }

        for (int i = Texts.Count - 1; i >= 0; i--)
        {
            Texts[i].Age += dt;
            Texts[i].Position.Y -= 18f * dt;
            if (Texts[i].Age >= Texts[i].Duration)
            {
                Texts.RemoveAt(i);
            }
        }
    }

    private void StartFinalBattle()
    {
        if (FinalBattleStarted)
        {
            return;
        }

        FinalBattleStarted = true;
        foreach (TeamColor team in TeamPalette.All)
        {
            if (IsBedAlive(team))
            {
                Beds[team] = false;
                BedHealth[team] = 0f;
                AddText(BaseSpawns[team] + new Vector2(0f, -80f), TeamPalette.Name(team) + "的床被最终决战摧毁", new Color(255, 120, 120));
            }
        }
        Announcement = "最终决战！所有剩余床已摧毁";
        AnnouncementTimer = 5f;
    }

    private void AddText(Vector2 position, string text, Color color)
    {
        if (_textLimitTimer > 0f && _textCountInWindow >= 32)
        {
            return;
        }

        if (_textLimitTimer <= 0f)
        {
            _textLimitTimer = 1f;
            _textCountInWindow = 0;
        }
        _textCountInWindow++;

        Texts.Add(new FloatingText
        {
            Position = position,
            Text = text,
            Color = color
        });
    }
}
