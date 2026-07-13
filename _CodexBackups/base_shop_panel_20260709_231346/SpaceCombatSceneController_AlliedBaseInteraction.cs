using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public partial class SpaceCombatSceneController
{
    private const float AlliedBaseTradePanelWidth = 760f;
    private const float AlliedBaseTradePanelHeight = 520f;
    private const float AlliedBaseTradeButtonWidth = 124f;
    private const float AlliedBaseTradeButtonHeight = 34f;
    private const float AlliedBaseTradeListSide = 18f;
    private const float AlliedBaseTradeListBottom = 18f;
    private const float AlliedBaseTradeRowHeight = 44f;
    private const float AlliedBaseTradeRowSpacing = 8f;
    private const float AlliedBaseTradeRowInset = 14f;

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
            CreateAlliedBaseInteractionMenu(uiRoot);
            return;
        }

        alliedBaseInteractionMenuObject = existing.gameObject;
        alliedBaseInteractionMenuRect = existing as RectTransform;
        if (alliedBaseInteractionMenuRect == null)
        {
            alliedBaseInteractionMenuObject = null;
            return;
        }

        alliedBaseInteractionMenuRect.anchorMin = Vector2.zero;
        alliedBaseInteractionMenuRect.anchorMax = Vector2.one;
        alliedBaseInteractionMenuRect.offsetMin = Vector2.zero;
        alliedBaseInteractionMenuRect.offsetMax = Vector2.zero;

        alliedBaseInteractionMenuDimmer = FindImage(existing, "Dimmer");
        if (alliedBaseInteractionMenuDimmer == null)
        {
            alliedBaseInteractionMenuDimmer = CreateImage("Dimmer", existing, new Color(0f, 0f, 0f, 0.58f));
            StretchToParent(alliedBaseInteractionMenuDimmer.rectTransform);
        }
        else
        {
            StretchToParent(alliedBaseInteractionMenuDimmer.rectTransform);
        }

        Button dimmerButton = alliedBaseInteractionMenuDimmer.gameObject.GetComponent<Button>();
        if (dimmerButton == null)
        {
            dimmerButton = alliedBaseInteractionMenuDimmer.gameObject.AddComponent<Button>();
        }
        dimmerButton.transition = Selectable.Transition.None;
        dimmerButton.targetGraphic = alliedBaseInteractionMenuDimmer;
        dimmerButton.onClick.RemoveAllListeners();
        dimmerButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);

        alliedBaseInteractionMenuPanel = FindImage(existing, "Panel");
        if (alliedBaseInteractionMenuPanel == null)
        {
            alliedBaseInteractionMenuPanel = CreateImage("Panel", existing, new Color(0.04f, 0.08f, 0.12f, 0.98f));
        }

        RectTransform panelRect = alliedBaseInteractionMenuPanel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(AlliedBaseTradePanelWidth, AlliedBaseTradePanelHeight);
        panelRect.anchoredPosition = Vector2.zero;
        AddOutline(alliedBaseInteractionMenuPanel.gameObject, new Color(0.22f, 0.42f, 0.58f, 1f));

        alliedBaseInteractionMenuTitleText = FindText(existing, "Panel/Title");
        if (alliedBaseInteractionMenuTitleText == null)
        {
            alliedBaseInteractionMenuTitleText = CreateText("Title", alliedBaseInteractionMenuPanel.transform, "БАЗА", 28, FontStyle.Bold, Color.white);
        }
        alliedBaseInteractionMenuTitleText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(
            alliedBaseInteractionMenuTitleText.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(24f, -22f),
            new Vector2(-24f, -56f));

        alliedBaseInteractionCloseButton = FindButton(existing, "Panel/CloseButton");
        if (alliedBaseInteractionCloseButton == null)
        {
            UiButtonView closeButtonView = CreateMenuButton(
                alliedBaseInteractionMenuPanel.transform,
                "CloseButton",
                new Vector2(1f, 1f),
                new Vector2(-56f, -40f),
                new Vector2(86f, 34f));
            alliedBaseInteractionCloseButton = closeButtonView.Rect.GetComponent<Button>();
            if (closeButtonView.Label != null)
            {
                closeButtonView.Label.text = "X";
                closeButtonView.Label.fontSize = 18f;
            }
        }

        if (alliedBaseInteractionCloseButton != null)
        {
            alliedBaseInteractionCloseButton.onClick.RemoveAllListeners();
            alliedBaseInteractionCloseButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);
        }

        alliedBaseInteractionBuyButton = FindButton(existing, "Panel/BuyButton");
        if (alliedBaseInteractionBuyButton == null)
        {
            UiButtonView buyButtonView = CreateMenuButton(
                alliedBaseInteractionMenuPanel.transform,
                "BuyButton",
                new Vector2(0f, 1f),
                new Vector2(38f, -42f),
                new Vector2(AlliedBaseTradeButtonWidth, AlliedBaseTradeButtonHeight));
            alliedBaseInteractionBuyButton = buyButtonView.Rect.GetComponent<Button>();
            if (buyButtonView.Label != null)
            {
                buyButtonView.Label.text = "КУПИТЬ";
                buyButtonView.Label.fontSize = 16f;
            }
        }

        if (alliedBaseInteractionBuyButton != null)
        {
            alliedBaseInteractionBuyButton.onClick.RemoveAllListeners();
            alliedBaseInteractionBuyButton.onClick.AddListener(() => SetAlliedBaseInteractionBuyMode(true));
        }

        alliedBaseInteractionSellButton = FindButton(existing, "Panel/SellButton");
        if (alliedBaseInteractionSellButton == null)
        {
            UiButtonView sellButtonView = CreateMenuButton(
                alliedBaseInteractionMenuPanel.transform,
                "SellButton",
                new Vector2(0f, 1f),
                new Vector2(180f, -42f),
                new Vector2(AlliedBaseTradeButtonWidth, AlliedBaseTradeButtonHeight));
            alliedBaseInteractionSellButton = sellButtonView.Rect.GetComponent<Button>();
            if (sellButtonView.Label != null)
            {
                sellButtonView.Label.text = "ПРОДАТЬ";
                sellButtonView.Label.fontSize = 16f;
            }
        }

        if (alliedBaseInteractionSellButton != null)
        {
            alliedBaseInteractionSellButton.onClick.RemoveAllListeners();
            alliedBaseInteractionSellButton.onClick.AddListener(() => SetAlliedBaseInteractionBuyMode(false));
        }

        alliedBaseInteractionMenuInfoText = FindText(existing, "Panel/InfoText");
        if (alliedBaseInteractionMenuInfoText == null)
        {
            alliedBaseInteractionMenuInfoText = CreateText("InfoText", alliedBaseInteractionMenuPanel.transform, string.Empty, 14, FontStyle.Bold, new Color(0.78f, 0.9f, 1f));
        }
        alliedBaseInteractionMenuInfoText.alignment = TextAlignmentOptions.Center;
        alliedBaseInteractionMenuInfoText.textWrappingMode = TextWrappingModes.NoWrap;
        alliedBaseInteractionMenuInfoText.overflowMode = TextOverflowModes.Ellipsis;
        SetAnchoredRect(
            alliedBaseInteractionMenuInfoText.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(28f, -86f),
            new Vector2(-28f, -116f));

        alliedBaseInteractionListViewportImage = FindImage(existing, "Panel/ListViewport");
        if (alliedBaseInteractionListViewportImage == null)
        {
            alliedBaseInteractionListViewportImage = CreateImage("ListViewport", alliedBaseInteractionMenuPanel.transform, new Color(0.02f, 0.04f, 0.06f, 0.92f));
        }
        RectTransform viewportRect = alliedBaseInteractionListViewportImage.rectTransform;
        viewportRect.anchorMin = new Vector2(0f, 0f);
        viewportRect.anchorMax = new Vector2(1f, 0f);
        viewportRect.pivot = new Vector2(0.5f, 0f);
        viewportRect.offsetMin = new Vector2(18f, 18f);
        viewportRect.offsetMax = new Vector2(-18f, 402f);
        AddOutline(alliedBaseInteractionListViewportImage.gameObject, new Color(0.22f, 0.42f, 0.58f, 1f));

        Mask mask = alliedBaseInteractionListViewportImage.gameObject.GetComponent<Mask>();
        if (mask == null)
        {
            mask = alliedBaseInteractionListViewportImage.gameObject.AddComponent<Mask>();
        }
        mask.showMaskGraphic = false;
        alliedBaseInteractionListViewportImage.raycastTarget = true;

        alliedBaseInteractionListViewport = alliedBaseInteractionListViewportImage.gameObject.GetComponent<ScrollRect>();
        if (alliedBaseInteractionListViewport == null)
        {
            alliedBaseInteractionListViewport = alliedBaseInteractionListViewportImage.gameObject.AddComponent<ScrollRect>();
        }
        alliedBaseInteractionListViewport.horizontal = false;
        alliedBaseInteractionListViewport.vertical = true;
        alliedBaseInteractionListViewport.movementType = ScrollRect.MovementType.Clamped;
        alliedBaseInteractionListViewport.scrollSensitivity = 24f;

        alliedBaseInteractionListContent = FindRect(existing, "Panel/ListViewport/Content");
        if (alliedBaseInteractionListContent == null)
        {
            alliedBaseInteractionListContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            alliedBaseInteractionListContent.SetParent(alliedBaseInteractionListViewportImage.transform, false);
        }
        alliedBaseInteractionListContent.anchorMin = new Vector2(0f, 1f);
        alliedBaseInteractionListContent.anchorMax = new Vector2(1f, 1f);
        alliedBaseInteractionListContent.pivot = new Vector2(0.5f, 1f);
        alliedBaseInteractionListContent.anchoredPosition = Vector2.zero;
        alliedBaseInteractionListContent.sizeDelta = new Vector2(0f, 0f);
        alliedBaseInteractionListViewport.viewport = viewportRect;
        alliedBaseInteractionListViewport.content = alliedBaseInteractionListContent;

        alliedBaseInteractionMenuObject.SetActive(false);
    }

    private void CreateAlliedBaseInteractionMenu(Transform uiRoot)
    {
        GameObject root = new GameObject("BaseInteractionMenu", typeof(RectTransform));
        root.transform.SetParent(uiRoot, false);
        alliedBaseInteractionMenuObject = root;
        alliedBaseInteractionMenuRect = root.GetComponent<RectTransform>();
        StretchToParent(alliedBaseInteractionMenuRect);

        alliedBaseInteractionMenuDimmer = CreateImage("Dimmer", alliedBaseInteractionMenuRect, new Color(0f, 0f, 0f, 0.58f));
        StretchToParent(alliedBaseInteractionMenuDimmer.rectTransform);
        Button dimmerButton = alliedBaseInteractionMenuDimmer.gameObject.AddComponent<Button>();
        dimmerButton.transition = Selectable.Transition.None;
        dimmerButton.targetGraphic = alliedBaseInteractionMenuDimmer;
        dimmerButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);

        alliedBaseInteractionMenuPanel = CreateImage("Panel", alliedBaseInteractionMenuRect, new Color(0.04f, 0.08f, 0.12f, 0.98f));
        RectTransform panelRect = alliedBaseInteractionMenuPanel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(AlliedBaseTradePanelWidth, AlliedBaseTradePanelHeight);
        panelRect.anchoredPosition = Vector2.zero;
        AddOutline(alliedBaseInteractionMenuPanel.gameObject, new Color(0.22f, 0.42f, 0.58f, 1f));

        alliedBaseInteractionMenuTitleText = CreateText("Title", alliedBaseInteractionMenuPanel.transform, "БАЗА", 28, FontStyle.Bold, Color.white);
        alliedBaseInteractionMenuTitleText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(
            alliedBaseInteractionMenuTitleText.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(24f, -22f),
            new Vector2(-24f, -56f));

        UiButtonView closeButtonView = CreateMenuButton(
            alliedBaseInteractionMenuPanel.transform,
            "CloseButton",
            new Vector2(1f, 1f),
            new Vector2(-56f, -40f),
            new Vector2(86f, 34f));
        alliedBaseInteractionCloseButton = closeButtonView.Rect.GetComponent<Button>();
        if (closeButtonView.Label != null)
        {
            closeButtonView.Label.text = "X";
            closeButtonView.Label.fontSize = 18f;
        }
        alliedBaseInteractionCloseButton.onClick.RemoveAllListeners();
        alliedBaseInteractionCloseButton.onClick.AddListener(CloseAlliedBaseInteractionMenu);

        UiButtonView buyButtonView = CreateMenuButton(
            alliedBaseInteractionMenuPanel.transform,
            "BuyButton",
            new Vector2(0f, 1f),
            new Vector2(38f, -42f),
            new Vector2(AlliedBaseTradeButtonWidth, AlliedBaseTradeButtonHeight));
        alliedBaseInteractionBuyButton = buyButtonView.Rect.GetComponent<Button>();
        if (buyButtonView.Label != null)
        {
            buyButtonView.Label.text = "КУПИТЬ";
            buyButtonView.Label.fontSize = 16f;
        }
        alliedBaseInteractionBuyButton.onClick.RemoveAllListeners();
        alliedBaseInteractionBuyButton.onClick.AddListener(() => SetAlliedBaseInteractionBuyMode(true));

        UiButtonView sellButtonView = CreateMenuButton(
            alliedBaseInteractionMenuPanel.transform,
            "SellButton",
            new Vector2(0f, 1f),
            new Vector2(180f, -42f),
            new Vector2(AlliedBaseTradeButtonWidth, AlliedBaseTradeButtonHeight));
        alliedBaseInteractionSellButton = sellButtonView.Rect.GetComponent<Button>();
        if (sellButtonView.Label != null)
        {
            sellButtonView.Label.text = "ПРОДАТЬ";
            sellButtonView.Label.fontSize = 16f;
        }
        alliedBaseInteractionSellButton.onClick.RemoveAllListeners();
        alliedBaseInteractionSellButton.onClick.AddListener(() => SetAlliedBaseInteractionBuyMode(false));

        alliedBaseInteractionMenuInfoText = CreateText("InfoText", alliedBaseInteractionMenuPanel.transform, string.Empty, 14, FontStyle.Bold, new Color(0.78f, 0.9f, 1f));
        alliedBaseInteractionMenuInfoText.alignment = TextAlignmentOptions.Center;
        alliedBaseInteractionMenuInfoText.textWrappingMode = TextWrappingModes.NoWrap;
        alliedBaseInteractionMenuInfoText.overflowMode = TextOverflowModes.Ellipsis;
        SetAnchoredRect(
            alliedBaseInteractionMenuInfoText.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(28f, -86f),
            new Vector2(-28f, -116f));

        alliedBaseInteractionListViewportImage = CreateImage("ListViewport", alliedBaseInteractionMenuPanel.transform, new Color(0.02f, 0.04f, 0.06f, 0.92f));
        RectTransform viewportRect = alliedBaseInteractionListViewportImage.rectTransform;
        viewportRect.anchorMin = new Vector2(0f, 0f);
        viewportRect.anchorMax = new Vector2(1f, 0f);
        viewportRect.pivot = new Vector2(0.5f, 0f);
        viewportRect.offsetMin = new Vector2(AlliedBaseTradeListSide, AlliedBaseTradeListBottom);
        viewportRect.offsetMax = new Vector2(-AlliedBaseTradeListSide, 402f);
        AddOutline(alliedBaseInteractionListViewportImage.gameObject, new Color(0.22f, 0.42f, 0.58f, 1f));

        Mask mask = alliedBaseInteractionListViewportImage.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        alliedBaseInteractionListViewportImage.raycastTarget = true;

        alliedBaseInteractionListViewport = alliedBaseInteractionListViewportImage.gameObject.AddComponent<ScrollRect>();
        alliedBaseInteractionListViewport.horizontal = false;
        alliedBaseInteractionListViewport.vertical = true;
        alliedBaseInteractionListViewport.movementType = ScrollRect.MovementType.Clamped;
        alliedBaseInteractionListViewport.scrollSensitivity = 24f;
        alliedBaseInteractionListViewport.viewport = viewportRect;

        alliedBaseInteractionListContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        alliedBaseInteractionListContent.SetParent(alliedBaseInteractionListViewportImage.transform, false);
        alliedBaseInteractionListContent.anchorMin = new Vector2(0f, 1f);
        alliedBaseInteractionListContent.anchorMax = new Vector2(1f, 1f);
        alliedBaseInteractionListContent.pivot = new Vector2(0.5f, 1f);
        alliedBaseInteractionListContent.anchoredPosition = Vector2.zero;
        alliedBaseInteractionListContent.sizeDelta = Vector2.zero;
        alliedBaseInteractionListViewport.content = alliedBaseInteractionListContent;

        alliedBaseInteractionMenuObject.SetActive(false);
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
        if (alliedBaseInteractionListViewport != null)
        {
            alliedBaseInteractionListViewport.verticalNormalizedPosition = 1f;
        }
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

        alliedBaseInteractionMenuInfoText.text = targetName + "  |  Scrap: " + scrap + "  |  " + (alliedBaseInteractionBuyMode ? "КУПИТЬ" : "ПРОДАТЬ");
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
        ClearAlliedBaseInteractionRows();

        List<TradeRowDescriptor> rows = alliedBaseInteractionBuyMode
            ? BuildAlliedBaseBuyRows()
            : BuildAlliedBaseSellRows();

        float rowStep = AlliedBaseTradeRowHeight + AlliedBaseTradeRowSpacing;
        float totalHeight = AlliedBaseTradeRowInset * 2f + Mathf.Max(1, rows.Count) * AlliedBaseTradeRowHeight + Mathf.Max(0, rows.Count - 1) * AlliedBaseTradeRowSpacing;
        if (alliedBaseInteractionListContent != null)
        {
            alliedBaseInteractionListContent.sizeDelta = new Vector2(0f, totalHeight);
        }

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

        for (int i = 0; i < rows.Count; i++)
        {
            TradeRowDescriptor descriptor = rows[i];
            UiButtonView row = CreateMenuButton(
                alliedBaseInteractionListContent != null ? alliedBaseInteractionListContent : alliedBaseInteractionMenuPanel.transform,
                "TradeRow_" + i,
                new Vector2(0.5f, 1f),
                new Vector2(0f, -AlliedBaseTradeRowInset - i * rowStep),
                new Vector2(AlliedBaseTradePanelWidth - AlliedBaseTradeListSide * 2f, AlliedBaseTradeRowHeight));

            row.Rect.anchorMin = new Vector2(0f, 1f);
            row.Rect.anchorMax = new Vector2(1f, 1f);
            row.Rect.pivot = new Vector2(0.5f, 1f);
            row.Rect.sizeDelta = new Vector2(-AlliedBaseTradeRowInset * 2f, AlliedBaseTradeRowHeight);
            row.Rect.anchoredPosition = new Vector2(0f, -AlliedBaseTradeRowInset - i * rowStep);

            if (row.Label != null)
            {
                row.Label.text = descriptor.Label;
                row.Label.fontSize = 16f;
                row.Label.textWrappingMode = TextWrappingModes.NoWrap;
                row.Label.overflowMode = TextOverflowModes.Ellipsis;
            }

            Outline outline = row.Rect.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = descriptor.OutlineColor;
            }

            if (!descriptor.Interactable)
            {
                Button button = row.Rect.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = false;
                    button.onClick.RemoveAllListeners();
                }
                if (row.Background != null)
                {
                    row.Background.color = new Color(0.07f, 0.08f, 0.1f, 0.95f);
                }
                if (row.Label != null)
                {
                    row.Label.color = new Color(0.76f, 0.82f, 0.86f, 0.8f);
                }
            }
            else
            {
                Button button = row.Rect.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = true;
                    button.onClick.RemoveAllListeners();
                    if (descriptor.OnClick != null)
                    {
                        button.onClick.AddListener(() => descriptor.OnClick.Invoke());
                    }
                }
            }

            alliedBaseInteractionRows.Add(row.Rect.gameObject);
        }

        if (alliedBaseInteractionListContent != null && rows.Count > 0)
        {
            float contentHeight = AlliedBaseTradeRowInset * 2f + rows.Count * AlliedBaseTradeRowHeight + Mathf.Max(0, rows.Count - 1) * AlliedBaseTradeRowSpacing;
            alliedBaseInteractionListContent.sizeDelta = new Vector2(0f, contentHeight);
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
            string displayName = GetModuleDisplayName(module);
            rows.Add(new TradeRowDescriptor
            {
                Label = displayName + "  - " + cost + " Scrap",
                OnClick = () => TryBuyModuleFromBase(module),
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
            string displayName = GetModuleDisplayName(module);
            rows.Add(new TradeRowDescriptor
            {
                Label = "[УСТ.] " + displayName + "  + " + refund + " Scrap",
                OnClick = () => TrySellInstalledModuleFromBase(slotIndex),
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
            string displayName = GetModuleDisplayName(module);
            rows.Add(new TradeRowDescriptor
            {
                Label = "[ИНВ.] " + displayName + "  + " + refund + " Scrap",
                OnClick = () => TrySellOwnedModuleFromBase(ownedIndex),
                OutlineColor = GetRarityColor(module.rarity),
                Interactable = true
            });
        }

        return rows;
    }

    private void ClearAlliedBaseInteractionRows()
    {
        for (int i = 0; i < alliedBaseInteractionRows.Count; i++)
        {
            GameObject row = alliedBaseInteractionRows[i];
            if (row != null)
            {
                Destroy(row);
            }
        }

        alliedBaseInteractionRows.Clear();
    }

    private bool TryBuyModuleFromBase(ModuleDataSO module)
    {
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
        public Color OutlineColor;
        public bool Interactable = true;
    }
}
