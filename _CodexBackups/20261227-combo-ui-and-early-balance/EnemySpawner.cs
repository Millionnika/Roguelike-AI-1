using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[DisallowMultipleComponent]
public sealed class EnemySpawner : MonoBehaviour
{
    private const float E1EnemyAttackCooldownMultiplier = 2f;
    private const float RuntimeMuzzleForwardOffset = 0.32f;
    [Header("Drone combat profile")]
    [Tooltip("Cooldown multiplier applied to drone weapon instances. Lower value means faster firing.")]
    [SerializeField, Range(0.25f, 1f)] private float droneWeaponCooldownMultiplier = 0.62f;
    [Tooltip("Fraction of the weapon range that combat drones try to hold.")]
    [SerializeField, Range(0.8f, 0.97f)] private float droneWeaponRangeHoldFactor = 0.97f;
    [Tooltip("Minimum side-strafe amplitude used by combat drones.")]
    [SerializeField, Min(0f)] private float droneStrafeAmplitude = 0.9f;
    [Tooltip("Minimum side-strafe frequency used by combat drones.")]
    [SerializeField, Min(0.1f)] private float droneStrafeFrequency = 1.8f;


    [Header("Настройка ролей врагов")]
    [Range(0f, 1f)]
    [SerializeField] private float droneKamikazeChance = 0.58f;
    [Range(0f, 1f)]
    [SerializeField] private float raiderKamikazeChance = 0.28f;
    [Range(0f, 1f)]
    [SerializeField] private float eliteChance = 0.16f;
    [Min(1f)]
    [SerializeField] private float eliteDurabilityMultiplier = 1.6f;
    [Min(1f)]
    [SerializeField] private float eliteSizeMultiplier = 1.35f;
    [Min(1f)]
    [SerializeField] private float eliteDamageMultiplier = 1.25f;
    [Min(1)]
    [SerializeField] private int eliteRewardMultiplier = 2;
    [Min(1f)]
    [SerializeField] private float eliteSkillCooldown = 8f;
    [Min(0.5f)]
    [SerializeField] private float eliteSkillRange = 7f;
    [Min(0.5f)]
    [SerializeField] private float eliteSkillRadius = 2.4f;
    [Min(0.1f)]
    [SerializeField] private float eliteSkillDamageMultiplier = 1.1f;

    [Header("Префабы элитных вариантов")]
    [Tooltip("Необязательный override-префаб элитного Dron_L1. Если пусто, используется базовый префаб с runtime-аурой.")]
    [SerializeField] private GameObject eliteDronePrefab;
    [Tooltip("Необязательный override-префаб элитного E1. Если пусто, используется базовый префаб с runtime-аурой.")]
    [SerializeField] private GameObject eliteE1Prefab;

    [Header("Настройка визуала врагов")]
    [Tooltip("Материал для визуала щита врага. Если не назначен, будет использован материал SpriteRenderer из префаба корабля.")]
    [SerializeField] private Material shieldHitMaterial;
    [Tooltip("Спрайт короткой вспышки/кольца при попадании по щиту врага. Используется только визуальным компонентом ShipShieldVisual.")]
    [SerializeField] private Sprite shieldImpactSprite;

    private IPoolService poolService;
    private Transform enemyRoot;
    private Action<EnemyShip, DamageInfo, DamageResolutionResult> damageAppliedCallback;
    private Action<WeaponDataSO, Transform> attachWeaponVisualCallback;
    private readonly HashSet<string> warningKeys = new HashSet<string>();

    internal void Initialize(
        IPoolService pool,
        Transform root,
        Material shieldMaterial,
        Sprite impactSprite,
        Action<EnemyShip, DamageInfo, DamageResolutionResult> onDamageApplied,
        Action<WeaponDataSO, Transform> onAttachWeaponVisual)
    {
        poolService = pool;
        enemyRoot = root;
        damageAppliedCallback = onDamageApplied;
        attachWeaponVisualCallback = onAttachWeaponVisual;

        if (shieldHitMaterial == null)
        {
            shieldHitMaterial = shieldMaterial;
        }

        if (shieldImpactSprite == null)
        {
            shieldImpactSprite = impactSprite;
        }
    }

    public bool IsReadyToSpawn()
    {
        return poolService != null && enemyRoot != null;
    }

