using System.Collections.Generic;
using UnityEngine;

public enum CompanionDroneVariant
{
    Interceptor = 0,
    Defender = 1,
    Corvette = 2
}

/// <summary>
/// Спавнит и управляет дронами-компаньонами игрока (основной дрон + бонусные слоты).
/// </summary>
public static class CompanionDroneService
{
    private static CompanionDrone current;
    private static readonly List<CompanionDrone> extraDrones = new List<CompanionDrone>();
    private static CompanionDroneVariant selectedVariant = CompanionDroneVariant.Interceptor;
    private static int bonusDroneSlots;

    private static ShipDataSO lastShipData;
    private static Transform lastPlayerTransform;
    private static Transform lastParentRoot;
    private static IPoolService lastPoolService;
    private static Transform lastProjectileRoot;

    public static CompanionDrone Current => current;
    public static CompanionDroneVariant SelectedVariant => selectedVariant;
    public static int BonusDroneSlots => bonusDroneSlots;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        current = null;
        extraDrones.Clear();
        bonusDroneSlots = 0;
        lastShipData = null;
    }

    public static void CycleVariant()
    {
        selectedVariant = (CompanionDroneVariant)(((int)selectedVariant + 1) % 3);
        if (lastShipData != null && lastPlayerTransform != null)
        {
            SyncWithShip(lastShipData, lastPlayerTransform, lastParentRoot, lastPoolService, lastProjectileRoot);
        }
    }

    public static void AddBonusDroneSlot()
    {
        bonusDroneSlots = Mathf.Min(3, bonusDroneSlots + 1);
        if (lastShipData != null && lastPlayerTransform != null)
        {
            SyncWithShip(lastShipData, lastPlayerTransform, lastParentRoot, lastPoolService, lastProjectileRoot);
        }
    }

    public static string GetVariantDisplayName(bool isRu)
    {
        switch (selectedVariant)
        {
            case CompanionDroneVariant.Defender: return isRu ? "ЗАЩИТНИК" : "DEFENDER";
            case CompanionDroneVariant.Corvette: return isRu ? "КОРВЕТ" : "CORVETTE";
            default: return isRu ? "ПЕРЕХВАТЧИК" : "INTERCEPTOR";
        }
    }

    internal static void SyncWithShip(
        ShipDataSO shipData,
        Transform playerTransform,
        Transform parentRoot,
        IPoolService poolService,
        Transform projectileRoot)
    {
        DestroyCurrent();
        if (lastShipData != null && lastShipData != shipData)
        {
            bonusDroneSlots = 0;
        }
        lastShipData = shipData;
        lastPlayerTransform = playerTransform;
        lastParentRoot = parentRoot;
        lastPoolService = poolService;
        lastProjectileRoot = projectileRoot;

        if (shipData == null || !shipData.companionDroneEnabled || playerTransform == null)
        {
            return;
        }

        if (shipData.companionDronePrefab == null)
        {
            Debug.LogWarning(
                "[CompanionDrone] У корабля «" + shipData.displayName +
                "» включён дрон, но companionDronePrefab не назначен.");
            return;
        }

        Transform root = parentRoot != null ? parentRoot : playerTransform.parent;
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

        int baseDrones = Mathf.Max(1, shipData.startingDroneCount);
        int corvetteCount = shipData.spawnSupportCorvette ? 1 : 0;
        int maxSlots = Mathf.Max(baseDrones + corvetteCount, shipData.maxDroneSlots);
        int totalDrones = Mathf.Min(maxSlots, baseDrones + Mathf.Max(0, bonusDroneSlots) + corvetteCount);
        for (int i = 0; i < totalDrones; i++)
        {
            bool isCorvette = shipData.spawnSupportCorvette && i == totalDrones - 1;
            float angleRad = (i * (360f / totalDrones) - 90f) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad), 0f) * (isCorvette ? 2.8f : 2.2f);
            Vector3 spawnPosition = playerTransform.position + offset;

            GameObject droneObject = Object.Instantiate(
                shipData.companionDronePrefab, spawnPosition, Quaternion.identity, root);
            droneObject.name = isCorvette
                ? $"{shipData.displayName} Support Corvette"
                : (totalDrones > 1 ? $"{shipData.displayName} Drone #{i + 1}" : shipData.displayName + " Drone");
            if (isCorvette)
            {
                droneObject.transform.localScale *= 1.48f;
            }

            CompanionDrone drone = droneObject.GetComponent<CompanionDrone>();
            if (drone == null)
            {
                drone = droneObject.AddComponent<CompanionDrone>();
            }

            ApplyVariantVisual(droneObject);
            drone.SetOrbitSlot(i, totalDrones);
            drone.BindToPlayer(playerTransform, poolService, projectileRoot, fallbackWeapon);

            if (i == 0)
            {
                current = drone;
            }
            else
            {
                extraDrones.Add(drone);
            }
        }
    }

    private static void ApplyVariantVisual(GameObject droneObject)
    {
        if (droneObject == null) return;
        SpriteRenderer sr = droneObject.GetComponentInChildren<SpriteRenderer>();
        if (sr == null) return;

        switch (selectedVariant)
        {
            case CompanionDroneVariant.Defender:
                sr.color = new Color(0.55f, 1f, 0.78f, 1f);
                break;
            case CompanionDroneVariant.Corvette:
                sr.color = new Color(1f, 0.86f, 0.45f, 1f);
                droneObject.transform.localScale *= 1.18f;
                break;
            default:
                sr.color = Color.white;
                break;
        }
    }

    public static void DestroyCurrent()
    {
        if (current != null)
        {
            current.gameObject.SetActive(false);
            Object.Destroy(current.gameObject);
            current = null;
        }

        for (int i = 0; i < extraDrones.Count; i++)
        {
            if (extraDrones[i] != null)
            {
                extraDrones[i].gameObject.SetActive(false);
                Object.Destroy(extraDrones[i].gameObject);
            }
        }
        extraDrones.Clear();

        CompanionDrone[] allSceneDrones = Object.FindObjectsByType<CompanionDrone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allSceneDrones.Length; i++)
        {
            if (allSceneDrones[i] != null)
            {
                allSceneDrones[i].gameObject.SetActive(false);
                Object.Destroy(allSceneDrones[i].gameObject);
            }
        }
    }
}
