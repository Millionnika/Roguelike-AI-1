using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Контроллер главного экрана (MainMenuScene).
/// Использует единый StartMenuPresenter и ConfirmationDialogPresenter в современном космическом стиле,
/// единый сервис настроек GameSettingsService и живой UI-фон звёздного неба.
/// </summary>
[DisallowMultipleComponent]
public sealed class MainMenuSharedStartMenuController : MonoBehaviour
{
    [Header("Общее стартовое меню")]
    [Tooltip("Canvas с иерархией StartMenu / UnifiedGameMenu.")]
    [SerializeField] private Canvas menuCanvas;
    [Tooltip("Presenter стартового меню, ангара и настроек.")]
    [SerializeField] private StartMenuPresenter startMenuPresenter;
    [Tooltip("Presenter модального окна подтверждения (выход из игры).")]
    [SerializeField] private ConfirmationDialogPresenter confirmationDialogPresenter;
    [Tooltip("Те же корабли, что назначены в SpaceCombatSceneController GameScene.")]
    [SerializeField] private List<ShipDataSO> availableShips = new List<ShipDataSO>();
    [SerializeField] private string gameSceneName = "GameScene";

    [Header("Фон главного экрана")]
    [SerializeField] private bool enableAnimatedSpaceBackground = true;
    [SerializeField, Min(12)] private int uiStarCount = 72;

    private readonly List<StarNode> uiStars = new List<StarNode>();
    private SpaceCombatLocalizationService localizationService;
    private SpaceCombatUiFactory uiFactory;
    private RectTransform cosmicBackdropRect;
    private int selectedShipIndex;
    private Font uiFont;
    private Sprite squareSprite;

    private struct StarNode
    {
        public RectTransform Rect;
        public Image Image;
        public float Speed;
        public float BaseAlpha;
        public float Phase;
        public Color Tint;
    }

    private void Awake()
    {
        EnsureEventSystem();
        ResolveReferences();
        if (menuCanvas == null || startMenuPresenter == null)
        {
            Debug.LogError("MainMenuSharedStartMenuController: не назначены Canvas или StartMenuPresenter.", this);
            return;
        }

        localizationService = new SpaceCombatLocalizationService();
        uiFactory = new SpaceCombatUiFactory();
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        squareSprite = MenuTheme.GetOrCreateSquareSprite();
        selectedShipIndex = Mathf.Max(0, GameSettingsService.SelectedShipIndex);

        SetupCosmicBackdrop();

        startMenuPresenter.Initialize(
            uiFactory,
            uiFont,
            squareSprite,
            Localize,
            GetShipRoleText,
            GetShipDescriptionText,
            GameSettingsService.FpsOptions);
        startMenuPresenter.Bind(menuCanvas.transform, availableShips);

        // В главном меню делаем подложку полупрозрачной, чтобы звёздный фон хорошо читался по краям.
        Transform dimmer = MenuTheme.FindUiPanel(menuCanvas.transform, "StartMenu")?.Find("Dimmer");
        if (dimmer != null)
        {
            Image dimImg = dimmer.GetComponent<Image>();
            if (dimImg != null)
            {
                dimImg.color = new Color(0.01f, 0.02f, 0.04f, 0.25f);
            }
        }

        EnsureConfirmationDialog();
        WireMenuActions();
        GameSettingsService.ApplyAll();
        RefreshMenu();
        startMenuPresenter.Show();
    }

