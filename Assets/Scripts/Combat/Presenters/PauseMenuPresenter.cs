using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Единое меню паузы в стиле EquipmentMenu со встроенной панелью настроек
/// (без перехода в стартовое меню). Использует стандартные Unity Button.onClick.
/// </summary>
[DisallowMultipleComponent]
public sealed class PauseMenuPresenter : MonoBehaviour
{
    [Header("Пауза")]
    [Tooltip("Корневой объект меню паузы. Если не назначен, presenter создаст runtime-меню.")]
    [SerializeField] private GameObject pauseMenuObject;
    [Tooltip("Кнопка HUD для открытия паузы во время боя.")]
    [SerializeField] private RectTransform pauseHudButtonRect;

    private readonly SettingsPanelView settingsView = new SettingsPanelView();

    private GameObject mainPageObject;
    private GameObject settingsPageObject;
    private RectTransform panelRect;

    private UiButtonView pauseHudButtonView;
    private UiButtonView pauseResumeButtonView;
    private UiButtonView pauseEquipmentButtonView;
    private UiButtonView pauseSettingsButtonView;
    private UiButtonView pauseMenuButtonView;
    private UiButtonView pauseExitButtonView;

    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text actionsHeaderText;
    private TMP_Text statusHeaderText;
    private TMP_Text statusSummaryText;
    private TMP_Text controlsSummaryText;

    private Func<string, string> localize;
    private Sprite squareSprite;
    private string cachedShipSummary = string.Empty;
    private string cachedSectorSummary = string.Empty;

    public Action OnPauseRequested;
    public Action OnResume;
    public Action OnOpenEquipment;
    public Action OnOpenSettings;
    public Action OnReturnToMenuRequested;
    public Action OnExitRequested;
    public Action<int> OnLanguageToggleRequested;
    public Action<int> OnFpsToggleRequested;
    public Action<int> OnMasterVolumeStepRequested;
    public Action<float> OnMasterVolumeChangedRequested;
    public Action<int> OnControlModeToggleRequested;

    public bool IsMenuVisible => pauseMenuObject != null && pauseMenuObject.activeSelf;
    public bool IsSettingsVisible => IsMenuVisible && settingsPageObject != null && settingsPageObject.activeSelf;

    public void Initialize(Func<string, string> localizeCallback)
    {
        localize = localizeCallback;
        WireSettingsView();
    }

    public void Bind(Transform uiRoot)
    {
        squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        WireSettingsView();

        Transform hudBtn = MenuTheme.FindUiPanel(uiRoot, "PauseButton");
        if (hudBtn != null)
        {
            pauseHudButtonView = MenuTheme.BindButton(hudBtn, "PauseButton", () => OnPauseRequested?.Invoke());
            pauseHudButtonRect = pauseHudButtonView.Rect;
            StylePauseHudButton();
        }

        Transform root = MenuTheme.FindUiPanel(uiRoot, "PauseMenu");
        if (root == null && pauseMenuObject != null)
        {
            root = pauseMenuObject.transform;
        }

        if (root == null)
        {
            Build(uiRoot, null, null, squareSprite);
            return;
        }

        pauseMenuObject = root.gameObject;
        Transform panel = root.Find("Panel");
        bool isUnified = panel != null &&
                         panel.Find("WindowHeader") != null &&
                         panel.Find("PauseMainPage/ActionsFrame/HeaderStrip") != null &&
                         panel.Find("PauseSettingsPage/SettingsBox/AudioLangFrame/HeaderStrip") != null;

        if (!isUnified)
        {
            RebuildInsideRoot(root);
        }
        else
        {
            BindUnifiedHierarchy(panel);
        }

        Hide();
    }

    internal void Build(Transform parent, ISpaceCombatUiFactory uiFactory, Font uiFont, Sprite squareSprite)
    {
        if (parent == null)
        {
            return;
        }

        this.squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        WireSettingsView();

        if (pauseHudButtonView == null)
        {
            pauseHudButtonView = MenuTheme.CreateButton(
                parent,
                "PauseButton",
                Localize("menu_short"),
                new Vector2(0f, 1f),
                new Vector2(272f, -30f),
                new Vector2(88f, 36f),
                this.squareSprite,
                false,
                14);
            MenuTheme.RebindClick(pauseHudButtonView, () => OnPauseRequested?.Invoke());
            pauseHudButtonRect = pauseHudButtonView.Rect;
            StylePauseHudButton();
        }

        if (pauseMenuObject != null)
        {
            return;
        }

        pauseMenuObject = new GameObject("PauseMenu", typeof(RectTransform));
        pauseMenuObject.transform.SetParent(parent, false);
        MenuTheme.Stretch(pauseMenuObject);

        RebuildInsideRoot(pauseMenuObject.transform);
        Hide();
    }

