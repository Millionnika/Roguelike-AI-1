using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class SpaceCombatSceneController
{
    internal void ConfigureServices(
        IPlatformService newPlatformService,
        IInputService newInputService,
        IMovementService newMovementService,
        ICombatService newCombatService,
        IPoolService newPoolService,
        ILocalizationService newLocalizationService,
        ISpaceCombatUiFactory newUiFactory,
        IBackgroundParallaxService newBackgroundParallaxService)
    {
        platformService = newPlatformService;
        inputService = newInputService;
        movementService = newMovementService;
        combatService = newCombatService;
        poolService = newPoolService;
        localizationService = newLocalizationService;
        uiFactory = newUiFactory;
        backgroundParallaxService = newBackgroundParallaxService;
    }

    private void EnsureServices()
    {
        EnsureDataAssets();
        platformService ??= new RuntimePlatformService();
        inputService ??= new PlayerInputService();
        movementService ??= new PlayerMovementService();
        combatService ??= new CombatService();
        poolService ??= new PoolService();
        localizationService ??= new SpaceCombatLocalizationService();
        uiFactory ??= new SpaceCombatUiFactory();
        backgroundParallaxService ??= new BackgroundParallaxService();
    }

    private void EnsureCombatSceneReferences()
    {
        if (combatSceneReferences == null)
        {
            combatSceneReferences = GetComponent<CombatSceneReferences>();
        }

        if (combatSceneReferences == null)
        {
            combatSceneReferences = gameObject.AddComponent<CombatSceneReferences>();
        }
    }

    private void EnsureCombatAudioController()
    {
        if (combatAudioController == null)
        {
            combatAudioController = GetComponent<CombatAudioController>();
        }

        if (combatAudioController == null)
        {
            combatAudioController = FindAnyObjectByType<CombatAudioController>(FindObjectsInactive.Include);
        }

        if (combatAudioController == null)
        {
            combatAudioController = gameObject.AddComponent<CombatAudioController>();
        }

        if (player != null)
        {
            combatAudioController.SetPlayerTransform(player.Transform);
        }
    }

    private void EnsureCombatLogPresenter()
    {
        if (combatLogPresenter == null)
        {
            GameObject combatLogObject = FindSceneGameObject("CombatLog");
            if (combatLogObject != null)
            {
                combatLogPresenter = combatLogObject.GetComponent<CombatLogPresenter>();
            }
        }

        if (combatLogPresenter == null)
        {
            combatLogPresenter = GetComponent<CombatLogPresenter>();
        }

        if (combatLogPresenter == null)
        {
            combatLogPresenter = FindAnyObjectByType<CombatLogPresenter>(FindObjectsInactive.Include);
        }

        if (combatLogPresenter == null)
        {
            combatLogPresenter = gameObject.AddComponent<CombatLogPresenter>();
        }
    }

    private void EnsureCombatCameraController()
    {
        if (combatCameraController == null)
        {
            Camera sceneCamera = mainCamera != null ? mainCamera : Camera.main;
            if (sceneCamera != null)
            {
                combatCameraController = sceneCamera.GetComponent<CombatCameraController>();
            }
        }

        if (combatCameraController == null)
        {
            combatCameraController = FindAnyObjectByType<CombatCameraController>(FindObjectsInactive.Include);
        }

        if (combatCameraController == null)
        {
            Camera sceneCamera = mainCamera != null ? mainCamera : Camera.main;
            if (sceneCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                sceneCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            combatCameraController = sceneCamera.GetComponent<CombatCameraController>();
            if (combatCameraController == null)
            {
                combatCameraController = sceneCamera.gameObject.AddComponent<CombatCameraController>();
            }
        }

        combatCameraController.Initialize(mainCamera != null ? mainCamera : Camera.main);
        mainCamera = combatCameraController.CurrentCamera;
        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
        if (player != null)
        {
            combatCameraController.SetTarget(player.Transform);
        }
    }

    private void EnsureEncounterChoicePresenter()
    {
        if (encounterChoicePresenter == null)
        {
            encounterChoicePresenter = GetComponent<EncounterChoicePresenter>();
        }

        if (encounterChoicePresenter == null)
        {
            encounterChoicePresenter = FindAnyObjectByType<EncounterChoicePresenter>(FindObjectsInactive.Include);
        }

        if (encounterChoicePresenter == null)
        {
            encounterChoicePresenter = gameObject.AddComponent<EncounterChoicePresenter>();
        }
    }

    private void EnsureNonCombatEncounterPresenter()
    {
        if (nonCombatEncounterPresenter == null)
        {
            nonCombatEncounterPresenter = GetComponent<NonCombatEncounterPresenter>();
        }

        if (nonCombatEncounterPresenter == null)
        {
            nonCombatEncounterPresenter = FindAnyObjectByType<NonCombatEncounterPresenter>(FindObjectsInactive.Include);
        }

        if (nonCombatEncounterPresenter == null)
        {
            nonCombatEncounterPresenter = gameObject.AddComponent<NonCombatEncounterPresenter>();
        }
    }

    private void EnsureRewardChoicePresenter()
    {
        if (rewardChoicePresenter == null)
        {
            rewardChoicePresenter = GetComponent<RewardChoicePresenter>();
        }

        if (rewardChoicePresenter == null)
        {
            rewardChoicePresenter = FindAnyObjectByType<RewardChoicePresenter>(FindObjectsInactive.Include);
        }

        if (rewardChoicePresenter == null)
        {
            rewardChoicePresenter = gameObject.AddComponent<RewardChoicePresenter>();
        }
    }

    private void EnsureRunRewardController()
    {
        if (runRewardController == null)
        {
            runRewardController = GetComponent<RunRewardController>();
        }

        if (runRewardController == null)
        {
            runRewardController = FindAnyObjectByType<RunRewardController>(FindObjectsInactive.Include);
        }

        if (runRewardController == null)
        {
            runRewardController = gameObject.AddComponent<RunRewardController>();
        }

        RunManager manager = encounterFlowController != null ? encounterFlowController.RunManager : null;
        runRewardController.Initialize(manager, () => player, LogMessage);
    }

    private void EnsureSectorObjectiveController()
    {
        if (sectorObjectiveController == null)
        {
            sectorObjectiveController = GetComponent<SectorObjectiveController>();
        }

        if (sectorObjectiveController == null)
        {
            sectorObjectiveController = FindAnyObjectByType<SectorObjectiveController>(FindObjectsInactive.Include);
        }

        if (sectorObjectiveController == null)
        {
            sectorObjectiveController = gameObject.AddComponent<SectorObjectiveController>();
        }

        sectorObjectiveController.Initialize(worldRoot, circleSprite, AddObjectiveScrapReward, LogMessage);
    }

    private void EnsureEncounterFlowController()
    {
        if (encounterFlowController == null)
        {
            encounterFlowController = GetComponent<EncounterFlowController>();
        }

        if (encounterFlowController == null)
        {
            encounterFlowController = FindAnyObjectByType<EncounterFlowController>(FindObjectsInactive.Include);
        }

        if (encounterFlowController == null)
        {
            encounterFlowController = gameObject.AddComponent<EncounterFlowController>();
        }

        encounterFlowController.ImportFallbackEncounters(testNextEncounters);
        encounterFlowController.Initialize(
            StartSelectedCombatEncounter,
            OnSectorTravelStarted,
            GetPlayerHullPercent,
            GetPlayerShip,
            RestorePlayerHull,
            LogMessage);
        EnsureRunRewardController();
    }

    private void EnsureTimelineSpawnController()
    {
        if (timelineSpawnController == null)
        {
            timelineSpawnController = GetComponent<TimelineSpawnController>();
        }

        if (timelineSpawnController == null)
        {
            timelineSpawnController = FindAnyObjectByType<TimelineSpawnController>(FindObjectsInactive.Include);
        }

        if (timelineSpawnController == null)
        {
            timelineSpawnController = gameObject.AddComponent<TimelineSpawnController>();
        }

        timelineSpawnController.SetCamera(mainCamera != null ? mainCamera : Camera.main);
        timelineSpawnController.SetSpawnEnemyCallback(SpawnEnemyFromTimeline);
    }

    private void EnsureEnemySpawner()
    {
        if (enemySpawner == null)
        {
            enemySpawner = GetComponent<EnemySpawner>();
        }

        if (enemySpawner == null)
        {
            enemySpawner = FindAnyObjectByType<EnemySpawner>(FindObjectsInactive.Include);
        }

        if (enemySpawner == null)
        {
            enemySpawner = gameObject.AddComponent<EnemySpawner>();
        }

        enemySpawner.Initialize(poolService, enemyRoot, shieldHitMaterial, ringSprite, OnEnemyDamageApplied, AttachWeaponVisual);
    }

    private void EnsureTargetingController()
    {
        if (targetingController == null)
        {
            targetingController = GetComponent<TargetingController>();
        }

        if (targetingController == null)
        {
            targetingController = FindAnyObjectByType<TargetingController>(FindObjectsInactive.Include);
        }

        if (targetingController == null)
        {
            targetingController = gameObject.AddComponent<TargetingController>();
        }

        targetingController.Initialize(
            ResolveActivePlayer(),
            enemies,
            activeEnemyBases,
            activeAlliedBases,
            ActivePortalTransform,
            worldRoot,
            mainCamera != null ? mainCamera : Camera.main,
            LogMessage,
            Localize);
        targetingController.SetEquipmentState(CurrentEquipmentState);
    }

    private void EnsureMoveCommandVisualController()
    {
        if (moveCommandVisualController == null)
        {
            moveCommandVisualController = GetComponent<MoveCommandVisualController>();
        }

        if (moveCommandVisualController == null)
        {
            moveCommandVisualController = FindAnyObjectByType<MoveCommandVisualController>(FindObjectsInactive.Include);
        }

        if (moveCommandVisualController == null)
        {
            moveCommandVisualController = gameObject.AddComponent<MoveCommandVisualController>();
        }

        moveCommandVisualController.Initialize(ResolveActivePlayer(), worldRoot, circleSprite);
    }

    private void EnsureMinimapController()
    {
        if (minimapController == null)
        {
            minimapController = GetComponent<MinimapController>();
        }

        if (minimapController == null)
        {
            minimapController = FindAnyObjectByType<MinimapController>(FindObjectsInactive.Include);
        }

        if (minimapController == null)
        {
            minimapController = gameObject.AddComponent<MinimapController>();
        }

        minimapController.SetPlayer(ResolveActivePlayer());
    }

    private void EnsureBackgroundController()
    {
        if (backgroundController == null)
        {
            backgroundController = GetComponent<BackgroundController>();
        }

        if (backgroundController == null)
        {
            backgroundController = FindAnyObjectByType<BackgroundController>(FindObjectsInactive.Include);
        }

        if (backgroundController == null)
        {
            backgroundController = gameObject.AddComponent<BackgroundController>();
        }

        backgroundController.Initialize(worldRoot, ResolveActivePlayer(), poolService, backgroundParallaxService, circleSprite, backgroundLayers);
    }

    private void EnsurePlayerShipController()
    {
        if (playerShipController == null)
        {
            playerShipController = GetComponent<PlayerShipController>();
        }

        if (playerShipController == null)
        {
            playerShipController = FindAnyObjectByType<PlayerShipController>(FindObjectsInactive.Include);
        }

        if (playerShipController == null)
        {
            playerShipController = gameObject.AddComponent<PlayerShipController>();
        }

        playerShipController.Initialize(equipmentState, shieldHitMaterial, ringSprite, _ => NotifyEquipmentStateChanged(), LogMessage);
        player = playerShipController.Player;
        RefreshPlayerBindings(player);
    }

    private void EnsurePlayerModuleController()
    {
        if (playerModuleController == null)
        {
            playerModuleController = GetComponent<PlayerModuleController>();
        }

        if (playerModuleController == null)
        {
            playerModuleController = FindAnyObjectByType<PlayerModuleController>(FindObjectsInactive.Include);
        }

        if (playerModuleController == null)
        {
            playerModuleController = gameObject.AddComponent<PlayerModuleController>();
        }

        playerModuleController.Initialize(Localize, LogMessage, UpdateModuleVisual, RefreshEquipmentUi, TryActivateShipAbility);
        playerModuleController.SetPlayer(player);
        if (modulePanelRect != null)
        {
            playerModuleController.BindModuleSlots(modulePanelRect);
        }
    }

    private void EnsureModuleInventoryPanelController()
    {
        if (moduleInventoryPanelController == null)
        {
            moduleInventoryPanelController = GetComponent<ModuleInventoryPanelController>();
        }

        if (moduleInventoryPanelController == null)
        {
            moduleInventoryPanelController = FindAnyObjectByType<ModuleInventoryPanelController>(FindObjectsInactive.Include);
        }

        if (moduleInventoryPanelController == null)
        {
            moduleInventoryPanelController = gameObject.AddComponent<ModuleInventoryPanelController>();
        }

        moduleInventoryPanelController.Bind(this);
    }

    private void EnsureCombatHudPresenter()
    {
        if (combatHudPresenter == null)
        {
            combatHudPresenter = GetComponent<CombatHudPresenter>();
        }

        if (combatHudPresenter == null)
        {
            combatHudPresenter = FindAnyObjectByType<CombatHudPresenter>(FindObjectsInactive.Include);
        }

        if (combatHudPresenter == null)
        {
            combatHudPresenter = gameObject.AddComponent<CombatHudPresenter>();
        }

        combatHudPresenter.Initialize(
            this,
            uiFactory,
            uiFont,
            squareSprite,
            slotUiPrefab,
            healthBar,
            scoreText,
            waveText,
            equipmentUiController,
            Localize);
        equipmentUiController = combatHudPresenter.EquipmentUiController;
        statusText = combatHudPresenter.StatusText;
    }

    private void EnsurePauseMenuPresenter()
    {
        if (pauseMenuPresenter == null)
        {
            pauseMenuPresenter = GetComponent<PauseMenuPresenter>();
        }

        if (pauseMenuPresenter == null)
        {
            pauseMenuPresenter = FindAnyObjectByType<PauseMenuPresenter>(FindObjectsInactive.Include);
        }

        if (pauseMenuPresenter == null)
        {
            pauseMenuPresenter = gameObject.AddComponent<PauseMenuPresenter>();
        }

        pauseMenuPresenter.Initialize(Localize);
        pauseMenuPresenter.OnPauseRequested = () => SetPaused(true);
        pauseMenuPresenter.OnResume = ResumeRun;
        pauseMenuPresenter.OnOpenEquipment = OpenEquipmentFromPause;
        pauseMenuPresenter.OnOpenSettings = OpenPauseSettings;
        pauseMenuPresenter.OnReturnToMenuRequested = () => RequestConfirmation(ConfirmAction.ReturnToMainMenu, Localize("confirm_to_menu"));
        pauseMenuPresenter.OnExitRequested = () => RequestConfirmation(ConfirmAction.ExitGame, Localize("confirm_exit"));
        pauseMenuPresenter.OnLanguageToggleRequested = SetLanguageByIndex;
        pauseMenuPresenter.OnFpsToggleRequested = SetFpsIndex;
        pauseMenuPresenter.OnMasterVolumeStepRequested = ChangeMasterVolumeStep;
        pauseMenuPresenter.OnMasterVolumeChangedRequested = SetMasterVolume;
        pauseMenuPresenter.OnControlModeToggleRequested = SetControlMode;
    }

    private void EnsureConfirmationDialogPresenter()
    {
        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = GetComponent<ConfirmationDialogPresenter>();
        }

        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = FindAnyObjectByType<ConfirmationDialogPresenter>(FindObjectsInactive.Include);
        }

        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = gameObject.AddComponent<ConfirmationDialogPresenter>();
        }

        confirmationDialogPresenter.Initialize(Localize);
    }

    private void EnsureGameOverPresenter()
    {
        if (gameOverPresenter == null)
        {
            gameOverPresenter = GetComponent<GameOverPresenter>();
        }

        if (gameOverPresenter == null)
        {
            gameOverPresenter = FindAnyObjectByType<GameOverPresenter>(FindObjectsInactive.Include);
        }

        if (gameOverPresenter == null)
        {
            gameOverPresenter = gameObject.AddComponent<GameOverPresenter>();
        }

        gameOverPresenter.Initialize(Localize);
        gameOverPresenter.OnRetry = () => StartRun();
        gameOverPresenter.OnReturnToMenuRequested = () => RequestConfirmation(ConfirmAction.ReturnToMainMenu, Localize("confirm_to_menu"));
        gameOverPresenter.OnExitRequested = () => RequestConfirmation(ConfirmAction.ExitGame, Localize("confirm_exit"));
    }

    private void EnsurePerkSelectionPresenter()
    {
        if (perkSelectionPresenter == null)
        {
            perkSelectionPresenter = GetComponent<PerkSelectionPresenter>();
        }

        if (perkSelectionPresenter == null)
        {
            perkSelectionPresenter = FindAnyObjectByType<PerkSelectionPresenter>(FindObjectsInactive.Include);
        }

        if (perkSelectionPresenter == null)
        {
            perkSelectionPresenter = gameObject.AddComponent<PerkSelectionPresenter>();
        }

        perkSelectionPresenter.Initialize(Localize);
    }

    private void EnsurePlayerProgressionController()
    {
        if (playerProgressionController == null)
        {
            playerProgressionController = GetComponent<PlayerProgressionController>();
        }

        if (playerProgressionController == null)
        {
            playerProgressionController = FindAnyObjectByType<PlayerProgressionController>(FindObjectsInactive.Include);
        }

        if (playerProgressionController == null)
        {
            playerProgressionController = gameObject.AddComponent<PlayerProgressionController>();
        }

        playerProgressionController.Initialize(perkSelectionPresenter, Localize, LogMessage);
        playerProgressionController.SetPlayer(player);
    }

    private void EnsureStartMenuPresenter()
    {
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

        startMenuPresenter.Initialize(uiFactory, uiFont, squareSprite, Localize, GetShipRoleText, GetShipDescriptionText, fpsOptions);
        startMenuPresenter.OnContinueRequested = ResumeRun;
        startMenuPresenter.OnNewGameRequested = () => startMenuPresenter.SetPage(StartMenuPage.Hangar);
        startMenuPresenter.OnSettingsRequested = () => startMenuPresenter.SetPage(StartMenuPage.Settings);
        startMenuPresenter.OnExitRequested = () => RequestConfirmation(ConfirmAction.ExitGame, Localize("confirm_exit"));
        startMenuPresenter.OnShipSelected = SelectShip;
        startMenuPresenter.OnShipSkillSelected = SelectShipSkillFromUi;
        startMenuPresenter.OnStartRunRequested = () => StartRun();
        startMenuPresenter.OnLanguageToggleRequested = SetLanguageByIndex;
        startMenuPresenter.OnFpsToggleRequested = SetFpsIndex;
        startMenuPresenter.OnMasterVolumeStepRequested = ChangeMasterVolumeStep;
        startMenuPresenter.OnMasterVolumeChangedRequested = SetMasterVolume;
        startMenuPresenter.OnControlModeToggleRequested = SetControlMode;
        startMenuPresenter.OnBackRequested = HandleStartMenuBackRequested;
    }

    private float GetPlayerHullPercent()
    {
        return playerShipController != null ? playerShipController.GetHullPercent() : player != null ? player.HullPercent : 0f;
    }

    private WaveTimelineSO GetActiveTimeline()
    {
        return encounterFlowController != null
            ? encounterFlowController.GetActiveTimeline(currentTimeline)
            : currentTimeline;
    }

    [ContextMenu("Автонастроить ссылки сцены")]
    private void AutoWireSceneReferences()
    {
        Camera sceneCamera = mainCamera != null ? mainCamera : Camera.main;
        if (sceneCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            sceneCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        combatCameraController = sceneCamera.GetComponent<CombatCameraController>();
        if (combatCameraController == null)
        {
            combatCameraController = sceneCamera.gameObject.AddComponent<CombatCameraController>();
        }
        encounterFlowController = GetOrAddSceneComponent<EncounterFlowController>();
        timelineSpawnController = GetOrAddSceneComponent<TimelineSpawnController>();
        enemySpawner = GetOrAddSceneComponent<EnemySpawner>();
        targetingController = GetOrAddSceneComponent<TargetingController>();
        moveCommandVisualController = GetOrAddSceneComponent<MoveCommandVisualController>();
        minimapController = GetOrAddSceneComponent<MinimapController>();
        backgroundController = GetOrAddSceneComponent<BackgroundController>();
        playerShipController = GetOrAddSceneComponent<PlayerShipController>();
        playerModuleController = GetOrAddSceneComponent<PlayerModuleController>();
        combatHudPresenter = GetOrAddSceneComponent<CombatHudPresenter>();
        pauseMenuPresenter = GetOrAddSceneComponent<PauseMenuPresenter>();
        confirmationDialogPresenter = GetOrAddSceneComponent<ConfirmationDialogPresenter>();
        gameOverPresenter = GetOrAddSceneComponent<GameOverPresenter>();
        perkSelectionPresenter = GetOrAddSceneComponent<PerkSelectionPresenter>();
        playerProgressionController = GetOrAddSceneComponent<PlayerProgressionController>();
        startMenuPresenter = GetOrAddSceneComponent<StartMenuPresenter>();
        encounterChoicePresenter = GetOrAddSceneComponent<EncounterChoicePresenter>();
        nonCombatEncounterPresenter = GetOrAddSceneComponent<NonCombatEncounterPresenter>();
        rewardChoicePresenter = GetOrAddSceneComponent<RewardChoicePresenter>();
        runRewardController = GetOrAddSceneComponent<RunRewardController>();
        sectorObjectiveController = GetOrAddSceneComponent<SectorObjectiveController>();
        combatSceneReferences = GetOrAddSceneComponent<CombatSceneReferences>();
        combatAudioController = GetOrAddSceneComponent<CombatAudioController>();

        Debug.Log("SpaceCombatSceneController: ссылки сцены автонастроены. Проверьте Inspector и сохраните сцену.", this);
    }

    private T GetOrAddSceneComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private void ValidateSerializedReferences()
    {
        TryResolveLegacyHudReferences();

        if (healthBar == null)
        {
            Debug.LogError("SpaceCombatSceneController: healthBar is not assigned.", this);
        }
        if (scoreText == null)
        {
            Debug.LogError("SpaceCombatSceneController: scoreText is not assigned.", this);
        }
        if (waveText == null)
        {
            Debug.LogError("SpaceCombatSceneController: waveText is not assigned.", this);
        }
        if (GetActiveTimeline() == null)
        {
            Debug.LogError("SpaceCombatSceneController: РЅРµ РЅР°Р·РЅР°С‡РµРЅ Р°РєС‚РёРІРЅС‹Р№ WaveTimelineSO. РЈРєР°Р¶РёС‚Рµ Current Timeline РґР»СЏ СЂСѓС‡РЅРѕРіРѕ С‚РµСЃС‚Р° РёР»Рё EncounterSO СЃ Wave Timeline С‡РµСЂРµР· RunManager.", this);
        }
    }

    private void TryResolveLegacyHudReferences()
    {
        GameObject inspectorUi = FindSceneGameObject("InspectorUI");
        if (inspectorUi == null)
        {
            return;
        }

        if (healthBar == null)
        {
            healthBar = FindComponentInChildrenByName<Slider>(inspectorUi.transform, "HealthBar");
        }
        if (scoreText == null)
        {
            scoreText = FindComponentInChildrenByName<TMP_Text>(inspectorUi.transform, "ScoreText");
        }
        if (waveText == null)
        {
            waveText = FindComponentInChildrenByName<TMP_Text>(inspectorUi.transform, "WaveText");
        }
    }

    private static T FindComponentInChildrenByName<T>(Transform root, string objectName) where T : Component
    {
        if (root == null || string.IsNullOrEmpty(objectName))
        {
            return null;
        }

        T[] components = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < components.Length; i++)
        {
            T component = components[i];
            if (component != null && component.gameObject.name == objectName)
            {
                return component;
            }
        }

        return null;
    }

    private void EnsureDataAssets()
    {
        availableShips ??= new List<ShipDataSO>();
        availableShips.RemoveAll(ship => ship == null);
        alliedStationNames ??= new List<string>();
        alliedStationNames.RemoveAll(string.IsNullOrWhiteSpace);
        if (alliedStationNames.Count == 0)
        {
            alliedStationNames.AddRange(new[] { "Атлас", "Маяк", "Орион", "Северный Предел", "Гелиос" });
        }
        backgroundLayers ??= new List<BackgroundLayerConfig>();
        shieldHitMaterial = Resources.Load<Material>("Materials/ShieldHit_Sprite_Unlit");
    }
}