    private void Update()
    {
        UpdateCosmicBackdrop();

        if (confirmationDialogPresenter != null && confirmationDialogPresenter.IsVisible)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                confirmationDialogPresenter.CancelFromKeyboard();
            }
            return;
        }

        if (startMenuPresenter != null && startMenuPresenter.IsVisible)
        {
            startMenuPresenter.TickInput();
        }
    }

    private void ResolveReferences()
    {
        if (menuCanvas == null)
        {
            menuCanvas = FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        }

        if (startMenuPresenter == null)
        {
            startMenuPresenter = GetComponent<StartMenuPresenter>();
        }

        if (startMenuPresenter == null)
        {
            startMenuPresenter = FindAnyObjectByType<StartMenuPresenter>(FindObjectsInactive.Include);
        }

        if (startMenuPresenter == null)
        {
            startMenuPresenter = gameObject.AddComponent<StartMenuPresenter>();
        }

        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = GetComponent<ConfirmationDialogPresenter>();
        }

        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = FindAnyObjectByType<ConfirmationDialogPresenter>(FindObjectsInactive.Include);
        }

        if (availableShips == null)
        {
            availableShips = new List<ShipDataSO>();
        }

        if (availableShips.Count == 0)
        {
            Debug.LogError("MainMenuSharedStartMenuController: список availableShips пуст.", this);
        }
    }

    private void EnsureConfirmationDialog()
    {
        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = gameObject.AddComponent<ConfirmationDialogPresenter>();
        }

        confirmationDialogPresenter.Initialize(Localize);
        if (menuCanvas != null)
        {
            confirmationDialogPresenter.Bind(menuCanvas.transform);
            confirmationDialogPresenter.Build(menuCanvas.transform, uiFactory, uiFont, squareSprite);
        }
    }

    private void SetupCosmicBackdrop()
    {
        if (!enableAnimatedSpaceBackground || menuCanvas == null)
        {
            return;
        }

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.backgroundColor = new Color(0.012f, 0.022f, 0.045f, 1f);
        }

        Transform existing = menuCanvas.transform.Find("CosmicBackdrop");
        if (existing != null)
        {
            Destroy(existing.gameObject);
        }

        GameObject backdropGo = new GameObject("CosmicBackdrop", typeof(RectTransform));
        backdropGo.transform.SetParent(menuCanvas.transform, false);
        backdropGo.transform.SetAsFirstSibling();
        cosmicBackdropRect = MenuTheme.Stretch(backdropGo);

        Image deepBg = MenuTheme.CreateImage("DeepSpace", backdropGo.transform, new Color(0.012f, 0.024f, 0.048f, 1f), squareSprite);
        deepBg.raycastTarget = false;
        MenuTheme.Stretch(deepBg.gameObject);

        Sprite glowSprite = CreateSoftGlowSprite();
        CreateNebulaGlow(backdropGo.transform, "NebulaLeft", new Vector2(0.18f, 0.72f), new Vector2(680f, 520f), new Color(0.08f, 0.34f, 0.52f, 0.22f), glowSprite);
        CreateNebulaGlow(backdropGo.transform, "NebulaRight", new Vector2(0.84f, 0.26f), new Vector2(740f, 560f), new Color(0.12f, 0.22f, 0.48f, 0.2f), glowSprite);
        CreateNebulaGlow(backdropGo.transform, "NebulaGold", new Vector2(0.55f, 0.55f), new Vector2(520f, 420f), new Color(0.32f, 0.26f, 0.1f, 0.08f), glowSprite);

        uiStars.Clear();
        UnityEngine.Random.State prevState = UnityEngine.Random.state;
        UnityEngine.Random.InitState(4219);
        for (int i = 0; i < uiStarCount; i++)
        {
            Image star = MenuTheme.CreateImage("Star_" + i, backdropGo.transform, Color.white, glowSprite);
            star.raycastTarget = false;
            RectTransform rt = star.rectTransform;
            float size = UnityEngine.Random.Range(2f, 6.5f);
            rt.anchorMin = new Vector2(UnityEngine.Random.Range(0.01f, 0.99f), UnityEngine.Random.Range(0.01f, 0.99f));
            rt.anchorMax = rt.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;

            Color tint = i % 5 == 0
                ? new Color(0.65f, 0.88f, 1f, 1f)
                : i % 7 == 0
                    ? new Color(1f, 0.9f, 0.65f, 1f)
                    : new Color(0.92f, 0.96f, 1f, 1f);

            uiStars.Add(new StarNode
            {
                Rect = rt,
                Image = star,
                Speed = UnityEngine.Random.Range(0.004f, 0.016f),
                BaseAlpha = UnityEngine.Random.Range(0.35f, 0.95f),
                Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                Tint = tint
            });
        }
        UnityEngine.Random.state = prevState;
    }

    private void UpdateCosmicBackdrop()
    {
        if (uiStars.Count == 0)
        {
            return;
        }

        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;
        for (int i = 0; i < uiStars.Count; i++)
        {
            StarNode star = uiStars[i];
            if (star.Rect == null || star.Image == null)
            {
                continue;
            }

            Vector2 anchor = star.Rect.anchorMin;
            anchor.x -= star.Speed * dt;
            if (anchor.x < -0.02f)
            {
                anchor.x = 1.02f;
            }
            star.Rect.anchorMin = anchor;
            star.Rect.anchorMax = anchor;

            float pulse = 0.7f + 0.3f * Mathf.Sin(t * 1.8f + star.Phase);
            Color c = star.Tint;
            c.a = star.BaseAlpha * pulse;
            star.Image.color = c;
        }
    }

    private void WireMenuActions()
    {
        startMenuPresenter.OnContinueRequested = StartGame;
        startMenuPresenter.OnNewGameRequested = () =>
        {
            // «НОВАЯ ИГРА» / «ВЫБРАТЬ КОРАБЛЬ» всегда открывают обычный забег
            // (домашний сектор + карта секторов), поэтому сбрасываем сохранённый
            // режим выживания: иначе он «залипает» в PlayerPrefs и каждый забег
            // стартует в режиме выживания.
            GameSettingsService.ArcaneSurvivalMode = false;
            startMenuPresenter.SetPage(StartMenuPage.Hangar);
        };
        startMenuPresenter.OnSettingsRequested = () => startMenuPresenter.SetPage(StartMenuPage.Settings);
        startMenuPresenter.OnExitRequested = RequestExitConfirmation;
        startMenuPresenter.OnShipSelected = SelectShip;
        startMenuPresenter.OnShipSkillSelected = SelectShipSkill;
        startMenuPresenter.OnStartRunRequested = StartGame;
        startMenuPresenter.OnLanguageToggleRequested = SetLanguageByIndex;
        startMenuPresenter.OnFpsToggleRequested = SetFpsIndex;
        startMenuPresenter.OnMasterVolumeStepRequested = ChangeMasterVolumeStep;
        startMenuPresenter.OnMasterVolumeChangedRequested = SetMasterVolume;
        startMenuPresenter.OnControlModeToggleRequested = SetControlMode;
        startMenuPresenter.OnBackRequested = () => startMenuPresenter.SetPage(StartMenuPage.Main);
    }

    private void RequestExitConfirmation()
    {
        if (confirmationDialogPresenter == null)
        {
            ExitGame();
            return;
        }

        confirmationDialogPresenter.Show(
            Localize("confirm_title"),
            Localize("confirm_exit"),
            ExitGame,
            null);
    }

    private void SelectShip(int index)
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            return;
        }

        selectedShipIndex = Mathf.Clamp(index, 0, availableShips.Count - 1);
        GameSettingsService.SelectedShipIndex = selectedShipIndex;
        RefreshMenu();
    }

    private void SelectShipSkill(ShipAbilityType ability)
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

        ShipSkillLoadoutService.SetSelectedSkill(ship, ability);
        RefreshMenu();
    }

    private void StartGame()
    {
        if (availableShips == null || availableShips.Count == 0 || string.IsNullOrWhiteSpace(gameSceneName))
        {
            return;
        }

        PlayerPrefs.SetInt("space_has_started_run", 1);
        PlayerPrefs.Save();
        GameSettingsService.SelectedShipIndex = Mathf.Clamp(selectedShipIndex, 0, availableShips.Count - 1);
        GameSettingsService.LaunchedFromExternalMenu = true;
        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }

    private void SetLanguageByIndex(int index)
    {
        GameSettingsService.IsRussian = index == 0;
        confirmationDialogPresenter?.RefreshLocalizedTexts();
        RefreshMenu();
    }

    private void SetFpsIndex(int index)
    {
        GameSettingsService.SelectedFpsIndex = index;
        RefreshMenu();
    }

    private void ChangeMasterVolumeStep(int direction)
    {
        GameSettingsService.MasterVolume = GameSettingsService.MasterVolume + Mathf.Sign(direction) * 0.05f;
        RefreshMenu();
    }

    private void SetMasterVolume(float volume)
    {
        GameSettingsService.MasterVolume = volume;
        RefreshMenu();
    }

    private void SetControlMode(int modeIndex)
    {
        GameSettingsService.ControlMode = (ControlSchemeMode)Mathf.Clamp(modeIndex, 0, 2);
        RefreshMenu();
    }

    private void RefreshMenu()
    {
        if (startMenuPresenter == null)
        {
            return;
        }

        selectedShipIndex = availableShips != null && availableShips.Count > 0
            ? Mathf.Clamp(selectedShipIndex, 0, availableShips.Count - 1)
            : 0;

        bool canContinue = availableShips != null && availableShips.Count > 0;
        startMenuPresenter.Refresh(
            availableShips,
            selectedShipIndex,
            canContinue,
            GameSettingsService.IsRussian,
            GameSettingsService.SelectedFpsIndex,
            GameSettingsService.ControlMode == ControlSchemeMode.VirtualJoystick,
            Mathf.RoundToInt(GameSettingsService.MasterVolume * 100f),
            GameSettingsService.ControlMode);
    }

    private string Localize(string key)
    {
        return localizationService != null ? localizationService.Localize(key, GameSettingsService.IsRussian) : key;
    }

    private string GetShipRoleText(ShipDataSO ship)
    {
        return localizationService != null
            ? localizationService.GetShipRoleText(ship, GameSettingsService.IsRussian)
            : string.Empty;
    }

    private string GetShipDescriptionText(ShipDataSO ship)
    {
        return localizationService != null
            ? localizationService.GetShipDescriptionText(ship, GameSettingsService.IsRussian)
            : string.Empty;
    }

    private static void CreateNebulaGlow(Transform parent, string name, Vector2 anchor, Vector2 size, Color color, Sprite sprite)
    {
        Image glow = MenuTheme.CreateImage(name, parent, color, sprite);
        glow.raycastTarget = false;
        RectTransform rt = glow.rectTransform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
    }

    private static Sprite CreateSoftGlowSprite()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float t = Mathf.Clamp01(1f - d / radius);
                float a = t * t;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static void EnsureEventSystem()
    {
        EventSystem[] allEventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        EventSystem eventSystem = null;
        for (int i = 0; i < allEventSystems.Length; i++)
        {
            EventSystem candidate = allEventSystems[i];
            if (candidate == null) continue;
            if (eventSystem == null)
            {
                eventSystem = candidate;
                if (!eventSystem.gameObject.activeSelf) eventSystem.gameObject.SetActive(true);
            }
            else if (candidate.gameObject.activeSelf)
            {
                candidate.enabled = false;
                candidate.gameObject.SetActive(false);
            }
        }
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        if (eventSystem != null && eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private static void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
