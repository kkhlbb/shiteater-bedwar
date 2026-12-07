using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace BedwarsGame;

public enum UiSlotStyle
{
    Normal,
    Selected,
    Soul
}

public sealed class UiSkin : IDisposable
{
    private readonly Dictionary<string, Texture2D?> _textures = new(StringComparer.OrdinalIgnoreCase);

    public bool IsLoaded { get; private set; }
    public float AnimationTime { get; set; }

    // UI frames, bars, slots, and panels (11)
    public Texture2D? BarHpFull { get; private set; }
    public Texture2D? BarHpFill { get; private set; }
    public Texture2D? BarBedFull { get; private set; }
    public Texture2D? BarBedFill { get; private set; }
    public Texture2D? EventBanner { get; private set; }
    public Texture2D? SlotNormal { get; private set; }
    public Texture2D? SlotSelected { get; private set; }
    public Texture2D? SlotSoul { get; private set; }
    public Texture2D? MenuItemNormal { get; private set; }
    public Texture2D? MenuItemSelected { get; private set; }
    public Texture2D? Panel9Slice { get; private set; }

    // Item, gear, resource, and campaign icons (24)
    public Texture2D? IconStoneSword { get; private set; }
    public Texture2D? IconIronSword { get; private set; }
    public Texture2D? IconDiamondSword { get; private set; }
    public Texture2D? IconIronArmor { get; private set; }
    public Texture2D? IconDiamondArmor { get; private set; }
    public Texture2D? IconBow { get; private set; }
    public Texture2D? IconArrows { get; private set; }
    public Texture2D? IconTnt { get; private set; }
    public Texture2D? IconFireball { get; private set; }
    public Texture2D? IconGoldenApple { get; private set; }
    public Texture2D? IconSpeedPotion { get; private set; }
    public Texture2D? IconScissors { get; private set; }
    public Texture2D? IconBlock { get; private set; }
    public Texture2D? IconBeacon { get; private set; }
    public Texture2D? IconSpyMask { get; private set; }
    public Texture2D? IconSpyDetector { get; private set; }
    public Texture2D? IconBedCrest { get; private set; }
    public Texture2D? IconIronIngot { get; private set; }
    public Texture2D? IconGoldIngot { get; private set; }
    public Texture2D? IconDiamond { get; private set; }
    public Texture2D? IconRifle { get; private set; }
    public Texture2D? IconHeavyRifle { get; private set; }
    public Texture2D? IconSupplyCrate { get; private set; }
    public Texture2D? IconInsuranceVoucher { get; private set; }

    // Faction emblems (3)
    public Texture2D? FactionLiquidators { get; private set; }
    public Texture2D? FactionFurryGuard { get; private set; }
    public Texture2D? FactionScavengers { get; private set; }

    // Campaign loot sprites (10)
    public Texture2D? LootAloneDiary { get; private set; }
    public Texture2D? LootBuildingScreenshot { get; private set; }
    public Texture2D? LootDataShard { get; private set; }
    public Texture2D? LootInsuranceLedger { get; private set; }
    public Texture2D? LootIpDatabase { get; private set; }
    public Texture2D? LootMachineryPart { get; private set; }
    public Texture2D? LootPhoneRecording { get; private set; }
    public Texture2D? LootPirateCredential { get; private set; }
    public Texture2D? LootServerLog { get; private set; }
    public Texture2D? LootTrainPart { get; private set; }

    // Bedwars player character sprites (4)
    public Texture2D? CharVanguard { get; private set; }
    public Texture2D? CharShadow { get; private set; }
    public Texture2D? CharEngineer { get; private set; }
    public Texture2D? CharRanger { get; private set; }

    // Campaign character sprites (4)
    public Texture2D? CharAuditor { get; private set; }
    public Texture2D? CharFurryGuard { get; private set; }
    public Texture2D? CharScavenger { get; private set; }
    public Texture2D? CharYifanWang { get; private set; }

    // Campaign merchant portraits (5)
    public Texture2D? NpcMerchantArmor { get; private set; }
    public Texture2D? NpcMerchantWeapon { get; private set; }
    public Texture2D? NpcMerchantItems { get; private set; }
    public Texture2D? NpcMerchantBlackMarket { get; private set; }
    public Texture2D? NpcMerchantSupplier { get; private set; }

    // Campaign dialogue portraits (16)
    public Texture2D? PortraitAuditorNeutral { get; private set; }
    public Texture2D? PortraitAuditorSerious { get; private set; }
    public Texture2D? PortraitAuditorCold { get; private set; }
    public Texture2D? PortraitAuditorShocked { get; private set; }
    public Texture2D? PortraitFurryGuardNeutral { get; private set; }
    public Texture2D? PortraitFurryGuardAngry { get; private set; }
    public Texture2D? PortraitFurryGuardSmirk { get; private set; }
    public Texture2D? PortraitFurryGuardVisor { get; private set; }
    public Texture2D? PortraitScavengerNeutral { get; private set; }
    public Texture2D? PortraitScavengerAlert { get; private set; }
    public Texture2D? PortraitScavengerGrin { get; private set; }
    public Texture2D? PortraitScavengerSmirk { get; private set; }
    public Texture2D? PortraitYifanWangTired { get; private set; }
    public Texture2D? PortraitYifanWangDistressed { get; private set; }
    public Texture2D? PortraitYifanWangGlitch { get; private set; }
    public Texture2D? PortraitYifanWangSmile { get; private set; }