    public void RefreshLocalizedTexts()
    {
        if (pauseHudButtonView != null && pauseHudButtonView.Label != null)
        {
            pauseHudButtonView.Label.text = Localize("menu_short");
        }

        if (titleText != null) titleText.text = Localize("pause_title");
        if (subtitleText != null) subtitleText.text = Localize("pause_subtitle");
        if (actionsHeaderText != null) actionsHeaderText.text = Localize("menu_short");
        if (statusHeaderText != null) statusHeaderText.text = Localize("main_controls_title");

        if (pauseResumeButtonView != null && pauseResumeButtonView.Label != null) pauseResumeButtonView.Label.text = Localize("menu_continue");
        if (pauseEquipmentButtonView != null && pauseEquipmentButtonView.Label != null) pauseEquipmentButtonView.Label.text = Localize("pause_equipment");
        if (pauseSettingsButtonView != null && pauseSettingsButtonView.Label != null) pauseSettingsButtonView.Label.text = Localize("menu_settings");
        if (pauseMenuButtonView != null && pauseMenuButtonView.Label != null) pauseMenuButtonView.Label.text = Localize("pause_to_menu");
        if (pauseExitButtonView != null && pauseExitButtonView.Label != null) pauseExitButtonView.Label.text = Localize("menu_exit");

        RefreshStatusSummaryText();
    }

    public void RefreshSettings(bool isRussian, int selectedFpsIndex, int masterVolumePercent, ControlSchemeMode controlMode)
    {
        settingsView.Refresh(isRussian, selectedFpsIndex, masterVolumePercent, controlMode);
    }

    public void UpdateRunSummary(string shipName, string sectorInfo)
    {
        cachedShipSummary = shipName ?? string.Empty;
        cachedSectorSummary = sectorInfo ?? string.Empty;
        RefreshStatusSummaryText();
    }

    public void Show()
    {
        if (pauseMenuObject != null)
        {
            pauseMenuObject.SetActive(true);
            MenuTheme.BringToFront(pauseMenuObject.transform);
        }

        OpenMainPage();
    }

    public void Hide()
    {
        if (pauseMenuObject != null)
        {
            pauseMenuObject.SetActive(false);
        }
    }

    public void OpenMainPage()
    {
        if (mainPageObject != null) mainPageObject.SetActive(true);
        if (settingsPageObject != null) settingsPageObject.SetActive(false);
    }

    public void OpenSettingsPage()
    {
        if (mainPageObject != null) mainPageObject.SetActive(false);
        if (settingsPageObject != null) settingsPageObject.SetActive(true);
    }

    public void SetHudButtonVisible(bool visible)
    {
        if (pauseHudButtonView != null && pauseHudButtonView.Rect != null)
        {
            pauseHudButtonView.Rect.gameObject.SetActive(visible);
        }
    }

    public bool IsHudButtonClicked(Vector2 screenPosition)
    {
        return pauseHudButtonView != null &&
               pauseHudButtonView.Rect != null &&
               pauseHudButtonView.Rect.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint(pauseHudButtonView.Rect, screenPosition, null);
    }

    public bool IsPointerOverPauseUi(Vector2 screenPosition)
    {
        if (IsHudButtonClicked(screenPosition))
        {
            return true;
        }

        return pauseMenuObject != null &&
               pauseMenuObject.activeSelf &&
               RectTransformUtility.RectangleContainsScreenPoint(pauseMenuObject.GetComponent<RectTransform>(), screenPosition, null);
    }

