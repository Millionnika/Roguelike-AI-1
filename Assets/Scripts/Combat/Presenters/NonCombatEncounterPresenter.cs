using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class NonCombatEncounterPresenter : MonoBehaviour
{
    [Header("Небоевая локация")]
    [Tooltip("Корневой объект панели небоевой локации. Включается при показе заглушки и выключается после завершения действия.")]
    [SerializeField] private GameObject panelObject;
    [Tooltip("Заголовок панели. Показывает название локации и ее тип.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Основной текст панели. Показывает описание EncounterSO и временный эффект действия.")]
    [SerializeField] private TMP_Text bodyText;
    [Tooltip("Кнопка основного действия: ремонт, отдых, сбор ресурсов или продолжение.")]
    [SerializeField] private Button actionButton;
    [Tooltip("Текст на кнопке основного действия.")]
    [SerializeField] private TMP_Text actionButtonText;

    private RectTransform windowPanel;
    private Image windowHeaderBar;
    private UIRectBorder windowBorder;
    private TMP_Text nodeBadgeText;
    private TMP_Text subtitleText;
    private Action onAction;
    private bool builtModernUi;

    public bool HasPanel => panelObject != null;
    public bool IsVisible => panelObject != null && panelObject.activeSelf;

    public void Configure(GameObject panel, TMP_Text title, TMP_Text body, Button button, TMP_Text buttonText)
    {
        panelObject = panel;
        titleText = title;
        bodyText = body;
        actionButton = button;
        actionButtonText = buttonText;

        if (panelObject != null) EnsureModernUi(panelObject.transform);
        Hide();
    }

    public void BindOrUpgrade(Transform uiRoot)
    {
        if (panelObject == null && uiRoot != null)
        {
            Transform found = uiRoot.Find("NonCombatEncounterPanel");
            if (found != null) panelObject = found.gameObject;
        }

        if (panelObject != null)
        {
            bool wasActive = panelObject.activeSelf;
            EnsureModernUi(panelObject.transform);
            panelObject.SetActive(wasActive);
        }
    }

    public void Show(EncounterSO encounter, string description, Action actionCallback)
    {
        onAction = actionCallback;

        if (panelObject != null) EnsureModernUi(panelObject.transform);

        bool isRu = GameSettingsService.IsRussian;
        LocationNodeType nodeType = encounter != null ? encounter.nodeType : LocationNodeType.Event;
        string encounterName = encounter != null && !string.IsNullOrWhiteSpace(encounter.displayName)
            ? encounter.displayName
            : encounter != null ? encounter.name : (isRu ? "СЕКТОР" : "SECTOR");

        ResolveVisuals(nodeType, isRu, out Color accentColor, out string badgeLabel);

        if (windowBorder != null) windowBorder.color = accentColor;
        if (windowHeaderBar != null) windowHeaderBar.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.14f);
        if (nodeBadgeText != null)
        {
            nodeBadgeText.text = badgeLabel;
            nodeBadgeText.color = accentColor;
        }
        if (titleText != null) titleText.text = encounterName;
        if (subtitleText != null) subtitleText.text = isRu ? "СОБЫТИЕ СЕКТОРА" : "SECTOR ENCOUNTER";
        if (bodyText != null)
        {
            bodyText.text = !string.IsNullOrWhiteSpace(description)
                ? description
                : (isRu ? "Системы корабля готовы к взаимодействию с узлом." : "Ship systems ready for sector interaction.");
        }
        if (actionButtonText != null)
        {
            actionButtonText.text = encounter != null ? GetActionText(encounter.nodeType, isRu) : (isRu ? "ПРОДОЛЖИТЬ" : "CONTINUE");
        }
        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(InvokeAction);
            actionButton.interactable = true;
        }

        if (panelObject != null)
        {
            panelObject.SetActive(true);
            MenuTheme.BringToFront(panelObject.transform);
            MenuPanelAnimator animator = windowPanel != null ? windowPanel.GetComponent<MenuPanelAnimator>() : null;
            if (animator != null) animator.PlayShow();
        }
    }

    public void Hide()
    {
        if (actionButton != null) actionButton.onClick.RemoveAllListeners();

        onAction = null;
        if (panelObject != null) panelObject.SetActive(false);
    }

    public bool TryActivateAt(Vector2 screenPosition)
    {
        RectTransform rect = actionButton != null ? actionButton.GetComponent<RectTransform>() : null;
        if (rect == null || !rect.gameObject.activeSelf) return false;
        if (!RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, null)) return false;

        InvokeAction();
        return true;
    }

    public void InvokeAction()
    {
        onAction?.Invoke();
    }

    private void EnsureModernUi(Transform rootTransform)
    {
        if (rootTransform == null) return;
        if (builtModernUi && rootTransform.Find("Panel/WindowHeader") != null && rootTransform.Find("Panel/ActionButton") != null) return;

        MenuTheme.Stretch(rootTransform.gameObject);

        Image backdrop = MenuTheme.GetOrAddComponent<Image>(rootTransform.gameObject);
        backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);
        backdrop.raycastTarget = true;

        MenuTheme.ClearChildren(rootTransform);

        windowPanel = MenuTheme.CreateFrame(rootTransform, "Panel", MenuTheme.WindowBg, MenuTheme.StatsFrameOutline);
        windowPanel.anchorMin = new Vector2(0.5f, 0.5f);
        windowPanel.anchorMax = new Vector2(0.5f, 0.5f);
        windowPanel.pivot = new Vector2(0.5f, 0.5f);
        windowPanel.sizeDelta = new Vector2(700f, 380f);
        windowPanel.anchoredPosition = Vector2.zero;
        windowBorder = MenuTheme.EnsureBorder(windowPanel.gameObject, MenuTheme.StatsFrameOutline, 1.8f);

        windowHeaderBar = MenuTheme.CreateModalHeader(
            windowPanel,
            out titleText,
            out subtitleText,
            "СОБЫТИЕ СЕКТОРА",
            "НЕБОЕВОЙ УЗЕЛ",
            MenuTheme.StatsFrameOutline);

        nodeBadgeText = MenuTheme.CreateText("NodeBadge", windowPanel, "[EVENT]", 13, FontStyles.Bold, MenuTheme.StatsFrameOutline);
        nodeBadgeText.alignment = TextAlignmentOptions.MidlineRight;
        MenuTheme.SetAnchoredRect(nodeBadgeText.rectTransform, new Vector2(0.6f, 1f), new Vector2(1f, 1f), new Vector2(8f, -14f), new Vector2(-24f, -44f));

        RectTransform bodyFrame = MenuTheme.CreateFrame(windowPanel, "BodyFrame", MenuTheme.PrimaryFrameBg, MenuTheme.PrimaryFrameOutline);
        MenuTheme.SetAnchoredRect(bodyFrame, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 92f), new Vector2(-28f, -94f));

        bodyText = MenuTheme.CreateText("Body", bodyFrame, string.Empty, 15, FontStyles.Normal, MenuTheme.BodyTextColor);
        bodyText.alignment = TextAlignmentOptions.Center;
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.Stretch(bodyText.rectTransform, new Vector2(24f, 18f), new Vector2(-24f, -18f));

        UiButtonView buttonView = MenuTheme.CreateButton(
            windowPanel,
            "ActionButton",
            "ПРОДОЛЖИТЬ",
            new Vector2(0.5f, 0f),
            new Vector2(0f, 44f),
            new Vector2(280f, 50f),
            null,
            false,
            15);
        actionButton = buttonView.Rect.GetComponent<Button>();
        actionButtonText = buttonView.Label;

        MenuTheme.AttachPanelAnimation(windowPanel.gameObject);
        builtModernUi = true;
    }

    private static void ResolveVisuals(LocationNodeType nodeType, bool isRu, out Color accentColor, out string badge)
    {
        switch (nodeType)
        {
            case LocationNodeType.Repair:
                accentColor = MenuTheme.StatsFrameOutline;
                badge = isRu ? "[РЕМОНТ]" : "[REPAIR]";
                break;
            case LocationNodeType.Rest:
                accentColor = MenuTheme.AccentFrameOutline;
                badge = isRu ? "[ОТДЫХ]" : "[REST]";
                break;
            case LocationNodeType.Resource:
                accentColor = MenuTheme.HeroFrameOutline;
                badge = isRu ? "[РЕСУРСЫ]" : "[RESOURCES]";
                break;
            case LocationNodeType.Shop:
                accentColor = MenuTheme.HeroFrameOutline;
                badge = isRu ? "[МАГАЗИН]" : "[SHOP]";
                break;
            default:
                accentColor = MenuTheme.AccentFrameOutline;
                badge = isRu ? "[СОБЫТИЕ]" : "[EVENT]";
                break;
        }
    }

    private static string GetActionText(LocationNodeType nodeType, bool isRu)
    {
        if (isRu)
        {
            switch (nodeType)
            {
                case LocationNodeType.Repair: return "ВЫПОЛНИТЬ РЕМОНТ";
                case LocationNodeType.Rest: return "ОТДОХНУТЬ";
                case LocationNodeType.Resource: return "СОБРАТЬ РЕСУРСЫ";
                case LocationNodeType.Shop:
                case LocationNodeType.Event:
                default: return "ПРОДОЛЖИТЬ";
            }
        }

        switch (nodeType)
        {
            case LocationNodeType.Repair: return "REPAIR HULL";
            case LocationNodeType.Rest: return "REST & RECOVER";
            case LocationNodeType.Resource: return "COLLECT SALVAGE";
            case LocationNodeType.Shop:
            case LocationNodeType.Event:
            default: return "CONTINUE";
        }
    }
}
