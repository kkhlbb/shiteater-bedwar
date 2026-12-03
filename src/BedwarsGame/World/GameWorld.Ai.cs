using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed partial class GameWorld
{
    private void UpdateAi(float dt)
    {
        for (int i = 0; i < Players.Count; i++)
        {
            Player bot = Players[i];
            if (!bot.IsBot || !bot.Alive)
            {
                continue;
            }

            Vector2 goal = GetAiGoal(bot);
            Vector2 direction = goal - bot.Position;
            if (direction.LengthSquared() < 4f)
            {
                direction = Vector2.Zero;
            }
            else
            {
                direction.Normalize();
            }

            if (direction != Vector2.Zero)
            {
                bot.Facing = direction;
            }

            TryAiBuildBridge(bot, goal);
            MovePlayer(bot, direction, GetMovementSpeed(bot), dt);

            if (bot.AttackCooldown <= 0f)
            {
                TryBotAttack(bot);
            }
            TryAiUseCombatItems(bot);

            RegenerateNearBase(bot, dt);
            PickupResources(bot, dt);
            TryAiBuyBlocks(bot);
            TryAiBuyBeaconKits(bot);
            TryAiBuyConsumables(bot);
            TryAiBuyCombatItems(bot);
            TryAiBuyGear(bot);
            TryAiBuyDisguise(bot);
            TryAiBuyDetector(bot);
            TryAiBeaconMission(bot, dt);
            TryAiBeaconOperations(bot);
            TryAiManageWarehouse(bot);

            if (bot.Health < bot.MaxHealth * 0.5f && bot.GoldenApples > 0)
            {
                TryUseGoldenApple(bot);
            }
        }
    }

    private void TryAiBuyBlocks(Player bot)
    {
        if (!bot.Alive || bot.Blocks >= Balance.BlocksPerPack || bot.Iron < Balance.IronCostPerBlockPack)
        {
            return;
        }

        if (Vector2.DistanceSquared(bot.Position, BaseShops[bot.Team]) > Balance.ShopRadius * Balance.ShopRadius)
        {
            return;
        }

        bot.Iron -= Balance.IronCostPerBlockPack;
        bot.Blocks += Balance.BlocksPerPack;
        AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了方块 +" + Balance.BlocksPerPack, Color.LightCyan);
    }

    private void TryAiBuyBeaconKits(Player bot)
    {
        if (!bot.Alive || bot.BeaconKits >= 2 || bot.Iron < Balance.IronCostPerBeaconKit)
        {
            return;
        }

        if (Vector2.DistanceSquared(bot.Position, BaseShops[bot.Team]) > Balance.ShopRadius * Balance.ShopRadius)
        {
            return;
        }

        bot.Iron -= Balance.IronCostPerBeaconKit;
        bot.BeaconKits++;
        AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了信标工具包 +1", Color.LightCyan);
    }

    private void TryAiBuyConsumables(Player bot)
    {
        if (!bot.Alive || Vector2.DistanceSquared(bot.Position, BaseShops[bot.Team]) > Balance.ShopRadius * Balance.ShopRadius)
        {
            return;
        }

        if (bot.MaxHealthUpgrades < Player.MaxHealthUpgradeLimit && bot.Diamond >= Balance.DiamondCostPerHealthUpgrade)
        {
            bot.Diamond -= Balance.DiamondCostPerHealthUpgrade;
            bot.MaxHealth += Balance.MaxHealthPerUpgrade;
            bot.Health = bot.MaxHealth;
            bot.MaxHealthUpgrades++;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了生命上限 +" + Balance.MaxHealthPerUpgrade, new Color(255, 120, 180));
            return;
        }

        if (bot.SpeedBoostTimer <= 0f && bot.Gold >= Balance.GoldCostSpeedPotion)
        {
            bot.Gold -= Balance.GoldCostSpeedPotion;
            bot.SpeedBoostTimer = Balance.SpeedPotionDuration;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 使用了速度药水", Color.LightCyan);
            return;
        }

        if (bot.GoldenApples < 3 && bot.Gold >= Balance.GoldCostGoldenApple)
        {
            bot.Gold -= Balance.GoldCostGoldenApple;
            bot.GoldenApples++;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了金苹果 +1", Color.White);
        }
    }

    private void TryAiBuyCombatItems(Player bot)
    {
        if (!bot.Alive || Vector2.DistanceSquared(bot.Position, BaseShops[bot.Team]) > Balance.ShopRadius * Balance.ShopRadius)
        {
            return;
        }

        if (!bot.HasBow && bot.Iron >= Balance.IronCostBow)
        {
            bot.Iron -= Balance.IronCostBow;
            bot.HasBow = true;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了弓", Color.White);
            return;
        }

        if (bot.Arrows < Balance.ArrowsPerPack && bot.Iron >= Balance.IronCostPerArrowPack)
        {
            bot.Iron -= Balance.IronCostPerArrowPack;
            bot.Arrows += Balance.ArrowsPerPack;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了箭矢 +" + Balance.ArrowsPerPack, Color.White);
            return;
        }

        if (bot.Tnt < 2 && bot.Gold >= Balance.GoldCostTnt)
        {
            bot.Gold -= Balance.GoldCostTnt;
            bot.Tnt += 1;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了 TNT +1", Color.OrangeRed);
            return;
        }

        if (bot.Fireballs < Balance.FireballsPerPack && bot.Gold >= Balance.GoldCostPerFireballPack)
        {
            bot.Gold -= Balance.GoldCostPerFireballPack;
            bot.Fireballs += Balance.FireballsPerPack;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了烈焰弹 +" + Balance.FireballsPerPack, Color.Orange);
        }
    }

    private void TryAiUseCombatItems(Player bot)
    {
        if (!bot.Alive || bot.RangedCooldown > 0f)
        {
            return;
        }

        Player? enemy = FindNearestEnemy(bot, 300f);
        if (enemy == null)
        {
            return;
        }

        float distance = Vector2.Distance(bot.Position, enemy.Position);
        Vector2 direction = enemy.Position - bot.Position;
        if (direction.LengthSquared() > 0.01f)
        {
            direction.Normalize();
        }

        if (bot.Fireballs > 0 && distance < 240f)
        {
            bot.Fireballs--;
            bot.RangedCooldown = 1.5f;
            SpawnFireball(bot, direction);
            return;
        }

        if (bot.HasBow && bot.Arrows > 0 && distance < 340f)
        {
            bot.Arrows--;
            bot.RangedCooldown = 0.8f;
            SpawnArrow(bot, direction);
            return;
        }

        if (bot.Tnt > 0 && distance < 100f)
        {
            bot.Tnt--;
            bot.RangedCooldown = 2f;
            SpawnTnt(bot, enemy.Position);
        }
    }

    private void TryAiBuyGear(Player bot)
    {
        if (!bot.Alive || Time < 20f || !IsNearAiShop(bot) || bot.AiShopCooldown > 0f)
        {
            return;
        }

        bool bought = false;
        if (bot.SwordLevel == 0 && bot.Iron >= Balance.IronCostSword1)
        {
            BuySwordUpgrade(bot, 1, Balance.IronCostSword1, ResourceKind.Iron);
            bought = true;
        }
        else if (!bot.HasScissors && bot.Iron >= Balance.IronCostScissors)
        {
            bot.Iron -= Balance.IronCostScissors;
            bot.HasScissors = true;
            AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了剪刀", Color.LightGray);
            bought = true;
        }
        else if (bot.ArmorLevel == 0 && bot.Gold >= Balance.GoldCostArmor1)
        {
            BuyArmorUpgrade(bot, 1, Balance.GoldCostArmor1, ResourceKind.Gold);
            bought = true;
        }
        else if (bot.SwordLevel == 1 && bot.Gold >= Balance.GoldCostSword2)
        {
            BuySwordUpgrade(bot, 2, Balance.GoldCostSword2, ResourceKind.Gold);
            bought = true;
        }
        else if (bot.ArmorLevel == 1 && bot.Diamond >= Balance.DiamondCostArmor2)
        {
            BuyArmorUpgrade(bot, 2, Balance.DiamondCostArmor2, ResourceKind.Diamond);
            bought = true;
        }
        else if (bot.SwordLevel == 2 && bot.Diamond >= Balance.DiamondCostSword3)
        {
            BuySwordUpgrade(bot, 3, Balance.DiamondCostSword3, ResourceKind.Diamond);
            bought = true;
        }

        if (bought)
        {
            bot.AiShopCooldown = Balance.AiShopCooldown;
        }
        else if (Time > 20f)
        {
            bot.AiShopCooldown = Balance.AiShopIdleCooldown;
        }
    }

    private void TryAiBuyDisguise(Player bot)
    {
        if (!bot.IsSpy || !bot.Alive || bot.DisguiseTeam >= 0 || bot.CannotHide || bot.Gold < Balance.GoldCostPerDisguise || Time < 25f)
        {
            return;
        }

        if (Vector2.DistanceSquared(bot.Position, BaseShops[bot.Team]) > Balance.ShopRadius * Balance.ShopRadius)
        {
            return;
        }

        List<TeamColor> targets = TeamPalette.All.Where(t => t != bot.Team).ToList();
        TeamColor disguise = targets[_random.Next(targets.Count)];
        bot.Gold -= Balance.GoldCostPerDisguise;
        bot.SetDisguise(disguise);
        AddText(bot.Position + new Vector2(0f, -42f), "AI 已伪装成" + TeamPalette.Name(disguise), TeamPalette.Color(disguise));
    }

    private void TryAiBuyDetector(Player bot)
    {
        if (!bot.Alive || bot.SpyDetectorUses > 0 || bot.Gold < Balance.GoldCostPerDetectorPack || Time < 25f)
        {
            return;
        }

        if (Vector2.DistanceSquared(bot.Position, BaseShops[bot.Team]) > Balance.ShopRadius * Balance.ShopRadius)
        {
            return;
        }

        bot.Gold -= Balance.GoldCostPerDetectorPack;
        bot.SpyDetectorUses += Balance.DetectorUsesPerPack;
        AddText(bot.Position + new Vector2(0f, -38f), "AI 购买了间谍识破器 +" + Balance.DetectorUsesPerPack, Color.Orange);
    }

    private void TryAiBeaconOperations(Player bot)
    {
        if (!bot.Alive)
        {
            return;
        }

        Beacon? own = null;
        float ownBestDistSq = float.MaxValue;
        for (int i = 0; i < Beacons.Count; i++)
        {
            Beacon b = Beacons[i];
            if (b.Team == bot.Team && b.Active && !b.Disrupted)
            {
                float dSq = Vector2.DistanceSquared(b.Position, bot.Position);
                if (dSq < ownBestDistSq)
                {
                    ownBestDistSq = dSq;
                    own = b;
                }
            }
        }

        if (own != null && bot.RespawnBeaconId != own.Id &&
            ownBestDistSq <= 80f * 80f)
        {
            bot.RespawnBeaconId = own.Id;
            AddText(bot.Position + new Vector2(0f, -42f), "AI 设置了重生点", TeamPalette.Color(bot.Team));
            return;
        }

        if (Time > 30f && bot.BeaconKits > 0)
        {
            Beacon? enemy = null;
            float enemyBestDistSq = float.MaxValue;
            for (int i = 0; i < Beacons.Count; i++)
            {
                Beacon b = Beacons[i];
                if (b.Team != bot.Team)
                {
                    float dSq = Vector2.DistanceSquared(b.Position, bot.Position);
                    if (dSq < enemyBestDistSq)
                    {
                        enemyBestDistSq = dSq;
                        enemy = b;
                    }
                }
            }

            if (enemy != null && enemyBestDistSq <= 80f * 80f)
            {
                if (_random.NextDouble() < 0.5)
                {
                    enemy.Take(bot.Team);
                    AddText(enemy.Position + new Vector2(0f, -46f), "AI 抢走了敌方信标", TeamPalette.Color(bot.Team));
                }
                else
                {
                    enemy.Disrupted = true;
                    enemy.DisruptedBy = bot.Team;
                    enemy.DisruptTimer = 10f;
                    AddText(enemy.Position + new Vector2(0f, -46f), "AI 干扰了敌方信标", new Color(200, 200, 255));
                }

                bot.BeaconKits--;
                return;
            }
        }

        if (Time > 40f && bot.TeleportCooldown <= 0f &&
            Vector2.DistanceSquared(bot.Position, BaseTeleporters[bot.Team]) <= Balance.WarehouseRadius * Balance.WarehouseRadius)
        {
            List<Beacon> usable = GetUsableTeleportBeacons(bot);
            if (usable.Count > 0)
            {
                Beacon target = usable[_random.Next(usable.Count)];
                bot.Position = target.Position;
                bot.TeleportCooldown = 6f;
                AddText(bot.Position + new Vector2(0f, -40f), "AI 使用了基地传送器", Color.MediumPurple);
            }
        }
    }

    private void TryAiBeaconMission(Player bot, float dt)
    {
        if (!bot.IsBeaconPlanter || !bot.Alive || bot.BeaconKits <= 0 || Time < 20f)
        {
            return;
        }

        if (bot.Blocks < 32)
        {
            return;
        }

        bot.RallyCooldown -= dt;
        if (bot.RallyCooldown > 0f)
        {
            return;
        }

        if (!bot.BeaconTarget.HasValue)
        {
            bot.BeaconTarget = ChooseAiBeaconTarget(bot);
            if (bot.BeaconTarget.HasValue)
            {
                AddText(bot.Position + new Vector2(0f, -42f), "AI 正在前往信标点", TeamPalette.Color(bot.Team));
            }
            return;
        }

        Vector2 target = bot.BeaconTarget.Value;
        if (Vector2.DistanceSquared(bot.Position, target) <= 80f * 80f)
        {
            DeployBeacon(bot);
            bot.BeaconTarget = null;
            bot.RallyCooldown = Balance.RallyCooldown;
        }
    }

    private Vector2? ChooseAiBeaconTarget(Player bot)
    {
        var candidates = new List<Vector2> { new(1200f, 800f) };
        foreach (TeamColor team in TeamPalette.All)
        {
            if (team != bot.Team)
            {
                candidates.Add(BaseSpawns[team] + new Vector2(0f, -20f));
            }
        }

        foreach (Vector2 candidate in candidates.OrderBy(_ => _random.Next()))
        {
            if (!Beacons.Any(b => b.Team == bot.Team && Vector2.DistanceSquared(b.Position, candidate) <= 260f * 260f))
            {
                return candidate;
            }
        }

        return null;
    }

    private Vector2 GetAiGoal(Player bot)
    {
        if (FinalBattleStarted)
        {
            Player? finalTarget = null;
            float finalBestDistSq = float.MaxValue;
            for (int i = 0; i < Players.Count; i++)
            {
                Player p = Players[i];
                if (p != bot && p.Alive && p.Team != bot.Team)
                {
                    float dSq = Vector2.DistanceSquared(p.Position, bot.Position);
                    if (dSq < finalBestDistSq)
                    {
                        finalBestDistSq = dSq;
                        finalTarget = p;
                    }
                }
            }
            if (finalTarget != null)
            {
                return finalTarget.Position;
            }

            TeamColor? nearestTeam = null;
            float nearestTeamDistSq = float.MaxValue;
            for (int i = 0; i < TeamPalette.All.Length; i++)
            {
                TeamColor t = TeamPalette.All[i];
                if (t == bot.Team)
                {
                    continue;
                }

                float dSq = Vector2.DistanceSquared(bot.Position, BaseSpawns[t]);
                if (dSq < nearestTeamDistSq)
                {
                    nearestTeamDistSq = dSq;
                    nearestTeam = t;
                }
            }
            if (nearestTeam.HasValue)
            {
                Vector2 basePosition = BaseSpawns[nearestTeam.Value];
                if (nearestTeamDistSq <= 110f * 110f)
                {
                    return basePosition + new Vector2(_random.Next(-170, 171), _random.Next(-170, 171));
                }
                return basePosition;
            }
        }

        if (!bot.IsGuard && bot.Blocks < 32)
        {
            return GetEconomyOrHomeGoal(bot);
        }

        if (bot.IsGuard)
        {
            Player? intruder = FindNearestEnemy(bot, 300f);
            if (intruder != null)
            {
                return intruder.Position;
            }

            if (bot.Blocks < 32)
            {
                return GetEconomyOrHomeGoal(bot);
            }

            if (Time >= 20f && (bot.SwordLevel < 3 || bot.ArmorLevel < 2) && HasWarehouseResources(bot) &&
                bot.AiWarehouseCooldown <= 0f && TeamWarehouseCooldowns[bot.Team] <= 0f)
            {
                return BaseWarehouses[bot.Team];
            }

            if (Time >= 20f && NeedsGear(bot) && CanAffordNextGearUpgrade(bot) &&
                bot.AiShopCooldown <= 0f)
            {
                return GetNearestAiShop(bot);
            }

            if (HasEnoughToDeposit(bot))
            {
                return BaseWarehouses[bot.Team];
            }

            if (bot.Iron < 12 || bot.Gold < 8 || bot.Diamond < 2)
            {
                return BaseGenerators[bot.Team];
            }

            return BaseSpawns[bot.Team];
        }

        if (bot.IsResourceCollector)
        {
            if (bot.Blocks < 32)
            {
                return GetEconomyOrHomeGoal(bot);
            }

            Player? homeIntruder = FindNearestEnemy(bot, 260f);
            if (homeIntruder != null && IsInEnemyBase(homeIntruder.Position, bot.Team))
            {
                return homeIntruder.Position;
            }

            Beacon? rallyBeacon = null;
            for (int i = 0; i < Beacons.Count; i++)
            {
                Beacon b = Beacons[i];
                if (b.Team != bot.Team || !b.Active || b.Disrupted)
                {
                    continue;
                }

                bool inEnemyBase = false;
                for (int j = 0; j < TeamPalette.All.Length; j++)
                {
                    TeamColor enemyTeam = TeamPalette.All[j];
                    if (enemyTeam != bot.Team && IsInEnemyBase(b.Position, enemyTeam))
                    {
                        inEnemyBase = true;
                        break;
                    }
                }

                if (inEnemyBase)
                {
                    rallyBeacon = b;
                    break;
                }
            }
            if (rallyBeacon != null)
            {
                return rallyBeacon.Position;
            }

            if (ShouldReturnToWarehouse(bot) && bot.AiWarehouseCooldown <= 0f &&
                TeamWarehouseCooldowns[bot.Team] <= 0f)
            {
                return BaseWarehouses[bot.Team];
            }

            if (Time >= 20f)
            {
                Vector2 midCenter = new Vector2(1200f, 800f);
                float midZoneRadiusSq = Balance.MidZoneRadius * Balance.MidZoneRadius;
                ResourceDrop? midDrop = null;
                float midDropBestDistSq = float.MaxValue;
                for (int i = 0; i < Drops.Count; i++)
                {
                    ResourceDrop d = Drops[i];
                    if (Vector2.DistanceSquared(d.Position, midCenter) <= midZoneRadiusSq)
                    {
                        float dSq = Vector2.DistanceSquared(d.Position, bot.Position);
                        if (dSq < midDropBestDistSq)
                        {
                            midDropBestDistSq = dSq;
                            midDrop = d;
                        }
                    }
                }
                if (midDrop != null)
                {
                    return midDrop.Position;
                }
                if (MidResourcePoints.Count > 0)
                {
                    Vector2 bestSpot = MidResourcePoints[0];
                    float bestSpotDistSq = Vector2.DistanceSquared(bestSpot, bot.Position);
                    for (int i = 1; i < MidResourcePoints.Count; i++)
                    {
                        float dSq = Vector2.DistanceSquared(MidResourcePoints[i], bot.Position);
                        if (dSq < bestSpotDistSq)
                        {
                            bestSpotDistSq = dSq;
                            bestSpot = MidResourcePoints[i];
                        }
                    }
                    return bestSpot;
                }
                return midCenter;
            }

            return GetEconomyOrHomeGoal(bot);
        }

        if (bot.Blocks < 32)
        {
            return GetEconomyOrHomeGoal(bot);
        }

        if (HasEnoughToDeposit(bot) && bot.AiWarehouseCooldown <= 0f &&
            TeamWarehouseCooldowns[bot.Team] <= 0f)
        {
            if (NeedsGear(bot) && CanAffordNextGearUpgrade(bot) &&
                bot.AiShopCooldown <= 0f)
            {
                return GetNearestAiShop(bot);
            }
            return BaseWarehouses[bot.Team];
        }

        if (Time < 20f)
        {
            Player? homeThreat = FindNearestEnemy(bot, 220f);
            if (homeThreat != null && IsInEnemyBase(homeThreat.Position, bot.Team))
            {
                return homeThreat.Position;
            }

            return GetEconomyOrHomeGoal(bot);
        }

        if (bot.IsSpy && bot.IsDisguised)
        {
            TeamColor disguiseTeam = (TeamColor)bot.DisguiseTeam;
            if (IsBedAlive(disguiseTeam))
            {
                return BaseSpawns[disguiseTeam] + new Vector2(0f, -30f);
            }
        }

        if (bot.BeaconTarget.HasValue)
        {
            return bot.BeaconTarget.Value;
        }

        Player? enemy = FindNearestEnemy(bot, 260f);
        if (enemy != null && Vector2.DistanceSquared(bot.Position, enemy.Position) < 260f * 260f)
        {
            return enemy.Position;
        }

        TeamColor? bedTeam = FindNearestEnemyBedTeam(bot);
        if (bedTeam.HasValue)
        {
            return BaseSpawns[bedTeam.Value] + new Vector2(0f, -30f);
        }

        ResourceDrop? drop = FindNearestDrop(bot.Position, 220f);
        if (drop != null)
        {
            return drop.Position;
        }

        if (bot.Health < 35f && IsBedAlive(bot.Team))
        {
            return BaseSpawns[bot.Team];
        }

        Vector2 wander = BaseGenerators[bot.Team];
        if (_random.NextSingle() < 0.012f)
        {
            wander = new Vector2(_random.Next(200, WorldWidth - 200), _random.Next(200, WorldHeight - 200));
        }

        return wander;
    }

    private ResourceDrop? FindNearestDrop(Vector2 origin, float maxRadius)
    {
        ResourceDrop? best = null;
        float bestDistSq = maxRadius * maxRadius;
        for (int i = 0; i < Drops.Count; i++)
        {
            ResourceDrop d = Drops[i];
            float dSq = Vector2.DistanceSquared(d.Position, origin);
            if (dSq <= bestDistSq)
            {
                bestDistSq = dSq;
                best = d;
            }
        }

        return best;
    }

    private Vector2 GetEconomyOrHomeGoal(Player bot)
    {
        if (bot.Blocks < Balance.BlocksPerPack)
        {
            if (bot.Iron >= Balance.IronCostPerBlockPack)
            {
                return BaseShops[bot.Team];
            }

            ResourceDrop? ironDrop = FindNearestDrop(bot.Position, 220f);
            if (ironDrop != null)
            {
                return ironDrop.Position;
            }

            return BaseGenerators[bot.Team];
        }

        if (Time >= 20f && NeedsGear(bot) && CanAffordNextGearUpgrade(bot))
        {
            return GetNearestAiShop(bot);
        }

        return BaseSpawns[bot.Team];
    }

    private bool HasEnoughToDeposit(Player bot)
    {
        return bot.Iron > Balance.DepositIronThreshold ||
               bot.Gold > Balance.DepositGoldThreshold ||
               bot.Diamond > Balance.DepositDiamondThreshold;
    }

    private bool ShouldReturnToWarehouse(Player bot)
    {
        if (!bot.IsResourceCollector)
        {
            return HasEnoughToDeposit(bot);
        }

        return bot.Iron >= Balance.CollectorDepositIronThreshold ||
               bot.Gold >= Balance.CollectorDepositGoldThreshold ||
               bot.Diamond >= Balance.CollectorDepositDiamondThreshold;
    }

    private bool CanAffordNextGearUpgrade(Player bot)
    {
        return (bot.SwordLevel == 0 && bot.Iron >= 10) ||
               (!bot.HasScissors && bot.Iron >= 10) ||
               (bot.ArmorLevel == 0 && bot.Gold >= 20) ||
               (bot.SwordLevel == 1 && bot.Gold >= 15) ||
               (bot.ArmorLevel == 1 && bot.Diamond >= 20) ||
               (bot.SwordLevel == 2 && bot.Diamond >= 10);
    }

    private bool NeedsGear(Player bot)
    {
        return bot.SwordLevel < 3 || bot.ArmorLevel < 2 || !bot.HasScissors;
    }

    private bool HasWarehouseResources(Player bot)
    {
        return TeamIronStorage[bot.Team] > 0 || TeamGoldStorage[bot.Team] > 0 || TeamDiamondStorage[bot.Team] > 0;
    }

    private bool IsNearAiShop(Player bot)
    {
        foreach (TeamColor team in TeamPalette.All)
        {
            if (team != bot.Team && !IsTeamEliminated(team))
            {
                continue;
            }

            if (Vector2.DistanceSquared(bot.Position, BaseShops[team]) <= Balance.ShopRadius * Balance.ShopRadius)
            {
                return true;
            }
        }

        return false;
    }

    private Vector2 GetNearestAiShop(Player bot)
    {
        Vector2 best = BaseShops[bot.Team];
        float bestDistance = float.MaxValue;
        foreach (TeamColor team in TeamPalette.All)
        {
            if (team != bot.Team && !IsTeamEliminated(team))
            {
                continue;
            }

            float distance = Vector2.DistanceSquared(bot.Position, BaseShops[team]);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = BaseShops[team];
            }
        }

        return best;
    }

    private Player? FindNearestEnemy(Player from, float radius)
    {
        Player? result = null;
        float best = radius * radius;
        foreach (Player other in Players)
        {
            if (other == from || !other.Alive || other.Team == from.Team)
            {
                continue;
            }

            float d = Vector2.DistanceSquared(from.Position, other.Position);
            if (d < best)
            {
                best = d;
                result = other;
            }
        }

        return result;
    }

    private TeamColor? FindNearestEnemyBedTeam(Player from)
    {
        TeamColor? result = null;
        float best = float.MaxValue;
        foreach (TeamColor team in TeamPalette.All)
        {
            if (team == from.Team || !IsBedAlive(team))
            {
                continue;
            }

            Vector2 pos = BaseSpawns[team];
            float d = Vector2.DistanceSquared(from.Position, pos);
            if (d < best)
            {
                best = d;
                result = team;
            }
        }

        return result;
    }

    private void TryBotAttack(Player bot)
    {
        float attackRangeSq = AttackRange * AttackRange;
        if (bot.SpyDetectorUses > 0)
        {
            Player? disguisedEnemy = null;
            float disguisedBestDistSq = attackRangeSq;
            for (int i = 0; i < Players.Count; i++)
            {
                Player p = Players[i];
                if (p != bot && p.Alive && p.DisplayTeam == bot.Team && p.IsDisguised && (TeamColor)p.DisguiseTeam == bot.Team)
                {
                    float dSq = Vector2.DistanceSquared(p.Position, bot.Position);
                    if (dSq <= disguisedBestDistSq)
                    {
                        disguisedBestDistSq = dSq;
                        disguisedEnemy = p;
                    }
                }
            }

            if (disguisedEnemy != null)
            {
                TryUseSpyDetector(bot);
                return;
            }
        }

        Player? target = null;
        float targetBestDistSq = attackRangeSq;
        for (int i = 0; i < Players.Count; i++)
        {
            Player p = Players[i];
            if (p != bot && p.Alive && p.Team != bot.Team)
            {
                float dSq = Vector2.DistanceSquared(p.Position, bot.Position);
                if (dSq <= targetBestDistSq)
                {
                    targetBestDistSq = dSq;
                    target = p;
                }
            }
        }

        if (target != null)
        {
            AttackTarget(bot, target);
            return;
        }

        TryAttackBed(bot);
        if (bot.CurrentItem == ItemType.Scissors && bot.HasScissors &&
            CountNearbyPlacedBlocks(bot.Position, 90f) > 8)
        {
            TryBreakBlock(bot);
        }
    }

    private void TryAiBuildBridge(Player bot, Vector2 goal)
    {
        if (!bot.Alive || bot.Blocks <= 0 || bot.BuildCooldown > 0f)
        {
            return;
        }

        Vector2 direction = goal - bot.Position;
        if (direction.LengthSquared() < 70f * 70f)
        {
            return;
        }

        direction.Normalize();
        bot.Facing = direction;
        Vector2 step = GetAdjacentBuildTarget(bot);
        if (IsSafePosition(step))
        {
            return;
        }

        if (PlaceBlockAt(step, bot.Team))
        {
            bot.Blocks--;
            bot.BuildCooldown = Balance.BotBuildCooldown;
        }
    }

    private void TryAiDepositResources(Player bot)
    {
        if (!bot.Alive || Vector2.DistanceSquared(bot.Position, BaseWarehouses[bot.Team]) > Balance.WarehouseRadius * Balance.WarehouseRadius)
        {
            return;
        }

        if (bot.Iron <= Balance.DepositIronThreshold &&
            bot.Gold <= Balance.DepositGoldThreshold &&
            bot.Diamond <= Balance.DepositDiamondThreshold)
        {
            return;
        }

        DepositSurplusResources(bot);
    }

    private void TryAiManageWarehouse(Player bot)
    {
        if (!bot.Alive || bot.AiWarehouseCooldown > 0f || TeamWarehouseCooldowns[bot.Team] > 0f ||
            Vector2.DistanceSquared(bot.Position, BaseWarehouses[bot.Team]) > Balance.WarehouseRadius * Balance.WarehouseRadius)
        {
            return;
        }

        if (ShouldReturnToWarehouse(bot))
        {
            DepositSurplusResources(bot);
            bot.AiWarehouseCooldown = Balance.AiWarehouseCooldown;
            TeamWarehouseCooldowns[bot.Team] = Balance.TeamWarehouseCooldown;
        }

        if (NeedsGear(bot) && !CanAffordNextGearUpgrade(bot) &&
            HasWarehouseResources(bot) && bot.AiWarehouseCooldown <= 0f)
        {
            int iron = Math.Min(12, TeamIronStorage[bot.Team]);
            int gold = Math.Min(10, TeamGoldStorage[bot.Team]);
            int diamond = Math.Min(6, TeamDiamondStorage[bot.Team]);
            if (iron + gold + diamond > 0)
            {
                bot.Iron += iron;
                bot.Gold += gold;
                bot.Diamond += diamond;
                TeamIronStorage[bot.Team] -= iron;
                TeamGoldStorage[bot.Team] -= gold;
                TeamDiamondStorage[bot.Team] -= diamond;
                bot.AiWarehouseCooldown = Balance.AiShopIdleCooldown;
                TeamWarehouseCooldowns[bot.Team] = Balance.TeamWarehouseCooldown;
                AddText(bot.Position + new Vector2(0f, -40f), "AI 从仓库取出资源", Color.LightCyan);
            }
        }
    }
}
