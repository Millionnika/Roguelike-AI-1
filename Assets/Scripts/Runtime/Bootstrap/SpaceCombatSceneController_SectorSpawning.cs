using System.Collections.Generic;
using UnityEngine;

public partial class SpaceCombatSceneController
{
    private bool SpawnEnemyFromTimeline(ShipDataSO shipData, Vector3 position, float levelScale)
    {
        if (shipData == null || shipData.shipPrefab == null)
        {
            return false;
        }

        EnemyShip enemy = CreateEnemy(NextEnemyId(), shipData, position, levelScale);
        if (enemy == null)
        {
            return false;
        }

        enemies.Add(enemy);
        EnsureTargetingController();
        targetingController?.SetEquipmentState(CurrentEquipmentState);

        return true;
    }

    private void SpawnEnemyFromTimeline(ShipDataSO shipData, Vector3 position)
    {
        float levelScale = timelineSpawnController != null ? timelineSpawnController.GetLevelScale() : 1f;
        SpawnEnemyFromTimeline(shipData, position, levelScale);
    }

    public bool SpawnEnemyFromExternalShipData(ShipDataSO shipData, Vector3 position)
    {
        if (shipData == null || shipData.shipPrefab == null)
        {
            return false;
        }

        SpawnEnemyFromTimeline(shipData, position);
        return true;
    }

    public bool SpawnEnemyFromExternalPrefab(GameObject enemyPrefab, Vector3 position)
    {
        if (enemyPrefab == null || availableShips == null)
        {
            return false;
        }

        for (int i = 0; i < availableShips.Count; i++)
        {
            ShipDataSO ship = availableShips[i];
            if (ship == null || ship.shipPrefab == null)
            {
                continue;
            }

            if (ship.shipPrefab == enemyPrefab)
            {
                SpawnEnemyFromTimeline(ship, position);
                return true;
            }
        }

        return false;
    }

    public void AddExternalExperience(int amount)
    {
        playerProgressionController?.AddExternalExperience(amount);
    }

    private EnemyShip CreateEnemy(string id, ShipDataSO shipData, Vector3 position, float levelScale)
    {
        EnsureEnemySpawner();
        return enemySpawner != null
            ? enemySpawner.SpawnEnemy(id, shipData, position, levelScale, enemies.Count)
            : null;
    }

    private void SpawnSectorBases()
    {
        ClearBases();
        sectorUsesBaseObjective = false;

        if (player == null || player.Transform == null || worldRoot == null)
        {
            return;
        }

        bool isHomeSector = encounterFlowController != null && encounterFlowController.IsCurrentSectorHome();
        if (isHomeSector && forceHomeSectorSafeZone)
        {
            if (spawnAlliedRepairBase || alliedRepairBasePrefab != null)
            {
                SpawnAlliedRepairBase(player.Transform.position);
            }
            SpawnHomePortal(player.Transform.position);
            return;
        }

        int minCount = Mathf.Max(1, minEnemyBasesPerSector);
        int maxCount = Mathf.Max(minCount, maxEnemyBasesPerSector);
        int enemyBaseCount = UnityEngine.Random.Range(minCount, maxCount + 1);
        sectorUsesBaseObjective = false;

        List<GameObject> basePrefabs = new List<GameObject>(2);
        if (pirateBasePrefab != null) basePrefabs.Add(pirateBasePrefab);
        if (raiderBasePrefab != null) basePrefabs.Add(raiderBasePrefab);

        if (basePrefabs.Count == 0)
        {
            Debug.LogWarning("SpaceCombatSceneController: не назначены префабы вражеских баз (pirate/raider).", this);
        }
        else
        {
            List<Vector3> usedPositions = new List<Vector3>(enemyBaseCount + 1);
            for (int i = 0; i < enemyBaseCount; i++)
            {
                Vector3 position = FindBaseSpawnPosition(player.Transform.position, usedPositions, enemyBaseSpawnRadiusMin, enemyBaseSpawnRadiusMax);
                usedPositions.Add(position);

                GameObject prefab = basePrefabs[UnityEngine.Random.Range(0, basePrefabs.Count)];
                GameObject instance = Instantiate(prefab, position, Quaternion.identity, baseRoot != null ? baseRoot : worldRoot);
                instance.name = prefab.name + "_Sector_" + (i + 1);

                EnemyBaseLair lair = instance.GetComponent<EnemyBaseLair>();
                if (lair != null)
                {
                    if (overrideEnemyBaseSpawnSettings)
                    {
                        lair.ConfigureContinuousSpawn(
                            enabled: true,
                            countPerCycle: Mathf.Max(1, enemyBaseSpawnCountPerCycle),
                            intervalSeconds: Mathf.Max(0.5f, enemyBaseSpawnCycleInterval),
                            startDelaySeconds: Mathf.Max(0f, enemyBaseSpawnStartDelay));
                    }
                    else
                    {
                        lair.EnableContinuousSpawn();
                    }
                    activeEnemyBases.Add(lair);
                }
            }

            sectorUsesBaseObjective = activeEnemyBases.Count > 0;
            LogMessage("Базы сектора: " + activeEnemyBases.Count);
            LogMessage("Союзная база: " + (alliedRepairBaseInstance != null ? alliedRepairBaseInstance.name : "нет"));
            LogMessage("Портал: " + (ActivePortalTransform != null ? ActivePortalTransform.name : "нет"));
        }

        if (spawnAlliedRepairBase)
        {
            SpawnAlliedRepairBase(player.Transform.position);
        }
    }

