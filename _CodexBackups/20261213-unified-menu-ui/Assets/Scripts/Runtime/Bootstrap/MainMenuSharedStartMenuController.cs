using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MainMenuSharedStartMenuController : MonoBehaviour
{
    [Header("Общее стартовое меню")]
    [Tooltip("Canvas с физической иерархией StartMenu, скопированной из GameScene.")]
    [SerializeField] private Canvas menuCanvas;
    [Tooltip("Presenter общего стартового меню.")]
    [SerializeField] private StartMenuPresenter startMenuPresenter;
    [Tooltip("Те же корабли, что назначены в SpaceCombatSceneController GameScene.")]
    [SerializeField] private List<ShipDataSO> availableShips = new List<ShipDataSO>();
    [SerializeField] private string gameSceneName = "GameScene";

    private readonly int[] fpsOptions = { 60, 90, 120, 144 };
    private const string MasterVolumePrefKey = "space_master_volume";
    private const string SelectedShipPrefKey = "space_selected_ship";
    private const string LanguagePrefKey = "space_language";
    private const string FpsPrefKey = "space_fps_index";

    private SpaceCombatLocalizationService localizationService;
    private SpaceCombatUiFactory uiFactory;
    private int selectedShipIndex;
    private int selectedFpsIndex;
    private float masterVolume;
    private bool isRussian;
    private Font uiFont;
    private Sprite squareSprite;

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
        selectedShipIndex = Mathf.Max(0, PlayerPrefs.GetInt(SelectedShipPrefKey, 0));
        selectedFpsIndex = Mathf.Clamp(PlayerPrefs.GetInt(FpsPrefKey, 2), 0, fpsOptions.Length - 1);
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePrefKey, 1f));
        isRussian = PlayerPrefs.GetInt(LanguagePrefKey, 0) == 0;

        startMenuPresenter.Initialize(
            uiFactory,
            uiFont,
            squareSprite,
            Localize,
            GetShipRoleText,
            GetShipDescriptionText,
            fpsOptions);
        startMenuPresenter.Bind(menuCanvas.transform, availableShips);
        WireMenuActions();
        ApplySettings();
        RefreshMenu();
        startMenuPresenter.Show();
    }

    private void Update()
    {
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
            startMenuPresenter = gameObject.AddComponent<StartMenuPresenter>();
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

    private void WireMenuActions()
    {
        startMenuPresenter.OnContinueRequested = StartGame;
        startMenuPresenter.OnNewGameRequested = () => startMenuPresenter.SetPage(StartMenuPage.Hangar);
        startMenuPresenter.OnSettingsRequested = () => startMenuPresenter.SetPage(StartMenuPage.Settings);
        startMenuPresenter.OnExitRequested = ExitGame;
        startMenuPresenter.OnShipSelected = SelectShip;
        startMenuPresenter.OnStartRunRequested = StartGame;
        startMenuPresenter.OnLanguageToggleRequested = SetLanguageByIndex;
        startMenuPresenter.OnFpsToggleRequested = SetFpsIndex;
        startMenuPresenter.OnMasterVolumeStepRequested = ChangeMasterVolumeStep;
        startMenuPresenter.OnBackRequested = () => startMenuPresenter.SetPage(StartMenuPage.Main);
    }

    private void SelectShip(int index)
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            return;
        }

        selectedShipIndex = Mathf.Clamp(index, 0, availableShips.Count - 1);
        PlayerPrefs.SetInt(SelectedShipPrefKey, selectedShipIndex);
        PlayerPrefs.Save();
        RefreshMenu();
    }

    private void StartGame()
    {
        if (availableShips == null || availableShips.Count == 0 || string.IsNullOrWhiteSpace(gameSceneName))
        {
            return;
        }

        PlayerPrefs.SetInt(SelectedShipPrefKey, Mathf.Clamp(selectedShipIndex, 0, availableShips.Count - 1));
        PlayerPrefs.Save();
        SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }

    private void SetLanguageByIndex(int index)
    {
        isRussian = index == 0;
        PlayerPrefs.SetInt(LanguagePrefKey, isRussian ? 0 : 1);
        PlayerPrefs.Save();
        RefreshMenu();
    }

    private void SetFpsIndex(int index)
    {
        selectedFpsIndex = Mathf.Clamp(index, 0, fpsOptions.Length - 1);
        PlayerPrefs.SetInt(FpsPrefKey, selectedFpsIndex);
        PlayerPrefs.Save();
        ApplySettings();
        RefreshMenu();
    }

    private void ChangeMasterVolumeStep(int direction)
    {
        masterVolume = Mathf.Clamp01(masterVolume + Mathf.Sign(direction) * 0.05f);
        PlayerPrefs.SetFloat(MasterVolumePrefKey, masterVolume);
        PlayerPrefs.Save();
        ApplySettings();
        RefreshMenu();
    }

    private void ApplySettings()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fpsOptions[Mathf.Clamp(selectedFpsIndex, 0, fpsOptions.Length - 1)];
        AudioListener.volume = masterVolume;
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
        startMenuPresenter.Refresh(
            availableShips,
            selectedShipIndex,
            false,
            isRussian,
            selectedFpsIndex,
            false,
            Mathf.RoundToInt(masterVolume * 100f));
    }

    private string Localize(string key)
    {
        return localizationService != null ? localizationService.Localize(key, isRussian) : key;
    }

    private string GetShipRoleText(ShipDataSO ship)
    {
        return localizationService != null
            ? localizationService.GetShipRoleText(ship, isRussian)
            : string.Empty;
    }

    private string GetShipDescriptionText(ShipDataSO ship)
    {
        return localizationService != null
            ? localizationService.GetShipDescriptionText(ship, isRussian)
            : string.Empty;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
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
