using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Общая панель настроек, встраиваемая и в главное меню, и в меню паузы.
/// Поддерживает как биндинг authored-иерархии из префаба, так и runtime-построение в стиле EquipmentMenu.
/// </summary>
internal sealed class SettingsPanelView
{
    private readonly UiButtonView[] fpsButtonViews = new UiButtonView[5];
    private readonly UiButtonView[] controlModeButtonViews = new UiButtonView[3];
    private readonly UiButtonView[] joystickSideButtonViews = new UiButtonView[2];
    private readonly UiButtonView[] vsyncButtonViews = new UiButtonView[2];
    private readonly UiButtonView[] qualityButtonViews = new UiButtonView[2];
    public static event Action OnJoystickSideChanged;
    private int[] fpsOptions = GameSettingsService.FpsOptions;
    private bool lastIsRussian = true;

    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private TMP_Text audioLangHeaderText;
    private TMP_Text controlsHeaderText;
    private TMP_Text languageLabelText;
    private TMP_Text fpsLabelText;
    private TMP_Text volumeLabelText;
    private TMP_Text volumeValueText;
    private TMP_Text vsyncLabelText;
    private TMP_Text qualityLabelText;
    private TMP_Text controlsLabelText;
    private TMP_Text controlsHintHeaderText;
    private TMP_Text controlsHintBodyText;

    private UiButtonView languageRuButton;
    private UiButtonView languageEngButton;
    private UiButtonView volumeDownButton;
    private UiButtonView volumeUpButton;
    private Slider volumeSlider;
    private UiButtonView backButton;

    private Func<string, string> localize;
    private bool suppressSliderCallback;

    public Action<int> OnLanguageRequested;
    public Action<int> OnFpsRequested;
    public Action<float> OnVolumeChangedRequested;
    public Action<int> OnVolumeStepRequested;
    public Action<int> OnControlModeRequested;
    public Action OnBackRequested;

    public void SetLocalizer(Func<string, string> localizeCallback, int[] customFpsOptions = null)
    {
        localize = localizeCallback;
        if (customFpsOptions != null && customFpsOptions.Length > 0)
        {
            fpsOptions = customFpsOptions;
        }
    }

    public bool Bind(Transform settingsRoot)
    {
        if (settingsRoot == null)
        {
            return false;
        }

        titleText = FindText(settingsRoot, "Title");
        subtitleText = FindText(settingsRoot, "Subtitle");

        Transform box = settingsRoot.Find("SettingsBox");
        if (box == null)
        {
            return false;
        }

        Transform audioFrame = box.Find("AudioLangFrame");
        Transform searchRoot = audioFrame != null ? audioFrame : box;

        languageLabelText = FindText(searchRoot, "LanguageLabel");
        languageRuButton = MenuTheme.BindButton(searchRoot.Find("lang_ru"), "lang_ru", () => OnLanguageRequested?.Invoke(0));
        languageEngButton = MenuTheme.BindButton(searchRoot.Find("lang_eng"), "lang_eng", () => OnLanguageRequested?.Invoke(1));

        fpsLabelText = FindText(searchRoot, "FpsLabel");
        for (int i = 0; i < fpsOptions.Length && i < fpsButtonViews.Length; i++)
        {
            int idx = i;
            fpsButtonViews[i] = MenuTheme.BindButton(searchRoot.Find("fps_" + fpsOptions[i]), "fps_" + fpsOptions[i], () => OnFpsRequested?.Invoke(idx));
        }

        volumeLabelText = FindText(searchRoot, "MasterVolumeLabel");
        volumeValueText = FindText(searchRoot, "MasterVolumeValue");
        volumeDownButton = MenuTheme.BindButton(searchRoot.Find("volume_down"), "volume_down", () => OnVolumeStepRequested?.Invoke(-1));
        volumeUpButton = MenuTheme.BindButton(searchRoot.Find("volume_up"), "volume_up", () => OnVolumeStepRequested?.Invoke(1));

        Transform sliderTransform = searchRoot.Find("MasterVolumeSlider");
        volumeSlider = sliderTransform != null ? sliderTransform.GetComponent<Slider>() : null;
        if (volumeSlider == null)
        {
            EnsureVolumeSlider(searchRoot);
        }
        else
        {
            WireSlider();
        }

        Transform controlsFrame = box.Find("ControlsFrame");
        Transform controlsSearch = controlsFrame != null ? controlsFrame : searchRoot;

        // If the authored prefab/scene hierarchy is missing any of the new settings controls (30 FPS, VSync, Quality),
        // return false so the caller cleanly rebuilds the Settings page with the complete layout.
        if (searchRoot.Find("fps_30") == null ||
            searchRoot.Find("vsync_0") == null ||
            searchRoot.Find("quality_0") == null ||
            controlsSearch.Find("control_mode_2") == null)
        {
            return false;
        }

        controlsLabelText = FindText(controlsSearch, "ControlsLabel");
        for (int i = 0; i < controlModeButtonViews.Length; i++)
        {
            int modeIndex = i;
            controlModeButtonViews[i] = MenuTheme.BindButton(
                controlsSearch.Find("control_mode_" + i),
                "control_mode_" + i,
                () => OnControlModeRequested?.Invoke(modeIndex));
        }

        controlsHintHeaderText = FindText(controlsSearch, "ControlsCheatTitle");
        controlsHintBodyText = FindText(controlsSearch, "ControlsCheatBody");

        backButton = MenuTheme.BindButton(settingsRoot.Find("settings_back"), "settings_back", () => OnBackRequested?.Invoke());
        return true;
    }

