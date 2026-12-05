using Microsoft.Xna.Framework;

namespace BedwarsGame;

public enum BotRole
{
    None,
    Guard,
    BeaconPlanter,
    Spy,
    ResourceCollector
}

public sealed class Player
{
    public const float Radius = 17f;
    public const int MaxHealthUpgradeLimit = 3;

    public string Name = "PLAYER";
    public int NetworkId = -1;
    public bool IsRemote;
    public GameInput PendingNetworkInput = new();
    public GameInput PreviousNetworkInput = new();
    public TeamColor Team;
    public Vector2 Position;
    public Vector2 Velocity;
    public Vector2 Facing = new(1f, 0f);
    public float Health = 100f;
    public float MaxHealth = 100f;
    public bool Alive = true;
    public float RespawnTimer;
    public bool IsBot;
    public bool IsControlled;
    public BotRole Role { get; set; } = BotRole.None;
    public PlayerModelKind Model { get; set; } = PlayerModelKind.Vanguard;

    public bool IsGuard
    {
        get => Role == BotRole.Guard;
        set
        {
            if (value)
            {
                Role = BotRole.Guard;
            }
            else if (Role == BotRole.Guard)
            {
                Role = BotRole.None;
            }
        }
    }

    public bool IsBeaconPlanter
    {
        get => Role == BotRole.BeaconPlanter;
        set
        {
            if (value)
            {
                Role = BotRole.BeaconPlanter;
            }
            else if (Role == BotRole.BeaconPlanter)
            {
                Role = BotRole.None;
            }
        }
    }

    public bool IsSpy
    {
        get => Role == BotRole.Spy;
        set
        {
            if (value)
            {
                Role = BotRole.Spy;
            }
            else if (Role == BotRole.Spy)
            {
                Role = BotRole.None;
            }
        }
    }

    public bool IsResourceCollector
    {
        get => Role == BotRole.ResourceCollector;
        set
        {
            if (value)
            {
                Role = BotRole.ResourceCollector;
            }
            else if (Role == BotRole.ResourceCollector)
            {
                Role = BotRole.None;
            }
        }
    }

    public bool NoRespawn;
    public Vector2? BeaconTarget;

    public int Iron;
    public int Gold;
    public int Diamond;
    public int Blocks = 0;
    public int BeaconKits = 3;
    public int GoldenApples;
    public bool HasScissors;
    public int Arrows;
    public int Tnt;
    public int Fireballs;
    public bool HasBow;
    public int SpyDetectorUses;
    public int DisguiseTeam = -1;
    public bool SpyExposed;
    public bool CannotHide;
    public int SelectedItem;
    public int RespawnBeaconId = -1;
    public int KillCount;
    public int DeathCount;
    public int MaxHealthUpgrades;
    public int SwordLevel;
    public int ArmorLevel;
    public float SpeedBoostTimer;

    public float AttackCooldown;
    public float SwingTime;
    public float TeleportCooldown;
    public float RallyCooldown;
    public float BuildCooldown;
    public float AiWarehouseCooldown;
    public float AiShopCooldown;
    public float RangedCooldown;
    public bool GodMode;
    public bool IsFalling;
    public float FallTimer;
    public float SpawnGraceTimer;
    public bool HasBuildChain;
    public Vector2 BuildChainTarget;
    public Vector2 BuildChainDirection;
    public float HitFlashTimer;

    public TeamColor DisplayTeam
    {
        get
        {
            if (DisguiseTeam >= 0 && !CannotHide && !SpyExposed)
            {
                return (TeamColor)DisguiseTeam;
            }

            return Team;
        }
    }

    public Color DisplayColor => TeamPalette.Color(DisplayTeam);

    public bool IsDisguised => DisguiseTeam >= 0 && !CannotHide && !SpyExposed;

    public bool WantsToHide => DisguiseTeam >= 0 && !CannotHide;

    public ItemType CurrentItem => SelectedItem switch
    {
        1 => ItemType.SpyDetector,
        2 => ItemType.GoldenApple,
        3 => ItemType.Scissors,
        4 => ItemType.Bow,
        5 => ItemType.Tnt,
        6 => ItemType.Fireball,
        _ => ItemType.Sword
    };

    public void SetDisguise(TeamColor disguiseTeam)
    {
        DisguiseTeam = (int)disguiseTeam;
        SpyExposed = false;
    }

    public void ExposeSpy()
    {
        SpyExposed = true;
    }
}
