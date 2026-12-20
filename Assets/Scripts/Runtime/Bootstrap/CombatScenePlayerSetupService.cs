using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

internal static class CombatScenePlayerSetupService
{
    public static int GetInitialShipIndex(IReadOnlyList<ShipDataSO> ships)
    {
        if (ships == null || ships.Count == 0)
        {
            return 0;
        }

        for (int i = 0; i < ships.Count; i++)
        {
            if (ships[i] != null && ships[i].shipPrefab != null)
            {
                return i;
            }
        }

        return 0;
    }

    public static PlayerShip SpawnPlayer(
        PlayerShipController playerShipController,
        Transform worldRoot,
        CombatAudioController combatAudioController,
        CombatCameraController combatCameraController,
        PlayerModuleController playerModuleController,
        PlayerProgressionController playerProgressionController)
    {
        if (playerShipController == null)
        {
            return null;
        }

        PlayerShip player = playerShipController.SpawnPlayer(worldRoot);
        if (player != null && player.Transform != null)
        {
            ShipDock dock = Object.FindAnyObjectByType<ShipDock>();
            if (dock != null)
            {
                player.Transform.position = dock.transform.position;
                player.Transform.rotation = Quaternion.identity;
                player.Velocity = Vector2.zero;
            }
        }
        BindPlayerSideEffects(player, combatAudioController, combatCameraController, playerModuleController, playerProgressionController);
        return player;
    }

    public static PlayerShip ApplyShipDefinition(
        PlayerShipController playerShipController,
        ShipDataSO ship,
        Transform worldRoot,
        PlayerModuleController playerModuleController,
        PlayerProgressionController playerProgressionController,
        CombatAudioController combatAudioController,
        CombatCameraController combatCameraController,
        bool resetProgress,
        IPoolService poolService,
        Transform projectileRoot)
    {
        if (playerShipController == null || ship == null)
        {
            return null;
        }

        if (playerShipController.Player == null)
        {
            playerShipController.SpawnPlayer(worldRoot);
        }

        playerShipController.ApplyShipDefinition(ship, resetProgress);
        PlayerShip player = playerShipController.Player;
        BindPlayerSideEffects(player, combatAudioController, combatCameraController, playerModuleController, playerProgressionController);

        if (playerModuleController != null && ship != null)
        {
            playerModuleController.CreateModules(ship.moduleSlotCount, ship);
        }

        CompanionDroneService.SyncWithShip(ship, player != null ? player.Transform : null, worldRoot, poolService, projectileRoot);

        return player;
    }

    public static PlayerShip PreparePlayerForNextEncounter(
        PlayerShipController playerShipController,
        PlayerModuleController playerModuleController,
        PlayerProgressionController playerProgressionController,
        CombatAudioController combatAudioController,
        CombatCameraController combatCameraController)
    {
        if (playerShipController == null)
        {
            return null;
        }

        playerShipController.PrepareForNextEncounter();
        PlayerShip player = playerShipController.Player;
        BindPlayerSideEffects(player, combatAudioController, combatCameraController, playerModuleController, playerProgressionController);
        return player;
    }

    public static PlayerShip RestorePlayerHull(PlayerShipController playerShipController, float percent)
    {
        if (playerShipController == null)
        {
            return null;
        }

        playerShipController.RestoreHull(percent);
        return playerShipController.Player;
    }

    private static void BindPlayerSideEffects(
        PlayerShip player,
        CombatAudioController combatAudioController,
        CombatCameraController combatCameraController,
        PlayerModuleController playerModuleController,
        PlayerProgressionController playerProgressionController)
    {
        if (combatAudioController != null)
        {
            combatAudioController.SetPlayerTransform(player != null ? player.Transform : null);
        }

        if (combatCameraController != null && player != null)
        {
            combatCameraController.SetTarget(player.Transform);
        }

        if (playerModuleController != null)
        {
            playerModuleController.SetPlayer(player);
        }

        if (playerProgressionController != null)
        {
            playerProgressionController.SetPlayer(player);
        }
    }
}
