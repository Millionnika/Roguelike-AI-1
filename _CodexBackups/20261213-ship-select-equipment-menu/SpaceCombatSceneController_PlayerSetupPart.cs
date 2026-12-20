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
