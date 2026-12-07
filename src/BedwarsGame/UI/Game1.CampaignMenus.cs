using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BedwarsGame;

public partial class Game1 : Game
{
    private IReadOnlyList<CampaignDialogueLine>? _campaignDialogueLines;
    private int _campaignDialogueIndex;
    private float _campaignFactionLiftLastTime = -1f;

    private void StartCampaignDialogue(IReadOnlyList<CampaignDialogueLine>? lines)
    {
        if (lines == null || lines.Count == 0)
        {
            _campaignDialogueLines = null;
            _campaignDialogueIndex = 0;
            return;
        }

        _campaignDialogueLines = lines;
        _campaignDialogueIndex = 0;
        _uiAnim.ResetDialogueReveal();
    }

    private void CloseCampaignDialogue()
    {
        _campaignDialogueLines = null;
        _campaignDialogueIndex = 0;
    }

    private bool UpdateCampaignDialogue(KeyboardState keyboard, MouseState mouse)
    {
        if (_campaignDialogueLines == null || _campaignDialogueLines.Count == 0)
        {
            _campaignDialogueLines = null;
            _campaignDialogueIndex = 0;
            return false;
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            CloseCampaignDialogue();
            MenuAudio.PlayBack();
            return true;
        }

        if (WasPressed(keyboard, Keys.Space) ||
            WasPressed(keyboard, Keys.Enter) ||
            WasLeftMousePressed(mouse))
        {
            int curIdx = Math.Clamp(_campaignDialogueIndex, 0, _campaignDialogueLines.Count - 1);
            int totalChars = (_campaignDialogueLines[curIdx].Text ?? string.Empty).Length;
            if (!_uiAnim.IsDialogueFullyRevealed(totalChars))
            {
                _uiAnim.CompleteDialogueReveal();
                return true;
            }

            _campaignDialogueIndex++;
            if (_campaignDialogueIndex >= _campaignDialogueLines.Count)
            {
                CloseCampaignDialogue();
                MenuAudio.PlayConfirm();
            }
            else
            {
                _uiAnim.ResetDialogueReveal();
                MenuAudio.PlayMove();
            }
            return true;
        }

        return true;
    }

    private void DrawCampaignDialogueOverlay()
    {
        if (_campaignDialogueLines == null || _campaignDialogueLines.Count == 0)
        {
            return;
        }

        int index = Math.Clamp(_campaignDialogueIndex, 0, _campaignDialogueLines.Count - 1);
        CampaignDialogueLine currentLine = _campaignDialogueLines[index];
        int totalChars = (currentLine.Text ?? string.Empty).Length;
        int visibleChars = _uiAnim.GetDialogueVisibleChars(totalChars);
        string hint = $"[{index + 1}/{_campaignDialogueLines.Count}] [Space / 左键] 继续 · [Esc] 跳过";
        _uiSkin.DrawDialogueBox(
            _spriteBatch,
            _pixel,
            _font,
            ScreenWidth,
            ScreenHeight,
            currentLine,
            hint,
            0.96f,
            visibleChars,
            _uiAnim.DialogueEnterProgress);
    }

    private IReadOnlyList<CampaignDialogueLine>? GetCampaignEndingOutroLines()
    {
        CampaignDefinition? campaign = _selectedCampaign ??
            CampaignRegistry.GetCampaigns()
                .FirstOrDefault(item => item.Faction == _activeCampaignFaction);
        if (campaign == null || campaign.Chapters.Count == 0)
        {
            return null;
        }

        CampaignChapter finalChapter = campaign.Chapters[campaign.Chapters.Count - 1];
        if (!_campaignProgress.IsMissionCompleted(finalChapter.Id) ||
            finalChapter.OutroLines == null ||
            finalChapter.OutroLines.Count == 0)
        {
            return null;
        }

        return finalChapter.OutroLines;
    }

    private bool UpdateCampaignMainMenu(KeyboardState keyboard, MouseState mouse)
    {
        if (UpdateCampaignDialogue(keyboard, mouse))
        {
            return true;
        }

        if (WasPressed(keyboard, Keys.V))
        {
            IReadOnlyList<CampaignDialogueLine>? endingOutro = GetCampaignEndingOutroLines();
            if (endingOutro != null)
            {
                StartCampaignDialogue(endingOutro);
                MenuAudio.PlayConfirm();
                return true;
            }
        }

        return false;
    }

    private List<MenuItem> BuildCampaignBriefingMenuItems()
    {
        return new List<MenuItem>
        {
            new(
                CampaignEquipmentSlotLabel(0),
                "回车或 A/D 切换无甲、铁甲、钻石甲。",
                () => CycleCampaignEquipment(0, 1)),
            new(
                CampaignEquipmentSlotLabel(1),
                "武器槽 1：可放剑、弓或步枪。按 A/D 切换。",
                () => CycleCampaignEquipment(1, 1)),
            new(
                CampaignEquipmentSlotLabel(2),
                "武器槽 2：可放剑、弓或步枪。按 A/D 切换。",
                () => CycleCampaignEquipment(2, 1)),
            new(
                CampaignEquipmentSlotLabel(3),
                "武器槽 3：可放剑、弓或步枪。按 A/D 切换。",
                () => CycleCampaignEquipment(3, 1)),
            new(
                CampaignEquipmentSlotLabel(4),
                "补给包提供金苹果、识破器、TNT 和烈焰弹。",
                () => CycleCampaignEquipment(4, 1)),
            new(
                "打开仓库与装备商店",
                "查看库存并购买新的护甲、剑、弓、步枪和补给包。",
                () =>
                {
                    _uiAnim.TriggerModalOpen();
                    OpenMenuPage(MenuPage.CampaignWarehouse);
                }),
            new(
                "进入地图",
                "从仓库取出当前装备进入地图；撤离成功返还，阵亡后永久损失。",
                BeginCampaignRaid)
        };
    }

    private string CampaignEquipmentSlotLabel(int slot)
    {
        bool emptyWeapon = slot is 1 or 2 or 3 &&
                           _campaignEquipment.GetWeapon(slot - 1) ==
                           CampaignWeaponKind.None;
        int count = _campaignProgress.GetEquipmentCount(slot, _campaignEquipment);
        (int iron, int gold, int diamond) =
            CampaignEquipmentInfo.ItemCost(slot, _campaignEquipment);
        string name = slot switch
        {
            0 => CampaignEquipmentInfo.ArmorName(_campaignEquipment.Armor),
            1 or 2 or 3 =>
                CampaignEquipmentInfo.WeaponName(_campaignEquipment.GetWeapon(slot - 1)),
            _ => CampaignEquipmentInfo.SupplyName(_campaignEquipment.Supplies)
        };
        string prefix = slot is 1 or 2 or 3 ? "武器槽 " + slot + "：" : string.Empty;
        if (emptyWeapon)
        {
            return prefix + "空栏位 · 未装备";
        }
        return prefix + name + " · 库存 " + count +
               " · 补齐价 " +
               CampaignEquipmentInfo.FormatCost(iron, gold, diamond);
    }

    private List<MenuItem> BuildCampaignWarehouseMenuItems()
    {
        return new List<MenuItem>
        {
            new(
                CampaignEquipmentSlotLabel(0),
                "A/D 选择护甲型号，回车购买 1 件放入仓库。",
                () => PurchaseCampaignEquipment(0)),
            new(
                CampaignEquipmentSlotLabel(1),
                "A/D 选择近战武器，回车购买 1 件放入仓库。",
                () => PurchaseCampaignEquipment(1)),
            new(
                CampaignEquipmentSlotLabel(2),
                "A/D 选择远程武器，回车购买 1 件放入仓库。",
                () => PurchaseCampaignEquipment(2)),
            new(
                CampaignEquipmentSlotLabel(3),
                "A/D 选择补给包，回车购买 1 件放入仓库。",
                () => PurchaseCampaignEquipment(3)),
            new(
                "返回撤离准备",
                "返回武器和护甲装配界面。",
                () => OpenMenuPage(MenuPage.CampaignBriefing))
        };
    }

    private void PurchaseCampaignEquipment(int slot)
    {
        if (slot == 0 && _campaignEquipment.Armor == CampaignArmorOption.None)
        {
            ShowMenuStatus("无甲不需要购买，切换到护甲型号后再购买");
            return;
        }

        int group = slot == 0 ? 0 : slot == 3 ? 2 : 1;
        int variant = slot switch
        {
            0 => (int)_campaignEquipment.Armor,
            1 => (int)_campaignEquipment.GetWeapon(0),
            2 => (int)_campaignEquipment.GetWeapon(1),
            _ => (int)_campaignEquipment.Supplies
        };
        if (_campaignProgress.TryPurchaseStashItem(group, variant))
        {
            SaveCampaignProgress();
            ShowMenuStatus("已购买并存入仓库：" + CampaignEquipmentSlotLabel(slot));
        }
        else
        {
            ShowMenuStatus("铁、金或钻石不足，无法购买该装备");
        }
    }

    private void CycleCampaignEquipment(int slot, int direction)
    {
        direction = direction >= 0 ? 1 : -1;
        switch (slot)
        {
            case 0:
                _campaignEquipment.Armor = (CampaignArmorOption)(
                    ((int)_campaignEquipment.Armor + direction + 3) % 3);
                break;
            case 1:
                _campaignEquipment.SetWeapon(
                    0,
                    (CampaignWeaponKind)(
                        ((int)_campaignEquipment.GetWeapon(0) + direction + 7) % 7));
                break;
            case 2:
                _campaignEquipment.SetWeapon(
                    1,
                    (CampaignWeaponKind)(
                        ((int)_campaignEquipment.GetWeapon(1) + direction + 7) % 7));
                break;
            case 3:
                _campaignEquipment.SetWeapon(
                    2,
                    (CampaignWeaponKind)(
                        ((int)_campaignEquipment.GetWeapon(2) + direction + 7) % 7));
                break;
            case 4:
                _campaignEquipment.Supplies = (CampaignSupplyOption)(
                    ((int)_campaignEquipment.Supplies + direction + 3) % 3);
                break;
        }

        bool emptyWeapon = slot is 1 or 2 or 3 &&
                           _campaignEquipment.GetWeapon(slot - 1) ==
                           CampaignWeaponKind.None;
        int slotCount = _campaignProgress.GetEquipmentCount(slot, _campaignEquipment);
        ShowMenuStatus(
            emptyWeapon
                ? "武器槽 " + slot + " 当前为空"
                : slotCount > 0
                ? "当前选择：" + CampaignEquipmentSlotLabel(slot)
                : "仓库没有该装备，请先进入仓库购买");
    }

    private void UpdateCampaignWarehouse(
        KeyboardState keyboard,
        MouseState mouse)
    {
        Point mousePosition = new(mouse.X, mouse.Y);
        bool clicked = mouse.LeftButton == ButtonState.Pressed &&
                       _previousMouse.LeftButton == ButtonState.Released;
        bool released = mouse.LeftButton == ButtonState.Released &&
                        _previousMouse.LeftButton == ButtonState.Pressed;
        bool rightClicked = mouse.RightButton == ButtonState.Pressed &&
                            _previousMouse.RightButton == ButtonState.Released;

        if (!_campaignWarehouseBuyOpen && rightClicked)
        {
            for (int slot = 0; slot < 5; slot++)
            {
                if (!GetCampaignEquipmentSlotBounds(slot).Contains(mousePosition))
                {
                    continue;
                }
                if (slot == 0)
                {
                    _campaignEquipment.Armor = CampaignArmorOption.None;
                }
                else if (slot is 1 or 2 or 3)
                {
                    _campaignEquipment.SetWeapon(slot - 1, CampaignWeaponKind.None);
                }
                else
                {
                    SetMessageStatusForWarehouse("补给包不能直接清空");
                    return;
                }
                SetMessageStatusForWarehouse("已卸下 " + CampaignEquipmentSlotTitle(slot));
                return;
            }
        }

        if (clicked && new Rectangle(24, 654, 180, 42).Contains(mousePosition))
        {
            _campaignWarehouseBuyOpen = false;
            MenuAudio.PlayConfirm();
            _uiAnim.TriggerModalOpen();
            OpenMenuPage(MenuPage.CampaignMerchants);
            return;
        }
        if (clicked && new Rectangle(214, 654, 180, 42).Contains(mousePosition))
        {
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.CampaignMenu);
            return;
        }

        if (WasPressed(keyboard, Keys.Escape))
        {
            if (_campaignWarehouseBuyOpen)
            {
                _campaignWarehouseBuyOpen = false;
                MenuAudio.PlayBack();
            }
            else
            {
                MenuAudio.PlayBack();
                OpenMenuPage(MenuPage.CampaignMenu);
            }
            return;
        }

        if (WasPressed(keyboard, Keys.B))
        {
            _campaignWarehouseBuyOpen = false;
            MenuAudio.PlayConfirm();
            _uiAnim.TriggerModalOpen();
            OpenMenuPage(MenuPage.CampaignMerchants);
            return;
        }

        if (_campaignWarehouseBuyOpen)
        {
            List<CampaignStashItemView> products = BuildCampaignStashProducts();
            AssignCampaignProductBounds(products);
            foreach (CampaignStashItemView product in products)
            {
                if (clicked && product.Bounds.Contains(mousePosition))
                {
                    BuyCampaignStashVariant(product.Slot, product.Variant, product.Bounds);
                    return;
                }
            }
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            if (clicked && GetCampaignWarehouseFilterBounds(i).Contains(mousePosition))
            {
                _campaignWarehouseFilter = i;
                MenuAudio.PlayMove();
                return;
            }
        }

        List<CampaignStashItemView> items = BuildCampaignStashItems();
        if (clicked)
        {
            foreach (CampaignStashItemView item in items)
            {
                if (!item.Bounds.Contains(mousePosition))
                {
                    continue;
                }

                _campaignWarehouseDragging = true;
                _campaignWarehouseDragSlot = item.Slot;
                _campaignWarehouseDragVariant = item.Variant;
                _campaignWarehouseDragStart = mousePosition;
                MenuAudio.PlayMove();
                return;
            }
        }

        if (!_campaignWarehouseDragging)
        {
            return;
        }

