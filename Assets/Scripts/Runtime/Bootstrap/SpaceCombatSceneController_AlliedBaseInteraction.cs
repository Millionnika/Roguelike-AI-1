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
    private Image alliedBaseTradeCompareIcon;
    private TMP_Text alliedBaseTradeCompareTitle;
    private TMP_Text alliedBaseTradeCompareRarity;
    private TMP_Text alliedBaseTradeCompareStats;
    private GameObject alliedBaseShipFrameObject;
    private Button alliedBaseShipsButton;
    private bool alliedBaseShipMode;
    private Transform alliedBaseTradeTooltipOriginalParent;
    private int alliedBaseTradeTooltipOriginalSiblingIndex;

    private TMP_Text alliedBaseHeaderScrapText;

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

            Image background = MenuTheme.GetOrAddComponent<Image>(existing.gameObject);
            background.color = MenuTheme.ButtonBg;
            background.raycastTarget = true;
            alliedBaseInteractionButton = MenuTheme.GetOrAddComponent<Button>(existing.gameObject);
            MenuTheme.ConfigureButtonStyle(alliedBaseInteractionButton, background);
            MenuTheme.EnsureOutline(existing.gameObject, MenuTheme.ButtonOutline, 1.4f);
            MenuTheme.EnsureButtonAnimator(existing.gameObject);
            alliedBaseInteractionButtonLabel = FindText(existing, "Label");
            if (alliedBaseInteractionButtonLabel == null)
            {
                alliedBaseInteractionButtonLabel = CreateText("Label", existing, GameSettingsService.IsRussian ? "БАЗА" : "BASE", 18, FontStyle.Bold, Color.white);
                alliedBaseInteractionButtonLabel.alignment = TextAlignmentOptions.Center;
                SetAnchoredRect(alliedBaseInteractionButtonLabel.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
        }

        if (alliedBaseInteractionButtonLabel != null)
        {
            alliedBaseInteractionButtonLabel.text = GameSettingsService.IsRussian ? "БАЗА" : "BASE";
            alliedBaseInteractionButtonLabel.fontSize = 16f;
            alliedBaseInteractionButtonLabel.alignment = TextAlignmentOptions.Center;
            alliedBaseInteractionButtonLabel.textWrappingMode = TextWrappingModes.NoWrap;
            alliedBaseInteractionButtonLabel.overflowMode = TextOverflowModes.Truncate;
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
            GameObject menuGo = new GameObject("BaseInteractionMenu", typeof(RectTransform));
            menuGo.transform.SetParent(uiRoot, false);
            MenuTheme.Stretch(menuGo);
            existing = menuGo.transform;
        }

        alliedBaseInteractionMenuObject = existing.gameObject;
        alliedBaseInteractionMenuRect = existing as RectTransform;
        if (alliedBaseInteractionMenuRect == null)
        {
            alliedBaseInteractionMenuObject = null;
            return;
        }

        Transform existingPanel = existing.Find("Panel");
        if (existingPanel == null || existingPanel.Find("WindowHeader") == null)
        {
            BuildUnifiedBaseInteractionPanel(existing);
        }

        alliedBaseInteractionMenuDimmer = FindImage(existing, "Dimmer");
        if (alliedBaseInteractionMenuDimmer != null)
        {
            Button dimmerButton = MenuTheme.GetOrAddComponent<Button>(alliedBaseInteractionMenuDimmer.gameObject);
            dimmerButton.transition = Selectable.Transition.None;
            dimmerButton.onClick.RemoveAllListeners();
            dimmerButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);
        }

        alliedBaseInteractionMenuPanel = FindImage(existing, "Panel");
        if (alliedBaseInteractionMenuPanel == null)
        {
            return;
        }

        BindAlliedBaseTradeTooltip();

        alliedBaseInteractionMenuTitleText = FindText(existing, "Panel/Title");
        alliedBaseHeaderScrapText = FindText(existing, "Panel/ScrapText");
        alliedBaseInteractionCloseButton = FindButton(existing, "Panel/CloseButton");
        if (alliedBaseInteractionCloseButton != null)
        {
            alliedBaseInteractionCloseButton.onClick.RemoveAllListeners();
            alliedBaseInteractionCloseButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);
        }

        alliedBaseInteractionBuyButton = FindButton(existing, "Panel/BuyButton");
        if (alliedBaseInteractionBuyButton != null)
        {
            alliedBaseInteractionBuyButton.onClick.RemoveAllListeners();
            alliedBaseInteractionBuyButton.onClick.AddListener(() =>
            {
                alliedBaseShipMode = false;
                SetAlliedBaseInteractionBuyMode(true);
            });
        }

        alliedBaseInteractionSellButton = FindButton(existing, "Panel/SellButton");
        if (alliedBaseInteractionSellButton != null)
        {
            alliedBaseInteractionSellButton.onClick.RemoveAllListeners();
            alliedBaseInteractionSellButton.onClick.AddListener(() =>
            {
                alliedBaseShipMode = false;
                SetAlliedBaseInteractionBuyMode(false);
            });
        }

        BindAlliedBaseShipTab(existing);
        alliedBaseInteractionMenuInfoText = FindText(existing, "Panel/InfoText");
        alliedBaseInteractionMenuObject.SetActive(false);
    }

    private void BuildUnifiedBaseInteractionPanel(Transform root)
    {
        if (root == null)
        {
            return;
        }

        MenuTheme.ClearChildren(root);

        Sprite sprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        Image dim = MenuTheme.CreateImage("Dimmer", root, MenuTheme.DimmerColor, sprite);
        MenuTheme.Stretch(dim.gameObject);

        Image panel = MenuTheme.CreateImage("Panel", root, MenuTheme.WindowBg, sprite);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1080f, 640f);
        panelRect.anchoredPosition = Vector2.zero;
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.WindowOutline, 1.8f);

        MenuTheme.CreateWindowHeaderBar(panel.transform, "WindowHeader", MenuTheme.AccentFrameOutline, sprite);

        TMP_Text title = MenuTheme.CreateText("Title", panel.transform, "СТАНЦИЯ", 26, FontStyles.Bold, MenuTheme.TitleColor);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(24f, -14f), new Vector2(-10f, -64f));

        TMP_Text scrapText = MenuTheme.CreateText("ScrapText", panel.transform, "ЛОМ: 0", 18, FontStyles.Bold, MenuTheme.GoldAccentColor);
        scrapText.alignment = TextAlignmentOptions.MidlineRight;
        MenuTheme.SetAnchoredRect(scrapText.rectTransform, new Vector2(0.55f, 1f), new Vector2(1f, 1f), new Vector2(10f, -18f), new Vector2(-154f, -60f));

        UiButtonView closeBtn = MenuTheme.CreateButton(panel.transform, "CloseButton", "ЗАКРЫТЬ", new Vector2(1f, 1f), new Vector2(-78f, -39f), new Vector2(118f, 38f), sprite, true, 14);
        MenuTheme.RebindClick(closeBtn, CloseAlliedBaseInteractionMenu);

        // Левая колонка: Магазин станции
        RectTransform shopFrame = MenuTheme.CreateFrame(panel.transform, "ShopFrame", MenuTheme.AccentFrameBg, MenuTheme.AccentFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(shopFrame, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(22f, 76f), new Vector2(-8f, -92f));
        MenuTheme.CreateFrameHeader(shopFrame, Localize("base_shop_title"), MenuTheme.AccentFrameOutline);
        BuildBaseTradeGrid(shopFrame, "ShopSlot_", 24, sprite);

        // Правая колонка: Инвентарь игрока (продажа)
        RectTransform invFrame = MenuTheme.CreateFrame(panel.transform, "InventoryFrame", MenuTheme.PrimaryFrameBg, MenuTheme.PrimaryFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(invFrame, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(8f, 76f), new Vector2(-22f, -92f));
        MenuTheme.CreateFrameHeader(invFrame, Localize("base_inventory_title"), MenuTheme.HeroFrameOutline);
        BuildBaseTradeGrid(invFrame, "InventorySlot_", 24, sprite);

        // Нижняя панель действий
        UiButtonView shipsBtn = MenuTheme.CreateButton(panel.transform, "ShipsButton", Localize("base_ships_btn"), new Vector2(0f, 0f), new Vector2(148f, 38f), new Vector2(252f, 44f), sprite, false, 14);
        MenuTheme.RebindClick(shipsBtn, OpenAlliedBaseShipSelection);

        UiButtonView droneBtn = null;
        string droneLabel = (GameSettingsService.IsRussian ? "ДРОН: " : "DRONE: ") + CompanionDroneService.GetVariantDisplayName(GameSettingsService.IsRussian);
        droneBtn = MenuTheme.CreateButton(panel.transform, "DroneVariantButton", droneLabel, new Vector2(0f, 0f), new Vector2(394f, 38f), new Vector2(218f, 44f), sprite, false, 13);
        MenuTheme.RebindClick(droneBtn, () =>
        {
            CompanionDroneService.CycleVariant();
            if (droneBtn != null && droneBtn.Label != null)
            {
                droneBtn.Label.text = (GameSettingsService.IsRussian ? "ДРОН: " : "DRONE: ") + CompanionDroneService.GetVariantDisplayName(GameSettingsService.IsRussian);
            }
        });

        UiButtonView upgradesBtn = MenuTheme.CreateButton(panel.transform, "HomeUpgradesButton", GameSettingsService.IsRussian ? "СТАНЦИЯ И ПОРТ" : "STATION & PORT", new Vector2(0f, 0f), new Vector2(616f, 38f), new Vector2(204f, 44f), sprite, true, 13);
        MenuTheme.RebindClick(upgradesBtn, () => ToggleHomeSectorUpgradesModal(panel.transform, sprite));

        TMP_Text infoText = MenuTheme.CreateText("InfoText", panel.transform, Localize("base_hint"), 13, FontStyles.Normal, MenuTheme.MutedTextColor);
        infoText.alignment = TextAlignmentOptions.MidlineRight;
        infoText.overflowMode = TextOverflowModes.Ellipsis;
        MenuTheme.SetAnchoredRect(infoText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(730f, 16f), new Vector2(-22f, 60f));

        MenuTheme.AttachPanelAnimation(panel.gameObject);
    }

    private static void BuildBaseTradeGrid(Transform frame, string slotPrefix, int slotCount, Sprite sprite)
    {
        GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup));
        contentGo.transform.SetParent(frame, false);
        RectTransform contentRect = contentGo.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(contentRect, Vector2.zero, Vector2.one, new Vector2(14f, 12f), new Vector2(-14f, -40f));

        GridLayoutGroup grid = contentGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(74f, 78f);
        grid.spacing = new Vector2(8f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 6;
        grid.childAlignment = TextAnchor.UpperLeft;

        for (int i = 0; i < slotCount; i++)
        {
            Image slotBg = MenuTheme.CreateImage(slotPrefix + i, contentGo.transform, MenuTheme.EmptyChipBg, sprite);
            MenuTheme.EnsureOutline(slotBg.gameObject, MenuTheme.StatsFrameOutline, 1.2f);
            Button btn = slotBg.gameObject.AddComponent<Button>();
            MenuTheme.ConfigureButtonStyle(btn, slotBg);
            MenuTheme.EnsureButtonAnimator(slotBg.gameObject);
            slotBg.gameObject.AddComponent<EventTrigger>();

            Image icon = MenuTheme.CreateImage("Icon", slotBg.transform, Color.white, null);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            MenuTheme.SetAnchoredRect(icon.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 22f), new Vector2(-8f, -6f));

            TMP_Text label = MenuTheme.CreateText("Label", slotBg.transform, string.Empty, 11, FontStyles.Bold, Color.white);
            label.alignment = TextAlignmentOptions.Center;
            label.overflowMode = TextOverflowModes.Ellipsis;
            MenuTheme.SetAnchoredRect(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(3f, 2f), new Vector2(-3f, 20f));
        }
    }

    private void BindAlliedBaseShipTab(Transform menuRoot)
    {
        Transform panel = menuRoot != null ? menuRoot.Find("Panel") : null;
        if (panel == null)
        {
            return;
        }

        Transform buttonTransform = panel.Find("ShipsButton");
        if (buttonTransform == null)
        {
            UiButtonView buttonView = CreateMenuButton(panel, "ShipsButton", new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(112f, 34f));
            buttonTransform = buttonView.Rect;
            buttonView.Label.text = "\u041a\u041e\u0420\u0410\u0411\u041b\u0418";
        }

        alliedBaseShipsButton = buttonTransform.GetComponent<Button>();
        if (alliedBaseShipsButton != null)
        {
            alliedBaseShipsButton.onClick.RemoveAllListeners();
            alliedBaseShipsButton.onClick.AddListener(OpenAlliedBaseShipSelection);
        }

        Transform frame = panel.Find("ShipFrame");
        if (frame == null)
        {
            Image frameImage = CreateImage("ShipFrame", panel, new Color(0.03f, 0.07f, 0.1f, 0.98f));
            frame = frameImage.transform;
            SetAnchoredRect(frameImage.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 72f), new Vector2(-24f, -82f));
            AddOutline(frame.gameObject, new Color(0.22f, 0.42f, 0.58f, 1f));
            TMP_Text title = CreateText("ShipFrameTitle", frame, "\u0412\u042b\u0411\u041e\u0420 \u041a\u041e\u0420\u0410\u0411\u041b\u042f", 18, FontStyle.Bold, Color.white);
            SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -34f), new Vector2(-18f, -10f));
        }

        alliedBaseShipFrameObject = frame.gameObject;
        alliedBaseShipFrameObject.SetActive(false);
    }

    private void BindAlliedBaseTradeTooltip()
    {
        if (alliedBaseInteractionMenuPanel == null)
        {
            return;
        }

        Transform existing = alliedBaseInteractionMenuPanel.transform.Find("TradeTooltip");
        GameObject tooltipObject;
        if (existing != null)
        {
            tooltipObject = existing.gameObject;
        }
        else
        {
            tooltipObject = new GameObject("TradeTooltip", typeof(RectTransform), typeof(Image));
            tooltipObject.transform.SetParent(alliedBaseInteractionMenuPanel.transform, false);
            Image bg = tooltipObject.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.06f, 0.10f, 0.97f);
            bg.raycastTarget = false;
            MenuTheme.EnsureBorder(tooltipObject, MenuTheme.AccentFrameOutline, 1.3f);

            Image icon = CreateImage("Icon", tooltipObject.transform, new Color(0.08f, 0.14f, 0.18f, 1f));
            icon.raycastTarget = false;
            TMP_Text title = CreateText("Title", tooltipObject.transform, string.Empty, 15, FontStyle.Bold, Color.white);
            TMP_Text rarity = CreateText("Rarity", tooltipObject.transform, string.Empty, 12, FontStyle.Bold, Color.white);
            TMP_Text bonuses = CreateText("Bonuses", tooltipObject.transform, string.Empty, 12, FontStyle.Normal, new Color(0.82f, 0.92f, 1f));
            bonuses.alignment = TextAlignmentOptions.TopLeft;
        }

        alliedBaseTradeTooltipRect = tooltipObject.GetComponent<RectTransform>();
        alliedBaseTradeTooltipBackground = tooltipObject.GetComponent<Image>();
        if (alliedBaseTradeTooltipBackground != null)
        {
            alliedBaseTradeTooltipBackground.color = new Color(0.03f, 0.06f, 0.10f, 0.97f);
            alliedBaseTradeTooltipBackground.raycastTarget = false;
        }
        alliedBaseTradeTooltipIcon = FindImage(tooltipObject.transform, "Icon");
        alliedBaseTradeTooltipTitle = FindText(tooltipObject.transform, "Title");
        alliedBaseTradeTooltipRarity = FindText(tooltipObject.transform, "Rarity");
        alliedBaseTradeTooltipStats = FindText(tooltipObject.transform, "Bonuses");
        alliedBaseTradeCompareIcon = FindImage(tooltipObject.transform, "CompareIcon");
        alliedBaseTradeCompareTitle = FindText(tooltipObject.transform, "CompareTitle");
        alliedBaseTradeCompareRarity = FindText(tooltipObject.transform, "CompareRarity");
        alliedBaseTradeCompareStats = FindText(tooltipObject.transform, "CompareStats");

        alliedBaseTradeTooltipRect.sizeDelta = new Vector2(510f, 220f);
        if (alliedBaseTradeCompareIcon == null)
        {
            alliedBaseTradeCompareIcon = CreateImage("CompareIcon", tooltipObject.transform, Color.clear);
        }
        alliedBaseTradeCompareIcon.gameObject.SetActive(false);
        alliedBaseTradeCompareIcon.raycastTarget = false;
        if (alliedBaseTradeCompareTitle == null)
        {
            alliedBaseTradeCompareTitle = CreateText("CompareTitle", tooltipObject.transform, string.Empty, 15, FontStyle.Bold, Color.white);
        }
        if (alliedBaseTradeCompareRarity == null)
        {
            alliedBaseTradeCompareRarity = CreateText("CompareRarity", tooltipObject.transform, string.Empty, 12, FontStyle.Normal, Color.white);
        }
        if (alliedBaseTradeCompareStats == null)
        {
            alliedBaseTradeCompareStats = CreateText("CompareStats", tooltipObject.transform, string.Empty, 12, FontStyle.Normal, Color.white);
        }

        SetAnchoredRect(alliedBaseTradeTooltipIcon?.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -78f), new Vector2(76f, -18f));
        SetAnchoredRect(alliedBaseTradeTooltipTitle?.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(86f, -34f), new Vector2(-12f, -10f));
        SetAnchoredRect(alliedBaseTradeTooltipRarity?.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(86f, -62f), new Vector2(-12f, -38f));
        SetAnchoredRect(alliedBaseTradeTooltipStats?.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(16f, 14f), new Vector2(-12f, -86f));
        SetAnchoredRect(alliedBaseTradeCompareIcon?.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(14f, -78f), new Vector2(74f, -18f));
        SetAnchoredRect(alliedBaseTradeCompareTitle?.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(84f, -34f), new Vector2(-14f, -10f));
        SetAnchoredRect(alliedBaseTradeCompareRarity?.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(84f, -62f), new Vector2(-14f, -38f));
        SetAnchoredRect(alliedBaseTradeCompareStats?.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(14f, 14f), new Vector2(-14f, -86f));

        TMP_Text[] singleLineTitles = { alliedBaseTradeTooltipTitle, alliedBaseTradeTooltipRarity, alliedBaseTradeCompareTitle, alliedBaseTradeCompareRarity };
        foreach (TMP_Text text in singleLineTitles)
        {
            if (text == null) continue;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
        }
        TMP_Text[] statTexts = { alliedBaseTradeTooltipStats, alliedBaseTradeCompareStats };
        foreach (TMP_Text text in statTexts)
        {
            if (text == null) continue;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
        }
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

    /// <summary>
    /// Кнопка «КОРАБЛИ» в меню базы: закрыть меню базы и открыть меню снаряжения
    /// в режиме выбора корабля (единый UI выбора, авторенный EquipmentMenu в сцене).
    /// </summary>
    private void OpenAlliedBaseShipSelection()
    {
        CloseAlliedBaseInteractionMenu();
        if (moduleInventoryPanelController != null)
        {
            moduleInventoryPanelController.OpenShipSelection(OpenAlliedBaseInteractionMenu);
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
        MenuTheme.BringToFront(alliedBaseInteractionMenuRect);
        UpdateAlliedBaseInteractionMenuInfoText();
        if (alliedBaseShipMode)
        {
            ShowAlliedBaseShipTab();
        }
        else
        {
            ShowAlliedBaseTradeTab();
            RebuildAlliedBaseInteractionRows();
        }
        UpdateAlliedBaseInteractionMenuTabVisuals();
    }

    private void ShowAlliedBaseTradeTab()
    {
        SetTradeFrameVisible("ShopFrame", true);
        SetTradeFrameVisible("InventoryFrame", true);
        if (alliedBaseShipFrameObject != null)
        {
            alliedBaseShipFrameObject.SetActive(false);
        }
    }

    private void ShowAlliedBaseShipTab()
    {
        SetTradeFrameVisible("ShopFrame", false);
        SetTradeFrameVisible("InventoryFrame", false);
        if (alliedBaseShipFrameObject == null)
        {
            return;
        }

        alliedBaseShipFrameObject.SetActive(true);
        Transform frame = alliedBaseShipFrameObject.transform;
        Transform cards = frame.Find("ShipList");

        // Авторенная раскладка ячеек (ShipFrame/ShipList) в приоритете: визуал, позиции и
        // ячейки будущих кораблей («?», LockedShipCard_i) редактируются прямо в сцене.
        if (cards != null)
        {
            BindAuthoredShipCards(cards);
            return;
        }

        // Fallback: ячеек в сцене нет — карточки строятся кодом (старый путь).
        for (int i = frame.childCount - 1; i >= 0; i--)
        {
            Transform child = frame.GetChild(i);
            if (child.name.StartsWith("ShipCard_", StringComparison.Ordinal))
            {
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        if (availableShips == null)
        {
            return;
        }

        float cardWidth = 150f;
        float startX = -((availableShips.Count - 1) * cardWidth) * 0.5f;
        for (int i = 0; i < availableShips.Count; i++)
        {
            ShipDataSO ship = availableShips[i];
            if (ship == null)
            {
                continue;
            }

            UiButtonView card = CreateMenuButton(frame, "ShipCard_" + i, new Vector2(0.5f, 0.5f), new Vector2(startX + i * cardWidth, 20f), new Vector2(136f, 128f));
            card.Label.text = ship.displayName;
            card.Label.fontSize = 13f;
            card.Label.textWrappingMode = TextWrappingModes.Normal;
            card.Label.alignment = TextAlignmentOptions.Center;
            int shipIndex = i;
            card.Rect.GetComponent<Button>().onClick.AddListener(() => SelectShip(shipIndex));
        }
    }

    /// <summary>
    /// Привязка авторенного ShipFrame (меню базы, таб КОРАБЛИ): слева ShipPreview
    /// (иконка + имя + слоты оружия/модулей), справа список ячеек кораблей.
    /// Код только заполняет данные и вешает выбор; визуал/позиции/ячейки «?» — в сцене.
    /// </summary>
    private void BindAuthoredShipCards(Transform cards)
    {
        int shipCount = availableShips != null ? availableShips.Count : 0;
        int boundRealCards = 0;
        int selected = selectedShipIndex;

        for (int i = 0; i < cards.childCount; i++)
        {
            Transform child = cards.GetChild(i);
            if (child == null)
            {
                continue;
            }

            if (child.name.StartsWith("LockedShipCard_", StringComparison.Ordinal))
            {
                // Ячейка будущего корабля: не кликабельна, текст («?» / «СКОРО») остаётся авторским.
                child.gameObject.SetActive(true);
                Button lockedButton = child.GetComponent<Button>();
                if (lockedButton != null)
                {
                    lockedButton.onClick.RemoveAllListeners();
                    lockedButton.interactable = false;
                }

                continue;
            }

            if (!child.name.StartsWith("ShipCard_", StringComparison.Ordinal))
            {
                continue;
            }

            int shipIndex = ParseShipCardIndex(child.name.Substring("ShipCard_".Length));
            ShipDataSO ship = shipIndex >= 0 && shipIndex < shipCount ? availableShips[shipIndex] : null;
            if (ship == null)
            {
                child.gameObject.SetActive(false);
                continue;
            }

            boundRealCards++;
            TMP_Text title = FindText(child, "Title") ?? FindText(child, "Label");
            if (title != null)
            {
                title.text = ship.displayName;
                title.fontSize = 10f;
            }

            TMP_Text stats = FindText(child, "Stats");
            if (stats != null)
            {
                stats.text = BuildShipCardStatsText(ship);
            }

            Image icon = FindImage(child, "Icon");
            if (icon != null)
            {
                icon.enabled = ship.shipIcon != null;
                icon.sprite = ship.shipIcon;
                icon.color = ship.shipIcon != null ? Color.white : ship.accentColor;
            }

            Button button = child.GetComponent<Button>();
            if (button != null)
            {
                button.interactable = true;
                button.onClick.RemoveAllListeners();
                int index = shipIndex;
                button.onClick.AddListener(() => SelectShip(index));
            }

            // Подсветка выбранного корабля (акцентный цвет SO).
            UnityEngine.UI.Outline cellOutline = child.GetComponent<UnityEngine.UI.Outline>();
            if (cellOutline != null)
            {
                cellOutline.effectColor = shipIndex == selected
                    ? Color.Lerp(new Color(0.14f, 0.28f, 0.38f, 1f), ship.accentColor, 0.7f)
                    : new Color(0.14f, 0.28f, 0.38f, 1f);
            }

            child.gameObject.SetActive(true);
        }

        EnsureMissingShipCards(cards, shipCount, boundRealCards);
        UpdateShipFramePreview();
    }

    /// <summary>
    /// Левая часть ShipFrame: крупная иконка выбранного корабля, имя и ряды слотов
    /// оружия/модулей. Все элементы авторенные — код только заполняет.
    /// </summary>
    private void UpdateShipFramePreview()
    {
        if (alliedBaseShipFrameObject == null || availableShips == null ||
            selectedShipIndex < 0 || selectedShipIndex >= availableShips.Count)
        {
            return;
        }

        ShipDataSO ship = availableShips[selectedShipIndex];
        if (ship == null)
        {
            return;
        }

        Transform frame = alliedBaseShipFrameObject.transform;

        Image preview = FindImage(frame, "ShipPreview");
        if (preview != null)
        {
            preview.sprite = ship.shipIcon;
            preview.color = ship.shipIcon != null ? Color.white : ship.accentColor;
        }

        TMP_Text previewName = FindText(frame, "ShipPreviewName");
        if (previewName != null)
        {
            previewName.text = ship.displayName;
            previewName.color = ship.accentColor;
        }

        FillShipSlotRow(frame.Find("WeaponsRow"), Mathf.Max(0, ship.weaponSlotCount));
        FillShipSlotRow(frame.Find("ModulesRow"), Mathf.Max(0, ship.moduleSlotCount));
        UpdateBaseShipSkillBar(frame, ship);
    }

    private void UpdateBaseShipSkillBar(Transform frame, ShipDataSO ship)
    {
        if (frame == null || ship == null)
        {
            return;
        }

        Transform bar = frame.Find("ShipSkillSwitchBar");
        if (bar == null)
        {
            GameObject barGo = new GameObject("ShipSkillSwitchBar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(frame, false);
            bar = barGo.transform;
            RectTransform barRect = barGo.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.04f, 0f);
            barRect.anchorMax = new Vector2(0.96f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 6f);
            barRect.sizeDelta = new Vector2(0f, 26f);

            Image bg = barGo.GetComponent<Image>();
            bg.sprite = squareSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.06f, 0.11f, 0.18f, 0.94f);
            MenuTheme.EnsureBorder(barGo, new Color(0.24f, 0.5f, 0.72f, 0.75f), 1f);

            UiButtonView prevBtn = CreateMenuButton(bar, "PrevSkill", new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(26f, 22f));
            prevBtn.Label.text = "<";
            prevBtn.Label.fontSize = 12f;
            prevBtn.Rect.GetComponent<Button>().onClick.AddListener(() => CycleSelectedShipSkill(-1));

            UiButtonView nextBtn = CreateMenuButton(bar, "NextSkill", new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(26f, 22f));
            nextBtn.Label.text = ">";
            nextBtn.Label.fontSize = 12f;
            nextBtn.Rect.GetComponent<Button>().onClick.AddListener(() => CycleSelectedShipSkill(1));

            TMP_Text label = MenuTheme.CreateText("SkillLabel", bar, string.Empty, 10, FontStyles.Bold, MenuTheme.GoldAccentColor);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            MenuTheme.SetAnchoredRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(30f, 2f), new Vector2(-30f, -2f));
        }

        ShipSkillLoadoutService.ResolveSkillStats(
            ship,
            out _,
            out string skillName,
            out _,
            out _);

        TMP_Text skillLabel = FindText(bar, "SkillLabel");
        if (skillLabel != null)
        {
            string prefix = GameSettingsService.IsRussian ? "[6] " : "[6] ";
            skillLabel.text = prefix + skillName;
            skillLabel.color = Color.Lerp(MenuTheme.GoldAccentColor, ship.accentColor, 0.35f);
        }
    }

    private void CycleSelectedShipSkill(int direction)
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            return;
        }

        int idx = Mathf.Clamp(selectedShipIndex, 0, availableShips.Count - 1);
        ShipDataSO ship = availableShips[idx];
        if (ship == null)
        {
            return;
        }

        ShipAbilityType current = ShipSkillLoadoutService.GetSelectedSkill(ship);
        ShipAbilityType[] all = ShipSkillLoadoutService.SelectableSkills;
        int curPos = Array.IndexOf(all, current);
        if (curPos < 0) curPos = 0;
        int nextPos = (curPos + direction + all.Length) % all.Length;
        SelectShipSkillFromUi(all[nextPos]);
    }

    /// <summary>Заполняет ряд слотов: активные — акцентным, пустые — приглушённым.</summary>
    private void FillShipSlotRow(Transform row, int activeSlots)
    {
        if (row == null)
        {
            return;
        }

        ShipDataSO ship = selectedShipIndex >= 0 && selectedShipIndex < availableShips.Count
            ? availableShips[selectedShipIndex]
            : null;
        Color accent = ship != null ? ship.accentColor : new Color(0.2f, 0.4f, 0.55f, 1f);

        for (int i = 0; i < row.childCount; i++)
        {
            Transform slot = row.GetChild(i);
            Image slotImage = slot != null ? slot.GetComponent<Image>() : null;
            if (slotImage == null)
            {
                continue;
            }

            bool active = i < activeSlots;
            slotImage.color = active
                ? Color.Lerp(new Color(0.07f, 0.13f, 0.19f, 1f), accent, 0.55f)
                : new Color(0.07f, 0.13f, 0.19f, 1f);
            UnityEngine.UI.Outline slotOutline = slot.GetComponent<UnityEngine.UI.Outline>();
            if (slotOutline != null)
            {
                slotOutline.effectColor = active ? accent : new Color(0.2f, 0.4f, 0.55f, 1f);
            }
        }
    }

    /// <summary>
    /// Если кораблей больше, чем авторенных ячеек, достраивает недостающие из шаблона первой
    /// ячейки — иначе новый корабль нельзя было бы выбрать мышью.
    /// </summary>
    private void EnsureMissingShipCards(Transform cards, int shipCount, int boundRealCards)
    {
        if (shipCount <= boundRealCards || cards == null || cards.childCount == 0)
        {
            return;
        }

        Transform template = cards.Find("ShipCard_0");
        if (template == null)
        {
            return;
        }

        RectTransform templateRect = template as RectTransform;
        float pitch = 162f;
        if (templateRect != null && cards.childCount > 1)
        {
            RectTransform second = cards.GetChild(1) as RectTransform;
            if (second != null)
            {
                float delta = second.anchoredPosition.x - templateRect.anchoredPosition.x;
                if (Mathf.Abs(delta) > 1f)
                {
                    pitch = Mathf.Abs(delta);
                }
            }
        }

        float lastX = templateRect != null ? templateRect.anchoredPosition.x : 0f;
        for (int i = boundRealCards; i < shipCount; i++)
        {
            lastX += pitch;
            GameObject card = UnityEngine.Object.Instantiate(template.gameObject, cards);
            card.name = "ShipCard_" + i;
            card.SetActive(true);
            RectTransform cardRect = card.transform as RectTransform;
            if (cardRect != null)
            {
                cardRect.anchoredPosition = new Vector2(lastX, cardRect.anchoredPosition.y);
            }
        }
    }

    private static int ParseShipCardIndex(string suffix)
    {
        int index;
        return int.TryParse(suffix, out index) && index >= 0 ? index : -1;
    }

    private static string BuildShipCardStatsText(ShipDataSO ship)
    {
        return "ЩИ " + Mathf.RoundToInt(ship.maxShield) + "  БР " + Mathf.RoundToInt(ship.maxArmor) +
               "\nСКОР " + ship.maxSpeed.ToString("0.0") + "  ОРУ " + Mathf.Max(0, ship.weaponSlotCount);
    }

    private void SetTradeFrameVisible(string frameName, bool visible)
    {
        Transform frame = alliedBaseInteractionMenuPanel != null ? alliedBaseInteractionMenuPanel.transform.Find(frameName) : null;
        if (frame != null)
        {
            frame.gameObject.SetActive(visible);
        }
    }

    private void UpdateAlliedBaseInteractionMenuInfoText()
    {
        string targetName = alliedBaseInteractionTarget != null && !string.IsNullOrWhiteSpace(alliedBaseInteractionTarget.name)
            ? alliedBaseInteractionTarget.name
            : "Станция";
        int scrap = encounterFlowController != null && encounterFlowController.RunManager != null && encounterFlowController.RunManager.Resources != null
            ? encounterFlowController.RunManager.Resources.Scrap
            : 0;

        if (alliedBaseInteractionMenuTitleText != null)
        {
            alliedBaseInteractionMenuTitleText.text = "СТАНЦИЯ: " + targetName.ToUpperInvariant();
        }

        if (alliedBaseHeaderScrapText != null)
        {
            alliedBaseHeaderScrapText.text = (currentLanguage == LanguageOption.RU ? "ЛОМ: " : "SCRAP: ") + scrap;
        }

        if (alliedBaseInteractionMenuInfoText != null)
        {
            alliedBaseInteractionMenuInfoText.text = Localize("base_hint");
        }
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

        if (alliedBaseShipsButton != null)
        {
            Image image = alliedBaseShipsButton.targetGraphic as Image;
            if (image != null)
            {
                image.color = alliedBaseShipMode
                    ? new Color(0.11f, 0.2f, 0.25f, 0.98f)
                    : new Color(0.08f, 0.16f, 0.22f, 0.98f);
            }
        }
    }

    private void RebuildAlliedBaseInteractionRows()
    {
        ApplyTradeRowsToFrame("ShopFrame", BuildAlliedBaseBuyRows());
        ApplyTradeRowsToFrame("InventoryFrame", BuildAlliedBaseSellRows());
    }

    private void ApplyTradeRowsToFrame(string frameName, List<TradeRowDescriptor> rows)
    {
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
            label.fontSize = 11f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = hasItem ? Color.white : new Color(0.58f, 0.65f, 0.7f, 0.32f);
            SetAnchoredRect(
                label.rectTransform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(3f, 2f),
                new Vector2(-3f, 20f));
        }

        if (icon != null)
        {
            icon.sprite = descriptor != null ? descriptor.Icon : null;
            icon.enabled = icon.sprite != null;
            icon.gameObject.SetActive(icon.sprite != null);
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            SetAnchoredRect(
                icon.rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(8f, 22f),
                new Vector2(-8f, -6f));
        }

        if (background != null)
        {
            background.color = hasItem ? MenuTheme.ChipBg : MenuTheme.EmptyChipBg;
        }

        if (outline != null)
        {
            outline.effectColor = hasItem ? descriptor.OutlineColor : new Color(MenuTheme.StatsFrameOutline.r, MenuTheme.StatsFrameOutline.g, MenuTheme.StatsFrameOutline.b, 0.32f);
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
            alliedBaseTradeTooltipBackground.color = MenuTheme.WindowBg;
        }
        MenuTheme.EnsureBorder(alliedBaseTradeTooltipRect.gameObject, rarityColor, 1.4f);
        TMP_Text[] ttTexts = alliedBaseTradeTooltipRect.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < ttTexts.Length; i++)
        {
            if (ttTexts[i] != null) MenuTheme.ApplyTextStyle(ttTexts[i]);
        }
        if (alliedBaseTradeTooltipIcon != null)
        {
            alliedBaseTradeTooltipIcon.sprite = module.icon;
            alliedBaseTradeTooltipIcon.enabled = module.icon != null;
            alliedBaseTradeTooltipIcon.color = module.icon != null ? Color.white : Color.clear;
            alliedBaseTradeTooltipIcon.preserveAspect = true;
            alliedBaseTradeTooltipIcon.gameObject.SetActive(module.icon != null);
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
            alliedBaseTradeTooltipStats.text = BuildTradeModuleStatsText(module);
        }

        ModuleDataSO equipped = FindInstalledModuleForCategory(module.category);
        if (alliedBaseTradeCompareIcon != null)
        {
            alliedBaseTradeCompareIcon.sprite = equipped != null ? equipped.icon : null;
            alliedBaseTradeCompareIcon.enabled = equipped != null && equipped.icon != null;
            alliedBaseTradeCompareIcon.color = equipped != null && equipped.icon != null ? Color.white : Color.clear;
            alliedBaseTradeCompareIcon.preserveAspect = true;
            alliedBaseTradeCompareIcon.gameObject.SetActive(equipped != null && equipped.icon != null);
        }
        if (alliedBaseTradeCompareTitle != null)
        {
            alliedBaseTradeCompareTitle.text = equipped != null ? GetModuleDisplayName(equipped) : "Нет надетого предмета";
            alliedBaseTradeCompareTitle.color = equipped != null ? GetRarityColor(equipped.rarity) : new Color(0.65f, 0.72f, 0.78f, 1f);
        }
        if (alliedBaseTradeCompareRarity != null)
        {
            alliedBaseTradeCompareRarity.text = equipped != null ? "НАДЕТО  |  " + GetRarityLabel(equipped.rarity) : "НАДЕТО  |  пусто";
            alliedBaseTradeCompareRarity.color = equipped != null ? GetRarityColor(equipped.rarity) : new Color(0.65f, 0.72f, 0.78f, 1f);
        }
        if (alliedBaseTradeCompareStats != null)
        {
            alliedBaseTradeCompareStats.text = BuildTradeModuleEquippedStatsText(module, equipped);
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
        MenuTheme.PositionTooltipSmart(alliedBaseTradeTooltipRect, source, 12f);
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

    private string BuildTradeModuleStatsText(ModuleDataSO module)
    {
        System.Text.StringBuilder builder = new System.Text.StringBuilder(180);
        AppendTradeStat(builder, "Щиты", module.shieldFlatBonus);
        AppendTradeStat(builder, "Броня", module.armorFlatBonus);
        AppendTradeStat(builder, "Корпус", module.hullFlatBonus);
        AppendTradeStat(builder, "Энергия", module.capacitorFlatBonus);
        AppendTradeStat(builder, "Импульс", module.capacitorRechargeRateBonus);
        AppendTradeStat(builder, "Скорость", module.speedFlatBonus);
        AppendTradeStat(builder, "Ускорение", module.accelerationFlatBonus);
        return builder.ToString();
    }

    private string BuildTradeModuleEquippedStatsText(ModuleDataSO module, ModuleDataSO equipped)
    {
        if (equipped == null)
        {
            return "Нет предмета для сравнения";
        }

        System.Text.StringBuilder builder = new System.Text.StringBuilder(220);
        AppendTradeComparisonStat(builder, "Щиты", module.shieldFlatBonus, equipped.shieldFlatBonus);
        AppendTradeComparisonStat(builder, "Броня", module.armorFlatBonus, equipped.armorFlatBonus);
        AppendTradeComparisonStat(builder, "Корпус", module.hullFlatBonus, equipped.hullFlatBonus);
        AppendTradeComparisonStat(builder, "Энергия", module.capacitorFlatBonus, equipped.capacitorFlatBonus);
        AppendTradeComparisonStat(builder, "Импульс", module.capacitorRechargeRateBonus, equipped.capacitorRechargeRateBonus);
        AppendTradeComparisonStat(builder, "Скорость", module.speedFlatBonus, equipped.speedFlatBonus);
        AppendTradeComparisonStat(builder, "Ускорение", module.accelerationFlatBonus, equipped.accelerationFlatBonus);
        return builder.ToString();
    }

    private static void AppendTradeStat(System.Text.StringBuilder builder, string label, float value)
    {
        if (Mathf.Abs(value) < 0.001f)
        {
            return;
        }

        builder.Append(label).Append(": ").Append(value.ToString("0.##")).AppendLine();
    }

    private static void AppendTradeComparisonStat(System.Text.StringBuilder builder, string label, float newValue, float equippedValue)
    {
        float difference = newValue - equippedValue;
        string marker = difference > 0.001f ? "+" : difference < -0.001f ? "-" : "=";
        string color = difference > 0.001f ? "#6CFF9A" : difference < -0.001f ? "#FF7777" : "#C6D0D8";
        builder.Append("<color=").Append(color).Append(">")
            .Append(marker).Append(" ").Append(label).Append(": ")
            .Append(equippedValue.ToString("0.##")).Append("  (новый ")
            .Append(newValue.ToString("0.##")).Append(")</color>").AppendLine();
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

        float verticalOffset = Mathf.Max(alliedBaseButtonWorldOffset, 4.6f);
        Vector3 worldPosition = targetBase.transform.position + new Vector3(0f, verticalOffset, 0f);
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
                MenuTheme.BringToFront(alliedBaseInteractionMenuRect);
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

    public void OpenStationAndPortUpgradesFromUi()
    {
        OpenAlliedBaseInteractionMenu();
        if (alliedBaseInteractionMenuPanel != null)
        {
            ToggleHomeSectorUpgradesModal(alliedBaseInteractionMenuPanel.transform, null);
        }
    }

    private void ToggleHomeSectorUpgradesModal(Transform panelTransform, Sprite sprite)
    {
        if (panelTransform == null) return;
        Transform existing = panelTransform.Find("HomeSectorUpgradesModal");
        if (existing != null)
        {
            bool nextState = !existing.gameObject.activeSelf;
            existing.gameObject.SetActive(nextState);
            if (nextState) RefreshHomeSectorUpgradesModal(existing, sprite);
            return;
        }

        Sprite iconSprite = sprite != null ? sprite : MenuTheme.GetOrCreateSquareSprite();
        RectTransform modal = MenuTheme.CreateFrame(panelTransform, "HomeSectorUpgradesModal", new Color(0.03f, 0.07f, 0.11f, 0.99f), MenuTheme.PrimaryFrameOutline, iconSprite);
        MenuTheme.SetAnchoredRect(modal, Vector2.zero, Vector2.one, new Vector2(24f, 72f), new Vector2(-24f, -82f));
        MenuTheme.CreateFrameHeader(modal, GameSettingsService.IsRussian ? "РАЗВИТИЕ СТАНЦИИ И ПОРТА" : "STATION & PORT DEVELOPMENT", MenuTheme.AccentFrameOutline);

        UiButtonView closeModalBtn = MenuTheme.CreateButton(modal, "CloseModalButton", GameSettingsService.IsRussian ? "НАЗАД В МАГАЗИН" : "BACK TO SHOP", new Vector2(1f, 1f), new Vector2(-92f, -24f), new Vector2(160f, 30f), iconSprite, false, 12);
        MenuTheme.RebindClick(closeModalBtn, () => modal.gameObject.SetActive(false));

        GameObject gridGo = new GameObject("CardsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGo.transform.SetParent(modal, false);
        RectTransform gridRt = gridGo.GetComponent<RectTransform>();
        MenuTheme.Stretch(gridRt, new Vector2(24f, 20f), new Vector2(-24f, -54f));
        GridLayoutGroup grid = gridGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(440f, 196f);
        grid.spacing = new Vector2(20f, 18f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.MiddleCenter;

        RefreshHomeSectorUpgradesModal(modal, iconSprite);
    }

    private void RefreshHomeSectorUpgradesModal(Transform modal, Sprite sprite)
    {
        Transform grid = modal != null ? modal.Find("CardsGrid") : null;
        if (grid == null) return;
        MenuTheme.ClearChildren(grid);

        Sprite sq = sprite != null ? sprite : MenuTheme.GetOrCreateSquareSprite();
        bool isRu = GameSettingsService.IsRussian;
        int scrap = encounterFlowController != null && encounterFlowController.RunManager != null && encounterFlowController.RunManager.Resources != null
            ? encounterFlowController.RunManager.Resources.Scrap
            : 0;

        Color[] accentPalette = new Color[]
        {
            new Color(0.26f, 0.78f, 1f, 1f),   // Station
            new Color(1f, 0.80f, 0.28f, 1f),   // Dock / Drones
            new Color(1f, 0.42f, 0.28f, 1f),   // Armory
            new Color(0.32f, 0.92f, 0.68f, 1f) // Reactor
        };
        string[] tagBadges = new string[] { "ST", "DK", "WP", "RC" };

        for (int i = 0; i < 4; i++)
        {
            HomeSectorUpgradeService.UpgradeType upgType = (HomeSectorUpgradeService.UpgradeType)i;
            int lvl = HomeSectorUpgradeService.GetLevel(upgType);
            int cost = HomeSectorUpgradeService.GetNextCost(upgType);
            bool isMax = lvl >= HomeSectorUpgradeService.MaxLevel;
            Color cardAccent = accentPalette[i % accentPalette.Length];

            RectTransform card = MenuTheme.CreateFrame(grid, "Card_" + upgType, MenuTheme.StatsFrameBg, isMax ? MenuTheme.GoldAccentColor : MenuTheme.PrimaryFrameOutline, sq);

            // Badge icon
            RectTransform badge = MenuTheme.CreateFrame(card, "Badge", new Color(cardAccent.r * 0.2f, cardAccent.g * 0.2f, cardAccent.b * 0.2f, 0.95f), cardAccent, sq);
            MenuTheme.SetAnchoredRect(badge, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -52f), new Vector2(52f, -14f));
            TMP_Text badgeTxt = MenuTheme.CreateText("Tag", badge, tagBadges[i], 14, FontStyles.Bold, cardAccent);
            badgeTxt.alignment = TextAlignmentOptions.Center;
            MenuTheme.Stretch(badgeTxt.rectTransform, Vector2.zero, Vector2.zero);

            TMP_Text title = MenuTheme.CreateText("Title", card, $"{HomeSectorUpgradeService.GetTitle(upgType, isRu)}  [{lvl}/{HomeSectorUpgradeService.MaxLevel}]", 15, FontStyles.Bold, cardAccent);
            MenuTheme.SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(64f, -36f), new Vector2(-14f, -12f));

            // 5-pip level progress bar
            for (int p = 0; p < HomeSectorUpgradeService.MaxLevel; p++)
            {
                GameObject pipGo = new GameObject("Pip_" + p, typeof(RectTransform), typeof(Image));
                pipGo.transform.SetParent(card, false);
                Image pipImg = pipGo.GetComponent<Image>();
                pipImg.sprite = sq;
                pipImg.color = p < lvl ? cardAccent : new Color(0.14f, 0.20f, 0.28f, 0.85f);
                RectTransform pipRt = pipImg.rectTransform;
                pipRt.anchorMin = new Vector2(0f, 1f);
                pipRt.anchorMax = new Vector2(0f, 1f);
                pipRt.pivot = new Vector2(0f, 1f);
                pipRt.sizeDelta = new Vector2(36f, 6f);
                pipRt.anchoredPosition = new Vector2(64f + p * 42f, -42f);
            }

            TMP_Text bonus = MenuTheme.CreateText("Bonus", card, HomeSectorUpgradeService.GetBonusSummary(upgType, isRu), 13, FontStyles.Normal, new Color(0.86f, 0.93f, 1f));
            bonus.alignment = TextAlignmentOptions.TopLeft;
            bonus.textWrappingMode = TextWrappingModes.Normal;
            MenuTheme.SetAnchoredRect(bonus.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(14f, 62f), new Vector2(-14f, -64f));

            string btnText = isMax
                ? (isRu ? "МАКСИМАЛЬНЫЙ УРОВЕНЬ" : "MAX LEVEL")
                : (isRu ? $"УЛУЧШИТЬ  ({cost} Лом)" : $"UPGRADE  ({cost} Scrap)");
            UiButtonView buyBtn = MenuTheme.CreateButton(card, "UpgradeBtn", btnText, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(380f, 38f), sq, false, 13);
            Button rawBtn = buyBtn != null && buyBtn.Rect != null ? buyBtn.Rect.GetComponent<Button>() : null;
            if (rawBtn != null)
            {
                rawBtn.interactable = !isMax && scrap >= cost;
                MenuTheme.RebindClick(buyBtn, () =>
                {
                    var res = encounterFlowController?.RunManager?.Resources;
                    if (res == null || isMax || res.Scrap < cost) return;
                    if (res.SpendScrap(cost))
                    {
                        int dummy = cost;
                        HomeSectorUpgradeService.TryUpgrade(upgType, ref dummy);
                        UpdateAlliedBaseInteractionMenuInfoText();
                        RefreshHomeSectorUpgradesModal(modal, sq);
                    }
                });
            }
        }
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
