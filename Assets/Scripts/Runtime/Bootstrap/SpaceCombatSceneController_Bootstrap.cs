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

    private PlayerShip ResolveActivePlayer()
    {
        if (player != null && player.Transform != null)
        {
            return player;
        }

        if (playerShipController != null && playerShipController.Player != null && playerShipController.Player.Transform != null)
        {
            player = playerShipController.Player;
            return player;
        }

        return null;
    }

    private void RefreshPlayerBindings(PlayerShip currentPlayer)
    {
        player = currentPlayer;

        targetingController?.SetPlayer(currentPlayer);
        moveCommandVisualController?.SetPlayer(currentPlayer);
        minimapController?.SetPlayer(currentPlayer);
        backgroundController?.SetPlayer(currentPlayer);
        playerModuleController?.SetPlayer(currentPlayer);
        playerProgressionController?.SetPlayer(currentPlayer);
        combatCameraController?.SetTarget(currentPlayer != null ? currentPlayer.Transform : null);
        combatAudioController?.SetPlayerTransform(currentPlayer != null ? currentPlayer.Transform : null);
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

        playerModuleController.Initialize(Localize, LogMessage, UpdateModuleVisual, RefreshEquipmentUi);
        playerModuleController.SetPlayer(player);
        if (modulePanelRect != null)
        {
            playerModuleController.BindModuleSlots(modulePanelRect);
        }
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
        pauseMenuPresenter.OnResume = ResumeRun;
        pauseMenuPresenter.OnOpenSettings = OpenPauseSettings;
        pauseMenuPresenter.OnReturnToMenuRequested = () => RequestConfirmation(ConfirmAction.ReturnToMainMenu, Localize("confirm_to_menu"));
        pauseMenuPresenter.OnExitRequested = () => RequestConfirmation(ConfirmAction.ExitGame, Localize("confirm_exit"));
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
        startMenuPresenter.OnStartRunRequested = () => StartRun();
        startMenuPresenter.OnLanguageToggleRequested = SetLanguageByIndex;
        startMenuPresenter.OnFpsToggleRequested = SetFpsIndex;
        startMenuPresenter.OnMasterVolumeStepRequested = ChangeMasterVolumeStep;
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

}