    public void Build(Transform settingsRoot, Sprite squareSprite = null)
    {
        if (settingsRoot == null)
        {
            return;
        }

        Sprite sprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);

        titleText = MenuTheme.CreateText("Title", settingsRoot, Localize("settings_title"), 28, FontStyles.Bold, MenuTheme.TitleColor);
        titleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -16f), new Vector2(-24f, -50f));

        subtitleText = MenuTheme.CreateText("Subtitle", settingsRoot, Localize("settings_subtitle"), 15, FontStyles.Normal, MenuTheme.SubtitleColor);
        subtitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(subtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -52f), new Vector2(-24f, -76f));

        RectTransform box = new GameObject("SettingsBox", typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(settingsRoot, false);
        MenuTheme.SetAnchoredRect(box, Vector2.zero, Vector2.one, new Vector2(22f, 82f), new Vector2(-22f, -86f));

        // Левая секция: язык, FPS и громкость (сине-бирюзовая рамка как WeaponsFrame).
        RectTransform audioLangFrame = MenuTheme.CreateFrame(box, "AudioLangFrame", MenuTheme.AccentFrameBg, MenuTheme.AccentFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(audioLangFrame, new Vector2(0f, 0f), new Vector2(0.54f, 1f), new Vector2(0f, 0f), new Vector2(-8f, 0f));
        audioLangHeaderText = MenuTheme.CreateFrameHeader(audioLangFrame, "СИСТЕМА И ЗВУК", MenuTheme.AccentFrameOutline);

        languageLabelText = MenuTheme.CreateText("LanguageLabel", audioLangFrame, string.Empty, 15, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(languageLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -36f), new Vector2(-16f, -58f));

        languageRuButton = MenuTheme.CreateButton(audioLangFrame, "lang_ru", "RU", new Vector2(0f, 1f), new Vector2(88f, -78f), new Vector2(140f, 34f), sprite, false, 15);
        MenuTheme.RebindClick(languageRuButton, () => OnLanguageRequested?.Invoke(0));
        languageEngButton = MenuTheme.CreateButton(audioLangFrame, "lang_eng", "ENG", new Vector2(0f, 1f), new Vector2(242f, -78f), new Vector2(140f, 34f), sprite, false, 15);
        MenuTheme.RebindClick(languageEngButton, () => OnLanguageRequested?.Invoke(1));

        fpsLabelText = MenuTheme.CreateText("FpsLabel", audioLangFrame, string.Empty, 15, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(fpsLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -104f), new Vector2(-16f, -126f));

        for (int i = 0; i < fpsOptions.Length && i < fpsButtonViews.Length; i++)
        {
            int idx = i;
            UiButtonView btn = MenuTheme.CreateButton(
                audioLangFrame,
                "fps_" + fpsOptions[i],
                fpsOptions[i].ToString(),
                new Vector2(0f, 1f),
                new Vector2(56f + i * 84f, -146f),
                new Vector2(78f, 34f),
                sprite,
                false,
                14);
            ConfigureAutoSizeLabel(btn, 10f, 14f);
            MenuTheme.RebindClick(btn, () => OnFpsRequested?.Invoke(idx));
            fpsButtonViews[i] = btn;
        }

        volumeLabelText = MenuTheme.CreateText("MasterVolumeLabel", audioLangFrame, string.Empty, 15, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(volumeLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -172f), new Vector2(-16f, -194f));

        volumeDownButton = MenuTheme.CreateButton(audioLangFrame, "volume_down", "-", new Vector2(0f, 1f), new Vector2(40f, -214f), new Vector2(46f, 32f), sprite, false, 18);
        MenuTheme.RebindClick(volumeDownButton, () => OnVolumeStepRequested?.Invoke(-1));

        volumeSlider = MenuTheme.CreateSlider(audioLangFrame, "MasterVolumeSlider", sprite);
        RectTransform sliderRect = volumeSlider.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0f, 1f);
        sliderRect.anchorMax = new Vector2(1f, 1f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.offsetMin = new Vector2(74f, -228f);
        sliderRect.offsetMax = new Vector2(-132f, -200f);
        WireSlider();

        volumeUpButton = MenuTheme.CreateButton(audioLangFrame, "volume_up", "+", new Vector2(1f, 1f), new Vector2(-98f, -214f), new Vector2(46f, 32f), sprite, false, 18);
        MenuTheme.RebindClick(volumeUpButton, () => OnVolumeStepRequested?.Invoke(1));

        volumeValueText = MenuTheme.CreateText("MasterVolumeValue", audioLangFrame, "100%", 16, FontStyles.Bold, MenuTheme.TitleColor);
        volumeValueText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(volumeValueText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-68f, -198f), new Vector2(-12f, -230f));

        // Вертикальная синхронизация (Вкл / Выкл)
        vsyncLabelText = MenuTheme.CreateText("VSyncLabel", audioLangFrame, string.Empty, 15, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(vsyncLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -240f), new Vector2(-16f, -262f));
        for (int v = 0; v < 2; v++)
        {
            bool enableVal = v == 1;
            UiButtonView vb = MenuTheme.CreateButton(
                audioLangFrame,
                "vsync_" + v,
                string.Empty,
                new Vector2(0f, 1f),
                new Vector2(88f + v * 154f, -282f),
                new Vector2(140f, 34f),
                sprite,
                false,
                14);
            ConfigureAutoSizeLabel(vb, 10f, 14f);
            MenuTheme.RebindClick(vb, () =>
            {
                GameSettingsService.VSyncEnabled = enableVal;
                RefreshExtraPerfButtons();
            });
            vsyncButtonViews[v] = vb;
        }

        // Пресет графики: Оригинал / Для очень слабых устройств
        qualityLabelText = MenuTheme.CreateText("GraphicsQualityLabel", audioLangFrame, string.Empty, 15, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(qualityLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -308f), new Vector2(-16f, -330f));
        for (int q = 0; q < 2; q++)
        {
            GraphicsQualityMode mode = (GraphicsQualityMode)q;
            UiButtonView qb = MenuTheme.CreateButton(
                audioLangFrame,
                "quality_" + q,
                string.Empty,
                new Vector2(0f, 1f),
                new Vector2(106f + q * 194f, -350f),
                new Vector2(180f, 34f),
                sprite,
                false,
                14);
            ConfigureAutoSizeLabel(qb, 10f, 14f);
            MenuTheme.RebindClick(qb, () =>
            {
                GameSettingsService.GraphicsQuality = mode;
                RefreshExtraPerfButtons();
            });
            qualityButtonViews[q] = qb;
        }

        // Правая секция: управление и памятка клавиш (рамка StatsFrame).
        RectTransform controlsFrame = MenuTheme.CreateFrame(box, "ControlsFrame", MenuTheme.StatsFrameBg, MenuTheme.StatsFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(controlsFrame, new Vector2(0.54f, 0f), new Vector2(1f, 1f), new Vector2(8f, 0f), new Vector2(0f, 0f));
        controlsHeaderText = MenuTheme.CreateFrameHeader(controlsFrame, "УПРАВЛЕНИЕ", MenuTheme.SubtitleColor);

        controlsLabelText = MenuTheme.CreateText("ControlsLabel", controlsFrame, string.Empty, 15, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(controlsLabelText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -36f), new Vector2(-16f, -58f));

        for (int i = 0; i < controlModeButtonViews.Length; i++)
        {
            int modeIndex = i;
            UiButtonView btn = MenuTheme.CreateButton(
                controlsFrame,
                "control_mode_" + i,
                string.Empty,
                new Vector2(0f, 1f),
                new Vector2(75f + i * 126f, -78f),
                new Vector2(118f, 34f),
                sprite,
                false,
                13);
            ConfigureAutoSizeLabel(btn, 9f, 13f);
            MenuTheme.RebindClick(btn, () => OnControlModeRequested?.Invoke(modeIndex));
            controlModeButtonViews[i] = btn;
        }

        // Выбор стороны джойстика: Лево / Право
        for (int s = 0; s < 2; s++)
        {
            bool rightSide = s == 1;
            UiButtonView sb = MenuTheme.CreateButton(
                controlsFrame,
                "joystick_side_" + s,
                string.Empty,
                new Vector2(0f, 1f),
                new Vector2(106f + s * 188f, -118f),
                new Vector2(178f, 30f),
                sprite,
                false,
                12);
            ConfigureAutoSizeLabel(sb, 9f, 12f);
            MenuTheme.RebindClick(sb, () =>
            {
                GameSettingsService.JoystickOnRight = rightSide;
                RefreshExtraPerfButtons();
                OnJoystickSideChanged?.Invoke();
            });
            joystickSideButtonViews[s] = sb;
        }

        controlsHintHeaderText = MenuTheme.CreateText("ControlsCheatTitle", controlsFrame, string.Empty, 15, FontStyles.Bold, MenuTheme.GoldAccentColor);
        MenuTheme.SetAnchoredRect(controlsHintHeaderText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -148f), new Vector2(-16f, -172f));

        controlsHintBodyText = MenuTheme.CreateText("ControlsCheatBody", controlsFrame, string.Empty, 14, FontStyles.Normal, MenuTheme.BodyTextColor);
        controlsHintBodyText.alignment = TextAlignmentOptions.TopLeft;
        controlsHintBodyText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(controlsHintBodyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 14f), new Vector2(-16f, -178f));

        backButton = MenuTheme.CreateButton(settingsRoot, "settings_back", Localize("back"), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(240f, 48f), sprite, false, 18);
        MenuTheme.RebindClick(backButton, () => OnBackRequested?.Invoke());
    }

    public void Refresh(bool isRussian, int selectedFpsIndex, int masterVolumePercent, ControlSchemeMode controlMode)
    {
        if (titleText != null) titleText.text = Localize("settings_title");
        if (subtitleText != null) subtitleText.text = Localize("settings_subtitle");
        if (audioLangHeaderText != null) audioLangHeaderText.text = isRussian ? "СИСТЕМА И ЗВУК" : "SYSTEM & AUDIO";
        if (controlsHeaderText != null) controlsHeaderText.text = isRussian ? "УПРАВЛЕНИЕ" : "CONTROLS";
        if (languageLabelText != null) languageLabelText.text = Localize("settings_language");
        if (fpsLabelText != null) fpsLabelText.text = Localize("settings_fps");
        if (volumeLabelText != null) volumeLabelText.text = Localize("settings_master_volume");
        if (controlsLabelText != null) controlsLabelText.text = Localize("settings_controls");
        if (controlsHintHeaderText != null) controlsHintHeaderText.text = Localize("main_controls_title");
        if (controlsHintBodyText != null) controlsHintBodyText.text = Localize("controls_summary");
        if (backButton != null && backButton.Label != null) backButton.Label.text = Localize("back");

        if (languageRuButton != null && languageRuButton.Label != null) languageRuButton.Label.text = Localize("lang_ru");
        if (languageEngButton != null && languageEngButton.Label != null) languageEngButton.Label.text = Localize("lang_eng");
        MenuTheme.UpdateToggleButtonVisual(languageRuButton, isRussian, new Color(0.45f, 0.72f, 1f, 1f));
        MenuTheme.UpdateToggleButtonVisual(languageEngButton, !isRussian, new Color(0.45f, 0.72f, 1f, 1f));

        for (int i = 0; i < fpsButtonViews.Length && i < fpsOptions.Length; i++)
        {
            if (fpsButtonViews[i] != null && fpsButtonViews[i].Label != null)
            {
                fpsButtonViews[i].Label.text = fpsOptions[i].ToString();
            }
            MenuTheme.UpdateToggleButtonVisual(fpsButtonViews[i], i == selectedFpsIndex, new Color(1f, 0.7f, 0.36f, 1f));
        }

        string[] controlKeys = { "controls_auto", "controls_desktop", "controls_mobile" };
        for (int i = 0; i < controlModeButtonViews.Length; i++)
        {
            if (controlModeButtonViews[i] != null && controlModeButtonViews[i].Label != null)
            {
                controlModeButtonViews[i].Label.text = Localize(controlKeys[i]);
            }
            MenuTheme.UpdateToggleButtonVisual(controlModeButtonViews[i], i == (int)controlMode, MenuTheme.AccentFrameOutline);
        }

        int clampedPercent = Mathf.Clamp(masterVolumePercent, 0, 100);
        if (volumeValueText != null) volumeValueText.text = clampedPercent + "%";
        if (volumeDownButton != null && volumeDownButton.Label != null) volumeDownButton.Label.text = "-";
        if (volumeUpButton != null && volumeUpButton.Label != null) volumeUpButton.Label.text = "+";

        if (volumeSlider != null)
        {
            suppressSliderCallback = true;
            volumeSlider.value = clampedPercent / 100f;
            suppressSliderCallback = false;
        }

        lastIsRussian = isRussian;
        RefreshExtraPerfButtons();
    }

    private void RefreshExtraPerfButtons()
    {
        bool ru = lastIsRussian;
        bool joyRight = GameSettingsService.JoystickOnRight;
        if (joystickSideButtonViews[0] != null)
        {
            if (joystickSideButtonViews[0].Label != null) joystickSideButtonViews[0].Label.text = ru ? "Стик: Лево" : "Stick: Left";
            MenuTheme.UpdateToggleButtonVisual(joystickSideButtonViews[0], !joyRight, MenuTheme.AccentFrameOutline);
        }
        if (joystickSideButtonViews[1] != null)
        {
            if (joystickSideButtonViews[1].Label != null) joystickSideButtonViews[1].Label.text = ru ? "Стик: Право" : "Stick: Right";
            MenuTheme.UpdateToggleButtonVisual(joystickSideButtonViews[1], joyRight, MenuTheme.AccentFrameOutline);
        }
        if (vsyncLabelText != null) vsyncLabelText.text = ru ? "Вертикальная синхронизация (VSync)" : "Vertical Sync (VSync)";
        bool vsyncOn = GameSettingsService.VSyncEnabled;
        if (vsyncButtonViews[0] != null)
        {
            if (vsyncButtonViews[0].Label != null) vsyncButtonViews[0].Label.text = ru ? "Выкл" : "Off";
            MenuTheme.UpdateToggleButtonVisual(vsyncButtonViews[0], !vsyncOn, new Color(0.58f, 0.72f, 0.90f, 1f));
        }
        if (vsyncButtonViews[1] != null)
        {
            if (vsyncButtonViews[1].Label != null) vsyncButtonViews[1].Label.text = ru ? "Вкл" : "On";
            MenuTheme.UpdateToggleButtonVisual(vsyncButtonViews[1], vsyncOn, new Color(0.32f, 0.94f, 0.62f, 1f));
        }

        if (qualityLabelText != null) qualityLabelText.text = ru ? "Качество графики" : "Graphics Quality";
        bool lowEnd = GameSettingsService.IsLowEndGraphics;
        if (qualityButtonViews[0] != null)
        {
            if (qualityButtonViews[0].Label != null) qualityButtonViews[0].Label.text = ru ? "Оригинал" : "Original";
            MenuTheme.UpdateToggleButtonVisual(qualityButtonViews[0], !lowEnd, MenuTheme.AccentFrameOutline);
        }
        if (qualityButtonViews[1] != null)
        {
            if (qualityButtonViews[1].Label != null) qualityButtonViews[1].Label.text = ru ? "Слабые устр." : "Low-End";
            MenuTheme.UpdateToggleButtonVisual(qualityButtonViews[1], lowEnd, new Color(1f, 0.76f, 0.30f, 1f));
        }
    }

    private void EnsureVolumeSlider(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        volumeSlider = MenuTheme.CreateSlider(parent, "MasterVolumeSlider", MenuTheme.GetOrCreateSquareSprite());
        RectTransform rect = volumeSlider.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(114f, -356f);
        rect.sizeDelta = new Vector2(146f, 26f);
        WireSlider();
    }

    private void WireSlider()
    {
        if (volumeSlider == null)
        {
            return;
        }

        volumeSlider.onValueChanged.RemoveAllListeners();
        volumeSlider.onValueChanged.AddListener(value =>
        {
            if (!suppressSliderCallback)
            {
                OnVolumeChangedRequested?.Invoke(Mathf.Clamp01(value));
            }
        });
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }

    private static void ConfigureAutoSizeLabel(UiButtonView btn, float minSize, float maxSize)
    {
        if (btn == null || btn.Label == null) return;
        btn.Label.enableAutoSizing = true;
        btn.Label.fontSizeMin = minSize;
        btn.Label.fontSizeMax = maxSize;
        btn.Label.textWrappingMode = TextWrappingModes.NoWrap;
        btn.Label.margin = new Vector4(6f, 2f, 6f, 2f);
    }

    private static TMP_Text FindText(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }
}
