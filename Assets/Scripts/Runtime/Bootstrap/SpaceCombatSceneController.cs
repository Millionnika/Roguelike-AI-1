using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public partial class SpaceCombatSceneController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Inspector: health bar")]
    [SerializeField] private Slider healthBar;
    [Tooltip("Inspector: score text")]
    [SerializeField] private TMP_Text scoreText;
    [Tooltip("Inspector: wave text")]
    [SerializeField] private TMP_Text waveText;
    [Tooltip("Inspector: equipment ui controller")]
    [SerializeField] private EquipmentUIController equipmentUiController;
    [Tooltip("Inspector: slot ui prefab")]
    [SerializeField] private SlotUI slotUiPrefab;
    [Header("Аудио боя")]
    [Tooltip("Компонент, отвечающий за звук выстрелов оружия. Если поле пустое, контроллер найдет компонент на сцене или добавит его автоматически.")]
    [SerializeField] private CombatAudioController combatAudioController;
    [Header("Журнал боя")]
    [Tooltip("Компонент, отвечающий за хранение и отображение журнала боя. Если поле пустое, контроллер найдет компонент на сцене или добавит его автоматически.")]
    [SerializeField] private CombatLogPresenter combatLogPresenter;
    [Header("Камера боя")]
    [Tooltip("Компонент, отвечающий за основную камеру боя: настройку, следование за игроком и zoom. Если поле пустое, контроллер найдет компонент на сцене или добавит его автоматически.")]
    [SerializeField] private CombatCameraController combatCameraController;
    [Header("Локации")]
    [Tooltip("Контроллер run/encounter flow: выбор локаций, завершение encounter, небоевые заглушки и связь с RunManager.")]
    [SerializeField] private EncounterFlowController encounterFlowController;
    [Tooltip("Контроллер runtime-спавна WaveTimelineSO: таймер, волны, паттерны и позиции спавна за экраном.")]
    [SerializeField] private TimelineSpawnController timelineSpawnController;
    [Tooltip("Компонент, создающий и настраивающий вражеские корабли из ShipDataSO. Список врагов остается в SpaceCombatSceneController.")]
    [SerializeField] private EnemySpawner enemySpawner;
    [Tooltip("Компонент, отвечающий за выбор текущей цели, рамку/линию цели и активацию TargetRing на выбранном враге.")]
    [SerializeField] private TargetingController targetingController;
    [Tooltip("Компонент визуализации команды движения: линия к точке и маркер цели. Не влияет на игровую механику движения.")]
    [SerializeField] private MoveCommandVisualController moveCommandVisualController;
    [Tooltip("Компонент системы миникарты: камера, RenderTexture, привязка к панели и обновление позиции.")]
    [SerializeField] private MinimapController minimapController;
    [Header("Фон и параллакс")]
    [Tooltip("Компонент фона и параллакса. Отвечает за слои звезд/туманности, runtime-fallback и обновление фона по позиции игрока.")]
    [SerializeField] private BackgroundController backgroundController;
    [Tooltip("Компонент, создающий корабль игрока, применяющий ShipDataSO, экипировку, слои и прием урона.")]
    [SerializeField] private PlayerShipController playerShipController;
    [Tooltip("Компонент, владеющий runtime-модулями игрока: создание, биндинг HUD-слотов и переключение клавишами/кликом.")]
    [SerializeField] private PlayerModuleController playerModuleController;
    [Header("Боевой HUD")]
    [Tooltip("Компонент отображения боевого HUD: статус игрока, цель, обзор врагов и панель экипировки.")]
    [SerializeField] private CombatHudPresenter combatHudPresenter;
    [Tooltip("Presenter меню паузы: HUD-кнопка, панель паузы и обработка UI-нажатий.")]
    [SerializeField] private PauseMenuPresenter pauseMenuPresenter;
    [Tooltip("Presenter диалога подтверждения: показ вопроса и обработка кнопок Да/Нет.")]
    [SerializeField] private ConfirmationDialogPresenter confirmationDialogPresenter;
    [Tooltip("Presenter экрана поражения: показ панели Game Over и обработка кнопок повтора, меню и выхода.")]
    [SerializeField] private GameOverPresenter gameOverPresenter;
    [Tooltip("Presenter выбора улучшения при повышении уровня. Отвечает за панель, тексты вариантов и UI-ввод выбора.")]
    [SerializeField] private PerkSelectionPresenter perkSelectionPresenter;
    [Tooltip("Компонент прогресса игрока: опыт, повышение уровня, выбор улучшений и блокировка gameplay во время выбора.")]
    [SerializeField] private PlayerProgressionController playerProgressionController;
    [Tooltip("Presenter стартового меню, ангара и настроек. Отвечает за UI, страницы и обработку нажатий меню.")]
    [SerializeField] private StartMenuPresenter startMenuPresenter;
    [Tooltip("Presenter панели выбора следующей локации. Отвечает только за показ вариантов и обработку нажатий UI.")]
    [SerializeField] private EncounterChoicePresenter encounterChoicePresenter;
    [Tooltip("Presenter панели небоевой локации. Отвечает только за показ заглушки и обработку кнопки действия.")]
    [SerializeField] private NonCombatEncounterPresenter nonCombatEncounterPresenter;
    [Tooltip("Presenter панели выбора награды после завершения локации.")]
    [SerializeField] private RewardChoicePresenter rewardChoicePresenter;
    [Tooltip("Inspector: equipment menu controller")]
    [SerializeField] private ModuleInventoryPanelController moduleInventoryPanelController;
    [Tooltip("Включить старый РПГ-инвентарь (по умолчанию выключен — используется новый плотный отсек корабля).")]
    [SerializeField] private bool enableLegacyRpgInventory = false;
    public bool EnableLegacyRpgInventory => enableLegacyRpgInventory;
    [Tooltip("Контроллер применения наград MVP и Scrap.")]
    [SerializeField] private RunRewardController runRewardController;
    [Header("Test Loot")]
    [Tooltip("Тестовый модуль, который гарантированно падает с первого убитого врага нового забега.")]
    [SerializeField] private ModuleDataSO guaranteedFirstKillModuleDrop;
    [Tooltip("Дополнительные тестовые модули, которые падают с первого убитого врага.")]
    [SerializeField] private List<ModuleDataSO> guaranteedFirstKillModuleDrops = new List<ModuleDataSO>();
    [Tooltip("Prefab pickup-object для тестового модуля. Позволяет менять внешний вид лута без изменения кода.")]
    [SerializeField] private GameObject guaranteedFirstKillModulePickupPrefab;
    [Tooltip("Контроллер целей сектора: сбор контейнеров, удержание зоны и сканирование аномалии.")]
    [SerializeField] private SectorObjectiveController sectorObjectiveController;
    [Tooltip("Inspector: shield hit material")]
    [SerializeField] private Material shieldHitMaterial;
    [Tooltip("Если включено, встроенное старт-меню отключается и бой начинается сразу после загрузки сцены.")]
    [SerializeField] private bool startDirectlyFromExternalMenu = true;
    [Tooltip("Имя сцены отдельного главного меню.")]
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";
    [Header("Ссылки сцены")]
    [Tooltip("Единый контейнер сценовых ссылок и runtime-root объектов.")]
    [SerializeField] private CombatSceneReferences combatSceneReferences;
    [Header("Данные")]
    [Tooltip("Список кораблей, доступных игроку для выбора в стартовом меню.")]
    [SerializeField] private List<ShipDataSO> availableShips = new List<ShipDataSO>();
    [Tooltip("Ручной таймлайн для тестирования боя. Используется как резервный вариант, если RunManager не имеет выбранной EncounterSO с WaveTimelineSO.")]
    [SerializeField] public WaveTimelineSO currentTimeline;
    [SerializeField, HideInInspector] private List<EncounterSO> testNextEncounters = new List<EncounterSO>();
    [Header("Фон")]
    [Tooltip("Legacy-настройки слоев фона. Используются только как резерв для BackgroundController, чтобы не потерять старые настройки сцены при переносе.")]
    [SerializeField] private List<BackgroundLayerConfig> backgroundLayers = new List<BackgroundLayerConfig>();
    [Header("Базы и цель сектора")]
    [Tooltip("Префаб пиратской базы.")]
    [SerializeField] private GameObject pirateBasePrefab;
    [Tooltip("Префаб рейдерской базы.")]
    [SerializeField] private GameObject raiderBasePrefab;
    [Tooltip("Минимум вражеских баз в секторе.")]
    [SerializeField, Min(1)] private int minEnemyBasesPerSector = 1;
    [Tooltip("Максимум вражеских баз в секторе.")]
    [SerializeField, Min(1)] private int maxEnemyBasesPerSector = 3;
    [Tooltip("Общий максимум живых врагов в секторе. Новые спавны блокируются, пока число не уменьшится.")]
    [SerializeField, Min(1)] private int maxActiveEnemiesPerSector = 16;
    [Tooltip("Минимальная дистанция спавна вражеских баз от игрока.")]
    [SerializeField, Min(4f)] private float enemyBaseSpawnRadiusMin = 24f;
    [Tooltip("Максимальная дистанция спавна вражеских баз от игрока.")]
    [SerializeField, Min(6f)] private float enemyBaseSpawnRadiusMax = 44f;
    [Tooltip("Минимальная дистанция между вражескими базами внутри сектора.")]
    [SerializeField, Min(6f)] private float enemyBaseMinSeparation = 22f;
    [Tooltip("Дополнительный множитель разведения баз между собой.")]
    [SerializeField, Min(1f)] private float enemyBaseSeparationMultiplier = 1.6f;
    [Tooltip("Отступ от границы экрана, чтобы базы появлялись вне кадра.")]
    [SerializeField, Min(0f)] private float enemyBaseOutOfViewPadding = 12f;
    [Tooltip("Если включено, контроллер перезапишет параметры спавна на каждой базе значениями ниже.")]
    [SerializeField] private bool overrideEnemyBaseSpawnSettings;
    [Tooltip("Сколько врагов спавнит каждая база за один цикл (используется только при override).")]
    [SerializeField, Min(1)] private int enemyBaseSpawnCountPerCycle = 2;
    [Tooltip("Пауза между циклами спавна врагов у базы (используется только при override).")]
    [SerializeField, Min(0.5f)] private float enemyBaseSpawnCycleInterval = 8f;
    [Tooltip("Задержка перед первым циклом спавна у базы (используется только при override).")]
    [SerializeField, Min(0f)] private float enemyBaseSpawnStartDelay = 2f;
    [Tooltip("Префаб союзной ремонтной базы.")]
    [SerializeField] private GameObject alliedRepairBasePrefab;
    [Tooltip("Префаб дока (верфи) рядом с домашней станцией. Визуал полностью авторенный, поведение — компонент ShipDock.")]
    [SerializeField] private GameObject shipDockPrefab;
    [Tooltip("Смещение дока относительно домашней станции (настраивается в инспекторе).")]
    [SerializeField] private Vector3 shipDockSpawnOffset = new Vector3(0f, -11.5f, 0f);
    private readonly List<ShipDock> activeShipDocks = new List<ShipDock>();
    [Tooltip("Заготовка названий союзных станций. Стартовая станция всегда называется Пилигрим.")]
    [SerializeField] private List<string> alliedStationNames = new List<string>
    {
        "Атлас",
        "Маяк",
        "Орион",
        "Северный Предел",
        "Гелиос"
    };
    [Tooltip("Создавать ли союзную ремонтную базу в секторе.")]
    [SerializeField] private bool spawnAlliedRepairBase = true;
    [Tooltip("Дистанция союзной базы от игрока при старте сектора.")]
    [SerializeField, Min(4f)] private float alliedBaseSpawnRadius = 20f;
    [Tooltip("Максимальная дистанция союзной базы от игрока в обычном секторе.")]
    [SerializeField, Min(6f)] private float alliedBaseSpawnRadiusMax = 44f;
    [Tooltip("Минимальная дистанция союзной базы от любой уже размещённой вражеской базы.")]
    [SerializeField, Min(8f)] private float alliedBaseMinSeparation = 44f;
    [Tooltip("Количество попыток найти свободную позицию для базы.")]
    [SerializeField, Min(24)] private int baseSpawnPositionAttempts = 96;

    [Tooltip("Всегда создавать союзную базу и стартовый портал в домашнем секторе.")]
    [SerializeField] private bool forceHomeSectorSafeZone = true;
    [Tooltip("Дистанция стартового портала от игрока в домашнем секторе.")]
    [SerializeField, Min(6f)] private float homePortalSpawnRadius = 24f;
    [Tooltip("Дистанция, с которой можно активировать стартовый портал в домашнем секторе.")]
    [SerializeField, Min(1f)] private float homePortalInteractDistance = 4.5f;
    [Tooltip("Время отсчета у портала перед открытием выбора направления.")]
    [SerializeField, Min(0.5f)] private float homePortalCountdownDuration = 3f;
    [Tooltip("Вертикальный оффсет world-текста отсчета над порталом.")]
    [SerializeField, Min(0f)] private float homePortalCountdownTextHeight = 2.8f;
    [Tooltip("Размер world-текста отсчета портала.")]
    [SerializeField, Min(0.2f)] private float homePortalCountdownTextSize = 5.2f;
    [Header("Автоприцел игрока")]
    [Tooltip("Если игрок не выбрал цель вручную, корабль автоматически берет ближайшую цель в радиусе поражения.")]
    [SerializeField] private bool autoAcquireTargetInWeaponRange = true;
    [Tooltip("Если включено, корпус корабля автоматически доворачивается в сторону выбранной цели. По умолчанию выключено, чтобы сохранить приоритет ручного управления.")]
    [SerializeField] private bool enableHullAutoAim;
    [Tooltip("Задержка (сек) после последнего ручного ввода перед включением авто-подлета к цели.")]
    [SerializeField, Min(0f)] private float autoApproachInputGrace = 0.3f;
    [Tooltip("Желаемая дистанция удержания до выбранной цели как доля от дальности оружия.")]
    [SerializeField, Range(0.35f, 1.25f)] private float autoApproachStandoffFactor = 0.82f;
    [Tooltip("Скорость плавного доворота корпуса игрока к цели (град/сек).")]
    [SerializeField, Min(10f)] private float playerAimTurnSpeed = 140f;
    [Tooltip("Сила лечения союзной базы за тик.")]
    [SerializeField, Range(0f, 1f)] private float alliedBaseHealStrength = 0.2f;
    [Tooltip("Кулдаун лечения союзной базы (секунды).")]
    [SerializeField, Min(1f)] private float alliedBaseHealCooldown = 30f;
    [Header("Shield Visuals")]
    [Tooltip("Амплитуда пульсации прозрачности щита (fallback, если ShipShieldVisual не назначен).")]
    [SerializeField, Range(0f, 0.6f)] private float shieldPulseAlpha = 0.12f;
    [Tooltip("Скорость пульсации щита (fallback, если ShipShieldVisual не назначен).")]
    [SerializeField, Min(0.1f)] private float shieldPulseSpeed = 3.2f;
    [Tooltip("Дополнительная яркость щита в момент попадания (fallback).")]
    [SerializeField, Range(0f, 2f)] private float shieldHitAlphaBoost = 0.55f;
    [Tooltip("Сила подкрашивания щита при попадании (fallback).")]
    [SerializeField, Range(0f, 1f)] private float shieldHitTintStrength = 0.65f;
    [Tooltip("Цвет подсветки щита при попадании (fallback).")]
    [SerializeField] private Color shieldHitTint = new Color(0.72f, 0.95f, 1f, 1f);
    [Header("Союзная база")]
    [Tooltip("Дистанция, на которой появляется кнопка взаимодействия со станцией.")]
    [SerializeField, Min(1f)] private float alliedBaseInteractDistance = 8f;
    [Tooltip("Вертикальный сдвиг кнопки взаимодействия над станцией в мировых единицах.")]
    [SerializeField, Min(0f)] private float alliedBaseButtonWorldOffset = 4.6f;
    private enum LanguageOption
    {
        RU,
        ENG
    }
    private readonly List<EnemyShip> enemies = new List<EnemyShip>();
    private readonly ShipEquipmentState equipmentState = new ShipEquipmentState();
    private readonly int[] fpsOptions = GameSettingsService.FpsOptions;
    private const string MasterVolumePrefKey = "space_master_volume";
    private IPlatformService platformService;
    private IInputService inputService;
    private IMovementService movementService;
    private ICombatService combatService;
    private IPoolService poolService;
    private ILocalizationService localizationService;
    private ISpaceCombatUiFactory uiFactory;
    private IBackgroundParallaxService backgroundParallaxService;
    private Camera mainCamera;
    private PlayerShip player;
    private Transform worldRoot;
    private Transform enemyRoot;
    private Transform projectileRoot;
    private Transform baseRoot;
    private Transform gateTransform;
    private Canvas hudCanvas;
    private TMP_Text gateHintText;
    private TMP_Text statusText;
    private TMP_Text sectorEffectWarningText;
    private SectorEffectVisualController sectorEffectVisualController;
    private TMP_Text joystickHintText;
    private GameObject joystickRootObject;
    private RectTransform modulePanelRect;
    private RectTransform joystickAreaRect;
    private Image joystickKnobImage;
    private Font uiFont;
    private Sprite squareSprite;
    private Sprite circleSprite;
    private Sprite ringSprite;
    private Sprite scanPulseSprite;
    private float scanPulseRadius;
    private int wave = 1;
    private bool gameOver;
    private bool gameStarted;
    private bool gamePaused;
    private bool pauseSettingsOpened;
    private float encounterStartHullPercent = 1f;
    private int selectedShipIndex;
    private int selectedFpsIndex = 2;
    private float masterVolume = 1f;
    private LanguageOption currentLanguage = LanguageOption.RU;
    private bool useVirtualJoystick;
    private bool joystickDragging;
    private Vector2 joystickVector;
    private bool suppressPointerMovementUntilRelease;
    private int enemySpawnSequence;
    private readonly List<EnemyBaseLair> activeEnemyBases = new List<EnemyBaseLair>();
    private readonly List<AlliedRepairBase> activeAlliedBases = new List<AlliedRepairBase>();
    private AlliedRepairBase alliedRepairBaseInstance;
    private bool sectorUsesBaseObjective;
    private float homePortalCountdownTimer = -1f;
    private bool homePortalTransitionTriggered;
    private TextMeshPro homePortalCountdownWorldText;
    private GameObject alliedBaseInteractionButtonObject;
    private RectTransform alliedBaseInteractionButtonRect;
    private Button alliedBaseInteractionButton;
    private TMP_Text alliedBaseInteractionButtonLabel;
    private GameObject alliedBaseInteractionMenuObject;
    private RectTransform alliedBaseInteractionMenuRect;
    private Image alliedBaseInteractionMenuDimmer;
    private Image alliedBaseInteractionMenuPanel;
    private TMP_Text alliedBaseInteractionMenuTitleText;
    private TMP_Text alliedBaseInteractionMenuInfoText;
    private Button alliedBaseInteractionCloseButton;
    private Button alliedBaseInteractionBuyButton;
    private Button alliedBaseInteractionSellButton;
    private bool alliedBaseInteractionMenuOpen;
    private bool alliedBaseInteractionBuyMode = true;
    private AlliedRepairBase alliedBaseInteractionTarget;
    private readonly List<ModuleDataSO> alliedBaseInteractionCatalog = new List<ModuleDataSO>();
    private bool autoApproachCommandActive;
    private float autoPilotRetargetDelayTimer;
    private float postCombatCompletionTimer = -1f;
    private bool postCombatCompletionPending;
    private bool postCombatPortalOpen;
    private bool equipmentMenuOpen;
    private bool firstEnemyModuleDropGranted;
    private bool playerDeathExplosionSpawned;
    [SerializeField, Min(0.5f)] private float postCombatCompletionDelay = 6f;
    private float lastOverviewClickTime = -999f;
    private Vector2 lastOverviewClickPosition;
    private float lastWorldClickTime = -999f;
    private Vector2 lastWorldClickPosition;
    private float timeSinceManualMoveInput = 0f;
    private const float OverviewDoubleClickInterval = 0.28f;
    private const float OverviewDoubleClickMaxDistance = 24f;
    private const float WorldDoubleClickInterval = 0.28f;
    private const float WorldDoubleClickMaxDistance = 24f;
    private enum ConfirmAction
    {
        None,
        ReturnToMainMenu,
        ExitGame
    }
    private ConfirmAction pendingConfirmAction = ConfirmAction.None;
    public event Action<ShipEquipmentState> EquipmentStateChanged;
    public ShipEquipmentState CurrentEquipmentState => playerShipController != null ? playerShipController.EquipmentState : equipmentState;
    internal IReadOnlyList<EnemyShip> ActiveEnemies => enemies;
    internal IReadOnlyList<EnemyBaseLair> ActiveEnemyBases => activeEnemyBases;
    internal IReadOnlyList<AlliedRepairBase> ActiveAlliedBases => activeAlliedBases;
    internal Transform ActivePortalTransform => gateTransform != null && gateTransform.gameObject.activeInHierarchy ? gateTransform : null;
    internal TargetingController TargetingControllerRuntime => targetingController;
    internal PlayerModuleController PlayerModuleControllerRuntime => playerModuleController;
    internal IMovementService MovementServiceRuntime => movementService;
    internal Transform WorldRootRuntime => worldRoot;
    internal Sprite ScanPulseSpriteRuntime => scanPulseSprite;
    internal float ScanPulseRadiusRuntime => scanPulseRadius > 0f ? scanPulseRadius : SectorPatrolAggroRadius;
    internal float SectorPatrolAggroRadiusRuntime => SectorPatrolAggroRadius;
    internal float AutoApproachInputGraceRuntime => autoApproachInputGrace;
    internal float TimeSinceManualMoveInputRuntime
    {
        get => timeSinceManualMoveInput;
        set => timeSinceManualMoveInput = value;
    }
    internal bool SuppressPointerMovementUntilReleaseRuntime
    {
        get => suppressPointerMovementUntilRelease;
        set => suppressPointerMovementUntilRelease = value;
    }
    internal bool AutoApproachCommandActive
    {
        get => autoApproachCommandActive;
        set => autoApproachCommandActive = value;
    }
    internal float AutoPilotRetargetDelayTimerRuntime
    {
        get => autoPilotRetargetDelayTimer;
        set => autoPilotRetargetDelayTimer = value;
    }
    internal PlayerShip ResolveActivePlayerForAutoPilot() => ResolveActivePlayer();
#if UNITY_EDITOR
#endif
    private void LogMessage(string message, string kind = "info")
    {
        if (combatLogPresenter != null)
        {
            combatLogPresenter.LogMessage(message, kind);
        }
    }
}
