using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class SpaceCombatSceneController : MonoBehaviour
{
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

        autoPilotController?.RefreshForPlayer(currentPlayer);
    }

    private void Awake()
    {
        EnsureServices();
        EnsureCombatSceneReferences();
        LoadSettings();
        EnsureCombatAudioController();
        EnsureCombatLogPresenter();
        EnsureCombatCameraController();
        EnsureEncounterChoicePresenter();
        EnsureNonCombatEncounterPresenter();
        EnsureRewardChoicePresenter();
        EnsureRunRewardController();
        EnsurePauseMenuPresenter();
        EnsureConfirmationDialogPresenter();
        EnsureGameOverPresenter();
        EnsurePerkSelectionPresenter();
        EnsurePlayerProgressionController();
        EnsureStartMenuPresenter();
        EnsureEncounterFlowController();
        EnsureSectorObjectiveController();
        EnsureTimelineSpawnController();
        ValidateSerializedReferences();
        useVirtualJoystick = GameSettingsService.ShouldUseVirtualJoystick(platformService);
        CreateSprites();
        CreateStarterShips();
        BuildWorld();
        EnsureSectorObjectiveController();
        EnsurePlayerShipController();
        EnsurePlayerModuleController();
        EnsureModuleInventoryPanelController();
        EnsurePlayerProgressionController();
        EnsureEnemySpawner();
        EnsureTargetingController();
        EnsureMoveCommandVisualController();
        EnsureMinimapController();
        SpawnPlayer();
        EnsurePlayerModuleController();
        EnsurePlayerProgressionController();
        EnsureBackgroundController();
        EnsureCombatAudioController();
        EnsureCombatCameraController();
        EnsureTimelineSpawnController();
        EnsureTargetingController();
        EnsureMoveCommandVisualController();
        EnsureMinimapController();
        SelectShip(GetInitialShipIndex());
        BuildHud();
        EnsureEncounterChoiceUi();
        EnsureNonCombatUi();
        EnsureRewardChoiceUi();
        ApplyPerformanceSettings();
        ApplyMasterVolume();
        RefreshLocalizedTexts();

        bool launchDirect = startDirectlyFromExternalMenu || GameSettingsService.LaunchedFromExternalMenu;
        GameSettingsService.LaunchedFromExternalMenu = false;

        if (launchDirect)
        {
            ShowStartMenu(false);
            StartRun();
        }
        else
        {
            ShowStartMenu(true);
            LogMessage(Localize("log_docked"));
            LogMessage(Localize("log_choose_hull"));
            UpdateHud();
        }
    }

    private void OnDestroy()
    {
        PoolService.MarkShuttingDown();
        if (equipmentUiController != null)
        {
            equipmentUiController.Bind(null);
        }

        backgroundController?.Cleanup();
        minimapController?.Cleanup();
        sectorObjectiveController?.CleanupObjective();
        CloseAlliedBaseInteractionMenu();
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        ResetSectorRuntimeState();
        combatSceneReferences?.ClearTransientHud();
        combatSceneReferences?.ClearWorldRoots();
    }

    private void LateUpdate()
    {
        if (combatCameraController != null)
        {
            combatCameraController.SetTarget(player != null ? player.Transform : null);
            combatCameraController.SetCombatTarget(
                targetingController != null && targetingController.TryGetCurrentTargetTransform(out Transform currentCombatTarget)
                    ? currentCombatTarget
                    : null);
            combatCameraController.LateTick(Time.deltaTime, player != null ? player.Velocity : Vector2.zero);
            mainCamera = combatCameraController.CurrentCamera;
        }

        minimapController?.Tick();
    }

    private string Localize(string key)
    {
        // Локализация не должна ломать боевой цикл, если сервис ещё не поднялся.
        localizationService ??= new SpaceCombatLocalizationService();
        return localizationService != null
            ? localizationService.Localize(key, currentLanguage == LanguageOption.RU)
            : key;
    }

    private void ApplyPerformanceSettings()
    {
        GameSettingsService.ApplyPerformance();
    }

    private void ApplyMasterVolume()
    {
        GameSettingsService.ApplyAudio();
    }

    private void LoadSettings()
    {
        masterVolume = GameSettingsService.MasterVolume;
        selectedFpsIndex = GameSettingsService.SelectedFpsIndex;
        currentLanguage = GameSettingsService.IsRussian
            ? LanguageOption.RU
            : LanguageOption.ENG;
    }

    private void SaveSettings()
    {
        GameSettingsService.MasterVolume = masterVolume;
    }

    private void SetLanguage(LanguageOption language)
    {
        currentLanguage = language;
        GameSettingsService.IsRussian = currentLanguage == LanguageOption.RU;
        RefreshLocalizedTexts();
    }

    private void SetLanguageByIndex(int index)
    {
        SetLanguage(index == 0 ? LanguageOption.RU : LanguageOption.ENG);
    }

    private void SetFpsIndex(int index)
    {
        GameSettingsService.SelectedFpsIndex = index;
        selectedFpsIndex = GameSettingsService.SelectedFpsIndex;
        RefreshLocalizedTexts();
    }

    private void ChangeMasterVolumeStep(int direction)
    {
        SetMasterVolume(masterVolume + Mathf.Sign(direction) * 0.05f);
    }

    private void SetMasterVolume(float volume)
    {
        GameSettingsService.MasterVolume = volume;
        masterVolume = GameSettingsService.MasterVolume;
        RefreshStartMenuPresenter();
        RefreshPauseMenuSettings();
    }

    private void SetControlMode(int modeIndex)
    {
        GameSettingsService.ControlMode = (ControlSchemeMode)Mathf.Clamp(modeIndex, 0, 2);
        useVirtualJoystick = GameSettingsService.ShouldUseVirtualJoystick(platformService);
        if (useVirtualJoystick && joystickRootObject == null)
        {
            Transform hudParent = combatSceneReferences != null && combatSceneReferences.HudCanvas != null
                ? combatSceneReferences.HudCanvas.transform
                : ResolveInspectorUiRoot();
            if (hudParent != null)
            {
                CreateVirtualJoystick(hudParent);
            }
        }
        if (joystickRootObject != null)
        {
            joystickRootObject.SetActive(useVirtualJoystick);
        }
        Transform activeHudRoot = combatSceneReferences != null && combatSceneReferences.HudCanvas != null
            ? combatSceneReferences.HudCanvas.transform
            : ResolveInspectorUiRoot();
        ApplyVirtualJoystickSide(activeHudRoot);
        SyncCombatLogForJoystick(activeHudRoot, useVirtualJoystick);
        RefreshLocalizedTexts();
    }

    private string GetShipRoleText(ShipDataSO ship)
    {
        return localizationService.GetShipRoleText(ship, currentLanguage == LanguageOption.RU);
    }

    private string GetShipDescriptionText(ShipDataSO ship)
    {
        return localizationService.GetShipDescriptionText(ship, currentLanguage == LanguageOption.RU);
    }

    private void OnEnemyDamageApplied(EnemyShip enemy, DamageInfo info, DamageResolutionResult result)
    {
        if (enemy == null)
        {
            return;
        }

        if (enemy.ShieldVisual != null && (result.AppliedShieldDamage > 0f || info.HitShieldSurface))
        {
            enemy.ShieldVisual.PlayImpact(info.HitPoint, Mathf.Max(result.AppliedShieldDamage, info.HitShieldSurface ? 30f : 0f));
        }

        int totalDamage = Mathf.RoundToInt(Mathf.Max(0f, result.AppliedShieldDamage + result.AppliedArmorDamage + result.AppliedHullDamage));
        if (totalDamage > 0)
        {
            if (enemy.Transform != null)
            {
                // Layer-coded floating damage numbers:
                // Shield = cyan-blue, Armor = amber-yellow (matches Armor bar!), Hull = crimson-red.
                float sDmg = result.AppliedShieldDamage;
                float aDmg = result.AppliedArmorDamage;
                float hDmg = result.AppliedHullDamage;
                if (sDmg >= 2f && aDmg >= 2f)
                {
                    FloatingTextService.Spawn(enemy.Transform.position + new Vector3(-0.35f, 0.12f, 0f), Mathf.RoundToInt(sDmg).ToString(), new Color(0.28f, 0.78f, 1f, 1f), sDmg >= 80f ? 1.12f : 0.92f);
                    FloatingTextService.Spawn(enemy.Transform.position + new Vector3(0.35f, -0.06f, 0f), Mathf.RoundToInt(aDmg).ToString(), new Color(1f, 0.80f, 0.16f, 1f), aDmg >= 80f ? 1.12f : 0.92f);
                }
                else
                {
                    Color dmgCol = (sDmg >= aDmg && sDmg >= hDmg)
                        ? new Color(0.28f, 0.78f, 1f, 1f)
                        : (aDmg >= hDmg ? new Color(1f, 0.80f, 0.16f, 1f) : new Color(1f, 0.30f, 0.28f, 1f));
                    FloatingTextService.Spawn(enemy.Transform.position, totalDamage.ToString(), dmgCol, totalDamage >= 80 ? 1.15f : 0.95f);
                }
            }
            string targetName = string.IsNullOrWhiteSpace(enemy.Type) ? enemy.Id : enemy.Type;
            if (info.SourceFaction == CombatFaction.Player)
            {
                enemy.TotalDamageContributed += totalDamage;
                if (IsPlayerDamageSource(info))
                {
                    enemy.PlayerDamageContributed += totalDamage;
                    ReportCombatLog(targetName + "|" + totalDamage, "player_damage_out");
                }
                else
                {
                    ReportCombatLog(targetName + "|" + totalDamage, "ally_damage_out");
                }
            }
        }
    }

    internal void ReportCombatLog(string message, string kind = "info")
    {
        LogMessage(message, kind);
    }

    private bool IsPlayerDamageSource(DamageInfo info)
    {
        if (info.Source == null || player == null || player.Transform == null)
        {
            return false;
        }

        Transform sourceTransform = info.Source.transform;
        if (sourceTransform == null)
        {
            return false;
        }

        Transform playerTransform = player.Transform;
        return sourceTransform == playerTransform || sourceTransform.IsChildOf(playerTransform);
    }

    private void NotifyEquipmentStateChanged()
    {
        ShipEquipmentState state = CurrentEquipmentState;
        playerShipController?.RefreshInstalledModuleBonuses();
        targetingController?.SetEquipmentState(state);
        EquipmentStateChanged?.Invoke(state);
        RefreshEquipmentUi();
    }
}
