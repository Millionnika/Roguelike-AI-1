using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class SpaceCombatSceneController
{
    private static readonly List<RaycastResult> UiRaycastResults = new List<RaycastResult>(16);
    private bool autoApproachNavigationTargetActive;

    private void Update()
    {
        UpdateGameplayTimeScale();

        if (gamePaused)
        {
            HandlePausedInput();
            UpdateHud();
            return;
        }

        if (!gameStarted)
        {
            HandleStartMenuInput();
            UpdateHud();
            return;
        }

        if (gameOver)
        {
            HandleGameOverInput();
            UpdateHud();
            return;
        }

        if (IsRewardChoicePanelVisible())
        {
            HandleRewardChoiceInput();
            UpdateHud();
            return;
        }

        if (IsNonCombatPanelVisible())
        {
            HandleNonCombatInput();
            UpdateHud();
            return;
        }

        if (IsEncounterChoicePanelVisible())
        {
            HandleEncounterChoiceInput();
            UpdateHud();
            return;
        }

        if (IsSectorMapPanelVisible())
        {
            UpdateHud();
            return;
        }

        if (IsAlliedBaseInteractionMenuVisible())
        {
            HandleAlliedBaseInteractionInput();
            UpdateHud();
            return;
        }

        if (moduleInventoryPanelController != null && moduleInventoryPanelController.IsVisible())
        {
            HandleEquipmentMenuInput();
            UpdateHud();
            return;
        }

        if (pendingBayOpenAfterClear && !HasAnyAliveEnemyInSector() && !IsEquipmentMenuOpen())
        {
            pendingBayOpenAfterClear = false;
            EnsureShipBayUi().OpenAfterSectorClear(2);
            UpdateHud();
            return;
        }

        if (worldRoot == null)
        {
            GameObject liveWorldRoot = GameObject.Find("SpaceWorld");
            if (liveWorldRoot != null)
            {
                worldRoot = liveWorldRoot.transform;
            }
            else if (combatSceneReferences != null)
            {
                worldRoot = combatSceneReferences.WorldRoot;
            }
        }

        if (playerShipController == null || playerModuleController == null || player == null)
        {
            EnsurePlayerShipController();
            EnsurePlayerModuleController();
            EnsurePlayerProgressionController();

            if (player == null && availableShips != null && availableShips.Count > 0)
            {
                int shipIndex = Mathf.Clamp(selectedShipIndex, 0, availableShips.Count - 1);
                ApplyShipDefinition(availableShips[shipIndex], false);
            }
        }

        float deltaTime = Time.deltaTime;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.iKey.wasPressedThisFrame)
        {
            ToggleEquipmentMenu();
            UpdateHud();
            return;
        }

        if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
        {
            if (encounterFlowController != null && encounterFlowController.ToggleSectorMapPreview())
            {
                UpdateHud();
                return;
            }
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (encounterFlowController != null && encounterFlowController.IsSectorMapPreviewVisible)
            {
                encounterFlowController.HideSectorMap();
                UpdateHud();
                return;
            }
            SetPaused(true);
            UpdateHud();
            return;
        }

        if (encounterFlowController != null && encounterFlowController.IsSectorMapPreviewVisible)
        {
            UpdateHud();
            return;
        }

        if (IsLevelUpPending())
        {
            UpdatePerkSelectionInput();
            UpdateHud();
            return;
        }

        if (IsSectorWarpInProgress())
        {
            combatCameraController?.Tick(deltaTime);
            backgroundController?.Tick();
            UpdateVisuals();
            UpdateHud();
            return;
        }

        HandleInput(deltaTime);
        UpdatePlayer(deltaTime);
        UpdateCombat(deltaTime);
        if (!GameSettingsService.SpellBrigadeMode)
        {
            UpdateTimelineSpawner(deltaTime);
        }
        UpdateSurvivalMode(deltaTime);
        sectorObjectiveController?.Tick(deltaTime, player != null ? player.Transform : null);
        convoyEscortController?.Tick(deltaTime, player != null ? player.Transform : null, enemies);
        specialEventController?.Tick(deltaTime, player != null ? player.Transform : null);
        TickHiveMindRaiders(deltaTime);
        TryCompleteEncounter();
        backgroundController?.Tick();
        UpdateVisuals();
        UpdateHud();
    }

    private float hiveMindSpawnTimer = 11f;

    private void TickHiveMindRaiders(float deltaTime)
    {
        if (player == null || player.Transform == null || !sectorUsesBaseObjective || activeEnemyBases == null || activeEnemyBases.Count == 0)
            return;
        if (GameSettingsService.SpellBrigadeMode) return;

        bool hasAliveBase = false;
        for (int i = 0; i < activeEnemyBases.Count; i++)
        {
            if (activeEnemyBases[i] != null && activeEnemyBases[i].IsAlive) { hasAliveBase = true; break; }
        }
        if (!hasAliveBase) return;

        hiveMindSpawnTimer -= deltaTime;
        if (hiveMindSpawnTimer > 0f) return;
        hiveMindSpawnTimer = UnityEngine.Random.Range(10f, 15f);

        int aliveCount = 0;
        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i] != null && enemies[i].IsAlive()) aliveCount++;
        }
        if (aliveCount >= 20) return;

        int squadCount = UnityEngine.Random.Range(3, 5);
        float scale = 1f + Mathf.Max(0, wave - 1) * 0.08f;
        for (int i = 0; i < squadCount; i++)
        {
            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 sp = player.Transform.position + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * UnityEngine.Random.Range(15f, 20f);
            sp.z = 0f;
            SpawnSurvivalPackEnemy(sp, scale, i == 0 && UnityEngine.Random.value < 0.25f, false);
        }
    }

    private SpellBrigadeSurvivalDirector survivalDirector;

    private SpellBrigadeSurvivalDirector EnsureSurvivalDirector()
    {
        if (survivalDirector == null)
        {
            survivalDirector = GetComponent<SpellBrigadeSurvivalDirector>();
            if (survivalDirector == null)
            {
                survivalDirector = gameObject.AddComponent<SpellBrigadeSurvivalDirector>();
            }
        }
        return survivalDirector;
    }

    private KillComboTracker killComboTracker;

    private KillComboTracker EnsureKillComboTracker()
    {
        if (killComboTracker == null)
        {
            killComboTracker = GetComponent<KillComboTracker>();
            if (killComboTracker == null)
            {
                killComboTracker = gameObject.AddComponent<KillComboTracker>();
            }
        }
        return killComboTracker;
    }

    private void VacuumAllPickupsToPlayer()
    {
        if (player == null || player.Transform == null) return;
        ScrapPickupBehaviour[] scraps = FindObjectsByType<ScrapPickupBehaviour>(FindObjectsSortMode.None);
        for (int i = 0; i < scraps.Length; i++)
        {
            if (scraps[i] != null) scraps[i].ForceVacuumToPlayer(player.Transform);
        }
        XpOrbPickupBehaviour.MagnetizeAllActiveOrbs();
    }

    internal bool EventPriorityLocked { get; private set; }

    internal Transform ActiveEventTargetTransform
    {
        get
        {
            if (convoyEscortController != null && convoyEscortController.IsActive && convoyEscortController.ConvoyTransform != null)
                return convoyEscortController.ConvoyTransform;
            if (specialEventController != null && specialEventController.IsActive && specialEventController.EventTargetTransform != null)
                return specialEventController.EventTargetTransform;
            if (sectorObjectiveController != null && sectorObjectiveController.ActiveObjectiveTransform != null)
                return sectorObjectiveController.ActiveObjectiveTransform;
            return null;
        }
    }

    internal void ToggleEventPriorityLock()
    {
        EventPriorityLocked = !EventPriorityLocked;
    }

    private LootCollectorDrone lootCollectorDrone;

    private void EnsureLootCollectorDrone()
    {
        if (lootCollectorDrone == null && player != null && player.Transform != null && worldRoot != null)
        {
            lootCollectorDrone = LootCollectorDrone.Spawn(worldRoot, player.Transform);
        }
    }

    private CombatSpellAndVfxController cachedSpellController;

    private CombatSpellAndVfxController EnsureSpellController()
    {
        if (cachedSpellController == null)
        {
            cachedSpellController = GetComponent<CombatSpellAndVfxController>();
            if (cachedSpellController == null)
            {
                cachedSpellController = gameObject.AddComponent<CombatSpellAndVfxController>();
            }
        }
        return cachedSpellController;
    }

    private void UpdateSurvivalMode(float deltaTime)
    {
        EnsureLootCollectorDrone();
        Transform hudCanvas = combatSceneReferences != null && combatSceneReferences.HudCanvas != null
            ? combatSceneReferences.HudCanvas.transform
            : null;
        EnsureKillComboTracker().Tick(deltaTime, hudCanvas);
        EnsureSurvivalDirector().Tick(
            this,
            player,
            enemies,
            EnsureSpellController(),
            hudCanvas,
            deltaTime);
    }

    private void HandleStartMenuInput()
    {
        if (HandleConfirmationInput())
        {
            return;
        }

        startMenuPresenter?.TickInput();
    }

    private void HandleEquipmentMenuInput()
    {
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            EnsureShipBayUi().Toggle();
            return;
        }
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.iKey.wasPressedThisFrame)
        {
            ToggleEquipmentMenu();
            return;
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            ToggleEquipmentMenu();
        }
    }

    private void RefreshEquipmentUi()
    {
        if (equipmentUiController != null)
        {
            equipmentUiController.Refresh(CurrentEquipmentState);
        }
    }

    private void StartRun(bool resetRunState = true)
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            Debug.LogError("SpaceCombatSceneController: no ships configured in availableShips.");
            return;
        }

        selectedShipIndex = Mathf.Clamp(selectedShipIndex, 0, availableShips.Count - 1);
        EnsureEncounterFlowController();
        if (resetRunState && encounterFlowController != null)
        {
            encounterFlowController.StartRun();
        }

        if (resetRunState)
        {
            SetAutoPilotEnabled(false);
            firstEnemyModuleDropGranted = false;
        }

        ShowStartMenu(false);
        CloseAlliedBaseInteractionMenu();
        if (encounterFlowController != null)
        {
            encounterFlowController.ResetEncounterCompletionState();
        }

        gameStarted = true;
        gameOver = false;
        playerDeathExplosionSpawned = false;
        gamePaused = false;
        pauseSettingsOpened = false;
        pendingConfirmAction = ConfirmAction.None;
        suppressPointerMovementUntilRelease = false;
        confirmationDialogPresenter?.Hide();
        EnsurePlayerProgressionController();
        if (resetRunState)
        {
            playerProgressionController?.ResetRunState();
        }
        wave = 1;
        enemySpawnSequence = 0;
        targetingController?.ClearTarget();
        autoApproachCommandActive = false;
        autoApproachNavigationTargetActive = false;
        postCombatCompletionPending = false;
        postCombatCompletionTimer = -1f;
        postCombatPortalOpen = false;
        ShowGameOverPanel(false);
        combatLogPresenter?.Clear();
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        ResetSectorRuntimeState();
        sectorObjectiveController?.CleanupObjective();
        if (gateTransform != null)
        {
            gateTransform.gameObject.SetActive(false);
        }
        if (homePortalCountdownWorldText != null)
        {
            homePortalCountdownWorldText.gameObject.SetActive(false);
            homePortalCountdownWorldText.text = string.Empty;
        }
        if (gateHintText != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(false);
        }
        if (timelineSpawnController != null)
        {
            timelineSpawnController.ResetRuntime();
            wave = timelineSpawnController.CurrentWave;
        }

        if (resetRunState)
        {
            playerModuleController?.ResetModules();
        }

        if (resetRunState)
        {
            ApplyShipDefinition(availableShips[selectedShipIndex], true);
        }
        else
        {
            PreparePlayerForNextEncounter();
        }

        TrySnapPlayerToCurrentSector();
        bool isHomeSector = IsHomeSectorActive();
        UpdateWormholeSectorVisuals(encounterFlowController != null && encounterFlowController.IsCurrentSectorWormhole());
        SpawnSectorBases();

        CombatSpellAndVfxController spellCtrl = GetComponent<CombatSpellAndVfxController>();
        if (spellCtrl == null)
        {
            spellCtrl = gameObject.AddComponent<CombatSpellAndVfxController>();
        }

        Transform survivalHudParent = combatSceneReferences != null && combatSceneReferences.HudCanvas != null
            ? combatSceneReferences.HudCanvas.transform
            : null;
        if (resetRunState)
        {
            spellCtrl.ResetForRun(GameSettingsService.SpellBrigadeMode);
            EnsureSurvivalDirector().ResetForRun(GameSettingsService.SpellBrigadeMode, survivalHudParent);
        }
        combatHudPresenter?.SetSurvivalModeHud(GameSettingsService.SpellBrigadeMode);

        if (GameSettingsService.SpellBrigadeMode)
        {
            if (resetRunState && player != null)
            {
                player.ExperienceToNext = 32;
            }
            if (gateHintText != null && gateHintText.transform.parent != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(false);
            }
            targetingController?.SetAutoTargetEnabled(true);
            if (player != null && player.Transform != null)
            {
                Vector3 center = player.Transform.position;
                for (int i = 0; i < 10; i++)
                {
                    float ang = (i * 36f) * Mathf.Deg2Rad;
                    float rad = UnityEngine.Random.Range(12.5f, 16.5f);
                    SpawnSurvivalPackEnemy(center + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * rad, 1f, false, false);
                }
            }
        }
        else
        {
            minimapController?.RefreshForSector(player, survivalHudParent);
        }
        combatHudPresenter?.SetSurvivalModeHud(GameSettingsService.SpellBrigadeMode);

        if (!isHomeSector && !GameSettingsService.SpellBrigadeMode)
        {
            BeginAutoPilotSectorAnalysis();
            BeginCurrentEncounterObjective();
        }
        else
        {
            sectorObjectiveController?.CleanupObjective();
        }
        encounterStartHullPercent = player != null ? player.HullPercent : 1f;
        LogMessage(Localize("log_launch") + availableShips[selectedShipIndex].displayName);
        if (!isHomeSector)
        {
            LogMessage(Localize("log_sector_scan"));
        }

        if (autoPilotEnabled && player != null && player.Transform != null)
        {
            playerModuleController?.EnableAutopilotCombatModules();
            autoPilotRetargetDelayTimer = autoPilotAnalysisTimer;
        }
    }

    private void ResumeRun()
    {
        if (!gameStarted || gameOver)
        {
            return;
        }

        SetPaused(false);
        ShowStartMenu(false);
    }

    private void SetPaused(bool paused)
    {
        if (!gameStarted || gameOver)
        {
            paused = false;
        }

        gamePaused = paused;
        ShowPauseMenu(paused);
        if (paused)
        {
            ShowStartMenu(false);
        }

        UpdateGameplayTimeScale();
    }

    private void UpdateGameplayTimeScale()
    {
        bool freezeGameplay =
            gamePaused ||
            gameOver ||
            IsRewardChoicePanelVisible() ||
            IsNonCombatPanelVisible() ||
            IsEncounterChoicePanelVisible() ||
            IsSectorMapPanelVisible() ||
            IsAlliedBaseInteractionMenuVisible() ||
            IsEquipmentMenuVisible() ||
            IsLevelUpPending();

        Time.timeScale = freezeGameplay ? 0f : 1f;
    }

    private bool IsEncounterChoicePanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsEncounterChoiceVisible;
    }

    private bool IsNonCombatPanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsNonCombatVisible;
    }

    private bool IsSectorMapPanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsSectorMapVisible;
    }

    private bool IsSectorWarpInProgress()
    {
        return encounterFlowController != null && encounterFlowController.IsSectorWarpInProgress;
    }

    private bool IsEquipmentMenuVisible()
    {
        return moduleInventoryPanelController != null && moduleInventoryPanelController.IsVisible();
    }

    private bool IsRewardChoicePanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsRewardChoiceVisible;
    }

    private void HandleRewardChoiceInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectRewardChoiceIndex(0);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectRewardChoiceIndex(1);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectRewardChoiceIndex(2);
        }
    }

    private void HandleNonCombatInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
        {
            encounterFlowController?.CompleteActiveNonCombatEncounter();
        }
    }

    private void RestorePlayerHull(float percent)
    {
        EnsurePlayerShipController();
        player = CombatScenePlayerSetupService.RestorePlayerHull(playerShipController, percent);
        RefreshPlayerBindings(player);
    }

    private void AddObjectiveScrapReward(int amount)
    {
        if (amount <= 0 || encounterFlowController == null || encounterFlowController.RunManager == null)
        {
            return;
        }

        encounterFlowController.RunManager.AddScrap(amount);
    }

