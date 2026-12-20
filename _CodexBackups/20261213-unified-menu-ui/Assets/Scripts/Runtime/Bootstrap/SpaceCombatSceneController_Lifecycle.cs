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
        useVirtualJoystick = platformService.ShouldUseVirtualJoystick();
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

        if (startDirectlyFromExternalMenu)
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
        // Р вЂєР С•Р С”Р В°Р В»Р С‘Р В·Р В°РЎвЂ Р С‘РЎРЏ Р Р…Р Вµ Р Т‘Р С•Р В»Р В¶Р Р…Р В° Р В»Р С•Р СР В°РЎвЂљРЎРЉ Р В±Р С•Р ВµР Р†Р С•Р в„– РЎвЂ Р С‘Р С”Р В», Р ВµРЎРѓР В»Р С‘ РЎРѓР ВµРЎР‚Р Р†Р С‘РЎРѓ Р ВµРЎвЂ°РЎвЂ Р Р…Р Вµ Р С—Р С•Р Т‘Р Р…РЎРЏР В»РЎРѓРЎРЏ.
        localizationService ??= new SpaceCombatLocalizationService();
        return localizationService != null
            ? localizationService.Localize(key, currentLanguage == LanguageOption.RU)
            : key;
    }

    private void ApplyPerformanceSettings()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fpsOptions[Mathf.Clamp(selectedFpsIndex, 0, fpsOptions.Length - 1)];
    }

    private void ApplyMasterVolume()
    {
        AudioListener.volume = Mathf.Clamp01(masterVolume);
    }

    private void LoadSettings()
    {
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("space_master_volume", 1f));
        selectedFpsIndex = Mathf.Clamp(PlayerPrefs.GetInt("space_fps_index", 2), 0, fpsOptions.Length - 1);
        currentLanguage = PlayerPrefs.GetInt("space_language", 0) == 0
            ? LanguageOption.RU
            : LanguageOption.ENG;
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetFloat(MasterVolumePrefKey, Mathf.Clamp01(masterVolume));
        PlayerPrefs.Save();
    }

    private void SetLanguage(LanguageOption language)
    {
        currentLanguage = language;
        PlayerPrefs.SetInt("space_language", currentLanguage == LanguageOption.RU ? 0 : 1);
        PlayerPrefs.Save();
        RefreshLocalizedTexts();
    }

    private void SetLanguageByIndex(int index)
    {
        SetLanguage(index == 0 ? LanguageOption.RU : LanguageOption.ENG);
    }

    private void SetFpsIndex(int index)
    {
        selectedFpsIndex = Mathf.Clamp(index, 0, fpsOptions.Length - 1);
        PlayerPrefs.SetInt("space_fps_index", selectedFpsIndex);
        PlayerPrefs.Save();
        ApplyPerformanceSettings();
        RefreshLocalizedTexts();
    }

    private void ChangeMasterVolumeStep(int direction)
    {
        float step = 0.05f;
        masterVolume = Mathf.Clamp01(masterVolume + Mathf.Sign(direction) * step);
        ApplyMasterVolume();
        SaveSettings();
        RefreshStartMenuPresenter();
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

        if (enemy.ShieldVisual != null)
        {
            enemy.ShieldVisual.PlayImpact(info.HitPoint, result.AppliedShieldDamage);
        }

        int totalDamage = Mathf.RoundToInt(Mathf.Max(0f, result.AppliedShieldDamage + result.AppliedArmorDamage + result.AppliedHullDamage));
        if (totalDamage > 0)
        {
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