    private void WireSettingsView()
    {
        settingsView.SetLocalizer(Localize, GameSettingsService.FpsOptions);
        settingsView.OnLanguageRequested = idx => OnLanguageToggleRequested?.Invoke(idx);
        settingsView.OnFpsRequested = idx => OnFpsToggleRequested?.Invoke(idx);
        settingsView.OnVolumeStepRequested = step => OnMasterVolumeStepRequested?.Invoke(step);
        settingsView.OnVolumeChangedRequested = vol => OnMasterVolumeChangedRequested?.Invoke(vol);
        settingsView.OnControlModeRequested = mode => OnControlModeToggleRequested?.Invoke(mode);
        settingsView.OnBackRequested = OpenMainPage;
    }

    private void BindUnifiedHierarchy(Transform panel)
    {
        panelRect = panel as RectTransform;
        Transform main = panel.Find("PauseMainPage");
        Transform settings = panel.Find("PauseSettingsPage");
        mainPageObject = main != null ? main.gameObject : null;
        settingsPageObject = settings != null ? settings.gameObject : null;

        titleText = FindText(main, "Title");
        subtitleText = FindText(main, "Subtitle");

        Transform actionsFrame = main != null ? main.Find("ActionsFrame") : null;
        actionsHeaderText = FindText(actionsFrame, "Label");
        pauseResumeButtonView = MenuTheme.BindButton(actionsFrame != null ? actionsFrame.Find("pause_resume") : null, "pause_resume", () => OnResume?.Invoke());
        pauseEquipmentButtonView = MenuTheme.BindButton(actionsFrame != null ? actionsFrame.Find("pause_equipment") : null, "pause_equipment", () => OnOpenEquipment?.Invoke());
        pauseSettingsButtonView = MenuTheme.BindButton(actionsFrame != null ? actionsFrame.Find("pause_settings") : null, "pause_settings", HandleSettingsClicked);
        pauseMenuButtonView = MenuTheme.BindButton(actionsFrame != null ? actionsFrame.Find("pause_menu") : null, "pause_menu", () => OnReturnToMenuRequested?.Invoke());
        pauseExitButtonView = MenuTheme.BindButton(actionsFrame != null ? actionsFrame.Find("pause_exit") : null, "pause_exit", () => OnExitRequested?.Invoke());

        Transform statusFrame = main != null ? main.Find("StatusFrame") : null;
        statusHeaderText = FindText(statusFrame, "Label");
        statusSummaryText = FindText(statusFrame, "Summary");
        controlsSummaryText = FindText(statusFrame, "Controls");

        if (!settingsView.Bind(settings) && settings != null)
        {
            MenuTheme.ClearChildren(settings);
            settingsView.Build(settings, squareSprite);
        }
    }

