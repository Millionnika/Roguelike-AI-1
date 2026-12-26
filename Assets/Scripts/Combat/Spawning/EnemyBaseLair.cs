using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyBaseLair : MonoBehaviour
{
    private const float BaseShipSpawnIntervalMultiplier = 2f;

    private enum SpawnMode
    {
        Burst = 0,
        Timed = 1
    }

    [Header("Прочность базы")]
    [Tooltip("Максимальное значение щита базы.")]
    [Min(0f)] [SerializeField] private float maxShield = 1200f;
    [Tooltip("Максимальное значение брони базы.")]
    [Min(0f)] [SerializeField] private float maxArmor = 900f;
    [Tooltip("Максимальное значение корпуса базы.")]
    [Min(1f)] [SerializeField] private float maxHull = 1800f;
    [Header("Визуал")]
    [Tooltip("Медленное вращение базы вокруг своей оси (без перемещения).")]
    [SerializeField] private bool idleSpinEnabled = true;
    [Tooltip("Скорость вращения базы в градусах/сек.")]
    [SerializeField, Range(-30f, 30f)] private float idleSpinSpeed = 4f;

    [Header("Награда")]
    [Tooltip("Сколько опыта получит игрок после уничтожения базы.")]
    [Min(0)] [SerializeField] private int experienceReward = 260;

    [Header("Запуск спавна")]
    [Tooltip("Процент полученного урона от общей прочности, после которого начинается спавн врагов.")]
    [Range(0f, 100f)] [SerializeField] private float spawnTriggerDamagePercent = 10f;
    [Tooltip("Режим спавна врагов: сразу пачкой или по одному с интервалом.")]
    [SerializeField] private SpawnMode spawnMode = SpawnMode.Timed;
    [Tooltip("Количество врагов, которое будет заспавнено после срабатывания триггера.")]
    [Min(0)] [SerializeField] private int spawnEnemyCount = 4;
    [Tooltip("Интервал между спавном врагов в режиме Timed.")]
    [Min(0.01f)] [SerializeField] private float spawnIntervalSeconds = 1f;
    [Tooltip("Если включено, база будет периодически спавнить врагов, пока жива.")]
    [SerializeField] private bool continuousSpawnEnabled;
    [Tooltip("Сколько врагов спавнить за один цикл непрерывного спавна.")]
    [Min(1)] [SerializeField] private int continuousSpawnCount = 2;
    [Tooltip("Пауза между циклами непрерывного спавна.")]
    [Min(0.25f)] [SerializeField] private float continuousSpawnIntervalSeconds = 8f;
    [Tooltip("Стартовая задержка перед первым циклом непрерывного спавна.")]
    [Min(0f)] [SerializeField] private float continuousSpawnStartDelay = 2f;
    [Tooltip("Максимальное количество циклов подкреплений этой базы за сектор.")]
    [Min(1)] [SerializeField] private int continuousSpawnMaxCycles = 3;
    [Tooltip("Дополнительная пауза после каждого цикла подкреплений. Создаёт заметные окна для атаки базы.")]
    [Min(0f)] [SerializeField] private float continuousSpawnPauseAfterCycle = 4f;

    [Header("Кого спавнить")]
    [Tooltip("ShipData врага. Приоритетнее prefab, потому что создаёт полноценного врага через контроллер сцены.")]
    [SerializeField] private ShipDataSO enemyShipData;
    [Tooltip("Префаб врага. Используется, если ShipData не задан.")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Оружие базы. Если не задано, будет использовано первое оружие из enemyShipData.")]
    [SerializeField] private WeaponDataSO baseWeaponData;

    [Header("Где спавнить")]
    [Tooltip("Точки спавна врагов. Если список пуст, враги появляются случайно вокруг базы.")]
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Радиус случайного спавна вокруг базы, если точки не заданы.")]
    [Min(0.2f)] [SerializeField] private float fallbackSpawnRadius = 5.5f;

    [Header("Ссылки")]
    [Tooltip("Контроллер боевой сцены. Если не задан, найдётся автоматически.")]
    [SerializeField] private SpaceCombatSceneController sceneController;

    private ShipDamageReceiver damageReceiver;
    private ShipShieldVisual shieldVisual;
    private Transform radarRingTransform;
    private static Material sharedEnemyRingMat;
    private static Vector3[] cachedEnemyUnitRing;
    private ShipDurabilityState durabilityState;
    private float initialTotalDurability;
    private bool spawnTriggered;
    private bool destroyedHandled;
    private Coroutine continuousSpawnRoutine;
    private int continuousSpawnCyclesCompleted;

    public bool IsAlive => !destroyedHandled && durabilityState.Hull > 0.01f;
    public ShipDurabilityState CurrentDurability => durabilityState;
    public ShipDataSO SpawnShipData => enemyShipData;

    private void Awake()
    {
        InitializeDurability();
        CombatLayerUtility.ApplyShipLayer(gameObject, CombatFaction.Enemy);
        EnsureTeamMember();
        EnsureDamageReceiver();
        EnsureDefenseBattery();
        EnsureStationShieldVisual();
        EnsureEnemyStationVisuals();
        NormalizeStationSortingOrder();
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(gameObject, VolumetricSpritePreset.Station);
        ResolveSceneController();
        TryStartContinuousSpawn();
    }

    private void NormalizeStationSortingOrder()
    {
        // Keep ALL station hull & turret sprites cleanly BELOW flying ships (hull+weapons stay together above stations!).
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        int maxOrder = int.MinValue;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].sortingOrder > maxOrder)
                maxOrder = renderers[i].sortingOrder;
        }
        if (maxOrder > 4)
        {
            int shift = maxOrder - 4;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].sortingOrder = Mathf.Max(0, renderers[i].sortingOrder - shift);
            }
        }
    }

    private void OnDestroy()
    {
        if (damageReceiver != null)
        {
            damageReceiver.DamageApplied -= OnDamageApplied;
        }

        StopContinuousSpawn();
    }

    private void EnsureStationShieldVisual()
    {
        Transform auraTr = transform.Find("Aura");
        SpriteRenderer auraSr = auraTr != null ? auraTr.GetComponent<SpriteRenderer>() : null;
        if (auraSr == null) return;

        shieldVisual = auraTr.GetComponent<ShipShieldVisual>();
        if (shieldVisual == null)
        {
            shieldVisual = auraTr.gameObject.AddComponent<ShipShieldVisual>();
        }
        shieldVisual.ConfigureStationStyle(true);
        shieldVisual.Initialize(auraSr, null, null, new Color(1.0f, 0.42f, 0.16f, 1f), 0.7f);
    }

    private void EnsureEnemyStationVisuals()
    {
        if (transform.Find("EnemyStationCoreGlow") == null)
        {
            Color crimson = new Color(1.0f, 0.30f, 0.14f, 0.34f);
            CombatGlowUtility.AddGlow(transform, "EnemyStationCoreGlow", Vector3.zero, crimson, 5.2f, -1, 0f, 0f);
            SpaceLightSweeper2D.CreateOrbiting(transform, "EnemyRimSweep_A", Vector3.zero, 3.8f, 1.15f, 0f, new Color(1f, 0.36f, 0.14f, 1f), 1.05f, 9.5f, 0.7f, 2.4f);
            SpaceLightSweeper2D.CreateOrbiting(transform, "EnemyRimSweep_B", Vector3.zero, 3.8f, -0.95f, Mathf.PI, new Color(1f, 0.62f, 0.16f, 1f), 0.85f, 9.0f, 0.72f, 3.0f);
        }

        if (transform.Find("EnemyBeacon_N") == null)
        {
            float r = 2.4f;
            Color red = new Color(1f, 0.24f, 0.18f, 1f);
            Color amber = new Color(1f, 0.68f, 0.16f, 1f);
            NavigationBeacon2D.Create(transform, "EnemyBeacon_N", new Vector3(0f, r, 0f), red, 2.4f, 0f, 0.25f, 1.2f, 4);
            NavigationBeacon2D.Create(transform, "EnemyBeacon_S", new Vector3(0f, -r, 0f), red, 2.4f, 1.5f, 0.25f, 1.2f, 4);
            NavigationBeacon2D.Create(transform, "EnemyBeacon_E", new Vector3(r, 0f, 0f), amber, 2.4f, 0.75f, 0.25f, 1.2f, 4);
            NavigationBeacon2D.Create(transform, "EnemyBeacon_W", new Vector3(-r, 0f, 0f), amber, 2.4f, 2.25f, 0.25f, 1.2f, 4);
        }

        if (transform.Find("EnemyRadarRing") == null)
        {
            if (cachedEnemyUnitRing == null)
            {
                cachedEnemyUnitRing = new Vector3[36];
                for (int i = 0; i < 36; i++)
                {
                    float a = i * Mathf.PI * 2f / 36f;
                    cachedEnemyUnitRing[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                }
            }
            if (sharedEnemyRingMat == null)
            {
                Shader sh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    sharedEnemyRingMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    if (sh.name.Contains("AdditiveGlow2D")) sharedEnemyRingMat.SetFloat("_Intensity", 1.2f);
                }
            }
            GameObject ringGo = new GameObject("EnemyRadarRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localScale = new Vector3(3.25f, 3.25f, 1f);
            LineRenderer lr = ringGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = false;
            lr.positionCount = 22;
            for (int i = 0; i < 22; i++) lr.SetPosition(i, cachedEnemyUnitRing[i]);
            lr.startWidth = 0.08f;
            lr.endWidth = 0.02f;
            lr.sortingOrder = 1;
            Color c = new Color(1f, 0.36f, 0.16f, 0.52f);
            lr.startColor = c;
            lr.endColor = new Color(c.r, c.g, c.b, 0.04f);
            if (sharedEnemyRingMat != null) lr.sharedMaterial = sharedEnemyRingMat;
            radarRingTransform = ringGo.transform;
        }
    }

    private void Update()
    {
        if (radarRingTransform != null)
        {
            radarRingTransform.Rotate(0f, 0f, -38f * Time.deltaTime, Space.Self);
        }

        if (shieldVisual != null)
        {
            float pct = durabilityState.MaxShield > 0.01f ? Mathf.Clamp01(durabilityState.Shield / durabilityState.MaxShield) : 0f;
            shieldVisual.SetShieldState(pct, 0f);
        }

        if (!idleSpinEnabled)
        {
            return;
        }

        float spin = idleSpinSpeed * Time.deltaTime;
        if (Mathf.Abs(spin) > 0.0001f)
        {
            transform.Rotate(0f, 0f, spin, Space.Self);
        }
    }

    private void InitializeDurability()
    {
        // Enemy stations are fortified mini-siege objectives (2.4x tougher than raw prefab values).
        const float StationDurabilityMul = 2.4f;
        float sMax = Mathf.Max(0f, maxShield) * StationDurabilityMul;
        float aMax = Mathf.Max(0f, maxArmor) * StationDurabilityMul;
        float hMax = Mathf.Max(1f, maxHull) * StationDurabilityMul;
        durabilityState = new ShipDurabilityState
        {
            MaxShield = sMax,
            Shield = sMax,
            MaxArmor = aMax,
            Armor = aMax,
            MaxHull = hMax,
            Hull = hMax
        };

        initialTotalDurability = Mathf.Max(1f, durabilityState.MaxShield + durabilityState.MaxArmor + durabilityState.MaxHull);
        spawnTriggered = false;
        destroyedHandled = false;
    }

    private void EnsureDamageReceiver()
    {
        damageReceiver = GetComponent<ShipDamageReceiver>();
        if (damageReceiver == null)
        {
            damageReceiver = gameObject.AddComponent<ShipDamageReceiver>();
        }

        damageReceiver.Initialize(
            CombatFaction.Enemy,
            ReadDurability,
            WriteDurability,
            OnDestroyedByDamage);
        damageReceiver.DamageApplied -= OnDamageApplied;
        damageReceiver.DamageApplied += OnDamageApplied;
    }

    private void ResolveSceneController()
    {
        if (sceneController == null)
        {
            sceneController = FindFirstObjectByType<SpaceCombatSceneController>();
        }
    }

    private void EnsureTeamMember()
    {
        TeamMember member = GetComponent<TeamMember>();
        if (member == null)
        {
            member = gameObject.AddComponent<TeamMember>();
        }

        member.SetFaction(CombatFaction.Enemy);
    }

    private void EnsureDefenseBattery()
    {
        BaseDefenseBattery battery = GetComponent<BaseDefenseBattery>();
        if (battery == null)
        {
            battery = gameObject.AddComponent<BaseDefenseBattery>();
        }

        battery.ConfigureFaction(CombatFaction.Enemy);
        battery.EnsureWeapon(ResolveBaseWeapon());
    }

    private WeaponDataSO ResolveBaseWeapon()
    {
        if (baseWeaponData != null)
        {
            return baseWeaponData;
        }

        if (enemyShipData != null && enemyShipData.startingWeapons != null)
        {
            for (int i = 0; i < enemyShipData.startingWeapons.Count; i++)
            {
                WeaponDataSO weapon = enemyShipData.startingWeapons[i];
                if (weapon != null)
                {
                    return weapon;
                }
            }
        }

        return null;
    }

    private ShipDurabilityState ReadDurability()
    {
        return durabilityState;
    }

    private void WriteDurability(ShipDurabilityState state)
    {
        durabilityState = state;
    }

    private void OnDamageApplied(DamageInfo info, DamageResolutionResult result)
    {
        if (shieldVisual != null && (result.AppliedShieldDamage > 0f || info.HitShieldSurface))
        {
            shieldVisual.PlayImpact(info.HitPoint, Mathf.Max(result.AppliedShieldDamage, 30f));
        }

        if (spawnTriggered || destroyedHandled)
        {
            return;
        }

        if (sceneController != null)
        {
            int totalDamage = Mathf.RoundToInt(Mathf.Max(0f, result.AppliedShieldDamage + result.AppliedArmorDamage + result.AppliedHullDamage));
            if (totalDamage > 0)
            {
                sceneController.ReportCombatLog(name + "|" + totalDamage, "player_damage_out");
            }
        }

        float currentTotal = Mathf.Max(0f, result.State.Shield) + Mathf.Max(0f, result.State.Armor) + Mathf.Max(0f, result.State.Hull);
        float lostRatio = 1f - (currentTotal / Mathf.Max(1f, initialTotalDurability));
        float triggerRatio = Mathf.Clamp01(spawnTriggerDamagePercent / 100f);
        if (lostRatio + 0.0001f < triggerRatio)
        {
            return;
        }

        spawnTriggered = true;
        StartCoroutine(SpawnEnemiesRoutine());
    }

    private IEnumerator SpawnEnemiesRoutine()
    {
        int count = Mathf.Max(0, spawnEnemyCount);
        if (count <= 0)
        {
            yield break;
        }

        if (spawnMode == SpawnMode.Burst)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnOneEnemy(i);
            }
            yield break;
        }

        float interval = Mathf.Max(0.01f, spawnIntervalSeconds * BaseShipSpawnIntervalMultiplier);
        for (int i = 0; i < count; i++)
        {
            SpawnOneEnemy(i);
            if (i < count - 1)
            {
                yield return new WaitForSeconds(interval);
            }
        }
    }

    public void ConfigureContinuousSpawn(bool enabled, int countPerCycle, float intervalSeconds, float startDelaySeconds)
    {
        continuousSpawnEnabled = enabled;
        continuousSpawnCount = Mathf.Max(1, countPerCycle);
        continuousSpawnIntervalSeconds = Mathf.Max(0.25f, intervalSeconds);
        continuousSpawnStartDelay = Mathf.Max(0f, startDelaySeconds);
        continuousSpawnCyclesCompleted = 0;

        if (!continuousSpawnEnabled)
        {
            StopContinuousSpawn();
            return;
        }

        TryStartContinuousSpawn();
    }

    public void EnableContinuousSpawn()
    {
        continuousSpawnEnabled = true;
        continuousSpawnCyclesCompleted = 0;
        TryStartContinuousSpawn();
    }

    private void TryStartContinuousSpawn()
    {
        if (!continuousSpawnEnabled || destroyedHandled || !gameObject.activeInHierarchy)
        {
            return;
        }

        if (continuousSpawnRoutine != null)
        {
            return;
        }

        continuousSpawnRoutine = StartCoroutine(ContinuousSpawnRoutine());
    }

    private void StopContinuousSpawn()
    {
        if (continuousSpawnRoutine == null)
        {
            return;
        }

        StopCoroutine(continuousSpawnRoutine);
        continuousSpawnRoutine = null;
    }

    private IEnumerator ContinuousSpawnRoutine()
    {
        if (continuousSpawnStartDelay > 0f)
        {
            yield return new WaitForSeconds(continuousSpawnStartDelay);
        }

        while (!destroyedHandled && IsAlive && continuousSpawnCyclesCompleted < continuousSpawnMaxCycles)
        {
            int spawnCount = Mathf.Max(1, continuousSpawnCount);
            for (int i = 0; i < spawnCount; i++)
            {
                SpawnOneEnemy(i);
            }

            continuousSpawnCyclesCompleted++;
            if (continuousSpawnCyclesCompleted >= continuousSpawnMaxCycles)
            {
                break;
            }

            float wait = Mathf.Max(0.25f, continuousSpawnIntervalSeconds * BaseShipSpawnIntervalMultiplier);
            yield return new WaitForSeconds(wait);
            if (continuousSpawnPauseAfterCycle > 0f)
            {
                yield return new WaitForSeconds(continuousSpawnPauseAfterCycle);
            }
        }

        continuousSpawnRoutine = null;
    }

    private void SpawnOneEnemy(int index)
    {
        ResolveSceneController();
        if (sceneController == null)
        {
            return;
        }

        Vector3 spawnPosition = ResolveSpawnPosition(index);
        bool spawned = false;

        if (enemyShipData != null)
        {
            spawned = sceneController.SpawnEnemyFromExternalShipData(enemyShipData, spawnPosition);
        }
        else if (enemyPrefab != null)
        {
            spawned = sceneController.SpawnEnemyFromExternalPrefab(enemyPrefab, spawnPosition);
        }

        if (!spawned && enemyShipData == null && enemyPrefab == null)
        {
            Debug.LogWarning(
                "[EnemyBaseLair] Не удалось заспавнить врага. Проверь поля enemyShipData/enemyPrefab и список availableShips в SpaceCombatSceneController.",
                this);
        }
    }

    private Vector3 ResolveSpawnPosition(int index)
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            int safeIndex = Mathf.Abs(index) % spawnPoints.Length;
            Transform point = spawnPoints[safeIndex];
            if (point != null)
            {
                Vector3 pointPosition = point.position;
                pointPosition.z = 0f;
                return pointPosition;
            }
        }

        Vector2 offset = Random.insideUnitCircle * Mathf.Max(0.2f, fallbackSpawnRadius);
        Vector3 randomPosition = transform.position + new Vector3(offset.x, offset.y, 0f);
        randomPosition.z = 0f;
        return randomPosition;
    }

    private void OnDestroyedByDamage()
    {
        if (destroyedHandled)
        {
            return;
        }

        destroyedHandled = true;
        MetaProgressionService.RecordEnemyBaseDestroyed();
        StopContinuousSpawn();
        ResolveSceneController();
        if (sceneController != null && experienceReward > 0)
        {
            sceneController.AddExternalExperience(experienceReward);
            sceneController.ReportCombatLog(name + " уничтожена", "warning");
        }

        Destroy(gameObject);
    }

    private void OnValidate()
    {
        maxShield = Mathf.Max(0f, maxShield);
        maxArmor = Mathf.Max(0f, maxArmor);
        maxHull = Mathf.Max(1f, maxHull);
        experienceReward = Mathf.Max(0, experienceReward);
        spawnTriggerDamagePercent = Mathf.Clamp(spawnTriggerDamagePercent, 0f, 100f);
        spawnEnemyCount = Mathf.Max(0, spawnEnemyCount);
        spawnIntervalSeconds = Mathf.Max(0.01f, spawnIntervalSeconds);
        continuousSpawnCount = Mathf.Max(1, continuousSpawnCount);
        continuousSpawnIntervalSeconds = Mathf.Max(0.25f, continuousSpawnIntervalSeconds);
        continuousSpawnStartDelay = Mathf.Max(0f, continuousSpawnStartDelay);
        continuousSpawnMaxCycles = Mathf.Max(1, continuousSpawnMaxCycles);
        continuousSpawnPauseAfterCycle = Mathf.Max(0f, continuousSpawnPauseAfterCycle);
        fallbackSpawnRadius = Mathf.Max(0.2f, fallbackSpawnRadius);
    }
}

