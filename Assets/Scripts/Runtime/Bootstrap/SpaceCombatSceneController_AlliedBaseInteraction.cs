using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public partial class SpaceCombatSceneController
{
    private RectTransform alliedBaseTradeTooltipRect;
    private Image alliedBaseTradeTooltipBackground;
    private Image alliedBaseTradeTooltipIcon;
    private TMP_Text alliedBaseTradeTooltipTitle;
    private TMP_Text alliedBaseTradeTooltipRarity;
    private TMP_Text alliedBaseTradeTooltipStats;
    private Transform alliedBaseTradeTooltipOriginalParent;
    private int alliedBaseTradeTooltipOriginalSiblingIndex;

    private void BindAlliedBaseInteractionUi(Transform uiRoot)
    {
        if (uiRoot == null)
        {
            return;
        }

        BindAlliedBaseInteractionButton(uiRoot);
        BindAlliedBaseInteractionMenu(uiRoot);
        SetAlliedBaseInteractionButtonVisible(false);
        CloseAlliedBaseInteractionMenu();
    }

    private void BindAlliedBaseInteractionButton(Transform uiRoot)
    {
        Transform existing = FindSceneGameObject("AlliedBaseInteractButton") != null
            ? FindSceneGameObject("AlliedBaseInteractButton").transform
            : uiRoot.Find("AlliedBaseInteractButton");

        if (existing == null)
        {
            UiButtonView buttonView = CreateMenuButton(
                uiRoot,
                "AlliedBaseInteractButton",
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(150f, 42f));

            alliedBaseInteractionButtonObject = buttonView.Rect.gameObject;
            alliedBaseInteractionButtonRect = buttonView.Rect;
            alliedBaseInteractionButton = buttonView.Rect.GetComponent<Button>();
            alliedBaseInteractionButtonLabel = buttonView.Label;
        }
        else
        {
            alliedBaseInteractionButtonObject = existing.gameObject;
            alliedBaseInteractionButtonRect = existing as RectTransform;
            if (alliedBaseInteractionButtonRect == null)
            {
                alliedBaseInteractionButtonObject = null;
                return;
            }

            Image background = existing.GetComponent<Image>() ?? existing.gameObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.16f, 0.22f, 0.98f);
            background.raycastTarget = true;
            alliedBaseInteractionButton = existing.GetComponent<Button>() ?? existing.gameObject.AddComponent<Button>();
            alliedBaseInteractionButton.transition = Selectable.Transition.ColorTint;
            alliedBaseInteractionButton.targetGraphic = background;
            AddOutline(existing.gameObject, new Color(0.22f, 0.42f, 0.58f, 1f));
            EnsureButtonScaleAnimator(existing.gameObject);
            alliedBaseInteractionButtonLabel = FindText(existing, "Label");
            if (alliedBaseInteractionButtonLabel == null)
            {
                alliedBaseInteractionButtonLabel = CreateText("Label", existing, "БАЗА", 18, FontStyle.Bold, Color.white);
                alliedBaseInteractionButtonLabel.alignment = TextAlignmentOptions.Center;
                SetAnchoredRect(alliedBaseInteractionButtonLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }

        if (alliedBaseInteractionButtonLabel != null)
        {
            alliedBaseInteractionButtonLabel.text = "БАЗА";
            alliedBaseInteractionButtonLabel.fontSize = 16f;
            alliedBaseInteractionButtonLabel.alignment = TextAlignmentOptions.Center;
            alliedBaseInteractionButtonLabel.textWrappingMode = TextWrappingModes.NoWrap;
            alliedBaseInteractionButtonLabel.overflowMode = TextOverflowModes.Ellipsis;
        }

        if (alliedBaseInteractionButton != null)
        {
            alliedBaseInteractionButton.onClick.RemoveAllListeners();
            alliedBaseInteractionButton.onClick.AddListener(OpenAlliedBaseInteractionMenu);
            alliedBaseInteractionButton.interactable = true;
        }

        if (alliedBaseInteractionButtonRect != null)
        {
            alliedBaseInteractionButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
            alliedBaseInteractionButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
            alliedBaseInteractionButtonRect.pivot = new Vector2(0.5f, 0.5f);
            alliedBaseInteractionButtonRect.sizeDelta = new Vector2(150f, 42f);
        }

        SetAlliedBaseInteractionButtonVisible(false);
    }

    private void BindAlliedBaseInteractionMenu(Transform uiRoot)
    {
        Transform existing = FindSceneGameObject("BaseInteractionMenu") != null
            ? FindSceneGameObject("BaseInteractionMenu").transform
            : uiRoot.Find("BaseInteractionMenu");

        if (existing == null)
        {
            return;
        }

        alliedBaseInteractionMenuObject = existing.gameObject;
        alliedBaseInteractionMenuRect = existing as RectTransform;
        if (alliedBaseInteractionMenuRect == null)
        {
            alliedBaseInteractionMenuObject = null;
            return;
        }

        alliedBaseInteractionMenuDimmer = FindImage(existing, "Dimmer");
        if (alliedBaseInteractionMenuDimmer != null)
        {
            Button dimmerButton = alliedBaseInteractionMenuDimmer.gameObject.GetComponent<Button>();
            if (dimmerButton != null)
            {
                dimmerButton.onClick.RemoveAllListeners();
                dimmerButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);
            }
        }

        alliedBaseInteractionMenuPanel = FindImage(existing, "Panel");
        if (alliedBaseInteractionMenuPanel == null)
        {
            return;
        }

        BindAlliedBaseTradeTooltip();

        alliedBaseInteractionMenuTitleText = FindText(existing, "Panel/Title");
        alliedBaseInteractionCloseButton = FindButton(existing, "Panel/CloseButton");
        if (alliedBaseInteractionCloseButton != null)
        {
            alliedBaseInteractionCloseButton.onClick.RemoveAllListeners();
            alliedBaseInteractionCloseButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);
            alliedBaseInteractionCloseButton.transition = Selectable.Transition.ColorTint;
            ColorBlock closeColors = alliedBaseInteractionCloseButton.colors;
            closeColors.normalColor = Color.white;
            closeColors.highlightedColor = new Color(1f, 0.12f, 0.12f, 1f);
            closeColors.pressedColor = new Color(0.72f, 0.03f, 0.03f, 1f);
            closeColors.selectedColor = new Color(1f, 0.12f, 0.12f, 1f);
            alliedBaseInteractionCloseButton.colors = closeColors;
        }

        alliedBaseInteractionBuyButton = FindButton(existing, "Panel/BuyButton");
        if (alliedBaseInteractionBuyButton != null)
        {
            alliedBaseInteractionBuyButton.onClick.RemoveAllListeners();
            alliedBaseInteractionBuyButton.onClick.AddListener(() => SetAlliedBaseInteractionBuyMode(true));
        }

        alliedBaseInteractionSellButton = FindButton(existing, "Panel/SellButton");
        if (alliedBaseInteractionSellButton != null)
        {
            alliedBaseInteractionSellButton.onClick.RemoveAllListeners();
            alliedBaseInteractionSellButton.onClick.AddListener(() => SetAlliedBaseInteractionBuyMode(false));
        }

        alliedBaseInteractionMenuInfoText = FindText(existing, "Panel/InfoText");
        if (alliedBaseInteractionMenuInfoText != null)
        {
            alliedBaseInteractionMenuInfoText.fontSize = 15f;
            alliedBaseInteractionMenuInfoText.alignment = TextAlignmentOptions.Center;
            alliedBaseInteractionMenuInfoText.textWrappingMode = TextWrappingModes.NoWrap;
            alliedBaseInteractionMenuInfoText.overflowMode = TextOverflowModes.Ellipsis;
            SetAnchoredRect(
                alliedBaseInteractionMenuInfoText.rectTransform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(28f, -432f),
                new Vector2(-28f, -400f));
            alliedBaseInteractionMenuInfoText.transform.SetAsLastSibling();
        }
        alliedBaseInteractionMenuObject.SetActive(false);
    }

    private void BindAlliedBaseTradeTooltip()
    {
        GameObject tooltipObject = FindSceneGameObject("Tooltip");
        if (tooltipObject == null)
        {
            return;
        }

        alliedBaseTradeTooltipRect = tooltipObject.GetComponent<RectTransform>();
        alliedBaseTradeTooltipBackground = tooltipObject.GetComponent<Image>();
        alliedBaseTradeTooltipIcon = FindImage(tooltipObject.transform, "Icon");
        alliedBaseTradeTooltipTitle = FindText(tooltipObject.transform, "Title");
        alliedBaseTradeTooltipRarity = FindText(tooltipObject.transform, "Rarity");
        alliedBaseTradeTooltipStats = FindText(tooltipObject.transform, "Bonuses");

        if (alliedBaseTradeTooltipRect == null || alliedBaseInteractionMenuPanel == null)
        {
            return;
        }

        alliedBaseTradeTooltipRect.sizeDelta = new Vector2(360f, 210f);
        alliedBaseTradeTooltipOriginalParent = alliedBaseTradeTooltipRect.parent;
        alliedBaseTradeTooltipOriginalSiblingIndex = alliedBaseTradeTooltipRect.GetSiblingIndex();
        alliedBaseTradeTooltipRect.SetParent(alliedBaseInteractionMenuPanel.transform, false);
        alliedBaseTradeTooltipRect.SetAsLastSibling();
        if (alliedBaseTradeTooltipBackground != null)
        {
            alliedBaseTradeTooltipBackground.raycastTarget = false;
        }
        HideAlliedBaseTradeTooltip();
    }

    private void HandleAlliedBaseInteractionInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseAlliedBaseInteractionMenu();
        }
    }

    private void OpenAlliedBaseInteractionMenu()
    {
        if (gamePaused || gameOver || !gameStarted || IsLevelUpPending())
        {
            return;
        }

        AlliedRepairBase target = ResolveAlliedBaseInteractionTarget();
        if (target == null)
        {
            return;
        }

        alliedBaseInteractionTarget = target;
        alliedBaseInteractionMenuOpen = true;
        ShowEquipmentMenu(false);
        SetAlliedBaseInteractionMenuVisible(true);
        RefreshAlliedBaseInteractionMenu();
        UpdateGameplayTimeScale();
    }

    private void CloseAlliedBaseInteractionMenu()
    {
        HideAlliedBaseTradeTooltip();
        if (alliedBaseTradeTooltipRect != null && alliedBaseTradeTooltipOriginalParent != null)
        {
            alliedBaseTradeTooltipRect.SetParent(alliedBaseTradeTooltipOriginalParent, false);
            alliedBaseTradeTooltipRect.SetSiblingIndex(Mathf.Min(alliedBaseTradeTooltipOriginalSiblingIndex, alliedBaseTradeTooltipRect.parent.childCount - 1));
        }
        alliedBaseInteractionMenuOpen = false;
        SetAlliedBaseInteractionMenuVisible(false);
        UpdateGameplayTimeScale();
    }

    private void SetAlliedBaseInteractionBuyMode(bool buyMode)
    {
        if (alliedBaseInteractionBuyMode == buyMode && alliedBaseInteractionMenuOpen)
        {
            RefreshAlliedBaseInteractionMenu();
            return;
        }

        alliedBaseInteractionBuyMode = buyMode;
        if (alliedBaseInteractionMenuOpen)
        {
            RefreshAlliedBaseInteractionMenu();
        }
    }

    private void UpdateAlliedBaseInteractionUi()
    {
        if (!gameStarted || gameOver || gamePaused || IsLevelUpPending() ||
            IsRewardChoicePanelVisible() || IsNonCombatPanelVisible() || IsEncounterChoicePanelVisible() ||
            IsSectorMapPanelVisible() || IsEquipmentMenuVisible())
        {
            alliedBaseInteractionTarget = null;
            SetAlliedBaseInteractionButtonVisible(false);
            if (alliedBaseInteractionMenuOpen)
            {
                CloseAlliedBaseInteractionMenu();
            }
            return;
        }

        AlliedRepairBase target = ResolveAlliedBaseInteractionTarget();
        alliedBaseInteractionTarget = target;
        if (target == null)
        {
            SetAlliedBaseInteractionButtonVisible(false);
            if (alliedBaseInteractionMenuOpen)
            {
                CloseAlliedBaseInteractionMenu();
            }
            return;
        }

        if (alliedBaseInteractionMenuOpen)
        {
            SetAlliedBaseInteractionButtonVisible(false);
            UpdateAlliedBaseInteractionMenuInfoText();
            UpdateAlliedBaseInteractionMenuTabVisuals();
            return;
        }

        UpdateAlliedBaseInteractionButtonPosition(target);
        SetAlliedBaseInteractionButtonVisible(true);
    }

    private void RefreshAlliedBaseInteractionMenu()
    {
        if (!alliedBaseInteractionMenuOpen || alliedBaseInteractionMenuObject == null)
        {
            return;
        }

        alliedBaseInteractionMenuObject.SetActive(true);
        alliedBaseInteractionMenuRect?.SetAsLastSibling();
        UpdateAlliedBaseInteractionMenuInfoText();
        RebuildAlliedBaseInteractionRows();
        UpdateAlliedBaseInteractionMenuTabVisuals();
    }

    private void UpdateAlliedBaseInteractionMenuInfoText()
    {
        if (alliedBaseInteractionMenuInfoText == null)
        {
            return;
        }

        string targetName = alliedBaseInteractionTarget != null && !string.IsNullOrWhiteSpace(alliedBaseInteractionTarget.name)
            ? alliedBaseInteractionTarget.name
            : "Станция";
        int scrap = encounterFlowController != null && encounterFlowController.RunManager != null && encounterFlowController.RunManager.Resources != null
            ? encounterFlowController.RunManager.Resources.Scrap
            : 0;

        alliedBaseInteractionMenuInfoText.text = targetName + "  |  Лом: " + scrap + "  |  " + (alliedBaseInteractionBuyMode ? "КУПИТЬ" : "ПРОДАТЬ");
    }

    private void UpdateAlliedBaseInteractionMenuTabVisuals()
    {
        if (alliedBaseInteractionBuyButton != null)
        {
            Image image = alliedBaseInteractionBuyButton.targetGraphic as Image;
            if (image != null)
            {
                image.color = alliedBaseInteractionBuyMode
                    ? new Color(0.11f, 0.2f, 0.25f, 0.98f)
                    : new Color(0.08f, 0.16f, 0.22f, 0.98f);
            }
        }

        if (alliedBaseInteractionSellButton != null)
        {
            Image image = alliedBaseInteractionSellButton.targetGraphic as Image;
            if (image != null)
            {
                image.color = alliedBaseInteractionBuyMode
                    ? new Color(0.08f, 0.16f, 0.22f, 0.98f)
                    : new Color(0.11f, 0.2f, 0.25f, 0.98f);
            }
        }
    }

    private void RebuildAlliedBaseInteractionRows()
    {
        List<TradeRowDescriptor> rows = alliedBaseInteractionBuyMode
            ? BuildAlliedBaseBuyRows()
            : BuildAlliedBaseSellRows();

        if (rows.Count == 0)
        {
            rows.Add(new TradeRowDescriptor
            {
                Label = alliedBaseInteractionBuyMode ? "Нет доступных модулей" : "Нет модулей для продажи",
                OnClick = null,
                OutlineColor = new Color(0.45f, 0.52f, 0.56f, 1f),
                Interactable = false
            });
        }

        string frameName = alliedBaseInteractionBuyMode ? "ShopFrame" : "InventoryFrame";
        List<RectTransform> slots = GetPhysicalTradeSlots(frameName);
        for (int i = 0; i < slots.Count; i++)
        {
            TradeRowDescriptor descriptor = i < rows.Count ? rows[i] : null;
            ApplyPhysicalTradeSlot(slots[i], descriptor);
        }
    }

    private List<RectTransform> GetPhysicalTradeSlots(string frameName)
    {
        List<RectTransform> slots = new List<RectTransform>();
        if (alliedBaseInteractionMenuPanel == null)
        {
            return slots;
        }

        Transform content = alliedBaseInteractionMenuPanel.transform.Find(frameName + "/Content");
        if (content == null)
        {
            return slots;
        }

        for (int i = 0; i < content.childCount; i++)
        {
            RectTransform slot = content.GetChild(i) as RectTransform;
            if (slot != null && slot.name.StartsWith(frameName == "ShopFrame" ? "ShopSlot_" : "InventorySlot_", StringComparison.OrdinalIgnoreCase))
            {
                slots.Add(slot);
            }
        }

        slots.Sort((left, right) => ExtractSlotIndex(left.name).CompareTo(ExtractSlotIndex(right.name)));
        return slots;
    }

    private static int ExtractSlotIndex(string slotName)
    {
        int separator = slotName.LastIndexOf('_');
        return separator >= 0 && int.TryParse(slotName.Substring(separator + 1), out int index) ? index : int.MaxValue;
    }

    private void ApplyPhysicalTradeSlot(RectTransform slot, TradeRowDescriptor descriptor)
    {
        if (slot == null)
        {
            return;
        }

        TMP_Text label = FindText(slot, "Label");
        Image icon = FindImage(slot, "Icon");
        Button button = slot.GetComponent<Button>();
        Image background = slot.GetComponent<Image>();
        Outline outline = slot.GetComponent<Outline>();

        bool hasItem = descriptor != null && descriptor.Interactable;
        if (label != null)
        {
            label.text = hasItem ? descriptor.Label : string.Empty;
            label.fontSize = 10f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = hasItem ? Color.white : new Color(0.58f, 0.65f, 0.7f, 0.32f);
            SetAnchoredRect(
                label.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(-1f, 16f));
        }

        if (icon != null)
        {
            icon.sprite = descriptor != null ? descriptor.Icon : null;
            icon.enabled = icon.sprite != null;
            icon.gameObject.SetActive(icon.sprite != null);
            icon.raycastTarget = false;
        }

        if (background != null)
        {
            background.color = hasItem ? new Color(0.07f, 0.12f, 0.16f, 0.22f) : new Color(0.05f, 0.07f, 0.09f, 0.12f);
        }

        if (outline != null)
        {
            outline.effectColor = hasItem ? descriptor.OutlineColor : new Color(0.2f, 0.25f, 0.28f, 0.35f);
        }

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = hasItem;
            if (hasItem && descriptor.OnClick != null)
            {
                button.onClick.AddListener(() => descriptor.OnClick.Invoke());
            }
        }

        BindAlliedBaseTradeSlotHover(slot, descriptor);
    }

    private void BindAlliedBaseTradeSlotHover(RectTransform slot, TradeRowDescriptor descriptor)
    {
        EventTrigger trigger = slot != null ? slot.GetComponent<EventTrigger>() : null;
        if (trigger == null)
        {
            return;
        }

        trigger.triggers.Clear();
        if (descriptor == null || !descriptor.Interactable || descriptor.Module == null)
        {
            return;
        }

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => ShowAlliedBaseTradeTooltip(descriptor.Module, descriptor.Price, descriptor.IsBuy, slot));
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => HideAlliedBaseTradeTooltip());
        trigger.triggers.Add(exit);
    }

    private void ShowAlliedBaseTradeTooltip(ModuleDataSO module, int price, bool isBuy, RectTransform source)
    {
        if (module == null || alliedBaseTradeTooltipRect == null)
        {
            return;
        }

        if (alliedBaseInteractionMenuPanel != null && alliedBaseTradeTooltipRect.parent != alliedBaseInteractionMenuPanel.transform)
        {
            alliedBaseTradeTooltipRect.SetParent(alliedBaseInteractionMenuPanel.transform, false);
        }
        alliedBaseTradeTooltipRect.gameObject.SetActive(true);
        alliedBaseTradeTooltipRect.SetAsLastSibling();
        Color rarityColor = GetRarityColor(module.rarity);
        if (alliedBaseTradeTooltipBackground != null)
        {
            alliedBaseTradeTooltipBackground.color = new Color(0.03f, 0.06f, 0.08f, 0.98f);
        }
        if (alliedBaseTradeTooltipIcon != null)
        {
            alliedBaseTradeTooltipIcon.sprite = module.icon;
            alliedBaseTradeTooltipIcon.enabled = module.icon != null;
            alliedBaseTradeTooltipIcon.gameObject.SetActive(true);
        }
        if (alliedBaseTradeTooltipTitle != null)
        {
            alliedBaseTradeTooltipTitle.text = GetModuleDisplayName(module);
            alliedBaseTradeTooltipTitle.color = rarityColor;
        }
        if (alliedBaseTradeTooltipRarity != null)
        {
            alliedBaseTradeTooltipRarity.textWrappingMode = TextWrappingModes.Normal;
            alliedBaseTradeTooltipRarity.overflowMode = TextOverflowModes.Overflow;
            alliedBaseTradeTooltipRarity.text = GetRarityLabel(module.rarity) + "  |  " + (isBuy ? "Цена покупки: " : "Продажа: ") + price + " лома";
            alliedBaseTradeTooltipRarity.color = rarityColor;
        }
        if (alliedBaseTradeTooltipStats != null)
        {
            alliedBaseTradeTooltipStats.textWrappingMode = TextWrappingModes.Normal;
            alliedBaseTradeTooltipStats.overflowMode = TextOverflowModes.Overflow;
            alliedBaseTradeTooltipStats.text = BuildTradeModuleComparisonText(module);
        }

        PositionAlliedBaseTradeTooltip(source);
    }

    private void HideAlliedBaseTradeTooltip()
    {
        if (alliedBaseTradeTooltipRect != null)
        {
            alliedBaseTradeTooltipRect.gameObject.SetActive(false);
        }
    }

    private void PositionAlliedBaseTradeTooltip(RectTransform source)
    {
        if (alliedBaseTradeTooltipRect == null || source == null)
        {
            return;
        }

        RectTransform parent = alliedBaseTradeTooltipRect.parent as RectTransform;
        Canvas canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] corners = new Vector3[4];
        source.GetWorldCorners(corners);
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        if (parent == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, camera, out Vector2 localPoint))
        {
            return;
        }

        Rect bounds = parent.rect;
        Vector2 topLeft = new Vector2(bounds.xMin, bounds.yMax);
        Vector2 position = localPoint - topLeft + new Vector2(12f, -8f);
        Vector2 size = alliedBaseTradeTooltipRect.sizeDelta;
        position.x = Mathf.Clamp(position.x, 8f, Mathf.Max(8f, bounds.width - size.x - 8f));
        position.y = Mathf.Clamp(position.y, Mathf.Min(-8f, -bounds.height + size.y + 8f), -8f);
        alliedBaseTradeTooltipRect.anchoredPosition = position;
    }

    private ModuleDataSO FindInstalledModuleForCategory(ModuleCategory category)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null)
        {
            return null;
        }

        for (int i = 0; i < state.InstalledModules.Count; i++)
        {
            ModuleDataSO module = state.InstalledModules[i];
            if (module != null && module.category == category)
            {
                return module;
            }
        }

        return null;
    }

    private string BuildTradeModuleComparisonText(ModuleDataSO module)
    {
        System.Text.StringBuilder builder = new System.Text.StringBuilder(220);
        ModuleDataSO equipped = FindInstalledModuleForCategory(module.category);
        builder.AppendLine("СРАВНЕНИЕ:");
        builder.Append("Новый: ").AppendLine(GetModuleDisplayName(module));
        builder.Append("Сейчас: ").AppendLine(equipped != null ? GetModuleDisplayName(equipped) : "нет модуля");
        AppendTradeDifference(builder, "Щиты", module.shieldFlatBonus, equipped != null ? equipped.shieldFlatBonus : 0f);
        AppendTradeDifference(builder, "Броня", module.armorFlatBonus, equipped != null ? equipped.armorFlatBonus : 0f);
        AppendTradeDifference(builder, "Корпус", module.hullFlatBonus, equipped != null ? equipped.hullFlatBonus : 0f);
        AppendTradeDifference(builder, "Энергия", module.capacitorFlatBonus, equipped != null ? equipped.capacitorFlatBonus : 0f);
        AppendTradeDifference(builder, "Импульс", module.capacitorRechargeRateBonus, equipped != null ? equipped.capacitorRechargeRateBonus : 0f);
        AppendTradeDifference(builder, "Скорость", module.speedFlatBonus, equipped != null ? equipped.speedFlatBonus : 0f);
        AppendTradeDifference(builder, "Ускорение", module.accelerationFlatBonus, equipped != null ? equipped.accelerationFlatBonus : 0f);
        return builder.ToString();
    }

    private static void AppendTradeDifference(System.Text.StringBuilder builder, string label, float value, float equippedValue)
    {
        float difference = value - equippedValue;
        if (Mathf.Abs(difference) < 0.001f)
        {
            return;
        }

        builder.Append(label).Append(": ").Append(value.ToString("0.##"));
        builder.Append(" / ").Append(equippedValue.ToString("0.##"));
        builder.Append("  Δ").Append(difference >= 0f ? "+" : string.Empty).Append(difference.ToString("0.##")).AppendLine();
    }

    private static string GetRarityLabel(ModuleRarity rarity)
    {
        switch (rarity)
        {
            case ModuleRarity.Uncommon: return "Необычный";
            case ModuleRarity.Rare: return "Редкий";
            case ModuleRarity.Epic: return "Эпический";
            case ModuleRarity.Prototype: return "Прототип";
            default: return "Обычный";
        }
    }

    private List<TradeRowDescriptor> BuildAlliedBaseBuyRows()
    {
        EnsureAlliedBaseCatalog();
        List<TradeRowDescriptor> rows = new List<TradeRowDescriptor>();
        for (int i = 0; i < alliedBaseInteractionCatalog.Count; i++)
        {
            ModuleDataSO module = alliedBaseInteractionCatalog[i];
            if (module == null)
            {
                continue;
            }

            int cost = Mathf.Max(0, module.scrapCost);
            rows.Add(new TradeRowDescriptor
            {
                Label = "-" + cost + " лом",
                OnClick = () => TryBuyModuleFromBase(module),
                Icon = module.icon,
                Module = module,
                Price = cost,
                IsBuy = true,
                OutlineColor = GetRarityColor(module.rarity),
                Interactable = true
            });
        }

        return rows;
    }

    private List<TradeRowDescriptor> BuildAlliedBaseSellRows()
    {
        List<TradeRowDescriptor> rows = new List<TradeRowDescriptor>();
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null)
        {
            return rows;
        }

        for (int i = 0; i < state.InstalledModules.Count; i++)
        {
            ModuleDataSO module = state.InstalledModules[i];
            if (module == null)
            {
                continue;
            }

            int slotIndex = i;
            int refund = GetModuleSaleValue(module);
            rows.Add(new TradeRowDescriptor
            {
                Label = "+" + refund + " лом",
                OnClick = () => TrySellInstalledModuleFromBase(slotIndex),
                Icon = module.icon,
                Module = module,
                Price = refund,
                IsBuy = false,
                OutlineColor = GetRarityColor(module.rarity),
                Interactable = true
            });
        }

        for (int i = 0; i < state.OwnedModules.Count; i++)
        {
            ModuleDataSO module = state.OwnedModules[i];
            if (module == null)
            {
                continue;
            }

            int ownedIndex = i;
            int refund = GetModuleSaleValue(module);
            rows.Add(new TradeRowDescriptor
            {
                Label = "+" + refund + " лом",
                OnClick = () => TrySellOwnedModuleFromBase(ownedIndex),
                Icon = module.icon,
                Module = module,
                Price = refund,
                IsBuy = false,
                OutlineColor = GetRarityColor(module.rarity),
                Interactable = true
            });
        }

        return rows;
    }

    private bool TryBuyModuleFromBase(ModuleDataSO module)
    {
        HideAlliedBaseTradeTooltip();
        if (module == null || !module.droppable)
        {
            return false;
        }

        int cost = Mathf.Max(0, module.scrapCost);
        RunManager runManager = encounterFlowController != null ? encounterFlowController.RunManager : null;
        RunResources resources = runManager != null ? runManager.Resources : null;
        if (resources == null)
        {
            return false;
        }

        if (!resources.SpendScrap(cost))
        {
            LogMessage("Недостаточно Scrap для покупки: " + GetModuleDisplayName(module), "warning");
            return false;
        }

        AddModuleToInventory(module);
        LogMessage("Куплен модуль: " + GetModuleDisplayName(module) + " (-" + cost + " Scrap)", "info");
        RefreshAlliedBaseInteractionMenu();
        return true;
    }

    private bool TrySellOwnedModuleFromBase(int ownedIndex)
    {
        HideAlliedBaseTradeTooltip();
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || ownedIndex < 0 || ownedIndex >= state.OwnedModules.Count)
        {
            return false;
        }

        ModuleDataSO module = state.OwnedModules[ownedIndex];
        if (module == null)
        {
            return false;
        }

        int refund = GetModuleSaleValue(module);
        state.OwnedModules[ownedIndex] = null;
        AddScrapToRun(refund);
        NotifyEquipmentStateChanged();
        LogMessage("Продан модуль: " + GetModuleDisplayName(module) + " (+" + refund + " Scrap)", "warning");
        RefreshAlliedBaseInteractionMenu();
        return true;
    }

    private bool TrySellInstalledModuleFromBase(int slotIndex)
    {
        HideAlliedBaseTradeTooltip();
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || slotIndex < 0 || slotIndex >= state.InstalledModules.Count)
        {
            return false;
        }

        ModuleDataSO module = state.InstalledModules[slotIndex];
        if (module == null)
        {
            return false;
        }

        int refund = GetModuleSaleValue(module);
        state.InstalledModules[slotIndex] = null;
        AddScrapToRun(refund);
        NotifyEquipmentStateChanged();
        LogMessage("Продан установленный модуль: " + GetModuleDisplayName(module) + " (+" + refund + " Scrap)", "warning");
        RefreshAlliedBaseInteractionMenu();
        return true;
    }

    private void AddScrapToRun(int amount)
    {
        if (amount <= 0 || encounterFlowController == null || encounterFlowController.RunManager == null)
        {
            return;
        }

        encounterFlowController.RunManager.AddScrap(amount);
    }

    private int GetModuleSaleValue(ModuleDataSO module)
    {
        if (module == null)
        {
            return 0;
        }

        return Mathf.Max(0, Mathf.RoundToInt(module.scrapCost * 0.5f));
    }

    private void EnsureAlliedBaseCatalog()
    {
        if (alliedBaseInteractionCatalog.Count > 0)
        {
            return;
        }

        ModuleDataSO[] modules = Resources.LoadAll<ModuleDataSO>("Modules");
        if (modules == null || modules.Length == 0)
        {
            return;
        }

        for (int i = 0; i < modules.Length; i++)
        {
            ModuleDataSO module = modules[i];
            if (module != null && module.droppable && !alliedBaseInteractionCatalog.Contains(module))
            {
                alliedBaseInteractionCatalog.Add(module);
            }
        }

        alliedBaseInteractionCatalog.Sort((left, right) =>
        {
            int leftCost = left != null ? left.scrapCost : int.MaxValue;
            int rightCost = right != null ? right.scrapCost : int.MaxValue;
            int costCompare = leftCost.CompareTo(rightCost);
            if (costCompare != 0)
            {
                return costCompare;
            }

            string leftName = GetModuleDisplayName(left);
            string rightName = GetModuleDisplayName(right);
            return string.Compare(leftName, rightName, StringComparison.OrdinalIgnoreCase);
        });
    }

    private static string GetModuleDisplayName(ModuleDataSO module)
    {
        if (module == null)
        {
            return "Module";
        }

        return !string.IsNullOrWhiteSpace(module.displayName) ? module.displayName : module.name;
    }

    private static Color GetRarityColor(ModuleRarity rarity)
    {
        switch (rarity)
        {
            case ModuleRarity.Uncommon:
                return new Color(0.32f, 0.95f, 0.48f, 1f);
            case ModuleRarity.Rare:
                return new Color(0.28f, 0.62f, 1f, 1f);
            case ModuleRarity.Epic:
                return new Color(0.72f, 0.36f, 1f, 1f);
            case ModuleRarity.Prototype:
                return new Color(1f, 0.78f, 0.18f, 1f);
            default:
                return new Color(0.76f, 0.82f, 0.86f, 1f);
        }
    }

    private void UpdateAlliedBaseInteractionButtonPosition(AlliedRepairBase targetBase)
    {
        if (targetBase == null || targetBase.transform == null || alliedBaseInteractionButtonRect == null)
        {
            SetAlliedBaseInteractionButtonVisible(false);
            return;
        }

        Camera camera = mainCamera != null ? mainCamera : Camera.main;
        if (camera == null)
        {
            SetAlliedBaseInteractionButtonVisible(false);
            return;
        }

        Vector3 worldPosition = targetBase.transform.position + new Vector3(0f, alliedBaseButtonWorldOffset, 0f);
        Vector3 screenPosition = camera.WorldToScreenPoint(worldPosition);
        if (screenPosition.z < 0f)
        {
            SetAlliedBaseInteractionButtonVisible(false);
            return;
        }

        RectTransform parentRect = alliedBaseInteractionButtonRect.parent as RectTransform;
        if (parentRect == null)
        {
            alliedBaseInteractionButtonRect.position = screenPosition;
            return;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPosition, null, out Vector2 localPoint))
        {
            Vector2 parentSize = parentRect.rect.size;
            float halfWidth = Mathf.Max(0f, alliedBaseInteractionButtonRect.rect.width * 0.5f);
            float halfHeight = Mathf.Max(0f, alliedBaseInteractionButtonRect.rect.height * 0.5f);
            float margin = 16f;
            localPoint.x = Mathf.Clamp(localPoint.x, -parentSize.x * 0.5f + halfWidth + margin, parentSize.x * 0.5f - halfWidth - margin);
            localPoint.y = Mathf.Clamp(localPoint.y, -parentSize.y * 0.5f + halfHeight + margin, parentSize.y * 0.5f - halfHeight - margin);
            alliedBaseInteractionButtonRect.anchoredPosition = localPoint;
            alliedBaseInteractionButtonRect.SetAsLastSibling();
        }
        else
        {
            alliedBaseInteractionButtonRect.position = screenPosition;
        }
    }

    private void SetAlliedBaseInteractionButtonVisible(bool visible)
    {
        if (alliedBaseInteractionButtonObject != null)
        {
            alliedBaseInteractionButtonObject.SetActive(visible);
        }
    }

    private void SetAlliedBaseInteractionMenuVisible(bool visible)
    {
        if (alliedBaseInteractionMenuObject != null)
        {
            alliedBaseInteractionMenuObject.SetActive(visible);
            if (visible)
            {
                alliedBaseInteractionMenuRect?.SetAsLastSibling();
            }
        }
    }

    private bool IsAlliedBaseInteractionMenuVisible()
    {
        return alliedBaseInteractionMenuOpen &&
               alliedBaseInteractionMenuObject != null &&
               alliedBaseInteractionMenuObject.activeSelf;
    }

    private AlliedRepairBase ResolveAlliedBaseInteractionTarget()
    {
        if (alliedBaseInteractionTarget != null && alliedBaseInteractionTarget.IsAlive && IsAlliedBaseInRange(alliedBaseInteractionTarget, out _))
        {
            return alliedBaseInteractionTarget;
        }

        return TryGetNearestAlliedBaseInRange(out AlliedRepairBase target, out _) ? target : null;
    }

    private bool IsAlliedBaseInRange(AlliedRepairBase targetBase, out float distance)
    {
        distance = 0f;
        PlayerShip activePlayer = ResolveActivePlayer();
        if (targetBase == null || targetBase.transform == null || activePlayer == null || activePlayer.Transform == null)
        {
            return false;
        }

        distance = Vector2.Distance(activePlayer.Transform.position, targetBase.transform.position);
        return distance <= alliedBaseInteractDistance;
    }

    private bool TryGetNearestAlliedBaseInRange(out AlliedRepairBase targetBase, out float distance)
    {
        targetBase = null;
        distance = 0f;

        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return false;
        }

        float bestDistanceSqr = alliedBaseInteractDistance * alliedBaseInteractDistance;
        Vector3 playerPosition = activePlayer.Transform.position;
        for (int i = 0; i < activeAlliedBases.Count; i++)
        {
            AlliedRepairBase alliedBase = activeAlliedBases[i];
            if (alliedBase == null || !alliedBase.IsAlive || alliedBase.transform == null)
            {
                continue;
            }

            float sqrDistance = (alliedBase.transform.position - playerPosition).sqrMagnitude;
            if (sqrDistance > bestDistanceSqr)
            {
                continue;
            }

            bestDistanceSqr = sqrDistance;
            targetBase = alliedBase;
        }

        if (targetBase == null)
        {
            return false;
        }

        distance = Mathf.Sqrt(bestDistanceSqr);
        return true;
    }

    private static RectTransform FindRect(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<RectTransform>() : null;
    }

    private static Button FindButton(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<Button>() : null;
    }

    private sealed class TradeRowDescriptor
    {
        public string Label;
        public Action OnClick;
        public Sprite Icon;
        public ModuleDataSO Module;
        public int Price;
        public bool IsBuy;
        public Color OutlineColor;
        public bool Interactable = true;
    }
}