    public void Load(ContentManager content)
    {
        if (content == null)
        {
            return;
        }

        _textures.Clear();

        // ui/ (11)
        BarHpFull = TryLoad(content, "ui/bar_hp_full");
        BarHpFill = TryLoad(content, "ui/bar_hp_fill");
        BarBedFull = TryLoad(content, "ui/bar_bed_full");
        BarBedFill = TryLoad(content, "ui/bar_bed_fill");
        EventBanner = TryLoad(content, "ui/event_banner");
        SlotNormal = TryLoad(content, "ui/slot_normal");
        SlotSelected = TryLoad(content, "ui/slot_selected");
        SlotSoul = TryLoad(content, "ui/slot_soul");
        MenuItemNormal = TryLoad(content, "ui/menu_item_normal");
        MenuItemSelected = TryLoad(content, "ui/menu_item_selected");
        Panel9Slice = TryLoad(content, "ui/panel_9slice");

        // icons/ (24)
        IconStoneSword = TryLoad(content, "icons/icon_stone_sword");
        IconIronSword = TryLoad(content, "icons/icon_iron_sword");
        IconDiamondSword = TryLoad(content, "icons/icon_diamond_sword");
        IconIronArmor = TryLoad(content, "icons/icon_iron_armor");
        IconDiamondArmor = TryLoad(content, "icons/icon_diamond_armor");
        IconBow = TryLoad(content, "icons/icon_bow");
        IconArrows = TryLoad(content, "icons/icon_arrows");
        IconTnt = TryLoad(content, "icons/icon_tnt");
        IconFireball = TryLoad(content, "icons/icon_fireball");
        IconGoldenApple = TryLoad(content, "icons/icon_golden_apple");
        IconSpeedPotion = TryLoad(content, "icons/icon_speed_potion");
        IconScissors = TryLoad(content, "icons/icon_scissors");
        IconBlock = TryLoad(content, "icons/icon_block");
        IconBeacon = TryLoad(content, "icons/icon_beacon");
        IconSpyMask = TryLoad(content, "icons/icon_spy_mask");
        IconSpyDetector = TryLoad(content, "icons/icon_spy_detector");
        IconBedCrest = TryLoad(content, "icons/icon_bed_crest");
        IconIronIngot = TryLoad(content, "icons/icon_iron_ingot");
        IconGoldIngot = TryLoad(content, "icons/icon_gold_ingot");
        IconDiamond = TryLoad(content, "icons/icon_diamond");
        IconRifle = TryLoad(content, "icons/icon_rifle");
        IconHeavyRifle = TryLoad(content, "icons/icon_heavy_rifle");
        IconSupplyCrate = TryLoad(content, "icons/icon_supply_crate");
        IconInsuranceVoucher = TryLoad(content, "icons/icon_insurance_voucher");

        // factions/ (3)
        FactionLiquidators = TryLoad(content, "factions/faction_liquidators");
        FactionFurryGuard = TryLoad(content, "factions/faction_furry_guard");
        FactionScavengers = TryLoad(content, "factions/faction_scavengers");

        // Campaign/loot_sprites/ (10)
        LootAloneDiary = TryLoad(content, "Campaign/loot_sprites/loot_alone_diary");
        LootBuildingScreenshot = TryLoad(content, "Campaign/loot_sprites/loot_building_screenshot");
        LootDataShard = TryLoad(content, "Campaign/loot_sprites/loot_data_shard");
        LootInsuranceLedger = TryLoad(content, "Campaign/loot_sprites/loot_insurance_ledger");
        LootIpDatabase = TryLoad(content, "Campaign/loot_sprites/loot_ip_database");
        LootMachineryPart = TryLoad(content, "Campaign/loot_sprites/loot_machinery_part");
        LootPhoneRecording = TryLoad(content, "Campaign/loot_sprites/loot_phone_recording");
        LootPirateCredential = TryLoad(content, "Campaign/loot_sprites/loot_pirate_credential");
        LootServerLog = TryLoad(content, "Campaign/loot_sprites/loot_server_log");
        LootTrainPart = TryLoad(content, "Campaign/loot_sprites/loot_train_part");

        // characters/ (4)
        CharVanguard = TryLoad(content, "characters/char_vanguard");
        CharShadow = TryLoad(content, "characters/char_shadow");
        CharEngineer = TryLoad(content, "characters/char_engineer");
        CharRanger = TryLoad(content, "characters/char_ranger");

        // Campaign/character_sprites/ (4)
        CharAuditor = TryLoad(content, "Campaign/character_sprites/char_auditor");
        CharFurryGuard = TryLoad(content, "Campaign/character_sprites/char_furry_guard");
        CharScavenger = TryLoad(content, "Campaign/character_sprites/char_scavenger");
        CharYifanWang = TryLoad(content, "Campaign/character_sprites/char_yifanwang");

        // Campaign/npc_portraits/ (5)
        NpcMerchantArmor = TryLoad(content, "Campaign/npc_portraits/npc_merchant_armor");
        NpcMerchantWeapon = TryLoad(content, "Campaign/npc_portraits/npc_merchant_weapon");
        NpcMerchantItems = TryLoad(content, "Campaign/npc_portraits/npc_merchant_items");
        NpcMerchantBlackMarket = TryLoad(content, "Campaign/npc_portraits/npc_merchant_blackmarket");
        NpcMerchantSupplier = TryLoad(content, "Campaign/npc_portraits/npc_merchant_supplier");

        // Campaign/dialogue_portraits/ (16)
        PortraitAuditorNeutral = TryLoad(content, "Campaign/dialogue_portraits/auditor_neutral");
        PortraitAuditorSerious = TryLoad(content, "Campaign/dialogue_portraits/auditor_serious");
        PortraitAuditorCold = TryLoad(content, "Campaign/dialogue_portraits/auditor_cold");
        PortraitAuditorShocked = TryLoad(content, "Campaign/dialogue_portraits/auditor_shocked");
        PortraitFurryGuardNeutral = TryLoad(content, "Campaign/dialogue_portraits/furry_guard_neutral");
        PortraitFurryGuardAngry = TryLoad(content, "Campaign/dialogue_portraits/furry_guard_angry");
        PortraitFurryGuardSmirk = TryLoad(content, "Campaign/dialogue_portraits/furry_guard_smirk");
        PortraitFurryGuardVisor = TryLoad(content, "Campaign/dialogue_portraits/furry_guard_visor");
        PortraitScavengerNeutral = TryLoad(content, "Campaign/dialogue_portraits/scavenger_neutral");
        PortraitScavengerAlert = TryLoad(content, "Campaign/dialogue_portraits/scavenger_alert");
        PortraitScavengerGrin = TryLoad(content, "Campaign/dialogue_portraits/scavenger_grin");
        PortraitScavengerSmirk = TryLoad(content, "Campaign/dialogue_portraits/scavenger_smirk");
        PortraitYifanWangTired = TryLoad(content, "Campaign/dialogue_portraits/yifanwang_tired");
        PortraitYifanWangDistressed = TryLoad(content, "Campaign/dialogue_portraits/yifanwang_distressed");
        PortraitYifanWangGlitch = TryLoad(content, "Campaign/dialogue_portraits/yifanwang_glitch");
        PortraitYifanWangSmile = TryLoad(content, "Campaign/dialogue_portraits/yifanwang_smile");

        IsLoaded = true;
    }

    public Texture2D? GetTexture(string assetName)
    {
        if (string.IsNullOrWhiteSpace(assetName))
        {
            return null;
        }

        return _textures.TryGetValue(assetName, out Texture2D? texture) ? texture : null;
    }

    public Texture2D? GetBedwarsItemIcon(ItemType item, int swordLevel = 0)
    {
        return item switch
        {
            ItemType.Sword => swordLevel switch
            {
                >= 3 => IconDiamondSword ?? IconIronSword ?? IconStoneSword,
                2 => IconIronSword ?? IconStoneSword,
                _ => IconStoneSword
            },
            ItemType.Blocks => IconBlock,
            ItemType.BeaconKit => IconBeacon,
            ItemType.SpyDetector => IconSpyDetector,
            ItemType.GoldenApple => IconGoldenApple,
            ItemType.Scissors => IconScissors,
            ItemType.Bow => IconBow,
            ItemType.Tnt => IconTnt,
            ItemType.Fireball => IconFireball,
            _ => null
        };
    }

    public Texture2D? GetArmorIcon(int armorLevel)
    {
        return armorLevel switch
        {
            >= 2 => IconDiamondArmor ?? IconIronArmor,
            1 => IconIronArmor,
            _ => null
        };
    }

    public Texture2D? GetResourceIcon(ResourceKind kind)
    {
        return kind switch
        {
            ResourceKind.Iron => IconIronIngot,
            ResourceKind.Gold => IconGoldIngot,
            ResourceKind.Diamond => IconDiamond,
            _ => null
        };
    }

    public Texture2D? GetCampaignWeaponIcon(CampaignWeaponKind weapon)
    {
        return weapon switch
        {
            CampaignWeaponKind.StoneSword => IconStoneSword,
            CampaignWeaponKind.IronSword => IconIronSword ?? IconStoneSword,
            CampaignWeaponKind.DiamondSword => IconDiamondSword ?? IconIronSword ?? IconStoneSword,
            CampaignWeaponKind.Bow => IconBow,
            CampaignWeaponKind.Rifle => IconRifle ?? IconBow,
            CampaignWeaponKind.HeavyRifle => IconHeavyRifle ?? IconRifle ?? IconBow,
            _ => null
        };
    }

    public Texture2D? GetCampaignArmorIcon(CampaignArmorOption armor)
    {
        return armor switch
        {
            CampaignArmorOption.Iron => IconIronArmor,
            CampaignArmorOption.Diamond => IconDiamondArmor ?? IconIronArmor,
            _ => null
        };
    }

    public Texture2D? GetCampaignSupplyIcon(CampaignSupplyOption supply)
    {
        return supply switch
        {
            CampaignSupplyOption.Basic => IconSupplyCrate ?? IconGoldenApple,
            CampaignSupplyOption.Assault => IconSpeedPotion ?? IconSupplyCrate,
            CampaignSupplyOption.Heavy => IconTnt ?? IconSupplyCrate,
            _ => IconSupplyCrate
        };
    }