    private void SpawnHomePortal(Vector3 center)
    {
        if (gateTransform == null)
        {
            return;
        }

        Vector2 dir = UnityEngine.Random.insideUnitCircle;
        if (dir.sqrMagnitude <= 0.0001f)
        {
            dir = Vector2.up;
        }

        Vector3 position = center + new Vector3(dir.x, dir.y, 0f).normalized * Mathf.Max(6f, homePortalSpawnRadius);
        position.z = 0f;
        gateTransform.position = position;
        gateTransform.gameObject.SetActive(true);

        if (gateHintText != null && gateHintText.transform.parent != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(true);
            gateHintText.text = "Домашний сектор: база и портал активны";
        }
    }

    private void SpawnAlliedRepairBase(Vector3 center)
    {
        if (alliedRepairBasePrefab == null)
        {
            return;
        }

        Vector2 dir = UnityEngine.Random.insideUnitCircle;
        if (dir.sqrMagnitude <= 0.0001f)
        {
            dir = Vector2.right;
        }

        Vector3 position = center + new Vector3(dir.x, dir.y, 0f).normalized * Mathf.Max(4f, alliedBaseSpawnRadius);
        GameObject instance = Instantiate(alliedRepairBasePrefab, position, Quaternion.identity, baseRoot != null ? baseRoot : worldRoot);
        instance.name = alliedRepairBasePrefab.name + "_Sector_Allied";
        alliedRepairBaseInstance = instance.GetComponent<AlliedRepairBase>();
        if (alliedRepairBaseInstance != null)
        {
            alliedRepairBaseInstance.ConfigureHealing(
                alliedBaseHealStrength,
                alliedBaseHealCooldown,
                radius: 3.2f);
            if (!activeAlliedBases.Contains(alliedRepairBaseInstance))
            {
                activeAlliedBases.Add(alliedRepairBaseInstance);
            }
        }
    }

    private Vector3 FindBaseSpawnPosition(Vector3 center, List<Vector3> usedPositions, float minRadius, float maxRadius)
    {
        float outOfViewRadius = GetOutOfViewSpawnRadius() + Mathf.Max(0f, enemyBaseOutOfViewPadding);
        float minR = Mathf.Max(4f, Mathf.Max(minRadius, outOfViewRadius));
        float maxR = Mathf.Max(minR + 1f, maxRadius);
        float minSeparation = Mathf.Max(6f, enemyBaseMinSeparation * Mathf.Max(1f, enemyBaseSeparationMultiplier));

        for (int attempt = 0; attempt < 24; attempt++)
        {
            Vector2 dir = UnityEngine.Random.insideUnitCircle;
            if (dir.sqrMagnitude <= 0.0001f)
            {
                continue;
            }

            float radius = UnityEngine.Random.Range(minR, maxR);
            Vector3 candidate = center + new Vector3(dir.x, dir.y, 0f).normalized * radius;
            candidate.z = 0f;

            bool overlaps = false;
            for (int i = 0; i < usedPositions.Count; i++)
            {
                if ((usedPositions[i] - candidate).sqrMagnitude < minSeparation * minSeparation)
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                return candidate;
            }
        }

        Vector3 fallback = center + new Vector3(maxR, 0f, 0f);
        fallback.z = 0f;
        return fallback;
    }

    private float GetOutOfViewSpawnRadius()
    {
        Camera camera = mainCamera != null ? mainCamera : Camera.main;
        if (camera == null || !camera.orthographic)
        {
            return 0f;
        }

        float halfH = camera.orthographicSize;
        float halfW = halfH * Mathf.Max(0.1f, camera.aspect);
        return Mathf.Sqrt(halfW * halfW + halfH * halfH);
    }

    private int GetAliveEnemyBaseCount()
    {
        int aliveCount = 0;
        for (int i = activeEnemyBases.Count - 1; i >= 0; i--)
        {
            EnemyBaseLair lair = activeEnemyBases[i];
            if (lair == null || !lair.IsAlive)
            {
                if (lair == null)
                {
                    activeEnemyBases.RemoveAt(i);
                }
                continue;
            }

            aliveCount++;
        }

        return aliveCount;
    }

    private void ClearBases()
    {
        CombatSceneCleanupService.ClearBases(activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        sectorUsesBaseObjective = false;
        homePortalCountdownTimer = -1f;
        homePortalTransitionTriggered = false;
    }

    private void ClearEnemies()
    {
        CombatSceneCleanupService.ClearEnemies(enemies, poolService);
    }

    private void ClearProjectiles()
    {
        CombatSceneCleanupService.ClearProjectiles(projectileRoot);
    }

    private void ResetSectorRuntimeState()
    {
        sectorUsesBaseObjective = false;
        homePortalCountdownTimer = -1f;
        homePortalTransitionTriggered = false;
        postCombatCompletionPending = false;
        postCombatCompletionTimer = -1f;
    }
}
