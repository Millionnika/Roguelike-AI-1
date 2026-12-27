using System.Collections.Generic;
using TMPro;
using UnityEngine;

public partial class SpaceCombatSceneController
{
        private readonly List<Vector3> sectorSpawnOccupiedPositions = new List<Vector3>(8);
    [Header("Стартовый сектор")]
    [SerializeField, Min(2f)] private float homeStationDistance = 6f;
    [SerializeField, Min(2f)] private float homePortalDistance = 10f;
    [Header("Временный портал тестирования босса")]
    [SerializeField] private bool enableBossTestPortal = true;
    private Transform bossTestPortalTransform;
    private TextMeshPro bossTestPortalLabel;
    private float bossTestPortalCountdownTimer = -1f;

    private const int MaxSectorPatrolEnemies = 64;
    private const int InitialSectorPatrolEnemies = 38;
    private const float SectorPatrolAggroRadius = 999f;
    private const float StationGuardAggroRadius = 26f;
    private const float SectorPatrolRadiusMin = 5.5f;
    private const float SectorPatrolRadiusMax = 10.5f;

    private bool SpawnEnemyFromTimeline(ShipDataSO shipData, Vector3 position, float levelScale)
    {
        return SpawnEnemyInternal(shipData, position, levelScale, false);
    }

    private bool SpawnEnemyInternal(ShipDataSO shipData, Vector3 position, float levelScale, bool sectorPatrol)
    {
        if (shipData == null || shipData.shipPrefab == null)
        {
            return false;
        }

        if (HasReachedActiveEnemyCap())
        {
            return false;
        }

        if (sectorPatrol && CountSectorPatrolEnemies() >= MaxSectorPatrolEnemies)
        {
            return false;
        }

        EnemyShip enemy = CreateEnemy(NextEnemyId(), shipData, position, levelScale);
        if (enemy == null)
        {
            return false;
        }

        if (sectorPatrol)
        {
            ConfigureSectorPatrol(enemy, position);
        }

        enemies.Add(enemy);
        EnsureTargetingController();
        targetingController?.SetEquipmentState(CurrentEquipmentState);

        return true;
    }

    internal EnemyShip SpawnSurvivalPackEnemy(Vector3 position, float levelScale, bool elite, bool overlordBoss)
    {
        if (cachedExtraEnemies == null)
        {
            cachedExtraEnemies = Resources.LoadAll<ShipDataSO>("Enemies");
        }

        ShipDataSO shipData = null;
        if (cachedExtraEnemies != null && cachedExtraEnemies.Length > 0)
        {
            for (int t = 0; t < cachedExtraEnemies.Length; t++)
            {
                ShipDataSO candidate = cachedExtraEnemies[UnityEngine.Random.Range(0, cachedExtraEnemies.Length)];
                if (candidate != null && candidate.shipPrefab != null)
                {
                    shipData = candidate;
                    break;
                }
            }
        }

        if (shipData == null && availableShips != null && availableShips.Count > 0)
        {
            shipData = availableShips[0];
        }

        if (shipData == null || shipData.shipPrefab == null)
        {
            return null;
        }

        if (enemies.Count >= (overlordBoss || elite ? 90 : 75))
        {
            return null;
        }

        EnemyShip enemy = CreateEnemy(NextEnemyId(), shipData, position, Mathf.Max(0.5f, levelScale));
        if (enemy == null)
        {
            return null;
        }

        enemy.PatrolUntilAggro = false;
        enemy.AggroTriggered = true;
        enemy.PatrolCenter = position;
        enemy.PatrolAggroRadius = 999f;
        enemy.CombatPhase = EnemyCombatPhase.Attack;

        if (overlordBoss)
        {
            enemy.Id = GameSettingsService.IsRussian ? "Повелитель Бригады" : "Brigade Overlord";
            enemy.IsElite = true;
            enemy.MaxHull *= 5.5f;
            enemy.Hull = enemy.MaxHull;
            enemy.MaxArmor *= 4.0f;
            enemy.Armor = enemy.MaxArmor;
            enemy.MaxShield *= 4.0f;
            enemy.Shield = enemy.MaxShield;
            enemy.ScoreValue = 450;
            if (enemy.Transform != null)
            {
                enemy.Transform.localScale *= 1.85f;
                EnemyWarpArrivalVfx.NotifyExternalScaleChanged(enemy.Transform, 1.85f);
            }
        }
        else if (elite)
        {
            enemy.Id = GameSettingsService.IsRussian ? "Элитный корсар" : "Elite Corsair";
            enemy.IsElite = true;
            enemy.MaxHull *= 2.4f;
            enemy.Hull = enemy.MaxHull;
            enemy.MaxArmor *= 2.0f;
            enemy.Armor = enemy.MaxArmor;
            enemy.MaxShield *= 2.0f;
            enemy.Shield = enemy.MaxShield;
            enemy.ScoreValue = 160;
            if (enemy.Transform != null)
            {
                enemy.Transform.localScale *= 1.38f;
                EnemyWarpArrivalVfx.NotifyExternalScaleChanged(enemy.Transform, 1.38f);
            }
        }
        else
        {
            // Плавный survivors-like баланс: орды быстро уничтожаются волнами, но давят числом
            enemy.MaxHull *= 0.65f;
            enemy.Hull = enemy.MaxHull;
            enemy.MaxArmor *= 0.65f;
            enemy.Armor = enemy.MaxArmor;
            enemy.MaxShield *= 0.65f;
            enemy.Shield = enemy.MaxShield;
            enemy.ScoreValue = Mathf.Max(22, Mathf.RoundToInt(enemy.ScoreValue * 0.7f));
        }

        enemies.Add(enemy);
        EnsureTargetingController();
        targetingController?.SetEquipmentState(CurrentEquipmentState);
        return enemy;
    }

