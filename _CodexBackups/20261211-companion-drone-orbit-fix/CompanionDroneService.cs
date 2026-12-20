using UnityEngine;

/// <summary>
/// Спавнит и уничтожает дрон-компаньон игрока при выдаче корабля (столп K).
/// Дрон берётся ИСКЛЮЧИТЕЛЬНО как префаб из ShipDataSO.companionDronePrefab —
/// весь визуал/компоненты настраиваются вручную в этом префабе. Код ничего не рисует.
/// </summary>
public static class CompanionDroneService
{
    private static CompanionDrone current;

    public static CompanionDrone Current => current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        current = null;
    }

    internal static void SyncWithShip(
        ShipDataSO shipData,
        Transform playerTransform,
        Transform parentRoot,
        IPoolService poolService,
        Transform projectileRoot)
    {
        DestroyCurrent();

        if (shipData == null || !shipData.companionDroneEnabled || playerTransform == null)
        {
            return;
        }

        if (shipData.companionDronePrefab == null)
        {
            Debug.LogWarning(
                "[CompanionDrone] У корабля «" + shipData.displayName +
                "» включён дрон, но companionDronePrefab не назначен. " +
                "Назначьте префаб дрона в ShipDataSO (столп K).");
            return;
        }

        Transform root = parentRoot != null ? parentRoot : playerTransform.parent;
        Vector3 spawnPosition = playerTransform.position + Vector3.down * 2f;

        GameObject droneObject = Object.Instantiate(
            shipData.companionDronePrefab, spawnPosition, Quaternion.identity, root);
        droneObject.name = shipData.displayName + " Companion";

        current = droneObject.GetComponent<CompanionDrone>();
        if (current == null)
        {
            current = droneObject.AddComponent<CompanionDrone>();
        }

        WeaponDataSO fallbackWeapon = null;
        if (shipData.startingWeapons != null)
        {
            for (int i = 0; i < shipData.startingWeapons.Count; i++)
            {
                if (shipData.startingWeapons[i] != null)
                {
                    fallbackWeapon = shipData.startingWeapons[i];
                    break;
                }
            }
        }

        current.BindToPlayer(playerTransform, poolService, projectileRoot, fallbackWeapon);
    }

    public static void DestroyCurrent()
    {
        if (current != null)
        {
            Object.Destroy(current.gameObject);
        }

        current = null;
    }
}
