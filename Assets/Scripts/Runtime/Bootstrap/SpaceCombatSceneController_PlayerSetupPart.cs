using System.Collections.Generic;
using UnityEngine;

public partial class SpaceCombatSceneController
{
    private void SpawnPlayer()
    {
        EnsurePlayerShipController();
        player = CombatScenePlayerSetupService.SpawnPlayer(
            playerShipController,
            worldRoot,
            combatAudioController,
            combatCameraController,
            playerModuleController,
            playerProgressionController);
        RefreshPlayerBindings(player);
    }

    private void SelectShip(int index)
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            return;
        }

        selectedShipIndex = Mathf.Clamp(index, 0, availableShips.Count - 1);
        ApplyShipDefinition(availableShips[selectedShipIndex], false);
        RefreshStartMenuPresenter();
    }

    /// <summary>Список доступных корпусов для UI выбора корабля (меню базы / док).</summary>
    public IReadOnlyList<ShipDataSO> GetAvailableShips()
    {
        return availableShips;
    }

    /// <summary>Индекс выбранного корабля для подсветки в UI.</summary>
    public int GetSelectedShipIndex()
    {
        return selectedShipIndex;
    }

    /// <summary>Выбрать корабль из UI (меню базы / док).</summary>
    public void SelectShipFromUi(int index)
    {
        SelectShip(index);
    }

    /// <summary>Выбрать активный навык [6] для выбранного корабля.</summary>
    public void SelectShipSkillFromUi(ShipAbilityType ability)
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
        playerModuleController?.RefreshShipAbilityModule(ship);
        RefreshStartMenuPresenter();
        UpdateShipFramePreview();
    }

    /// <summary>Открыть меню снаряжения в режиме выбора корабля (док / база).</summary>
    public void OpenEquipmentShipSelection()
    {
        EnsureModuleInventoryPanelController();
        if (moduleInventoryPanelController != null)
        {
            moduleInventoryPanelController.OpenShipSelection();
        }
    }

    private int GetInitialShipIndex()
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            return 0;
        }
        int externalShipIndex = PlayerPrefs.GetInt("space_selected_ship", -1);
        if (externalShipIndex >= 0 && externalShipIndex < availableShips.Count)
        {
            return externalShipIndex;
        }


        for (int i = 0; i < availableShips.Count; i++)
        {
            if (availableShips[i] != null && availableShips[i].shipPrefab != null)
            {
                return i;
            }
        }

        return 0;
    }

    private void ApplyShipDefinition(ShipDataSO ship, bool resetProgress)
    {
        EnsurePlayerShipController();
        EnsurePlayerModuleController();
        EnsurePlayerProgressionController();
        player = CombatScenePlayerSetupService.ApplyShipDefinition(
            playerShipController,
            ship,
            worldRoot,
            playerModuleController,
            playerProgressionController,
            combatAudioController,
            combatCameraController,
            resetProgress,
            poolService,
            projectileRoot);
        RefreshPlayerBindings(player);
        if (resetProgress && ship != null)
        {
            HullPassiveService.ApplyHullPassive(player, ship);
            ItemRpgProgressionService.ApplyToPlayer(player, ship);
            SeedStarterMultiSlotGear(CurrentEquipmentState);
        }
    }

    private static void SeedStarterMultiSlotGear(ShipEquipmentState state)
    {
        if (state == null) return;
        string[] starterModules = { "Modules/Module_TwinCapacitor_2x1", "Modules/Module_BulkheadPlate_1x2", "Modules/Module_AegisCore_2x2" };
        for (int i = 0; i < starterModules.Length; i++)
        {
            ModuleDataSO mod = Resources.Load<ModuleDataSO>(starterModules[i]);
            if (mod == null || state.OwnedModules.Contains(mod)) continue;
            int spot = WeaponGridLayout.FindFirstFreeModuleInventorySpot(
                state.OwnedModules, state.OwnedWeapons, mod,
                ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);
            if (spot >= 0)
            {
                while (state.OwnedModules.Count <= spot) state.OwnedModules.Add(null);
                state.OwnedModules[spot] = mod;
            }
        }

        string[] starterWeapons = { "Weapons/Weapon_TwinPlasma_2x1" };
        for (int i = 0; i < starterWeapons.Length; i++)
        {
            WeaponDataSO wep = Resources.Load<WeaponDataSO>(starterWeapons[i]);
            if (wep == null || state.OwnedWeapons.Contains(wep)) continue;
            int spot = WeaponGridLayout.FindFirstFreeInventorySpot(
                state.OwnedModules, state.OwnedWeapons, wep,
                ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);
            if (spot >= 0)
            {
                while (state.OwnedWeapons.Count <= spot) state.OwnedWeapons.Add(null);
                state.OwnedWeapons[spot] = wep;
            }
        }
    }

    private void PreparePlayerForNextEncounter()
    {
        EnsurePlayerShipController();
        EnsurePlayerModuleController();
        EnsurePlayerProgressionController();
        player = CombatScenePlayerSetupService.PreparePlayerForNextEncounter(
            playerShipController,
            playerModuleController,
            playerProgressionController,
            combatAudioController,
            combatCameraController);
        RefreshPlayerBindings(player);
    }
}