private void BeginCurrentEncounterObjective()
    {
        EnsureSectorObjectiveController();
        if (sectorObjectiveController == null)
        {
            return;
        }

        EncounterSO currentEncounter = encounterFlowController != null && encounterFlowController.RunManager != null
            ? encounterFlowController.RunManager.CurrentEncounter
            : null;

        SectorObjectiveSO objective = currentEncounter != null ? currentEncounter.objective : null;
        SectorEffectType effect = encounterFlowController != null
            ? encounterFlowController.CurrentSectorEffect
            : SectorEffectType.None;
        ApplyCurrentSectorMovementModifier();

        if (effect == SectorEffectType.AlliedDefense && alliedRepairBaseInstance != null)
        {
            sectorObjectiveController.BeginAlliedDefense(
                alliedRepairBaseInstance,
                player != null ? player.Transform : null);
            return;
        }

        sectorObjectiveController.BeginObjective(objective, player != null ? player.Transform : null);
    }

    private void ApplyCurrentSectorMovementModifier()
    {
        SectorEffectType effect = encounterFlowController != null
            ? encounterFlowController.CurrentSectorEffect
            : SectorEffectType.None;

        float multiplier = effect == SectorEffectType.BlackHole
            ? 0.45f
            : effect == SectorEffectType.GravityWell
                ? 0.68f
                : 1f;

        if (player != null)
        {
            player.SectorMovementMultiplier = multiplier;
            if (sectorEffectVisualController == null)
            {
                sectorEffectVisualController = GetComponent<SectorEffectVisualController>();
                if (sectorEffectVisualController == null)
                {
                    sectorEffectVisualController = gameObject.AddComponent<SectorEffectVisualController>();
                }
            }

            ShipDamageReceiver playerReceiver = player.DamageReceiver != null
                ? player.DamageReceiver
                : player.Transform.GetComponentInChildren<ShipDamageReceiver>(true);
            sectorEffectVisualController.SetPlayerDamageReceiver(playerReceiver);

            Vector3 effectOrigin = player.Transform.position;
            if (encounterFlowController != null && encounterFlowController.TryGetCurrentSectorWorldPosition(out Vector3 sectorOrigin))
            {
                effectOrigin = sectorOrigin;
            }
            sectorEffectVisualController.Show(effect, worldRoot, effectOrigin);
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null)
            {
                enemies[i].SectorMovementMultiplier = multiplier;
            }
        }
    }

    private void TryCompleteEncounter()
    {
        if (GameSettingsService.SpellBrigadeMode || gameOver || IsLevelUpPending() || encounterFlowController == null)
        {
            return;
        }

        RunManager flowRunManager = encounterFlowController.RunManager;
        EncounterSO currentEncounter = flowRunManager != null ? flowRunManager.CurrentEncounter : null;
        int aliveEnemyBaseCount = GetAliveEnemyBaseCount();
        int aliveEnemyCount = GetAliveEnemyCount();

        WaveTimelineSO activeTimeline = GetActiveTimeline();
        bool hasCombatTimeline = activeTimeline != null && activeTimeline.events != null && activeTimeline.events.Count > 0;
        bool requiresBaseObjective = sectorUsesBaseObjective;
        bool requiresCombatResolution = hasCombatTimeline || requiresBaseObjective;

        bool combatCompleted = true;
        if (requiresBaseObjective)
        {
            combatCompleted = aliveEnemyBaseCount <= 0;
        }
        else if (hasCombatTimeline)
        {
            combatCompleted = timelineSpawnController == null ||
                              (timelineSpawnController.IsTimelineFinished && aliveEnemyCount <= 0);
        }

        bool encounterHasObjective =
            currentEncounter != null &&
            currentEncounter.objective != null &&
            currentEncounter.objective.objectiveType != SectorObjectiveType.None;
        bool objectiveCompleted = !encounterHasObjective ||
                                 (sectorObjectiveController != null && sectorObjectiveController.IsObjectiveCompleted);
        bool completionReady = combatCompleted && objectiveCompleted;

        if (!completionReady)
        {
            postCombatCompletionPending = false;
            postCombatCompletionTimer = -1f;
            postCombatPortalOpen = false;
            return;
        }

        bool hasPendingPortalUi = encounterFlowController != null && encounterFlowController.HasPendingPortalUi;
        if (homePortalTransitionTriggered && !postCombatPortalOpen && !hasPendingPortalUi && !IsHomeSectorActive())
        {
            homePortalTransitionTriggered = false;
        }

        if (postCombatPortalOpen || homePortalTransitionTriggered || hasPendingPortalUi)
        {
            // Safety: if portal was marked open but deactivated (or stuck), bring it right back near player!
            if (postCombatPortalOpen && gateTransform != null && !gateTransform.gameObject.activeSelf)
            {
                if (player != null && player.Transform != null)
                {
                    gateTransform.position = new Vector3(player.Transform.position.x, player.Transform.position.y + 8f, 0f);
                }
                ApplyGateVisualStyle(encounterFlowController != null && encounterFlowController.IsCurrentSectorWormhole());
            gateTransform.gameObject.SetActive(true);
            }
            if (postCombatPortalOpen && gateHintText != null && gateHintText.transform.parent != null && gateTransform != null && gateTransform.gameObject.activeSelf)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                gateHintText.text = GameSettingsService.IsRussian
                    ? (encounterFlowController.IsCurrentSectorFinish()
                        ? "Босс уничтожен. Подлетите к порталу, чтобы вернуться домой."
                        : (encounterFlowController.IsCurrentSectorWormhole()
                            ? "Кротовая нора открыта! Подлетите для случайного прыжка."
                            : "Локация очищена. Подлетите к порталу для перехода."))
                    : (encounterFlowController.IsCurrentSectorFinish()
                        ? "Boss defeated. Approach the portal to return home."
                        : (encounterFlowController.IsCurrentSectorWormhole()
                            ? "Wormhole open! Approach for a random jump."
                            : "Sector cleared. Approach the warp gate to jump."));
            }
            return;
        }

        if (!postCombatCompletionPending)
        {
            postCombatCompletionPending = true;
            // Fast crisp sector finish (max 1.5s) instead of waiting sluggishly in an empty sector
            postCombatCompletionTimer = Mathf.Clamp(postCombatCompletionDelay, 0.5f, 1.5f);
            if (gateHintText != null && gateHintText.transform.parent != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                gateHintText.text = encounterFlowController.IsCurrentSectorFinish()
                    ? "Босс уничтожен. Портал домой откроется через " + Mathf.CeilToInt(postCombatCompletionTimer) + " сек."
                    : "Локация очищена. Соберите монеты, переход через " + Mathf.CeilToInt(postCombatCompletionTimer) + " сек.";
            }
            return;
        }

        postCombatCompletionTimer -= Time.deltaTime;
        if (postCombatCompletionTimer > 0f)
        {
            if (gateHintText != null && gateHintText.transform.parent != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                gateHintText.text = encounterFlowController.IsCurrentSectorFinish()
                    ? "Босс уничтожен. Портал домой откроется через " + Mathf.CeilToInt(postCombatCompletionTimer) + " сек."
                    : "Локация очищена. Соберите монеты, переход через " + Mathf.CeilToInt(postCombatCompletionTimer) + " сек.";
            }
            return;
        }

        postCombatCompletionPending = false;
        postCombatCompletionTimer = -1f;
        postCombatPortalOpen = true;
        homePortalTransitionTriggered = false;
        homePortalCountdownTimer = -1f;
        VacuumAllPickupsToPlayer();
        if (availableShips != null && selectedShipIndex >= 0 && selectedShipIndex < availableShips.Count)
        {
            ShipDataSO curShip = availableShips[selectedShipIndex];
            if (ItemRpgProgressionService.AddShipXp(curShip, 45, out int newRpgRank))
            {
                LogMessage(GameSettingsService.IsRussian
                    ? $"★ RPG-ранг корабля повышен до Ур.{newRpgRank}! Бонус сохранится навсегда."
                    : $"★ Ship RPG Rank increased to Lv.{newRpgRank}! Permanent bonus.", "warning");
            }
        }

        if (gateTransform != null)
        {
            if (player != null && player.Transform != null)
            {
                Vector3 portalOffset = new Vector3(0f, Mathf.Max(6f, homePortalSpawnRadius * 0.45f), 0f);
                gateTransform.position = player.Transform.position + portalOffset;
                gateTransform.position = new Vector3(gateTransform.position.x, gateTransform.position.y, 0f);
            }

            ApplyGateVisualStyle(encounterFlowController != null && encounterFlowController.IsCurrentSectorWormhole());
            gateTransform.gameObject.SetActive(true);
            ParticleSystem[] gateParticles = gateTransform.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < gateParticles.Length; i++)
            {
                if (gateParticles[i] != null) gateParticles[i].Play(true);
            }
        }

        if (gateHintText != null && gateHintText.transform.parent != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(true);
            bool isFinish = encounterFlowController.IsCurrentSectorFinish();
            gateHintText.text = isFinish
                ? "Босс уничтожен. [I] Отсек корабля или летите в портал."
                : "Локация очищена! [I] Отсек корабля (+2 клетки) или в портал.";
        }

        // Open Ship Bay ONLY when zero alive enemies remain in the sector!
        if (!encounterFlowController.IsCurrentSectorFinish())
        {
            if (!HasAnyAliveEnemyInSector())
            {
                EnsureShipBayUi().OpenAfterSectorClear(2);
                pendingBayOpenAfterClear = false;
            }
            else
            {
                pendingBayOpenAfterClear = true;
            }
        }
    }

    private bool pendingBayOpenAfterClear;

    private bool HasAnyAliveEnemyInSector()
    {
        if (enemies == null) return false;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip e = enemies[i];
            if (e != null && e.IsAlive()) return true;
        }
        return false;
    }

    private void HandleEncounterChoiceInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectChoiceIndex(0);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectChoiceIndex(1);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectChoiceIndex(2);
        }
    }

    private void StartSelectedCombatEncounter(EncounterSO encounter)
    {
        StartRun(false);
    }

    private void OnSectorTravelStarted()
    {
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        CloseAlliedBaseInteractionMenu();
        ResetSectorRuntimeState();
        autoPilotRetargetDelayTimer = autoPilotEnabled ? 0.9f : 0f;
        postCombatCompletionPending = false;
        postCombatCompletionTimer = -1f;
        sectorObjectiveController?.CleanupObjective();
        if (timelineSpawnController != null)
        {
            timelineSpawnController.ResetRuntime();
            wave = timelineSpawnController.CurrentWave;
        }
    }

    private static void RecallAllDrones(bool recall)
    {
        CompanionDrone[] drones = FindObjectsByType<CompanionDrone>(FindObjectsSortMode.None);
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i] != null) drones[i].RecallToHangar(recall);
        }
    }

    private PlayerShip GetPlayerShip()
    {
        return ResolveActivePlayer();
    }

    public PlayerShip GetPlayerShipForExternalSystems()
    {
        return ResolveActivePlayer();
    }

    private void TrySnapPlayerToCurrentSector()
    {
        if (player == null || player.Transform == null || encounterFlowController == null)
        {
            return;
        }

        Vector3 sectorPosition;
        if (!encounterFlowController.TryGetCurrentSectorWorldPosition(out sectorPosition))
        {
            return;
        }

        Vector3 target = new Vector3(sectorPosition.x, sectorPosition.y, player.Transform.position.z);
        player.Transform.position = target;
        Rigidbody2D rb = player.Transform.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = target;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
        player.Velocity = Vector2.zero;
        player.MoveCommandActive = false;
        movementService?.ResetState();
        combatCameraController?.SetTarget(player.Transform);
        combatCameraController?.SnapToTarget();
    }

    private void ReturnToMainMenu()
    {
        if (startDirectlyFromExternalMenu && !string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
            return;
        }

        gameStarted = false;
        gameOver = false;
        playerDeathExplosionSpawned = false;
        gamePaused = false;
        EnsurePlayerProgressionController();
        playerProgressionController?.ResetRunState();
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        CloseAlliedBaseInteractionMenu();
        ResetSectorRuntimeState();
        ShowPauseMenu(false);
        ShowGameOverPanel(false);
        ShowStartMenu(true);
        startMenuPresenter?.SetPage(StartMenuPage.Main);
        UpdateHud();
    }

    private void HandleInput(float deltaTime)
    {
        EnsureServices();

        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null || inputService == null || movementService == null)
        {
            return;
        }

        if (IsEquipmentMenuOpen())
        {
            activePlayer.MoveCommandActive = false;
            activePlayer.Velocity = Vector2.zero;
            suppressPointerMovementUntilRelease = true;
            return;
        }

        Keyboard keyboard = Keyboard.current;
        UpdateVirtualJoystick();
        if (combatCameraController != null)
        {
            bool pointerOverOverview = false;
            if (Mouse.current != null && combatHudPresenter != null)
            {
                pointerOverOverview = combatHudPresenter.IsOverviewBlocked(Mouse.current.position.ReadValue());
            }
            combatCameraController.Tick(deltaTime, !pointerOverOverview);
            mainCamera = combatCameraController.CurrentCamera;
        }

        Vector2 moveInput = GetMovementVector(keyboard);
        if (moveInput.sqrMagnitude > 0.01f)
        {
            timeSinceManualMoveInput = 0f;
        }
        else
        {
            timeSinceManualMoveInput += Mathf.Max(0f, deltaTime);
        }

        if (moveInput.sqrMagnitude > 0.01f)
        {
            activePlayer.MoveCommandActive = false;
        }

        Vector2 pointerPosition;
        if (TryGetPrimaryPointerDown(out pointerPosition))
        {
            if (pauseMenuPresenter != null && pauseMenuPresenter.IsHudButtonClicked(pointerPosition))
            {
                ConsumeUiPointerDown();
                return;
            }


            if (TrySelectTargetFromOverview(pointerPosition))
            {
                ConsumeUiPointerDown();
                return;
            }

            if (IsGameplayHudBlocked(pointerPosition))
            {
                ConsumeUiPointerDown();
                return;
            }

            if (TrySelectTargetFromWorld(pointerPosition))
            {
                suppressPointerMovementUntilRelease = true;
                return;
            }
        }

        playerModuleController?.TickCooldowns(deltaTime);
        if (autoPilotEnabled)
        {
            playerModuleController?.TickAutopilotCombatModules();
        }
        playerModuleController?.HandleHotkeys(keyboard);
        if (keyboard != null && keyboard.tKey.wasPressedThisFrame && targetingController != null)
        {
            targetingController.ToggleAutoTargetEnabled();
            LogMessage(targetingController.AutoTargetEnabled ? "Автонаведение включено" : "Автонаведение выключено", "info");
        }

        PointerInputState pointerState = inputService.ReadPointerState();
        if (suppressPointerMovementUntilRelease && (!pointerState.HasPointer || !pointerState.PrimaryPressed))
        {
            suppressPointerMovementUntilRelease = false;
        }

        bool pointerBlocked = pointerState.HasPointer &&
                              (IsGameplayHudBlocked(pointerState.ScreenPosition) || suppressPointerMovementUntilRelease);
        Vector3 pointerWorldPosition = pointerState.HasPointer
            ? ScreenToWorldPosition(pointerState.ScreenPosition)
            : activePlayer.Transform.position;

        MovementUpdateContext movementContext = new MovementUpdateContext(
            moveInput,
            pointerBlocked,
            pointerState,
            pointerWorldPosition);
        movementService.UpdateMovement(activePlayer, movementContext, deltaTime);

        UpdatePlayerTargetAssist(deltaTime, moveInput, pointerState);
    }

    private void UpdatePlayerTargetAssist(float deltaTime, Vector2 moveInput, PointerInputState pointerState)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null || targetingController == null)
        {
            return;
        }

        bool hasWeaponEnvelope = TryGetPrimaryWeaponEnvelope(out float weaponRange, out float weaponArcAngle);

        TickAutoPilotSectorAnalysis(deltaTime);

        if (autoPilotRetargetDelayTimer > 0f)
        {
            autoPilotRetargetDelayTimer = Mathf.Max(0f, autoPilotRetargetDelayTimer - deltaTime);
        }

        if (autoPilotEnabled)
        {
            // Priority-locked sector event (Convoy / Cache / Courier): escort like a bodyguard drone instead of tail-hugging!
            if (EventPriorityLocked && ActiveEventTargetTransform != null)
            {
                Transform evTf = ActiveEventTargetTransform;
                float evDist = Vector2.Distance(activePlayer.Transform.position, evTf.position);
                bool isConvoy = convoyEscortController != null && convoyEscortController.IsActive && evTf == convoyEscortController.ConvoyTransform;
                if (isConvoy)
                {
                    // When locked on the convoy mission, ALWAYS stay inside the convoy escort bubble!
                    // Only intercept threats that get close to the convoy (<= 9.5m) while player stays near (<= 8.5m).
                    bool hasNearbyThreat = false;
                    if (enemies != null)
                    {
                        for (int ei = 0; ei < enemies.Count; ei++)
                        {
                            EnemyShip en = enemies[ei];
                            if (en != null && en.IsAlive() && en.Transform != null &&
                                Vector2.Distance(en.Transform.position, evTf.position) <= 9.5f)
                            {
                                hasNearbyThreat = true;
                                break;
                            }
                        }
                    }

                    if (!hasNearbyThreat || evDist > 8.5f)
                    {
                        float orbitAng = Time.time * 1.15f;
                        float orbitRad = 5.4f + Mathf.Sin(Time.time * 0.9f) * 1.2f;
                        Vector3 orbitGoal = evTf.position + new Vector3(Mathf.Cos(orbitAng) * orbitRad, Mathf.Sin(orbitAng) * orbitRad, 0f);
                        orbitGoal.z = activePlayer.Transform.position.z;
                        activePlayer.MoveCommandActive = true;
                        activePlayer.MoveCommandTarget = DeflectAroundStations(activePlayer.Transform.position, orbitGoal, evTf);
                        autoApproachCommandActive = true;
                        autoApproachNavigationTargetActive = true;
                        // Keep acquiring & firing at any hostile in weapon range while escorting the convoy!
                        autoPilotController?.UpdateTarget(activePlayer);
                        if (targetingController != null && targetingController.TryGetPlayerTargetPosition(out Vector3 tgtPos) && hasWeaponEnvelope && Vector2.Distance(activePlayer.Transform.position, tgtPos) <= weaponRange * 1.05f)
                        {
                            // Weapons fire automatically via targetingController while orbiting!
                            return;
                        }
                        if (activePlayer.Velocity.sqrMagnitude > 0.25f)
                        {
                            Quaternion lookMove = Quaternion.Euler(0f, 0f, Mathf.Atan2(activePlayer.Velocity.y, activePlayer.Velocity.x) * Mathf.Rad2Deg - 90f);
                            activePlayer.Transform.rotation = Quaternion.RotateTowards(activePlayer.Transform.rotation, lookMove, Mathf.Max(60f, playerAimTurnSpeed) * deltaTime);
                        }
                        return;
                    }
                    // Threat attacking convoy directly -> intercept while keeping escort lock!
                }
                bool isDefenseStation = sectorObjectiveController != null && sectorObjectiveController.IsAlliedDefenseActive && evTf == sectorObjectiveController.ActiveObjectiveTransform;
                if (isDefenseStation)
                {
                    float zoneR = Mathf.Max(6f, sectorObjectiveController.ActiveDefenseZoneRadius);
                    float orbitRad = Mathf.Clamp(zoneR * 0.56f, 4.2f, zoneR - 2.0f);
                    float orbitAng = Time.time * 0.95f;
                    Vector3 orbitGoal = evTf.position + new Vector3(Mathf.Cos(orbitAng) * orbitRad, Mathf.Sin(orbitAng) * orbitRad, 0f);
                    orbitGoal.z = activePlayer.Transform.position.z;
                    activePlayer.MoveCommandActive = true;
                    activePlayer.MoveCommandTarget = DeflectAroundStations(activePlayer.Transform.position, orbitGoal, evTf);
                    autoApproachCommandActive = true;
                    autoApproachNavigationTargetActive = true;
                    autoPilotController?.UpdateTarget(activePlayer);
                    if (activePlayer.Velocity.sqrMagnitude > 0.25f)
                    {
                        Quaternion lookMove = Quaternion.Euler(0f, 0f, Mathf.Atan2(activePlayer.Velocity.y, activePlayer.Velocity.x) * Mathf.Rad2Deg - 90f);
                        activePlayer.Transform.rotation = Quaternion.RotateTowards(activePlayer.Transform.rotation, lookMove, Mathf.Max(60f, playerAimTurnSpeed) * deltaTime);
                    }
                    return;
                }
                else if (evDist > 3.8f)
                {
                    activePlayer.MoveCommandActive = true;
                    activePlayer.MoveCommandTarget = DeflectAroundStations(activePlayer.Transform.position, evTf.position, evTf);
                    autoApproachCommandActive = true;
                    autoApproachNavigationTargetActive = true;
                    return;
                }
            }
            UpdateAutoPilotTarget(activePlayer);
        }

        if (autoAcquireTargetInWeaponRange && hasWeaponEnvelope)
        {
            targetingController.TickAutoTarget(weaponRange);
        }

        if (!targetingController.TryGetCurrentTargetTransform(out Transform targetTransform) || targetTransform == null)
        {
            activePlayer.SuppressMovementRotation = false;
            activePlayer.AutopilotMoveSpeedMultiplier = 1f;
            if (autoApproachNavigationTargetActive && autoApproachCommandActive && activePlayer.MoveCommandActive)
            {
                // Keep the last navigation point if a portal/base briefly loses its target override.
                return;
            }

            if (autoApproachCommandActive && activePlayer.MoveCommandActive)
            {
                activePlayer.MoveCommandActive = false;
                autoApproachCommandActive = false;
            }
            return;
        }

        Vector2 toTarget = (Vector2)(targetTransform.position - activePlayer.Transform.position);
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float distance = toTarget.magnitude;
        bool combatTarget = targetingController.TargetEnemy != null || targetingController.TargetBase != null;
        if (combatTarget)
        {
            autoApproachNavigationTargetActive = false;
        }
        if (combatTarget && !hasWeaponEnvelope)
        {
            activePlayer.SuppressMovementRotation = false;
            activePlayer.AutopilotMoveSpeedMultiplier = 1f;
            return;
        }

        Vector2 forward = activePlayer.Transform.up.sqrMagnitude > 0.0001f ? (Vector2)activePlayer.Transform.up : Vector2.up;
        float angleToTarget = Vector2.Angle(forward.normalized, toTarget.normalized);
        bool inRange = distance <= weaponRange * 0.98f;
        bool inArc = weaponArcAngle >= 359.9f || angleToTarget <= weaponArcAngle * 0.5f;

        bool manualMoveNow = moveInput.sqrMagnitude > 0.01f ||
                             (pointerState.HasPointer &&
                              pointerState.PrimaryPressed &&
                              !suppressPointerMovementUntilRelease &&
                              !IsGameplayHudBlocked(pointerState.ScreenPosition));
        if (manualMoveNow)
        {
            activePlayer.SuppressMovementRotation = false;
            activePlayer.AutopilotMoveSpeedMultiplier = 1f;
            if (autoApproachCommandActive)
            {
                autoApproachCommandActive = false;
                autoApproachNavigationTargetActive = false;
            }

            if (targetingController.ManualAutoApproachRequested)
            {
                targetingController.ClearManualAutoApproachRequest();
            }
        }

        float targetRadius = ResolveTargetRadius(targetTransform);
        // Stay comfortably INSIDE effective weapon range (old formula used weaponRange + targetRadius*0.45f,
        // causing Valkyrie and short-range ships to stall outside their own firing zone!).
        float combatStandoff = Mathf.Max(2.2f, weaponRange * 0.78f);
        float navigationStandoff = Mathf.Clamp(targetRadius * 0.05f + 0.45f, 0.5f, 1.25f);
        float desiredStandoff = combatTarget ? combatStandoff : navigationStandoff;
        float standoffTolerance = combatTarget ? Mathf.Max(0.8f, weaponRange * 0.16f) : 0.3f;
        bool tooFar = distance > desiredStandoff + standoffTolerance;
        bool tooClose = combatTarget && distance < Mathf.Max(1.6f, weaponRange * 0.45f);

        bool broadsideOrbitMode = autoPilotEnabled && combatTarget && !manualMoveNow && weaponArcAngle >= 300f && weaponRange >= 9f;
        bool movingFarOrRetreating = autoPilotEnabled && combatTarget && !manualMoveNow && (tooFar || tooClose || !inRange);
        // While approaching/retreating/patrolling, face along the actual velocity vector (never fly sideways!).
        // Once settled inside firing envelope, smoothly turn nose toward the target.
        bool forcePursuitTurn = targetingController.ManualAutoApproachRequested ||
                                autoApproachCommandActive ||
                                (autoPilotEnabled && combatTarget && !broadsideOrbitMode && !movingFarOrRetreating);
        activePlayer.SuppressMovementRotation = autoPilotEnabled && combatTarget && !manualMoveNow && !broadsideOrbitMode && !movingFarOrRetreating;
        if (movingFarOrRetreating && activePlayer.Velocity.sqrMagnitude > 0.25f)
        {
            Quaternion moveLook = Quaternion.Euler(0f, 0f, Mathf.Atan2(activePlayer.Velocity.y, activePlayer.Velocity.x) * Mathf.Rad2Deg - 90f);
            float moveTurnSpeed = Mathf.Max(30f, playerAimTurnSpeed) * 0.95f;
            activePlayer.Transform.rotation = Quaternion.RotateTowards(activePlayer.Transform.rotation, moveLook, moveTurnSpeed * deltaTime);
        }
        else if ((enableHullAutoAim || forcePursuitTurn) && !manualMoveNow && !(broadsideOrbitMode && inRange) && (combatTarget || !(IsHomeSectorActive() && distance <= 8f)))
        {
            Quaternion lookRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg - 90f);
            float turnSpeed = Mathf.Max(10f, playerAimTurnSpeed) * (autoPilotEnabled && combatTarget ? 0.85f : 0.75f);
            activePlayer.Transform.rotation = Quaternion.RotateTowards(activePlayer.Transform.rotation, lookRotation, turnSpeed * deltaTime);
        }

        bool canAutoApproachNow = autoPilotEnabled || timeSinceManualMoveInput >= Mathf.Max(0f, autoApproachInputGrace);
        if (autoPilotEnabled && combatTarget && !manualMoveNow)
        {
            activePlayer.AutopilotMoveSpeedMultiplier = tooClose ? 0.34f : tooFar ? 0.82f : 0.42f;
        }
        else
        {
            activePlayer.AutopilotMoveSpeedMultiplier = 1f;
        }

        bool shouldAutoApproachManualTarget = targetingController.ManualAutoApproachRequested;

        if (shouldAutoApproachManualTarget &&
            targetingController.HasManualTargetSelection &&
            !manualMoveNow &&
            canAutoApproachNow)
        {
            if (combatTarget)
            {
                if (tooFar)
                {
                    Vector2 dirToTarget = toTarget.normalized;
                    Vector3 standoffPoint = targetTransform.position - (Vector3)(dirToTarget * desiredStandoff);
                    standoffPoint.z = activePlayer.Transform.position.z;
                    activePlayer.MoveCommandActive = true;
                    activePlayer.MoveCommandTarget = standoffPoint;
                    autoApproachCommandActive = true;
                }
                else
                {
                    activePlayer.MoveCommandActive = false;
                    autoApproachCommandActive = false;
                    autoApproachNavigationTargetActive = false;
                    if (inRange && inArc)
                    {
                        targetingController.ClearManualAutoApproachRequest();
                    }
                }
            }
            else if (tooFar)
            {
                Vector2 dirToTarget = toTarget.normalized;
                Vector3 standoffPoint = targetTransform.position - (Vector3)(dirToTarget * desiredStandoff);
                standoffPoint.z = activePlayer.Transform.position.z;
                activePlayer.MoveCommandActive = true;
                activePlayer.MoveCommandTarget = standoffPoint;
                autoApproachCommandActive = true;
            }
            else
            {
                activePlayer.MoveCommandActive = false;
                autoApproachCommandActive = false;
                autoApproachNavigationTargetActive = false;
                targetingController.ClearManualAutoApproachRequest();
            }
        }
        else if (!autoPilotEnabled &&
                 autoApproachCommandActive &&
                 ((!combatTarget && !tooFar) ||
                  (combatTarget && !tooFar && !tooClose && inRange && inArc)))
        {
            activePlayer.MoveCommandActive = false;
            autoApproachCommandActive = false;
            autoApproachNavigationTargetActive = false;
            if (combatTarget ? inRange && inArc : !tooFar)
            {
                targetingController.ClearManualAutoApproachRequest();
            }
        }
        else if (autoPilotEnabled &&
                 combatTarget &&
                 !manualMoveNow &&
                 canAutoApproachNow &&
                 (tooFar || tooClose))
        {
            Vector2 dirToTarget = toTarget.normalized;
            Vector3 standoffPoint = tooClose
                ? BuildShortRetreatPoint(activePlayer, dirToTarget, desiredStandoff - distance, weaponRange)
                : targetTransform.position - (Vector3)(dirToTarget * desiredStandoff);
            standoffPoint.z = activePlayer.Transform.position.z;
            activePlayer.MoveCommandActive = true;
            activePlayer.MoveCommandTarget = DeflectAroundStations(activePlayer.Transform.position, standoffPoint, targetTransform);
            autoApproachCommandActive = true;
        }
        else if (autoPilotEnabled &&
                 combatTarget &&
                 !manualMoveNow &&
                 canAutoApproachNow &&
                 inRange)
        {
            Vector2 dirToTarget = toTarget.normalized;
            Vector3 maneuverPoint;
            if (broadsideOrbitMode)
            {
                // Broadside sailing-ship orbit: circle tangentially around the target while 360° launchers fire
                Vector2 tangent = new Vector2(-dirToTarget.y, dirToTarget.x);
                float orbitRadius = Mathf.Max(weaponRange * 0.82f, desiredStandoff * 0.88f);
                Vector2 radial = (activePlayer.Transform.position - targetTransform.position).normalized;
                Vector2 orbitDir = (radial + tangent * 0.58f).normalized;
                maneuverPoint = targetTransform.position + (Vector3)(orbitDir * orbitRadius);
                maneuverPoint.z = activePlayer.Transform.position.z;
            }
            else
            {
                maneuverPoint = BuildAutopilotManeuverPoint(activePlayer, dirToTarget, weaponRange);
            }
            activePlayer.MoveCommandActive = true;
            activePlayer.MoveCommandTarget = DeflectAroundStations(activePlayer.Transform.position, maneuverPoint, targetTransform);
            autoApproachCommandActive = true;
        }

        TickAutoPilotStuckGuard(activePlayer, deltaTime, combatTarget, inRange);
    }

    private Vector3 DeflectAroundStations(Vector3 fromPos, Vector3 desiredPoint, Transform currentTarget)
    {
        Vector2 a = fromPos;
        Vector2 b = desiredPoint;
        Vector2 ab = b - a;
        float abLen = ab.magnitude;
        if (abLen < 0.2f) return desiredPoint;

        Vector2 dir = ab / abLen;
        Vector2 bestDeflect = b;
        float closestObsDist = float.MaxValue;

        void TestObstacle(Transform obsTf, float clearance)
        {
            if (obsTf == null || obsTf == currentTarget) return;
            Vector2 c = obsTf.position;
            float proj = Vector2.Dot(c - a, dir);
            if (proj <= 0f || proj >= abLen + clearance) return;
            Vector2 closest = a + dir * proj;
            float perpDist = Vector2.Distance(c, closest);
            if (perpDist < clearance && proj < closestObsDist)
            {
                closestObsDist = proj;
                Vector2 side = (closest - c);
                if (side.sqrMagnitude < 0.001f) side = new Vector2(-dir.y, dir.x);
                side.Normalize();
                bestDeflect = c + side * (clearance + 1.4f);
            }
        }

        if (activeAlliedBases != null)
        {
            for (int i = 0; i < activeAlliedBases.Count; i++)
            {
                if (activeAlliedBases[i] != null) TestObstacle(activeAlliedBases[i].transform, 6.2f);
            }
        }
        if (activeEnemyBases != null)
        {
            for (int i = 0; i < activeEnemyBases.Count; i++)
            {
                if (activeEnemyBases[i] != null && activeEnemyBases[i].IsAlive) TestObstacle(activeEnemyBases[i].transform, 6.8f);
            }
        }

        return new Vector3(bestDeflect.x, bestDeflect.y, fromPos.z);
    }

    private static Vector3 BuildShortRetreatPoint(PlayerShip activePlayer, Vector2 dirToTarget, float distanceError, float weaponRange)
    {
        if (activePlayer == null || activePlayer.Transform == null || dirToTarget.sqrMagnitude <= 0.0001f)
        {
            return Vector3.zero;
        }

        // РЈС…РѕРґРёРј РєРѕСЂРѕС‚РєРёРј С€Р°РіРѕРј: С‚Р°Рє Р°РІС‚РѕРїРёР»РѕС‚ РЅРµ СЃС‚СЂРѕРёС‚ РґР»РёРЅРЅС‹Р№ РјР°СЂС€СЂСѓС‚ РЅР°Р·Р°Рґ Рё РЅРµ Р·Р°СЃС‚СЂРµРІР°РµС‚ РІ oscillation.
        float retreatStep = Mathf.Clamp(
            Mathf.Max(0f, distanceError) + 0.75f,
            1.1f,
            Mathf.Max(2.2f, weaponRange * 0.32f));
        Vector3 point = activePlayer.Transform.position - (Vector3)(dirToTarget.normalized * retreatStep);
        point.z = activePlayer.Transform.position.z;
        return point;
    }

    private static Vector3 BuildAutopilotManeuverPoint(PlayerShip activePlayer, Vector2 dirToTarget, float weaponRange)
    {
        if (activePlayer == null || activePlayer.Transform == null || dirToTarget.sqrMagnitude <= 0.0001f)
        {
            return Vector3.zero;
        }

        // Smooth continuous curved arc steering (prevents jerky snap-flips while weaving cleanly around targets)
        Vector2 normalized = dirToTarget.normalized;
        Vector2 tangent = new Vector2(-normalized.y, normalized.x);
        float arcWave = Mathf.Sin(Time.time * 0.42f);
        Vector2 arcDir = (tangent * (arcWave >= 0f ? 0.88f : -0.88f) + normalized * Mathf.Cos(Time.time * 0.42f) * 0.28f).normalized;
        float step = Mathf.Clamp(weaponRange * 0.28f, 1.4f, 3.2f);
        Vector3 point = activePlayer.Transform.position + (Vector3)(arcDir * step);
        point.z = activePlayer.Transform.position.z;
        return point;
    }

    private static bool ContainsIgnoreCase(string value, string fragment)
    {
        return !string.IsNullOrEmpty(value) &&
               value.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static float ResolveTargetRadius(Transform targetTransform)
    {
        if (targetTransform == null)
        {
            return 0f;
        }

        Collider2D collider = targetTransform.GetComponentInChildren<Collider2D>();
        if (collider != null)
        {
            Bounds bounds = collider.bounds;
            return Mathf.Max(bounds.extents.x, bounds.extents.y);
        }

        SpriteRenderer renderer = targetTransform.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            return Mathf.Max(bounds.extents.x, bounds.extents.y);
        }

        return 0f;
    }

    private bool TryGetPrimaryWeaponEnvelope(out float maxRange, out float maxFiringAngle)
    {
        maxRange = 0f;
        maxFiringAngle = 0f;

        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || state.InstalledWeapons == null)
        {
            return false;
        }

        bool hasWeapon = false;
        int weaponCount = 0;
        float totalRange = 0f;
        float minRange = float.MaxValue;
        for (int i = 0; i < state.InstalledWeapons.Count; i++)
        {
            WeaponDataSO weapon = state.InstalledWeapons[i];
            if (weapon == null)
            {
                continue;
            }

            float baseRange = weapon.maxRange > 0f ? weapon.maxRange : (weapon.projectileMaxDistance > 0f ? weapon.projectileMaxDistance : 6f);
            float range = baseRange + Mathf.Max(0f, player != null ? player.BonusWeaponRange : 0f);
            totalRange += range;
            minRange = Mathf.Min(minRange, range);
            weaponCount++;
            maxFiringAngle = Mathf.Max(maxFiringAngle, Mathf.Clamp(weapon.firingAngle, 0f, 360f));
            hasWeapon = true;
        }

        if (!hasWeapon)
        {
            return false;
        }

        // Use average weapon range blended toward shortest weapon so all turrets stay in range
        float avgRange = totalRange / Mathf.Max(1, weaponCount);
        maxRange = Mathf.Lerp(minRange, avgRange, 0.45f);

        maxRange = Mathf.Max(0.1f, maxRange);
        maxFiringAngle = Mathf.Clamp(maxFiringAngle, 1f, 360f);
        return true;
    }

    private bool IsHomeSectorActive()
    {
        return !GameSettingsService.SpellBrigadeMode && encounterFlowController != null && encounterFlowController.IsCurrentSectorHome();
    }

    private void CompleteHomeSectorViaPortal()
    {
        if (encounterFlowController == null || gameOver || IsLevelUpPending())
        {
            return;
        }

        bool bossFinishPortal = postCombatPortalOpen && encounterFlowController.IsCurrentSectorFinish();
        EncounterCompletionContext context = new EncounterCompletionContext(
            bossFinishPortal ? LocationNodeType.Boss : LocationNodeType.Combat,
            player != null ? player.HullPercent : 1f,
            0f,
            timelineSpawnController != null ? timelineSpawnController.GameTimer : 0f,
            0,
            true,
            0);

        if (bossFinishPortal)
        {
            // Disable autopilot when returning home after boss kill so ship doesn't fly right back into the portal!
            autoPilotController?.SetEnabled(false);
            encounterFlowController.TryCompleteCombatEncounter(context);
            if (!encounterFlowController.ReturnHomeFromFinalSector())
            {
                Debug.LogWarning("SpaceCombatSceneController: не удалось вернуться домой через портал босса.");
            }

            postCombatPortalOpen = false;
            homePortalCountdownTimer = -1f;
            return;
        }

        if (postCombatPortalOpen && encounterFlowController.IsCurrentSectorWormhole())
        {
            homePortalTransitionTriggered = true;
            homePortalCountdownTimer = -1f;
            postCombatPortalOpen = false;
            encounterFlowController.TryCompleteCombatEncounter(context);
            if (!encounterFlowController.TryJumpRandomWormhole())
            {
                Debug.LogWarning("SpaceCombatSceneController: кротовая нора не нашла случайный сектор.");
            }
            return;
        }

        homePortalTransitionTriggered = true;
        homePortalCountdownTimer = -1f;
        encounterFlowController.TryCompleteCombatEncounter(context);
    }

    private Vector2 GetMovementVector(Keyboard keyboard)
    {
        Vector2 moveInput = joystickVector;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) moveInput.y += 1f;
            if (keyboard.sKey.isPressed) moveInput.y -= 1f;
            if (keyboard.aKey.isPressed) moveInput.x -= 1f;
            if (keyboard.dKey.isPressed) moveInput.x += 1f;
        }

        return moveInput.sqrMagnitude > 1f ? moveInput.normalized : moveInput;
    }

    internal bool HandleOverviewPointerClick(Vector2 screenPosition, bool engageAutoApproach)
    {
        bool selected = combatHudPresenter != null &&
                        combatHudPresenter.TrySelectTargetFromOverview(screenPosition, targetingController, engageAutoApproach);
        if (selected && engageAutoApproach)
        {
            ApplyOverviewAutoApproach();
        }

        return selected;
    }

    private bool TrySelectTargetFromOverview(Vector2 screenPosition)
    {
        bool engageAutoApproach = IsOverviewDoubleClick(screenPosition);
        bool selected = combatHudPresenter != null && combatHudPresenter.TrySelectTargetFromOverview(screenPosition, targetingController, engageAutoApproach);
        if (selected)
        {
            lastOverviewClickTime = Time.unscaledTime;
            lastOverviewClickPosition = screenPosition;
            if (engageAutoApproach)
            {
                ApplyOverviewAutoApproach();
            }
        }

        return selected;
    }

    private bool IsOverviewDoubleClick(Vector2 screenPosition)
    {
        float now = Time.unscaledTime;
        if (now - lastOverviewClickTime > OverviewDoubleClickInterval)
        {
            return false;
        }

        return Vector2.Distance(lastOverviewClickPosition, screenPosition) <= OverviewDoubleClickMaxDistance;
    }

    private bool TrySelectTargetFromWorld(Vector2 screenPosition)
    {
        Vector3 worldPosition = ScreenToWorldPosition(screenPosition);
        bool engageAutoApproach = IsWorldDoubleClick(screenPosition);
        bool selected = targetingController != null && targetingController.TrySelectFromWorld(worldPosition, engageAutoApproach);
        if (selected)
        {
            lastWorldClickTime = Time.unscaledTime;
            lastWorldClickPosition = screenPosition;
        }

        return selected;
    }

    private bool IsWorldDoubleClick(Vector2 screenPosition)
    {
        float now = Time.unscaledTime;
        if (now - lastWorldClickTime > WorldDoubleClickInterval)
        {
            return false;
        }

        return Vector2.Distance(lastWorldClickPosition, screenPosition) <= WorldDoubleClickMaxDistance;
    }

    private void ApplyOverviewAutoApproach()
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null || targetingController == null)
        {
            return;
        }

        if (!targetingController.TryGetCurrentTargetTransform(out Transform targetTransform) || targetTransform == null)
        {
            return;
        }

        bool combatTarget = targetingController.TargetEnemy != null || targetingController.TargetBase != null;
        autoApproachNavigationTargetActive = !combatTarget;
        Vector2 toTarget = (Vector2)(targetTransform.position - activePlayer.Transform.position);
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float targetRadius = ResolveTargetRadius(targetTransform);
        float navigationStandoff = Mathf.Clamp(targetRadius * 0.05f + 0.45f, 0.5f, 1.25f);
        float desiredStandoff = combatTarget
            ? Mathf.Max(GetPrimaryWeaponRange() * Mathf.Clamp(autoApproachStandoffFactor, 0.9f, 0.98f), GetPrimaryWeaponRange() + targetRadius * 0.45f)
            : navigationStandoff;

        Vector2 dirToTarget = toTarget.normalized;
        Vector3 standoffPoint = targetTransform.position - (Vector3)(dirToTarget * desiredStandoff);
        standoffPoint.z = activePlayer.Transform.position.z;
        activePlayer.MoveCommandTarget = standoffPoint;
        activePlayer.MoveCommandActive = true;
        autoApproachCommandActive = true;

        Quaternion lookRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg - 90f);
        float turnSpeed = Mathf.Max(10f, playerAimTurnSpeed) * 0.75f;
        activePlayer.Transform.rotation = Quaternion.RotateTowards(activePlayer.Transform.rotation, lookRotation, turnSpeed * Time.deltaTime);
    }

    private float GetPrimaryWeaponRange()
    {
        if (playerModuleController == null || playerModuleController.Modules == null)
        {
            return 0f;
        }

        for (int i = 0; i < playerModuleController.Modules.Count; i++)
        {
            ModuleState module = playerModuleController.Modules[i];
            if (module != null && module.Type == ModuleType.Weapon)
            {
                return Mathf.Max(0.1f, module.OptimalRange + module.FalloffRange);
            }
        }

        return 0f;
    }

    private bool IsGameplayHudBlocked(Vector2 screenPosition)
    {
        if (IsPointerOverAnyUi(screenPosition))
        {
            return true;
        }

        if (combatHudPresenter != null && combatHudPresenter.IsOverviewBlocked(screenPosition))
        {
            return true;
        }

        if (playerModuleController != null && playerModuleController.IsModulePanelBlocked(screenPosition))
        {
            return true;
        }

        if (IsAlliedBaseInteractionMenuVisible())
        {
            return true;
        }

        return false;
    }

    private bool IsPointerOverAnyUi(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return false;
        }

        UiRaycastResults.Clear();
        PointerEventData eventData = new PointerEventData(eventSystem)
        {
            position = screenPosition
        };
        eventSystem.RaycastAll(eventData, UiRaycastResults);

        for (int i = 0; i < UiRaycastResults.Count; i++)
        {
            GameObject hitObject = UiRaycastResults[i].gameObject;
            if (hitObject == null)
            {
                continue;
            }

            Selectable selectable = hitObject.GetComponentInParent<Selectable>();
            if (selectable != null && selectable.interactable)
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateVirtualJoystick()
    {
        if (!useVirtualJoystick || joystickAreaRect == null)
        {
            joystickVector = Vector2.zero;
            return;
        }

        Vector2 pointerPosition = Vector2.zero;
        bool pressed = false;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            pressed = true;
            pointerPosition = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else if (Pointer.current != null && Pointer.current.press.isPressed)
        {
            pressed = true;
            pointerPosition = Pointer.current.position.ReadValue();
        }

        if (!pressed)
        {
            joystickDragging = false;
            joystickVector = Vector2.zero;
            if (joystickKnobImage != null)
            {
                joystickKnobImage.rectTransform.anchoredPosition = Vector2.zero;
            }
            return;
        }

        bool insideJoystick = RectTransformUtility.RectangleContainsScreenPoint(joystickAreaRect, pointerPosition, null);
        if (!joystickDragging && !insideJoystick)
        {
            joystickVector = Vector2.zero;
            return;
        }

        joystickDragging = true;
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickAreaRect, pointerPosition, null, out localPoint);
        // Subtract rect.center so pivot (0,0) and (0.5,0.5) both map center -> (0,0)!
        Vector2 offsetFromCenter = localPoint - joystickAreaRect.rect.center;
        Vector2 halfSize = joystickAreaRect.rect.size * 0.5f;
        float radius = Mathf.Max(1f, Mathf.Min(halfSize.x, halfSize.y));
        Vector2 normalized = offsetFromCenter / radius;
        joystickVector = Vector2.ClampMagnitude(normalized, 1f);
        if (joystickKnobImage != null)
        {
            joystickKnobImage.rectTransform.anchoredPosition = joystickVector * (radius * 0.58f);
        }
    }

    private bool TryGetPrimaryPointerDown(out Vector2 screenPosition)
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            screenPosition = Mouse.current.position.ReadValue();
            return true;
        }

        screenPosition = Vector2.zero;
        return false;
    }

    private Vector3 ScreenToWorldPosition(Vector2 screenPosition)
    {
        Camera camera = mainCamera != null ? mainCamera : Camera.main;
        if (camera == null)
        {
            return Vector3.zero;
        }

        Vector3 world = camera.ScreenToWorldPoint(screenPosition);
        world.z = 0f;
        return world;
    }

    private void UpdatePlayer(float deltaTime)
    {
        if (!player.IsAlive())
        {
            if (!playerDeathExplosionSpawned && player.Transform != null)
            {
                playerDeathExplosionSpawned = true;
                ShipDeathExplosionVfx.Spawn(player.Transform.position, ResolvePlayerVisualRadius(player));
            }

            gameOver = true;
            ShowGameOverPanel(true);
            LogMessage(Localize("log_hull_breach"), "critical");
            statusText.text = Localize("status_gameover");
            return;
        }

        player.UpdateCapacitor(deltaTime);
        player.UpdatePassiveRecovery(deltaTime);
        player.HitFlashTimer = Mathf.Max(0f, player.HitFlashTimer - deltaTime * 3.6f);
        player.ThrusterPulse += deltaTime * (2.4f + player.Velocity.magnitude * 0.4f);
    }

    private static float ResolvePlayerVisualRadius(PlayerShip activePlayer)
    {
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return 1f;
        }

        SpriteRenderer renderer = activePlayer.Transform.GetComponentInChildren<SpriteRenderer>(true);
        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            return Mathf.Max(bounds.extents.x, bounds.extents.y, 0.7f);
        }

        Vector3 scale = activePlayer.Transform.lossyScale;
        return Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 0.7f);
    }

    private void UpdateCombat(float deltaTime)
    {
        Vector3 targetPoint = Vector3.zero;
        Transform playerTargetTransform = null;
        bool hasPlayerTarget = targetingController != null && targetingController.TryGetCurrentTargetTransform(out playerTargetTransform);
        if (hasPlayerTarget && playerTargetTransform != null)
        {
            targetPoint = playerTargetTransform.position;
        }
        float targetRadius = 0f;
        if (targetingController != null)
        {
            targetingController.TryGetCurrentTargetRadius(out targetRadius);
        }
        if (combatAudioController != null)
        {
            combatAudioController.SetPlayerTransform(player != null ? player.Transform : null);
        }
        Action<WeaponDataSO, Vector3, CombatFaction> playWeaponShot = combatAudioController != null
            ? combatAudioController.PlayWeaponShot
            : null;

        CombatUpdateContext context = new CombatUpdateContext
        {
            Player = player,
            Enemies = enemies,
            Modules = playerModuleController != null ? playerModuleController.Modules : null,
            EquipmentState = CurrentEquipmentState,
            TargetEnemy = targetingController != null ? targetingController.TargetEnemy : null,
            HasPlayerTarget = hasPlayerTarget,
            TargetAllowsWeaponFire = targetingController == null || targetingController.TargetAllowsWeaponFire,
            PlayerTargetTransform = playerTargetTransform,
            PlayerTargetPosition = targetPoint,
            PlayerTargetRadius = targetRadius,            EnemyTargetTransform = encounterFlowController != null && encounterFlowController.CurrentSectorEffect == SectorEffectType.AlliedDefense && alliedRepairBaseInstance != null
                ? alliedRepairBaseInstance.transform
                : null,
            EnemyTargetDamageReceiver = encounterFlowController != null && encounterFlowController.CurrentSectorEffect == SectorEffectType.AlliedDefense && alliedRepairBaseInstance != null
                ? alliedRepairBaseInstance.DamageReceiver
                : null,
            EnemyTargetRadius = encounterFlowController != null && encounterFlowController.CurrentSectorEffect == SectorEffectType.AlliedDefense && alliedRepairBaseInstance != null
                ? alliedRepairBaseInstance.DefenseZoneRadius * 0.45f
                : 0f,

            ProjectileRoot = projectileRoot,
            PoolService = poolService,
            Wave = wave,
            Localize = Localize,
            LogMessage = LogMessage,
            UpdateModuleVisual = UpdateModuleVisual,
            PlayWeaponShot = playWeaponShot,
            SpawnScrapPickup = SpawnScrapPickup,
            SpawnSurvivalXpPickup = SpawnSurvivalXpPickup,
            SpawnHybridXpPickup = SpawnHybridXpPickup,
             CameraShake = combatCameraController != null ? combatCameraController.AddExplosionShake : null

        };

        CombatUpdateResult result = combatService.UpdateFrame(context, deltaTime);
        CombatSpellAndVfxController spellController = EnsureSpellController();
        spellController.Tick(this, player, enemies, deltaTime);
        if (targetingController != null)
        {
            targetingController.SetTargetEnemy(result.TargetEnemy);
        }

        if (result.LevelUpRequested)
        {
            playerProgressionController?.HandleLevelUpRequested();
        }
    }

    private void UpdatePerkSelectionInput()
    {
        Vector2 pointerPosition;
        if (TryGetPrimaryPointerDown(out pointerPosition) && IsPointerOverAnyUi(pointerPosition))
        {
            ConsumeUiPointerDown();
        }

        playerProgressionController?.TickPerkSelectionInput();
    }

    private void ConsumeUiPointerDown()
    {
        suppressPointerMovementUntilRelease = true;
        movementService?.ResetState();

        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer != null)
        {
            activePlayer.MoveCommandActive = false;
        }
    }

    private void SpawnSurvivalXpPickup(Vector3 position, EnemyShip enemy, int xpAmount)
    {
        EnsureSurvivalDirector().RegisterEnemyKill(
            position,
            enemy,
            xpAmount,
            player,
            worldRoot,
            amount => AddExternalExperience(amount));
    }

    private void SpawnHybridXpPickup(Vector3 position, EnemyShip enemy, int xpAmount)
    {
        if (worldRoot == null || xpAmount <= 0 || player == null) return;
        float comboMul = EnsureKillComboTracker().RewardMultiplier;
        int boostedXp = Mathf.Max(1, Mathf.RoundToInt(xpAmount * comboMul));
        XpOrbPickupBehaviour.OrbKind kind = (enemy != null && enemy.IsElite)
            ? XpOrbPickupBehaviour.OrbKind.EliteXp
            : (boostedXp >= 25 ? XpOrbPickupBehaviour.OrbKind.MediumXp : XpOrbPickupBehaviour.OrbKind.SmallXp);

        XpOrbPickupBehaviour.Spawn(
            worldRoot,
            position,
            kind,
            boostedXp,
            player,
            amt =>
            {
                if (player == null) return;
                player.AddExperience(amt);
                int lvSafety = 0;
                while (player.Experience >= player.ExperienceToNext && player.ExperienceToNext > 0 && !IsLevelUpPending() && lvSafety++ < 10)
                {
                    playerProgressionController?.HandleLevelUpRequested();
                    if (IsLevelUpPending()) break;
                }
            },
            null);
    }

    private void SpawnScrapPickup(Vector3 position, EnemyShip enemy)
    {
        Transform hudCanvas = combatSceneReferences != null && combatSceneReferences.HudCanvas != null
            ? combatSceneReferences.HudCanvas.transform
            : null;
        EnsureKillComboTracker().RegisterKill(hudCanvas);
        CombatSpellAndVfxController spellController = GetComponent<CombatSpellAndVfxController>();
        if (spellController != null)
        {
            bool isElite = enemy != null && enemy.IsElite;
            spellController.SpawnExplosion(position, isElite ? new Color(1f, 0.45f, 0.22f, 1f) : new Color(0.35f, 0.88f, 1f, 1f), isElite ? 1.6f : 1.05f, isElite ? 16 : 10);
        }

        RunResources resources = encounterFlowController != null && encounterFlowController.RunManager != null
            ? encounterFlowController.RunManager.Resources
            : null;

        if (resources == null || worldRoot == null)
        {
            return;
        }

        int baseScrap = enemy != null && enemy.ScrapDropAmount > 0 ? enemy.ScrapDropAmount : UnityEngine.Random.Range(1, 4);
        int amount = Mathf.Max(1, Mathf.RoundToInt(baseScrap * EnsureKillComboTracker().RewardMultiplier));
        GameObject pickupObject = new GameObject("ScrapPickup");
        pickupObject.transform.SetParent(worldRoot, true);
        pickupObject.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = pickupObject.AddComponent<SpriteRenderer>();
        renderer.color = Color.white;
        renderer.sortingOrder = 10;

        ScrapPickupBehaviour pickup = pickupObject.AddComponent<ScrapPickupBehaviour>();
        pickup.Initialize(
            amount,
            resources,
            player != null ? player.Transform : null,
            (collectedAmount, total) => LogMessage("Scrap +" + collectedAmount + " (всего: " + total + ")", "warning"),
            player != null ? player.BonusPickupRange : 0f);
        // Module & weapon drops from enemies disabled — players acquire/arrange gear in the Ship Bay!
    }

