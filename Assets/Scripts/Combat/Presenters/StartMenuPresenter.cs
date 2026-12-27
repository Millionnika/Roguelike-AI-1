using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum StartMenuPage
{
    Main,
    Hangar,
    Settings
}

/// <summary>
/// Единый презентер главного экрана, ангара выбора корабля (с детализацией оружия и модулей)
/// и настроек в современном космическом стиле.
/// </summary>
[DisallowMultipleComponent]
public sealed class StartMenuPresenter : MonoBehaviour
{
    [Header("Стартовое меню")]
    [Tooltip("Корневой объект стартового меню. Если не назначен, presenter создаст runtime-меню.")]
    [SerializeField] private GameObject startMenuObject;

    private readonly List<ShipSlotCardView> shipCardViews = new List<ShipSlotCardView>();
    private readonly SettingsPanelView settingsView = new SettingsPanelView();

    private GameObject mainMenuPanelObject;
    private GameObject hangarPanelObject;
    private GameObject settingsPanelObject;
    private RectTransform cardsContainerRect;

    // Main page views
    private TMP_Text mainMenuTitleText;
    private TMP_Text mainMenuSubtitleText;
    private TMP_Text mainNavHeaderText;
    private TMP_Text mainActiveShipHeaderText;
    private Image mainActiveShipPreview;
    private TMP_Text mainActiveShipNameText;
    private TMP_Text mainActiveShipRoleText;
    private TMP_Text mainActiveShipStatsText;
    private Transform mainLoadoutGrid;
    private TMP_Text mainControlsHeaderText;
    private TMP_Text mainControlsBodyText;
    private UiButtonView continueButtonView;
    private UiButtonView newGameButtonView;
    private UiButtonView selectShipButtonView;
    private UiButtonView brigadeModeButtonView;
    private UiButtonView settingsMenuButtonView;
    private UiButtonView exitButtonView;
    private TMP_Text mainActiveShipSelectHintText;

    // Hangar page views
    private TMP_Text hangarTitleText;
    private TMP_Text hangarSubtitleText;
    private TMP_Text hangarShipsHeaderText;
    private TMP_Text hangarStatsHeaderText;
    private TMP_Text hangarLoadoutHeaderText;
    private Image hangarPreviewImage;
    private TMP_Text hangarShipNameText;
    private TMP_Text hangarShipClassText;
    private TMP_Text hangarShipRoleText;
    private TMP_Text hangarShipMetaText;
    private TMP_Text hangarDescriptionText;
    private TMP_Text hangarStatsText;
    private Transform hangarLoadoutGrid;
    private TMP_Text hangarHintText;
    private UiButtonView hangarStartButtonView;
    private UiButtonView hangarBackButtonView;

    // Всплывающая подсказка карточки корпуса в ангаре (описание и характеристики по наведению).
    private RectTransform shipTooltipRect;
    private Image shipTooltipIcon;
    private TMP_Text shipTooltipTitleText;
    private TMP_Text shipTooltipSubtitleText;
    private TMP_Text shipTooltipBodyText;
    private Transform shipTooltipLoadoutGrid;
    private TMP_Text shipTooltipSkillText;
    private IReadOnlyList<ShipDataSO> hangarShips;

    private ISpaceCombatUiFactory uiFactory;
    private Font uiFont;
    private Sprite squareSprite;
    private Func<string, string> localize;
    private Func<ShipDataSO, string> getShipRoleText;
    private Func<ShipDataSO, string> getShipDescriptionText;
    private int[] fpsOptions = GameSettingsService.FpsOptions;
    private int activeShipCount;
    private int currentSelectedShipIndex;
    private bool currentUseVirtualJoystick;
    private bool hasActiveShipCardClick;

    public Action OnContinueRequested;
    public Action OnNewGameRequested;
    public Action OnSettingsRequested;
    public Action OnExitRequested;
    public Action<int> OnShipSelected;
    public Action<ShipAbilityType> OnShipSkillSelected;

    private readonly List<UiButtonView> hangarSkillButtons = new List<UiButtonView>();
    private TMP_Text hangarSkillTitleText;
    private TMP_Text hangarSkillDescText;
    public Action OnStartRunRequested;
    public Action<int> OnLanguageToggleRequested;
    public Action<int> OnFpsToggleRequested;
    public Action<int> OnMasterVolumeStepRequested;
    public Action<float> OnMasterVolumeChangedRequested;
    public Action<int> OnControlModeToggleRequested;
    public Action OnBackRequested;

    public StartMenuPage CurrentPage { get; private set; } = StartMenuPage.Main;
    public bool IsVisible => startMenuObject != null && startMenuObject.activeSelf;

    private sealed class ShipSlotCardView
    {
        public GameObject Root;
        public RectTransform Rect;
        public Image Background;
        public Image Icon;
        public RectTransform IconRect;
        public TMP_Text Title;
        public TMP_Text Role;
        public Button Button;
        public Outline Outline;
        public EventTrigger Hover;
    }

    internal void Initialize(
        ISpaceCombatUiFactory uiFactory,
        Font uiFont,
        Sprite squareSprite,
        Func<string, string> localizeCallback,
        Func<ShipDataSO, string> roleTextCallback,
        Func<ShipDataSO, string> descriptionTextCallback,
        int[] fpsOptions)
    {
        this.uiFactory = uiFactory;
        this.uiFont = uiFont;
        this.squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        localize = localizeCallback;
        getShipRoleText = roleTextCallback;
        getShipDescriptionText = descriptionTextCallback;
        this.fpsOptions = fpsOptions != null && fpsOptions.Length > 0 ? fpsOptions : GameSettingsService.FpsOptions;

        WireSettingsView();
    }

    public void Bind(Transform uiRoot, IReadOnlyList<ShipDataSO> ships)
    {
        squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        WireSettingsView();

        Transform root = MenuTheme.FindUiPanel(uiRoot, "StartMenu");
        if (root == null && startMenuObject != null)
        {
            root = startMenuObject.transform;
        }

        if (root == null)
        {
            Build(uiRoot, ships);
            return;
        }

        startMenuObject = root.gameObject;
        Transform panel = root.Find("Panel");

        bool isModernHierarchy =
            panel != null &&
            panel.Find("MainMenuPanel/NavFrame/HeaderStrip") != null &&
            panel.Find("HangarPanel/LoadoutFrame/LoadoutGrid") != null &&
            panel.Find("SettingsPanel/SettingsBox/AudioLangFrame/HeaderStrip") != null;

        if (!isModernHierarchy)
        {
            RebuildInsideRoot(root, ships);
            SetPage(StartMenuPage.Main);
            return;
        }

        BindUnifiedHierarchy(panel, ships);
        SetPage(StartMenuPage.Main);
    }

    internal void Build(Transform parent, IReadOnlyList<ShipDataSO> ships)
    {
        if (parent == null)
        {
            return;
        }

        squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        WireSettingsView();

        if (startMenuObject != null)
        {
            RebuildInsideRoot(startMenuObject.transform, ships);
            SetPage(StartMenuPage.Main);
            return;
        }

        startMenuObject = new GameObject("StartMenu", typeof(RectTransform));
        startMenuObject.transform.SetParent(parent, false);
        MenuTheme.Stretch(startMenuObject);

        RebuildInsideRoot(startMenuObject.transform, ships);
        SetPage(StartMenuPage.Main);
    }

    public void Show()
    {
        if (startMenuObject != null)
        {
            startMenuObject.SetActive(true);
            MenuTheme.BringToFront(startMenuObject.transform);
        }

        SetPage(StartMenuPage.Main);
    }

    public void Hide()
    {
        HideShipTooltip();
        if (startMenuObject != null)
        {
            startMenuObject.SetActive(false);
        }
    }

    public void SetPage(StartMenuPage page)
    {
        CurrentPage = page;
        if (mainMenuPanelObject != null) mainMenuPanelObject.SetActive(page == StartMenuPage.Main);
        if (hangarPanelObject != null) hangarPanelObject.SetActive(page == StartMenuPage.Hangar);
        if (settingsPanelObject != null) settingsPanelObject.SetActive(page == StartMenuPage.Settings);

        if (page == StartMenuPage.Hangar)
        {
            // Панель только что стала активной — теперь можно посчитать размер ячеек по рамке.
            LayoutShipCards(activeShipCount);
        }
        else
        {
            HideShipTooltip();
        }
    }

    public void Refresh(
        IReadOnlyList<ShipDataSO> ships,
        int selectedShipIndex,
        bool canContinue,
        bool isRussian,
        int selectedFpsIndex,
        bool useVirtualJoystick,
        int masterVolumePercent)
    {
        Refresh(
            ships,
            selectedShipIndex,
            canContinue,
            isRussian,
            selectedFpsIndex,
            useVirtualJoystick,
            masterVolumePercent,
            GameSettingsService.ControlMode);
    }

    public void Refresh(
        IReadOnlyList<ShipDataSO> ships,
        int selectedShipIndex,
        bool canContinue,
        bool isRussian,
        int selectedFpsIndex,
        bool useVirtualJoystick,
        int masterVolumePercent,
        ControlSchemeMode controlMode)
    {
        activeShipCount = ships != null ? ships.Count : 0;
        currentSelectedShipIndex = selectedShipIndex;
        currentUseVirtualJoystick = useVirtualJoystick;
        hangarShips = ships;

        EnsureShipCardCount(activeShipCount);
        LayoutShipCards(activeShipCount);
        RefreshTexts(canContinue, useVirtualJoystick);
        settingsView.Refresh(isRussian, selectedFpsIndex, masterVolumePercent, controlMode);
        UpdateVisuals(ships, selectedShipIndex, useVirtualJoystick);
    }