        if (released)
        {
            int targetSlot = FindCampaignEquipmentDropSlot(
                _campaignWarehouseDragSlot,
                mousePosition);
            bool clickedOriginalCard = Math.Abs(mousePosition.X - _campaignWarehouseDragStart.X) <= 5 &&
                                       Math.Abs(mousePosition.Y - _campaignWarehouseDragStart.Y) <= 5;
            if (targetSlot < 0 && clickedOriginalCard)
            {
                targetSlot = _campaignWarehouseDragSlot == 0
                    ? 0
                    : _campaignWarehouseDragSlot == 1
                        ? FindFirstAvailableWeaponSlot(_campaignWarehouseDragVariant)
                        : 4;
            }
            if (targetSlot >= 0)
            {
                EquipCampaignStashVariant(
                    targetSlot,
                    _campaignWarehouseDragVariant);
            }
            _campaignWarehouseDragging = false;
            _campaignWarehouseDragSlot = -1;
            _campaignWarehouseDragVariant = -1;
        }
    }

    private void SetMessageStatusForWarehouse(string message)
    {
        ShowMenuStatus(message);
        MenuAudio.PlayBack();
    }

    private static int FindCampaignEquipmentDropSlot(
        int itemGroup,
        Point mousePosition)
    {
        if (itemGroup == 1)
        {
            for (int slot = 1; slot <= 3; slot++)
            {
                if (GetCampaignEquipmentSlotBounds(slot).Contains(mousePosition))
                {
                    return slot;
                }
            }
            return -1;
        }

        int target = itemGroup == 0 ? 0 : 4;
        return GetCampaignEquipmentSlotBounds(target).Contains(mousePosition)
            ? target
            : -1;
    }

    private int FindFirstAvailableWeaponSlot(int variant)
    {
        for (int slot = 0; slot < 3; slot++)
        {
            if (_campaignEquipment.GetWeapon(slot) == CampaignWeaponKind.None)
            {
                return slot + 1;
            }
        }
        for (int slot = 0; slot < 3; slot++)
        {
            if ((int)_campaignEquipment.GetWeapon(slot) == variant)
            {
                return slot + 1;
            }
        }
        return 1;
    }

    private List<CampaignStashItemView> BuildCampaignStashItems()
    {
        List<CampaignStashItemView> items = BuildCampaignStashProducts();
        int visibleIndex = 0;
        foreach (CampaignStashItemView item in items)
        {
            int equippedCopies = 0;
            if (item.Slot == 0 &&
                (int)_campaignEquipment.Armor == item.Variant)
            {
                equippedCopies = 1;
            }
            else if (item.Slot == 1)
            {
                for (int slot = 0; slot < 3; slot++)
                {
                    if ((int)_campaignEquipment.GetWeapon(slot) == item.Variant)
                    {
                        equippedCopies++;
                    }
                }
            }
            else if (item.Slot == 2 &&
                     (int)_campaignEquipment.Supplies == item.Variant)
            {
                equippedCopies = 1;
            }
            item.Count = Math.Max(0, item.Count - equippedCopies);
        }

        IEnumerable<CampaignStashItemView> filtered = items.Where(item =>
            item.Count > 0 &&
            (_campaignWarehouseFilter == 0 ||
             (_campaignWarehouseFilter == 1 && item.Slot == 0) ||
             (_campaignWarehouseFilter == 2 && item.Slot == 1) ||
             (_campaignWarehouseFilter == 3 && item.Slot == 2)));

        List<CampaignStashItemView> result = new();
        foreach (CampaignStashItemView item in filtered)
        {
            int column = visibleIndex % 7;
            int row = visibleIndex / 7;
            item.Bounds = new Rectangle(
                658 + column * 84,
                158 + row * 76,
                76,
                68);
            result.Add(item);
            visibleIndex++;
        }
        return result;
    }

    private List<CampaignStashItemView> BuildCampaignStashProducts()
    {
        var products = new List<CampaignStashItemView>();
        AddCampaignProducts(products, 0, 1, 2);
        AddCampaignProducts(products, 1, 1, 6);
        AddCampaignProducts(products, 2, 0, 2);
        return products;
    }

    private void AddCampaignProducts(
        List<CampaignStashItemView> products,
        int slot,
        int firstVariant,
        int lastVariant)
    {
        for (int variant = firstVariant; variant <= lastVariant; variant++)
        {
            products.Add(new CampaignStashItemView(
                slot,
                variant,
                CampaignEquipmentVariantName(slot, variant),
                CampaignEquipmentVariantDetail(slot, variant),
                CampaignEquipmentVariantColor(slot, variant),
                GetCampaignStashItemCount(slot, variant),
                Rectangle.Empty));
        }
    }

    private int GetCampaignStashItemCount(int group, int variant)
    {
        CampaignEquipmentSelection choice = _campaignEquipment.Clone();
        if (group == 0)
        {
            choice.Armor = (CampaignArmorOption)variant;
            return _campaignProgress.GetEquipmentCount(0, choice);
        }
        if (group == 1)
        {
            choice.SetWeapon(0, (CampaignWeaponKind)variant);
            return _campaignProgress.GetEquipmentCount(1, choice);
        }

        choice.Supplies = (CampaignSupplyOption)variant;
        return _campaignProgress.GetEquipmentCount(4, choice);
    }

    private void BuyCampaignStashVariant(int slot, int variant, Rectangle? itemBounds = null)
    {
        if (_campaignProgress.TryPurchaseStashItem(slot, variant))
        {
            SaveCampaignProgress();
            ShowMenuStatus("已购入 " + CampaignEquipmentVariantName(slot, variant));
            MenuAudio.PlayConfirm();
            if (itemBounds.HasValue)
            {
                _uiAnim.TriggerConfirmPulse(itemBounds.Value);
            }
        }
        else
        {
            ShowMenuStatus("资源不足，无法购买该装备");
            MenuAudio.PlayBack();
            if (itemBounds.HasValue)
            {
                _uiAnim.TriggerRejectShake(itemBounds.Value);
            }
        }
    }

    private void EquipCampaignStashVariant(int slot, int variant)
    {
        CampaignEquipmentSelection choice = _campaignEquipment.Clone();
        SetCampaignEquipmentVariant(choice, slot, variant);
        if (!_campaignProgress.HasEquipmentForSlot(slot, choice))
        {
            ShowMenuStatus("仓库装备数量不足，无法放入该栏位");
            return;
        }

        SetCampaignEquipmentVariant(_campaignEquipment, slot, variant);
        ShowMenuStatus("已装备 " + CampaignEquipmentSlotItemName(slot));
        MenuAudio.PlayConfirm();
    }

    private int GetCampaignEquipmentVariant(int slot)
    {
        return slot switch
        {
            0 => (int)_campaignEquipment.Armor,
            1 or 2 or 3 => (int)_campaignEquipment.GetWeapon(slot - 1),
            _ => (int)_campaignEquipment.Supplies
        };
    }

    private static void SetCampaignEquipmentVariant(
        CampaignEquipmentSelection equipment,
        int slot,
        int variant)
    {
        switch (slot)
        {
            case 0:
                equipment.Armor = (CampaignArmorOption)Math.Clamp(variant, 0, 2);
                break;
            case 1:
                equipment.SetWeapon(0, (CampaignWeaponKind)Math.Clamp(variant, 0, 6));
                break;
            case 2:
                equipment.SetWeapon(1, (CampaignWeaponKind)Math.Clamp(variant, 0, 6));
                break;
            case 3:
                equipment.SetWeapon(2, (CampaignWeaponKind)Math.Clamp(variant, 0, 6));
                break;
            case 4:
                equipment.Supplies = (CampaignSupplyOption)Math.Clamp(variant, 0, 2);
                break;
        }
    }

    private static string CampaignEquipmentVariantName(int slot, int variant)
    {
        return slot switch
        {
            0 => variant == 2 ? "钻石护甲" : "铁护甲",
            1 => CampaignEquipmentInfo.WeaponName((CampaignWeaponKind)variant),
            _ => variant switch
            {
                2 => "重装补给",
                1 => "突击补给",
                _ => "基础补给"
            }
        };
    }

    private static string CampaignEquipmentVariantDetail(int slot, int variant)
    {
        return slot switch
        {
            0 => variant == 2 ? "Lv2 · 减伤 40%" : "Lv1 · 减伤 20%",
            1 => (CampaignWeaponKind)variant switch
            {
                CampaignWeaponKind.StoneSword => "Lv1 · 基础近战",
                CampaignWeaponKind.IronSword => "Lv2 · 中近战伤害",
                CampaignWeaponKind.DiamondSword => "Lv3 · 高近战伤害",
                CampaignWeaponKind.Bow => "24 箭 · 精准射击",
                CampaignWeaponKind.Rifle => "36 发 · 自动射击",
                CampaignWeaponKind.HeavyRifle => "48 发 · 高射速",
                _ => "空栏位"
            },
            _ => variant == 2 ? "4 苹果 · 3 识破 · 2 TNT · 3 烈焰" :
                variant == 1 ? "3 苹果 · 2 识破 · 1 TNT · 1 烈焰" :
                "2 苹果 · 1 识破"
        };
    }

    private static Color CampaignEquipmentVariantColor(int slot, int variant)
    {
        if (slot == 0)
        {
            return variant == 2 ? new Color(90, 220, 245) : new Color(190, 200, 210);
        }
        if (slot == 1)
        {
            return (CampaignWeaponKind)variant switch
            {
                CampaignWeaponKind.DiamondSword => new Color(95, 225, 245),
                CampaignWeaponKind.IronSword => new Color(205, 215, 225),
                CampaignWeaponKind.StoneSword => new Color(150, 155, 165),
                CampaignWeaponKind.Bow => new Color(185, 145, 78),
                CampaignWeaponKind.Rifle => new Color(245, 205, 105),
                CampaignWeaponKind.HeavyRifle => new Color(255, 128, 65),
                _ => Color.Gray
            };
        }
        return variant == 2 ? new Color(245, 95, 75) : new Color(235, 195, 75);
    }

    private static Rectangle GetCampaignEquipmentSlotBounds(int slot)
    {
        return new Rectangle(54, 168 + slot * 88, 292, 72);
    }

    private static Rectangle GetCampaignWarehouseFilterBounds(int index)
    {
        return new Rectangle(654 + index * 145, 104, 136, 34);
    }

    private static string CampaignEquipmentSlotTitle(int slot)
    {
        return slot switch
        {
            0 => "身体护甲",
            1 => "武器栏位 1",
            2 => "武器栏位 2",
            3 => "武器栏位 3",
            _ => "战术补给"
        };
    }

    private string CampaignEquipmentSlotItemName(int slot)
    {
        if (slot == 0)
        {
            return _campaignEquipment.Armor switch
            {
                CampaignArmorOption.Iron => "铁护甲",
                CampaignArmorOption.Diamond => "钻石护甲",
                _ => "无护甲"
            };
        }
        if (slot is 1 or 2 or 3)
        {
            return CampaignEquipmentInfo.WeaponName(
                _campaignEquipment.GetWeapon(slot - 1));
        }
        return CampaignEquipmentInfo.SupplyName(_campaignEquipment.Supplies);
    }

    private string CampaignEquipmentSlotItemDetail(int slot)
    {
        if (slot == 0)
        {
            return _campaignEquipment.Armor switch
            {
                CampaignArmorOption.Iron => "Lv1 · 减伤 20%",
                CampaignArmorOption.Diamond => "Lv2 · 减伤 40%",
                _ => "无额外减伤"
            };
        }
        if (slot is 1 or 2 or 3)
        {
            return CampaignEquipmentVariantDetail(
                1,
                (int)_campaignEquipment.GetWeapon(slot - 1));
        }
        return CampaignEquipmentVariantDetail(
            2,
            (int)_campaignEquipment.Supplies);
    }

    private Color CampaignEquipmentSlotColor(int slot)
    {
        if (slot == 0)
        {
            return _campaignEquipment.Armor switch
            {
                CampaignArmorOption.Iron => new Color(190, 200, 210),
                CampaignArmorOption.Diamond => new Color(90, 220, 245),
                _ => new Color(110, 120, 130)
            };
        }
        if (slot is 1 or 2 or 3)
        {
            return CampaignEquipmentVariantColor(
                1,
                (int)_campaignEquipment.GetWeapon(slot - 1));
        }
        return CampaignEquipmentVariantColor(
            2,
            (int)_campaignEquipment.Supplies);
    }

    private List<MenuItem> BuildCampaignMenuItems()
    {
        var items = new List<MenuItem>();
        IReadOnlyList<CampaignDefinition> campaigns = CampaignRegistry.GetCampaigns();
        foreach (CampaignDefinition campaign in campaigns)
        {
            CampaignDefinition selected = campaign;
            items.Add(new MenuItem(
                campaign.Name,
                campaign.Description + "  共 " + campaign.Chapters.Count + " 章",
                () => SelectCampaign(selected)));
        }

        if (items.Count == 0)
        {
            items.Add(new MenuItem(
                "暂无战役内容",
                "战役接口已经预留，可通过 CampaignRegistry 注册战役与章节。",
                () => ShowMenuStatus("战役接口已就绪，等待战役内容接入")));
        }

        items.Add(new MenuItem(
            "返回主菜单",
            "返回模式选择。",
            () => OpenMenuPage(MenuPage.Root)));
        return items;
    }

    private List<MenuItem> BuildCampaignMainMenuItems()
    {
        CampaignChapter? activeTask = GetActiveCampaignTask();
        return new List<MenuItem>
        {
            new(
                "进入战局",
                activeTask == null
                    ? "先选择一项任务，再选择进入哪张地图。"
                    : "当前任务：" + activeTask.Name +
                      " · 目标地图：" + CampaignMapInfo.Name(activeTask.MapStyle),
                StartCampaignMode),
            new(
                "任务日志",
                "查看并切换当前阵营的所有任务、目标和建议地图。",
                OpenCampaignChapterSelection),
            new(
                "仓库",
                "管理护甲、三个武器栏位、补给和库存，配置下一次部署装备。",
                () =>
                {
                    _uiAnim.TriggerModalOpen();
                    OpenMenuPage(MenuPage.CampaignWarehouse);
                }),
            new(
                "商人",
                "访问当前阵营已解锁的护甲商、武器商、道具商、黑商或供应商。",
                () =>
                {
                    _uiAnim.TriggerModalOpen();
                    OpenMenuPage(MenuPage.CampaignMerchants);
                }),
            new(
                "保险箱：" + (_campaignProgress.InsuranceEnabled ? "开启" : "关闭"),
                "开启后撤离失败可找回一半战利品，并消耗 1 张保险凭证。",
                ToggleCampaignInsurance),
            new(
                "切换阵营",
                "返回阵营选择界面；每个阵营的存档彼此独立。",
                () => OpenMenuPage(MenuPage.CampaignFactionSelect)),
            new(
                "退出战役",
                "返回次世起床主菜单。",
                () => OpenMenuPage(MenuPage.Root))
        };
    }

    private void UpdateCampaignFactionSelect(
        KeyboardState keyboard,
        MouseState mouse)
    {
        int previous = _menuSelection;
        if (WasPressed(keyboard, Keys.A) ||
            WasPressed(keyboard, Keys.Left) ||
            WasPressed(keyboard, Keys.W) ||
            WasPressed(keyboard, Keys.Up))
        {
            _menuSelection = (_menuSelection + 2) % 3;
        }
        else if (WasPressed(keyboard, Keys.D) ||
                 WasPressed(keyboard, Keys.Right) ||
                 WasPressed(keyboard, Keys.S) ||
                 WasPressed(keyboard, Keys.Down))
        {
            _menuSelection = (_menuSelection + 1) % 3;
        }
        _menuSelection = Math.Clamp(_menuSelection, 0, 2);

        Point mousePosition = new(mouse.X, mouse.Y);
        int clickedFactionIndex = -1;
        for (int i = 0; i < 3; i++)
        {
            if (GetCampaignFactionCardBounds(i).Contains(mousePosition))
            {
                _menuSelection = i;
                if (mouse.LeftButton == ButtonState.Pressed &&
                    _previousMouse.LeftButton == ButtonState.Released)
                {
                    clickedFactionIndex = i;
                }
                break;
            }
        }

        float now = _uiAnim.UiTime;
        float dt = _campaignFactionLiftLastTime < 0f
            ? 1f / 60f
            : Math.Clamp(now - _campaignFactionLiftLastTime, 0f, 0.1f);
        _campaignFactionLiftLastTime = now;
        _uiAnim.UpdateCardLifts(dt, _menuSelection, 3);

        if (clickedFactionIndex >= 0)
        {
            SelectCampaignFaction(CampaignFactionAt(clickedFactionIndex));
            return;
        }

        if (_menuSelection != previous)
        {
            MenuAudio.PlayMove();
        }
        if (WasPressed(keyboard, Keys.D1))
        {
            SelectCampaignFaction(RaidFaction.Auditors);
            return;
        }
        if (WasPressed(keyboard, Keys.D2))
        {
            SelectCampaignFaction(RaidFaction.FurryGuard);
            return;
        }
        if (WasPressed(keyboard, Keys.D3))
        {
            SelectCampaignFaction(RaidFaction.Scavengers);
            return;
        }
        if (WasPressed(keyboard, Keys.Enter))
        {
            SelectCampaignFaction(CampaignFactionAt(_menuSelection));
            return;
        }
        if (WasPressed(keyboard, Keys.Escape))
        {
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.Root);
        }
    }

    private void SelectCampaignFaction(RaidFaction faction)
    {
        CampaignDefinition? campaign = CampaignRegistry.GetCampaigns()
            .FirstOrDefault(item => item.Faction == faction);
        if (campaign == null)
        {
            ShowMenuStatus("该阵营战役数据不存在");
            return;
        }

        _activeCampaignFaction = faction;
        _selectedCampaign = campaign;
        _campaignEquipment = new CampaignEquipmentSelection();

        if (_corruptedCampaignSaves.ContainsKey(faction))
        {
            LoadCampaignProgress(faction);
        }

        _campaignProgress = _campaignProfiles[faction];
        if (_corruptedCampaignSaves.ContainsKey(faction))
        {
            _campaignCorruptedSaveModalOpen = true;
            _uiAnim.TriggerModalOpen();
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.CampaignMenu);
            return;
        }

        _campaignCorruptedSaveModalOpen = false;
        EnsureActiveCampaignTask();
        SaveCampaignProgress();
        MenuAudio.PlayConfirm();
        OpenMenuPage(MenuPage.CampaignMenu);
    }

    private static RaidFaction CampaignFactionAt(int index)
    {
        return index switch
        {
            1 => RaidFaction.FurryGuard,
            2 => RaidFaction.Scavengers,
            _ => RaidFaction.Auditors
        };
    }

    private static Rectangle GetCampaignFactionCardBounds(int index)
    {
        return new Rectangle(128 + index * 352, 126, 320, 502);
    }

    private CampaignChapter? GetActiveCampaignTask()
    {
        if (_selectedCampaign == null ||
            string.IsNullOrWhiteSpace(_campaignProgress.ActiveMissionId))
        {
            return null;
        }
        return _selectedCampaign.Chapters.FirstOrDefault(
            chapter => chapter.Id == _campaignProgress.ActiveMissionId);
    }

    private int GetActiveCampaignTaskIndex()
    {
        if (_selectedCampaign == null ||
            string.IsNullOrWhiteSpace(_campaignProgress.ActiveMissionId))
        {
            return -1;
        }
        for (int i = 0; i < _selectedCampaign.Chapters.Count; i++)
        {
            if (_selectedCampaign.Chapters[i].Id == _campaignProgress.ActiveMissionId)
            {
                return i;
            }
        }
        return -1;
    }

    private void EnsureActiveCampaignTask()
    {
        if (_selectedCampaign == null ||
            GetActiveCampaignTaskIndex() >= 0)
        {
            return;
        }

        _campaignProgress.SetActiveMission(_selectedCampaign.Chapters[0].Id);
        _campaignChapterIndex = 0;
        _campaignTaskSelection = 0;
    }

    private void ActivateCampaignTask(int taskIndex, bool openMapSelect)
    {
        if (_selectedCampaign == null ||
            taskIndex < 0 ||
            taskIndex >= _selectedCampaign.Chapters.Count)
        {
            return;
        }

        CampaignChapter chapter = _selectedCampaign.Chapters[taskIndex];
        _campaignTaskSelection = taskIndex;
        _campaignChapterIndex = taskIndex;
        _campaignDeploymentMap = chapter.MapStyle;
        _campaignMapSelection = CampaignMapIndex(chapter.MapStyle);
        _campaignProgress.SetActiveMission(chapter.Id);
        SaveCampaignProgress();
        MenuAudio.PlayConfirm();
        if (openMapSelect)
        {
            _uiAnim.TriggerModalOpen();
            OpenMenuPage(MenuPage.CampaignMapSelect);
        }
        else
        {
            OpenMenuPage(MenuPage.CampaignMenu);
        }
    }

    private void UpdateCampaignTasks(KeyboardState keyboard, MouseState mouse)
    {
        if (UpdateCampaignDialogue(keyboard, mouse))
        {
            return;
        }

        if (_selectedCampaign == null)
        {
            OpenMenuPage(MenuPage.CampaignMenu);
            return;
        }

        _campaignTaskSelection = Math.Clamp(
            _campaignTaskSelection,
            0,
            _selectedCampaign.Chapters.Count - 1);
        int previous = _campaignTaskSelection;
        if (WasPressed(keyboard, Keys.W) || WasPressed(keyboard, Keys.Up))
        {
            _campaignTaskSelection =
                (_campaignTaskSelection + _selectedCampaign.Chapters.Count - 1) %
                _selectedCampaign.Chapters.Count;
        }
        else if (WasPressed(keyboard, Keys.S) || WasPressed(keyboard, Keys.Down))
        {
            _campaignTaskSelection =
                (_campaignTaskSelection + 1) % _selectedCampaign.Chapters.Count;
        }

        Point mousePosition = new(mouse.X, mouse.Y);
        for (int i = 0; i < _selectedCampaign.Chapters.Count; i++)
        {
            if (GetCampaignTaskRowBounds(i).Contains(mousePosition))
            {
                _campaignTaskSelection = i;
                break;
            }
        }
        if (_campaignTaskSelection != previous)
        {
            MenuAudio.PlayMove();
        }

        CampaignChapter selectedTask = _selectedCampaign.Chapters[_campaignTaskSelection];
        if (WasPressed(keyboard, Keys.V) &&
            selectedTask.BriefingLines != null &&
            selectedTask.BriefingLines.Count > 0)
        {
            StartCampaignDialogue(selectedTask.BriefingLines);
            MenuAudio.PlayConfirm();
            return;
        }
        if (WasPressed(keyboard, Keys.O) &&
            _campaignProgress.IsMissionCompleted(selectedTask.Id) &&
            selectedTask.OutroLines != null &&
            selectedTask.OutroLines.Count > 0)
        {
            StartCampaignDialogue(selectedTask.OutroLines);
            MenuAudio.PlayConfirm();
            return;
        }

        bool clicked = mouse.LeftButton == ButtonState.Pressed &&
                       _previousMouse.LeftButton == ButtonState.Released;
        if (clicked &&
            new Rectangle(505, 658, 220, 38).Contains(mousePosition))
        {
            ActivateCampaignTask(_campaignTaskSelection, false);
            return;
        }
        if (clicked &&
            new Rectangle(741, 658, 260, 38).Contains(mousePosition))
        {
            ActivateCampaignTask(_campaignTaskSelection, true);
            return;
        }
        if (WasPressed(keyboard, Keys.Enter))
        {
            ActivateCampaignTask(_campaignTaskSelection, true);
            return;
        }
        if (WasPressed(keyboard, Keys.Escape))
        {
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.CampaignMenu);
        }
    }

    private void UpdateCampaignMapSelect(KeyboardState keyboard, MouseState mouse)
    {
        int previous = _campaignMapSelection;
        if (WasPressed(keyboard, Keys.W) ||
            WasPressed(keyboard, Keys.Up) ||
            WasPressed(keyboard, Keys.A) ||
            WasPressed(keyboard, Keys.Left))
        {
            _campaignMapSelection = (_campaignMapSelection + 2) % 3;
        }
        else if (WasPressed(keyboard, Keys.S) ||
                 WasPressed(keyboard, Keys.Down) ||
                 WasPressed(keyboard, Keys.D) ||
                 WasPressed(keyboard, Keys.Right))
        {
            _campaignMapSelection = (_campaignMapSelection + 1) % 3;
        }

        Point mousePosition = new(mouse.X, mouse.Y);
        for (int i = 0; i < 3; i++)
        {
            if (GetCampaignMapNodeBounds(i).Contains(mousePosition))
            {
                _campaignMapSelection = i;
                if (mouse.LeftButton == ButtonState.Pressed &&
                    _previousMouse.LeftButton == ButtonState.Released)
                {
                    ConfirmCampaignMapSelection();
                    return;
                }
                break;
            }
        }
        if (_campaignMapSelection != previous)
        {
            MenuAudio.PlayMove();
        }

        if (WasPressed(keyboard, Keys.D1))
        {
            _campaignMapSelection = 0;
            ConfirmCampaignMapSelection();
            return;
        }
        if (WasPressed(keyboard, Keys.D2))
        {
            _campaignMapSelection = 1;
            ConfirmCampaignMapSelection();
            return;
        }
        if (WasPressed(keyboard, Keys.D3))
        {
            _campaignMapSelection = 2;
            ConfirmCampaignMapSelection();
            return;
        }
        if (WasPressed(keyboard, Keys.Enter) ||
            (mouse.LeftButton == ButtonState.Pressed &&
             _previousMouse.LeftButton == ButtonState.Released &&
             new Rectangle(780, 650, 290, 42).Contains(mousePosition)))
        {
            ConfirmCampaignMapSelection();
            return;
        }
        if (WasPressed(keyboard, Keys.Escape))
        {
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.CampaignMenu);
        }
    }

    private void ConfirmCampaignMapSelection()
    {
        if (_selectedCampaign == null)
        {
            OpenMenuPage(MenuPage.CampaignFactionSelect);
            return;
        }
        EnsureActiveCampaignTask();
        _campaignDeploymentMap = CampaignMapStyleAt(_campaignMapSelection);
        _campaignChapterIndex = GetActiveCampaignTaskIndex();
        MenuAudio.PlayConfirm();
        BeginCampaignRaid();
    }

    private static int CampaignMapIndex(MapStyle style)
    {
        return style switch
        {
            MapStyle.Desert => 1,
            MapStyle.Nether => 2,
            _ => 0
        };
    }

    private static MapStyle CampaignMapStyleAt(int index)
    {
        return index switch
        {
            1 => MapStyle.Desert,
            2 => MapStyle.Nether,
            _ => MapStyle.Meadow
        };
    }

    private static Rectangle GetCampaignTaskRowBounds(int index)
    {
        return new Rectangle(48, 166 + index * 82, 390, 70);
    }

    private static Rectangle GetCampaignMapNodeBounds(int index)
    {
        return new Rectangle(72, 190 + index * 132, 560, 104);
    }

    private static readonly CampaignMerchantType[] CampaignMerchantTypes =
    {
        CampaignMerchantType.Armor,
        CampaignMerchantType.Weapon,
        CampaignMerchantType.Items,
        CampaignMerchantType.BlackMarket,
        CampaignMerchantType.Supplier
    };

    private CampaignMerchantType SelectedCampaignMerchant =>
        CampaignMerchantTypes[
            Math.Clamp(_campaignMerchantSelection, 0, CampaignMerchantTypes.Length - 1)];

    private void UpdateCampaignMerchants(KeyboardState keyboard, MouseState mouse)
    {
        int previousMerchant = _campaignMerchantSelection;
        int previousOffer = _campaignMerchantOfferSelection;
        if (WasPressed(keyboard, Keys.A) || WasPressed(keyboard, Keys.Left))
        {
            _campaignMerchantSelection =
                (_campaignMerchantSelection + CampaignMerchantTypes.Length - 1) %
                CampaignMerchantTypes.Length;
            _campaignMerchantOfferSelection = 0;
        }
        else if (WasPressed(keyboard, Keys.D) || WasPressed(keyboard, Keys.Right))
        {
            _campaignMerchantSelection =
                (_campaignMerchantSelection + 1) % CampaignMerchantTypes.Length;
            _campaignMerchantOfferSelection = 0;
        }

        for (int i = 0; i < CampaignMerchantTypes.Length; i++)
        {
            if (WasPressed(keyboard, (Keys)((int)Keys.D1 + i)))
            {
                _campaignMerchantSelection = i;
                _campaignMerchantOfferSelection = 0;
            }
        }

        Point mousePosition = new(mouse.X, mouse.Y);
        bool clicked = mouse.LeftButton == ButtonState.Pressed &&
                       _previousMouse.LeftButton == ButtonState.Released;
        bool clickedLockedSameTab = false;
        for (int i = 0; i < CampaignMerchantTypes.Length; i++)
        {
            if (clicked && GetCampaignMerchantTabBounds(i).Contains(mousePosition))
            {
                clickedLockedSameTab = i == _campaignMerchantSelection;
                _campaignMerchantSelection = i;
                _campaignMerchantOfferSelection = 0;
                clicked = false;
                break;
            }
        }

        if (_campaignMerchantSelection != previousMerchant)
        {
            MenuAudio.PlayMove();
        }

        CampaignMerchantType merchant = SelectedCampaignMerchant;
        bool unlocked = CampaignMerchantCatalog.IsUnlocked(
            _activeCampaignFaction,
            merchant,
            _campaignProgress.CompletedMissionIds.Count,
            out string requirement);
        IReadOnlyList<CampaignMerchantOffer> offers =
            unlocked ? CampaignMerchantCatalog.GetOffers(merchant) : Array.Empty<CampaignMerchantOffer>();
        if (offers.Count == 0)
        {
            _campaignMerchantOfferSelection = 0;
        }
        else
        {
            if (WasPressed(keyboard, Keys.W) || WasPressed(keyboard, Keys.Up))
            {
                _campaignMerchantOfferSelection =
                    (_campaignMerchantOfferSelection + offers.Count - 1) % offers.Count;
            }
            else if (WasPressed(keyboard, Keys.S) || WasPressed(keyboard, Keys.Down))
            {
                _campaignMerchantOfferSelection =
                    (_campaignMerchantOfferSelection + 1) % offers.Count;
            }
            _campaignMerchantOfferSelection = Math.Clamp(
                _campaignMerchantOfferSelection,
                0,
                offers.Count - 1);
            for (int i = 0; i < offers.Count; i++)
            {
                Rectangle offerBounds = GetCampaignMerchantOfferBounds(i);
                if (offerBounds.Contains(mousePosition))
                {
                    _campaignMerchantOfferSelection = i;
                    if (clicked)
                    {
                        BuyCampaignMerchantOffer(offers[i], offerBounds);
                        return;
                    }
                    break;
                }
            }
        }

        if (_campaignMerchantOfferSelection != previousOffer)
        {
            MenuAudio.PlayMove();
        }
        if (!unlocked && (clicked || clickedLockedSameTab || WasPressed(keyboard, Keys.Enter)))
        {
            _uiAnim.TriggerRejectShake(GetCampaignMerchantTabBounds(_campaignMerchantSelection));
            ShowMenuStatus(requirement);
            MenuAudio.PlayBack();
            return;
        }
        if (unlocked && offers.Count > 0 && WasPressed(keyboard, Keys.Enter))
        {
            BuyCampaignMerchantOffer(
                offers[_campaignMerchantOfferSelection],
                GetCampaignMerchantOfferBounds(_campaignMerchantOfferSelection));
            return;
        }
        if (WasPressed(keyboard, Keys.Escape))
        {
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.CampaignMenu);
        }
    }

    private void BuyCampaignMerchantOffer(CampaignMerchantOffer offer, Rectangle offerBounds)
    {
        if (_campaignProgress.TryPurchaseStashItemAtPrice(
                offer.Group,
                offer.Variant,
                offer.Iron,
                offer.Gold,
                offer.Diamond))
        {
            SaveCampaignProgress();
            ShowMenuStatus("已购买 " + offer.Name + "，物品已送入仓库");
            MenuAudio.PlayConfirm();
            _uiAnim.TriggerConfirmPulse(offerBounds);
        }
        else
        {
            ShowMenuStatus("货币不足，无法购买 " + offer.Name);
            MenuAudio.PlayBack();
            _uiAnim.TriggerRejectShake(offerBounds);
        }
    }

    private static Rectangle GetCampaignMerchantTabBounds(int index)
    {
        return new Rectangle(44, 146 + index * 92, 310, 76);
    }

    private static Rectangle GetCampaignMerchantOfferBounds(int index)
    {
        int column = index % 2;
        int row = index / 2;
        return new Rectangle(410 + column * 392, 208 + row * 66, 374, 56);
    }

    private List<MenuItem> BuildCampaignTasksFallbackItems()
    {
        return new List<MenuItem>
        {
            new("返回战役菜单", string.Empty, () => OpenMenuPage(MenuPage.CampaignMenu))
        };
    }

    private List<MenuItem> BuildCampaignMapFallbackItems()
    {
        return new List<MenuItem>
        {
            new("返回战役菜单", string.Empty, () => OpenMenuPage(MenuPage.CampaignMenu))
        };
    }

    private void ToggleCampaignInsurance()
    {
        _campaignProgress.SetInsuranceEnabled(!_campaignProgress.InsuranceEnabled);
        SaveCampaignProgress();
        ShowMenuStatus(
            "撤离保险已" + (_campaignProgress.InsuranceEnabled ? "开启" : "关闭") +
            " · 凭证 " + _campaignProgress.InsuranceTokens);
    }

    private void StartCampaignMode()
    {
        if (_activeCampaignFaction == RaidFaction.None || _selectedCampaign == null)
        {
            OpenMenuPage(MenuPage.CampaignFactionSelect);
            return;
        }

        EnsureActiveCampaignTask();
        CampaignChapter? task = GetActiveCampaignTask();
        _campaignMapSelection = task == null ? 0 : CampaignMapIndex(task.MapStyle);
        _uiAnim.TriggerModalOpen();
        OpenMenuPage(MenuPage.CampaignMapSelect);
    }

    private void OpenCampaignChapterSelection()
    {
        if (_activeCampaignFaction == RaidFaction.None || _selectedCampaign == null)
        {
            OpenMenuPage(MenuPage.CampaignFactionSelect);
            return;
        }

        EnsureActiveCampaignTask();
        _campaignTaskSelection = Math.Max(0, GetActiveCampaignTaskIndex());
        _uiAnim.TriggerModalOpen();
        OpenMenuPage(MenuPage.CampaignTasks);
    }

    private List<MenuItem> BuildCampaignChapterMenuItems()
    {
        var items = new List<MenuItem>();
        if (_selectedCampaign != null)
        {
            for (int i = 0; i < _selectedCampaign.Chapters.Count; i++)
            {
                CampaignChapter chapter = _selectedCampaign.Chapters[i];
                int chapterIndex = i;
                bool completed = _campaignProgress.IsMissionCompleted(chapter.Id);
                bool unlocked = IsCampaignChapterUnlocked(_selectedCampaign, i);
                string state = completed ? "[已完成]" : unlocked ? "[可进入]" : "[未解锁]";
                items.Add(new MenuItem(
                    state + " " + chapter.Name,
                    chapter.Description +
                    (string.IsNullOrWhiteSpace(chapter.LocationName)
                        ? string.Empty
                        : "  地点：" + chapter.LocationName) +
                    (string.IsNullOrWhiteSpace(chapter.ExtractionName)
                        ? string.Empty
                        : "  撤离：" + chapter.ExtractionName) +
                    "  " + MapTheme.Name(chapter.MapStyle),
                    () =>
                    {
                        if (unlocked)
                        {
                            StartCampaignChapter(chapterIndex);
                        }
                        else
                        {
                            ShowMenuStatus("请先完成上一章任务");
                        }
                    }));
            }
        }

        if (items.Count == 0)
        {
            items.Add(new MenuItem(
                "没有可用章节",
                "当前战役尚未配置章节。",
                () => ShowMenuStatus("请先注册包含章节的战役")));
        }

        items.Add(new MenuItem(
            "返回战役选择",
            "返回战役列表。",
            () =>
            {
                _selectedCampaign = null;
                OpenMenuPage(MenuPage.CampaignSelect);
            }));
        return items;
    }

    private void SelectCampaign(CampaignDefinition campaign)
    {
        _selectedCampaign = campaign;
        OpenMenuPage(MenuPage.CampaignChapterSelect);
    }

    private void StartCampaignChapter(int chapterIndex)
    {
        if (_selectedCampaign == null ||
            chapterIndex < 0 ||
            chapterIndex >= _selectedCampaign.Chapters.Count)
        {
            ShowMenuStatus("战役章节启动失败");
            return;
        }

        ActivateCampaignTask(chapterIndex, true);
    }

    private void BeginCampaignRaid()
    {
        if (_activeCampaignFaction != RaidFaction.None &&
            _corruptedCampaignSaves.ContainsKey(_activeCampaignFaction))
        {
            _campaignCorruptedSaveModalOpen = true;
            _uiAnim.TriggerModalOpen();
            ShowMenuStatus("当前阵营存档已损坏，请先重置新档或返回阵营选择");
            OpenMenuPage(MenuPage.CampaignMenu);
            return;
        }

        if (_selectedCampaign == null)
        {
            ShowMenuStatus("战役准备数据无效");
            return;
        }

        EnsureActiveCampaignTask();
        CampaignChapter? chapter = GetActiveCampaignTask();
        if (chapter == null)
        {
            ShowMenuStatus("请先在任务日志中设置当前任务");
            return;
        }
        if (_activeCampaignFaction == RaidFaction.Scavengers)
        {
            _campaignProgress.GrantScavengerFreeKit();
            if (_campaignEquipment.GetWeapon(0) == CampaignWeaponKind.None &&
                _campaignEquipment.GetWeapon(1) == CampaignWeaponKind.None &&
                _campaignEquipment.GetWeapon(2) == CampaignWeaponKind.None)
            {
                _campaignEquipment.SetWeapon(0, CampaignWeaponKind.StoneSword);
                _campaignEquipment.SetWeapon(1, CampaignWeaponKind.Bow);
                _campaignEquipment.Supplies = CampaignSupplyOption.Basic;
            }
        }
        if (!_campaignProgress.HasEquipmentInStash(_campaignEquipment))
        {
            ShowMenuStatus("仓库缺少当前配装，请先打开战役仓库购买");
            return;
        }
        if (!_campaignProgress.TakeEquipmentFromStash(_campaignEquipment))
        {
            ShowMenuStatus("无法从仓库取出当前装备");
            return;
        }

        SaveCampaignProgress();
        _campaignRaid.StartMission(
            _selectedCampaign,
            chapter,
            _campaignDeploymentMap,
            _campaignProgress,
            _campaignEquipment.Clone());
        _campaignPauseOpen = false;
        _campaignPauseSelection = 0;
        _campaignBackpackOpen = false;
        _campaignMapOverlayOpen = false;
        _campaignTaskOverlayOpen = false;
        _campaignResultPersisted = false;
        _spectatorPromptHidden = false;
        _freeCamera = false;
        ApplyMusicVolume();
    }

    private bool IsCampaignChapterUnlocked(CampaignDefinition campaign, int chapterIndex)
    {
        if (chapterIndex <= 0 || campaign.Faction == RaidFaction.None)
        {
            return true;
        }

        return chapterIndex < campaign.Chapters.Count &&
               _campaignProgress.IsMissionCompleted(campaign.Chapters[chapterIndex - 1].Id);
    }

    private void ContinueCampaignAfterRun()
    {
        CampaignDefinition? campaign = _campaignRaid.Campaign;
        CampaignChapter? chapter = _campaignRaid.Chapter;
        CampaignRaidPhase phase = _campaignRaid.Phase;
        int chapterIndex = _campaignChapterIndex;
        if (campaign == null || chapterIndex < 0)
        {
            ReturnToMainMenu();
            return;
        }

        bool missionCompleted = chapter != null &&
                                _campaignProgress.IsMissionCompleted(chapter.Id);
        if (phase == CampaignRaidPhase.Extracted &&
            missionCompleted &&
            chapterIndex == campaign.Chapters.Count - 1)
        {
            ReturnToMainMenu();
            OpenMenuPage(MenuPage.CampaignMenu);
            _menuStatus = campaign.EndingTitle + "结局已完成 · " + campaign.EndingText;
            _menuStatusTimer = 12f;
            return;
        }

        ReturnToMainMenu();
        _selectedCampaign = campaign;
        _campaignChapterIndex = chapterIndex;
        _campaignEquipment = new CampaignEquipmentSelection();
        _campaignTaskSelection = Math.Max(0, chapterIndex);
        if (phase == CampaignRaidPhase.Extracted && missionCompleted)
        {
            _uiAnim.TriggerModalOpen();
            OpenMenuPage(MenuPage.CampaignTasks);
            _menuStatus = "任务已完成，可继续选择其他任务";
        }
        else
        {
            _uiAnim.TriggerModalOpen();
            OpenMenuPage(MenuPage.CampaignMapSelect);
            _menuStatus = phase == CampaignRaidPhase.Extracted
                ? "已撤离，但任务目标未完成"
                : "本次装备已损失，可重新选择地图部署";
        }
        _menuStatusTimer = 5f;
    }

    private static Color CampaignFactionSoulAccent(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => UiTheme.SoulCyan,
            RaidFaction.FurryGuard => UiTheme.CrimsonBlood,
            RaidFaction.Scavengers => UiTheme.TarnishedGold,
            _ => UiTheme.BoneWhite
        };
    }

    private Texture2D? GetCampaignEquipmentSlotIcon(int slot)
    {
        return slot switch
        {
            0 => _uiSkin.GetCampaignArmorIcon(_campaignEquipment.Armor),
            1 or 2 or 3 => _uiSkin.GetCampaignWeaponIcon(_campaignEquipment.GetWeapon(slot - 1)),
            _ => _uiSkin.GetCampaignSupplyIcon(_campaignEquipment.Supplies)
        };
    }

    private Texture2D? GetCampaignStashItemIcon(int group, int variant)
    {
        return group switch
        {
            0 => _uiSkin.GetCampaignArmorIcon((CampaignArmorOption)variant),
            1 => _uiSkin.GetCampaignWeaponIcon((CampaignWeaponKind)variant),
            _ => _uiSkin.GetCampaignSupplyIcon((CampaignSupplyOption)variant)
        };
    }

    private Texture2D? GetCampaignMerchantIcon(CampaignMerchantType merchant)
    {
        return merchant switch
        {
            CampaignMerchantType.Armor => _uiSkin.IconIronArmor,
            CampaignMerchantType.Weapon => _uiSkin.IconDiamondSword ?? _uiSkin.IconIronSword,
            CampaignMerchantType.Items => _uiSkin.IconSupplyCrate ?? _uiSkin.IconGoldenApple,
            CampaignMerchantType.BlackMarket => _uiSkin.IconSpyMask ?? _uiSkin.IconTnt,
            CampaignMerchantType.Supplier => _uiSkin.IconGoldenApple ?? _uiSkin.IconSupplyCrate,
            _ => _uiSkin.IconSupplyCrate
        };
    }

    private void DrawCampaignMainMenu()
    {
        Color accent = CampaignFactionSoulAccent(_activeCampaignFaction);
        CampaignDefinition? campaign = CampaignRegistry.GetCampaigns()
            .FirstOrDefault(item => item.Faction == _activeCampaignFaction);
        CampaignChapter? activeTask = GetActiveCampaignTask();
        int completedTasks = campaign?.Chapters.Count(
            chapter => _campaignProgress.IsMissionCompleted(chapter.Id)) ?? 0;
        int totalTasks = campaign?.Chapters.Count ?? 0;

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
        DrawCampaignMenuVignette();
        DrawCampaignMenuSkyline(accent);

        // Top-left resource balances & insurance voucher counter
        DrawCampaignResourceChip(
            new Rectangle(28, 24, 96, 32),
            "铁",
            _campaignProgress.Iron,
            UiTheme.BoneWhite,
            _uiSkin.GetResourceIcon(ResourceKind.Iron));
        DrawCampaignResourceChip(
            new Rectangle(130, 24, 88, 32),
            "金",
            _campaignProgress.Gold,
            UiTheme.TarnishedGold,
            _uiSkin.GetResourceIcon(ResourceKind.Gold));
        DrawCampaignResourceChip(
            new Rectangle(224, 24, 88, 32),
            "钻",
            _campaignProgress.Diamond,
            UiTheme.SoulCyan,
            _uiSkin.GetResourceIcon(ResourceKind.Diamond));

        Rectangle voucherChip = new(28, 62, 220, 32);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, voucherChip, 0.94f, borderPixels: 8);
        Rectangle voucherIconRect = new(voucherChip.X + 8, voucherChip.Y + 5, 22, 22);
        _uiSkin.DrawIconFit(_spriteBatch, _uiSkin.IconInsuranceVoucher, voucherIconRect, Color.White);
        _font.DrawInBox(
            _spriteBatch,
            "保险凭证 " + _campaignProgress.InsuranceTokens +
            (_campaignProgress.InsuranceEnabled ? " · 开启" : " · 关闭"),
            new Rectangle(voucherChip.X + 34, voucherChip.Y, voucherChip.Width - 40, voucherChip.Height),
            0.72f,
            _campaignProgress.InsuranceEnabled ? UiTheme.TarnishedGold : UiTheme.TextMuted,
            TextAlign.Left,
            paddingX: 0f,
            shadow: true);

        _font.Draw(
            _spriteBatch,
            "NEXTGEN",
            new Vector2(ScreenWidth / 2f + 3f, 34f),
            1.75f,
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.8f),
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "NEXTGEN",
            new Vector2(ScreenWidth / 2f, 31f),
            1.75f,
            UiTheme.BoneWhite,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "OFFLINE INCIDENT",
            new Vector2(ScreenWidth / 2f + 4f, 84f),
            2.45f,
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.85f),
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "OFFLINE INCIDENT",
            new Vector2(ScreenWidth / 2f, 80f),
            2.45f,
            UiTheme.BoneWhite,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "离 线 事 故",
            new Vector2(ScreenWidth / 2f, 138f),
            1.28f,
            accent,
            true,
            true);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(ScreenWidth / 2 - 260, 166, 520, 2),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.5f));

        DrawTextRightAligned(
            "PvE 区域",
            ScreenWidth - 28,
            26,
            0.88f,
            UiTheme.TextMuted,
            true);
        DrawTextRightAligned(
            CampaignFactionDisplayName(_activeCampaignFaction),
            ScreenWidth - 28,
            54,
            1.08f,
            accent,
            true);

        Rectangle banner = new(ScreenWidth / 2 - 300, 196, 600, 92);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, banner, 0.96f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(banner.X + 4, banner.Y + 6, 4, banner.Height - 12),
            accent);
        Texture2D? factionEmblem = _uiSkin.GetFactionEmblem(_activeCampaignFaction);
        Rectangle emblemRect = new(banner.X + 18, banner.Y + 12, 68, 68);
        if (factionEmblem != null)
        {
            _uiSkin.DrawIconFit(_spriteBatch, factionEmblem, emblemRect, Color.White);
        }
        else
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(banner.X + 24, banner.Y + 22, 54, 48),
                UiTheme.Mix(accent, UiTheme.VoidBlack, 0.42f));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(banner.X + 36, banner.Y + 32, 30, 28),
                accent);
        }
        _font.DrawFitted(
            _spriteBatch,
            "OFFLINE  INCIDENT",
            new Vector2(banner.X + 96, banner.Y + 18),
            banner.Width - 220,
            1.1f,
            UiTheme.BoneWhite,
            false,
            true);
        _font.DrawFitted(
            _spriteBatch,
            "独立阵营档案 · " + CampaignFactionSubtitle(_activeCampaignFaction),
            new Vector2(banner.X + 96, banner.Y + 50),
            banner.Width - 220,
            0.76f,
            UiTheme.TextMuted,
            false,
            true);
        DrawTextRightAligned(
            "任务 " + completedTasks + " / " + totalTasks,
            banner.Right - 22,
            banner.Y + 20,
            0.84f,
            UiTheme.BoneWhite,
            true);
        DrawTextRightAligned(
            "Lv." + _campaignProgress.Level,
            banner.Right - 22,
            banner.Y + 50,
            0.88f,
            UiTheme.TarnishedGold,
            true);

        List<MenuItem> items = GetMenuItems();
        _menuSelection = Math.Clamp(_menuSelection, 0, items.Count - 1);
        for (int i = 0; i < items.Count; i++)
        {
            Rectangle bounds = GetMenuItemBounds(i);
            bool selected = i == _menuSelection;
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, selected, selected ? 1f : 0.88f);
            if (selected)
            {
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(bounds.X + 10, bounds.Center.Y, 38, 2),
                    UiTheme.TarnishedGold);
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(bounds.Right - 48, bounds.Center.Y, 38, 2),
                    UiTheme.TarnishedGold);
            }
            if (i == 4 && _uiSkin.IconInsuranceVoucher != null)
            {
                _uiSkin.DrawIconFit(
                    _spriteBatch,
                    _uiSkin.IconInsuranceVoucher,
                    new Rectangle(bounds.X + 56, bounds.Y + 6, 24, 24),
                    Color.White);
            }
            _font.DrawInBox(
                _spriteBatch,
                items[i].Label,
                bounds,
                selected ? 1.28f : 1.12f,
                selected ? UiTheme.BoneWhite : UiTheme.TextMuted,
                TextAlign.Center,
                paddingX: 54f,
                shadow: true);
        }

        if (activeTask != null)
        {
            _font.DrawFitted(
                _spriteBatch,
                "当前任务：" + activeTask.Name +
                "  ·  " + CampaignMapInfo.Name(activeTask.MapStyle),
                new Vector2(ScreenWidth / 2f, 594f),
                ScreenWidth - 80,
                0.82f,
                UiTheme.TarnishedGold,
                true,
                true);
        }

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, ScreenHeight - 38, ScreenWidth, 38),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.92f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, ScreenHeight - 38, ScreenWidth, 1),
            UiTheme.WithAlpha(UiTheme.Border, 0.65f));
        _font.DrawInBox(
            _spriteBatch,
            "NEXTGEN BEDWARS · CAMPAIGN",
            new Rectangle(20, ScreenHeight - 38, 360, 38),
            0.72f,
            UiTheme.TarnishedGold,
            TextAlign.Left,
            paddingX: 0f,
            shadow: true);
        bool hasEndingOutro = GetCampaignEndingOutroLines() != null;
        DrawTextRightAligned(
            hasEndingOutro
                ? "W/S 选择   回车确认   [V] 重温结局演出   ESC 返回"
                : "W/S 选择   回车确认   ESC 返回",
            ScreenWidth - 20,
            ScreenHeight - 19,
            0.74f,
            hasEndingOutro ? UiTheme.TarnishedGold : UiTheme.TextMuted,
            true,
            verticallyCentered: true,
            maxWidth: ScreenWidth - 400);

        if (_menuStatusTimer > 0f)
        {
            _font.DrawFitted(
                _spriteBatch,
                _menuStatus,
                new Vector2(ScreenWidth / 2f, 632f),
                ScreenWidth - 80,
                0.76f,
                UiTheme.TarnishedGold,
                true,
                true);
        }

        DrawCampaignDialogueOverlay();
    }

    private void DrawCampaignMenuVignette()
    {
        for (int i = 0; i < 8; i++)
        {
            int alpha = 24 - i * 2;
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(i * 12, 0, 12, ScreenHeight),
                new Color(0, 0, 0, alpha));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(ScreenWidth - (i + 1) * 12, 0, 12, ScreenHeight),
                new Color(0, 0, 0, alpha));
        }
    }

    private void DrawCampaignMenuSkyline(Color accent)
    {
        int baseY = 166;
        int centerX = ScreenWidth / 2;
        for (int i = 0; i < 22; i++)
        {
            int width = 20 + (i * 13) % 32;
            int height = 18 + (i * 29) % 56;
            int x = centerX - 270 + i * 26;
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(x, baseY - height, width, height),
                new Color(5, 9, 12, 185));
        }
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(centerX - 300, baseY, 600, 3),
            accent * 0.26f);
    }

    private void DrawCampaignTasks()
    {
        Color accent = CampaignFactionSoulAccent(_activeCampaignFaction);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
        _font.Draw(
            _spriteBatch,
            "任务日志",
            new Vector2(46, 34),
            2.2f,
            UiTheme.BoneWhite,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            CampaignFactionDisplayName(_activeCampaignFaction) +
            " · 所有任务均可自由选择",
            new Vector2(48, 76),
            0.86f,
            accent,
            false,
            true);
        DrawTextRightAligned(
            "ESC 返回战役菜单",
            ScreenWidth - 28,
            38,
            0.8f,
            UiTheme.TextMuted,
            true);

        if (_selectedCampaign == null)
        {
            return;
        }

        float modalScale = _uiAnim.ModalScale;
        Rectangle listPanel = UiAnimator.ScaleRectCentered(new Rectangle(32, 118, 422, 510), modalScale);
        Rectangle detailPanel = UiAnimator.ScaleRectCentered(new Rectangle(474, 118, 774, 510), modalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, listPanel, 0.96f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, detailPanel, 0.96f);

        for (int i = 0; i < _selectedCampaign.Chapters.Count; i++)
        {
            CampaignChapter task = _selectedCampaign.Chapters[i];
            Rectangle row = GetCampaignTaskRowBounds(i);
            bool selected = i == _campaignTaskSelection;
            bool completed = _campaignProgress.IsMissionCompleted(task.Id);
            bool active = task.Id == _campaignProgress.ActiveMissionId;
            Color taskColor = CampaignMapInfo.Color(task.MapStyle);
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, row, selected, selected ? 1f : 0.88f);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(row.X + 2, row.Y + 4, 4, row.Height - 8),
                completed ? UiTheme.Green : active ? UiTheme.TarnishedGold : taskColor);
            _font.Draw(
                _spriteBatch,
                (i + 1).ToString("00"),
                new Vector2(row.X + 16, row.Y + 9),
                0.68f,
                UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                task.Name,
                new Vector2(row.X + 52, row.Y + 8),
                row.Width - 136,
                0.88f,
                selected ? UiTheme.BoneWhite : UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                CampaignMapInfo.Name(task.MapStyle),
                new Vector2(row.X + 52, row.Y + 36),
                row.Width - 70,
                0.68f,
                taskColor,
                false,
                true);
            DrawTextRightAligned(
                completed ? "已完成" : active ? "当前追踪" : "可接取",
                row.Right - 14,
                row.Y + 10,
                0.66f,
                completed
                    ? UiTheme.Green
                    : active
                        ? UiTheme.TarnishedGold
                        : UiTheme.TextMuted,
                true);
        }

        CampaignChapter selectedTask =
            _selectedCampaign.Chapters[_campaignTaskSelection];
        Color selectedColor = CampaignMapInfo.Color(selectedTask.MapStyle);
        bool selectedCompleted = _campaignProgress.IsMissionCompleted(selectedTask.Id);
        _font.DrawFitted(
            _spriteBatch,
            selectedTask.Name,
            new Vector2(detailPanel.X + 28, detailPanel.Y + 22),
            detailPanel.Width - 56,
            1.5f,
            UiTheme.BoneWhite,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            CampaignMapInfo.Name(selectedTask.MapStyle) +
            " · 危险等级 " + CampaignMapInfo.Danger(selectedTask.MapStyle),
            new Vector2(detailPanel.X + 30, detailPanel.Y + 62),
            0.84f,
            selectedColor,
            false,
            true);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(detailPanel.X + 28, detailPanel.Y + 94, detailPanel.Width - 56, 1),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.55f));
        DrawWrappedText(
            selectedTask.Description,
            new Vector2(detailPanel.X + 30, detailPanel.Y + 116),
            detailPanel.Width - 60,
            1.0f,
            UiTheme.BoneWhite,
            4);

        Rectangle objectiveBox = new(
            detailPanel.X + 28,
            detailPanel.Y + 238,
            detailPanel.Width - 56,
            128);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, objectiveBox, 0.92f, borderPixels: 10);
        _font.Draw(
            _spriteBatch,
            "任务要求",
            new Vector2(objectiveBox.X + 16, objectiveBox.Y + 12),
            0.8f,
            UiTheme.TarnishedGold,
            false,
            true);
        DrawWrappedText(
            selectedTask.Objective,
            new Vector2(objectiveBox.X + 16, objectiveBox.Y + 40),
            objectiveBox.Width - 32,
            0.9f,
            UiTheme.BoneWhite,
            3);
        _font.Draw(
            _spriteBatch,
            "撤离点：" + selectedTask.ExtractionName,
            new Vector2(objectiveBox.X + 16, objectiveBox.Bottom - 25),
            0.72f,
            UiTheme.SoulCyan,
            false,
            true);

        _font.Draw(
            _spriteBatch,
            "奖励 " + selectedTask.ExperienceReward + " EXP",
            new Vector2(detailPanel.X + 30, detailPanel.Y + 390),
            0.9f,
            UiTheme.TarnishedGold,
            false,
            true);
        DrawTextRightAligned(
            selectedCompleted
                ? "状态：已完成，可重复部署"
                : selectedTask.Id == _campaignProgress.ActiveMissionId
                    ? "状态：当前追踪任务"
                    : "状态：可接取",
            detailPanel.Right - 30,
            detailPanel.Y + 390,
            0.82f,
            selectedCompleted ? UiTheme.Green : UiTheme.TextMuted,
            true,
            maxWidth: detailPanel.Width - 240);

        bool hasBriefing = selectedTask.BriefingLines != null &&
                           selectedTask.BriefingLines.Count > 0;
        bool hasOutro = selectedCompleted &&
                        selectedTask.OutroLines != null &&
                        selectedTask.OutroLines.Count > 0;
        if (hasBriefing || hasOutro)
        {
            string dialoguePrompt = hasBriefing && hasOutro
                ? "[V] 播放战前简报   ·   [O] 回顾结局演出"
                : hasBriefing
                    ? "[V] 播放战前简报"
                    : "[O] 回顾结局演出";
            _font.Draw(
                _spriteBatch,
                dialoguePrompt,
                new Vector2(detailPanel.X + 30, detailPanel.Y + 432),
                0.82f,
                UiTheme.SoulCyan,
                false,
                true);
        }

        DrawCampaignWarehouseButton(
            new Rectangle(505, 658, 220, 38),
            "设为当前任务",
            UiTheme.SoulCyan);
        DrawCampaignWarehouseButton(
            new Rectangle(741, 658, 260, 38),
            "选择部署地图",
            UiTheme.TarnishedGold);
        _font.Draw(
            _spriteBatch,
            "W/S 选择任务   回车部署   [V] 简报   ESC 返回",
            new Vector2(450, 706),
            0.72f,
            UiTheme.TextMuted,
            true,
            true);

        DrawCampaignDialogueOverlay();
    }

    private void DrawCampaignMapSelect()
    {
        Color accent = CampaignMapInfo.Color(CampaignMapStyleAt(_campaignMapSelection));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
        _font.Draw(
            _spriteBatch,
            "选择地点",
            new Vector2(ScreenWidth / 2f, 28f),
            2.25f,
            UiTheme.BoneWhite,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            CampaignFactionDisplayName(_activeCampaignFaction) + " PvE 区域",
            new Vector2(ScreenWidth / 2f, 72f),
            0.82f,
            UiTheme.TarnishedGold,
            true,
            true);
        DrawTextRightAligned(
            "ESC 返回",
            ScreenWidth - 28,
            32,
            0.8f,
            UiTheme.TextMuted,
            true);

        float modalScale = _uiAnim.ModalScale;
        Rectangle mapArea = UiAnimator.ScaleRectCentered(new Rectangle(32, 112, 630, 548), modalScale);
        Rectangle detail = UiAnimator.ScaleRectCentered(new Rectangle(682, 112, 566, 548), modalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, mapArea, 0.95f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, detail, 0.96f);

        for (int i = 0; i < 4; i++)
        {
            float y = 150f + i * 112f;
            DrawHotbarLine(
                new Vector2(110, y - 22),
                new Vector2(590, y + 62),
                UiTheme.WithAlpha(UiTheme.Border, 0.25f),
                2f);
        }

        CampaignChapter? activeTask = GetActiveCampaignTask();
        for (int i = 0; i < 3; i++)
        {
            MapStyle style = CampaignMapStyleAt(i);
            Rectangle node = GetCampaignMapNodeBounds(i);
            bool selected = i == _campaignMapSelection;
            bool taskMap = activeTask?.MapStyle == style;
            Color color = CampaignMapInfo.Color(style);
            _uiSkin.DrawPanel9Slice(
                _spriteBatch,
                _pixel,
                node,
                selected ? 0.98f : 0.86f,
                selected ? Color.White : UiTheme.Mix(Color.White, UiTheme.VoidBlack, 0.22f),
                10);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(node.X + 3, node.Y + 5, selected ? 6 : 3, node.Height - 10),
                selected ? UiTheme.TarnishedGold : color);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(node.X + 22, node.Y + 22, 18, 18),
                color);
            _font.DrawFitted(
                _spriteBatch,
                CampaignMapInfo.Name(style),
                new Vector2(node.X + 54, node.Y + 13),
                taskMap ? node.Width - 196 : node.Width - 72,
                1.05f,
                selected ? UiTheme.BoneWhite : UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                "危险等级 " + CampaignMapInfo.Danger(style) +
                "   " + CampaignMapInfo.Extractions(style),
                new Vector2(node.X + 54, node.Y + 48),
                node.Width - 72,
                0.72f,
                color,
                false,
                true);
            if (taskMap)
            {
                DrawTextRightAligned(
                    "当前任务目标地图",
                    node.Right - 16,
                    node.Y + 16,
                    0.68f,
                    UiTheme.TarnishedGold,
                    true);
            }
        }

        MapStyle selectedStyle = CampaignMapStyleAt(_campaignMapSelection);
        Rectangle preview = new(detail.X + 24, detail.Y + 26, detail.Width - 48, 136);
        _spriteBatch.Draw(_pixel, preview, CampaignMapTheme.Background(selectedStyle));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(preview.X + 18, preview.Y + 82, preview.Width - 36, 22),
            CampaignMapTheme.Floor(selectedStyle));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(preview.X + 54, preview.Y + 48, preview.Width - 108, 46),
            CampaignMapTheme.Wall(selectedStyle));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(preview.X, preview.Y, preview.Width, 1),
            UiTheme.Border);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(preview.X, preview.Bottom - 1, preview.Width, 1),
            UiTheme.Border);
        _font.Draw(
            _spriteBatch,
            CampaignMapInfo.Name(selectedStyle),
            new Vector2(preview.X + 16, preview.Y + 14),
            1.2f,
            UiTheme.BoneWhite,
            false,
            true);

        _font.Draw(
            _spriteBatch,
            CampaignMapInfo.Name(selectedStyle),
            new Vector2(detail.X + 26, detail.Y + 180),
            1.55f,
            UiTheme.TarnishedGold,
            false,
            true);
        DrawWrappedText(
            CampaignMapInfo.Description(selectedStyle),
            new Vector2(detail.X + 26, detail.Y + 218),
            detail.Width - 52,
            0.88f,
            UiTheme.BoneWhite,
            3);
        _font.Draw(
            _spriteBatch,
            "危险等级：" + CampaignMapInfo.Danger(selectedStyle) +
            "    撤离点：" + CampaignMapInfo.Extractions(selectedStyle),
            new Vector2(detail.X + 26, detail.Y + 306),
            0.78f,
            accent,
            false,
            true);
        DrawWrappedText(
            "主要物资：" + CampaignMapInfo.Loot(selectedStyle),
            new Vector2(detail.X + 26, detail.Y + 340),
            detail.Width - 52,
            0.8f,
            UiTheme.SoulCyan,
            2);
        DrawWrappedText(
            "地图事件：" + CampaignMapInfo.Event(selectedStyle),
            new Vector2(detail.X + 26, detail.Y + 390),
            detail.Width - 52,
            0.8f,
            UiTheme.TarnishedGold,
            2);

        if (activeTask != null)
        {
            bool matches = activeTask.MapStyle == selectedStyle;
            _font.Draw(
                _spriteBatch,
                matches
                    ? "当前任务可在此地图结算"
                    : "当前任务目标：" + CampaignMapInfo.Name(activeTask.MapStyle),
                new Vector2(detail.X + 26, detail.Bottom - 56),
                0.8f,
                matches ? UiTheme.Green : UiTheme.CrimsonBlood,
                false,
                true);
        }

        DrawCampaignWarehouseButton(
            new Rectangle(780, 650, 290, 42),
            "确认部署",
            UiTheme.TarnishedGold);
        _font.Draw(
            _spriteBatch,
            "W/S 或 1/2/3 选择地图   回车确认   ESC 返回",
            new Vector2(325, 706),
            0.72f,
            UiTheme.TextMuted,
            true,
            true);
        if (_menuStatusTimer > 0f)
        {
            _font.Draw(
                _spriteBatch,
                _menuStatus,
                new Vector2(ScreenWidth / 2f, 626f),
                0.74f,
                UiTheme.CrimsonBlood,
                true,
                true);
        }
    }

    private void DrawCampaignFactionSelect()
    {
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
        _font.Draw(
            _spriteBatch,
            "选择战役阵营",
            new Vector2(ScreenWidth / 2f, 44f),
            2.65f,
            UiTheme.BoneWhite,
            true,
            true);
        _font.Draw(
            _spriteBatch,
            "每个阵营拥有独立仓库、货币、任务与保险档案",
            new Vector2(ScreenWidth / 2f, 91f),
            0.92f,
            UiTheme.TarnishedGold,
            true,
            true);
        DrawTextRightAligned(
            "ESC 返回",
            ScreenWidth - 28,
            40,
            0.86f,
            UiTheme.TextMuted,
            true);

        for (int i = 0; i < 3; i++)
        {
            RaidFaction faction = CampaignFactionAt(i);
            CampaignDefinition? campaign = CampaignRegistry.GetCampaigns()
                .FirstOrDefault(item => item.Faction == faction);
            CampaignProgress profile = _campaignProfiles[faction];
            Rectangle baseCard = GetCampaignFactionCardBounds(i);
            int cardLift = (int)_uiAnim.GetCardLift(i);
            Rectangle card = new(baseCard.X, baseCard.Y - cardLift, baseCard.Width, baseCard.Height);
            bool selected = i == _menuSelection;
            bool active = faction == _activeCampaignFaction;
            Color color = CampaignFactionSoulAccent(faction);
            float glowPulse = UiAnimator.Pulse(_uiAnim.UiTime, 2.8f);
            if (cardLift > 0)
            {
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(baseCard.X + 8, baseCard.Bottom - 4, baseCard.Width - 16, 6 + cardLift / 2),
                    UiTheme.WithAlpha(UiTheme.VoidBlack, 0.42f * Math.Clamp(cardLift / 8f, 0f, 1f)));
            }
            _uiSkin.DrawPanel9Slice(
                _spriteBatch,
                _pixel,
                card,
                selected ? 0.98f : 0.9f,
                selected ? Color.White : UiTheme.Mix(Color.White, UiTheme.VoidBlack, 0.2f));
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(card.X + 4, card.Y + 4, card.Width - 8, 4),
                selected ? UiTheme.TarnishedGold : color);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(card.X + 4, card.Y + 4, 4, card.Height - 8),
                UiTheme.WithAlpha(color, selected ? 0.95f : 0.65f));

            float emblemBob = selected ? MathF.Sin(_uiAnim.UiTime * 2.8f) * 3.5f : 0f;
            int emblemBobY = (int)MathF.Round(emblemBob);
            Texture2D? emblem = _uiSkin.GetFactionEmblem(faction);
            Rectangle emblemRect = new(card.Center.X - 78, card.Y + 108 + emblemBobY, 156, 156);
            if (emblem != null)
            {
                _spriteBatch.Draw(
                    _glow,
                    emblemRect.Center.ToVector2(),
                    null,
                    color * (selected ? 0.24f + 0.14f * glowPulse : 0.16f),
                    0f,
                    new Vector2(64f),
                    selected ? 1.85f + 0.12f * glowPulse : 1.85f,
                    SpriteEffects.None,
                    0f);
                _uiSkin.DrawIconFit(_spriteBatch, emblem, emblemRect, Color.White);
            }
            else
            {
                DrawCampaignFactionAvatar(
                    new Vector2(card.Center.X, card.Y + 174 + emblemBob),
                    faction,
                    color);
            }

            _font.Draw(
                _spriteBatch,
                CampaignFactionDisplayName(faction),
                new Vector2(card.X + 24, card.Y + 26),
                1.5f,
                UiTheme.BoneWhite,
                false,
                true);
            _font.Draw(
                _spriteBatch,
                CampaignFactionSubtitle(faction),
                new Vector2(card.X + 24, card.Y + 61),
                0.78f,
                color,
                false,
                true);
            bool corrupted = _corruptedCampaignSaves.ContainsKey(faction);
            DrawTextRightAligned(
                corrupted ? "存档损坏" : active ? "当前阵营" : "独立档案",
                card.Right - 22,
                card.Y + 28,
                0.74f,
                corrupted
                    ? UiTheme.CrimsonBlood
                    : active
                        ? UiTheme.Green
                        : UiTheme.TextMuted,
                true);

            Rectangle info = new(card.X + 18, card.Y + 334, card.Width - 36, 130);
            _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, info, 0.88f, borderPixels: 8);
            _font.DrawFitted(
                _spriteBatch,
                campaign?.Name ?? CampaignFactionDisplayName(faction),
                new Vector2(info.X + 14, info.Y + 10),
                info.Width - 28,
                0.86f,
                UiTheme.BoneWhite,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                "Lv." + profile.Level +
                "   任务 " + profile.CompletedMissionIds.Count + "/5" +
                "   撤离 " + profile.SuccessfulExtractions,
                new Vector2(info.X + 14, info.Y + 38),
                info.Width - 28,
                0.72f,
                UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                "铁 " + profile.Iron +
                "   金 " + profile.Gold +
                "   钻 " + profile.Diamond,
                new Vector2(info.X + 14, info.Y + 64),
                info.Width - 28,
                0.72f,
                UiTheme.TarnishedGold,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                "仓库装备 " +
                (profile.StoneSwordCount + profile.IronSwordCount +
                 profile.DiamondSwordCount + profile.BowCount +
                 profile.RifleCount + profile.HeavyRifleCount +
                 profile.IronArmorCount + profile.DiamondArmorCount +
                 profile.BasicSupplyCount + profile.AssaultSupplyCount +
                 profile.HeavySupplyCount),
                new Vector2(info.X + 14, info.Y + 90),
                info.Width - 28,
                0.72f,
                UiTheme.SoulCyan,
                false,
                true);

            _font.DrawFitted(
                _spriteBatch,
                CampaignFactionDescription(faction),
                new Vector2(card.X + 20, card.Y + 308),
                card.Width - 40,
                0.72f,
                UiTheme.TextMuted,
                false,
                true);
            Rectangle action = new(card.X + 18, card.Bottom - 28, card.Width - 36, 20);
            _font.Draw(
                _spriteBatch,
                active ? "当前 · 回车继续" : selected ? "回车选择" : "点击选择",
                action.Center.ToVector2(),
                selected ? 0.88f : 0.76f,
                selected ? UiTheme.TarnishedGold : UiTheme.TextMuted,
                true,
                true);
            if (selected)
            {
                float bandAlpha = 0.22f + 0.30f * glowPulse;
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(card.X + 8, card.Bottom - 10, card.Width - 16, 6),
                    UiTheme.WithAlpha(color, bandAlpha * 0.55f));
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(card.X + 16, card.Bottom - 5, card.Width - 32, 2),
                    UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.45f + 0.45f * glowPulse));
                _spriteBatch.Draw(
                    _glow,
                    new Vector2(card.Center.X, card.Bottom - 8),
                    null,
                    UiTheme.WithAlpha(color, 0.18f + 0.16f * glowPulse),
                    0f,
                    new Vector2(64f),
                    new Vector2(2.1f, 0.35f),
                    SpriteEffects.None,
                    0f);
            }
        }

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, ScreenHeight - 42, ScreenWidth, 42),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.92f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, ScreenHeight - 42, ScreenWidth, 1),
            UiTheme.WithAlpha(UiTheme.Border, 0.65f));
        _font.DrawFitted(
            _spriteBatch,
            "A/D 或方向键选择   1/2/3 快速进入   回车确认   ESC 返回主菜单",
            new Vector2(ScreenWidth / 2f, ScreenHeight - 21f),
            ScreenWidth - 64,
            0.78f,
            UiTheme.TextMuted,
            true,
            true);
    }

    private void DrawCampaignFactionAvatar(
        Vector2 center,
        RaidFaction faction,
        Color color)
    {
        _spriteBatch.Draw(
            _glow,
            center,
            null,
            color * 0.18f,
            0f,
            new Vector2(64f),
            1.7f,
            SpriteEffects.None,
            0f);
        Color dark = UiTheme.Mix(color, Color.Black, 0.55f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)center.X - 44, (int)center.Y - 112, 88, 82),
            dark);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)center.X - 70, (int)center.Y - 18, 140, 132),
            color * 0.82f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)center.X - 96, (int)center.Y - 4, 28, 112),
            dark);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle((int)center.X + 68, (int)center.Y - 4, 28, 112),
            dark);
        Rectangle visor = faction switch
        {
            RaidFaction.Auditors => new Rectangle((int)center.X - 34, (int)center.Y - 88, 68, 18),
            RaidFaction.FurryGuard => new Rectangle((int)center.X - 30, (int)center.Y - 88, 60, 12),
            _ => new Rectangle((int)center.X - 24, (int)center.Y - 88, 48, 14)
        };
        _spriteBatch.Draw(_pixel, visor, new Color(8, 12, 17));
        if (faction == RaidFaction.Scavengers)
        {
            DrawHotbarLine(
                center + new Vector2(42f, 12f),
                center + new Vector2(82f, -34f),
                new Color(210, 180, 90),
                5f);
        }
        else if (faction == RaidFaction.FurryGuard)
        {
            _spriteBatch.Draw(
                _pixel,
                new Rectangle((int)center.X - 8, (int)center.Y - 130, 16, 18),
                new Color(245, 205, 90));
        }
    }

    private static string CampaignFactionDisplayName(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => "清算者",
            RaidFaction.FurryGuard => "福瑞卫队",
            RaidFaction.Scavengers => "拾荒者",
            _ => "未知阵营"
        };
    }

    private static string CampaignFactionSubtitle(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => "秩序 · 合规 · 举报",
            RaidFaction.FurryGuard => "领地 · 排外 · 生存",
            RaidFaction.Scavengers => "中立 · 利益 · 撤离",
            _ => string.Empty
        };
    }

    private static string CampaignFactionDescription(RaidFaction faction)
    {
        return faction switch
        {
            RaidFaction.Auditors => "收集 EULA 与隐私证据，活着带出服务器。",
            RaidFaction.FurryGuard => "守卫服务器领地，猎杀并举报入侵者。",
            RaidFaction.Scavengers => "不站队，只搜集物资并活着撤离。",
            _ => string.Empty
        };
    }

    private void DrawCampaignMerchants()
    {
        Color factionColor = CampaignFactionSoulAccent(_activeCampaignFaction);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.74f));
        _font.Draw(
            _spriteBatch,
            "商人",
            new Vector2(42, 32),
            2.25f,
            UiTheme.BoneWhite,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            CampaignFactionDisplayName(_activeCampaignFaction) +
            " · 商人解锁进度",
            new Vector2(46, 76),
            0.84f,
            factionColor,
            false,
            true);
        DrawTextRightAligned(
            "A/D 切换商人   1-5 快速选择   W/S 选择商品   回车购买   ESC 返回",
            ScreenWidth - 28,
            16,
            0.72f,
            UiTheme.TextMuted,
            true,
            maxWidth: ScreenWidth - 260);

        int completedTasks = _campaignProgress.CompletedMissionIds.Count;
        for (int i = 0; i < CampaignMerchantTypes.Length; i++)
        {
            CampaignMerchantType merchant = CampaignMerchantTypes[i];
            Rectangle baseTab = GetCampaignMerchantTabBounds(i);
            int tabShakeX = _uiAnim.GetRejectShakeOffsetX(baseTab);
            float tabRejectFlash = _uiAnim.GetRejectFlashAlpha(baseTab);
            Rectangle tab = new(baseTab.X + tabShakeX, baseTab.Y, baseTab.Width, baseTab.Height);
            bool selected = i == _campaignMerchantSelection;
            bool unlocked = CampaignMerchantCatalog.IsUnlocked(
                _activeCampaignFaction,
                merchant,
                completedTasks,
                out string requirement);
            Color color = CampaignMerchantCatalog.Color(merchant);
            _uiSkin.DrawPanel9Slice(
                _spriteBatch,
                _pixel,
                tab,
                selected ? 0.98f : 0.86f,
                selected ? Color.White : UiTheme.Mix(Color.White, UiTheme.VoidBlack, 0.22f),
                10);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(tab.X + 3, tab.Y + 5, selected ? 6 : 3, tab.Height - 10),
                unlocked ? (selected ? UiTheme.TarnishedGold : color) : UiTheme.WithAlpha(UiTheme.TextMuted, 0.45f));
            Rectangle merchantPortraitSlot = new(tab.X + 16, tab.Y + (tab.Height - 48) / 2, 48, 48);
            UiSlotStyle merchantSlotStyle = selected
                ? UiSlotStyle.Selected
                : unlocked
                    ? UiSlotStyle.Soul
                    : UiSlotStyle.Normal;
            Texture2D? merchantPortrait = _uiSkin.GetMerchantPortrait(merchant) ??
                                          GetCampaignMerchantIcon(merchant);
            _uiSkin.DrawSlot(
                _spriteBatch,
                _pixel,
                merchantPortraitSlot,
                merchantSlotStyle,
                merchantPortrait,
                unlocked ? 1f : 0.65f,
                3,
                unlocked ? Color.White : UiTheme.TextMuted);
            if (selected)
            {
                Color goldFrame = UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.9f);
                _spriteBatch.Draw(_pixel, new Rectangle(merchantPortraitSlot.X, merchantPortraitSlot.Y, merchantPortraitSlot.Width, 1), goldFrame);
                _spriteBatch.Draw(_pixel, new Rectangle(merchantPortraitSlot.X, merchantPortraitSlot.Bottom - 1, merchantPortraitSlot.Width, 1), goldFrame);
                _spriteBatch.Draw(_pixel, new Rectangle(merchantPortraitSlot.X, merchantPortraitSlot.Y, 1, merchantPortraitSlot.Height), goldFrame);
                _spriteBatch.Draw(_pixel, new Rectangle(merchantPortraitSlot.Right - 1, merchantPortraitSlot.Y, 1, merchantPortraitSlot.Height), goldFrame);
            }
            _font.DrawFitted(
                _spriteBatch,
                CampaignMerchantCatalog.Name(merchant),
                new Vector2(tab.X + 74, tab.Y + 13),
                tab.Width - 104,
                0.98f,
                unlocked ? UiTheme.BoneWhite : UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                unlocked
                    ? CampaignMerchantCatalog.Description(merchant)
                    : requirement,
                new Vector2(tab.X + 74, tab.Y + 42),
                tab.Width - 88,
                0.66f,
                unlocked ? UiTheme.TextMuted : UiTheme.CrimsonBlood,
                false,
                true);
            DrawTextRightAligned(
                (i + 1).ToString(),
                tab.Right - 12,
                tab.Y + 10,
                0.66f,
                UiTheme.TarnishedGold,
                true);
            DrawCampaignRejectFlash(tab, tabRejectFlash);
        }

        Rectangle panel = UiAnimator.ScaleRectCentered(new Rectangle(386, 112, 860, 520), _uiAnim.ModalScale);
        CampaignMerchantType selectedMerchant = SelectedCampaignMerchant;
        bool selectedUnlocked = CampaignMerchantCatalog.IsUnlocked(
            _activeCampaignFaction,
            selectedMerchant,
            completedTasks,
            out string selectedRequirement);
        Color selectedColor = CampaignMerchantCatalog.Color(selectedMerchant);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.96f);
        Rectangle selectedPortraitSlot = new(panel.X + 24, panel.Y + 14, 64, 64);
        Texture2D? selectedPortrait = _uiSkin.GetMerchantPortrait(selectedMerchant) ??
                                      GetCampaignMerchantIcon(selectedMerchant);
        _uiSkin.DrawSlot(
            _spriteBatch,
            _pixel,
            selectedPortraitSlot,
            selectedUnlocked ? UiSlotStyle.Selected : UiSlotStyle.Normal,
            selectedPortrait,
            selectedUnlocked ? 1f : 0.65f,
            4,
            selectedUnlocked ? Color.White : UiTheme.TextMuted);
        Color headerFrameColor = selectedUnlocked
            ? UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.92f)
            : UiTheme.WithAlpha(UiTheme.Border, 0.7f);
        _spriteBatch.Draw(_pixel, new Rectangle(selectedPortraitSlot.X, selectedPortraitSlot.Y, selectedPortraitSlot.Width, 1), headerFrameColor);
        _spriteBatch.Draw(_pixel, new Rectangle(selectedPortraitSlot.X, selectedPortraitSlot.Bottom - 1, selectedPortraitSlot.Width, 1), headerFrameColor);
        _spriteBatch.Draw(_pixel, new Rectangle(selectedPortraitSlot.X, selectedPortraitSlot.Y, 1, selectedPortraitSlot.Height), headerFrameColor);
        _spriteBatch.Draw(_pixel, new Rectangle(selectedPortraitSlot.Right - 1, selectedPortraitSlot.Y, 1, selectedPortraitSlot.Height), headerFrameColor);
        _font.Draw(
            _spriteBatch,
            CampaignMerchantCatalog.Name(selectedMerchant),
            new Vector2(panel.X + 102, panel.Y + 18),
            1.55f,
            selectedUnlocked ? UiTheme.BoneWhite : UiTheme.TextMuted,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            selectedUnlocked
                ? CampaignMerchantCatalog.Description(selectedMerchant)
                : selectedRequirement,
            new Vector2(panel.X + 104, panel.Y + 56),
            0.8f,
            selectedUnlocked ? UiTheme.TarnishedGold : UiTheme.CrimsonBlood,
            false,
            true);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 24, panel.Y + 86, panel.Width - 48, 1),
            UiTheme.WithAlpha(UiTheme.TarnishedGold, 0.45f));

        if (selectedUnlocked)
        {
            IReadOnlyList<CampaignMerchantOffer> offers =
                CampaignMerchantCatalog.GetOffers(selectedMerchant);
            _campaignMerchantOfferSelection = Math.Clamp(
                _campaignMerchantOfferSelection,
                0,
                Math.Max(0, offers.Count - 1));
            for (int i = 0; i < offers.Count; i++)
            {
                CampaignMerchantOffer offer = offers[i];
                Rectangle baseRow = GetCampaignMerchantOfferBounds(i);
                int rejectOffsetX = _uiAnim.GetRejectShakeOffsetX(baseRow);
                float rejectFlash = _uiAnim.GetRejectFlashAlpha(baseRow);
                Rectangle row = new(baseRow.X + rejectOffsetX, baseRow.Y, baseRow.Width, baseRow.Height);
                bool selected = i == _campaignMerchantOfferSelection;
                bool hovered = baseRow.Contains(Mouse.GetState().Position);
                int stock = GetCampaignStashItemCount(offer.Group, offer.Variant);
                _uiSkin.DrawPanel9Slice(
                    _spriteBatch,
                    _pixel,
                    row,
                    selected || hovered ? 0.98f : 0.88f,
                    selected || hovered ? Color.White : UiTheme.Mix(Color.White, UiTheme.VoidBlack, 0.18f),
                    8);
                _spriteBatch.Draw(
                    _pixel,
                    new Rectangle(row.X + 3, row.Y + 4, selected ? 4 : 2, row.Height - 8),
                    selected ? UiTheme.TarnishedGold : selectedColor);
                Rectangle offerIconSlot = new(row.X + 10, row.Y + 8, 40, 40);
                _uiSkin.DrawSlot(
                    _spriteBatch,
                    _pixel,
                    offerIconSlot,
                    selected || hovered ? UiSlotStyle.Selected : UiSlotStyle.Normal,
                    GetCampaignStashItemIcon(offer.Group, offer.Variant),
                    1f,
                    5);
                _font.DrawFitted(
                    _spriteBatch,
                    offer.Name,
                    new Vector2(row.X + 58, row.Y + 9),
                    row.Width - 200,
                    0.92f,
                    UiTheme.BoneWhite,
                    false,
                    true);
                _font.DrawFitted(
                    _spriteBatch,
                    offer.Detail + " · 仓库 " + stock,
                    new Vector2(row.X + 58, row.Y + 33),
                    row.Width - 200,
                    0.66f,
                    UiTheme.TextMuted,
                    false,
                    true);
                string price = CampaignEquipmentInfo.FormatCost(
                    offer.Iron,
                    offer.Gold,
                    offer.Diamond);
                DrawTextRightAligned(
                    price,
                    row.Right - 16,
                    row.Center.Y,
                    0.86f,
                    selectedMerchant == CampaignMerchantType.BlackMarket
                        ? UiTheme.CrimsonBlood
                        : UiTheme.TarnishedGold,
                    true,
                    verticallyCentered: true,
                    maxWidth: 132f);
                DrawCampaignRejectFlash(row, rejectFlash);
            }
            DrawCampaignConfirmPulse();
            if (offers.Count == 0)
            {
                _font.Draw(
                    _spriteBatch,
                    "当前没有商品",
                    panel.Center.ToVector2(),
                    1.0f,
                    UiTheme.TextMuted,
                    true,
                    true);
            }
        }
        else
        {
            _font.Draw(
                _spriteBatch,
                "该商人对当前阵营不可用",
                new Vector2(panel.Center.X, panel.Center.Y - 12),
                1.25f,
                UiTheme.CrimsonBlood,
                true,
                true);
            _font.Draw(
                _spriteBatch,
                selectedRequirement,
                new Vector2(panel.Center.X, panel.Center.Y + 34),
                0.9f,
                UiTheme.TextMuted,
                true,
                true);
        }

        string factionRule = _activeCampaignFaction switch
        {
            RaidFaction.Auditors =>
                "清算者：开局仅黑商，完成 1/2/3 个任务依次解锁护甲商、武器商、道具商",
            RaidFaction.FurryGuard =>
                "福瑞卫队：供应商开局可用，完成 1/2/3 个任务依次解锁护甲商、武器商、道具商",
            RaidFaction.Scavengers =>
                "拾荒者：只能使用黑商；每次部署前免费补齐石剑、弓和基础补给",
            _ => string.Empty
        };
        _font.DrawFitted(
            _spriteBatch,
            factionRule,
            new Vector2(42, 640),
            ScreenWidth - 84,
            0.74f,
            UiTheme.TextMuted,
            false,
            true);
        DrawCampaignResourceChip(
            new Rectangle(920, 42, 100, 32),
            "铁",
            _campaignProgress.Iron,
            UiTheme.BoneWhite,
            _uiSkin.GetResourceIcon(ResourceKind.Iron));
        DrawCampaignResourceChip(
            new Rectangle(1026, 42, 82, 32),
            "金",
            _campaignProgress.Gold,
            UiTheme.TarnishedGold,
            _uiSkin.GetResourceIcon(ResourceKind.Gold));
        DrawCampaignResourceChip(
            new Rectangle(1114, 42, 82, 32),
            "钻",
            _campaignProgress.Diamond,
            UiTheme.SoulCyan,
            _uiSkin.GetResourceIcon(ResourceKind.Diamond));
        if (_menuStatusTimer > 0f)
        {
            _font.Draw(
                _spriteBatch,
                _menuStatus,
                new Vector2(ScreenWidth / 2f, 668f),
                0.78f,
                UiTheme.TarnishedGold,
                true,
                true);
        }
    }

    private void DrawCampaignWarehouse()
    {
        Color accent = UiTheme.TarnishedGold;
        Color cyan = UiTheme.SoulCyan;
        Point mousePosition = Mouse.GetState().Position;

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.72f));
        _font.Draw(
            _spriteBatch,
            "STASH",
            new Vector2(30, 14),
            0.72f,
            accent,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            "战役仓库",
            new Vector2(28, 34),
            1.85f,
            UiTheme.BoneWhite,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            "装备槽",
            new Vector2(30, 76),
            0.84f,
            UiTheme.TextMuted,
            false,
            true);
        _font.Draw(
            _spriteBatch,
            "仓库网格",
            new Vector2(634, 68),
            0.86f,
            UiTheme.TextMuted,
            false,
            true);

        DrawCampaignResourceChip(
            new Rectangle(1020, 26, 92, 34),
            "铁",
            _campaignProgress.Iron,
            UiTheme.BoneWhite,
            _uiSkin.GetResourceIcon(ResourceKind.Iron));
        DrawCampaignResourceChip(
            new Rectangle(1118, 26, 70, 34),
            "金",
            _campaignProgress.Gold,
            UiTheme.TarnishedGold,
            _uiSkin.GetResourceIcon(ResourceKind.Gold));
        DrawCampaignResourceChip(
            new Rectangle(1194, 26, 70, 34),
            "钻",
            _campaignProgress.Diamond,
            UiTheme.SoulCyan,
            _uiSkin.GetResourceIcon(ResourceKind.Diamond));

        float modalScale = _uiAnim.ModalScale;
        Rectangle equipmentPanel = UiAnimator.ScaleRectCentered(new Rectangle(24, 100, 590, 532), modalScale);
        Rectangle stashPanel = UiAnimator.ScaleRectCentered(new Rectangle(628, 92, 628, 540), modalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, equipmentPanel, 0.96f);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, stashPanel, 0.96f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(equipmentPanel.X + 4, equipmentPanel.Y + 4, equipmentPanel.Width - 8, 3),
            cyan);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(stashPanel.X + 4, stashPanel.Y + 4, stashPanel.Width - 8, 3),
            accent);

        DrawCampaignPaperDoll();
        for (int slot = 0; slot < 5; slot++)
        {
            Rectangle bounds = GetCampaignEquipmentSlotBounds(slot);
            CampaignEquipmentSelection choice = _campaignEquipment.Clone();
            int variant = GetCampaignEquipmentVariant(slot);
            SetCampaignEquipmentVariant(choice, slot, variant);
            bool emptyArmor = slot == 0 && _campaignEquipment.Armor == CampaignArmorOption.None;
            bool emptyWeapon = slot is 1 or 2 or 3 &&
                               variant == (int)CampaignWeaponKind.None;
            bool isEmpty = emptyArmor || emptyWeapon;
            int count = emptyWeapon ? 0 : _campaignProgress.GetEquipmentCount(slot, choice);
            bool equipped = !isEmpty && count > 0;
            bool hovered = bounds.Contains(mousePosition);
            bool isDragTarget = _campaignWarehouseDragging &&
                                ((_campaignWarehouseDragSlot == 0 && slot == 0) ||
                                 (_campaignWarehouseDragSlot == 1 && slot is 1 or 2 or 3) ||
                                 (_campaignWarehouseDragSlot == 2 && slot == 4));
            UiSlotStyle slotStyle = hovered || isDragTarget
                ? UiSlotStyle.Selected
                : equipped
                    ? UiSlotStyle.Soul
                    : UiSlotStyle.Normal;
            Color itemColor = CampaignEquipmentSlotColor(slot);

            _uiSkin.DrawPanel9Slice(
                _spriteBatch,
                _pixel,
                bounds,
                hovered || isDragTarget ? 0.98f : 0.9f,
                hovered || isDragTarget ? Color.White : UiTheme.Mix(Color.White, UiTheme.VoidBlack, 0.16f),
                8);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(bounds.X + 3, bounds.Y + 4, 3, bounds.Height - 8),
                hovered || isDragTarget ? UiTheme.TarnishedGold : equipped ? UiTheme.SoulCyan : itemColor);

            Rectangle iconSlot = new(bounds.X + 10, bounds.Y + 8, 56, 56);
            Texture2D? slotIcon = GetCampaignEquipmentSlotIcon(slot);
            _uiSkin.DrawSlot(_spriteBatch, _pixel, iconSlot, slotStyle, slotIcon, 1f, 6);

            _font.DrawFitted(
                _spriteBatch,
                CampaignEquipmentSlotTitle(slot),
                new Vector2(bounds.X + 74, bounds.Y + 9),
                bounds.Width - 150,
                0.72f,
                UiTheme.TextMuted,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                CampaignEquipmentSlotItemName(slot),
                new Vector2(bounds.X + 74, bounds.Y + 31),
                bounds.Width - 146,
                0.92f,
                count > 0 || emptyArmor ? UiTheme.BoneWhite : UiTheme.CrimsonBlood,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                CampaignEquipmentSlotItemDetail(slot),
                new Vector2(bounds.X + 74, bounds.Y + 55),
                bounds.Width - 88,
                0.64f,
                equipped ? UiTheme.SoulCyan : UiTheme.TextMuted,
                false,
                true);
            DrawTextRightAligned(
                emptyWeapon ? "空栏位" : emptyArmor ? "无护甲" : count > 0 ? "已装备" : "缺失",
                bounds.Right - 14,
                bounds.Y + 10,
                0.7f,
                isEmpty
                    ? UiTheme.TextMuted
                    : count > 0
                        ? UiTheme.SoulCyan
                        : UiTheme.CrimsonBlood,
                true);

            if (isDragTarget)
            {
                float dragPulse = UiAnimator.Pulse(_uiAnim.UiTime, 4.6f);
                bool isHoveredTarget = hovered;
                Color guideColor = isHoveredTarget ? UiTheme.TarnishedGold : UiTheme.SoulCyan;
                float fillAlpha = isHoveredTarget
                    ? 0.16f + 0.10f * dragPulse
                    : 0.06f + 0.07f * dragPulse;
                _spriteBatch.Draw(_pixel, bounds, UiTheme.WithAlpha(guideColor, fillAlpha));

                float borderAlpha = isHoveredTarget
                    ? 0.80f + 0.20f * dragPulse
                    : 0.42f + 0.42f * dragPulse;
                Color borderColor = UiTheme.WithAlpha(guideColor, borderAlpha);
                int borderThick = isHoveredTarget ? 2 : 1;
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, borderThick), borderColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - borderThick, bounds.Width, borderThick), borderColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, borderThick, bounds.Height), borderColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - borderThick, bounds.Y, borderThick, bounds.Height), borderColor);

                int cornerLen = isHoveredTarget ? 12 : 9;
                int cornerThick = 2;
                Color cornerColor = UiTheme.WithAlpha(
                    isHoveredTarget ? UiTheme.BoneWhite : UiTheme.TarnishedGold,
                    isHoveredTarget ? 0.95f : 0.55f + 0.35f * dragPulse);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, cornerLen, cornerThick), cornerColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, cornerThick, cornerLen), cornerColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - cornerLen, bounds.Y, cornerLen, cornerThick), cornerColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - cornerThick, bounds.Y, cornerThick, cornerLen), cornerColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - cornerThick, cornerLen, cornerThick), cornerColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - cornerLen, cornerThick, cornerLen), cornerColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - cornerLen, bounds.Bottom - cornerThick, cornerLen, cornerThick), cornerColor);
                _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - cornerThick, bounds.Bottom - cornerLen, cornerThick, cornerLen), cornerColor);

                DrawTextRightAligned(
                    isHoveredTarget ? "松手装备" : "可放入",
                    bounds.Right - 14,
                    bounds.Y + 34,
                    0.62f,
                    UiTheme.WithAlpha(guideColor, isHoveredTarget ? 1f : 0.72f + 0.25f * dragPulse),
                    true);
            }
        }

        string[] filterNames = { "全部", "护甲", "武器", "补给" };
        for (int i = 0; i < filterNames.Length; i++)
        {
            Rectangle filter = GetCampaignWarehouseFilterBounds(i);
            bool selected = _campaignWarehouseFilter == i;
            _uiSkin.DrawMenuItem(_spriteBatch, _pixel, filter, selected, selected ? 1f : 0.85f);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(filter.X + 2, filter.Bottom - 3, filter.Width - 4, 2),
                selected ? accent : UiTheme.WithAlpha(UiTheme.Border, 0.55f));
            _font.DrawInBox(
                _spriteBatch,
                filterNames[i],
                filter,
                0.82f,
                selected ? UiTheme.BoneWhite : UiTheme.TextMuted,
                TextAlign.Center,
                paddingX: 6f,
                shadow: true);
        }

        Rectangle grid = new(654, 150, 588, 450);
        _spriteBatch.Draw(_pixel, grid, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.85f));
        for (int row = 0; row < 5; row++)
        {
            for (int column = 0; column < 7; column++)
            {
                Rectangle emptyCell = new(658 + column * 84, 158 + row * 76, 76, 68);
                _uiSkin.DrawSlot(_spriteBatch, _pixel, emptyCell, UiSlotStyle.Normal, null, 0.5f);
            }
        }

        List<CampaignStashItemView> items = BuildCampaignStashItems();
        foreach (CampaignStashItemView item in items)
        {
            DrawCampaignStashCard(item);
        }
        if (items.Count == 0)
        {
            _font.Draw(
                _spriteBatch,
                "没有符合筛选条件的仓库物品",
                new Vector2(grid.Center.X, grid.Center.Y),
                0.95f,
                UiTheme.TextMuted,
                true,
                true);
        }

        Rectangle bottom = new(0, 638, ScreenWidth, 82);
        _spriteBatch.Draw(_pixel, bottom, UiTheme.WithAlpha(UiTheme.VoidBlack, 0.94f));
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, bottom.Y, ScreenWidth, 2),
            UiTheme.WithAlpha(accent, 0.75f));
        DrawCampaignWarehouseButton(new Rectangle(24, 654, 180, 42), "B  打开商人", accent);
        DrawCampaignWarehouseButton(new Rectangle(214, 654, 180, 42), "ESC  返回战役菜单", cyan);
        _font.Draw(
            _spriteBatch,
            "点击仓库物品或拖到左侧对应装备槽即可装备",
            new Vector2(ScreenWidth / 2f + 120, 668),
            0.82f,
            UiTheme.TextMuted,
            true,
            true);
        if (_menuStatusTimer > 0f)
        {
            _font.Draw(
                _spriteBatch,
                _menuStatus,
                new Vector2(ScreenWidth / 2f, 616),
                0.78f,
                accent,
                true,
                true);
        }

        if (_campaignWarehouseDragging &&
            _campaignWarehouseDragSlot >= 0 &&
            _campaignWarehouseDragVariant >= 0)
        {
            MouseState mouse = Mouse.GetState();
            Rectangle ghostRect = new(mouse.X - 38, mouse.Y - 34, 76, 68);
            Rectangle ghost = UiAnimator.ScaleRectCentered(ghostRect, 1.08f);
            Texture2D? ghostIcon = GetCampaignStashItemIcon(
                _campaignWarehouseDragSlot,
                _campaignWarehouseDragVariant);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(ghost.X + 4, ghost.Y + 6, ghost.Width, ghost.Height),
                UiTheme.WithAlpha(UiTheme.VoidBlack, 0.45f));
            _uiSkin.DrawSlot(_spriteBatch, _pixel, ghost, UiSlotStyle.Selected, ghostIcon, 0.96f, 10);
            _spriteBatch.Draw(
                _pixel,
                new Rectangle(ghost.X + 3, ghost.Bottom - 20, ghost.Width - 6, 17),
                UiTheme.WithAlpha(UiTheme.VoidBlack, 0.8f));
            _font.DrawInBox(
                _spriteBatch,
                CampaignEquipmentVariantName(
                    _campaignWarehouseDragSlot,
                    _campaignWarehouseDragVariant),
                new Rectangle(ghost.X + 3, ghost.Bottom - 20, ghost.Width - 6, 17),
                0.62f,
                UiTheme.BoneWhite,
                TextAlign.Center,
                paddingX: 2f,
                shadow: true);
        }

        if (_campaignWarehouseBuyOpen)
        {
            DrawCampaignWarehouseShop();
        }
    }

    private void DrawCampaignResourceChip(
        Rectangle bounds,
        string label,
        int value,
        Color color,
        Texture2D? icon = null)
    {
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, bounds, 0.94f, borderPixels: 8);
        if (icon != null)
        {
            int iconSize = Math.Min(20, bounds.Height - 10);
            Rectangle iconRect = new(
                bounds.X + 8,
                bounds.Y + (bounds.Height - iconSize) / 2,
                iconSize,
                iconSize);
            _uiSkin.DrawIconFit(_spriteBatch, icon, iconRect, Color.White);
            string text = bounds.Width >= 88 ? label + " " + value : value.ToString();
            Rectangle textRect = new(bounds.X + 8 + iconSize + 2, bounds.Y, Math.Max(16, bounds.Width - iconSize - 14), bounds.Height);
            _font.DrawInBox(
                _spriteBatch,
                text,
                textRect,
                0.72f,
                color,
                TextAlign.Center,
                paddingX: 2f,
                shadow: true);
        }
        else
        {
            _font.DrawInBox(
                _spriteBatch,
                label + " " + value,
                bounds,
                0.74f,
                color,
                TextAlign.Center,
                paddingX: 4f,
                shadow: true);
        }
    }

    private void DrawCampaignPaperDoll()
    {
        Vector2 center = new(476f, 340f);
        _spriteBatch.Draw(
            _glow,
            center,
            null,
            UiTheme.WithAlpha(UiTheme.SoulCyan, 0.16f),
            0f,
            new Vector2(64f),
            2.3f,
            SpriteEffects.None,
            0f);
        Color silhouette = UiTheme.Mix(UiTheme.PanelRaised, UiTheme.VoidBlack, 0.25f);
        _spriteBatch.Draw(_pixel, new Rectangle(428, 176, 96, 96), silhouette);
        _spriteBatch.Draw(_pixel, new Rectangle(376, 286, 200, 190), silhouette);
        _spriteBatch.Draw(_pixel, new Rectangle(344, 310, 44, 142), silhouette);
        _spriteBatch.Draw(_pixel, new Rectangle(564, 310, 44, 142), silhouette);
        _spriteBatch.Draw(_pixel, new Rectangle(402, 476, 68, 112), silhouette);
        _spriteBatch.Draw(_pixel, new Rectangle(482, 476, 68, 112), silhouette);
        _spriteBatch.Draw(_pixel, new Rectangle(436, 204, 80, 4), UiTheme.WithAlpha(UiTheme.SoulCyan, 0.55f));
        _font.Draw(
            _spriteBatch,
            "TESTER",
            new Vector2(476, 606),
            0.78f,
            UiTheme.SoulCyan,
            true,
            true);
    }

    private void DrawCampaignStashCard(CampaignStashItemView item)
    {
        Rectangle bounds = item.Bounds;
        bool hovered = bounds.Contains(Mouse.GetState().Position);
        bool draggingThis = _campaignWarehouseDragging &&
                            _campaignWarehouseDragSlot == item.Slot &&
                            _campaignWarehouseDragVariant == item.Variant;
        UiSlotStyle style = hovered || draggingThis
            ? UiSlotStyle.Selected
            : UiSlotStyle.Normal;
        Texture2D? icon = GetCampaignStashItemIcon(item.Slot, item.Variant);
        _uiSkin.DrawSlot(
            _spriteBatch,
            _pixel,
            bounds,
            style,
            icon,
            draggingThis ? 0.6f : 1f,
            12);
        Rectangle nameBand = new(bounds.X + 3, bounds.Bottom - 20, bounds.Width - 6, 17);
        _spriteBatch.Draw(
            _pixel,
            nameBand,
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.78f));
        _font.DrawInBox(
            _spriteBatch,
            item.Name,
            nameBand,
            0.6f,
            UiTheme.BoneWhite,
            TextAlign.Center,
            paddingX: 2f,
            shadow: true);
        DrawTextRightAligned(
            "x" + item.Count,
            bounds.Right - 5,
            bounds.Y + 4,
            0.68f,
            UiTheme.TarnishedGold,
            true);
    }

    private void DrawCampaignWarehouseButton(
        Rectangle bounds,
        string text,
        Color accent)
    {
        bool hovered = bounds.Contains(Mouse.GetState().Position);
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, hovered, hovered ? 1f : 0.9f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(bounds.X + 2, bounds.Y + 4, 3, bounds.Height - 8),
            accent);
        _font.DrawInBox(
            _spriteBatch,
            text,
            bounds,
            0.84f,
            hovered ? UiTheme.BoneWhite : UiTheme.TextMuted,
            TextAlign.Center,
            paddingX: 12f,
            shadow: true);
    }

    private void DrawCampaignWarehouseShop()
    {
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.78f));
        Rectangle panel = UiAnimator.ScaleRectCentered(new Rectangle(170, 56, 940, 594), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f);
        _font.Draw(
            _spriteBatch,
            "仓库补给商店",
            new Vector2(panel.X + 28, panel.Y + 22),
            1.55f,
            UiTheme.BoneWhite,
            false,
            true);
        DrawTextRightAligned(
            "点击商品购买 1 件放入仓库   B / ESC 关闭",
            panel.Right - 28,
            panel.Y + 28,
            0.8f,
            UiTheme.TextMuted,
            true,
            maxWidth: panel.Width - 280);
        List<CampaignStashItemView> products = BuildCampaignStashProducts();
        AssignCampaignProductBounds(products);
        foreach (CampaignStashItemView product in products)
        {
            Rectangle baseBounds = product.Bounds;
            int rejectOffsetX = _uiAnim.GetRejectShakeOffsetX(baseBounds);
            float rejectFlash = _uiAnim.GetRejectFlashAlpha(baseBounds);
            Rectangle bounds = new(baseBounds.X + rejectOffsetX, baseBounds.Y, baseBounds.Width, baseBounds.Height);
            bool hovered = baseBounds.Contains(Mouse.GetState().Position);
            _uiSkin.DrawPanel9Slice(
                _spriteBatch,
                _pixel,
                bounds,
                hovered ? 0.98f : 0.9f,
                hovered ? Color.White : UiTheme.Mix(Color.White, UiTheme.VoidBlack, 0.16f),
                8);
            Rectangle iconSlot = new(bounds.X + 10, bounds.Y + 20, 56, 56);
            _uiSkin.DrawSlot(
                _spriteBatch,
                _pixel,
                iconSlot,
                hovered ? UiSlotStyle.Selected : UiSlotStyle.Normal,
                GetCampaignStashItemIcon(product.Slot, product.Variant),
                1f,
                6);
            _font.DrawFitted(
                _spriteBatch,
                product.Name,
                new Vector2(bounds.X + 74, bounds.Y + 12),
                bounds.Width - 140,
                0.9f,
                UiTheme.BoneWhite,
                false,
                true);
            _font.DrawFitted(
                _spriteBatch,
                product.Detail,
                new Vector2(bounds.X + 74, bounds.Y + 41),
                bounds.Width - 86,
                0.65f,
                UiTheme.TextMuted,
                false,
                true);
            (int iron, int gold, int diamond) =
                CampaignEquipmentInfo.StashItemCost(product.Slot, product.Variant);
            DrawTextRightAligned(
                "已有 " + product.Count,
                bounds.Right - 12,
                bounds.Y + 12,
                0.68f,
                UiTheme.SoulCyan,
                true);
            DrawTextRightAligned(
                CampaignEquipmentInfo.FormatCost(iron, gold, diamond),
                bounds.Right - 12,
                bounds.Bottom - 26,
                0.7f,
                UiTheme.TarnishedGold,
                true);
            DrawCampaignRejectFlash(bounds, rejectFlash);
        }
        DrawCampaignConfirmPulse();
    }

    private void DrawCampaignRejectFlash(Rectangle bounds, float rejectFlash)
    {
        if (rejectFlash <= 0.01f)
        {
            return;
        }

        _spriteBatch.Draw(
            _pixel,
            bounds,
            UiTheme.WithAlpha(UiTheme.CrimsonBlood, rejectFlash * 0.36f));
        Color flashBorder = UiTheme.WithAlpha(UiTheme.CrimsonBlood, rejectFlash * 0.9f);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), flashBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), flashBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), flashBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(bounds.Right - 2, bounds.Y, 2, bounds.Height), flashBorder);
    }

    private void DrawCampaignConfirmPulse()
    {
        float pulseAlpha = _uiAnim.ConfirmPulseAlpha;
        Rectangle pulseRect = _uiAnim.ConfirmPulseBounds;
        if (pulseAlpha <= 0.01f || pulseRect.Width <= 0 || pulseRect.Height <= 0)
        {
            return;
        }

        _spriteBatch.Draw(
            _pixel,
            pulseRect,
            UiTheme.WithAlpha(UiTheme.TarnishedGold, pulseAlpha * 0.24f));
        Color pulseBorder = UiTheme.WithAlpha(UiTheme.TarnishedGold, pulseAlpha * 0.9f);
        _spriteBatch.Draw(_pixel, new Rectangle(pulseRect.X, pulseRect.Y, pulseRect.Width, 2), pulseBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(pulseRect.X, pulseRect.Bottom - 2, pulseRect.Width, 2), pulseBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(pulseRect.X, pulseRect.Y, 2, pulseRect.Height), pulseBorder);
        _spriteBatch.Draw(_pixel, new Rectangle(pulseRect.Right - 2, pulseRect.Y, 2, pulseRect.Height), pulseBorder);
    }

    private static void AssignCampaignProductBounds(
        List<CampaignStashItemView> products)
    {
        for (int i = 0; i < products.Count; i++)
        {
            int column = i % 3;
            int row = i / 3;
            products[i].Bounds = new Rectangle(
                198 + column * 296,
                124 + row * 116,
                274,
                96);
        }
    }

    private bool IsCorruptedCampaignSaveInterceptActive()
    {
        if (_activeCampaignFaction == RaidFaction.None)
        {
            _campaignCorruptedSaveModalOpen = false;
            return false;
        }

        bool isCampaignPage = _menuPage is
            MenuPage.CampaignMenu or
            MenuPage.CampaignSelect or
            MenuPage.CampaignChapterSelect or
            MenuPage.CampaignTasks or
            MenuPage.CampaignMapSelect or
            MenuPage.CampaignBriefing or
            MenuPage.CampaignWarehouse or
            MenuPage.CampaignMerchants;

        if (!isCampaignPage)
        {
            _campaignCorruptedSaveModalOpen = false;
            return false;
        }

        bool wasOpen = _campaignCorruptedSaveModalOpen;
        bool corrupted = _corruptedCampaignSaves.ContainsKey(_activeCampaignFaction);
        _campaignCorruptedSaveModalOpen = corrupted;
        if (corrupted && !wasOpen)
        {
            _uiAnim.TriggerModalOpen();
        }
        return corrupted;
    }

    private static Rectangle GetCorruptedSavePanelBounds()
    {
        return new Rectangle(ScreenWidth / 2 - 430, 108, 860, 504);
    }

    private static Rectangle GetCorruptedSaveResetButtonBounds()
    {
        Rectangle panel = GetCorruptedSavePanelBounds();
        return new Rectangle(panel.X + 36, panel.Bottom - 98, 376, 48);
    }

    private static Rectangle GetCorruptedSaveBackButtonBounds()
    {
        Rectangle panel = GetCorruptedSavePanelBounds();
        return new Rectangle(panel.Right - 412, panel.Bottom - 98, 376, 48);
    }

    private void UpdateCorruptedCampaignSaveModal(
        GameTime gameTime,
        KeyboardState keyboard,
        MouseState mouse)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_menuStatusTimer > 0f)
        {
            _menuStatusTimer = Math.Max(0f, _menuStatusTimer - dt);
        }

        _menuBlinkTimer += dt;
        _menuAnimationTime += dt;
        _menuBackgroundFade = MathHelper.Clamp(_menuBackgroundFade + dt * 1.5f, 0f, 1f);
        Vector2 targetParallax = new(
            (mouse.X - ScreenWidth / 2f) / (ScreenWidth / 2f) * 20f,
            (mouse.Y - ScreenHeight / 2f) / (ScreenHeight / 2f) * 12f);
        _menuBackgroundParallax = Vector2.Lerp(
            _menuBackgroundParallax,
            targetParallax,
            MathHelper.Clamp(dt * 5f, 0f, 1f));

        if (!_corruptedCampaignSaves.ContainsKey(_activeCampaignFaction))
        {
            _campaignCorruptedSaveModalOpen = false;
            return;
        }

        Point mousePosition = new(mouse.X, mouse.Y);
        bool clicked = WasLeftMousePressed(mouse);

        if (WasPressed(keyboard, Keys.R) ||
            (clicked && GetCorruptedSaveResetButtonBounds().Contains(mousePosition)))
        {
            if (TryResetCorruptedCampaignSave(_activeCampaignFaction))
            {
                MenuAudio.PlayConfirm();
                OpenMenuPage(MenuPage.CampaignMenu);
            }
            else
            {
                MenuAudio.PlayBack();
            }
            return;
        }

        if (WasPressed(keyboard, Keys.Escape) ||
            (clicked && GetCorruptedSaveBackButtonBounds().Contains(mousePosition)))
        {
            _campaignCorruptedSaveModalOpen = false;
            MenuAudio.PlayBack();
            OpenMenuPage(MenuPage.CampaignFactionSelect);
        }
    }

    private void DrawCorruptedCampaignSaveModal()
    {
        if (!_corruptedCampaignSaves.TryGetValue(
                _activeCampaignFaction,
                out CampaignSaveLoadResult? corrupt))
        {
            return;
        }

        Color danger = UiTheme.CrimsonBlood;
        Color resetAccent = UiTheme.CrimsonBlood;
        Color backAccent = UiTheme.SoulCyan;

        _spriteBatch.Draw(
            _pixel,
            new Rectangle(0, 0, ScreenWidth, ScreenHeight),
            UiTheme.WithAlpha(UiTheme.VoidBlack, 0.86f));

        Rectangle panel = UiAnimator.ScaleRectCentered(GetCorruptedSavePanelBounds(), _uiAnim.ModalScale);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, panel, 0.98f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 4, panel.Y + 4, panel.Width - 8, 5),
            danger);

        _font.DrawFitted(
            _spriteBatch,
            "战役存档已损坏（已保留原文件）",
            new Vector2(panel.Center.X, panel.Y + 34),
            panel.Width - 64,
            1.45f,
            danger,
            true,
            true);
        _font.DrawFitted(
            _spriteBatch,
            "阵营：" + CampaignFactionDisplayName(_activeCampaignFaction) +
            " · 已拦截仓库、商人及部署操作，避免覆盖原存档",
            new Vector2(panel.Center.X, panel.Y + 76),
            panel.Width - 64,
            0.82f,
            UiTheme.BoneWhite,
            true,
            true);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(panel.X + 36, panel.Y + 106, panel.Width - 72, 1),
            UiTheme.WithAlpha(danger, 0.65f));

        Rectangle errorBox = new(panel.X + 36, panel.Y + 124, panel.Width - 72, 122);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, errorBox, 0.92f, borderPixels: 8);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(errorBox.X + 3, errorBox.Y + 4, 4, errorBox.Height - 8),
            danger);
        _font.Draw(
            _spriteBatch,
            "错误原因",
            new Vector2(errorBox.X + 16, errorBox.Y + 10),
            0.8f,
            danger,
            false,
            true);
        string reason = string.IsNullOrWhiteSpace(corrupt.ErrorMessage)
            ? "存档文件结构异常或无法读取，已保留原文件。"
            : corrupt.ErrorMessage;
        DrawWrappedText(
            reason,
            new Vector2(errorBox.X + 16, errorBox.Y + 38),
            errorBox.Width - 32,
            0.84f,
            UiTheme.BoneWhite,
            3);

        Rectangle pathBox = new(panel.X + 36, panel.Y + 262, panel.Width - 72, 118);
        _uiSkin.DrawPanel9Slice(_spriteBatch, _pixel, pathBox, 0.92f, borderPixels: 8);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(pathBox.X + 3, pathBox.Y + 4, 4, pathBox.Height - 8),
            UiTheme.TarnishedGold);
        _font.Draw(
            _spriteBatch,
            "原文件路径（完好保留，未被覆盖）",
            new Vector2(pathBox.X + 16, pathBox.Y + 10),
            0.8f,
            UiTheme.TarnishedGold,
            false,
            true);
        DrawWrappedText(
            string.IsNullOrWhiteSpace(corrupt.FilePath) ? "（未知路径）" : corrupt.FilePath,
            new Vector2(pathBox.X + 16, pathBox.Y + 38),
            pathBox.Width - 32,
            0.78f,
            UiTheme.BoneWhite,
            3);

        DrawCorruptedSaveActionButton(
            GetCorruptedSaveResetButtonBounds(),
            "[R] 备份原文件并重置新档",
            resetAccent);
        DrawCorruptedSaveActionButton(
            GetCorruptedSaveBackButtonBounds(),
            "[Esc] 返回阵营选择（保留原文件不覆盖）",
            backAccent);

        _font.DrawFitted(
            _spriteBatch,
            "按 R 备份损坏文件并重置新档   |   按 ESC 返回阵营选择（原文件保持不变）",
            new Vector2(panel.Center.X, panel.Bottom - 26),
            panel.Width - 48,
            0.72f,
            UiTheme.TextMuted,
            true,
            true);

        if (_menuStatusTimer > 0f)
        {
            _font.DrawFitted(
                _spriteBatch,
                _menuStatus,
                new Vector2(ScreenWidth / 2f, panel.Bottom + 24),
                ScreenWidth - 80,
                0.78f,
                UiTheme.TarnishedGold,
                true,
                true);
        }
    }

    private void DrawCorruptedSaveActionButton(
        Rectangle bounds,
        string text,
        Color accent)
    {
        bool hovered = bounds.Contains(Mouse.GetState().Position);
        _uiSkin.DrawMenuItem(_spriteBatch, _pixel, bounds, hovered, hovered ? 1f : 0.92f);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(bounds.X + 3, bounds.Y + 4, 4, bounds.Height - 8),
            accent);
        _spriteBatch.Draw(
            _pixel,
            new Rectangle(bounds.X + 3, bounds.Bottom - 3, bounds.Width - 6, 2),
            UiTheme.WithAlpha(accent, 0.8f));
        _font.DrawInBox(
            _spriteBatch,
            text,
            bounds,
            0.76f,
            hovered ? UiTheme.BoneWhite : UiTheme.TextMuted,
            TextAlign.Center,
            paddingX: 14f,
            shadow: true);
    }
}
