using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed partial class GameWorld
{
    public void ReplacePlacedBlocks(IEnumerable<MapPiece> placedBlocks)
    {
        Pieces.RemoveAll(piece => piece.IsPlaced);
        Pieces.AddRange(placedBlocks);
        RebuildPieceGrid();
    }

    public bool OpenClientShop(Player player)
    {
        if (Vector2.DistanceSquared(player.Position, BaseShops[player.Team]) > Balance.ShopRadius * Balance.ShopRadius)
        {
            return false;
        }

        Ui = UiMode.Shop;
        ActiveBeacon = null;
        return true;
    }

    public bool OpenClientInteraction(Player player)
    {
        Beacon? beacon = FindNearestBeacon(player.Position, Balance.ShopRadius);
        if (beacon != null)
        {
            if (beacon.Team != player.Team && player.BeaconKits <= 0)
            {
                return false;
            }

            ActiveBeacon = beacon;
            Ui = UiMode.Beacon;
            return true;
        }

        if (Vector2.DistanceSquared(player.Position, BaseWarehouses[player.Team]) <= Balance.WarehouseRadius * Balance.WarehouseRadius)
        {
            Ui = UiMode.Warehouse;
            ActiveBeacon = null;
            return true;
        }

        if (Vector2.DistanceSquared(player.Position, BaseTeleporters[player.Team]) <= Balance.WarehouseRadius * Balance.WarehouseRadius)
        {
            Ui = UiMode.Teleport;
            ActiveBeacon = null;
            return true;
        }

        return OpenClientShop(player);
    }

    public Player AddNetworkPlayer(int networkId, string name, TeamColor team)
    {
        Player? existing = Players.FirstOrDefault(p => p.NetworkId == networkId);
        if (existing != null)
        {
            existing.Name = string.IsNullOrWhiteSpace(name) ? "玩家" : name.Trim();
            existing.Team = team;
            return existing;
        }

        Player player = new()
        {
            NetworkId = networkId,
            IsRemote = true,
            Name = string.IsNullOrWhiteSpace(name) ? "玩家" : name.Trim(),
            Team = team,
            Position = GetNetworkSpawn(team),
            Alive = true,
            SpawnGraceTimer = 1.5f,
            Blocks = 0,
            BeaconKits = Difficulty == GameDifficulty.Hard ? 1 : 3,
            MaxHealth = 100f,
            Health = 100f
        };
        Players.Add(player);
        return player;
    }

    public void RemoveNetworkPlayer(int networkId)
    {
        Players.RemoveAll(p => p.NetworkId == networkId && p.IsRemote);
    }

    public void SetNetworkInput(int networkId, GameInput input)
    {
        Player? player = Players.FirstOrDefault(p => p.NetworkId == networkId);
        if (player != null && player.IsRemote)
        {
            player.PendingNetworkInput = CloneInput(input);
            player.SelectedItem = Math.Clamp(input.SelectedItem, 0, 6);
        }
    }

    public void ApplyNetworkCommand(int networkId, string command, int value, int targetId)
    {
        Player? player = Players.FirstOrDefault(p => p.NetworkId == networkId && p.IsRemote);
        if (player == null || !player.Alive)
        {
            return;
        }

        UiMode previousUi = Ui;
        Beacon? previousBeacon = ActiveBeacon;
        switch (command)
        {
            case "buy":
                if (BaseShops.Values.Any(shop => Vector2.DistanceSquared(player.Position, shop) <= Balance.ShopRadius * Balance.ShopRadius))
                {
                    BuyShopItem(player, value);
                }
                break;
            case "toggle_disguise":
                ToggleDisguise(player);
                break;
            case "beacon":
                ActiveBeacon = Beacons.FirstOrDefault(beacon =>
                    beacon.Id == targetId &&
                    Vector2.DistanceSquared(player.Position, beacon.Position) <= Balance.ShopRadius * Balance.ShopRadius);
                BeaconMenuAction(player, value);
                break;
            case "teleport":
                if (Vector2.DistanceSquared(player.Position, BaseTeleporters[player.Team]) <= Balance.WarehouseRadius * Balance.WarehouseRadius)
                {
                    TeleportMenuAction(player, value);
                }
                break;
            case "warehouse":
                if (Vector2.DistanceSquared(player.Position, BaseWarehouses[player.Team]) <= Balance.WarehouseRadius * Balance.WarehouseRadius)
                {
                    WarehouseMenuAction(player, value);
                }
                break;
        }

        Ui = previousUi;
        ActiveBeacon = previousBeacon;
    }

    private static GameInput CloneInput(GameInput input)
    {
        return new GameInput
        {
            Move = input.Move,
            AimDirection = input.AimDirection,
            AttackPressed = input.AttackPressed,
            PlaceBlockPressed = input.PlaceBlockPressed,
            PlaceBlockHeld = input.PlaceBlockHeld,
            DeployPressed = input.DeployPressed,
            InteractPressed = input.InteractPressed,
            OpenShopPressed = input.OpenShopPressed,
            ToggleDisguisePressed = input.ToggleDisguisePressed,
            CancelPressed = input.CancelPressed,
            NextPagePressed = input.NextPagePressed,
            PreviousPagePressed = input.PreviousPagePressed,
            MenuKey = input.MenuKey,
            SelectedItem = input.SelectedItem
        };
    }

    private void UpdateBeacons(float dt)
    {
        foreach (Beacon beacon in Beacons)
        {
            if (beacon.Disrupted)
            {
                beacon.DisruptTimer -= dt;
                if (beacon.DisruptTimer <= 0f)
                {
                    beacon.Disrupted = false;
                    beacon.DisruptedBy = null;
                    AddText(beacon.Position + new Vector2(0f, -46f), "信标干扰已结束", TeamPalette.Color(beacon.Team));
                }
            }

            if (!beacon.Active && beacon.DeployTimer > 0f)
            {
                beacon.DeployTimer -= dt;
                if (beacon.DeployTimer <= 0f)
                {
                    beacon.Active = true;
                    AddText(beacon.Position + new Vector2(0f, -44f), "信标已激活", TeamPalette.Color(beacon.Team));
                }
            }

            if (!beacon.Active || beacon.RallyUsed)
            {
                continue;
            }

            foreach (TeamColor enemyTeam in TeamPalette.All)
            {
                if (enemyTeam == beacon.Team || !IsInEnemyBase(beacon.Position, enemyTeam))
                {
                    continue;
                }

                beacon.RallyTimer += dt;
                if (beacon.RallyTimer >= 2.5f)
                {
                    beacon.RallyUsed = true;
                    foreach (Player ally in Players.Where(p => p.Team == beacon.Team && p.IsBot && p.Alive))
                    {
                        ally.Position = beacon.Position + new Vector2(_random.Next(-24, 25), _random.Next(-24, 25));
                    }

                    AddText(beacon.Position + new Vector2(0f, -60f), "集合：队友传送中", TeamPalette.Color(beacon.Team));
                }
            }
        }
    }

    private Vector2 GetAdjacentBuildTarget(Player player)
    {
        Vector2 facing = player.Facing;
        MapPiece? support = FindSupportPiece(player.Position);
        if (support != null)
        {
            Rectangle bounds = support.Bounds;
            if (Math.Abs(facing.X) >= Math.Abs(facing.Y))
            {
                float edge = facing.X > 0f ? bounds.Right : bounds.Left;
                float x = edge + facing.X * 22f;
                float y = MathHelper.Clamp(player.Position.Y, bounds.Top + 22f, bounds.Bottom - 22f);
                return new Vector2(x, y);
            }

            float edgeY = facing.Y > 0f ? bounds.Bottom : bounds.Top;
            float targetY = edgeY + facing.Y * 22f;
            float targetX = MathHelper.Clamp(player.Position.X, bounds.Left + 22f, bounds.Right - 22f);
            return new Vector2(targetX, targetY);
        }

        return player.Position + facing * 22f;
    }

    private void TryPlaceBlock(Player player, bool continueChain = false)
    {
        if (!player.Alive)
        {
            return;
        }

        if (player.Blocks <= 0)
        {
            AddText(player.Position + new Vector2(0f, -36f), "方块不足，请去商店购买", Color.Orange);
            return;
        }

        if (player.BuildCooldown > 0f)
        {
            return;
        }

        Vector2 facing = player.Facing;
        if (facing.LengthSquared() < 0.01f)
        {
            facing = new Vector2(1f, 0f);
        }
        facing.Normalize();

        Vector2 target;
        if (continueChain && player.HasBuildChain &&
            Vector2.Dot(facing, player.BuildChainDirection) >= 0.7f)
        {
            target = player.BuildChainTarget + facing * 44f;
        }
        else
        {
            target = GetAdjacentBuildTarget(player);
        }

        if (IsSafePosition(target))
        {
            player.HasBuildChain = false;
            return;
        }

        if (PlaceBlockAt(target, player.Team))
        {
            player.Blocks--;
            player.BuildCooldown = Balance.PlayerBuildCooldown;
            player.HasBuildChain = true;
            player.BuildChainTarget = target;
            player.BuildChainDirection = facing;
            AddText(target + new Vector2(0f, -28f), "方块", TeamPalette.Color(player.Team));
        }
        else
        {
            player.HasBuildChain = false;
        }
    }

    private bool PlaceBlockAt(Vector2 position, TeamColor team)
    {
        var bounds = new Rectangle((int)position.X - 22, (int)position.Y - 22, 44, 44);
        if (bounds.Left < 0 || bounds.Top < 0 || bounds.Right > WorldWidth || bounds.Bottom > WorldHeight)
        {
            return false;
        }

        foreach (MapPiece piece in QueryPieces(bounds))
        {
            if (piece.IsPlaced)
            {
                if (piece.Bounds.Contains(bounds))
                {
                    return false;
                }
            }
            else if (piece.IsSolid && !IsWalkableSurface(piece) && piece.Bounds.Intersects(bounds))
            {
                return false;
            }
        }

        AddMapPiece(new MapPiece
        {
            Bounds = bounds,
            Color = TeamPalette.Color(team),
            Kind = PieceKind.Solid,
            Team = team,
            Label = "方块",
            IsPlaced = true,
            BurnTimer = SelectedMapStyle == MapStyle.Nether
                ? Balance.NetherBlockBurnTime
                : 0f
        });
        PlacedBlockRevision++;
        return true;
    }

    private void TryBreakBlock(Player attacker)
    {
        if (attacker.AttackCooldown > 0f)
        {
            return;
        }

        if (attacker.CurrentItem != ItemType.Scissors || !attacker.HasScissors)
        {
            return;
        }

        MapPiece? block = QueryPieces(new Rectangle(
                (int)(attacker.Position.X - Balance.BlockBreakRange),
                (int)(attacker.Position.Y - Balance.BlockBreakRange),
                (int)(Balance.BlockBreakRange * 2f),
                (int)(Balance.BlockBreakRange * 2f)))
            .Where(p => p.IsPlaced)
            .OrderBy(p => Vector2.DistanceSquared(p.Center, attacker.Position))
            .FirstOrDefault();

        if (block == null || Vector2.Distance(attacker.Position, block.Center) > Balance.BlockBreakRange)
        {
            return;
        }

        RemoveMapPiece(block);
        PlacedBlockRevision++;
        attacker.AttackCooldown = 0.4f;
        attacker.SwingTime = Balance.PlayerSwingTime;
        if (block.Team == attacker.Team)
        {
            attacker.Blocks++;
            AddText(block.Center + new Vector2(0f, -30f), "回收方块 +1", Color.LightCyan);
        }
        else
        {
            AddText(block.Center + new Vector2(0f, -30f), "方块已破坏", Color.White);
        }
    }

    private int CountNearbyPlacedBlocks(Vector2 position, float radius)
    {
        int count = 0;
        foreach (MapPiece piece in QueryPieces(new Rectangle(
            (int)(position.X - radius),
            (int)(position.Y - radius),
            (int)(radius * 2f),
            (int)(radius * 2f))))
        {
            if (piece.IsPlaced && Vector2.DistanceSquared(piece.Center, position) <= radius * radius)
            {
                count++;
            }
        }
        return count;
    }

    private void DeployBeacon(Player player)
    {
        if (!player.Alive || player.BeaconKits <= 0)
        {
            AddText(player.Position + new Vector2(0f, -34f), "需要信标工具包", Color.Orange);
            return;
        }

        var beacon = new Beacon(_nextBeaconId++)
        {
            Position = player.Position,
            Team = player.Team,
            Active = false,
            DeployTimer = 3f
        };
        Beacons.Add(beacon);
        player.BeaconKits--;
        AddText(player.Position + new Vector2(0f, -44f), "信标部署中...", TeamPalette.Color(player.Team));
    }

    private void TryOpenShop(Player player)
    {
        if (BaseShops.Values.Any(shop => Vector2.DistanceSquared(player.Position, shop) <= Balance.ShopRadius * Balance.ShopRadius))
        {
            Ui = UiMode.Shop;
            ActiveBeacon = null;
        }
    }

    private void TryInteract(Player player)
    {
        Beacon? beacon = FindNearestBeacon(player.Position, Balance.ShopRadius);
        if (beacon != null)
        {
            if (beacon.Team != player.Team && player.BeaconKits <= 0)
            {
                AddText(player.Position + new Vector2(0f, -38f), "需要信标工具包才能操作敌方信标", Color.Orange);
                return;
            }

            ActiveBeacon = beacon;
            Ui = UiMode.Beacon;
            return;
        }

        if (Vector2.DistanceSquared(player.Position, BaseWarehouses[player.Team]) <= Balance.WarehouseRadius * Balance.WarehouseRadius)
        {
            ActiveBeacon = null;
            Ui = UiMode.Warehouse;
            return;
        }

        if (Vector2.DistanceSquared(player.Position, BaseTeleporters[player.Team]) <= Balance.WarehouseRadius * Balance.WarehouseRadius)
        {
            ActiveBeacon = null;
            Ui = UiMode.Teleport;
            TeleportSelection = 0;
            return;
        }

        if (BaseShops.Values.Any(shop => Vector2.DistanceSquared(player.Position, shop) <= Balance.ShopRadius * Balance.ShopRadius))
        {
            ActiveBeacon = null;
            Ui = UiMode.Shop;
        }
    }

    private Beacon? FindNearestBeacon(Vector2 position, float radius)
    {
        Beacon? result = null;
        float best = radius * radius;
        foreach (Beacon beacon in Beacons)
        {
            float d = Vector2.DistanceSquared(beacon.Position, position);
            if (d < best)
            {
                best = d;
                result = beacon;
            }
        }

        return result;
    }

    private void UpdateUiInput(GameInput input)
    {
        if (Ui == UiMode.None)
        {
            return;
        }

        if (input.CancelPressed)
        {
            Ui = UiMode.None;
            ActiveBeacon = null;
            return;
        }

        if (Ui == UiMode.Shop)
        {
            if (input.NextPagePressed)
            {
                ShopPage = Math.Min(2, ShopPage + 1);
                return;
            }
            if (input.PreviousPagePressed)
            {
                ShopPage = Math.Max(0, ShopPage - 1);
                return;
            }
        }

        if (input.MenuKey == 0)
        {
            return;
        }

        switch (Ui)
        {
            case UiMode.Shop:
                int shopOffset = ShopPage == 2 ? 15 : ShopPage * 7;
                BuyShopItem(Controlled, input.MenuKey + shopOffset);
                break;
            case UiMode.Beacon:
                BeaconMenuAction(Controlled, input.MenuKey);
                break;
            case UiMode.Teleport:
                TeleportMenuAction(Controlled, input.MenuKey);
                break;
            case UiMode.Warehouse:
                WarehouseMenuAction(Controlled, input.MenuKey);
                break;
        }
    }

    private void BuyShopItem(Player player, int item)
    {
        switch (item)
        {
            case 1:
                if (player.Iron >= Balance.IronCostPerBlockPack)
                {
                    player.Iron -= Balance.IronCostPerBlockPack;
                    player.Blocks += Balance.BlocksPerPack;
                    AddText(player.Position + new Vector2(0f, -40f), "方块 +" + Balance.BlocksPerPack, Color.LightCyan);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.IronCostPerBlockPack + " 铁", Color.Orange);
                }
                break;
            case 2:
                if (player.Iron >= Balance.IronCostPerBeaconKit)
                {
                    player.Iron -= Balance.IronCostPerBeaconKit;
                    player.BeaconKits++;
                    AddText(player.Position + new Vector2(0f, -40f), "信标工具包 +1", Color.LightCyan);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.IronCostPerBeaconKit + " 铁", Color.Orange);
                }
                break;
            case 3:
                if (player.Gold >= Balance.GoldCostPerDetectorPack)
                {
                    player.Gold -= Balance.GoldCostPerDetectorPack;
                    player.SpyDetectorUses += Balance.DetectorUsesPerPack;
                    AddText(player.Position + new Vector2(0f, -40f), "间谍识破器 +" + Balance.DetectorUsesPerPack, Color.Orange);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.GoldCostPerDetectorPack + " 金", Color.Orange);
                }
                break;
            case 4:
            case 5:
            case 6:
                BuyDisguise(player, item);
                break;
            case 7:
                if (player.MaxHealthUpgrades >= Player.MaxHealthUpgradeLimit)
                {
                    AddText(player.Position + new Vector2(0f, -40f), "生命上限已达到购买上限", Color.Orange);
                }
                else if (player.Diamond >= Balance.DiamondCostPerHealthUpgrade)
                {
                    player.Diamond -= Balance.DiamondCostPerHealthUpgrade;
                    player.MaxHealth += Balance.MaxHealthPerUpgrade;
                    player.Health = player.MaxHealth;
                    player.MaxHealthUpgrades++;
                    AddText(player.Position + new Vector2(0f, -40f), "生命上限 +" + Balance.MaxHealthPerUpgrade, new Color(255, 120, 180));
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.DiamondCostPerHealthUpgrade + " 钻石", Color.Orange);
                }
                break;
            case 8:
                BuySwordUpgrade(player, 1, Balance.IronCostSword1, ResourceKind.Iron);
                break;
            case 9:
                BuySwordUpgrade(player, 2, Balance.GoldCostSword2, ResourceKind.Gold);
                break;
            case 10:
                BuySwordUpgrade(player, 3, Balance.DiamondCostSword3, ResourceKind.Diamond);
                break;
            case 11:
                BuyArmorUpgrade(player, 1, Balance.GoldCostArmor1, ResourceKind.Gold);
                break;
            case 12:
                BuyArmorUpgrade(player, 2, Balance.DiamondCostArmor2, ResourceKind.Diamond);
                break;
            case 13:
                if (player.Gold >= Balance.GoldCostGoldenApple)
                {
                    player.Gold -= Balance.GoldCostGoldenApple;
                    player.GoldenApples++;
                    AddText(player.Position + new Vector2(0f, -40f), "金苹果 +1", Color.White);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.GoldCostGoldenApple + " 金", Color.Orange);
                }
                break;
            case 14:
                if (player.Gold >= Balance.GoldCostSpeedPotion)
                {
                    player.Gold -= Balance.GoldCostSpeedPotion;
                    player.SpeedBoostTimer = Balance.SpeedPotionDuration;
                    AddText(player.Position + new Vector2(0f, -40f), "速度药水：" + (int)Balance.SpeedPotionDuration + " 秒加速", Color.LightCyan);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.GoldCostSpeedPotion + " 金", Color.Orange);
                }
                break;
            case 15:
                if (player.HasScissors)
                {
                    AddText(player.Position + new Vector2(0f, -40f), "已拥有剪刀", Color.Orange);
                }
                else if (player.Iron >= Balance.IronCostScissors)
                {
                    player.Iron -= Balance.IronCostScissors;
                    player.HasScissors = true;
                    AddText(player.Position + new Vector2(0f, -40f), "剪刀 +1", Color.LightGray);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.IronCostScissors + " 铁", Color.Orange);
                }
                break;
            case 16:
                if (player.HasBow)
                {
                    AddText(player.Position + new Vector2(0f, -40f), "已拥有弓", Color.Orange);
                }
                else if (player.Iron >= Balance.IronCostBow)
                {
                    player.Iron -= Balance.IronCostBow;
                    player.HasBow = true;
                    AddText(player.Position + new Vector2(0f, -40f), "弓 +1", Color.White);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.IronCostBow + " 铁", Color.Orange);
                }
                break;
            case 17:
                if (player.Iron >= Balance.IronCostPerArrowPack)
                {
                    player.Iron -= Balance.IronCostPerArrowPack;
                    player.Arrows += Balance.ArrowsPerPack;
                    AddText(player.Position + new Vector2(0f, -40f), "箭矢 +" + Balance.ArrowsPerPack, Color.White);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.IronCostPerArrowPack + " 铁", Color.Orange);
                }
                break;
            case 18:
                if (player.Gold >= Balance.GoldCostTnt)
                {
                    player.Gold -= Balance.GoldCostTnt;
                    player.Tnt += 1;
                    AddText(player.Position + new Vector2(0f, -40f), "TNT +1", Color.OrangeRed);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.GoldCostTnt + " 金", Color.Orange);
                }
                break;
            case 19:
                if (player.Gold >= Balance.GoldCostPerFireballPack)
                {
                    player.Gold -= Balance.GoldCostPerFireballPack;
                    player.Fireballs += Balance.FireballsPerPack;
                    AddText(player.Position + new Vector2(0f, -40f), "烈焰弹 +" + Balance.FireballsPerPack, Color.Orange);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.GoldCostPerFireballPack + " 金", Color.Orange);
                }
                break;
        }
    }

    private void BuySwordUpgrade(Player player, int level, int cost, ResourceKind currency)
    {
        if (player.SwordLevel >= level)
        {
            AddText(player.Position + new Vector2(0f, -40f), "已有更高等级剑", Color.Orange);
            return;
        }

        int have = currency switch
        {
            ResourceKind.Iron => player.Iron,
            ResourceKind.Gold => player.Gold,
            _ => player.Diamond
        };
        string name = currency switch
        {
            ResourceKind.Iron => "铁",
            ResourceKind.Gold => "金",
            _ => "钻"
        };
        if (have < cost)
        {
            AddText(player.Position + new Vector2(0f, -40f), "需要 " + cost + " " + name, Color.Orange);
            return;
        }

        switch (currency)
        {
            case ResourceKind.Iron:
                player.Iron -= cost;
                break;
            case ResourceKind.Gold:
                player.Gold -= cost;
                break;
            default:
                player.Diamond -= cost;
                break;
        }
        player.SwordLevel = level;
        AddText(player.Position + new Vector2(0f, -40f), "剑升级到 Lv" + level, Color.White);
    }

    private void BuyArmorUpgrade(Player player, int level, int cost, ResourceKind currency)
    {
        if (player.ArmorLevel >= level)
        {
            AddText(player.Position + new Vector2(0f, -40f), "已有更高等级护甲", Color.Orange);
            return;
        }

        int have = currency switch
        {
            ResourceKind.Iron => player.Iron,
            ResourceKind.Gold => player.Gold,
            _ => player.Diamond
        };
        string name = currency switch
        {
            ResourceKind.Iron => "铁",
            ResourceKind.Gold => "金",
            _ => "钻"
        };
        if (have < cost)
        {
            AddText(player.Position + new Vector2(0f, -40f), "需要 " + cost + " " + name, Color.Orange);
            return;
        }

        switch (currency)
        {
            case ResourceKind.Iron:
                player.Iron -= cost;
                break;
            case ResourceKind.Gold:
                player.Gold -= cost;
                break;
            default:
                player.Diamond -= cost;
                break;
        }
        player.ArmorLevel = level;
        AddText(player.Position + new Vector2(0f, -40f), "护甲升级到 Lv" + level, Color.White);
    }

    private void BuyDisguise(Player player, int item)
    {
        TeamColor? team = item switch
        {
            4 when player.Team != TeamColor.Blue => TeamColor.Blue,
            5 when player.Team != TeamColor.Green => TeamColor.Green,
            6 when player.Team != TeamColor.Yellow => TeamColor.Yellow,
            _ => null
        };

        if (!team.HasValue)
        {
            AddText(player.Position + new Vector2(0f, -40f), "不能伪装成己方队伍", Color.Orange);
            return;
        }

        if (player.Gold < Balance.GoldCostPerDisguise)
        {
            AddText(player.Position + new Vector2(0f, -40f), "需要 " + Balance.GoldCostPerDisguise + " 金", Color.Orange);
            return;
        }

        player.Gold -= Balance.GoldCostPerDisguise;
        player.SetDisguise(team.Value);
        AddText(player.Position + new Vector2(0f, -40f), "伪装：" + TeamPalette.Name(team.Value), TeamPalette.Color(team.Value));
    }

    private void BeaconMenuAction(Player player, int action)
    {
        Beacon? beacon = ActiveBeacon;
        if (beacon == null)
        {
            Ui = UiMode.None;
            return;
        }

        if (beacon.Team != player.Team)
        {
            if (action == 1)
            {
                beacon.Take(player.Team);
                AddText(beacon.Position + new Vector2(0f, -50f), "已抢走敌方信标！", TeamPalette.Color(player.Team));
                Ui = UiMode.None;
            }
            else if (action == 2)
            {
                beacon.Disrupted = true;
                beacon.DisruptedBy = player.Team;
                beacon.DisruptTimer = 10f;
                AddText(beacon.Position + new Vector2(0f, -50f), "信标已干扰！", new Color(200, 200, 255));
                Ui = UiMode.None;
            }

            return;
        }

        if (!beacon.Active)
        {
            if (action == 1)
            {
                beacon.Active = true;
                beacon.DeployTimer = 0f;
                AddText(beacon.Position + new Vector2(0f, -46f), "信标已激活", TeamPalette.Color(beacon.Team));
            }
            else if (action == 2)
            {
                if (player.BeaconKits <= 0)
                {
                    AddText(beacon.Position + new Vector2(0f, -46f), "需要信标工具包", Color.Orange);
                    return;
                }

                Beacons.Remove(beacon);
                player.BeaconKits++;
                AddText(beacon.Position + new Vector2(0f, -46f), "已拾取信标", Color.LightCyan);
            }

            Ui = UiMode.None;
            return;
        }

        switch (action)
        {
            case 1:
                player.RespawnBeaconId = beacon.Id;
                AddText(beacon.Position + new Vector2(0f, -48f), "已设置重生点", TeamPalette.Color(beacon.Team));
                break;
            case 2:
                if (player.TeleportCooldown <= 0f)
                {
                    player.Position = BaseSpawns[player.Team];
                    player.TeleportCooldown = 5f;
                    AddText(player.Position + new Vector2(0f, -40f), "已传送回基地", Color.LightCyan);
                }
                else
                {
                    AddText(player.Position + new Vector2(0f, -40f), "传送冷却中", Color.Orange);
                }
                break;
            case 3:
                beacon.Active = false;
                beacon.DeployTimer = 0f;
                AddText(beacon.Position + new Vector2(0f, -46f), "信标已舍弃", Color.Gray);
                break;
        }

        Ui = UiMode.None;
    }

    private void TeleportMenuAction(Player player, int action)
    {
        List<Beacon> beacons = GetUsableTeleportBeacons(player);
        if (action >= 1 && action <= beacons.Count)
        {
            if (player.TeleportCooldown > 0f)
            {
                AddText(player.Position + new Vector2(0f, -40f), "传送冷却中", Color.Orange);
            }
            else
            {
                Beacon target = beacons[action - 1];
                player.Position = target.Position;
                player.TeleportCooldown = 6f;
                AddText(player.Position + new Vector2(0f, -40f), "已传送到信标", TeamPalette.Color(target.Team));
            }
        }

        Ui = UiMode.None;
    }

    private void WarehouseMenuAction(Player player, int action)
    {
        switch (action)
        {
            case 1:
                DepositSurplusResources(player);
                break;
            case 2:
                WithdrawFromWarehouse(player);
                break;
        }

        Ui = UiMode.None;
    }

    private void DepositSurplusResources(Player player)
    {
        int iron = player.Iron;
        int gold = player.Gold;
        int diamond = player.Diamond;
        if (iron + gold + diamond <= 0)
        {
            AddText(player.Position + new Vector2(0f, -40f), "没有多余资源可存放", Color.Orange);
            return;
        }

        player.Iron -= iron;
        player.Gold -= gold;
        player.Diamond -= diamond;
        TeamIronStorage[player.Team] += iron;
        TeamGoldStorage[player.Team] += gold;
        TeamDiamondStorage[player.Team] += diamond;
        AddText(player.Position + new Vector2(0f, -40f), "资源已存入仓库", Color.LightCyan);
    }

    private void WithdrawFromWarehouse(Player player)
    {
        int iron = Math.Min(16, TeamIronStorage[player.Team]);
        int gold = Math.Min(8, TeamGoldStorage[player.Team]);
        int diamond = Math.Min(2, TeamDiamondStorage[player.Team]);
        if (iron + gold + diamond <= 0)
        {
            AddText(player.Position + new Vector2(0f, -40f), "仓库没有资源", Color.Orange);
            return;
        }

        player.Iron += iron;
        player.Gold += gold;
        player.Diamond += diamond;
        TeamIronStorage[player.Team] -= iron;
        TeamGoldStorage[player.Team] -= gold;
        TeamDiamondStorage[player.Team] -= diamond;
        AddText(player.Position + new Vector2(0f, -40f), "已从仓库取出资源", Color.LightCyan);
    }
}