    private bool HasReachedActiveEnemyCap()
    {
        int activeEnemyCount = 0;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy != null && enemy.IsAlive())
            {
                activeEnemyCount++;
            }
        }

        return activeEnemyCount >= Mathf.Max(1, maxActiveEnemiesPerSector);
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

        float levelScale = timelineSpawnController != null ? timelineSpawnController.GetLevelScale() : 1f;
        return SpawnEnemyInternal(shipData, position, levelScale, false);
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
                float levelScale = timelineSpawnController != null ? timelineSpawnController.GetLevelScale() : 1f;
                return SpawnEnemyInternal(ship, position, levelScale, false);
            }
        }

        return false;
    }

    private void ConfigureSectorPatrol(EnemyShip enemy, Vector3 patrolCenter)
    {
        if (enemy == null)
        {
            return;
        }

        enemy.PatrolUntilAggro = true;
        enemy.AggroTriggered = false;
        enemy.PatrolCenter = patrolCenter;
        enemy.PatrolRadius = UnityEngine.Random.Range(SectorPatrolRadiusMin, SectorPatrolRadiusMax);
        enemy.PatrolAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        enemy.PatrolAngularSpeed = UnityEngine.Random.Range(0.18f, 0.32f) * (UnityEngine.Random.value > 0.5f ? 1f : -1f);
        enemy.PatrolAggroRadius = SectorPatrolAggroRadius;
        enemy.PatrolVelocity = Vector3.zero;
        enemy.PatrolAcceleration = 2.8f;
        enemy.PatrolTurnSpeed = 105f;
        enemy.PatrolMoveSmoothTime = 0.38f;
        enemy.Retreating = false;
        enemy.CombatPhase = EnemyCombatPhase.Attack;
        enemy.PhaseTimer = 0f;
    }

    private int CountSectorPatrolEnemies()
    {
        int count = 0;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy != null && enemy.PatrolUntilAggro && enemy.IsAlive())
            {
                count++;
            }
        }

        return count;
    }

    public void AddExternalExperience(int amount)
    {
        playerProgressionController?.AddExternalExperience(amount);
    }

    private EnemyShip CreateEnemy(string id, ShipDataSO shipData, Vector3 position, float levelScale)
    {
        EnsureEnemySpawner();
        EnemyShip enemy = enemySpawner != null
            ? enemySpawner.SpawnEnemy(id, shipData, position, levelScale, enemies.Count)
            : null;
        if (enemy != null)
        {
            SectorEffectType effect = encounterFlowController != null
                ? encounterFlowController.CurrentSectorEffect
                : SectorEffectType.None;
            enemy.SectorMovementMultiplier = effect == SectorEffectType.BlackHole
                ? 0.45f
                : effect == SectorEffectType.GravityWell ? 0.68f : 1f;
        }
        return enemy;
    }

    private ConvoyEscortEventController convoyEscortController;
    private SectorSpecialEventController specialEventController;

    private SectorSpecialEventController EnsureSpecialEventController()
    {
        if (specialEventController == null)
        {
            specialEventController = GetComponent<SectorSpecialEventController>();
            if (specialEventController == null)
            {
                specialEventController = gameObject.AddComponent<SectorSpecialEventController>();
            }
        }
        return specialEventController;
    }

    private Sprite ResolveFriendlyHullVisual(out Quaternion bodyLocalRotation)
    {
        bodyLocalRotation = Quaternion.identity;
        if (availableShips != null)
        {
            // Prefer Centurion / Valkyrie and preserve the prefab Body's own local rotation so nose ALWAYS faces +Y!
            for (int i = 0; i < availableShips.Count; i++)
            {
                ShipDataSO s = availableShips[i];
                if (s == null || s.shipPrefab == null) continue;
                if (!s.name.Contains("Centurion") && !s.name.Contains("Summoner") && !s.name.Contains("Valkyrie")) continue;
                Transform bodyTf = s.shipPrefab.transform.Find("Body");
                if (bodyTf != null)
                {
                    SpriteRenderer bsr = bodyTf.GetComponent<SpriteRenderer>();
                    if (bsr != null && bsr.sprite != null)
                    {
                        bodyLocalRotation = bodyTf.localRotation;
                        return bsr.sprite;
                    }
                }
            }
            for (int i = 0; i < availableShips.Count; i++)
            {
                ShipDataSO s = availableShips[i];
                if (s == null || s.shipPrefab == null) continue;
                Transform bodyTf = s.shipPrefab.transform.Find("Body");
                if (bodyTf != null)
                {
                    SpriteRenderer bsr = bodyTf.GetComponent<SpriteRenderer>();
                    if (bsr != null && bsr.sprite != null)
                    {
                        bodyLocalRotation = bodyTf.localRotation;
                        return bsr.sprite;
                    }
                }
            }
        }
        return null;
    }

    private void SpawnSectorSpecialEventIfNeeded()
    {
        if (encounterFlowController == null || player == null || player.Transform == null || worldRoot == null) return;
        SectorEffectType effect = encounterFlowController.CurrentSectorEffect;
        if (effect == SectorEffectType.DerelictCache)
        {
            float scale = 1f + Mathf.Max(0, wave - 1) * 0.08f;
            EnsureSpecialEventController().BeginDerelictCache(
                worldRoot,
                player.Transform.position,
                pos =>
                {
                    // Spit out a fountain of physical XP orbs + scrap shards!
                    RunResources resources = encounterFlowController != null && encounterFlowController.RunManager != null
                        ? encounterFlowController.RunManager.Resources
                        : null;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = (Mathf.PI * 2f * i) / 8f + UnityEngine.Random.Range(-0.22f, 0.22f);
                        float dist = UnityEngine.Random.Range(1.2f, 3.8f);
                        SpawnHybridXpPickup(pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * dist, null, 28);
                    }
                    if (resources != null)
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            float a = (Mathf.PI * 2f * i) / 5f + UnityEngine.Random.Range(-0.3f, 0.3f);
                            float dist = UnityEngine.Random.Range(1.4f, 4.2f);
                            GameObject scrapGo = new GameObject("CacheScrapPickup");
                            scrapGo.transform.SetParent(worldRoot, true);
                            scrapGo.transform.position = pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * dist;
                            SpriteRenderer ssr = scrapGo.AddComponent<SpriteRenderer>();
                            ssr.color = Color.white;
                            ssr.sortingOrder = 10;
                            ScrapPickupBehaviour sp = scrapGo.AddComponent<ScrapPickupBehaviour>();
                            sp.Initialize(
                                UnityEngine.Random.Range(10, 18),
                                resources,
                                player != null ? player.Transform : null,
                                (collected, total) => LogMessage("Scrap +" + collected + " (всего: " + total + ")", "warning"),
                                player != null ? player.BonusPickupRange : 0f);
                        }
                    }
                    LogMessage(GameSettingsService.IsRussian
                        ? "★ Тайник вскрыт! Собирайте сферы опыта и лом!"
                        : "★ Cache cracked! Grab the XP orbs and scrap!", "warning");
                },
                ambushCenter =>
                {
                    // Warp in raiders while player is capturing the cache!
                    int count = UnityEngine.Random.Range(2, 4);
                    for (int i = 0; i < count; i++)
                    {
                        float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        Vector3 spawnPos = ambushCenter + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * UnityEngine.Random.Range(11f, 15f);
                        SpawnSurvivalPackEnemy(spawnPos, scale, i == 0, false);
                    }
                    LogMessage(GameSettingsService.IsRussian
                        ? "Внимание: враги телепортируются к тайнику!"
                        : "Alert: enemies warping in on the cache!", "warning");
                },
                guardCenter =>
                {
                    // Dedicated guard squad orbiting the cache from sector start!
                    SectorSpecialEventController evCtrl = EnsureSpecialEventController();
                    int guardCount = UnityEngine.Random.Range(3, 5);
                    for (int i = 0; i < guardCount; i++)
                    {
                        float a = (Mathf.PI * 2f * i) / guardCount;
                        Vector3 gPos = guardCenter + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * UnityEngine.Random.Range(4.8f, 7.2f);
                        int before = enemies.Count;
                        SpawnSurvivalPackEnemy(gPos, scale, i == 0, false);
                        if (enemies.Count > before)
                        {
                            EnemyShip g = enemies[enemies.Count - 1];
                            if (g != null)
                            {
                                g.PatrolUntilAggro = true;
                                g.AggroTriggered = false;
                                g.PatrolCenter = guardCenter;
                                g.PatrolRadius = UnityEngine.Random.Range(4.5f, 7.0f);
                                g.PatrolAngle = a;
                                g.PatrolAggroRadius = 19f;
                                evCtrl.RegisterCacheGuard(g);
                            }
                        }
                    }
                    LogMessage(GameSettingsService.IsRussian
                        ? "Тайник охраняется эскадрильей! Охрана может вызвать подкрепление."
                        : "Cache guarded by an enemy squad!", "info");
                },
                reinforceCenter =>
                {
                    // Guards called warp-in reinforcements!
                    int count = UnityEngine.Random.Range(2, 4);
                    for (int i = 0; i < count; i++)
                    {
                        float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                        Vector3 spawnPos = reinforceCenter + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * UnityEngine.Random.Range(10f, 15f);
                        SpawnSurvivalPackEnemy(spawnPos, scale, i == 0, false);
                    }
                    LogMessage(GameSettingsService.IsRussian
                        ? "Охрана тайника вызывает подкрепление!"
                        : "Cache guards called reinforcements!", "warning");
                });
        }
        else if (effect == SectorEffectType.GoldenCourier)
        {
            Sprite courierSprite = ResolveFriendlyHullVisual(out Quaternion courierBodyRot);
            EnsureSpecialEventController().BeginGoldenCourier(worldRoot, player.Transform.position, courierSprite, courierBodyRot, pos =>
            {
                // Burst out a real physical fountain of golden scrap shards + glowing XP orbs in space!
                RunResources resources = encounterFlowController != null && encounterFlowController.RunManager != null
                    ? encounterFlowController.RunManager.Resources
                    : null;
                CombatGpuVfxPool.EmitExplosion(pos, new Color(1f, 0.84f, 0.20f, 1f), 2.1f, true);
                FloatingTextService.Spawn(
                    pos,
                    GameSettingsService.IsRussian ? "ДЖЕКПОТ! +130 лома" : "JACKPOT! +130 scrap",
                    new Color(1f, 0.88f, 0.24f, 1f),
                    1.5f);

                for (int i = 0; i < 10; i++)
                {
                    float a = (Mathf.PI * 2f * i) / 10f + UnityEngine.Random.Range(-0.22f, 0.22f);
                    float dist = UnityEngine.Random.Range(1.0f, 4.4f);
                    SpawnHybridXpPickup(pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * dist, null, 24);
                }
                if (resources != null)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (Mathf.PI * 2f * i) / 10f + UnityEngine.Random.Range(-0.25f, 0.25f);
                        float dist = UnityEngine.Random.Range(1.2f, 4.8f);
                        GameObject scrapGo = new GameObject("CourierScrapPickup");
                        scrapGo.transform.SetParent(worldRoot, true);
                        scrapGo.transform.position = pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * dist;
                        SpriteRenderer ssr = scrapGo.AddComponent<SpriteRenderer>();
                        ssr.color = new Color(1f, 0.86f, 0.25f, 1f);
                        ssr.sortingOrder = 10;
                        ScrapPickupBehaviour sp = scrapGo.AddComponent<ScrapPickupBehaviour>();
                        sp.Initialize(
                            13,
                            resources,
                            player != null ? player.Transform : null,
                            (collected, total) => LogMessage(
                                GameSettingsService.IsRussian ? $"Лом курьера: +{collected} (всего: {total})" : $"Courier scrap: +{collected} (total: {total})",
                                "info"),
                            player != null ? player.BonusPickupRange : 0f);
                    }
                }
                LogMessage(GameSettingsService.IsRussian
                    ? "Золотой курьер уничтожен! Джекпот рассыпан в космосе!"
                    : "Golden Courier destroyed! Jackpot scattered in space!", "warning");
            });
        }
    }

    private ConvoyEscortEventController EnsureConvoyEscortController()
    {
        if (convoyEscortController == null)
        {
            convoyEscortController = GetComponent<ConvoyEscortEventController>();
            if (convoyEscortController == null)
            {
                convoyEscortController = gameObject.AddComponent<ConvoyEscortEventController>();
            }
        }
        return convoyEscortController;
    }

    private void SpawnConvoyEscortIfNeeded()
    {
        if (encounterFlowController == null || encounterFlowController.CurrentSectorEffect != SectorEffectType.ConvoyEscort)
        {
            return;
        }
        if (player == null || player.Transform == null || worldRoot == null)
        {
            return;
        }

        // Preserve prefab Body localRotation so convoy nose ALWAYS aligns strictly with flight direction (+Y)!
        Sprite convoySprite = ResolveFriendlyHullVisual(out Quaternion convoyBodyRot);
        if (convoySprite == null && alliedRepairBasePrefab != null)
        {
            Transform stBody = alliedRepairBasePrefab.transform.Find("Body");
            convoySprite = stBody != null ? stBody.GetComponent<SpriteRenderer>()?.sprite : alliedRepairBasePrefab.GetComponent<SpriteRenderer>()?.sprite;
            if (stBody != null) convoyBodyRot = stBody.localRotation;
        }

        EnsureConvoyEscortController().Begin(
            worldRoot,
            player.Transform.position,
            convoySprite,
            convoyBodyRot,
            convoyPos => SpawnConvoyWarpRaiders(convoyPos),
            dropPos =>
            {
                // Spawn real XP orbs & Scrap pickups right at the closing jump gate!
                RunResources resources = encounterFlowController != null && encounterFlowController.RunManager != null
                    ? encounterFlowController.RunManager.Resources
                    : null;
                if (resources != null && worldRoot != null)
                {
                    for (int s = 0; s < 5; s++)
                    {
                        GameObject sp = new GameObject("ScrapPickup");
                        sp.transform.SetParent(worldRoot, true);
                        sp.transform.position = dropPos + (Vector3)(UnityEngine.Random.insideUnitCircle * 1.8f);
                        SpriteRenderer sr = sp.AddComponent<SpriteRenderer>();
                        sr.color = Color.white;
                        sr.sortingOrder = 10;
                        ScrapPickupBehaviour pb = sp.AddComponent<ScrapPickupBehaviour>();
                        pb.Initialize(20, resources, player != null ? player.Transform : null, null, player != null ? player.BonusPickupRange : 0f);
                    }
                }
                for (int x = 0; x < 4; x++)
                {
                    SpawnHybridXpPickup(dropPos + (Vector3)(UnityEngine.Random.insideUnitCircle * 2.1f), null, 45);
                }
                LogMessage(GameSettingsService.IsRussian
                    ? "Конвой ушёл в портал! Соберите сброшенный лом и сферы опыта."
                    : "Convoy entered the portal! Collect dropped scrap and XP orbs.", "warning");
            });
        LogMessage(GameSettingsService.IsRussian
            ? "Событие сектора: Сопровождение конвоя! Держитесь в кольце и отбивайте варп-налёты."
            : "Sector event: Convoy Escort! Stay inside the ring and repel warp raiders.", "info");
    }

    private void SpawnConvoyWarpRaiders(Vector3 convoyPos)
    {
        int count = UnityEngine.Random.Range(2, 4);
        float scale = 1f + Mathf.Max(0, wave - 1) * 0.08f;
        for (int i = 0; i < count; i++)
        {
            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Vector3 spawnPos = convoyPos + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * UnityEngine.Random.Range(15f, 20f);
            spawnPos.z = 0f;
            EnemyShip raider = SpawnSurvivalPackEnemy(spawnPos, scale, i == 0, false);
            if (raider != null)
            {
                ShipDeathExplosionVfx.Spawn(spawnPos, 0.55f);
            }
        }
        LogMessage(GameSettingsService.IsRussian ? "Внимание! Варп-сигнатура: рейдеры атакуют конвой!" : "Alert! Warp signature: raiders incoming on convoy!", "warning");
    }

    private void SpawnSectorBases()
    {
        ClearBases();
        sectorSpawnOccupiedPositions.Clear();

        sectorUsesBaseObjective = false;

        if (player == null || player.Transform == null || worldRoot == null)
        {
            return;
        }

        if (!IsHomeSectorActive())
        {
            HideBossTestPortal();
        }

        if (IsCurrentBossEncounter())
        {
            return;
        }

        bool isHomeSector = encounterFlowController != null && encounterFlowController.IsCurrentSectorHome();
        if (GameSettingsService.SpellBrigadeMode)
        {
            return;
        }

        if (isHomeSector && forceHomeSectorSafeZone)
        {
            if (spawnAlliedRepairBase || alliedRepairBasePrefab != null)
            {
                SpawnAlliedRepairBase(player.Transform.position, true);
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
            List<Vector3> usedPositions = sectorSpawnOccupiedPositions;
            for (int i = 0; i < enemyBaseCount; i++)
            {
                Vector3 position = FindBaseSpawnPosition(player.Transform.position, usedPositions, enemyBaseSpawnRadiusMin, enemyBaseSpawnRadiusMax);
                usedPositions.Add(position);

                GameObject prefab = basePrefabs[UnityEngine.Random.Range(0, basePrefabs.Count)];
                GameObject instance = Instantiate(prefab, position, Quaternion.identity, baseRoot != null ? baseRoot : worldRoot);
                string baseTitle = prefab.name.Contains("Pirate")
                    ? "Пиратский форпост"
                    : (prefab.name.Contains("Raider") ? "Цитадель рейдеров" : prefab.name.Replace("_Prefab", string.Empty));
                instance.name = baseTitle + " #" + (i + 1);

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
            SpawnInitialSectorPatrols();
            SpawnAlliedEscortShipsIfNeeded();
            LogMessage("Базы сектора: " + activeEnemyBases.Count);
            LogMessage("Союзная база: " + (alliedRepairBaseInstance != null ? alliedRepairBaseInstance.name : "нет"));
            LogMessage("Портал: " + (ActivePortalTransform != null ? ActivePortalTransform.name : "нет"));
        }

        // Allied stations are rare in combat sectors (~10% random chance; always present in Home/Repair/AlliedDefense)
        EncounterSO activeEncounter = encounterFlowController != null && encounterFlowController.RunManager != null
            ? encounterFlowController.RunManager.CurrentEncounter
            : null;
        bool isStationEncounter = (activeEncounter != null && activeEncounter.nodeType == LocationNodeType.Repair) ||
                                  (encounterFlowController != null && encounterFlowController.CurrentSectorEffect == SectorEffectType.AlliedDefense);
        if (spawnAlliedRepairBase && (isStationEncounter || UnityEngine.Random.value < 0.10f))
        {
            SpawnAlliedRepairBase(player.Transform.position, false);
        }

        SpawnConvoyEscortIfNeeded();
        SpawnSectorSpecialEventIfNeeded();
        SpawnSectorNebulaeIfNeeded();
    }

    private void SpawnSectorNebulaeIfNeeded()
    {
        NebulaStealthZone.ClearAll();
        if (IsHomeSectorActive() || GameSettingsService.SpellBrigadeMode || worldRoot == null || player == null || player.Transform == null)
        {
            return;
        }
        // ~55% of combat sectors contain 1–2 drifting stealth nebulae with cloaked ambush raiders!
        if (UnityEngine.Random.value > 0.55f)
        {
            return;
        }

        int zoneCount = UnityEngine.Random.value < 0.45f ? 2 : 1;
        float levelScale = timelineSpawnController != null ? timelineSpawnController.GetLevelScale() : 1f;
        for (int z = 0; z < zoneCount; z++)
        {
            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float dist = UnityEngine.Random.Range(20f, 38f);
            Vector3 cloudPos = player.Transform.position + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
            cloudPos.z = 0f;
            NebulaStealthZone zone = NebulaStealthZone.Spawn(worldRoot, cloudPos, UnityEngine.Random.Range(8.5f, 11.5f), player.Transform, LogMessage);

            int ambushCount = UnityEngine.Random.Range(2, 4);
            for (int i = 0; i < ambushCount; i++)
            {
                ShipDataSO shipData = ResolveSectorPatrolShipData(null, i + z * 3);
                if (shipData == null || shipData.shipPrefab == null) continue;
                Vector2 off = UnityEngine.Random.insideUnitCircle * 3.8f;
                Vector3 shipPos = cloudPos + new Vector3(off.x, off.y, 0f);
                int prevCount = enemies.Count;
                if (SpawnEnemyInternal(shipData, shipPos, levelScale, true) && enemies.Count > prevCount)
                {
                    zone.RegisterCloakedEnemy(enemies[enemies.Count - 1]);
                }
            }
        }
    }

    private void SpawnInitialSectorPatrols()
    {
        if (activeEnemyBases == null || activeEnemyBases.Count == 0)
        {
            return;
        }

        int spawned = 0;
        int targetCount = Mathf.Min(InitialSectorPatrolEnemies, MaxSectorPatrolEnemies);
        int attempts = Mathf.Max(targetCount * 4, activeEnemyBases.Count);
        for (int attempt = 0; attempt < attempts && spawned < targetCount; attempt++)
        {
            EnemyBaseLair baseLair = activeEnemyBases[attempt % activeEnemyBases.Count];
            if (baseLair == null)
            {
                continue;
            }

            ShipDataSO shipData = ResolveSectorPatrolShipData(baseLair, attempt);
            if (shipData == null || shipData.shipPrefab == null)
            {
                continue;
            }

            Vector2 offset = UnityEngine.Random.insideUnitCircle;
            if (offset.sqrMagnitude <= 0.0001f)
            {
                offset = Vector2.right;
            }

            float radius = UnityEngine.Random.Range(5.5f, 8.5f);
            Vector3 patrolPosition = baseLair.transform.position + new Vector3(offset.x, offset.y, 0f).normalized * radius;
            patrolPosition.z = 0f;

            float levelScale = timelineSpawnController != null ? timelineSpawnController.GetLevelScale() : 1f;
            bool isGuard = attempt < activeEnemyBases.Count; // First enemy per base guards it; rest hunt player (hive-mind)!
            if (SpawnEnemyInternal(shipData, patrolPosition, levelScale, isGuard))
            {
                if (isGuard && enemies.Count > 0 && enemies[enemies.Count - 1] != null)
                {
                    enemies[enemies.Count - 1].PatrolAggroRadius = StationGuardAggroRadius;
                }
                spawned++;
            }
        }

        if (spawned > 0)
        {
            LogMessage("Патруль сектора: " + spawned, "info");
        }
    }

    private void SpawnAlliedEscortShipsIfNeeded()
    {
        // Disabled auto-spawning 3 cloned player drones in allied sectors so actual flying drone
        // count always matches the player's hangar slot count (e.g. Aegis = 1).
        return;
    }

    private void SpawnAlliedEscortShipsIfNeeded_Legacy()
    {
        EncounterSO enc = encounterFlowController != null && encounterFlowController.RunManager != null
            ? encounterFlowController.RunManager.CurrentEncounter
            : null;
        if (enc == null || string.IsNullOrEmpty(enc.displayName) || !enc.displayName.Contains("Союз"))
        {
            return;
        }

        ShipDataSO shipData = CurrentEquipmentState != null && CurrentEquipmentState.ShipData != null
            ? CurrentEquipmentState.ShipData
            : (availableShips != null && availableShips.Count > 0 ? availableShips[0] : null);
        GameObject escortPrefab = shipData != null ? shipData.companionDronePrefab : null;
        if (escortPrefab == null || player == null || player.Transform == null)
        {
            return;
        }

        Transform parent = baseRoot != null ? baseRoot : worldRoot;
        WeaponDataSO fallbackWpn = shipData.startingWeapons != null && shipData.startingWeapons.Count > 0 ? shipData.startingWeapons[0] : null;

        for (int i = 0; i < 3; i++)
        {
            float ang = (i * 120f) * Mathf.Deg2Rad;
            Vector3 pos = player.Transform.position + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * 3.4f;
            GameObject go = Instantiate(escortPrefab, pos, Quaternion.identity, parent);
            go.name = "Союзный Корвет #" + (i + 1);
            go.transform.localScale *= 1.38f;
            CompanionDrone escort = go.GetComponent<CompanionDrone>();
            if (escort == null) escort = go.AddComponent<CompanionDrone>();
            escort.SetOrbitSlot(i, 3);
            escort.BindToPlayer(player.Transform, poolService, projectileRoot, fallbackWpn);
        }

        // Пропорционально больше врагов в союзной локации
        if (activeEnemyBases != null && activeEnemyBases.Count > 0)
        {
            for (int e = 0; e < 10; e++)
            {
                EnemyBaseLair b = activeEnemyBases[e % activeEnemyBases.Count];
                ShipDataSO eData = ResolveSectorPatrolShipData(b, e + 100);
                if (eData != null && eData.shipPrefab != null && b != null)
                {
                    Vector2 off = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(5f, 9f);
                    float lvlScale = timelineSpawnController != null ? timelineSpawnController.GetLevelScale() : 1f;
                    SpawnEnemyInternal(eData, b.transform.position + (Vector3)off, lvlScale, true);
                }
            }
        }
        LogMessage("Союзный эскорт: 3 корвета прибыли на помощь!", "info");
    }

    private static ShipDataSO[] cachedExtraEnemies;
    private ShipDataSO ResolveSectorPatrolShipData(EnemyBaseLair baseLair, int attempt)
    {
        if (cachedExtraEnemies == null)
        {
            cachedExtraEnemies = Resources.LoadAll<ShipDataSO>("Enemies");
        }

        // Mix ALL available enemy archetypes heavily (~70% from Resources/Enemies pool including drones, flankers, snipers, EMP!)
        if (cachedExtraEnemies != null && cachedExtraEnemies.Length > 0 && attempt % 3 != 0)
        {
            ShipDataSO extra = cachedExtraEnemies[UnityEngine.Random.Range(0, cachedExtraEnemies.Length)];
            if (extra != null && extra.shipPrefab != null)
            {
                return extra;
            }
        }

        ShipDataSO baseShipData = baseLair != null ? baseLair.SpawnShipData : null;
        if (baseShipData != null && baseShipData.shipPrefab != null)
        {
            return baseShipData;
        }

        if (availableShips == null || availableShips.Count == 0)
        {
            return null;
        }

        for (int i = 0; i < availableShips.Count; i++)
        {
            int index = Mathf.Abs(attempt + i) % availableShips.Count;
            ShipDataSO candidate = availableShips[index];
            if (candidate != null && candidate.shipPrefab != null)
            {
                return candidate;
            }
        }

        return null;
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

        Vector3 position = center + Vector3.right * Mathf.Max(18f, homePortalDistance + 8f);
        sectorSpawnOccupiedPositions.Add(position);
        position.z = 0f;
        gateTransform.position = position;
        gateTransform.gameObject.SetActive(true);
        ParticleSystem[] gateParticles = gateTransform.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < gateParticles.Length; i++)
        {
            if (gateParticles[i] != null) gateParticles[i].Play(true);
        }

        if (gateHintText != null && gateHintText.transform.parent != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(true);
            gateHintText.text = "Домашний сектор: база и портал активны";
        }

        SpawnBossTestPortal(center);
    }

    private void SpawnBossTestPortal(Vector3 center)
    {
        if (!enableBossTestPortal || gateTransform == null)
        {
            HideBossTestPortal();
            return;
        }

        if (bossTestPortalTransform == null)
        {
            GameObject portal = Instantiate(gateTransform.gameObject, worldRoot);
            portal.name = "BossTestPortal_TEMP";
            bossTestPortalTransform = portal.transform;

            Transform bossVortex = bossTestPortalTransform.Find("PortalVortex");
            SpriteRenderer bossVortexSr = bossVortex != null ? bossVortex.GetComponent<SpriteRenderer>() : null;
            if (bossVortexSr != null && bossVortexSr.sharedMaterial != null)
            {
                Material bossMat = new Material(bossVortexSr.sharedMaterial)
                {
                    name = "WarpPortal2D_BossRuntime",
                    hideFlags = HideFlags.HideAndDontSave
                };
                bossMat.SetColor("_CoreColor", new Color(1.0f, 0.88f, 0.72f, 1f));
                bossMat.SetColor("_InnerDiskColor", new Color(1.0f, 0.34f, 0.14f, 1f));
                bossMat.SetColor("_OuterDiskColor", new Color(0.68f, 0.08f, 0.32f, 1f));
                bossMat.SetColor("_VoidColor", new Color(0.18f, 0.03f, 0.05f, 1f));
                bossVortexSr.sharedMaterial = bossMat;
            }

            // Destroy cloned CountdownWorldText from gateTransform so bossTestPortalLabel owns its label cleanly
            Transform clonedCountdown = bossTestPortalTransform.Find("CountdownWorldText");
            if (clonedCountdown != null)
            {
                Destroy(clonedCountdown.gameObject);
            }

            GameObject labelObject = new GameObject("BossTestPortalLabel");
            labelObject.transform.SetParent(bossTestPortalTransform, false);
            labelObject.transform.localPosition = Vector3.up * 3.4f;
            bossTestPortalLabel = labelObject.AddComponent<TextMeshPro>();
            bossTestPortalLabel.alignment = TextAlignmentOptions.Center;
            bossTestPortalLabel.fontSize = 3.8f;
            bossTestPortalLabel.enableWordWrapping = false;
            bossTestPortalLabel.color = new Color(1f, 0.55f, 0.22f, 1f);
            bossTestPortalLabel.text = "ТЕСТ БОССА";
            MeshRenderer labelRenderer = bossTestPortalLabel.GetComponent<MeshRenderer>();
            if (labelRenderer != null)
            {
                labelRenderer.sortingOrder = 120;
            }
        }

        bossTestPortalTransform.position = center + Vector3.up * Mathf.Max(20f, homePortalDistance + 12f);
        bossTestPortalTransform.gameObject.SetActive(true);
        ParticleSystem[] bossGateParticles = bossTestPortalTransform.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < bossGateParticles.Length; i++)
        {
            if (bossGateParticles[i] != null) bossGateParticles[i].Play(true);
        }
        if (bossTestPortalLabel != null)
        {
            bossTestPortalLabel.text = "ТЕСТ БОССА";
            bossTestPortalLabel.gameObject.SetActive(true);
        }
    }

    private void HideBossTestPortal()
    {
        bossTestPortalCountdownTimer = -1f;
        if (bossTestPortalTransform != null)
        {
            bossTestPortalTransform.gameObject.SetActive(false);
        }
    }

    private bool UpdateBossTestPortal(float deltaTime)
    {
        if (!enableBossTestPortal || !IsHomeSectorActive() || bossTestPortalTransform == null ||
            !bossTestPortalTransform.gameObject.activeInHierarchy || player == null || player.Transform == null)
        {
            bossTestPortalCountdownTimer = -1f;
            return false;
        }

        float distance = Vector2.Distance(player.Transform.position, bossTestPortalTransform.position);
        if (distance > Mathf.Max(1f, homePortalInteractDistance))
        {
            bossTestPortalCountdownTimer = -1f;
            if (bossTestPortalLabel != null)
            {
                bossTestPortalLabel.text = "ТЕСТ БОССА";
            }

            return false;
        }

        if (bossTestPortalCountdownTimer < 0f)
        {
            bossTestPortalCountdownTimer = Mathf.Max(0.5f, homePortalCountdownDuration);
        }
        else
        {
            bossTestPortalCountdownTimer -= deltaTime;
        }

        if (bossTestPortalLabel != null)
        {
            bossTestPortalLabel.text = "БОСС ЧЕРЕЗ " + Mathf.Max(0, Mathf.CeilToInt(bossTestPortalCountdownTimer));
        }

        if (bossTestPortalCountdownTimer > 0f)
        {
            return false;
        }

        HideBossTestPortal();
        if (encounterFlowController == null || !encounterFlowController.StartBossTestTravel())
        {
            SpawnBossTestPortal(player.Transform.position);
            return false;
        }

        return true;
    }

    private void SpawnAlliedRepairBase(Vector3 center, bool isHomeStation)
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

        Vector3 position = isHomeStation
            ? center + Vector3.left * Mathf.Max(2f, homeStationDistance)
            : FindBaseSpawnPosition(center, sectorSpawnOccupiedPositions, alliedBaseSpawnRadius, Mathf.Max(alliedBaseSpawnRadius + 1f, alliedBaseSpawnRadiusMax), alliedBaseMinSeparation);
        sectorSpawnOccupiedPositions.Add(position);
        GameObject instance = Instantiate(alliedRepairBasePrefab, position, Quaternion.identity, baseRoot != null ? baseRoot : worldRoot);
        instance.name = isHomeStation ? "Пилигрим" : GetRandomAlliedStationName();
        instance.transform.localScale = isHomeStation ? Vector3.one * 2.3f : Vector3.one * 1.35f;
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

        if (isHomeStation)
        {
            SpawnShipDockNearBase(position);
        }
    }

    /// <summary>
    /// Док (верфь) рядом с домашней станцией: спавнится из авторенного префаба,
    /// код только ставит его рядом с базой. Без префаба — пропускаем.
    /// </summary>
    private void SpawnShipDockNearBase(Vector3 basePosition)
    {
        if (shipDockPrefab == null)
        {
            return;
        }

        if (activeShipDocks != null)
        {
            for (int i = activeShipDocks.Count - 1; i >= 0; i--)
            {
                if (activeShipDocks[i] == null)
                {
                    activeShipDocks.RemoveAt(i);
                }
            }

            if (activeShipDocks.Count > 0)
            {
                // Док уже стоит у предыдущей домашней станции — переносим к новой базе.
                Vector3 dockPos = basePosition + shipDockSpawnOffset;
                activeShipDocks[0].transform.position = dockPos;
                activeShipDocks[0].transform.localScale = Vector3.one * (1.55f + HomeSectorUpgradeService.GetLevel(HomeSectorUpgradeService.UpgradeType.DroneBay) * 0.12f);
                if (player != null && player.Transform != null)
                {
                    player.Transform.position = dockPos;
                    player.Transform.rotation = Quaternion.identity;
                    player.Velocity = Vector2.zero;
                    player.MoveCommandActive = false;
                }
                return;
            }
        }

        Vector3 newDockPos = basePosition + shipDockSpawnOffset;
        GameObject dock = Instantiate(shipDockPrefab, newDockPos, Quaternion.identity, baseRoot != null ? baseRoot : worldRoot);
        dock.name = "ShipDock";
        dock.transform.localScale = Vector3.one * (1.55f + HomeSectorUpgradeService.GetLevel(HomeSectorUpgradeService.UpgradeType.DroneBay) * 0.12f);
        activeShipDocks.Add(dock.GetComponent<ShipDock>());
        if (player != null && player.Transform != null)
        {
            player.Transform.position = newDockPos;
            player.Transform.rotation = Quaternion.identity;
            player.Velocity = Vector2.zero;
            player.MoveCommandActive = false;
        }
    }

    private string GetRandomAlliedStationName()
    {
        if (alliedStationNames == null || alliedStationNames.Count == 0)
        {
            return "Атлас";
        }

        string stationName = alliedStationNames[UnityEngine.Random.Range(0, alliedStationNames.Count)];
        return string.IsNullOrWhiteSpace(stationName) ? "Атлас" : stationName.Trim();
    }

    private Vector3 FindBaseSpawnPosition(
        Vector3 center,
        List<Vector3> usedPositions,
        float minRadius,
        float maxRadius,
        float separationOverride = 0f)
    {
        float outOfViewRadius = GetOutOfViewSpawnRadius() + Mathf.Max(0f, enemyBaseOutOfViewPadding);
        float minR = Mathf.Max(4f, Mathf.Max(minRadius, outOfViewRadius));
        float maxR = Mathf.Max(minR + 1f, maxRadius);
        float minSeparation = separationOverride > 0f
            ? Mathf.Max(8f, separationOverride)
            : Mathf.Max(6f, enemyBaseMinSeparation * Mathf.Max(1f, enemyBaseSeparationMultiplier));
        int attempts = Mathf.Max(24, baseSpawnPositionAttempts);
        Vector3 bestCandidate = center + Vector3.right * maxR;
        float bestClearance = -1f;

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            Vector2 dir = UnityEngine.Random.insideUnitCircle;
            if (dir.sqrMagnitude <= 0.0001f)
            {
                continue;
            }

            float radius = UnityEngine.Random.Range(minR, maxR);
            Vector3 candidate = center + new Vector3(dir.x, dir.y, 0f).normalized * radius;
            candidate.z = 0f;

            float closestDistance = float.PositiveInfinity;
            if (usedPositions != null)
            {
                for (int i = 0; i < usedPositions.Count; i++)
                {
                    closestDistance = Mathf.Min(closestDistance, Vector3.Distance(usedPositions[i], candidate));
                }
            }

            if (closestDistance > bestClearance)
            {
                bestClearance = closestDistance;
                bestCandidate = candidate;
            }

            if (closestDistance >= minSeparation)
            {
                return candidate;
            }
        }

        return bestCandidate;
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
        return Mathf.Max(36f, Mathf.Sqrt(halfW * halfW + halfH * halfH) + 16f);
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

    private int GetAliveEnemyCount()
    {
        int aliveCount = 0;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive())
            {
                if (enemy == null)
                {
                    enemies.RemoveAt(i);
                }
                continue;
            }

            aliveCount++;
        }

        return aliveCount;
    }

    private bool IsCurrentBossEncounter()
    {
        EncounterSO currentEncounter = encounterFlowController != null && encounterFlowController.RunManager != null
            ? encounterFlowController.RunManager.CurrentEncounter
            : null;
        return currentEncounter != null && currentEncounter.nodeType == LocationNodeType.Boss;
    }

    private void ClearBases()
    {
        CombatSceneCleanupService.ClearBases(activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        convoyEscortController?.Cleanup();
        specialEventController?.Cleanup();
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
        sectorSpawnOccupiedPositions.Clear();

        if (player != null)
        {
            player.SectorMovementMultiplier = 1f;
        }
        if (sectorEffectVisualController != null)
        {
            sectorEffectVisualController.ClearVisual();
        }
        homePortalCountdownTimer = -1f;
        homePortalTransitionTriggered = false;
        postCombatPortalOpen = false;
        postCombatCompletionPending = false;
        postCombatCompletionTimer = -1f;
    }
}