    public void TickInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !IsVisible)
        {
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame &&
            (CurrentPage == StartMenuPage.Hangar || CurrentPage == StartMenuPage.Settings))
        {
            OnBackRequested?.Invoke();
            return;
        }

        if (CurrentPage == StartMenuPage.Hangar)
        {
            int hotkeyShipIndex = ReadShipHotkey(keyboard);
            if (hotkeyShipIndex >= 0 && hotkeyShipIndex < activeShipCount)
            {
                OnShipSelected?.Invoke(hotkeyShipIndex);
            }

            if (keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame ||
                keyboard.spaceKey.wasPressedThisFrame)
            {
                OnStartRunRequested?.Invoke();
            }
        }
        else if (CurrentPage == StartMenuPage.Settings)
        {
            if (keyboard.digit1Key.wasPressedThisFrame) OnLanguageToggleRequested?.Invoke(0);
            if (keyboard.digit2Key.wasPressedThisFrame) OnLanguageToggleRequested?.Invoke(1);
            if (keyboard.f1Key.wasPressedThisFrame) OnFpsToggleRequested?.Invoke(0);
            if (keyboard.f2Key.wasPressedThisFrame) OnFpsToggleRequested?.Invoke(1);
            if (keyboard.f3Key.wasPressedThisFrame) OnFpsToggleRequested?.Invoke(2);
            if (keyboard.f4Key.wasPressedThisFrame) OnFpsToggleRequested?.Invoke(3);
        }
    }

    private void WireSettingsView()
    {
        settingsView.SetLocalizer(Localize, fpsOptions);
        settingsView.OnLanguageRequested = index => OnLanguageToggleRequested?.Invoke(index);
        settingsView.OnFpsRequested = index => OnFpsToggleRequested?.Invoke(index);
        settingsView.OnVolumeStepRequested = step => OnMasterVolumeStepRequested?.Invoke(step);
        settingsView.OnVolumeChangedRequested = vol => OnMasterVolumeChangedRequested?.Invoke(vol);
        settingsView.OnControlModeRequested = mode => OnControlModeToggleRequested?.Invoke(mode);
        settingsView.OnBackRequested = () => OnBackRequested?.Invoke();
    }

    private void BindUnifiedHierarchy(Transform panel, IReadOnlyList<ShipDataSO> ships)
    {
        Transform main = panel.Find("MainMenuPanel");
        Transform hangar = panel.Find("HangarPanel");
        Transform settings = panel.Find("SettingsPanel");

        mainMenuPanelObject = main != null ? main.gameObject : null;
        hangarPanelObject = hangar != null ? hangar.gameObject : null;
        settingsPanelObject = settings != null ? settings.gameObject : null;

        mainMenuTitleText = FindText(main, "Title");
        mainMenuSubtitleText = FindText(main, "Subtitle");
        Transform navFrame = main != null ? main.Find("NavFrame") : null;
        mainNavHeaderText = FindText(navFrame, "Label");
        continueButtonView = MenuTheme.BindButton(navFrame != null ? navFrame.Find("main_continue") : null, "main_continue", () => OnContinueRequested?.Invoke());
        newGameButtonView = MenuTheme.BindButton(navFrame != null ? navFrame.Find("main_new_game") : null, "main_new_game", RequestNewGame);
        Transform selectShipTf = navFrame != null ? navFrame.Find("main_select_ship") : null;
        if (selectShipTf != null)
        {
            selectShipButtonView = MenuTheme.BindButton(selectShipTf, "main_select_ship", RequestNewGame);
        }
        else if (navFrame != null)
        {
            selectShipButtonView = MenuTheme.CreateButton(navFrame, "main_select_ship", "ВЫБРАТЬ КОРАБЛЬ", new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(330f, 56f), squareSprite, false, 18);
            MenuTheme.RebindClick(selectShipButtonView, () => { GameSettingsService.ArcaneSurvivalMode = false; OnNewGameRequested?.Invoke(); });
        }
        Transform brigadeTf = navFrame != null ? navFrame.Find("main_arcane_survival") : null;
        if (brigadeTf != null)
        {
            brigadeModeButtonView = MenuTheme.BindButton(brigadeTf, "main_arcane_survival", () => { GameSettingsService.ArcaneSurvivalMode = true; OnStartRunRequested?.Invoke(); });
        }
        else if (navFrame != null)
        {
            brigadeModeButtonView = MenuTheme.CreateButton(navFrame, "main_arcane_survival", "ВЫЖИВАНИЕ", new Vector2(0.5f, 1f), new Vector2(0f, -302f), new Vector2(330f, 56f), squareSprite, false, 18);
            MenuTheme.RebindClick(brigadeModeButtonView, () => { GameSettingsService.ArcaneSurvivalMode = true; OnStartRunRequested?.Invoke(); });
        }
        settingsMenuButtonView = MenuTheme.BindButton(navFrame != null ? navFrame.Find("main_settings") : null, "main_settings", () => OnSettingsRequested?.Invoke());
        exitButtonView = MenuTheme.BindButton(navFrame != null ? navFrame.Find("main_exit") : null, "main_exit", () => OnExitRequested?.Invoke());

        Transform activeShipFrame = main != null ? main.Find("ActiveShipFrame") : null;
        mainActiveShipHeaderText = FindText(activeShipFrame, "Label");
        mainActiveShipSelectHintText = FindText(activeShipFrame, "SelectHint");
        if (mainActiveShipSelectHintText == null && activeShipFrame != null)
        {
            mainActiveShipSelectHintText = MenuTheme.CreateText("SelectHint", activeShipFrame, "СМЕНИТЬ КОРАБЛЬ >", 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
            mainActiveShipSelectHintText.alignment = TextAlignmentOptions.MidlineRight;
            mainActiveShipSelectHintText.raycastTarget = false;
            MenuTheme.SetAnchoredRect(mainActiveShipSelectHintText.rectTransform, new Vector2(0.45f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(-14f, -30f));
        }
        mainActiveShipPreview = FindImage(activeShipFrame, "Preview");
        mainActiveShipNameText = FindText(activeShipFrame, "ShipName");
        mainActiveShipRoleText = FindText(activeShipFrame, "Role");
        mainActiveShipStatsText = FindText(activeShipFrame, "Stats");
        mainLoadoutGrid = activeShipFrame != null ? activeShipFrame.Find("LoadoutGrid") : null;
        if (activeShipFrame != null && !hasActiveShipCardClick)
        {
            Button cardBtn = MenuTheme.GetOrAddComponent<Button>(activeShipFrame.gameObject);
            MenuTheme.ConfigureButtonStyle(cardBtn, activeShipFrame.GetComponent<Image>());
            MenuTheme.EnsureButtonAnimator(activeShipFrame.gameObject);
            cardBtn.onClick.RemoveAllListeners();
            cardBtn.onClick.AddListener(RequestNewGame);
            hasActiveShipCardClick = true;
        }

        Transform controlsInfoFrame = main != null ? main.Find("ControlsInfoFrame") : null;
        mainControlsHeaderText = FindText(controlsInfoFrame, "Label");
        mainControlsBodyText = FindText(controlsInfoFrame, "Body");

        hangarTitleText = FindText(hangar, "Title");
        hangarSubtitleText = FindText(hangar, "Subtitle");
        Transform shipFrame = hangar != null ? hangar.Find("ShipFrame") : null;
        hangarPreviewImage = FindImage(shipFrame, "Preview");
        hangarShipNameText = FindText(shipFrame, "ShipName");
        hangarShipClassText = FindText(shipFrame, "ClassLabel");
        hangarShipRoleText = FindText(shipFrame, "Role");
        hangarShipMetaText = FindText(shipFrame, "Meta");

        Transform statsFrame = hangar != null ? hangar.Find("StatsFrame") : null;
        hangarStatsHeaderText = FindText(statsFrame, "Label");
        hangarDescriptionText = FindText(statsFrame, "Description");
        hangarStatsText = FindText(statsFrame, "Stats");
        EnsureHangarSkillSelector(statsFrame as RectTransform);

        Transform loadoutFrame = hangar != null ? hangar.Find("LoadoutFrame") : null;
        hangarLoadoutHeaderText = FindText(loadoutFrame, "Label");
        hangarLoadoutGrid = loadoutFrame != null ? loadoutFrame.Find("LoadoutGrid") : null;

        Transform shipsFrame = hangar != null ? hangar.Find("ShipsFrame") : null;
        if (shipsFrame is RectTransform shipsRect)
        {
            MenuTheme.SetAnchoredRect(shipsRect, new Vector2(0.42f, 0f), new Vector2(1f, 1f), new Vector2(8f, 92f), new Vector2(-22f, -92f));
        }
        hangarShipsHeaderText = FindText(shipsFrame, "Label");
        Transform cardsTransform = shipsFrame != null ? shipsFrame.Find("Cards") : null;
        if (cardsTransform == null && shipsFrame != null)
        {
            Transform vp = shipsFrame.Find("ShipsViewport");
            if (vp != null) cardsTransform = vp.Find("Cards");
        }
        cardsContainerRect = cardsTransform != null ? cardsTransform.GetComponent<RectTransform>() : null;
        if (shipsFrame is RectTransform sfRt && cardsContainerRect != null)
        {
            EnsureShipsScrollView(sfRt, cardsContainerRect);
        }

        shipCardViews.Clear();
        int shipCount = ships != null ? ships.Count : 0;
        if (cardsContainerRect != null)
        {
            for (int i = 0; i < cardsContainerRect.childCount; i++)
            {
                Transform cardTransform = cardsContainerRect.GetChild(i);
                ShipSlotCardView card = BindShipCard(cardTransform, i);
                if (card != null)
                {
                    shipCardViews.Add(card);
                }
            }
        }
        EnsureShipCardCount(shipCount);

        hangarHintText = FindText(hangar, "Hint");
        hangarStartButtonView = MenuTheme.BindButton(hangar != null ? hangar.Find("StartButton") : null, "StartButton", () => OnStartRunRequested?.Invoke());
        hangarBackButtonView = MenuTheme.BindButton(hangar != null ? hangar.Find("hangar_back") : null, "hangar_back", () => OnBackRequested?.Invoke());

        if (!settingsView.Bind(settings) && settings != null)
        {
            MenuTheme.ClearChildren(settings);
            settingsView.Build(settings, squareSprite);
        }
    }

    private void RebuildInsideRoot(Transform root, IReadOnlyList<ShipDataSO> ships)
    {
        if (root == null)
        {
            return;
        }

        hasActiveShipCardClick = false;
        MenuTheme.ClearChildren(root);

        Image dim = MenuTheme.CreateImage("Dimmer", root, MenuTheme.DimmerColor, squareSprite);
        MenuTheme.Stretch(dim.gameObject);

        Image panel = MenuTheme.CreateImage("Panel", root, MenuTheme.WindowBg, squareSprite);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1180f, 700f);
        panelRect.anchoredPosition = Vector2.zero;
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.WindowOutline, 1.8f);

        MenuTheme.CreateWindowHeaderBar(panel.transform, "WindowHeader", MenuTheme.AccentFrameOutline, squareSprite);

        mainMenuPanelObject = new GameObject("MainMenuPanel", typeof(RectTransform));
        mainMenuPanelObject.transform.SetParent(panel.transform, false);
        MenuTheme.Stretch(mainMenuPanelObject);

        hangarPanelObject = new GameObject("HangarPanel", typeof(RectTransform));
        hangarPanelObject.transform.SetParent(panel.transform, false);
        MenuTheme.Stretch(hangarPanelObject);

        settingsPanelObject = new GameObject("SettingsPanel", typeof(RectTransform));
        settingsPanelObject.transform.SetParent(panel.transform, false);
        MenuTheme.Stretch(settingsPanelObject);

        CreateMainMenuPanel(mainMenuPanelObject.transform);
        CreateHangarPanel(hangarPanelObject.transform, ships);
        settingsView.Build(settingsPanelObject.transform, squareSprite);

        MenuTheme.AttachPanelAnimation(panel.gameObject);
        MenuTheme.AttachPanelAnimation(mainMenuPanelObject);
        MenuTheme.AttachPanelAnimation(hangarPanelObject, cardsContainerRect);
        MenuTheme.AttachPanelAnimation(settingsPanelObject);
    }

    private void CreateMainMenuPanel(Transform parent)
    {
        mainMenuTitleText = MenuTheme.CreateText("Title", parent, string.Empty, 34, FontStyles.Bold, MenuTheme.TitleColor);
        mainMenuTitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(mainMenuTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -10f), new Vector2(-28f, -48f));

        mainMenuSubtitleText = MenuTheme.CreateText("Subtitle", parent, string.Empty, 14, FontStyles.Normal, MenuTheme.SubtitleColor);
        mainMenuSubtitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(mainMenuSubtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -48f), new Vector2(-28f, -72f));

        // Левая колонка: Навигация
        RectTransform navFrame = MenuTheme.CreateFrame(parent, "NavFrame", MenuTheme.PrimaryFrameBg, MenuTheme.PrimaryFrameOutline, squareSprite);
        MenuTheme.SetAnchoredRect(navFrame, new Vector2(0f, 0f), new Vector2(0.36f, 1f), new Vector2(22f, 22f), new Vector2(-8f, -94f));
        mainNavHeaderText = MenuTheme.CreateFrameHeader(navFrame, "КОМАНДНЫЙ МОСТИК", MenuTheme.PrimaryFrameOutline);

        continueButtonView = MenuTheme.CreateButton(navFrame, "main_continue", "ПРОДОЛЖИТЬ", new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(330f, 56f), squareSprite, false, 19);
        MenuTheme.RebindClick(continueButtonView, () => OnContinueRequested?.Invoke());

        newGameButtonView = MenuTheme.CreateButton(navFrame, "main_new_game", "НОВАЯ ИГРА", new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(330f, 56f), squareSprite, false, 19);
        MenuTheme.RebindClick(newGameButtonView, () => { GameSettingsService.ArcaneSurvivalMode = false; OnNewGameRequested?.Invoke(); });

        selectShipButtonView = MenuTheme.CreateButton(navFrame, "main_select_ship", "ВЫБРАТЬ КОРАБЛЬ", new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(330f, 56f), squareSprite, false, 18);
        MenuTheme.RebindClick(selectShipButtonView, () => { GameSettingsService.ArcaneSurvivalMode = false; OnNewGameRequested?.Invoke(); });

        brigadeModeButtonView = MenuTheme.CreateButton(navFrame, "main_arcane_survival", "ВЫЖИВАНИЕ", new Vector2(0.5f, 1f), new Vector2(0f, -302f), new Vector2(330f, 56f), squareSprite, false, 18);
        MenuTheme.RebindClick(brigadeModeButtonView, () => { GameSettingsService.ArcaneSurvivalMode = true; OnStartRunRequested?.Invoke(); });

        settingsMenuButtonView = MenuTheme.CreateButton(navFrame, "main_settings", "НАСТРОЙКИ", new Vector2(0.5f, 1f), new Vector2(0f, -372f), new Vector2(330f, 56f), squareSprite, false, 19);
        MenuTheme.RebindClick(settingsMenuButtonView, () => OnSettingsRequested?.Invoke());

        exitButtonView = MenuTheme.CreateButton(navFrame, "main_exit", "ВЫХОД", new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(330f, 50f), squareSprite, true, 18);
        MenuTheme.RebindClick(exitButtonView, () => OnExitRequested?.Invoke());

        // Правая верхняя колонка: Активный корабль + слоты вооружения/модулей
        RectTransform activeShipFrame = MenuTheme.CreateFrame(parent, "ActiveShipFrame", MenuTheme.HeroFrameBg, MenuTheme.HeroFrameOutline, squareSprite);
        MenuTheme.SetAnchoredRect(activeShipFrame, new Vector2(0.36f, 0.36f), new Vector2(1f, 1f), new Vector2(10f, 8f), new Vector2(-22f, -94f));
        mainActiveShipHeaderText = MenuTheme.CreateFrameHeader(activeShipFrame, "АКТИВНЫЙ КОРПУС", MenuTheme.HeroFrameOutline);

        mainActiveShipSelectHintText = MenuTheme.CreateText("SelectHint", activeShipFrame, "СМЕНИТЬ КОРАБЛЬ >", 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
        mainActiveShipSelectHintText.alignment = TextAlignmentOptions.MidlineRight;
        mainActiveShipSelectHintText.raycastTarget = false;
        MenuTheme.SetAnchoredRect(mainActiveShipSelectHintText.rectTransform, new Vector2(0.45f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(-14f, -30f));

        Button shipCardBtn = activeShipFrame.gameObject.AddComponent<Button>();
        MenuTheme.ConfigureButtonStyle(shipCardBtn, activeShipFrame.GetComponent<Image>());
        MenuTheme.EnsureButtonAnimator(activeShipFrame.gameObject);
        shipCardBtn.onClick.AddListener(RequestNewGame);
        hasActiveShipCardClick = true;

        mainActiveShipPreview = MenuTheme.CreateImage("Preview", activeShipFrame, Color.white, null);
        RectTransform previewRect = mainActiveShipPreview.rectTransform;
        previewRect.anchorMin = new Vector2(0f, 1f);
        previewRect.anchorMax = new Vector2(0f, 1f);
        previewRect.pivot = new Vector2(0f, 1f);
        previewRect.sizeDelta = new Vector2(108f, 108f);
        previewRect.anchoredPosition = new Vector2(16f, -44f);
        mainActiveShipPreview.preserveAspect = true;
        mainActiveShipPreview.raycastTarget = false;

        mainActiveShipNameText = MenuTheme.CreateText("ShipName", activeShipFrame, "-", 24, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(mainActiveShipNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(140f, -40f), new Vector2(-16f, -72f));

        mainActiveShipRoleText = MenuTheme.CreateText("Role", activeShipFrame, "-", 14, FontStyles.Bold, MenuTheme.SubtitleColor);
        MenuTheme.SetAnchoredRect(mainActiveShipRoleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(140f, -72f), new Vector2(-16f, -96f));

        mainActiveShipStatsText = MenuTheme.CreateText("Stats", activeShipFrame, "-", 13, FontStyles.Normal, MenuTheme.BodyTextColor);
        mainActiveShipStatsText.alignment = TextAlignmentOptions.TopLeft;
        mainActiveShipStatsText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(mainActiveShipStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(140f, -98f), new Vector2(-16f, -158f));

        GameObject mainLoadoutGo = new GameObject("LoadoutGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        mainLoadoutGo.transform.SetParent(activeShipFrame, false);
        mainLoadoutGrid = mainLoadoutGo.transform;
        RectTransform mainLoadoutRect = mainLoadoutGo.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(mainLoadoutRect, Vector2.zero, Vector2.one, new Vector2(14f, 12f), new Vector2(-14f, -162f));
        GridLayoutGroup mainGrid = mainLoadoutGo.GetComponent<GridLayoutGroup>();
        mainGrid.cellSize = new Vector2(162f, 40f);
        mainGrid.spacing = new Vector2(8f, 8f);
        mainGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        mainGrid.constraintCount = 4;

        // Правая нижняя колонка: Памятка управления
        RectTransform controlsFrame = MenuTheme.CreateFrame(parent, "ControlsInfoFrame", MenuTheme.StatsFrameBg, MenuTheme.StatsFrameOutline, squareSprite);
        MenuTheme.SetAnchoredRect(controlsFrame, new Vector2(0.36f, 0f), new Vector2(1f, 0.36f), new Vector2(10f, 22f), new Vector2(-22f, -8f));
        mainControlsHeaderText = MenuTheme.CreateFrameHeader(controlsFrame, "УПРАВЛЕНИЕ", MenuTheme.SubtitleColor);

        mainControlsBodyText = MenuTheme.CreateText("Body", controlsFrame, string.Empty, 13, FontStyles.Normal, MenuTheme.BodyTextColor);
        mainControlsBodyText.alignment = TextAlignmentOptions.TopLeft;
        mainControlsBodyText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(mainControlsBodyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-16f, -38f));
    }

    private void CreateHangarPanel(Transform parent, IReadOnlyList<ShipDataSO> ships)
    {
        hangarTitleText = MenuTheme.CreateText("Title", parent, string.Empty, 28, FontStyles.Bold, MenuTheme.TitleColor);
        hangarTitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(hangarTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -10f), new Vector2(-24f, -44f));

        hangarSubtitleText = MenuTheme.CreateText("Subtitle", parent, string.Empty, 14, FontStyles.Normal, MenuTheme.SubtitleColor);
        hangarSubtitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(hangarSubtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -46f), new Vector2(-24f, -70f));

        // Левая верхняя рамка: ShipFrame (портрет, класс, роль, способность и дрон)
        RectTransform shipFrame = MenuTheme.CreateFrame(parent, "ShipFrame", MenuTheme.HeroFrameBg, MenuTheme.HeroFrameOutline, squareSprite);
        MenuTheme.SetAnchoredRect(shipFrame, new Vector2(0f, 1f), new Vector2(0.42f, 1f), new Vector2(22f, -92f), new Vector2(-8f, -242f));

        hangarPreviewImage = MenuTheme.CreateImage("Preview", shipFrame, Color.white, null);
        RectTransform previewRect = hangarPreviewImage.rectTransform;
        previewRect.anchorMin = new Vector2(0f, 0.5f);
        previewRect.anchorMax = new Vector2(0f, 0.5f);
        previewRect.pivot = new Vector2(0f, 0.5f);
        previewRect.sizeDelta = new Vector2(104f, 104f);
        previewRect.anchoredPosition = new Vector2(14f, 0f);
        hangarPreviewImage.preserveAspect = true;

        hangarShipNameText = MenuTheme.CreateText("ShipName", shipFrame, "-", 22, FontStyles.Bold, MenuTheme.TitleColor);
        MenuTheme.SetAnchoredRect(hangarShipNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(132f, -12f), new Vector2(-12f, -40f));

        hangarShipClassText = MenuTheme.CreateText("ClassLabel", shipFrame, "-", 12, FontStyles.Bold, MenuTheme.HeroFrameOutline);
        MenuTheme.SetAnchoredRect(hangarShipClassText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(132f, -40f), new Vector2(-12f, -60f));

        hangarShipRoleText = MenuTheme.CreateText("Role", shipFrame, "-", 13, FontStyles.Normal, MenuTheme.SubtitleColor);
        hangarShipRoleText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(hangarShipRoleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(132f, -62f), new Vector2(-12f, -88f));

        hangarShipMetaText = MenuTheme.CreateText("Meta", shipFrame, "-", 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
        hangarShipMetaText.alignment = TextAlignmentOptions.TopLeft;
        hangarShipMetaText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(hangarShipMetaText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(132f, 10f), new Vector2(-12f, -92f));

        // Левая средняя рамка: StatsFrame
        RectTransform statsFrame = MenuTheme.CreateFrame(parent, "StatsFrame", MenuTheme.StatsFrameBg, MenuTheme.StatsFrameOutline, squareSprite);
        MenuTheme.SetAnchoredRect(statsFrame, new Vector2(0f, 0.38f), new Vector2(0.42f, 1f), new Vector2(22f, 8f), new Vector2(-8f, -252f));
        hangarStatsHeaderText = MenuTheme.CreateFrameHeader(statsFrame, "ХАРАКТЕРИСТИКИ", MenuTheme.SubtitleColor);

        hangarDescriptionText = MenuTheme.CreateText("Description", statsFrame, "-", 13, FontStyles.Normal, MenuTheme.BodyTextColor);
        hangarDescriptionText.alignment = TextAlignmentOptions.TopLeft;
        hangarDescriptionText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(hangarDescriptionText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -38f), new Vector2(-14f, -104f));

        hangarStatsText = MenuTheme.CreateText("Stats", statsFrame, "-", 13, FontStyles.Normal, MenuTheme.TitleColor);
        hangarStatsText.alignment = TextAlignmentOptions.TopLeft;
        hangarStatsText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(hangarStatsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 80f), new Vector2(-14f, -108f));
        EnsureHangarSkillSelector(statsFrame);

        // Левая нижняя рамка: LoadoutFrame (подробные слоты оружия и модулей с иконками)
        RectTransform loadoutFrame = MenuTheme.CreateFrame(parent, "LoadoutFrame", MenuTheme.PrimaryFrameBg, MenuTheme.PrimaryFrameOutline, squareSprite);
        MenuTheme.SetAnchoredRect(loadoutFrame, new Vector2(0f, 0f), new Vector2(0.42f, 0.38f), new Vector2(22f, 92f), new Vector2(-8f, -4f));
        hangarLoadoutHeaderText = MenuTheme.CreateFrameHeader(loadoutFrame, "ВООРУЖЕНИЕ И МОДУЛИ", MenuTheme.PrimaryFrameOutline);

        GameObject loadoutGridGo = new GameObject("LoadoutGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        loadoutGridGo.transform.SetParent(loadoutFrame, false);
        hangarLoadoutGrid = loadoutGridGo.transform;
        RectTransform loadoutGridRect = loadoutGridGo.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(loadoutGridRect, Vector2.zero, Vector2.one, new Vector2(12f, 10f), new Vector2(-12f, -38f));
        GridLayoutGroup loadoutGrid = loadoutGridGo.GetComponent<GridLayoutGroup>();
        loadoutGrid.cellSize = new Vector2(212f, 38f);
        loadoutGrid.spacing = new Vector2(8f, 6f);
        loadoutGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        loadoutGrid.constraintCount = 2;

        // Правая рамка: ShipsFrame
        RectTransform shipsFrame = MenuTheme.CreateFrame(parent, "ShipsFrame", MenuTheme.AccentFrameBg, MenuTheme.AccentFrameOutline, squareSprite);
        MenuTheme.SetAnchoredRect(shipsFrame, new Vector2(0.42f, 0f), new Vector2(1f, 1f), new Vector2(8f, 92f), new Vector2(-22f, -92f));
        hangarShipsHeaderText = MenuTheme.CreateFrameHeader(shipsFrame, "КОРПУСА ФЛОТА", MenuTheme.AccentFrameOutline);

        RectTransform cardsGoRt = new GameObject("Cards", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
        cardsGoRt.SetParent(shipsFrame, false);
        cardsContainerRect = cardsGoRt;
        EnsureShipsScrollView(shipsFrame, cardsContainerRect);

        shipCardViews.Clear();
        EnsureShipCardCount(ships != null ? ships.Count : 0);

        hangarHintText = MenuTheme.CreateText("Hint", parent, string.Empty, 13, FontStyles.Normal, MenuTheme.MutedTextColor);
        hangarHintText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(hangarHintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 64f), new Vector2(-24f, 86f));

        hangarBackButtonView = MenuTheme.CreateButton(parent, "hangar_back", Localize("back"), new Vector2(0.5f, 0f), new Vector2(-150f, 34f), new Vector2(220f, 42f), squareSprite, false, 16);
        MenuTheme.RebindClick(hangarBackButtonView, () => OnBackRequested?.Invoke());

        hangarStartButtonView = MenuTheme.CreateButton(parent, "StartButton", Localize("start_operation"), new Vector2(0.5f, 0f), new Vector2(150f, 34f), new Vector2(300f, 42f), squareSprite, false, 16);
        MenuTheme.RebindClick(hangarStartButtonView, () => OnStartRunRequested?.Invoke());
    }

    /// <summary>
    /// Обычный забег (домашний сектор + карта секторов). Сбрасываем сохранённый
    /// режим выживания, иначе после одного запуска «ВЫЖИВАНИЯ» он остаётся
    /// включённым в PlayerPrefs и все последующие забеги стартуют в режиме выживания.
    /// </summary>
    private void RequestNewGame()
    {
        GameSettingsService.ArcaneSurvivalMode = false;
        OnNewGameRequested?.Invoke();
    }

    private void EnsureShipCardCount(int shipCount)
    {
        if (cardsContainerRect == null)
        {
            return;
        }

        while (shipCardViews.Count < shipCount)
        {
            int index = shipCardViews.Count;
            shipCardViews.Add(CreateShipCard(cardsContainerRect, index));
        }

        for (int i = 0; i < shipCardViews.Count; i++)
        {
            if (shipCardViews[i].Root != null)
            {
                shipCardViews[i].Root.SetActive(i < shipCount);
            }
        }
    }

    /// <summary>
    /// Карточки корпусов растягиваются по доступной рамке (3 колонки, крупные ячейки под
    /// большую иконку). Размер считается от реального прямоугольника контейнера, поэтому
    /// не зависит от разрешения экрана.
    /// </summary>
    private void EnsureShipsScrollView(RectTransform shipsFrame, RectTransform cardsRect)
    {
        if (shipsFrame == null || cardsRect == null) return;

        Transform existingVp = shipsFrame.Find("ShipsViewport");
        RectTransform shipsViewport = existingVp as RectTransform;
        if (shipsViewport == null)
        {
            shipsViewport = new GameObject("ShipsViewport", typeof(RectTransform), typeof(Image), typeof(Mask)).GetComponent<RectTransform>();
            shipsViewport.SetParent(shipsFrame, false);
        }
        MenuTheme.SetAnchoredRect(shipsViewport, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-24f, -40f));

        Image vpImg = shipsViewport.GetComponent<Image>() ?? shipsViewport.gameObject.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0.01f);
        vpImg.raycastTarget = true;

        Mask mask = shipsViewport.GetComponent<Mask>() ?? shipsViewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        if (cardsRect.parent != shipsViewport)
        {
            cardsRect.SetParent(shipsViewport, false);
        }
        cardsRect.anchorMin = new Vector2(0f, 1f);
        cardsRect.anchorMax = new Vector2(1f, 1f);
        cardsRect.pivot = new Vector2(0.5f, 1f);
        cardsRect.anchoredPosition = Vector2.zero;
        cardsRect.sizeDelta = new Vector2(0f, 0f);

        ContentSizeFitter fitter = cardsRect.GetComponent<ContentSizeFitter>() ?? cardsRect.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GridLayoutGroup grid = cardsRect.GetComponent<GridLayoutGroup>() ?? cardsRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(196f, 152f);
        grid.spacing = new Vector2(10f, 10f);
        grid.padding = new RectOffset(2, 2, 4, 10);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperLeft;

        // Permanently visible sleek vertical scrollbar on right edge so player always sees scroll affordance
        Transform existingSb = shipsFrame.Find("ShipsScrollbar");
        Scrollbar scrollbar;
        if (existingSb == null)
        {
            GameObject sbGo = new GameObject("ShipsScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            sbGo.transform.SetParent(shipsFrame, false);
            RectTransform sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-16f, 14f);
            sbRt.offsetMax = new Vector2(-6f, -42f);
            Image sbTrack = sbGo.GetComponent<Image>();
            sbTrack.color = new Color(0.06f, 0.14f, 0.22f, 0.90f);
            MenuTheme.EnsureBorder(sbGo, new Color(0.24f, 0.58f, 0.78f, 0.65f), 1f);

            GameObject handleArea = new GameObject("Sliding Area", typeof(RectTransform));
            handleArea.transform.SetParent(sbGo.transform, false);
            MenuTheme.SetAnchoredRect(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(1f, 1f), new Vector2(-1f, -1f));
            GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea.transform, false);
            Image handleImg = handleGo.GetComponent<Image>();
            handleImg.color = new Color(0.32f, 0.86f, 1f, 0.92f);
            RectTransform handleRt = handleGo.GetComponent<RectTransform>();
            handleRt.sizeDelta = Vector2.zero;

            scrollbar = sbGo.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRt;
            scrollbar.targetGraphic = handleImg;
        }
        else
        {
            scrollbar = existingSb.GetComponent<Scrollbar>();
        }

        ScrollRect shipsScroll = shipsViewport.GetComponent<ScrollRect>() ?? shipsViewport.gameObject.AddComponent<ScrollRect>();
        shipsScroll.horizontal = false;
        shipsScroll.vertical = true;
        shipsScroll.viewport = shipsViewport;
        shipsScroll.content = cardsRect;
        shipsScroll.verticalScrollbar = scrollbar;
        shipsScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        shipsScroll.movementType = ScrollRect.MovementType.Clamped;
        shipsScroll.inertia = true;
        shipsScroll.decelerationRate = 0.135f;
        shipsScroll.scrollSensitivity = 38f;
    }

    private void LayoutShipCards(int shipCount)
    {
        if (cardsContainerRect == null)
        {
            return;
        }

        GridLayoutGroup grid = cardsContainerRect.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            return;
        }

        const int columns = 3;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.childAlignment = TextAnchor.UpperLeft;
        if (grid.spacing.x <= 0f)
        {
            grid.spacing = new Vector2(10f, 10f);
        }

        RectTransform vpRect = cardsContainerRect.parent as RectTransform;
        Rect containerRect = vpRect != null && vpRect.rect.width > 40f ? vpRect.rect : cardsContainerRect.rect;
        float cellWidth = containerRect.width > 40f
            ? (containerRect.width - grid.padding.left - grid.padding.right - grid.spacing.x * (columns - 1)) / columns
            : 196f;
        // Show ~2.45 rows inside viewport so the 3rd row peeks cleanly as a scroll cue without clipping outside ShipsFrame
        float cellHeight = containerRect.height > 40f
            ? Mathf.Clamp((containerRect.height - grid.padding.top - grid.spacing.y * 2f) / 2.45f, 138f, 178f)
            : 156f;

        cellWidth = Mathf.Clamp(cellWidth, 136f, 420f);
        grid.cellSize = new Vector2(cellWidth, cellHeight);

        // Иконка занимает верхнюю половину карточки и растёт вместе с ней.
        float iconSize = Mathf.Clamp(cellHeight * 0.5f, 56f, 150f);
        for (int i = 0; i < shipCardViews.Count; i++)
        {
            RectTransform iconRect = shipCardViews[i] != null ? shipCardViews[i].IconRect : null;
            if (iconRect != null)
            {
                iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            }
        }
    }

    private void ShowShipTooltipForIndex(int cardIndex)
    {
        if (hangarShips == null || cardIndex < 0 || cardIndex >= hangarShips.Count)
        {
            HideShipTooltip();
            return;
        }

        RectTransform source = cardIndex < shipCardViews.Count && shipCardViews[cardIndex] != null
            ? shipCardViews[cardIndex].Rect
            : null;
        ShowShipTooltip(hangarShips[cardIndex], source);
    }

    /// <summary>Подробности корпуса по наведению: описание, состав и характеристики.</summary>
    private void ShowShipTooltip(ShipDataSO ship, RectTransform sourceRect)
    {
        if (ship == null || CurrentPage != StartMenuPage.Hangar)
        {
            HideShipTooltip();
            return;
        }

        EnsureShipTooltip();
        if (shipTooltipRect == null)
        {
            return;
        }

        bool unlocked = MetaProgressionService.IsShipUnlocked(ship);
        shipTooltipRect.gameObject.SetActive(true);
        shipTooltipRect.SetAsLastSibling();

        Outline outline = shipTooltipRect.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = unlocked ? ship.accentColor : MenuTheme.GoldAccentColor;
        }

        if (shipTooltipIcon != null)
        {
            shipTooltipIcon.sprite = ship.shipIcon;
            shipTooltipIcon.enabled = ship.shipIcon != null;
            shipTooltipIcon.color = !unlocked
                ? new Color(0.30f, 0.32f, 0.37f, 0.55f)
                : Color.white;
        }

        if (shipTooltipTitleText != null)
        {
            shipTooltipTitleText.text = SpaceCombatLocalizationService.TranslateDisplayName(ship.displayName, GameSettingsService.IsRussian);
            shipTooltipTitleText.color = unlocked ? ship.accentColor : new Color(0.62f, 0.66f, 0.72f, 1f);
        }

        if (shipTooltipSubtitleText != null)
        {
            string role = getShipRoleText != null ? getShipRoleText(ship) : string.Empty;
            shipTooltipSubtitleText.text = unlocked
                ? (GetShipClassText(ship) + (string.IsNullOrWhiteSpace(role) ? string.Empty : "  •  " + role))
                : (GameSettingsService.IsRussian ? "КОРПУС ЗАБЛОКИРОВАН" : "HULL LOCKED");
            shipTooltipSubtitleText.color = unlocked ? MenuTheme.SubtitleColor : MenuTheme.GoldAccentColor;
        }

        if (shipTooltipBodyText != null)
        {
            shipTooltipBodyText.text = unlocked
                ? BuildShipTooltipBody(ship)
                : MetaProgressionService.GetUnlockQuestText(ship, GameSettingsService.IsRussian);
        }

        if (shipTooltipLoadoutGrid != null)
        {
            ShipLoadoutSummaryView.PopulateLoadoutChips(shipTooltipLoadoutGrid, unlocked ? ship : null, Localize, squareSprite, 8);
        }
        if (shipTooltipSkillText != null)
        {
            string baseLine = unlocked ? BuildTooltipSkillAndHangarLine(ship) : string.Empty;
            string passive = unlocked ? HullPassiveService.GetPassiveSummary(ship, GameSettingsService.IsRussian) : string.Empty;
            shipTooltipSkillText.text = string.IsNullOrEmpty(passive)
                ? baseLine
                : baseLine + "\n<color=#5CE6FF>" + passive + "</color>";
        }

        ResizeShipTooltipToContent();
        MenuTheme.PositionTooltipSmart(shipTooltipRect, sourceRect);
    }

    private void HideShipTooltip()
    {
        if (shipTooltipRect != null)
        {
            shipTooltipRect.gameObject.SetActive(false);
        }
    }

    private string BuildShipTooltipBody(ShipDataSO ship)
    {
        System.Text.StringBuilder builder = new System.Text.StringBuilder(256);
        string description = getShipDescriptionText != null ? getShipDescriptionText(ship) : string.Empty;
        if (!string.IsNullOrWhiteSpace(description))
        {
            builder.Append(description.Trim()).Append('\n');
        }

        builder.Append(BuildShipStatsText(ship));
        return builder.ToString();
    }

    private string BuildTooltipSkillAndHangarLine(ShipDataSO ship)
    {
        string skillLabel = ShipLoadoutSummaryView.GetAbilityLabel(ship, Localize);
        string hangarLabel = Localize("loadout_drone") + ": " + (ship.companionDroneEnabled
            ? ship.startingDroneCount + "/" + Mathf.Max(ship.startingDroneCount, ship.maxDroneSlots) + (ship.spawnSupportCorvette ? " + КОРВЕТ" : string.Empty)
            : Localize("drone_none"));
        return Localize("loadout_ability") + ": " + skillLabel + "\n" + hangarLabel;
    }

    private string BuildShipStatsText(ShipDataSO ship)
    {
        return Localize("stat_shield") + ": " + Mathf.RoundToInt(ship.maxShield) +
               "   " + Localize("stat_armor") + ": " + Mathf.RoundToInt(ship.maxArmor) +
               "   " + Localize("stat_hull") + ": " + Mathf.RoundToInt(ship.maxHull) +
               "\n" + Localize("stat_speed") + ": " + ship.maxSpeed.ToString("0.0") +
               "   " + Localize("stat_capacitor") + ": " + Mathf.RoundToInt(ship.capacitor) +
               "   " + Localize("stat_recharge") + ": " + ship.capacitorRechargeTime.ToString("0") + "s";
    }

    /// <summary>Высота тултипа подстраивается под текст, чтобы описание не вылезало за рамку.</summary>
    private void ResizeShipTooltipToContent()
    {
        if (shipTooltipRect == null || shipTooltipBodyText == null)
        {
            return;
        }

        const float width = 380f;
        const float headerHeight = 88f;
        const float bottomPadding = 14f;

        shipTooltipBodyText.ForceMeshUpdate();
        float bodyHeight = Mathf.Max(48f, shipTooltipBodyText.preferredHeight + 6f);
        float height = Mathf.Clamp(headerHeight + 170f + 44f + bodyHeight + bottomPadding, 340f, 460f);

        shipTooltipRect.sizeDelta = new Vector2(width, height);
        if (shipTooltipLoadoutGrid != null)
        {
            MenuTheme.SetAnchoredRect(
                shipTooltipLoadoutGrid as RectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -98f), new Vector2(-12f, -260f));
        }
        if (shipTooltipSkillText != null)
        {
            MenuTheme.SetAnchoredRect(
                shipTooltipSkillText.rectTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(14f, -266f), new Vector2(-14f, -310f));
        }
        MenuTheme.SetAnchoredRect(
            shipTooltipBodyText.rectTransform,
            Vector2.zero,
            Vector2.one,
            new Vector2(14f, bottomPadding),
            new Vector2(-14f, -(height - bodyHeight - bottomPadding)));
    }

    private void EnsureShipTooltip()
    {
        if (shipTooltipRect != null)
        {
            return;
        }

        Transform parent = startMenuObject != null ? startMenuObject.transform : null;
        if (parent == null)
        {
            return;
        }

        GameObject tooltipObject = new GameObject("ShipTooltip", typeof(RectTransform), typeof(Image));
        tooltipObject.transform.SetParent(parent, false);
        shipTooltipRect = tooltipObject.GetComponent<RectTransform>();
        shipTooltipRect.anchorMin = new Vector2(0f, 1f);
        shipTooltipRect.anchorMax = new Vector2(0f, 1f);
        shipTooltipRect.pivot = new Vector2(0f, 1f);
        shipTooltipRect.sizeDelta = new Vector2(380f, 260f);

        Image background = tooltipObject.GetComponent<Image>();
        background.color = new Color(0.03f, 0.06f, 0.08f, 0.98f);
        background.raycastTarget = false;
        MenuTheme.EnsureOutline(tooltipObject, MenuTheme.AccentFrameOutline, 1.6f);

        Image iconBox = MenuTheme.CreateImage("IconBox", tooltipObject.transform, new Color(0.02f, 0.045f, 0.08f, 0.9f), squareSprite);
        iconBox.raycastTarget = false;
        MenuTheme.SetAnchoredRect(iconBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -84f), new Vector2(84f, -16f));
        MenuTheme.EnsureOutline(iconBox.gameObject, MenuTheme.PrimaryFrameOutline, 1.2f);

        shipTooltipIcon = MenuTheme.CreateImage("Icon", iconBox.transform, Color.white, null);
        shipTooltipIcon.raycastTarget = false;
        shipTooltipIcon.preserveAspect = true;
        MenuTheme.SetAnchoredRect(shipTooltipIcon.rectTransform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f));

        shipTooltipTitleText = MenuTheme.CreateText("Title", tooltipObject.transform, string.Empty, 18, FontStyles.Bold, MenuTheme.TitleColor);
        shipTooltipTitleText.alignment = TextAlignmentOptions.TopLeft;
        shipTooltipTitleText.overflowMode = TextOverflowModes.Ellipsis;
        MenuTheme.SetAnchoredRect(shipTooltipTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(96f, -42f), new Vector2(-16f, -16f));

        shipTooltipSubtitleText = MenuTheme.CreateText("Subtitle", tooltipObject.transform, string.Empty, 12, FontStyles.Bold, MenuTheme.SubtitleColor);
        shipTooltipSubtitleText.alignment = TextAlignmentOptions.TopLeft;
        shipTooltipSubtitleText.overflowMode = TextOverflowModes.Ellipsis;
        MenuTheme.SetAnchoredRect(shipTooltipSubtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(96f, -66f), new Vector2(-16f, -44f));

        GameObject slotGridObject = new GameObject("LoadoutSlots", typeof(RectTransform), typeof(GridLayoutGroup));
        slotGridObject.transform.SetParent(tooltipObject.transform, false);
        shipTooltipLoadoutGrid = slotGridObject.transform;
        GridLayoutGroup slotGrid = slotGridObject.GetComponent<GridLayoutGroup>();
        slotGrid.cellSize = new Vector2(170f, 34f);
        slotGrid.spacing = new Vector2(6f, 5f);
        slotGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        slotGrid.constraintCount = 2;
        slotGrid.childAlignment = TextAnchor.UpperLeft;

        shipTooltipSkillText = MenuTheme.CreateText("SkillAndHangar", tooltipObject.transform, string.Empty, 11, FontStyles.Bold, MenuTheme.GoldAccentColor);
        shipTooltipSkillText.alignment = TextAlignmentOptions.TopLeft;
        shipTooltipSkillText.textWrappingMode = TextWrappingModes.Normal;
        shipTooltipSkillText.overflowMode = TextOverflowModes.Ellipsis;

        shipTooltipBodyText = MenuTheme.CreateText("Body", tooltipObject.transform, string.Empty, 12, FontStyles.Normal, MenuTheme.BodyTextColor);
        shipTooltipBodyText.alignment = TextAlignmentOptions.TopLeft;
        shipTooltipBodyText.textWrappingMode = TextWrappingModes.Normal;
        shipTooltipBodyText.overflowMode = TextOverflowModes.Ellipsis;
        MenuTheme.SetAnchoredRect(shipTooltipBodyText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -88f));

        tooltipObject.SetActive(false);
    }

    private ShipSlotCardView CreateShipCard(RectTransform parent, int index)
    {
        Image bg = MenuTheme.CreateImage("ShipCard_" + index, parent, MenuTheme.ButtonBg, squareSprite);
        Outline outline = MenuTheme.EnsureOutline(bg.gameObject, MenuTheme.PrimaryFrameOutline, 1.5f);
        Button button = bg.gameObject.AddComponent<Button>();
        MenuTheme.ConfigureButtonStyle(button, bg);
        MenuTheme.EnsureButtonAnimator(bg.gameObject);
        int capturedIndex = index;
        button.onClick.AddListener(() => OnShipSelected?.Invoke(capturedIndex));

        // Карточка стала «витриной» корпуса: крупная иконка и пара коротких строк.
        // Полное описание и характеристики показывает тултип при наведении,
        // поэтому длинный текст больше не вылезает за рамку.
        Image icon = MenuTheme.CreateImage("Icon", bg.transform, Color.white, null);
        RectTransform iconRt = icon.rectTransform;
        iconRt.anchorMin = new Vector2(0.5f, 1f);
        iconRt.anchorMax = new Vector2(0.5f, 1f);
        iconRt.pivot = new Vector2(0.5f, 1f);
        iconRt.anchoredPosition = new Vector2(0f, -10f);
        iconRt.sizeDelta = new Vector2(104f, 104f);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        TMP_Text title = MenuTheme.CreateText("Title", bg.transform, "-", 17, FontStyles.Bold, MenuTheme.TitleColor);
        title.alignment = TextAlignmentOptions.Center;
        title.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform titleRt = title.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0f);
        titleRt.anchorMax = new Vector2(1f, 0f);
        titleRt.pivot = new Vector2(0.5f, 0f);
        titleRt.anchoredPosition = new Vector2(0f, 34f);
        titleRt.sizeDelta = new Vector2(-18f, 24f);

        TMP_Text role = MenuTheme.CreateText("Role", bg.transform, "-", 12, FontStyles.Normal, MenuTheme.MutedTextColor);
        role.alignment = TextAlignmentOptions.Center;
        role.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform roleRt = role.rectTransform;
        roleRt.anchorMin = new Vector2(0f, 0f);
        roleRt.anchorMax = new Vector2(1f, 0f);
        roleRt.pivot = new Vector2(0.5f, 0f);
        roleRt.anchoredPosition = new Vector2(0f, 12f);
        roleRt.sizeDelta = new Vector2(-18f, 20f);

        EventTrigger hover = EnsureShipCardHover(bg.gameObject, index);

        return new ShipSlotCardView
        {
            Root = bg.gameObject,
            Rect = bg.rectTransform,
            Background = bg,
            Icon = icon,
            IconRect = iconRt,
            Title = title,
            Role = role,
            Button = button,
            Outline = outline,
            Hover = hover
        };
    }

    private ShipSlotCardView BindShipCard(Transform card, int index)
    {
        if (card == null)
        {
            return null;
        }

        Image bg = card.GetComponent<Image>();
        Outline outline = MenuTheme.GetOrAddComponent<Outline>(card.gameObject);
        Button button = MenuTheme.GetOrAddComponent<Button>(card.gameObject);
        MenuTheme.ConfigureButtonStyle(button, bg);
        MenuTheme.EnsureButtonAnimator(card.gameObject);
        int capturedIndex = index;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => OnShipSelected?.Invoke(capturedIndex));

        TMP_Text roleText = FindText(card, "Role");
        if (roleText == null)
        {
            // Совместимость с прежней разметкой, где вторая строка называлась Stats.
            roleText = FindText(card, "Stats");
        }

        Image icon = FindImage(card, "Icon");
        return new ShipSlotCardView
        {
            Root = card.gameObject,
            Rect = card.GetComponent<RectTransform>(),
            Background = bg,
            Icon = icon,
            IconRect = icon != null ? icon.rectTransform : null,
            Title = FindText(card, "Title"),
            Role = roleText,
            Button = button,
            Outline = outline,
            Hover = EnsureShipCardHover(card.gameObject, index)
        };
    }

    /// <summary>
    /// Наведение на карточку корпуса показывает подробную подсказку, уход курсора — скрывает.
    /// Индекс карточки фиксирован при создании, поэтому соответствует порядку списка кораблей.
    /// </summary>
    private EventTrigger EnsureShipCardHover(GameObject target, int cardIndex)
    {
        if (target == null)
        {
            return null;
        }

        EventTrigger trigger = MenuTheme.GetOrAddComponent<EventTrigger>(target);
        trigger.triggers.Clear();
        AddShipCardHoverEntry(trigger, EventTriggerType.PointerEnter, () => ShowShipTooltipForIndex(cardIndex));
        AddShipCardHoverEntry(trigger, EventTriggerType.PointerExit, HideShipTooltip);
        return trigger;
    }

    private static void AddShipCardHoverEntry(EventTrigger trigger, EventTriggerType eventType, UnityEngine.Events.UnityAction callback)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(_ => callback());
        trigger.triggers.Add(entry);
    }

    private void RefreshTexts(bool canContinue, bool useVirtualJoystick)
    {
        if (mainMenuTitleText != null) mainMenuTitleText.text = Localize("main_title");
        if (mainMenuSubtitleText != null) mainMenuSubtitleText.text = Localize("main_subtitle");
        if (mainNavHeaderText != null) mainNavHeaderText.text = Localize("main_nav_title");
        if (mainActiveShipHeaderText != null) mainActiveShipHeaderText.text = Localize("main_ship_preview");
        if (mainControlsHeaderText != null) mainControlsHeaderText.text = Localize("main_controls_title");
        if (mainControlsBodyText != null) mainControlsBodyText.text = Localize("controls_summary");

        if (continueButtonView != null)
        {
            if (continueButtonView.Label != null) continueButtonView.Label.text = Localize("menu_continue");
            if (continueButtonView.Rect != null) continueButtonView.Rect.gameObject.SetActive(canContinue);
        }
        if (newGameButtonView != null && newGameButtonView.Rect != null)
        {
            newGameButtonView.Rect.anchoredPosition = new Vector2(0f, canContinue ? -162f : -92f);
        }
        if (selectShipButtonView != null && selectShipButtonView.Rect != null)
        {
            selectShipButtonView.Rect.anchoredPosition = new Vector2(0f, canContinue ? -232f : -162f);
            if (selectShipButtonView.Label != null)
            {
                selectShipButtonView.Label.text = GameSettingsService.IsRussian ? "ВЫБРАТЬ КОРАБЛЬ" : "SELECT SHIP";
            }
        }
        if (settingsMenuButtonView != null && settingsMenuButtonView.Rect != null)
        {
            settingsMenuButtonView.Rect.anchoredPosition = new Vector2(0f, canContinue ? -372f : -302f);
        }
        if (brigadeModeButtonView != null)
        {
            if (brigadeModeButtonView.Rect != null)
            {
                brigadeModeButtonView.Rect.anchoredPosition = new Vector2(0f, canContinue ? -302f : -232f);
            }
            if (brigadeModeButtonView.Label != null)
            {
                brigadeModeButtonView.Label.text = GameSettingsService.IsRussian ? "ВЫЖИВАНИЕ" : "SURVIVAL";
            }
        }
        if (mainActiveShipSelectHintText != null)
        {
            mainActiveShipSelectHintText.text = GameSettingsService.IsRussian ? "СМЕНИТЬ КОРАБЛЬ >" : "CHANGE SHIP >";
        }
        if (newGameButtonView != null && newGameButtonView.Label != null) newGameButtonView.Label.text = Localize("menu_new_game");
        if (settingsMenuButtonView != null && settingsMenuButtonView.Label != null) settingsMenuButtonView.Label.text = Localize("menu_settings");
        if (exitButtonView != null && exitButtonView.Label != null) exitButtonView.Label.text = Localize("menu_exit");

        if (hangarTitleText != null) hangarTitleText.text = Localize("hangar_title");
        if (hangarSubtitleText != null) hangarSubtitleText.text = Localize("hangar_subtitle");
        if (hangarShipsHeaderText != null) hangarShipsHeaderText.text = Localize("hangar_ships_list");
        if (hangarStatsHeaderText != null) hangarStatsHeaderText.text = Localize("hangar_stats");
        if (hangarLoadoutHeaderText != null) hangarLoadoutHeaderText.text = Localize("hangar_loadout");
        if (hangarBackButtonView != null && hangarBackButtonView.Label != null) hangarBackButtonView.Label.text = Localize("back");
        if (hangarStartButtonView != null && hangarStartButtonView.Label != null) hangarStartButtonView.Label.text = Localize("start_operation");

        if (hangarHintText != null)
        {
            hangarHintText.text = useVirtualJoystick ? Localize("hangar_hint_mobile") : Localize("hangar_hint_desktop");
        }
    }

    private void UpdateVisuals(IReadOnlyList<ShipDataSO> ships, int selectedShipIndex, bool useVirtualJoystick)
    {
        if (ships == null || ships.Count == 0)
        {
            return;
        }

        int clampedIndex = Mathf.Clamp(selectedShipIndex, 0, ships.Count - 1);
        ShipDataSO ship = ships[clampedIndex];
        if (ship == null)
        {
            for (int k = 0; k < ships.Count; k++)
            {
                if (ships[k] != null)
                {
                    ship = ships[k];
                    clampedIndex = k;
                    break;
                }
            }
        }
        if (ship != null)
        {
            string role = getShipRoleText != null ? getShipRoleText(ship) : string.Empty;
            string description = getShipDescriptionText != null ? getShipDescriptionText(ship) : string.Empty;
            string classLabel = GetShipClassText(ship);
            string compactLoadout = ShipLoadoutSummaryView.BuildCompactLoadoutLine(ship, Localize);
            string formattedStats = BuildShipStatsText(ship);

            if (mainActiveShipPreview != null)
            {
                mainActiveShipPreview.sprite = ship.shipIcon;
                mainActiveShipPreview.color = ship.shipIcon != null ? Color.white : ship.accentColor;
            }
            if (mainActiveShipNameText != null)
            {
                mainActiveShipNameText.text = SpaceCombatLocalizationService.TranslateDisplayName(ship.displayName, GameSettingsService.IsRussian);
                mainActiveShipNameText.color = ship.accentColor;
            }
            if (mainActiveShipRoleText != null) mainActiveShipRoleText.text = classLabel + " • " + role;
            if (mainActiveShipStatsText != null) mainActiveShipStatsText.text = formattedStats + "\n" + compactLoadout;
            ShipLoadoutSummaryView.PopulateLoadoutChips(mainLoadoutGrid, ship, Localize, squareSprite, 8);

            if (hangarPreviewImage != null)
            {
                hangarPreviewImage.sprite = ship.shipIcon;
                hangarPreviewImage.color = ship.shipIcon != null ? Color.white : ship.accentColor;
            }
            if (hangarShipNameText != null)
            {
                hangarShipNameText.text = SpaceCombatLocalizationService.TranslateDisplayName(ship.displayName, GameSettingsService.IsRussian);
                hangarShipNameText.color = ship.accentColor;
            }
            if (hangarShipClassText != null) hangarShipClassText.text = classLabel;
            if (hangarShipRoleText != null) hangarShipRoleText.text = role;
            if (hangarShipMetaText != null) hangarShipMetaText.text = compactLoadout;
            if (hangarDescriptionText != null) hangarDescriptionText.text = description;
            if (hangarStatsText != null)
            {
                string passiveLine = HullPassiveService.GetPassiveSummary(ship, GameSettingsService.IsRussian);
                hangarStatsText.text = string.IsNullOrEmpty(passiveLine)
                    ? formattedStats
                    : formattedStats + "\n<color=#5CE6FF>" + passiveLine + "</color>";
            }
            UpdateHangarSkillSelector(ship);
            ShipLoadoutSummaryView.PopulateLoadoutChips(hangarLoadoutGrid, ship, Localize, squareSprite, 8);

            if (hangarStartButtonView != null)
            {
                if (hangarStartButtonView.Background != null)
                {
                    hangarStartButtonView.Background.color = Color.Lerp(MenuTheme.ButtonBg, ship.accentColor, 0.35f);
                }
                if (hangarStartButtonView.Label != null)
                {
                    hangarStartButtonView.Label.text = Localize("start_operation") + ": " + ship.displayName.ToUpperInvariant();
                }
            }
        }

        int cardCount = Mathf.Min(shipCardViews.Count, ships.Count);
        for (int i = 0; i < cardCount; i++)
        {
            ShipDataSO cardShip = ships[i];
            ShipSlotCardView card = shipCardViews[i];
            if (cardShip == null || card == null)
            {
                continue;
            }

            bool isUnlocked = MetaProgressionService.IsShipUnlocked(cardShip);
            bool isSelected = i == clampedIndex;
            if (card.Button != null) card.Button.interactable = isUnlocked;
            if (card.Background != null)
            {
                card.Background.color = !isUnlocked
                    ? new Color(0.11f, 0.13f, 0.16f, 0.88f)
                    : (isSelected ? Color.Lerp(MenuTheme.PrimaryFrameBg, cardShip.accentColor, 0.28f) : MenuTheme.ButtonBg);
            }
            if (card.Outline != null)
            {
                card.Outline.effectColor = !isUnlocked
                    ? new Color(0.36f, 0.40f, 0.46f, 0.85f)
                    : (isSelected ? cardShip.accentColor : MenuTheme.PrimaryFrameOutline);
                card.Outline.effectDistance = isSelected && isUnlocked ? new Vector2(2.2f, -2.2f) : new Vector2(1.4f, -1.4f);
            }
            if (card.Icon != null)
            {
                card.Icon.sprite = cardShip.shipIcon;
                card.Icon.color = !isUnlocked
                    ? new Color(0.24f, 0.26f, 0.30f, 0.55f)
                    : (cardShip.shipIcon != null ? Color.white : cardShip.accentColor);
            }
            if (card.Title != null)
            {
                card.Title.text = SpaceCombatLocalizationService.TranslateDisplayName(cardShip.displayName, GameSettingsService.IsRussian);
                card.Title.color = !isUnlocked
                    ? new Color(0.58f, 0.62f, 0.68f, 1f)
                    : (isSelected ? cardShip.accentColor : MenuTheme.TitleColor);
            }
            if (card.Role != null)
            {
                if (!isUnlocked)
                {
                    card.Role.text = GameSettingsService.IsRussian ? "ЗАБЛОКИРОВАН" : "LOCKED";
                    card.Role.color = MenuTheme.GoldAccentColor;
                }
                else
                {
                    string cardRole = getShipRoleText != null ? getShipRoleText(cardShip) : string.Empty;
                    card.Role.text = string.IsNullOrWhiteSpace(cardRole)
                        ? GetShipClassText(cardShip)
                        : (GetShipClassText(cardShip) + " • " + cardRole);
                    card.Role.color = isSelected ? MenuTheme.SubtitleColor : MenuTheme.MutedTextColor;
                }
            }
        }

        for (int i = cardCount; i < shipCardViews.Count; i++)
        {
            ShipSlotCardView extra = shipCardViews[i];
            if (extra != null && extra.Background != null)
            {
                extra.Background.gameObject.SetActive(false);
            }
        }

        if (hangarHintText != null)
        {
            hangarHintText.text = useVirtualJoystick ? Localize("hangar_hint_mobile") : Localize("hangar_hint_desktop");
        }
    }

    private string GetShipClassText(ShipDataSO ship)
    {
        bool ru = GameSettingsService.IsRussian;
        switch (ship.shipClass)
        {
            case ShipClass.Light: return ru ? "ЛЁГКИЙ КЛАСС" : "LIGHT CLASS";
            case ShipClass.Destroyer: return ru ? "ЭСМИНЕЦ" : "DESTROYER";
            case ShipClass.Heavy: return ru ? "ТЯЖЁЛЫЙ КЛАСС" : "HEAVY CLASS";
            case ShipClass.Dreadnought: return ru ? "ДРЕДНОУТ" : "DREADNOUGHT";
            default: return ru ? "СРЕДНИЙ КЛАСС" : "MEDIUM CLASS";
        }
    }

    private static SpaceCombatLocalizationService fallbackLoc;

    private string Localize(string key)
    {
        if (localize != null) return localize(key);
        if (fallbackLoc == null) fallbackLoc = new SpaceCombatLocalizationService();
        return fallbackLoc.Localize(key, GameSettingsService.IsRussian);
    }

    private static Image FindImage(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<Image>() : null;
    }

    private static TMP_Text FindText(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    private static int ReadShipHotkey(Keyboard keyboard)
    {
        if (keyboard == null) return -1;
        if (keyboard.digit1Key.wasPressedThisFrame) return 0;
        if (keyboard.digit2Key.wasPressedThisFrame) return 1;
        if (keyboard.digit3Key.wasPressedThisFrame) return 2;
        if (keyboard.digit4Key.wasPressedThisFrame) return 3;
        if (keyboard.digit5Key.wasPressedThisFrame) return 4;
        if (keyboard.digit6Key.wasPressedThisFrame) return 5;
        return -1;
    }

    private void EnsureHangarSkillSelector(RectTransform statsFrame)
    {
        if (statsFrame == null)
        {
            return;
        }

        if (hangarDescriptionText != null)
        {
            hangarDescriptionText.fontSize = 12f;
            MenuTheme.SetAnchoredRect(hangarDescriptionText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -32f), new Vector2(-14f, -64f));
        }

        if (hangarStatsText != null)
        {
            hangarStatsText.fontSize = 12f;
            MenuTheme.SetAnchoredRect(hangarStatsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 74f), new Vector2(-14f, -64f));
        }

        Transform existing = statsFrame.Find("SkillSelector");
        if (existing != null)
        {
            hangarSkillTitleText = FindText(existing, "SkillHeader");
            hangarSkillDescText = FindText(existing, "SkillDesc");
            hangarSkillButtons.Clear();
            Transform rowExisting = existing.Find("SkillButtonsRow");
            if (rowExisting != null)
            {
                for (int i = 0; i < rowExisting.childCount; i++)
                {
                    Transform btnTr = rowExisting.GetChild(i);
                    Image bg = btnTr.GetComponent<Image>();
                    TMP_Text lbl = btnTr.GetComponentInChildren<TMP_Text>(true);
                    if (bg != null && lbl != null)
                    {
                        hangarSkillButtons.Add(new UiButtonView
                        {
                            Rect = btnTr as RectTransform,
                            Background = bg,
                            Label = lbl
                        });
                    }
                }
            }
            return;
        }

        GameObject box = new GameObject("SkillSelector", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(statsFrame, false);
        RectTransform boxRect = box.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(boxRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(10f, 6f), new Vector2(-10f, 70f));
        Image boxBg = box.GetComponent<Image>();
        boxBg.color = new Color(0.04f, 0.08f, 0.14f, 0.85f);
        MenuTheme.EnsureBorder(box, new Color(0.2f, 0.45f, 0.65f, 0.55f), 1.1f);

        hangarSkillTitleText = MenuTheme.CreateText("SkillHeader", box.transform, "-", 11, FontStyles.Bold, MenuTheme.GoldAccentColor);
        hangarSkillTitleText.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(hangarSkillTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -2f), new Vector2(-8f, -20f));

        hangarSkillDescText = MenuTheme.CreateText("SkillDesc", box.transform, "-", 10, FontStyles.Normal, MenuTheme.BodyTextColor);
        hangarSkillDescText.alignment = TextAlignmentOptions.MidlineLeft;
        hangarSkillDescText.textWrappingMode = TextWrappingModes.NoWrap;
        hangarSkillDescText.overflowMode = TextOverflowModes.Ellipsis;
        MenuTheme.SetAnchoredRect(hangarSkillDescText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -18f), new Vector2(-8f, -34f));

        GameObject rowGo = new GameObject("SkillButtonsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowGo.transform.SetParent(box.transform, false);
        RectTransform rowRect = rowGo.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(rowRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(6f, 4f), new Vector2(-6f, 28f));
        HorizontalLayoutGroup layout = rowGo.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        hangarSkillButtons.Clear();
        for (int i = 0; i < ShipSkillLoadoutService.SelectableSkills.Length; i++)
        {
            ShipAbilityType skill = ShipSkillLoadoutService.SelectableSkills[i];
            GameObject btnGo = new GameObject("SkillBtn_" + skill, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(rowGo.transform, false);
            Image btnBg = btnGo.GetComponent<Image>();
            btnBg.sprite = squareSprite;
            btnBg.type = Image.Type.Sliced;
            btnBg.color = MenuTheme.ButtonBg;
            MenuTheme.EnsureBorder(btnGo, MenuTheme.ButtonOutline, 1.1f);

            Button btn = btnGo.GetComponent<Button>();
            MenuTheme.ConfigureButtonStyle(btn, btnBg);
            ShipAbilityType capturedSkill = skill;
            btn.onClick.AddListener(() => OnShipSkillSelected?.Invoke(capturedSkill));

            TMP_Text btnLabel = MenuTheme.CreateText("Label", btnGo.transform, ShipSkillLoadoutService.GetSkillShortName(skill, GameSettingsService.IsRussian), 10, FontStyles.Bold, MenuTheme.TitleColor);
            btnLabel.alignment = TextAlignmentOptions.Center;
            btnLabel.raycastTarget = false;
            MenuTheme.SetAnchoredRect(btnLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 1f), new Vector2(-2f, -1f));

            hangarSkillButtons.Add(new UiButtonView
            {
                Rect = btnGo.GetComponent<RectTransform>(),
                Background = btnBg,
                Label = btnLabel
            });
        }
    }

    private void UpdateHangarSkillSelector(ShipDataSO ship)
    {
        if (ship == null || hangarSkillButtons.Count == 0)
        {
            return;
        }

        bool isRu = GameSettingsService.IsRussian;
        ShipSkillLoadoutService.ResolveSkillStats(
            ship,
            out ShipAbilityType activeSkill,
            out string skillName,
            out float cooldown,
            out float capCost);

        if (hangarSkillTitleText != null)
        {
            string prefix = isRu ? "НАВЫК [6]: " : "SKILL [6]: ";
            string statsSuffix = isRu
                ? $"  (КД {cooldown:0.#}с • {Mathf.RoundToInt(capCost)} эн.)"
                : $"  (CD {cooldown:0.#}s • {Mathf.RoundToInt(capCost)} cap)";
            hangarSkillTitleText.text = prefix + skillName + statsSuffix;
            hangarSkillTitleText.color = Color.Lerp(MenuTheme.GoldAccentColor, ship.accentColor, 0.35f);
        }

        if (hangarSkillDescText != null)
        {
            hangarSkillDescText.text = ShipSkillLoadoutService.GetSkillDescription(activeSkill, isRu);
        }

        for (int i = 0; i < hangarSkillButtons.Count && i < ShipSkillLoadoutService.SelectableSkills.Length; i++)
        {
            ShipAbilityType skill = ShipSkillLoadoutService.SelectableSkills[i];
            UiButtonView btnView = hangarSkillButtons[i];
            if (btnView == null)
            {
                continue;
            }

            bool selected = skill == activeSkill;
            if (btnView.Label != null)
            {
                btnView.Label.text = ShipSkillLoadoutService.GetSkillShortName(skill, isRu);
                btnView.Label.color = selected ? Color.white : MenuTheme.MutedTextColor;
            }

            if (btnView.Background != null)
            {
                btnView.Background.color = selected
                    ? Color.Lerp(MenuTheme.PrimaryFrameBg, ship.accentColor, 0.55f)
                    : new Color(0.08f, 0.12f, 0.18f, 0.92f);

                Outline outline = btnView.Background.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = selected ? ship.accentColor : new Color(0.22f, 0.36f, 0.48f, 0.65f);
                }
            }
        }
    }
}