    public Texture2D? GetFactionEmblem(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => FactionLiquidators,
            RaidFaction.FurryGuard => FactionFurryGuard,
            RaidFaction.Scavengers => FactionScavengers,
            _ => null
        };
    }

    public Texture2D? GetCampaignLootSprite(RaidLootKind kind)
    {
        return kind switch
        {
            RaidLootKind.AloneDiary => LootAloneDiary,
            RaidLootKind.BuildingScreenshot => LootBuildingScreenshot,
            RaidLootKind.DataShard => LootDataShard,
            RaidLootKind.InsuranceLedger => LootInsuranceLedger ?? IconInsuranceVoucher,
            RaidLootKind.IpDatabase => LootIpDatabase,
            RaidLootKind.MachineryPart => LootMachineryPart,
            RaidLootKind.PhoneRecording => LootPhoneRecording,
            RaidLootKind.PirateCredential => LootPirateCredential,
            RaidLootKind.ServerLog => LootServerLog,
            RaidLootKind.TrainPart => LootTrainPart,
            RaidLootKind.Iron => IconIronIngot,
            RaidLootKind.Gold => IconGoldIngot,
            RaidLootKind.Diamond => IconDiamond,
            _ => null
        };
    }

    public Texture2D? GetPlayerModelSprite(PlayerModelKind model)
    {
        return model switch
        {
            PlayerModelKind.Vanguard => CharVanguard,
            PlayerModelKind.Shadow => CharShadow,
            PlayerModelKind.Engineer => CharEngineer,
            PlayerModelKind.Ranger => CharRanger,
            _ => CharVanguard
        };
    }

    public Texture2D? GetCampaignCharacterSprite(RaidFaction faction, bool isYifanWang = false)
    {
        if (isYifanWang)
        {
            return CharYifanWang;
        }

        return faction switch
        {
            RaidFaction.Auditors => CharAuditor,
            RaidFaction.FurryGuard => CharFurryGuard,
            RaidFaction.Scavengers => CharScavenger,
            _ => null
        };
    }

    public Texture2D? GetMerchantPortrait(CampaignMerchantType merchant)
    {
        return merchant switch
        {
            CampaignMerchantType.Armor => NpcMerchantArmor,
            CampaignMerchantType.Weapon => NpcMerchantWeapon,
            CampaignMerchantType.Items => NpcMerchantItems,
            CampaignMerchantType.BlackMarket => NpcMerchantBlackMarket,
            CampaignMerchantType.Supplier => NpcMerchantSupplier,
            _ => null
        };
    }

    public Texture2D? GetDialoguePortrait(CampaignDialogueSpeaker speaker, CampaignDialogueMood mood)
    {
        return speaker switch
        {
            CampaignDialogueSpeaker.Auditor => mood switch
            {
                CampaignDialogueMood.Serious => PortraitAuditorSerious ?? PortraitAuditorNeutral,
                CampaignDialogueMood.Cold => PortraitAuditorCold ?? PortraitAuditorNeutral,
                CampaignDialogueMood.Shocked => PortraitAuditorShocked ?? PortraitAuditorNeutral,
                _ => PortraitAuditorNeutral ?? PortraitAuditorSerious ?? PortraitAuditorCold ?? PortraitAuditorShocked
            },
            CampaignDialogueSpeaker.FurryGuard => mood switch
            {
                CampaignDialogueMood.Angry => PortraitFurryGuardAngry ?? PortraitFurryGuardNeutral,
                CampaignDialogueMood.Smirk => PortraitFurryGuardSmirk ?? PortraitFurryGuardNeutral,
                CampaignDialogueMood.Visor => PortraitFurryGuardVisor ?? PortraitFurryGuardNeutral,
                _ => PortraitFurryGuardNeutral ?? PortraitFurryGuardAngry ?? PortraitFurryGuardSmirk ?? PortraitFurryGuardVisor
            },
            CampaignDialogueSpeaker.Scavenger => mood switch
            {
                CampaignDialogueMood.Alert => PortraitScavengerAlert ?? PortraitScavengerNeutral,
                CampaignDialogueMood.Grin => PortraitScavengerGrin ?? PortraitScavengerNeutral,
                CampaignDialogueMood.Smirk => PortraitScavengerSmirk ?? PortraitScavengerNeutral,
                _ => PortraitScavengerNeutral ?? PortraitScavengerAlert ?? PortraitScavengerGrin ?? PortraitScavengerSmirk
            },
            CampaignDialogueSpeaker.YifanWang => mood switch
            {
                CampaignDialogueMood.Distressed => PortraitYifanWangDistressed ?? PortraitYifanWangTired,
                CampaignDialogueMood.Glitch => PortraitYifanWangGlitch ?? PortraitYifanWangTired,
                CampaignDialogueMood.Smile => PortraitYifanWangSmile ?? PortraitYifanWangTired,
                _ => PortraitYifanWangTired ?? PortraitYifanWangDistressed ?? PortraitYifanWangGlitch ?? PortraitYifanWangSmile
            },
            _ => null
        };
    }

    public void DrawPanel9Slice(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float opacity = 1f,
        Color? tint = null,
        int borderPixels = 20)
    {
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0f)
        {
            return;
        }

        if (Panel9Slice != null)
        {
            Texture2D tex = Panel9Slice;
            Color drawColor = UiTheme.WithAlpha(tint ?? Color.White, alpha);
            int srcBorder = Math.Clamp(borderPixels, 0, Math.Min(tex.Width / 2, tex.Height / 2));
            int dstBorder = Math.Min(srcBorder, Math.Min(bounds.Width / 2, bounds.Height / 2));

            if (srcBorder <= 0 || dstBorder <= 0)
            {
                spriteBatch.Draw(tex, bounds, drawColor);
                return;
            }

            int srcCenterW = tex.Width - srcBorder * 2;
            int srcCenterH = tex.Height - srcBorder * 2;
            int dstCenterW = bounds.Width - dstBorder * 2;
            int dstCenterH = bounds.Height - dstBorder * 2;

            int[] srcX = { 0, srcBorder, tex.Width - srcBorder };
            int[] srcW = { srcBorder, srcCenterW, srcBorder };
            int[] srcY = { 0, srcBorder, tex.Height - srcBorder };
            int[] srcH = { srcBorder, srcCenterH, srcBorder };

            int[] dstX = { bounds.X, bounds.X + dstBorder, bounds.Right - dstBorder };
            int[] dstW = { dstBorder, dstCenterW, dstBorder };
            int[] dstY = { bounds.Y, bounds.Y + dstBorder, bounds.Bottom - dstBorder };
            int[] dstH = { dstBorder, dstCenterH, dstBorder };

            for (int row = 0; row < 3; row++)
            {
                if (srcH[row] <= 0 || dstH[row] <= 0)
                {
                    continue;
                }

                for (int col = 0; col < 3; col++)
                {
                    if (srcW[col] <= 0 || dstW[col] <= 0)
                    {
                        continue;
                    }

                    Rectangle srcRect = new(srcX[col], srcY[row], srcW[col], srcH[row]);
                    Rectangle dstRect = new(dstX[col], dstY[row], dstW[col], dstH[row]);
                    spriteBatch.Draw(tex, dstRect, srcRect, drawColor);
                }
            }

            return;
        }

        Color fill = UiTheme.WithAlpha(tint ?? UiTheme.Panel, alpha * 0.94f);
        Color border = UiTheme.WithAlpha(UiTheme.Border, alpha);
        spriteBatch.Draw(fallbackPixel, bounds, fill);
        DrawRectBorder(spriteBatch, fallbackPixel, bounds, border, 1);
    }

    public void DrawMenuItem(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        bool selected,
        float opacity = 1f,
        Color? tint = null)
    {
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0f)
        {
            return;
        }

        Texture2D? texture = selected ? (MenuItemSelected ?? MenuItemNormal) : MenuItemNormal;
        if (texture != null)
        {
            Color drawColor = UiTheme.WithAlpha(tint ?? Color.White, alpha);
            spriteBatch.Draw(texture, bounds, drawColor);
            if (selected)
            {
                DrawSelectedMenuFx(spriteBatch, fallbackPixel, bounds, alpha);
            }
            return;
        }

        Color baseFill = selected ? UiTheme.PanelRaised : UiTheme.Panel;
        Color fill = UiTheme.WithAlpha(tint.HasValue ? UiTheme.Mix(baseFill, tint.Value, 0.35f) : baseFill, alpha * 0.92f);
        Color border = UiTheme.WithAlpha(selected ? UiTheme.Gold : UiTheme.Border, alpha);
        spriteBatch.Draw(fallbackPixel, bounds, fill);
        DrawRectBorder(spriteBatch, fallbackPixel, bounds, border, 1);

        if (selected && bounds.Width >= 4)
        {
            Rectangle accent = new(bounds.X, bounds.Y, 3, bounds.Height);
            spriteBatch.Draw(fallbackPixel, accent, UiTheme.WithAlpha(UiTheme.Gold, alpha));
            DrawSelectedMenuFx(spriteBatch, fallbackPixel, bounds, alpha);
        }
    }

    private void DrawSelectedMenuFx(SpriteBatch spriteBatch, Texture2D pixel, Rectangle bounds, float alpha)
    {
        float pulse = 0.5f + 0.5f * MathF.Sin(AnimationTime * 4.2f);

        // Soft pulsing gold rim glow
        Color rim = UiTheme.WithAlpha(UiTheme.TarnishedGold, alpha * (0.22f + 0.24f * pulse));
        spriteBatch.Draw(pixel, new Rectangle(bounds.X + 2, bounds.Y + 1, Math.Max(1, bounds.Width - 4), 1), rim);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X + 2, bounds.Bottom - 2, Math.Max(1, bounds.Width - 4), 1), rim);

        // Periodic diagonal-feel shimmer sweep across selected button
        float cycle = (AnimationTime * 0.55f) % 1.0f;
        if (cycle < 0.42f && bounds.Width > 32)
        {
            float sweepT = cycle / 0.42f;
            int bandW = Math.Clamp(bounds.Width / 5, 18, 56);
            int sweepX = bounds.X + (int)((bounds.Width + bandW) * sweepT) - bandW;
            int clipLeft = Math.Max(bounds.X + 2, sweepX);
            int clipRight = Math.Min(bounds.Right - 2, sweepX + bandW);
            if (clipRight > clipLeft)
            {
                float sheenAlpha = MathF.Sin(sweepT * MathF.PI) * 0.14f * alpha;
                spriteBatch.Draw(
                    pixel,
                    new Rectangle(clipLeft, bounds.Y + 2, clipRight - clipLeft, Math.Max(1, bounds.Height - 4)),
                    UiTheme.WithAlpha(UiTheme.BoneWhite, sheenAlpha));
            }
        }
    }

    public void DrawSlot(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        UiSlotStyle style,
        Texture2D? icon = null,
        float opacity = 1f,
        int iconPadding = 6,
        Color? iconTint = null)
    {
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0f)
        {
            return;
        }

        Texture2D? slotTexture = style switch
        {
            UiSlotStyle.Selected => SlotSelected ?? SlotNormal,
            UiSlotStyle.Soul => SlotSoul ?? SlotNormal,
            _ => SlotNormal
        };

        if (slotTexture != null)
        {
            spriteBatch.Draw(slotTexture, bounds, UiTheme.WithAlpha(Color.White, alpha));
        }
        else
        {
            Color fill = style == UiSlotStyle.Selected ? UiTheme.PanelRaised : UiTheme.Panel;
            Color border = style switch
            {
                UiSlotStyle.Selected => UiTheme.Gold,
                UiSlotStyle.Soul => UiTheme.Cyan,
                _ => UiTheme.Border
            };

            spriteBatch.Draw(fallbackPixel, bounds, UiTheme.WithAlpha(fill, alpha * 0.92f));
            DrawRectBorder(spriteBatch, fallbackPixel, bounds, UiTheme.WithAlpha(border, alpha), 1);
        }

        if (style != UiSlotStyle.Normal && bounds.Width >= 8 && bounds.Height >= 8)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(AnimationTime * 4.5f);
            Color glowColor = style == UiSlotStyle.Soul ? UiTheme.SoulCyan : UiTheme.TarnishedGold;
            DrawRectBorder(spriteBatch, fallbackPixel, bounds, UiTheme.WithAlpha(glowColor, alpha * (0.28f + 0.32f * pulse)), 1);
        }

        if (icon != null)
        {
            int pad = Math.Max(0, iconPadding);
            int maxPadX = Math.Max(0, (bounds.Width - 1) / 2);
            int maxPadY = Math.Max(0, (bounds.Height - 1) / 2);
            int padX = Math.Min(pad, maxPadX);
            int padY = Math.Min(pad, maxPadY);

            Rectangle iconBounds = new(
                bounds.X + padX,
                bounds.Y + padY,
                Math.Max(1, bounds.Width - padX * 2),
                Math.Max(1, bounds.Height - padY * 2));

            DrawIconFit(spriteBatch, icon, iconBounds, UiTheme.WithAlpha(iconTint ?? Color.White, alpha));
        }
    }

    public void DrawIconFit(SpriteBatch spriteBatch, Texture2D? icon, Rectangle bounds, Color tint)
    {
        if (icon == null || icon.Width <= 0 || icon.Height <= 0 || bounds.Width <= 0 || bounds.Height <= 0 || tint.A == 0)
        {
            return;
        }

        float scale = MathF.Min((float)bounds.Width / icon.Width, (float)bounds.Height / icon.Height);
        int drawW = Math.Max(1, (int)MathF.Round(icon.Width * scale));
        int drawH = Math.Max(1, (int)MathF.Round(icon.Height * scale));
        int drawX = bounds.X + (bounds.Width - drawW) / 2;
        int drawY = bounds.Y + (bounds.Height - drawH) / 2;

        spriteBatch.Draw(icon, new Rectangle(drawX, drawY, drawW, drawH), tint);
    }

    public void DrawHpBar(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float ratio,
        float opacity = 1f)
    {
        DrawMeterBar(spriteBatch, fallbackPixel, bounds, ratio, opacity, BarHpFull, BarHpFill, UiTheme.CrimsonBlood);
    }

    public void DrawHpBar(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float ratio,
        float trailRatio,
        float opacity)
    {
        DrawMeterBar(spriteBatch, fallbackPixel, bounds, ratio, opacity, BarHpFull, BarHpFill, UiTheme.CrimsonBlood);

        float clampedRatio = Math.Clamp(ratio, 0f, 1f);
        float clampedTrail = Math.Clamp(trailRatio, 0f, 1f);
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (clampedTrail > clampedRatio + 0.005f && bounds.Width > 6 && bounds.Height > 4 && alpha > 0.01f)
        {
            int insetX = Math.Max(2, bounds.Width / 40);
            int insetY = Math.Max(2, bounds.Height / 5);
            int innerW = Math.Max(1, bounds.Width - insetX * 2);
            int innerH = Math.Max(2, bounds.Height - insetY * 2);
            int startX = bounds.X + insetX + (int)(innerW * clampedRatio);
            int endX = bounds.X + insetX + (int)(innerW * clampedTrail);
            if (endX > startX)
            {
                spriteBatch.Draw(
                    fallbackPixel,
                    new Rectangle(startX, bounds.Y + insetY, endX - startX, innerH),
                    UiTheme.WithAlpha(UiTheme.TarnishedGold, alpha * 0.78f));
            }
        }
    }

    public void DrawBedBar(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float ratio,
        float opacity = 1f)
    {
        DrawMeterBar(spriteBatch, fallbackPixel, bounds, ratio, opacity, BarBedFull, BarBedFill, UiTheme.TarnishedGold);
    }

    public void DrawEventBanner(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float opacity = 1f,
        Color? tint = null)
    {
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0f)
        {
            return;
        }

        if (EventBanner != null)
        {
            spriteBatch.Draw(EventBanner, bounds, UiTheme.WithAlpha(tint ?? Color.White, alpha));
            return;
        }

        Color fill = UiTheme.WithAlpha(tint ?? UiTheme.Panel, alpha * 0.92f);
        Color accent = UiTheme.WithAlpha(UiTheme.Gold, alpha * 0.85f);
        spriteBatch.Draw(fallbackPixel, bounds, fill);
        spriteBatch.Draw(fallbackPixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), accent);
        spriteBatch.Draw(fallbackPixel, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), accent);
    }

    public void DrawEventBannerUnfurl(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float unfurlProgress,
        float opacity = 1f,
        Color? tint = null)
    {
        float alpha = Math.Clamp(opacity, 0f, 1f);
        float p = Math.Clamp(unfurlProgress, 0f, 1f);
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0f || p <= 0.001f)
        {
            return;
        }

        int drawW = Math.Max(2, (int)MathF.Round(bounds.Width * p));
        int drawX = bounds.X + (bounds.Width - drawW) / 2;
        Rectangle revealedBounds = new(drawX, bounds.Y, drawW, bounds.Height);

        if (EventBanner != null)
        {
            int srcW = Math.Max(1, (int)MathF.Round(EventBanner.Width * p));
            int srcX = (EventBanner.Width - srcW) / 2;
            Rectangle srcRect = new(srcX, 0, srcW, EventBanner.Height);
            spriteBatch.Draw(EventBanner, revealedBounds, srcRect, UiTheme.WithAlpha(tint ?? Color.White, alpha));
        }
        else
        {
            Color fill = UiTheme.WithAlpha(tint ?? UiTheme.Panel, alpha * 0.92f);
            Color accent = UiTheme.WithAlpha(UiTheme.Gold, alpha * 0.85f);
            spriteBatch.Draw(fallbackPixel, revealedBounds, fill);
            spriteBatch.Draw(fallbackPixel, new Rectangle(revealedBounds.X, revealedBounds.Y, revealedBounds.Width, 1), accent);
            spriteBatch.Draw(fallbackPixel, new Rectangle(revealedBounds.X, revealedBounds.Bottom - 1, revealedBounds.Width, 1), accent);
        }

        // Side fine gold-line glint while unfurling and subtle lingering shimmer
        float edgeGlow = p < 0.99f
            ? (0.45f + 0.55f * MathF.Sin(p * MathF.PI))
            : (0.28f + 0.16f * (0.5f + 0.5f * MathF.Sin(AnimationTime * 4f)));
        Color goldEdge = UiTheme.WithAlpha(UiTheme.TarnishedGold, alpha * edgeGlow);
        int edgeW = Math.Min(2, revealedBounds.Width);
        spriteBatch.Draw(fallbackPixel, new Rectangle(revealedBounds.X, revealedBounds.Y, edgeW, revealedBounds.Height), goldEdge);
        spriteBatch.Draw(fallbackPixel, new Rectangle(revealedBounds.Right - edgeW, revealedBounds.Y, edgeW, revealedBounds.Height), goldEdge);

        if (p < 0.99f)
        {
            Color coreGlint = UiTheme.WithAlpha(UiTheme.BoneWhite, alpha * edgeGlow * 0.72f);
            spriteBatch.Draw(fallbackPixel, new Rectangle(revealedBounds.X, revealedBounds.Y + 1, 1, Math.Max(1, revealedBounds.Height - 2)), coreGlint);
            spriteBatch.Draw(fallbackPixel, new Rectangle(revealedBounds.Right - 1, revealedBounds.Y + 1, 1, Math.Max(1, revealedBounds.Height - 2)), coreGlint);
        }
    }

    public void DrawCooldownWipe(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float remainingRatio,
        float readyFlash = 0f)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        float rem = Math.Clamp(remainingRatio, 0f, 1f);
        if (rem > 0.001f)
        {
            int maskH = Math.Max(1, (int)MathF.Round(bounds.Height * rem));
            int maskY = bounds.Bottom - maskH;
            spriteBatch.Draw(
                fallbackPixel,
                new Rectangle(bounds.X, maskY, bounds.Width, maskH),
                UiTheme.WithAlpha(UiTheme.VoidBlack, 0.64f));

            if (maskH < bounds.Height)
            {
                spriteBatch.Draw(
                    fallbackPixel,
                    new Rectangle(bounds.X, maskY, bounds.Width, 1),
                    UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.58f));
            }
        }

        float flash = Math.Clamp(readyFlash, 0f, 1f);
        if (flash > 0.001f)
        {
            spriteBatch.Draw(
                fallbackPixel,
                bounds,
                UiTheme.WithAlpha(UiTheme.TarnishedGold, flash * 0.34f));
            DrawRectBorder(
                spriteBatch,
                fallbackPixel,
                bounds,
                UiTheme.WithAlpha(UiTheme.BoneWhite, flash * 0.72f),
                1);
        }
    }

    public void DrawProgressBarWithShimmer(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float ratio,
        Color fillColor,
        float opacity = 1f)
    {
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0f)
        {
            return;
        }

        float r = Math.Clamp(ratio, 0f, 1f);
        spriteBatch.Draw(fallbackPixel, bounds, UiTheme.WithAlpha(UiTheme.VoidBlack, alpha * 0.88f));

        int inset = bounds.Width > 2 && bounds.Height > 2 ? 1 : 0;
        int innerX = bounds.X + inset;
        int innerY = bounds.Y + inset;
        int innerW = Math.Max(1, bounds.Width - inset * 2);
        int innerH = Math.Max(1, bounds.Height - inset * 2);
        int fillW = Math.Clamp((int)MathF.Round(innerW * r), 0, innerW);

        if (fillW > 0)
        {
            Rectangle fillRect = new(innerX, innerY, fillW, innerH);
            spriteBatch.Draw(fallbackPixel, fillRect, UiTheme.WithAlpha(fillColor, alpha));
            spriteBatch.Draw(
                fallbackPixel,
                new Rectangle(innerX, innerY, fillW, 1),
                UiTheme.WithAlpha(UiTheme.BoneWhite, alpha * 0.22f));

            // Flowing shimmer scan band across the filled portion
            float sweepT = (AnimationTime * 0.95f) % 1.0f;
            int bandW = Math.Clamp(innerW / 5, 14, 48);
            int sweepX = innerX + (int)((innerW + bandW) * sweepT) - bandW;
            int clipLeft = Math.Max(innerX, sweepX);
            int clipRight = Math.Min(innerX + fillW, sweepX + bandW);
            if (clipRight > clipLeft)
            {
                spriteBatch.Draw(
                    fallbackPixel,
                    new Rectangle(clipLeft, innerY, clipRight - clipLeft, innerH),
                    UiTheme.WithAlpha(UiTheme.BoneWhite, alpha * 0.26f));

                int coreW = Math.Max(2, bandW / 3);
                int coreLeft = Math.Max(innerX, sweepX + (bandW - coreW) / 2);
                int coreRight = Math.Min(innerX + fillW, coreLeft + coreW);
                if (coreRight > coreLeft)
                {
                    spriteBatch.Draw(
                        fallbackPixel,
                        new Rectangle(coreLeft, innerY, coreRight - coreLeft, innerH),
                        UiTheme.WithAlpha(UiTheme.BoneWhite, alpha * 0.40f));
                }
            }
        }

        DrawRectBorder(spriteBatch, fallbackPixel, bounds, UiTheme.WithAlpha(UiTheme.Border, alpha * 0.9f), 1);

        // Completion glow diffusion
        if (r >= 0.995f)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(AnimationTime * 9f);
            Rectangle glow1 = new(bounds.X - 2, bounds.Y - 2, bounds.Width + 4, bounds.Height + 4);
            Rectangle glow2 = new(bounds.X - 4, bounds.Y - 4, bounds.Width + 8, bounds.Height + 8);
            DrawRectBorder(spriteBatch, fallbackPixel, glow1, UiTheme.WithAlpha(UiTheme.TarnishedGold, alpha * (0.30f + 0.25f * pulse)), 2);
            DrawRectBorder(spriteBatch, fallbackPixel, glow2, UiTheme.WithAlpha(UiTheme.BoneWhite, alpha * (0.16f + 0.16f * pulse)), 1);
        }
    }

    public void DrawSceneTransitionCurtain(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        int screenWidth,
        int screenHeight,
        float alpha,
        float lineProgress)
    {
        float a = Math.Clamp(alpha, 0f, 1f);
        float lp = Math.Clamp(lineProgress, 0f, 1f);
        if (screenWidth <= 0 || screenHeight <= 0 || (a <= 0.001f && lp <= 0.001f))
        {
            return;
        }

        if (a > 0.001f)
        {
            spriteBatch.Draw(
                fallbackPixel,
                new Rectangle(0, 0, screenWidth, screenHeight),
                UiTheme.WithAlpha(UiTheme.VoidBlack, a));
        }

        if (lp > 0.001f)
        {
            int lineW = Math.Max(2, (int)MathF.Round(screenWidth * lp));
            int lineX = (screenWidth - lineW) / 2;
            int centerY = screenHeight / 2;
            float lineAlpha = Math.Clamp(Math.Max(a, lp * 0.65f), 0f, 1f);

            spriteBatch.Draw(
                fallbackPixel,
                new Rectangle(lineX, centerY - 3, lineW, 6),
                UiTheme.WithAlpha(UiTheme.TarnishedGold, lineAlpha * 0.22f));
            spriteBatch.Draw(
                fallbackPixel,
                new Rectangle(lineX, centerY - 1, lineW, 2),
                UiTheme.WithAlpha(UiTheme.TarnishedGold, lineAlpha * 0.92f));

            int coreW = Math.Max(2, lineW / 3);
            int coreX = (screenWidth - coreW) / 2;
            spriteBatch.Draw(
                fallbackPixel,
                new Rectangle(coreX, centerY, coreW, 1),
                UiTheme.WithAlpha(UiTheme.BoneWhite, lineAlpha * 0.78f));
        }
    }

    public void DrawLowHealthVignette(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        int screenWidth,
        int screenHeight,
        float hpRatio,
        float opacity = 1f)
    {
        float hp = Math.Clamp(hpRatio, 0f, 1f);
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (hp >= 0.30f || alpha <= 0.001f || screenWidth <= 0 || screenHeight <= 0)
        {
            return;
        }

        float severity = Math.Clamp((0.30f - hp) / 0.30f, 0f, 1f);
        float beatPhase = (AnimationTime * (1.4f + severity * 0.9f)) % 1.0f;
        float pulse1 = MathF.Exp(-MathF.Pow((beatPhase - 0.14f) * 11f, 2f));
        float pulse2 = 0.65f * MathF.Exp(-MathF.Pow((beatPhase - 0.34f) * 12f, 2f));
        float heartbeat = 0.35f + 0.65f * Math.Clamp(pulse1 + pulse2, 0f, 1f);
        float baseAlpha = alpha * (0.18f + 0.34f * severity) * heartbeat;

        int maxDepthX = Math.Max(24, (int)(screenWidth * (0.06f + 0.05f * severity)));
        int maxDepthY = Math.Max(20, (int)(screenHeight * (0.07f + 0.05f * severity)));
        const int Layers = 6;
        for (int i = 0; i < Layers; i++)
        {
            float t = (float)(i + 1) / Layers;
            int depthX = Math.Max(2, (int)MathF.Round(maxDepthX * (1f - (float)i / Layers)));
            int depthY = Math.Max(2, (int)MathF.Round(maxDepthY * (1f - (float)i / Layers)));
            float layerAlpha = baseAlpha * (t * t) * 0.42f;
            Color c = UiTheme.WithAlpha(UiTheme.CrimsonBlood, layerAlpha);

            spriteBatch.Draw(fallbackPixel, new Rectangle(0, 0, screenWidth, depthY), c);
            spriteBatch.Draw(fallbackPixel, new Rectangle(0, screenHeight - depthY, screenWidth, depthY), c);
            spriteBatch.Draw(fallbackPixel, new Rectangle(0, depthY, depthX, Math.Max(0, screenHeight - depthY * 2)), c);
            spriteBatch.Draw(fallbackPixel, new Rectangle(screenWidth - depthX, depthY, depthX, Math.Max(0, screenHeight - depthY * 2)), c);
        }
    }

    public void DrawDialogueBox(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        TextRenderer font,
        int screenWidth,
        int screenHeight,
        CampaignDialogueLine line,
        string? hintText = null,
        float opacity = 1f,
        int visibleChars = int.MaxValue,
        float enterProgress = 1f)
    {
        if (spriteBatch == null || fallbackPixel == null || font == null || line == null || screenWidth <= 0 || screenHeight <= 0)
        {
            return;
        }

        float enter = Math.Clamp(enterProgress, 0f, 1f);
        float alpha = Math.Clamp(opacity, 0f, 1f) * enter;
        if (alpha <= 0f)
        {
            return;
        }

        float uiScale = Math.Clamp(MathF.Min(screenWidth / 1280f, screenHeight / 720f), 0.7f, 1.35f);
        int slideY = (int)MathF.Round((1f - enter) * 22f * uiScale);
        int portraitSlideX = (int)MathF.Round((1f - enter) * 38f * uiScale);
        int boxHeight = Math.Clamp((int)MathF.Round(156f * uiScale), 116, Math.Max(116, screenHeight - 32));
        int bottomMargin = Math.Max(10, (int)MathF.Round(22f * uiScale));
        int sideMarginTotal = (int)MathF.Round(180f * uiScale);
        int boxWidth = Math.Clamp(screenWidth - sideMarginTotal, Math.Min(360, screenWidth - 24), screenWidth - 24);
        int leftBias = (int)MathF.Round(16f * uiScale);
        int boxX = Math.Max(12, (screenWidth - boxWidth) / 2 - leftBias);
        int boxY = Math.Max(12, screenHeight - bottomMargin - boxHeight) + slideY;
        Rectangle boxBounds = new(boxX, boxY, boxWidth, boxHeight);

        // Bottom-right pop-out anime portrait (220x220 at 1280x720, bottom aligned with dialogue box)
        int maxPortraitSize = Math.Max(96, Math.Min(screenHeight - bottomMargin - 8, (int)MathF.Round(boxWidth * 0.34f)));
        int portraitSize = Math.Clamp((int)MathF.Round(220f * uiScale), 96, maxPortraitSize);
        int portraitOverhangRight = (int)MathF.Round(18f * uiScale);
        int portraitX = Math.Clamp(
            boxBounds.Right - portraitSize + portraitOverhangRight,
            boxBounds.X + Math.Max(120, boxBounds.Width / 2),
            Math.Max(12, screenWidth - portraitSize - 12)) + portraitSlideX;
        int portraitY = Math.Max(8, boxBounds.Bottom - portraitSize);
        Rectangle portraitBounds = new(portraitX, portraitY, portraitSize, portraitSize);

        Color speakerAccent = GetSpeakerAccentColor(line.Speaker);

        // 1. Soft shadow & dark backing behind the 9-slice dialogue box
        Rectangle boxShadow = new(boxBounds.X + 4, boxBounds.Y + 5, boxBounds.Width, boxBounds.Height);
        spriteBatch.Draw(fallbackPixel, boxShadow, UiTheme.WithAlpha(UiTheme.VoidBlack, alpha * 0.52f));
        spriteBatch.Draw(fallbackPixel, boxBounds, UiTheme.WithAlpha(UiTheme.VoidBlack, alpha * 0.88f));
        DrawPanel9Slice(spriteBatch, fallbackPixel, boxBounds, alpha * 0.96f);

        // Subtle inner top accent bar
        int accentBarInset = Math.Max(6, (int)MathF.Round(10f * uiScale));
        int accentBarWidth = Math.Max(1, boxBounds.Width - accentBarInset * 2);
        spriteBatch.Draw(
            fallbackPixel,
            new Rectangle(boxBounds.X + accentBarInset, boxBounds.Y + 2, accentBarWidth, 1),
            UiTheme.WithAlpha(speakerAccent, alpha * 0.45f));

        // 2. Left-side text region (strictly bounded left of portrait)
        int padX = Math.Max(14, (int)MathF.Round(26f * uiScale));
        int padTop = Math.Max(10, (int)MathF.Round(16f * uiScale));
        int padBottom = Math.Max(8, (int)MathF.Round(12f * uiScale));
        int portraitGap = Math.Max(14, (int)MathF.Round(22f * uiScale));
        int textLeft = boxBounds.X + padX;
        int textRight = Math.Max(textLeft + 80, portraitBounds.X - portraitGap);
        int textWidth = textRight - textLeft;

        // Speaker nameplate
        float titleScale = 0.95f * uiScale;
        string speakerTitle = string.IsNullOrWhiteSpace(line.SpeakerTitle) ? "UNKNOWN" : line.SpeakerTitle;
        int titleY = boxBounds.Y + padTop;
        int nameplateBarH = Math.Max(16, (int)MathF.Round(22f * uiScale));
        spriteBatch.Draw(
            fallbackPixel,
            new Rectangle(textLeft, titleY + 1, Math.Max(2, (int)MathF.Round(3f * uiScale)), nameplateBarH),
            UiTheme.WithAlpha(speakerAccent, alpha));

        int titleTextX = textLeft + Math.Max(8, (int)MathF.Round(11f * uiScale));
        float titleMaxWidth = MathF.Max(40f, textRight - titleTextX);
        font.DrawFitted(
            spriteBatch,
            speakerTitle,
            new Vector2(titleTextX, titleY),
            titleMaxWidth,
            titleScale,
            UiTheme.WithAlpha(speakerAccent, alpha),
            centered: false,
            shadow: true);

        Vector2 titleSize = font.Measure(speakerTitle, titleScale);
        int dividerY = titleY + Math.Max(nameplateBarH, (int)MathF.Ceiling(titleSize.Y)) + Math.Max(5, (int)MathF.Round(7f * uiScale));
        spriteBatch.Draw(
            fallbackPixel,
            new Rectangle(textLeft, dividerY, textWidth, 1),
            UiTheme.WithAlpha(UiTheme.Border, alpha * 0.65f));
        int accentSegmentW = Math.Min(textWidth, Math.Max(64, (int)MathF.Round(titleSize.X) + 28));
        spriteBatch.Draw(
            fallbackPixel,
            new Rectangle(textLeft, dividerY, accentSegmentW, 1),
            UiTheme.WithAlpha(speakerAccent, alpha * 0.85f));

        // Bottom-left hint text
        float hintScale = 0.68f * uiScale;
        int hintTopY = boxBounds.Bottom - padBottom;
        if (!string.IsNullOrWhiteSpace(hintText))
        {
            Vector2 hintSize = font.Measure(hintText, hintScale);
            int hintHeight = Math.Max(14, (int)MathF.Ceiling(hintSize.Y));
            hintTopY = boxBounds.Bottom - padBottom - hintHeight;
            font.DrawFitted(
                spriteBatch,
                hintText,
                new Vector2(textLeft, hintTopY),
                textWidth,
                hintScale,
                UiTheme.WithAlpha(UiTheme.TextMuted, alpha * 0.92f),
                centered: false,
                shadow: true);
        }

        // Body text with CJK/English width-aware wrapping + optional typewriter reveal
        float bodyScale = 0.85f * uiScale;
        int bodyStartY = dividerY + Math.Max(7, (int)MathF.Round(10f * uiScale));
        int bodyBottomLimit = hintTopY - Math.Max(4, (int)MathF.Round(6f * uiScale));
        string rawBody = line.Text ?? string.Empty;
        string displayBody = visibleChars >= rawBody.Length
            ? rawBody
            : rawBody.Substring(0, Math.Max(0, visibleChars));
        bool typingActive = visibleChars < rawBody.Length;
        List<string> wrappedLines = WrapTextByWidth(font, displayBody, bodyScale, textWidth);
        int lineHeight = Math.Max(
            (int)MathF.Ceiling(font.Measure("汉Ag", bodyScale).Y) + Math.Max(3, (int)MathF.Round(5f * uiScale)),
            (int)MathF.Round(24f * uiScale));

        int cursorY = bodyStartY;
        Color bodyColor = UiTheme.WithAlpha(UiTheme.BoneWhite, alpha);
        for (int i = 0; i < wrappedLines.Count; i++)
        {
            if (cursorY + lineHeight - 4 > bodyBottomLimit && i > 0)
            {
                break;
            }

            string renderLine = wrappedLines[i];
            if (typingActive && i == wrappedLines.Count - 1 && (int)(AnimationTime * 8f) % 2 == 0)
            {
                renderLine += "_";
            }

            font.Draw(
                spriteBatch,
                renderLine,
                new Vector2(textLeft, cursorY),
                bodyScale,
                bodyColor,
                centered: false,
                shadow: true);
            cursorY += lineHeight;
        }

        // 3. Pop-out portrait frame (VoidBlack backing + TarnishedGold fine border)
        Rectangle portraitShadow = new(portraitBounds.X + 4, portraitBounds.Y + 5, portraitBounds.Width, portraitBounds.Height);
        spriteBatch.Draw(fallbackPixel, portraitShadow, UiTheme.WithAlpha(UiTheme.VoidBlack, alpha * 0.62f));
        spriteBatch.Draw(fallbackPixel, portraitBounds, UiTheme.WithAlpha(UiTheme.VoidBlack, alpha * 0.95f));

        int portraitInset = 3;
        Rectangle portraitInner = new(
            portraitBounds.X + portraitInset,
            portraitBounds.Y + portraitInset,
            Math.Max(1, portraitBounds.Width - portraitInset * 2),
            Math.Max(1, portraitBounds.Height - portraitInset * 2));

        // Mood-driven portrait micro-motion
        int moodOffsetX = 0;
        int moodOffsetY = 0;
        bool isGlitchBurst = false;
        int glitchShiftX = 0;
        switch (line.Mood)
        {
            case CampaignDialogueMood.Shocked:
            case CampaignDialogueMood.Angry:
            {
                float amp = line.Mood == CampaignDialogueMood.Shocked ? 2.4f : 1.9f;
                moodOffsetX = (int)MathF.Round(MathF.Sin(AnimationTime * 54f) * amp * uiScale);
                moodOffsetY = (int)MathF.Round(MathF.Cos(AnimationTime * 47f) * (amp * 0.65f) * uiScale);
                break;
            }
            case CampaignDialogueMood.Glitch:
            {
                moodOffsetY = (int)MathF.Round(MathF.Sin(AnimationTime * 2.8f) * 2f * uiScale);
                float glitchCycle = (AnimationTime * 1.35f) % 1.0f;
                if (glitchCycle < 0.14f || (glitchCycle > 0.48f && glitchCycle < 0.56f))
                {
                    isGlitchBurst = true;
                    glitchShiftX = Math.Max(2, (int)MathF.Round((3f + 2f * MathF.Sin(AnimationTime * 91f)) * uiScale));
                    moodOffsetX = (int)MathF.Round(MathF.Sin(AnimationTime * 73f) * 2f * uiScale);
                }
                break;
            }
            default:
            {
                float breathAmp = typingActive ? 2.3f : 2.0f;
                moodOffsetY = (int)MathF.Round(MathF.Sin(AnimationTime * 2.8f) * breathAmp * uiScale);
                break;
            }
        }

        Rectangle animatedPortraitInner = new(
            portraitInner.X + moodOffsetX,
            portraitInner.Y + moodOffsetY,
            portraitInner.Width,
            portraitInner.Height);

        Texture2D? portrait = GetDialoguePortrait(line.Speaker, line.Mood);
        if (portrait != null)
        {
            if (isGlitchBurst)
            {
                Rectangle cyanGhost = new(
                    animatedPortraitInner.X - glitchShiftX,
                    animatedPortraitInner.Y,
                    animatedPortraitInner.Width,
                    animatedPortraitInner.Height);
                Rectangle redGhost = new(
                    animatedPortraitInner.X + glitchShiftX,
                    animatedPortraitInner.Y,
                    animatedPortraitInner.Width,
                    animatedPortraitInner.Height);
                DrawIconFit(spriteBatch, portrait, cyanGhost, UiTheme.WithAlpha(UiTheme.SoulCyan, alpha * 0.55f));
                DrawIconFit(spriteBatch, portrait, redGhost, UiTheme.WithAlpha(UiTheme.CrimsonBlood, alpha * 0.55f));
            }

            DrawIconFit(spriteBatch, portrait, animatedPortraitInner, UiTheme.WithAlpha(Color.White, alpha));
        }
        else
        {
            DrawDialoguePortraitFallback(spriteBatch, font, line.Speaker, speakerTitle, animatedPortraitInner, speakerAccent, uiScale, alpha);
        }

        DrawRectBorder(spriteBatch, fallbackPixel, portraitBounds, UiTheme.WithAlpha(UiTheme.TarnishedGold, alpha * 0.92f), 2);
        if (portraitBounds.Width > 6 && portraitBounds.Height > 6)
        {
            Rectangle innerFrame = new(
                portraitBounds.X + 2,
                portraitBounds.Y + 2,
                portraitBounds.Width - 4,
                portraitBounds.Height - 4);
            DrawRectBorder(spriteBatch, fallbackPixel, innerFrame, UiTheme.WithAlpha(UiTheme.VoidBlack, alpha * 0.7f), 1);
        }

        // Subtle speaker-colored top-left & bottom-right corner accents on portrait frame
        int cornerLen = Math.Max(10, (int)MathF.Round(16f * uiScale));
        Color cornerColor = UiTheme.WithAlpha(speakerAccent, alpha * 0.9f);
        spriteBatch.Draw(fallbackPixel, new Rectangle(portraitBounds.X, portraitBounds.Y, cornerLen, 2), cornerColor);
        spriteBatch.Draw(fallbackPixel, new Rectangle(portraitBounds.X, portraitBounds.Y, 2, cornerLen), cornerColor);
        spriteBatch.Draw(fallbackPixel, new Rectangle(portraitBounds.Right - cornerLen, portraitBounds.Bottom - 2, cornerLen, 2), cornerColor);
        spriteBatch.Draw(fallbackPixel, new Rectangle(portraitBounds.Right - 2, portraitBounds.Bottom - cornerLen, 2, cornerLen), cornerColor);
    }

    public void Dispose()
    {
        // Textures loaded via ContentManager are owned by ContentManager.Unload();
        // clear references only without calling Texture2D.Dispose().
        _textures.Clear();
        IsLoaded = false;

        BarHpFull = null;
        BarHpFill = null;
        BarBedFull = null;
        BarBedFill = null;
        EventBanner = null;
        SlotNormal = null;
        SlotSelected = null;
        SlotSoul = null;
        MenuItemNormal = null;
        MenuItemSelected = null;
        Panel9Slice = null;

        IconStoneSword = null;
        IconIronSword = null;
        IconDiamondSword = null;
        IconIronArmor = null;
        IconDiamondArmor = null;
        IconBow = null;
        IconArrows = null;
        IconTnt = null;
        IconFireball = null;
        IconGoldenApple = null;
        IconSpeedPotion = null;
        IconScissors = null;
        IconBlock = null;
        IconBeacon = null;
        IconSpyMask = null;
        IconSpyDetector = null;
        IconBedCrest = null;
        IconIronIngot = null;
        IconGoldIngot = null;
        IconDiamond = null;
        IconRifle = null;
        IconHeavyRifle = null;
        IconSupplyCrate = null;
        IconInsuranceVoucher = null;

        FactionLiquidators = null;
        FactionFurryGuard = null;
        FactionScavengers = null;

        LootAloneDiary = null;
        LootBuildingScreenshot = null;
        LootDataShard = null;
        LootInsuranceLedger = null;
        LootIpDatabase = null;
        LootMachineryPart = null;
        LootPhoneRecording = null;
        LootPirateCredential = null;
        LootServerLog = null;
        LootTrainPart = null;

        CharVanguard = null;
        CharShadow = null;
        CharEngineer = null;
        CharRanger = null;

        CharAuditor = null;
        CharFurryGuard = null;
        CharScavenger = null;
        CharYifanWang = null;

        NpcMerchantArmor = null;
        NpcMerchantWeapon = null;
        NpcMerchantItems = null;
        NpcMerchantBlackMarket = null;
        NpcMerchantSupplier = null;

        PortraitAuditorNeutral = null;
        PortraitAuditorSerious = null;
        PortraitAuditorCold = null;
        PortraitAuditorShocked = null;
        PortraitFurryGuardNeutral = null;
        PortraitFurryGuardAngry = null;
        PortraitFurryGuardSmirk = null;
        PortraitFurryGuardVisor = null;
        PortraitScavengerNeutral = null;
        PortraitScavengerAlert = null;
        PortraitScavengerGrin = null;
        PortraitScavengerSmirk = null;
        PortraitYifanWangTired = null;
        PortraitYifanWangDistressed = null;
        PortraitYifanWangGlitch = null;
        PortraitYifanWangSmile = null;
    }

    private Texture2D? TryLoad(ContentManager content, string assetName)
    {
        try
        {
            Texture2D texture = content.Load<Texture2D>(assetName);
            _textures[assetName] = texture;
            return texture;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[UiSkin] Failed to load '{assetName}': {ex.Message}");
            _textures[assetName] = null;
            return null;
        }
    }

    private static void DrawMeterBar(
        SpriteBatch spriteBatch,
        Texture2D fallbackPixel,
        Rectangle bounds,
        float ratio,
        float opacity,
        Texture2D? frameTexture,
        Texture2D? fillTexture,
        Color fallbackFillColor)
    {
        float alpha = Math.Clamp(opacity, 0f, 1f);
        if (bounds.Width <= 0 || bounds.Height <= 0 || alpha <= 0f)
        {
            return;
        }

        float clampedRatio = Math.Clamp(ratio, 0f, 1f);

        if (frameTexture != null)
        {
            spriteBatch.Draw(frameTexture, bounds, UiTheme.WithAlpha(Color.White, alpha));
        }
        else
        {
            spriteBatch.Draw(fallbackPixel, bounds, UiTheme.WithAlpha(UiTheme.VoidBlack, alpha * 0.9f));
        }

        if (clampedRatio > 0f)
        {
            if (fillTexture != null)
            {
                int srcW = Math.Clamp((int)MathF.Round(fillTexture.Width * clampedRatio), 0, fillTexture.Width);
                int dstW = Math.Clamp((int)MathF.Round(bounds.Width * clampedRatio), 0, bounds.Width);
                if (srcW > 0 && dstW > 0)
                {
                    Rectangle srcRect = new(0, 0, srcW, fillTexture.Height);
                    Rectangle dstRect = new(bounds.X, bounds.Y, dstW, bounds.Height);
                    spriteBatch.Draw(fillTexture, dstRect, srcRect, UiTheme.WithAlpha(Color.White, alpha));
                }
            }
            else
            {
                int inset = bounds.Width > 2 && bounds.Height > 2 ? 1 : 0;
                int innerW = bounds.Width - inset * 2;
                int innerH = bounds.Height - inset * 2;
                int fillW = Math.Clamp((int)MathF.Round(innerW * clampedRatio), 0, innerW);
                if (fillW > 0 && innerH > 0)
                {
                    Rectangle fillRect = new(bounds.X + inset, bounds.Y + inset, fillW, innerH);
                    spriteBatch.Draw(fallbackPixel, fillRect, UiTheme.WithAlpha(fallbackFillColor, alpha));
                }
            }
        }

        if (frameTexture == null)
        {
            DrawRectBorder(spriteBatch, fallbackPixel, bounds, UiTheme.WithAlpha(UiTheme.Border, alpha), 1);
        }
    }

    private static void DrawRectBorder(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle bounds,
        Color color,
        int thickness)
    {
        if (thickness <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        int t = Math.Min(thickness, Math.Min(bounds.Width, bounds.Height));
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, t), color);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Bottom - t, bounds.Width, t), color);
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, t, bounds.Height), color);
        spriteBatch.Draw(pixel, new Rectangle(bounds.Right - t, bounds.Y, t, bounds.Height), color);
    }

    private static Color GetSpeakerAccentColor(CampaignDialogueSpeaker speaker)
    {
        return speaker switch
        {
            CampaignDialogueSpeaker.Auditor => UiTheme.SoulCyan,
            CampaignDialogueSpeaker.FurryGuard => UiTheme.TarnishedGold,
            CampaignDialogueSpeaker.Scavenger => UiTheme.TarnishedGold,
            CampaignDialogueSpeaker.YifanWang => UiTheme.SoulCyan,
            _ => UiTheme.TarnishedGold
        };
    }

    private void DrawDialoguePortraitFallback(
        SpriteBatch spriteBatch,
        TextRenderer font,
        CampaignDialogueSpeaker speaker,
        string speakerTitle,
        Rectangle bounds,
        Color accent,
        float uiScale,
        float alpha)
    {
        Texture2D? emblem = speaker switch
        {
            CampaignDialogueSpeaker.Auditor => FactionLiquidators,
            CampaignDialogueSpeaker.FurryGuard => FactionFurryGuard,
            CampaignDialogueSpeaker.Scavenger => FactionScavengers,
            _ => null
        };

        if (emblem != null)
        {
            int pad = Math.Max(12, bounds.Width / 6);
            Rectangle emblemRect = new(
                bounds.X + pad,
                bounds.Y + pad,
                Math.Max(1, bounds.Width - pad * 2),
                Math.Max(1, bounds.Height - pad * 2));
            DrawIconFit(spriteBatch, emblem, emblemRect, UiTheme.WithAlpha(Color.White, alpha * 0.85f));
            return;
        }

        string initial = string.IsNullOrWhiteSpace(speakerTitle) ? "?" : speakerTitle.Substring(0, 1);
        font.Draw(
            spriteBatch,
            initial,
            new Vector2(bounds.Center.X, bounds.Center.Y),
            2.1f * uiScale,
            UiTheme.WithAlpha(accent, alpha * 0.85f),
            centered: true,
            shadow: true);
    }

    private static List<string> WrapTextByWidth(TextRenderer font, string text, float scale, float maxWidth)
    {
        List<string> lines = new();
        if (string.IsNullOrEmpty(text))
        {
            return lines;
        }

        if (maxWidth <= 8f)
        {
            lines.Add(text);
            return lines;
        }

        string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] paragraphs = normalized.Split('\n');

        foreach (string paragraph in paragraphs)
        {
            if (paragraph.Length == 0)
            {
                lines.Add(string.Empty);
                continue;
            }

            string current = string.Empty;
            int index = 0;
            while (index < paragraph.Length)
            {
                char ch = paragraph[index];
                if (ch <= 127 && !char.IsWhiteSpace(ch))
                {
                    int wordEnd = index + 1;
                    while (wordEnd < paragraph.Length && paragraph[wordEnd] <= 127 && !char.IsWhiteSpace(paragraph[wordEnd]))
                    {
                        wordEnd++;
                    }

                    string word = paragraph.Substring(index, wordEnd - index);
                    string candidate = current + word;
                    if (current.Length > 0 && font.Measure(candidate, scale).X > maxWidth)
                    {
                        lines.Add(current.TrimEnd());
                        current = string.Empty;
                    }

                    if (font.Measure(current + word, scale).X <= maxWidth)
                    {
                        current += word;
                        index = wordEnd;
                        continue;
                    }

                    // Single ASCII word exceeds maxWidth: wrap character by character
                    foreach (char wordChar in word)
                    {
                        string nextCandidate = current + wordChar;
                        if (current.Length > 0 && font.Measure(nextCandidate, scale).X > maxWidth)
                        {
                            lines.Add(current);
                            current = wordChar.ToString();
                        }
                        else
                        {
                            current = nextCandidate;
                        }
                    }

                    index = wordEnd;
                    continue;
                }

                if (char.IsWhiteSpace(ch) && current.Length == 0)
                {
                    index++;
                    continue;
                }

                string nextLine = current + ch;
                if (current.Length > 0 && font.Measure(nextLine, scale).X > maxWidth)
                {
                    lines.Add(current.TrimEnd());
                    current = char.IsWhiteSpace(ch) ? string.Empty : ch.ToString();
                }
                else
                {
                    current = nextLine;
                }

                index++;
            }

            if (current.Length > 0)
            {
                lines.Add(current.TrimEnd());
            }
        }

        return lines;
    }
}