    private void RebuildInsideRoot(Transform root)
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
        panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(960f, 580f);
        panelRect.anchoredPosition = Vector2.zero;
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.WindowOutline, 1.8f);
        MenuTheme.CreateWindowHeaderBar(panel.transform, "WindowHeader", MenuTheme.AccentFrameOutline, sprite);

        mainPageObject = new GameObject("PauseMainPage", typeof(RectTransform));
        mainPageObject.transform.SetParent(panel.transform, false);
        MenuTheme.Stretch(mainPageObject);

        settingsPageObject = new GameObject("PauseSettingsPage", typeof(RectTransform));
        settingsPageObject.transform.SetParent(panel.transform, false);
        MenuTheme.Stretch(settingsPageObject);

        BuildMainPage(mainPageObject.transform, sprite);
        settingsView.Build(settingsPageObject.transform, sprite);
        MenuTheme.AttachPanelAnimation(panel.gameObject);
        OpenMainPage();
    }

    private void BuildMainPage(Transform parent, Sprite sprite)
    {
        titleText = MenuTheme.CreateText("Title", parent, Localize("pause_title"), 32, FontStyles.Bold, MenuTheme.TitleColor);
        titleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -18f), new Vector2(-24f, -56f));

        subtitleText = MenuTheme.CreateText("Subtitle", parent, Localize("pause_subtitle"), 15, FontStyles.Normal, MenuTheme.SubtitleColor);
        subtitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(subtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -58f), new Vector2(-24f, -84f));

        // Левая секция: действия
        RectTransform actionsFrame = MenuTheme.CreateFrame(parent, "ActionsFrame", MenuTheme.PrimaryFrameBg, MenuTheme.PrimaryFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(actionsFrame, new Vector2(0f, 0f), new Vector2(0.44f, 1f), new Vector2(24f, 24f), new Vector2(-10f, -96f));
        actionsHeaderText = MenuTheme.CreateFrameHeader(actionsFrame, Localize("menu_short"), MenuTheme.PrimaryFrameOutline);

        pauseResumeButtonView = MenuTheme.CreateButton(actionsFrame, "pause_resume", Localize("menu_continue"), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(290f, 50f), sprite, false, 18);
        MenuTheme.RebindClick(pauseResumeButtonView, () => OnResume?.Invoke());

        pauseEquipmentButtonView = MenuTheme.CreateButton(actionsFrame, "pause_equipment", Localize("pause_equipment"), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(290f, 50f), sprite, false, 18);
        MenuTheme.RebindClick(pauseEquipmentButtonView, () => OnOpenEquipment?.Invoke());

        pauseSettingsButtonView = MenuTheme.CreateButton(actionsFrame, "pause_settings", Localize("menu_settings"), new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(290f, 50f), sprite, false, 18);
        MenuTheme.RebindClick(pauseSettingsButtonView, HandleSettingsClicked);

        pauseMenuButtonView = MenuTheme.CreateButton(actionsFrame, "pause_menu", Localize("pause_to_menu"), new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(290f, 50f), sprite, false, 18);
        MenuTheme.RebindClick(pauseMenuButtonView, () => OnReturnToMenuRequested?.Invoke());

        pauseExitButtonView = MenuTheme.CreateButton(actionsFrame, "pause_exit", Localize("menu_exit"), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(290f, 48f), sprite, true, 18);
        MenuTheme.RebindClick(pauseExitButtonView, () => OnExitRequested?.Invoke());

        // Правая секция: статус боя и памятка управления
        RectTransform statusFrame = MenuTheme.CreateFrame(parent, "StatusFrame", MenuTheme.StatsFrameBg, MenuTheme.StatsFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(statusFrame, new Vector2(0.44f, 0f), new Vector2(1f, 1f), new Vector2(10f, 24f), new Vector2(-24f, -96f));
        statusHeaderText = MenuTheme.CreateFrameHeader(statusFrame, Localize("main_controls_title"), MenuTheme.SubtitleColor);

        statusSummaryText = MenuTheme.CreateText("Summary", statusFrame, string.Empty, 16, FontStyles.Bold, MenuTheme.GoldAccentColor);
        statusSummaryText.alignment = TextAlignmentOptions.TopLeft;
        statusSummaryText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(statusSummaryText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -44f), new Vector2(-16f, -120f));

        controlsSummaryText = MenuTheme.CreateText("Controls", statusFrame, Localize("controls_summary"), 15, FontStyles.Normal, MenuTheme.BodyTextColor);
        controlsSummaryText.alignment = TextAlignmentOptions.TopLeft;
        controlsSummaryText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(controlsSummaryText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -128f));
    }

    private void HandleSettingsClicked()
    {
        OpenSettingsPage();
        OnOpenSettings?.Invoke();
    }

    private void RefreshStatusSummaryText()
    {
        if (statusSummaryText != null)
        {
            if (string.IsNullOrWhiteSpace(cachedShipSummary) && string.IsNullOrWhiteSpace(cachedSectorSummary))
            {
                statusSummaryText.text = string.Empty;
            }
            else if (string.IsNullOrWhiteSpace(cachedSectorSummary))
            {
                statusSummaryText.text = cachedShipSummary;
            }
            else
            {
                statusSummaryText.text = cachedShipSummary + "\n" + cachedSectorSummary;
            }
        }

        if (controlsSummaryText != null)
        {
            controlsSummaryText.text = Localize("controls_summary");
        }
    }

    private void StylePauseHudButton()
    {
        if (pauseHudButtonView == null)
        {
            return;
        }

        if (pauseHudButtonView.Background != null)
        {
            pauseHudButtonView.Background.color = MenuTheme.PrimaryFrameBg;
            MenuTheme.EnsureOutline(pauseHudButtonView.Background.gameObject, MenuTheme.PrimaryFrameOutline, 1.4f);
        }

        if (pauseHudButtonView.Label != null)
        {
            pauseHudButtonView.Label.fontSize = 14f;
        }
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }

    private static TMP_Text FindText(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

}