private void TrySpawnGuaranteedModulePickup(Vector3 position)
    {
        if (firstEnemyModuleDropGranted)
        {
            return;
        }

        List<ModuleDataSO> drops = new List<ModuleDataSO>();
        if (guaranteedFirstKillModuleDrops != null && guaranteedFirstKillModuleDrops.Count > 0)
        {
            for (int i = 0; i < guaranteedFirstKillModuleDrops.Count; i++)
            {
                if (guaranteedFirstKillModuleDrops[i] != null)
                {
                    drops.Add(guaranteedFirstKillModuleDrops[i]);
                }
            }
        }
        else
        {
            AddResourceModuleDrop(drops, guaranteedFirstKillModuleDrop, "Modules/Reactor");
            AddResourceModuleDrop(drops, null, "Modules/Armor");
            AddResourceModuleDrop(drops, null, "Modules/Engine");
        }

        if (drops.Count <= 0 || worldRoot == null)
        {
            return;
        }

        firstEnemyModuleDropGranted = true;
        for (int i = 0; i < drops.Count; i++)
        {
            float angle = drops.Count <= 1 ? 0f : (Mathf.PI * 2f * i) / drops.Count;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.55f;
            SpawnModulePickup(drops[i], position + offset);
        }
    }

private static void AddResourceModuleDrop(List<ModuleDataSO> drops, ModuleDataSO preferredModule, string resourcePath)
    {
        if (drops == null)
        {
            return;
        }

        ModuleDataSO module = preferredModule != null ? preferredModule : Resources.Load<ModuleDataSO>(resourcePath);
        if (module != null && !drops.Contains(module))
        {
            drops.Add(module);
        }
    }

    private void SpawnModulePickup(ModuleDataSO module, Vector3 position)
    {
        if (module == null || worldRoot == null)
        {
            return;
        }

        GameObject pickupObject = guaranteedFirstKillModulePickupPrefab != null
            ? Instantiate(guaranteedFirstKillModulePickupPrefab)
            : new GameObject("ModulePickup_" + module.name);
        pickupObject.name = "ModulePickup_" + module.name;
        pickupObject.transform.SetParent(worldRoot, true);
        pickupObject.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = pickupObject.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = pickupObject.AddComponent<SpriteRenderer>();
        }

        renderer.sortingOrder = 19;
        renderer.sprite = module.icon != null ? module.icon : circleSprite;
        renderer.color = module.icon != null ? Color.white : new Color(0.38f, 0.92f, 1f, 0.95f);

        ModulePickupBehaviour pickup = pickupObject.GetComponent<ModulePickupBehaviour>();
        if (pickup == null)
        {
            pickup = pickupObject.AddComponent<ModulePickupBehaviour>();
        }

        pickup.Initialize(
            module,
            player != null ? player.Transform : null,
            collectedModule =>
            {
                AddModuleToInventory(collectedModule);
                string moduleName = collectedModule != null && !string.IsNullOrWhiteSpace(collectedModule.displayName)
                    ? collectedModule.displayName
                    : "Module";
                LogMessage("Модуль получен: " + moduleName, "info");
            },
            player != null ? player.BonusPickupRange : 0f);
    }


    private void UpdateTimelineSpawner(float deltaTime)
    {
        if (IsHomeSectorActive() && UpdateBossTestPortal(deltaTime))
        {
            return;
        }

        bool portalAvailable = postCombatPortalOpen || IsHomeSectorActive();
        if (portalAvailable)
        {
            if (gateHintText != null && gateTransform != null && gateTransform.gameObject.activeSelf && player != null && player.Transform != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                float distance = Vector2.Distance(player.Transform.position, gateTransform.position);
                bool canUse = distance <= Mathf.Max(1f, homePortalInteractDistance);
                // Keep portal reachable if player flew very far away in a cleared combat sector
                if (postCombatPortalOpen && !IsHomeSectorActive() && distance > 42f && !homePortalTransitionTriggered)
                {
                    gateTransform.position = player.Transform.position + new Vector3(0f, 10f, 0f);
                    distance = 10f;
                    LogMessage(GameSettingsService.IsRussian ? "Портал стабилизирован рядом с кораблём" : "Warp gate stabilized nearby", "info");
                }
                bool hasPortalUi = encounterFlowController != null && encounterFlowController.HasPendingPortalUi;
                if (homePortalTransitionTriggered)
                {
                    if (!hasPortalUi && !canUse)
                    {
                        homePortalTransitionTriggered = false;
                        homePortalCountdownTimer = -1f;
                        RecallAllDrones(false);
                    }
                    else
                    {
                        if (hasPortalUi)
                        {
                            gateHintText.text = GameSettingsService.IsRussian ? "Переход..." : "Jumping...";
                            UpdateHomePortalWorldCountdown(0);
                        }
                        else
                        {
                            gateHintText.text = GameSettingsService.IsRussian
                                ? "Выйдите и снова войдите в портал для прыжка"
                                : "Leave and re-enter the warp gate to jump";
                            UpdateHomePortalWorldCountdown(-1);
                        }
                        return;
                    }
                }

                if (!canUse)
                {
                    if (homePortalCountdownTimer >= 0f)
                    {
                        RecallAllDrones(false);
                    }
                    homePortalCountdownTimer = -1f;
                    gateHintText.text = postCombatPortalOpen
                        ? (GameSettingsService.IsRussian ? "Локация очищена: подлетите к порталу" : "Sector cleared: approach the warp gate")
                        : (GameSettingsService.IsRussian ? "Домашний сектор: подлетите к порталу" : "Home sector: approach the warp gate");
                    UpdateHomePortalWorldCountdown(-1);
                    return;
                }

                if (homePortalCountdownTimer < 0f)
                {
                    homePortalCountdownTimer = Mathf.Max(0.5f, homePortalCountdownDuration);
                    RecallAllDrones(true);
                }
                else
                {
                    homePortalCountdownTimer -= deltaTime;
                }

                int secondsLeft = Mathf.Max(0, Mathf.CeilToInt(homePortalCountdownTimer));
                gateHintText.text = postCombatPortalOpen && encounterFlowController.IsCurrentSectorFinish()
                    ? "Возврат домой через портал: " + secondsLeft
                    : "Переход через портал: " + secondsLeft;
                UpdateHomePortalWorldCountdown(secondsLeft);
                if (homePortalCountdownTimer <= 0f)
                {
                    CompleteHomeSectorViaPortal();
                }
            }
            return;
        }

        UpdateHomePortalWorldCountdown(-1);

        if (sectorUsesBaseObjective)
        {
            if (gateHintText != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                int aliveEnemyBaseCount = GetAliveEnemyBaseCount();
                gateHintText.text = aliveEnemyBaseCount > 0
                    ? "Базы противника: " + aliveEnemyBaseCount + ". Уничтожьте все базы."
                    : "Базы уничтожены. Добейте оставшихся противников.";
            }
            return;
        }

        WaveTimelineSO activeTimeline = GetActiveTimeline();
        if (timelineSpawnController == null)
        {
            return;
        }

        timelineSpawnController.SetCamera(mainCamera != null ? mainCamera : Camera.main);
        timelineSpawnController.SetPlayerForward(player != null && player.Transform != null
            ? player.Transform.up
            : Vector2.up);
        timelineSpawnController.Tick(
            deltaTime,
            activeTimeline,
            player != null && player.Transform != null ? player.Transform.position : Vector3.zero);
        wave = timelineSpawnController.CurrentWave;

        if (activeTimeline == null || activeTimeline.events == null || activeTimeline.events.Count == 0)
        {
            if (gateHintText != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                if (sectorObjectiveController != null && sectorObjectiveController.HasActiveObjective)
                {
                    gateHintText.text = sectorObjectiveController.ProgressText;
                }
                else
                {
                    gateHintText.text = Localize("timeline_missing");
                }
            }
            return;
        }

        if (timelineSpawnController.SpawnedThisFrame > 0)
        {
            targetingController?.UpdateTargetState();
            LogMessage(Localize("log_hostiles") + enemies.Count);
        }

        if (gateHintText != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(true);
            float nextEventTime = timelineSpawnController.NextEventTime;
            if (nextEventTime < 0f)
            {
                gateHintText.text = Localize("timeline_complete");
            }
            else
            {
                float timeLeft = Mathf.Max(0f, nextEventTime - timelineSpawnController.GameTimer);
                gateHintText.text = Localize("timeline_next_event") + timeLeft.ToString("0.0") + Localize("seconds_short");
            }
        }
    }

    private void UpdateHomePortalWorldCountdown(int seconds)
    {
        if (homePortalCountdownWorldText == null)
        {
            return;
        }

        if (seconds < 0)
        {
            homePortalCountdownWorldText.text = string.Empty;
            homePortalCountdownWorldText.gameObject.SetActive(false);
            return;
        }

        homePortalCountdownWorldText.transform.localPosition = new Vector3(0f, homePortalCountdownTextHeight, 0f);
        homePortalCountdownWorldText.fontSize = homePortalCountdownTextSize;
        homePortalCountdownWorldText.text = seconds.ToString();
        homePortalCountdownWorldText.gameObject.SetActive(true);
    }

    private void UpdateVisuals()
    {
        if (player != null && player.ShieldVisual != null)
        {
            player.ShieldVisual.SetShieldState(player.ShieldPercent, player.HitFlashTimer);
        }
        else if (player != null && player.AuraRenderer != null)
        {
            ApplyShieldVisual(player.AuraRenderer, player.BaseAuraColor, player.ShieldPercent, player.HitFlashTimer, 0f);
        }

        if (player != null && player.BodyRenderer != null)
        {
            player.BodyRenderer.color = Color.Lerp(player.BaseBodyColor, new Color(1f, 0.28f, 0.28f, 1f), player.HitFlashTimer);
            player.BodyRenderer.transform.localRotation = player.BaseBodyLocalRotation;
        }

        if (player != null && player.VisualRoot != null)
        {
            bool sectorWarping = IsSectorWarpInProgress();
            if (player.Transform != null && player.DodgePhysicalTimer > 0f)
            {
                float duration = Mathf.Max(0.01f, player.DodgePhysicalDuration);
                float previousElapsed = Mathf.Clamp01((duration - player.DodgePhysicalTimer) / duration);
                player.DodgePhysicalTimer = Mathf.Max(0f, player.DodgePhysicalTimer - Time.deltaTime);
                float currentElapsed = Mathf.Clamp01((duration - player.DodgePhysicalTimer) / duration);
                float previousCurve = 1f - Mathf.Pow(1f - previousElapsed, 3f);
                float currentCurve = 1f - Mathf.Pow(1f - currentElapsed, 3f);
                float deltaDistance = Mathf.Max(0f, player.DodgePhysicalDistance) * (currentCurve - previousCurve);
                Vector2 physicalDirection = player.DodgePhysicalDirection.sqrMagnitude > 0.0001f
                    ? player.DodgePhysicalDirection.normalized
                    : Vector2.right;
                player.Transform.position += new Vector3(physicalDirection.x, physicalDirection.y, 0f) * deltaDistance;
                player.DodgePhysicalAppliedDistance += deltaDistance;
            }

            float speed01 = Mathf.Clamp01(player.Velocity.magnitude / Mathf.Max(0.1f, player.Speed * player.SpeedMultiplier));
            float dtVis = Mathf.Max(0.0001f, Time.deltaTime);
            if (player.Transform != null)
            {
                float curHeading = player.Transform.eulerAngles.z;
                if (!player.HasPrevHeading) { player.PrevHeadingDeg = curHeading; player.HasPrevHeading = true; }
                float turnRateDeg = Mathf.DeltaAngle(player.PrevHeadingDeg, curHeading) / dtVis;
                player.PrevHeadingDeg = curHeading;
                float targetBank = sectorWarping ? 0f : Mathf.Clamp(-turnRateDeg * 0.10f, -12f, 12f);
                player.BankRollDeg = Mathf.Lerp(player.BankRollDeg, targetBank, Mathf.Clamp01(dtVis * 6.5f));
            }
            float playerSway = sectorWarping ? 0f : Mathf.Sin(Time.time * 2.6f) * 1.6f * speed01;
            float pitchDip = sectorWarping ? 0f : speed01 * -3.0f;
            player.VisualRoot.localRotation = player.BaseVisualRootLocalRotation * Quaternion.Euler(pitchDip, player.BankRollDeg, playerSway);
            EnsureHullDepthShadow(player.BodyRenderer);

            if (!sectorWarping && player.DodgeVisualTimer > 0f)
            {
                player.DodgeVisualTimer = Mathf.Max(0f, player.DodgeVisualTimer - Time.deltaTime);
            }
            else if (sectorWarping)
            {
                player.DodgeVisualTimer = 0f;
            }

            player.VisualRoot.localPosition = player.BaseVisualRootLocalPosition;
        }

        if (player != null && player.ThrusterRenderer != null)
        {
            float thrustAmount = Mathf.Clamp01(player.Velocity.magnitude / Mathf.Max(0.1f, player.Speed * player.SpeedMultiplier));
            float pulse = 0.7f + Mathf.Sin(player.ThrusterPulse * 7f) * 0.18f;
            Color color = new Color(1f, 0.74f, 0.3f, Mathf.Lerp(0.12f, 0.78f, thrustAmount) * pulse);
            player.ThrusterRenderer.color = color;
        }
        if (player != null && player.ThrusterEffect != null)
        {
            float baseSpeed = Mathf.Max(0.1f, player.Speed);
            float thrustAmount = Mathf.Clamp(player.Velocity.magnitude / baseSpeed, 0f, 1.55f);
            player.ThrusterEffect.SetIntensity(thrustAmount);
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy.ShieldVisual != null)
            {
                float shieldHitFlash = Mathf.Max(enemy.HitFlashTimer, enemy.AttackFlashTimer * 0.35f);
                enemy.ShieldVisual.SetShieldState(enemy.ShieldPercent, shieldHitFlash);
            }
            else if (enemy.ShieldRenderer != null)
            {
                float shieldHitFlash = Mathf.Max(enemy.HitFlashTimer, enemy.AttackFlashTimer * 0.35f);
                ApplyShieldVisual(enemy.ShieldRenderer, enemy.BaseShieldColor, enemy.ShieldPercent, shieldHitFlash, i * 0.47f);
            }

            if (enemy.BodyRenderer != null)
            {
                float flash = Mathf.Max(enemy.HitFlashTimer, enemy.AttackFlashTimer * 0.4f);
                Color baseC = enemy.BaseBodyColor;
                if (enemy.StunTimer > 0f)
                {
                    float empPulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 18f);
                    baseC = Color.Lerp(baseC, new Color(0.35f, 0.90f, 1.0f, 1f), empPulse * 0.65f);
                }
                else if (enemy.SlowTimer > 0f)
                {
                    baseC = Color.Lerp(baseC, new Color(0.55f, 0.62f, 1.0f, 1f), 0.42f);
                }
                enemy.BodyRenderer.color = Color.Lerp(baseC, new Color(1f, 0.25f, 0.25f, 1f), flash);
                float dtVis = Mathf.Max(0.0001f, Time.deltaTime);
                if (enemy.Transform != null)
                {
                    float curH = enemy.Transform.eulerAngles.z;
                    if (!enemy.HasPrevHeading) { enemy.PrevHeadingDeg = curH; enemy.HasPrevHeading = true; }
                    float turnRate = Mathf.DeltaAngle(enemy.PrevHeadingDeg, curH) / dtVis;
                    enemy.PrevHeadingDeg = curH;
                    enemy.BankRollDeg = Mathf.Lerp(enemy.BankRollDeg, Mathf.Clamp(-turnRate * 0.14f, -20f, 20f), Mathf.Clamp01(dtVis * 6f));
                }
                Vector3 fwdAxisLocal = Quaternion.Inverse(enemy.BaseBodyLocalRotation) * Vector3.up;
                enemy.BodyRenderer.transform.localRotation = enemy.BaseBodyLocalRotation * Quaternion.AngleAxis(enemy.BankRollDeg, fwdAxisLocal);
                EnsureHullDepthShadow(enemy.BodyRenderer);
            }

            if (enemy.ThrusterRenderer != null)
            {
                float thrustMul = enemy.StunTimer > 0f ? 0.05f : (enemy.BurnoutSlowTimer > 0f ? 0.12f : (enemy.AfterburnerRetreatTimer > 0f ? 1.35f : 1f));
                float pulse = (0.4f + Mathf.Sin(Time.time * 8f + i) * 0.15f + enemy.AttackFlashTimer * 0.35f) * thrustMul;
                enemy.ThrusterRenderer.color = enemy.AfterburnerRetreatTimer > 0f
                    ? new Color(1f, 0.72f, 0.28f, Mathf.Clamp01(pulse))
                    : new Color(1f, 0.36f, 0.22f, Mathf.Clamp01(pulse));
            }
            if (enemy.ThrusterEffect != null)
            {
                float effectInt = enemy.StunTimer > 0f ? 0f : (enemy.BurnoutSlowTimer > 0f ? 0.08f : (enemy.AfterburnerRetreatTimer > 0f ? 1.0f : 0.55f + enemy.AttackFlashTimer * 0.35f));
                enemy.ThrusterEffect.SetIntensity(effectInt);
            }
        }

        targetingController?.TickVisuals();
        moveCommandVisualController?.Tick();
    }

    private static Material sharedHullShadowMaterial;
    private static readonly Dictionary<SpriteRenderer, SpriteRenderer> cachedHullShadows = new Dictionary<SpriteRenderer, SpriteRenderer>(64);
    private static int hullShadowPruneCounter;

    private static void EnsureHullDepthShadow(SpriteRenderer body)
    {
        if (body == null || body.sprite == null)
        {
            return;
        }

        if (++hullShadowPruneCounter >= 600)
        {
            hullShadowPruneCounter = 0;
            if (cachedHullShadows.Count > 128) cachedHullShadows.Clear();
        }

        if (!cachedHullShadows.TryGetValue(body, out SpriteRenderer shadowSr) || shadowSr == null)
        {
            Transform existing = body.transform.Find("HullDepthShadow");
            if (existing == null)
            {
                GameObject shadowGo = new GameObject("HullDepthShadow");
                shadowGo.transform.SetParent(body.transform, false);
                shadowGo.transform.localRotation = Quaternion.identity;
                shadowGo.transform.localScale = new Vector3(1.02f, 1.02f, 1f);
                shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                shadowSr.sprite = body.sprite;
                shadowSr.sortingLayerID = body.sortingLayerID;
                shadowSr.sortingOrder = Mathf.Max(0, body.sortingOrder - 5);
                shadowSr.color = new Color(0.01f, 0.02f, 0.04f, 0.17f);
                if (sharedHullShadowMaterial == null)
                {
                    Shader unlitSh = Shader.Find("Sprites/Default");
                    if (unlitSh != null)
                    {
                        sharedHullShadowMaterial = new Material(unlitSh) { hideFlags = HideFlags.HideAndDontSave };
                    }
                }
                if (sharedHullShadowMaterial != null)
                {
                    shadowSr.sharedMaterial = sharedHullShadowMaterial;
                }
            }
            else
            {
                shadowSr = existing.GetComponent<SpriteRenderer>();
                if (shadowSr != null && sharedHullShadowMaterial != null && shadowSr.sharedMaterial != sharedHullShadowMaterial)
                {
                    shadowSr.sharedMaterial = sharedHullShadowMaterial;
                }
            }
            if (shadowSr != null)
            {
                cachedHullShadows[body] = shadowSr;
            }
        }

        if (shadowSr == null) return;
        if (shadowSr.sprite != body.sprite) shadowSr.sprite = body.sprite;
        int wantOrder = Mathf.Max(0, body.sortingOrder - 5);
        if (shadowSr.sortingOrder != wantOrder) shadowSr.sortingOrder = wantOrder;

        // Keep drop shadow subtle, beneath hull/thrusters/shields, and consistently bottom-right (+X, -Y)
        Vector3 worldShadowPos = body.transform.position + new Vector3(0.11f, -0.11f, 0f);
        shadowSr.transform.position = worldShadowPos;
    }

    private void ApplyShieldVisual(SpriteRenderer renderer, Color baseColor, float shieldPercent, float hitFlash, float pulseOffset)
    {
        if (renderer == null)
        {
            return;
        }

        renderer.sortingOrder = Mathf.Max(renderer.sortingOrder, 8);

        float clampedPercent = Mathf.Clamp01(shieldPercent);
        float hit = Mathf.Clamp01(hitFlash);
        float pulse = 1f + Mathf.Sin((Time.time + pulseOffset) * shieldPulseSpeed) * shieldPulseAlpha;
        float alpha = baseColor.a * clampedPercent * pulse * (1f + hit * shieldHitAlphaBoost);

        Color shieldColor = Color.Lerp(baseColor, shieldHitTint, hit * shieldHitTintStrength);
        shieldColor.a = Mathf.Clamp01(alpha);
        renderer.color = shieldColor;
        renderer.enabled = shieldColor.a > 0.001f;
    }

    private void UpdateSectorEffectWarning()
    {
        if (sectorEffectWarningText == null)
        {
            return;
        }

        SectorEffectType effect = gameStarted && !gameOver && encounterFlowController != null
            ? encounterFlowController.CurrentSectorEffect
            : SectorEffectType.None;
        if (effect == SectorEffectType.None)
        {
            sectorEffectWarningText.text = string.Empty;
            sectorEffectWarningText.gameObject.SetActive(false);
            return;
        }

        bool debuff = effect.IsDebuff();
        sectorEffectWarningText.color = debuff
            ? new Color(1f, 0.42f, 0.24f, 1f)
            : new Color(0.35f, 1f, 0.58f, 1f);
        string prefix = debuff ? "ДЕБАФ СЕКТОРА: " : "ЭФФЕКТ СЕКТОРА: ";
        sectorEffectWarningText.text = prefix + effect.GetDisplayName() + "  |  " + effect.GetDescription();
        sectorEffectWarningText.gameObject.SetActive(true);
    }

    private void UpdateHud()
    {
        if (combatLogPresenter != null)
        {
            combatLogPresenter.Refresh();
        }
        bool levelUpPending = IsLevelUpPending();
        pauseMenuPresenter?.SetHudButtonVisible(gameStarted && !gameOver && !gamePaused && !levelUpPending);
        SetAutoPilotButtonVisible(gameStarted && !gameOver && !gamePaused && !levelUpPending);
        UpdateAlliedBaseInteractionUi();
        UpdateSectorEffectWarning();

        string shipName = (availableShips != null && availableShips.Count > 0 && selectedShipIndex >= 0 && selectedShipIndex < availableShips.Count)
            ? availableShips[selectedShipIndex].displayName
            : "-";
        int scrapAmount = 0;
        if (encounterFlowController != null && encounterFlowController.RunManager != null && encounterFlowController.RunManager.Resources != null)
        {
            scrapAmount = encounterFlowController.RunManager.Resources.Scrap;
        }
        // Completed events vanish cleanly from the Overview panel!
        bool hasConvoyEvent = convoyEscortController != null && convoyEscortController.IsActive;
        bool hasSpecialEvent = specialEventController != null && specialEventController.IsActive;
        bool hasObjective = (sectorObjectiveController != null && sectorObjectiveController.HasActiveObjective && !sectorObjectiveController.IsObjectiveCompleted)
                            || hasConvoyEvent || hasSpecialEvent;
        if (!hasObjective && EventPriorityLocked) EventPriorityLocked = false;
        string objectiveProgressText = hasConvoyEvent
            ? convoyEscortController.StatusText
            : (hasSpecialEvent
                ? specialEventController.StatusText
                : (hasObjective ? sectorObjectiveController.ProgressText : string.Empty));
        float objectiveProgress01 = hasConvoyEvent
            ? convoyEscortController.Progress01
            : (hasSpecialEvent
                ? specialEventController.Progress01
                : (hasObjective ? sectorObjectiveController.Progress01 : 0f));
        combatHudPresenter?.Tick(new CombatHudContext
        {
            Player = player,
            Enemies = enemies,
            EnemyBases = activeEnemyBases,
            AlliedBases = activeAlliedBases,
            Modules = playerModuleController != null ? playerModuleController.ReadOnlyModules : null,
            EquipmentState = CurrentEquipmentState,
            TargetingController = targetingController,
            PortalTransform = ActivePortalTransform,
            CurrentWave = wave,
            GameStarted = gameStarted,
            GameOver = gameOver,
            LevelUpPending = levelUpPending,
            UseVirtualJoystick = useVirtualJoystick,
            ShipName = shipName,
            Scrap = scrapAmount,
            HasObjective = hasObjective,
            ObjectiveProgressText = objectiveProgressText,
            ObjectiveProgress01 = objectiveProgress01
        });

        if (statusText != null && (combatHudPresenter == null || combatHudPresenter.StatusText == null))
        {
            statusText.text = !gameStarted
                ? Localize("status_menu")
                : gameOver
                    ? Localize("status_gameover")
                    : levelUpPending
                        ? Localize("status_levelup")
                        : useVirtualJoystick ? Localize("status_play_mobile") : Localize("status_play_desktop");
        }

        if (!gameStarted && gateHintText != null && gateHintText.transform.parent != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(false);
        }
    }

    private bool IsLevelUpPending()
    {
        return playerProgressionController != null && playerProgressionController.LevelUpPending;
    }

    private void UpdateModuleVisual(ModuleState module)
    {
        combatHudPresenter?.UpdateModuleVisual(module);
    }
}