    internal EnemyShip SpawnEnemy(
        string enemyId,
        ShipDataSO shipData,
        Vector3 position,
        float levelScale,
        int enemyIndexForVisualOffset)
    {
        if (poolService == null)
        {
            WarnOnce("missing_pool", "EnemySpawner: не назначен IPoolService. Враг не создан.");
            return null;
        }

        if (enemyRoot == null)
        {
            WarnOnce("missing_root", "EnemySpawner: не назначен корневой объект врагов. Враг не создан.");
            return null;
        }

        if (shipData == null)
        {
            WarnOnce("missing_ship_data_" + enemyId, "EnemySpawner: отсутствует ShipDataSO для врага '" + enemyId + "'. Враг не создан.");
            return null;
        }

        if (shipData.shipPrefab == null)
        {
            WarnOnce(
                "missing_ship_prefab_" + shipData.GetInstanceID(),
                "EnemySpawner: у ShipDataSO '" + shipData.name + "' не назначен shipPrefab. Враг не создан.");
            return null;
        }

        string typeName = string.IsNullOrEmpty(shipData.displayName) ? shipData.name : shipData.displayName;
        bool droneFlight = IsDroneShip(shipData);
        bool isLightRaider = !droneFlight && !shipData.isBoss && shipData.shipClass == ShipClass.Light;
        bool isKamikazeVariant = (droneFlight && Random.value < Mathf.Clamp01(droneKamikazeChance))
                              || (isLightRaider && Random.value < Mathf.Clamp01(raiderKamikazeChance));
        bool isElite = Random.value < Mathf.Clamp01(eliteChance);
        GameObject enemyPrefab = ResolveElitePrefab(shipData, shipData.shipPrefab, isElite);
        GameObject enemyObject = poolService.Get(enemyPrefab, enemyRoot);
        if (enemyObject == null)
        {
            return null;
        }

        enemyObject.name = enemyId;
        enemyObject.transform.position = position;
        AssignEnemyIdentity(enemyObject);
        Color warpColor = shipData != null && shipData.isBoss
            ? new Color(1f, 0.45f, 0.18f, 0.98f)
            : new Color(0.28f, 0.88f, 1f, 0.92f);
        EnemyWarpInEffect2D.AttachTo(enemyObject.transform, warpColor);

        SpriteRenderer prefabBody = enemyPrefab != null ? enemyPrefab.GetComponentInChildren<SpriteRenderer>(true) : null;
        SpriteRenderer bodyRenderer = enemyObject.GetComponentInChildren<SpriteRenderer>(true);
        if (bodyRenderer != null && prefabBody != null)
        {
            bodyRenderer.transform.localRotation = prefabBody.transform.localRotation;
            bodyRenderer.color = prefabBody.color;
        }
        SpriteRenderer shieldRenderer = FindChildSpriteRenderer(enemyObject.transform, "Shield");
        if (shieldRenderer == null)
        {
            shieldRenderer = FindChildSpriteRendererContaining(enemyObject.transform, "shield");
        }
        if (shieldRenderer == null)
        {
            shieldRenderer = FindChildSpriteRendererContaining(enemyObject.transform, "aura");
        }

        SpriteRenderer targetRenderer = FindChildSpriteRenderer(enemyObject.transform, "TargetRing");
        if (targetRenderer != null)
        {
            targetRenderer.gameObject.SetActive(false);
        }

        SpriteRenderer thrusterRenderer = FindChildSpriteRenderer(enemyObject.transform, "Thruster");
        ShipThrusterEffect thrusterEffect = ConfigureThrusterEffect(enemyObject, shipData, droneFlight);

        float sanitizedLevelScale = Mathf.Max(0.1f, levelScale);
        // Smooth early-game durability ramp so Sector 1 feels snappy and fair for all starter hulls.
        float earlyHpCurve = Mathf.Lerp(0.76f, 1.0f, Mathf.Clamp01((sanitizedLevelScale - 1f) / 1.0f));
        float shieldValue = shipData.maxShield > 0.01f ? Mathf.Max(1f, shipData.maxShield * sanitizedLevelScale * earlyHpCurve) : 0f;
        float armorValue = Mathf.Max(1f, shipData.maxArmor * sanitizedLevelScale * earlyHpCurve);
        float hullValue = Mathf.Max(1f, shipData.maxHull * sanitizedLevelScale * earlyHpCurve);
        float enemyMoveSpeed = Mathf.Max(0.5f, shipData.maxSpeed * 0.22f) + sanitizedLevelScale * 0.2f;

        List<WeaponDataSO> compatibleWeapons = GetCompatibleStartingWeapons(shipData);
        WeaponDataSO enemyWeapon = compatibleWeapons.Count > 0 ? compatibleWeapons[0] : GetPrimaryWeapon(shipData);
        if (compatibleWeapons.Count == 0)
        {
            WarnNoCompatibleWeapons(shipData, enemyWeapon);
        }

        // Smooth early-game damage ramp: Sector 1 (scale ~1.0) = 0.56x damage, ramping gently to 0.92x late-game!
        float EnemyDamageCurveMultiplier = Mathf.Lerp(0.56f, 0.92f, Mathf.Clamp01((sanitizedLevelScale - 1f) / 1.4f));
        float enemyDamage = enemyWeapon != null
            ? Mathf.Max(1f, enemyWeapon.damage * Mathf.Max(0.1f, shipData.damageMultiplier) * sanitizedLevelScale * EnemyDamageCurveMultiplier)
            : Mathf.Max(6f, 10f * sanitizedLevelScale);

        if (isElite)
        {
            float durabilityMultiplier = Mathf.Max(1f, eliteDurabilityMultiplier);
            shieldValue *= durabilityMultiplier;
            armorValue *= durabilityMultiplier;
            hullValue *= durabilityMultiplier;
            enemyDamage *= Mathf.Max(1f, eliteDamageMultiplier);
        }

        float weaponCooldown = enemyWeapon != null
            ? Mathf.Max(0.05f, enemyWeapon.cooldown > 0f ? enemyWeapon.cooldown : enemyWeapon.fireRate)
            : Random.Range(1.15f, 1.8f);
        bool usesSlowerE1Attack = IsE1Ship(shipData);
        float weaponCooldownMultiplier = usesSlowerE1Attack ? E1EnemyAttackCooldownMultiplier : 1f;
        if (droneFlight)
        {
            weaponCooldownMultiplier *= Mathf.Clamp(droneWeaponCooldownMultiplier, 0.25f, 1f);
        }
        // Slightly snappier, more aggressive combat dynamics across enemies!
        enemyMoveSpeed *= 1.18f;
        weaponCooldown *= weaponCooldownMultiplier * 0.90f;
        float weaponRange = enemyWeapon != null
            ? Mathf.Max(enemyWeapon.maxRange, enemyWeapon.projectileMaxDistance)
            : 5.2f;
        weaponRange = Mathf.Max(4.5f, weaponRange);

        float preferredDistanceBase = shipData.enemyPreferredDistance > 0f
            ? shipData.enemyPreferredDistance
            : weaponRange * shipData.enemyPreferredDistanceFromRange;
        float preferredDistance = preferredDistanceBase + Random.Range(-shipData.enemyPreferredDistanceVariance, shipData.enemyPreferredDistanceVariance);
        preferredDistance = Mathf.Clamp(preferredDistance, 2.4f, weaponRange * 0.94f);
        float distanceTolerance = Mathf.Max(0.05f, shipData.enemyDistanceTolerance);
        float retreatDistance = Mathf.Max(1.6f, preferredDistance - distanceTolerance * 1.35f);
        float reengageDistance = Mathf.Max(retreatDistance + 0.2f, preferredDistance + distanceTolerance);

        float strafeJitterAmplitude = droneFlight
            ? Mathf.Max(droneStrafeAmplitude, shipData.enemyStrafeJitterAmplitude)
            : Mathf.Max(0.42f, shipData.enemyStrafeJitterAmplitude);
        float strafeJitterFrequency = droneFlight
            ? Mathf.Max(droneStrafeFrequency, shipData.enemyStrafeJitterFrequency)
            : Mathf.Max(1.25f, shipData.enemyStrafeJitterFrequency);
        if (droneFlight)
        {
            enemyMoveSpeed *= 1.75f;
            weaponCooldown *= 0.82f;
            if (isKamikazeVariant)
            {
                preferredDistance = 0.8f;
                retreatDistance = 0.45f;
                reengageDistance = 0.9f;
            }
            else
            {
                preferredDistance = Mathf.Max(4.5f, weaponRange * Mathf.Clamp(droneWeaponRangeHoldFactor, 0.8f, 0.97f));
                retreatDistance = Mathf.Max(3.8f, preferredDistance - 0.3f);
                reengageDistance = Mathf.Max(weaponRange * 0.98f, preferredDistance + 0.3f);
            }
            distanceTolerance = isKamikazeVariant ? 0.18f : Mathf.Max(0.18f, shipData.enemyDistanceTolerance);
        }
        else if (isKamikazeVariant)
        {
            enemyMoveSpeed *= 1.50f;
            preferredDistance = 0.9f;
            retreatDistance = 0.5f;
            reengageDistance = 1.0f;
            distanceTolerance = 0.22f;
        }
        else if (!shipData.isBoss)
        {
            // Assign distinct tactical behavior archetypes so every sector feels dynamic & varied!
            int archetype = Random.Range(0, 3);
            if (archetype == 0)
            {
                // Aggressive flanker: fast tight orbit + jittery strafe
                enemyMoveSpeed *= 1.24f;
                preferredDistance = Mathf.Max(3.8f, preferredDistance * 0.72f);
                weaponCooldown *= 0.88f;
                strafeJitterAmplitude *= 1.35f;
                strafeJitterFrequency *= 1.25f;
            }
            else if (archetype == 1)
            {
                // Sniper / artillery kiter: holds far edge, heavier slower volleys
                preferredDistance = Mathf.Max(preferredDistance, weaponRange * 0.98f);
                retreatDistance = Mathf.Max(retreatDistance, preferredDistance * 0.78f);
                enemyDamage *= 1.22f;
                weaponCooldown *= 1.28f;
            }
            else
            {
                // Suppressor: steady circle, rapid light fire
                weaponCooldown *= 0.74f;
                enemyDamage *= 0.84f;
            }
        }
        EnemyShip enemy = new EnemyShip
        {
            Id = enemyId,
            Type = typeName,
            IsElite = isElite,
            IsDrone = droneFlight,
            IsKamikazeVariant = isKamikazeVariant,
            ForceDirectAttack = shipData.forceDirectAttack,
            IsBoss = shipData.isBoss,
            Transform = enemyObject.transform,
            BodyRenderer = bodyRenderer,
            ShieldRenderer = shieldRenderer,
            TargetRenderer = targetRenderer,
            ThrusterRenderer = thrusterRenderer,
            ThrusterEffect = thrusterEffect,
            OrbitDistance = preferredDistance,
            OrbitAngle = Random.Range(0f, Mathf.PI * 2f),
            OrbitSpeed = Random.Range(1.0f, 2.0f),
            FlankDirection = Random.value > 0.5f ? 1f : -1f,
            RetreatDistance = retreatDistance,
            ReengageDistance = reengageDistance,
            DistanceResponsiveness = Random.Range(1.25f, 1.75f),
            RetreatSpeedMultiplier = droneFlight
                ? (isKamikazeVariant ? 0.55f : Random.Range(1.05f, 1.35f))
                : Random.Range(1.8f, 2.35f),
            PrimaryWeaponRange = weaponRange,
            WeaponRangeHoldFactor = droneFlight && !isKamikazeVariant
                ? Mathf.Clamp(droneWeaponRangeHoldFactor, 0.8f, 0.97f)
                : 0.8f,
            HoldDistanceTolerance = distanceTolerance,
            OutOfRangeApproachFactor = shipData.enemyOutOfRangeApproachFactor,
            LowDurabilityRetreatThreshold = droneFlight ? 0f : shipData.enemyLowDurabilityRetreatThreshold,
            LowDurabilityRetreatDistanceBonus = droneFlight ? 0f : shipData.enemyLowDurabilityRetreatDistanceBonus,
            LowDurabilityRetreatSpeedMultiplier = droneFlight ? 1f : shipData.enemyLowDurabilityRetreatSpeedMultiplier,
            StrafeJitterAmplitude = strafeJitterAmplitude,
            StrafeJitterFrequency = strafeJitterFrequency,
            StrafeJitterPhase = Random.Range(0f, Mathf.PI * 2f),
            KamikazeEnabled = isKamikazeVariant,
            IsKamikaze = isKamikazeVariant,
            KamikazeHealthThreshold = 0.5f,
            KamikazeImpactRadius = isKamikazeVariant ? 3.6f : 0f,
            KamikazeImpactDamage = isKamikazeVariant ? Mathf.Max(enemyDamage * 3.8f, hullValue * 0.32f, 160f * sanitizedLevelScale) : 0f,
            KamikazeApproachMultiplier = isKamikazeVariant ? 1.9f : 1f,
            EliteSkillTimer = isElite ? Random.Range(2.5f, 5.5f) : 0f,
            EliteSkillCooldown = Mathf.Max(1f, eliteSkillCooldown),
            EliteSkillRange = Mathf.Max(0.5f, eliteSkillRange),
            EliteSkillRadius = Mathf.Max(0.5f, eliteSkillRadius),
            EliteSkillDamage = isElite ? enemyDamage * Mathf.Max(0.1f, eliteSkillDamageMultiplier) : 0f,
            AttackCooldown = weaponCooldown,
            AttackTimer = Random.Range(0f, 0.7f),
            Damage = enemyDamage,
            ScoreValue = Mathf.Max(1, (shipData.scoreReward > 0 ? shipData.scoreReward : 40) * (isElite ? Mathf.Max(1, eliteRewardMultiplier) : 1)),
            ScrapDropAmount = Mathf.Max(0, shipData.scrapDropAmount * (isElite ? Mathf.Max(1, eliteRewardMultiplier) : 1)),
            DriftSpeed = enemyMoveSpeed,
            MaxShield = shieldValue,
            Shield = shieldValue,
            MaxArmor = armorValue,
            Armor = armorValue,
            MaxHull = hullValue,
            Hull = hullValue,
            WeaponDamageMultiplier = Mathf.Max(0.1f, shipData.damageMultiplier) * sanitizedLevelScale * EnemyDamageCurveMultiplier,
            Prefab = enemyPrefab,
            SourceShipData = shipData,
            BaseBodyLocalRotation = bodyRenderer != null ? bodyRenderer.transform.localRotation : Quaternion.identity,
            BaseBodyColor = bodyRenderer != null ? bodyRenderer.color : Color.white,
            BaseShieldColor = shieldRenderer != null && shieldRenderer.color.a > 0.001f ? shieldRenderer.color : shipData.auraColor
        };

        Vector3 prefabScale = enemyPrefab.transform.localScale;
        enemyObject.transform.localScale = prefabScale * (isElite ? Mathf.Max(1f, eliteSizeMultiplier) : 1f);
        EnemyRoleVisual roleVisual = enemyObject.GetComponent<EnemyRoleVisual>();
        if (roleVisual == null)
        {
            roleVisual = enemyObject.AddComponent<EnemyRoleVisual>();
        }
        roleVisual.Configure(bodyRenderer, isElite, isKamikazeVariant);
        enemy.RoleVisual = roleVisual;

        if (enemy.IsBoss)
        {
            BossAbilityController bossAbility = enemyObject.GetComponent<BossAbilityController>();
            if (bossAbility == null)
            {
                bossAbility = enemyObject.AddComponent<BossAbilityController>();
            }
            enemy.BossAbility = bossAbility;
            bossAbility.ResetForSpawn();
        }

        Color enemyShieldColor = new Color(1f, 0.48f, 0.18f, 0.34f);
        enemy.BaseShieldColor = enemyShieldColor;
        enemy.ShieldVisual = ConfigureShieldVisual(enemyObject, enemy.ShieldRenderer, enemyShieldColor, enemyIndexForVisualOffset * 0.47f, shieldValue <= 0.01f);
        if (enemy.ShieldVisual != null)
        {
            enemy.ShieldVisual.SetShieldState(enemy.ShieldPercent, 0f);
        }
        else if (enemy.ShieldRenderer != null && shieldValue <= 0.01f)
        {
            enemy.ShieldRenderer.enabled = false;
        }

        if (compatibleWeapons.Count == 0 && enemyWeapon != null)
        {
            compatibleWeapons.Add(enemyWeapon);
        }

        ShipDamageReceiver receiver = enemyObject.GetComponent<ShipDamageReceiver>();
        if (receiver == null)
        {
            receiver = enemyObject.AddComponent<ShipDamageReceiver>();
        }
        if (receiver == null)
        {
            WarnOnce(
                "missing_damage_receiver_" + enemyObject.GetInstanceID(),
                "EnemySpawner: не удалось добавить ShipDamageReceiver на '" + enemyObject.name + "'. Враг не создан.");
            return null;
        }

        receiver.Initialize(
            CombatFaction.Enemy,
            () => new ShipDurabilityState
            {
                MaxShield = enemy.MaxShield,
                Shield = enemy.Shield,
                MaxArmor = enemy.MaxArmor,
                Armor = enemy.Armor,
                MaxHull = enemy.MaxHull,
                Hull = enemy.Hull
            },
            state =>
            {
                enemy.MaxShield = state.MaxShield;
                enemy.Shield = state.Shield;
                enemy.MaxArmor = state.MaxArmor;
                enemy.Armor = state.Armor;
                enemy.MaxHull = state.MaxHull;
                enemy.Hull = state.Hull;
            });
        receiver.DamageApplied += (info, result) => damageAppliedCallback?.Invoke(enemy, info, result);
        enemy.DamageReceiver = receiver;
        enemy.TeamMember = enemyObject.GetComponent<TeamMember>();

        ClearRuntimeWeaponVisuals(enemyObject.transform);
        for (int i = 0; i < compatibleWeapons.Count; i++)
        {
            WeaponDataSO weapon = compatibleWeapons[i];
            if (weapon == null)
            {
                continue;
            }

            WeaponInstance instance = new WeaponInstance(
                weapon,
                enemyObject.transform,
                FindWeaponMuzzle(enemyObject.transform, i),
                CombatFaction.Enemy,
                enemyObject);
            instance.CooldownMultiplier = weaponCooldownMultiplier;

            if (instance.BeginFire())
            {
                // Сохраняет прежнее поведение: враги появляются с небольшой случайной готовностью оружия.
                instance.Tick(Random.Range(0f, instance.EffectiveCooldown));
            }

            enemy.WeaponInstances.Add(instance);
            attachWeaponVisualCallback?.Invoke(weapon, instance.MuzzleTransform);

            if (IsDroneShip(shipData))
            {
                Transform mount = instance.GetAimMountTransform();
                Transform visual = FindDirectChild(mount, "WeaponVisualInstance");
                instance.ConfigureAlternateMuzzles(
                    FindDirectChild(visual, "Muzzle_Left"),
                    FindDirectChild(visual, "Muzzle_Right"));
            }
        }

        SpaceVolumetricMaterialUtility.ApplyToHierarchy(enemyObject, VolumetricSpritePreset.Ship);
        // Normalize enemy ship layering deterministically by role:
        // Stations (<= 4) < Engine flames (6) < Hull Body (7) < WeaponShadow (8) < Weapons (9) < Shield Aura (10) < Projectiles (14).
        SpriteRenderer[] enemySrs = enemyObject.GetComponentsInChildren<SpriteRenderer>(true);
        for (int sri = 0; sri < enemySrs.Length; sri++)
        {
            SpriteRenderer sr = enemySrs[sri];
            if (sr == null) continue;
            if (IsWeaponVisualRenderer(sr.transform, enemyObject.transform))
            {
                sr.sortingOrder = sr.name == "WeaponShadow" ? 8 : 9;
            }
            else if (IsEngineVisualName(sr.name))
            {
                sr.sortingOrder = 6;
            }
            else if (sr.name.IndexOf("Aura", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                     sr.name.IndexOf("Shield", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sr.sortingOrder = 10;
            }
            else if (sr.name.IndexOf("Role", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                     sr.name.IndexOf("Shadow", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                sr.sortingOrder = 6;
            }
            else
            {
                sr.sortingOrder = 7;
            }
        }
        EnemyWarpArrivalVfx.TriggerArrival(enemyObject, isElite, enemy.IsBoss, shipData.accentColor);
        return enemy;
    }

    private static bool IsWeaponVisualRenderer(Transform tr, Transform root)
    {
        Transform cur = tr;
        while (cur != null && cur != root)
        {
            string n = cur.name;
            if (n.IndexOf("WeaponVisual", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("WeaponMount", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Turret", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            cur = cur.parent;
        }
        return false;
    }

    private static bool IsEngineVisualName(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        return name.IndexOf("Booster", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Flame", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Thruster", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Engine", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private GameObject ResolveElitePrefab(ShipDataSO shipData, GameObject fallbackPrefab, bool isElite)
    {
        if (!isElite || shipData == null)
        {
            return fallbackPrefab;
        }

        if (IsDroneShip(shipData) && eliteDronePrefab != null)
        {
            return eliteDronePrefab;
        }

        if (IsE1Ship(shipData) && eliteE1Prefab != null)
        {
            return eliteE1Prefab;
        }

        return fallbackPrefab;
    }

    private static bool IsE1Ship(ShipDataSO shipData)
    {
        if (shipData == null)
        {
            return false;
        }

        return string.Equals(shipData.displayName, "E1", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(shipData.name, "E1_ShipData", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(shipData.name, "E1", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDroneShip(ShipDataSO shipData)
    {
        if (shipData == null)
        {
            return false;
        }

        return ContainsIgnoreCase(shipData.displayName, "dron") ||
               ContainsIgnoreCase(shipData.name, "dron") ||
               ContainsIgnoreCase(shipData.displayName, "drone") ||
               ContainsIgnoreCase(shipData.name, "drone");
    }

    private static bool ContainsIgnoreCase(string value, string fragment)
    {
        return !string.IsNullOrEmpty(value) &&
               value.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void WarnNoCompatibleWeapons(ShipDataSO shipData, WeaponDataSO fallbackWeapon)
    {
        if (shipData == null)
        {
            return;
        }

        string fallbackText = fallbackWeapon != null
            ? " Будет использовано первое стартовое оружие как резерв: '" + fallbackWeapon.name + "'."
            : " Враг будет создан без установленного оружия и будет использовать только резервные боевые параметры.";
        WarnOnce(
            "no_compatible_weapon_" + shipData.GetInstanceID(),
            "EnemySpawner: у корабля '" + shipData.name + "' нет совместимого стартового оружия для класса " + shipData.shipClass + "." + fallbackText);
    }

    private void WarnOnce(string key, string message)
    {
        if (string.IsNullOrEmpty(key) || warningKeys.Contains(key))
        {
            return;
        }

        warningKeys.Add(key);
        Debug.LogWarning(message, this);
    }

    private static List<WeaponDataSO> GetCompatibleStartingWeapons(ShipDataSO shipData)
    {
        List<WeaponDataSO> compatibleWeapons = new List<WeaponDataSO>();
        if (shipData == null || shipData.startingWeapons == null)
        {
            return compatibleWeapons;
        }

        for (int i = 0; i < shipData.startingWeapons.Count; i++)
        {
            WeaponDataSO slotWeapon = shipData.startingWeapons[i];
            if (slotWeapon == null || !CanShipUseWeapon(shipData, slotWeapon))
            {
                continue;
            }

            compatibleWeapons.Add(slotWeapon);
        }

        return compatibleWeapons;
    }

    private static ShipThrusterEffect EnsureThrusterEffect(GameObject shipObject)
    {
        if (shipObject == null)
        {
            return null;
        }

        ShipThrusterEffect effect = shipObject.GetComponent<ShipThrusterEffect>();
        if (effect == null)
        {
            effect = shipObject.AddComponent<ShipThrusterEffect>();
        }

        return effect;
    }

    private static ShipThrusterEffect ConfigureThrusterEffect(GameObject shipObject, ShipDataSO shipData, bool lightweightMode)
    {
        ShipThrusterEffect effect = EnsureThrusterEffect(shipObject);
        if (effect == null)
        {
            return null;
        }

        effect.enabled = !lightweightMode;
        if (lightweightMode)
        {
            effect.SetIntensity(0f);
            return null;
        }

        effect.ConfigureFromShipData(shipData);
        return effect;
    }

    private ShipShieldVisual ConfigureShieldVisual(GameObject owner, SpriteRenderer renderer, Color baseColor, float pulseOffset, bool lightweightMode)
    {
        if (owner == null || renderer == null)
        {
            return null;
        }

        ShipShieldVisual shieldVisual = owner.GetComponentInChildren<ShipShieldVisual>(true);
        if (lightweightMode)
        {
            if (shieldVisual != null)
            {
                shieldVisual.enabled = false;
            }

            return null;
        }

        if (shieldVisual == null)
        {
            shieldVisual = owner.AddComponent<ShipShieldVisual>();
        }

        shieldVisual.enabled = true;
        shieldVisual.ConfigureStationStyle(false);
        shieldVisual.Initialize(renderer, shieldHitMaterial, shieldImpactSprite, baseColor, pulseOffset);
        return shieldVisual;
    }

    private void ClearRuntimeWeaponVisuals(Transform root)
    {
        if (root == null)
        {
            return;
        }

        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = children.Length - 1; i >= 0; i--)
        {
            Transform child = children[i];
            if (child == null || !string.Equals(child.name, "WeaponVisualInstance", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Destroy(child.gameObject);
        }
    }

    private static void AssignEnemyIdentity(GameObject enemyObject)
    {
        if (enemyObject == null)
        {
            return;
        }

        try
        {
            enemyObject.tag = "Enemy";
        }
        catch (UnityException)
        {
            // Тег Enemy может отсутствовать в настройках проекта; команда и слой все равно назначаются ниже.
        }

        TeamMember teamMember = enemyObject.GetComponent<TeamMember>();
        if (teamMember == null)
        {
            teamMember = enemyObject.AddComponent<TeamMember>();
        }
        teamMember.SetFaction(CombatFaction.Enemy);

        CombatLayerUtility.ApplyShipLayer(enemyObject, CombatFaction.Enemy);
    }

    private static Transform FindWeaponMuzzle(Transform root, int index)
    {
        if (root == null)
        {
            return null;
        }

        Transform slotsRoot = FindDirectChild(root, "WeaponSlots");
        if (slotsRoot == null)
        {
            slotsRoot = root;
        }

        Transform indexedSlot = FindDirectChild(slotsRoot, "WeaponSlot_" + (index + 1));
        if (indexedSlot != null)
        {
            Transform muzzle = FindMuzzleTransform(indexedSlot, index);
            return muzzle != null ? muzzle : EnsureWeaponMount(indexedSlot, index);
        }

        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string name = children[i].name;
            if (name.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("weaponslot", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return children[i];
            }
        }

        return root;
    }

    private static Transform EnsureWeaponMount(Transform slotTransform, int index)
    {
        if (slotTransform == null)
        {
            return null;
        }

        string mountName = "WeaponMount_" + (index + 1);
        Transform mountTransform = FindDirectChild(slotTransform, mountName);
        if (mountTransform == null)
        {
            GameObject mountObject = new GameObject(mountName);
            mountTransform = mountObject.transform;
            mountTransform.SetParent(slotTransform, false);
            mountTransform.localPosition = Vector3.zero;
            mountTransform.localRotation = Quaternion.identity;
            mountTransform.localScale = Vector3.one;
        }

        Transform muzzleTransform = FindDirectChild(mountTransform, "Muzzle");
        if (muzzleTransform == null)
        {
            GameObject muzzleObject = new GameObject("Muzzle");
            muzzleTransform = muzzleObject.transform;
            muzzleTransform.SetParent(mountTransform, false);
            muzzleTransform.localScale = Vector3.one;
        }

        // Слот фиксирует место на корпусе, mount вращается, muzzle вынесен к дулу оружия.
        muzzleTransform.localPosition = Vector3.up * RuntimeMuzzleForwardOffset;
        muzzleTransform.localRotation = Quaternion.identity;
        return muzzleTransform;
    }

    private static Transform FindMuzzleTransform(Transform slot, int index)
    {
        if (slot == null)
        {
            return null;
        }

        string indexedMountName = "WeaponMount_" + (index + 1);
        Transform indexedMount = FindDirectChild(slot, indexedMountName);
        if (indexedMount != null)
        {
            Transform indexedMountMuzzle = FindDirectChild(indexedMount, "Muzzle");
            if (indexedMountMuzzle != null)
            {
                return indexedMountMuzzle;
            }
        }

        Transform directMuzzle = FindDirectChild(slot, "Muzzle");
        if (directMuzzle != null)
        {
            return directMuzzle;
        }

        Transform[] children = slot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string childName = children[i].name;
            if (childName.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("firepoint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("projectileorigin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return children[i];
            }
        }

        return null;
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName))
        {
            return null;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (string.Equals(child.name, childName, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

    private static SpriteRenderer FindChildSpriteRenderer(Transform root, string childName)
    {
        if (root == null || string.IsNullOrEmpty(childName))
        {
            return null;
        }

        Transform child = FindDirectChild(root, childName);
        return child != null ? child.GetComponent<SpriteRenderer>() : null;
    }

    private static SpriteRenderer FindChildSpriteRendererContaining(Transform root, string namePart)
    {
        if (root == null || string.IsNullOrEmpty(namePart))
        {
            return null;
        }

        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return renderers[i];
            }
        }

        return null;
    }

    private static bool CanShipUseWeapon(ShipDataSO shipData, WeaponDataSO weaponData)
    {
        if (shipData == null || weaponData == null)
        {
            return false;
        }

        return GetShipClassRank(shipData.shipClass) >= GetShipClassRank(weaponData.requiredClass) &&
               IsWeaponModeAllowed(shipData.allowedWeaponMode, weaponData.fireMode);
    }

    private static bool IsWeaponModeAllowed(ShipWeaponModeRestriction restriction, FireMode fireMode)
    {
        switch (restriction)
        {
            case ShipWeaponModeRestriction.Projectile: return fireMode == FireMode.Projectile;
            case ShipWeaponModeRestriction.Hitscan: return fireMode == FireMode.Hitscan;
            case ShipWeaponModeRestriction.Beam: return fireMode == FireMode.Beam;
            case ShipWeaponModeRestriction.Missile: return fireMode == FireMode.Missile;
            default: return true;
        }
    }

    private static int GetShipClassRank(ShipClass shipClass)
    {
        switch (shipClass)
        {
            case ShipClass.Light: return 0;
            case ShipClass.Medium: return 1;
            case ShipClass.Heavy: return 2;
            default: return 0;
        }
    }

    private static WeaponDataSO GetPrimaryWeapon(ShipDataSO ship)
    {
        if (ship == null || ship.startingWeapons == null)
        {
            return null;
        }

        for (int i = 0; i < ship.startingWeapons.Count; i++)
        {
            if (ship.startingWeapons[i] != null)
            {
                return ship.startingWeapons[i];
            }
        }

        return null;
    }
}
