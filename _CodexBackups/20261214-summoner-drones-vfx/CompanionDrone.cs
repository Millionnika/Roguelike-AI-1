using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Дрон-компаньон игрока (столп K). Вешается на ПРЕФАБ дрона — все визуальные и
/// физические компоненты (SpriteRenderer, Collider2D, Rigidbody2D, ShipThrusterEffect,
/// точки Muzzle) настраиваются вручную в префабе. Этот компонент отвечает только за
/// поведение: следование за игроком, авто-атаку и респавн.
/// Параметры ниже редактируются прямо на префабе.
/// </summary>
[DisallowMultipleComponent]
public sealed class CompanionDrone : MonoBehaviour
{
    [Header("Следование (орбита)")]
    [Tooltip("Радиус орбиты вокруг игрока.")]
    [Min(0.5f)] public float followDistance = 3.2f;
    [Tooltip("Скорость облёта вокруг игрока по кругу (рад/с). 0 = дрон неподвижен относительно мира.")]
    [Min(0f)] public float orbitSpeed = 1.1f;
    [Tooltip("Скорость удержания на орбите (как догон за точкой орбиты).")]
    [Min(0.1f)] public float followSpeedMultiplier = 3.5f;
    [Tooltip("Базовая скорость догона за точкой орбиты, ед/с.")]
    [Min(0f)] public float baseFollowSpeed = 10f;
    [Tooltip("Если игрок дальше этого порога (варп/телепорт) — дрон мгновенно переносится к нему.")]
    [Min(1f)] public float teleportSnapDistance = 9f;
    [Tooltip("Сглаживание движения дрона (время сглаживания, сек). Больше значение — плавнее ход, больше инерция.")]
    [Min(0.01f)] public float followSmoothTime = 0.18f;

    [Header("Боевое движение (полёт к врагу)")]
    [Tooltip("В бою дрон летит к врагу, а не остаётся на орбите. Выкл = всегда орбита.")]
    public bool combatFlight = true;
    [Tooltip("Максимальная дистанция отлёта дрона от игрока при преследовании врага.")]
    [Min(1f)] public float combatEngageDistance = 7f;
    [Tooltip("Дистанция висения рядом с врагом во время атаки.")]
    [Min(0.5f)] public float combatAttackDistance = 1.8f;
    [Tooltip("Скорость полёта при преследовании/атаке врага.")]
    [Min(0.5f)] public float combatMoveSpeed = 9f;
    [Tooltip("Скорость возврата на орбиту после боя.")]
    [Min(0.5f)] public float returnToOrbitSpeed = 6f;
    [Tooltip("Скорость поворота дрона (рад/с). 0 = мгновенно. Спрайт должен смотреть ВВЕРХ.")]
    [Min(0f)] public float rotationSpeed = 720f;

    [Header("Прочность и респавн")]
    [Tooltip("Суммарная прочность дрона (щит 40% / броня 30% / корпус 30%).")]
    [Min(10f)] public float maxDurability = 320f;
    [Tooltip("Задержка возрождения после гибели, сек.")]
    [Min(0f)] public float respawnDelay = 8f;

    [Header("Вооружение")]
    [Tooltip("Оружие дрона. Если пусто — берётся стартовое оружие корабля игрока (через Initialize).")]
    public List<WeaponDataSO> weaponsData = new List<WeaponDataSO>();
    [Tooltip("Точка вылета снаряда. Если пусто — создаётся дочерняя CompanionMuzzle.")]
    public Transform muzzle;

    private const float TargetRefreshInterval = 0.2f;

    private Transform playerTransform;
    private IPoolService poolService;
    private Transform projectileRoot;
    private WeaponDataSO fallbackWeaponFromShip;

    private ShipDamageReceiver damageReceiver;
    private ShipDurabilityState durability;
    private SpriteRenderer visualRenderer;
    private Collider2D droneCollider;

    private readonly List<WeaponInstance> weapons = new List<WeaponInstance>();

    private bool isDead;
    private float respawnTimer;
    private float orbitPhase;
    private float targetRefreshTimer;
    private Transform currentTarget;
    private Vector3 followVelocity;
    private Vector3 playerLastPosition;
    private float playerSmoothSpeed;
    private bool hasPlayerLastPosition;

    public bool IsDead => isDead;
    public float RespawnRemaining => isDead ? Mathf.Max(0f, respawnTimer) : 0f;

    /// <summary>Привязка к игроку и пулу снарядов. Вызывается сервисом после спавна префаба.</summary>
    internal void BindToPlayer(
        Transform player,
        IPoolService runtimePoolService,
        Transform runtimeProjectileRoot,
        WeaponDataSO shipFallbackWeapon)
    {
        playerTransform = player;
        poolService = runtimePoolService;
        projectileRoot = runtimeProjectileRoot;
        fallbackWeaponFromShip = shipFallbackWeapon;
        orbitPhase = Random.value * Mathf.PI * 2f;
        isDead = false;
        respawnTimer = 0f;
        currentTarget = null;
        targetRefreshTimer = 0f;
        followVelocity = Vector3.zero;
        hasPlayerLastPosition = false;
        playerSmoothSpeed = 0f;

        EnsureTeamAndLayer();
        EnsureMuzzle();
        BuildWeapons();
        ResetDurability();

        damageReceiver = GetComponent<ShipDamageReceiver>();
        if (damageReceiver == null)
        {
            damageReceiver = gameObject.AddComponent<ShipDamageReceiver>();
        }

        BindDamageReceiver();
        SetCombatVisualActive(true);
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            return;
        }

        if (isDead)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                Respawn();
            }

            return;
        }

        MoveCompanion();

        // В спокойном полёте дрон смотрит в сторону движения (как реальный корабль),
        // а не всегда вверх. В бою поворот к цели делает UpdateCombat.
        if (currentTarget == null && followVelocity.sqrMagnitude > 0.01f)
        {
            RotateTowardDirection(followVelocity);
        }

        UpdateCombat(Time.deltaTime);
    }

    private void MoveCompanion()
    {
        float distance = Mathf.Max(0.5f, followDistance);
        orbitPhase += Time.deltaTime * Mathf.Max(0f, orbitSpeed);

        // Полноценная круговая орбита вокруг игрока.
        Vector3 orbitPoint = playerTransform.position + new Vector3(
            Mathf.Cos(orbitPhase) * distance,
            Mathf.Sin(orbitPhase) * distance,
            0f);

        // Замеряем скорость игрока (сглаженно) — нужна для догона при варпе между секторами.
        float playerSpeed = 0f;
        if (hasPlayerLastPosition && Time.deltaTime > 0.0001f)
        {
            float instantSpeed = (playerTransform.position - playerLastPosition).magnitude / Time.deltaTime;
            playerSmoothSpeed = Mathf.Lerp(playerSmoothSpeed, instantSpeed, 0.25f);
        }

        playerLastPosition = playerTransform.position;
        hasPlayerLastPosition = true;
        playerSpeed = playerSmoothSpeed;

        float gap = (transform.position - playerTransform.position).magnitude;

        // Жёсткий телепорт (очень большой разрыв): мгновенно встаём на орбиту.
        if (gap > teleportSnapDistance * 5f)
        {
            transform.position = orbitPoint;
            followVelocity = Vector3.zero;
            return;
        }

        Vector3 moveTarget;
        float moveSpeed;

        if (combatFlight && currentTarget != null)
        {
            // Боевой полёт: дрон реально летит к врагу и висит рядом с ним
            // (на combatAttackDistance), но не улетает дальше combatEngageDistance от игрока.
            Vector3 toEnemy = currentTarget.position - playerTransform.position;
            float enemyDist = toEnemy.magnitude;
            float engageRange = Mathf.Max(distance, combatEngageDistance);
            float desiredFromPlayer = Mathf.Clamp(
                enemyDist - combatAttackDistance, distance * 0.5f, engageRange);
            moveTarget = playerTransform.position + toEnemy.normalized * desiredFromPlayer;
            moveSpeed = Mathf.Max(1f, combatMoveSpeed);
        }
        else
        {
            // Нет врага (или боевой полёт выключен) — возврат на орбиту.
            moveTarget = orbitPoint;
            moveSpeed = Mathf.Max(
                Mathf.Max(1f, baseFollowSpeed) * Mathf.Max(0.1f, followSpeedMultiplier),
                returnToOrbitSpeed);
        }

        // Варп/догон: если игрок далеко — летим вдогонку быстрее его текущей скорости,
        // чтобы дрон не отставал и не дёргался телепортами при перелётах между секторами.
        if (gap > teleportSnapDistance)
        {
            moveSpeed = Mathf.Max(moveSpeed, playerSpeed * 1.5f + 4f);
        }

        // Плавное движение со сглаживанием (пружина): дрон не повторяет резкие увороты игрока
        // и не разворачивается мгновенно при смене направления орбиты.
        transform.position = Vector3.SmoothDamp(
            transform.position,
            moveTarget,
            ref followVelocity,
            Mathf.Max(0.01f, followSmoothTime),
            moveSpeed,
            Time.deltaTime);
    }

    private void RotateTowardTarget(Transform target)
    {
        if (target == null)
        {
            return;
        }

        RotateTowardDirection((Vector2)(target.position - transform.position));
    }

    private void RotateTowardDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        // Спрайт дрона смотрит вверх (-90 компенсирует Atan2 от оси X).
        Quaternion desired = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        if (rotationSpeed <= 0f)
        {
            transform.rotation = desired;
        }
        else
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, desired, rotationSpeed * Time.deltaTime);
        }
    }

    private void UpdateCombat(float deltaTime)
    {
        for (int i = 0; i < weapons.Count; i++)
        {
            weapons[i]?.Tick(deltaTime);
        }

        targetRefreshTimer -= deltaTime;
        if (targetRefreshTimer <= 0f || currentTarget == null)
        {
            targetRefreshTimer = Mathf.Max(0.05f, TargetRefreshInterval);
            currentTarget = FindNearestHostileTarget();
        }

        if (currentTarget == null)
        {
            return;
        }

        // Всегда смотрим в сторону цели атаки — даже на перезарядке и до входа в дугу стрельбы.
        // Иначе узкий firingAngle (напр. 30° у Minigan) даёт дедлок: дрон не повёрнут к цели,
        // CanFireAt возвращает false, и дрон никогда ни на что не поворачивается и не стреляет.
        RotateTowardTarget(currentTarget);

        for (int i = 0; i < weapons.Count; i++)
        {
            WeaponInstance weapon = weapons[i];
            if (weapon == null || weapon.Data == null)
            {
                continue;
            }

            if (!weapon.CanFireAt(currentTarget.position))
            {
                continue;
            }

            if (!weapon.BeginFire())
            {
                continue;
            }

            FireWeapon(weapon, currentTarget);
        }
    }

    private void FireWeapon(WeaponInstance weapon, Transform target)
    {
        WeaponDataSO data = weapon.Data;
        if (data.projectilePrefab != null && poolService != null && projectileRoot != null)
        {
            SpawnProjectile(weapon, target);
            return;
        }

        // Fallback для оружия без снаряда (hitscan): прямой урон, как у оборонительной батареи.
        Vector2 origin = weapon.GetMuzzlePosition();
        Vector2 dir = ((Vector2)target.position - origin).sqrMagnitude > 0.0001f
            ? ((Vector2)target.position - origin).normalized
            : weapon.GetForwardDirection();
        IDamageable damageable = target.GetComponentInParent<IDamageable>();
        if (damageable == null)
        {
            return;
        }

        DamageInfo info = new DamageInfo
        {
            Amount = Mathf.Max(1f, data.damage),
            SourceFaction = CombatFaction.Player,
            Source = gameObject,
            WeaponData = data,
            HitPoint = target.position,
            Direction = dir
        };
        damageable.TakeDamage(info);
    }

    private void SpawnProjectile(WeaponInstance weapon, Transform target)
    {
        WeaponDataSO data = weapon.Data;
        GameObject projectileObject = poolService.Get(data.projectilePrefab, projectileRoot);
        if (projectileObject == null)
        {
            return;
        }

        Vector2 shotDirection = weapon.GetShotDirectionTo(target.position);
        Vector3 origin = weapon.GetMuzzlePosition();
        origin.z = 0f;
        projectileObject.transform.position = origin;
        projectileObject.transform.rotation = Quaternion.FromToRotation(Vector3.up, shotDirection) *
                                              Quaternion.Euler(0f, 0f, data.projectileRotationOffset);
        projectileObject.transform.localScale = Vector3.one * Mathf.Max(0.01f, data.projectileVisualScale);

        SpriteRenderer renderer = projectileObject.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.sortingOrder = 6;
        }

        ProjectileBehaviour behaviour = projectileObject.GetComponent<ProjectileBehaviour>();
        if (behaviour == null)
        {
            behaviour = projectileObject.AddComponent<ProjectileBehaviour>();
        }

        float baseMaxDistance = data.projectileMaxDistance > 0f ? data.projectileMaxDistance : weapon.GetEffectiveMaxRange(0f);
        float maxDistance = Mathf.Max(0f, baseMaxDistance);
        float lifetime = data.projectileLifetime;
        if (lifetime <= 0f && maxDistance > 0f && data.projectileSpeed > 0f)
        {
            lifetime = maxDistance / data.projectileSpeed;
        }

        behaviour.Initialize(
            runtimePoolService: poolService,
            sourcePrefab: data.projectilePrefab,
            sourceOwner: gameObject,
            sourceFaction: CombatFaction.Player,
            sourceWeaponData: data,
            preferredTargetTransform: target,
            startDirection: shotDirection,
            preferredTargetPoint: target.position,
            projectileDamage: Mathf.Max(1f, data.damage),
            projectileSpeed: Mathf.Max(0.5f, data.projectileSpeed),
            projectileMaxDistance: maxDistance,
            projectileLifetime: lifetime,
            sourceImpactVfxPrefab: data.impactVfxPrefab,
            sourceImpactVfxLifetime: data.impactVfxLifetime,
            sourceImpactVfxScale: data.impactVfxScale,
            sourceProjectileTrailPrefab: data.projectileTrailPrefab,
            sourceProjectileTrailScale: data.projectileTrailScale,
            sourceDetachTrailOnDespawn: data.detachTrailOnDespawn,
            sourceDetachedTrailLifetime: data.detachedTrailLifetime);

        CombatLayerUtility.ApplyProjectileLayer(projectileObject, CombatFaction.Player);
    }

    private Transform FindNearestHostileTarget()
    {
        TeamMember[] members = FindObjectsByType<TeamMember>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Vector2 origin = transform.position;
        float maxRange = ResolveMaxWeaponRange();
        Transform best = null;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < members.Length; i++)
        {
            TeamMember member = members[i];
            if (member == null || member.transform == null || member.Faction != CombatFaction.Enemy)
            {
                continue;
            }

            float sqr = ((Vector2)member.transform.position - origin).sqrMagnitude;
            if (sqr <= maxRange * maxRange && sqr < bestSqr)
            {
                bestSqr = sqr;
                best = member.transform;
            }
        }

        return best;
    }

    private float ResolveMaxWeaponRange()
    {
        float maxRange = 6f;
        for (int i = 0; i < weapons.Count; i++)
        {
            if (weapons[i] != null)
            {
                maxRange = Mathf.Max(maxRange, weapons[i].EffectiveMaxRange);
            }
        }

        return maxRange;
    }

    private void BuildWeapons()
    {
        weapons.Clear();

        List<WeaponDataSO> loadout = new List<WeaponDataSO>();
        if (weaponsData != null)
        {
            for (int i = 0; i < weaponsData.Count; i++)
            {
                if (weaponsData[i] != null)
                {
                    loadout.Add(weaponsData[i]);
                }
            }
        }

        if (loadout.Count == 0 && fallbackWeaponFromShip != null)
        {
            loadout.Add(fallbackWeaponFromShip);
        }

        for (int i = 0; i < loadout.Count; i++)
        {
            weapons.Add(new WeaponInstance(loadout[i], transform, muzzle, CombatFaction.Player, gameObject));
        }
    }

    private void EnsureTeamAndLayer()
    {
        TeamMember teamMember = GetComponent<TeamMember>();
        if (teamMember == null)
        {
            teamMember = gameObject.AddComponent<TeamMember>();
        }

        teamMember.SetFaction(CombatFaction.Player);
        CombatLayerUtility.ApplyShipLayer(gameObject, CombatFaction.Player);
    }

    private void EnsureMuzzle()
    {
        if (muzzle != null)
        {
            return;
        }

        Transform existing = transform.Find("CompanionMuzzle");
        if (existing != null)
        {
            muzzle = existing;
            return;
        }

        GameObject muzzleObject = new GameObject("CompanionMuzzle");
        muzzleObject.transform.SetParent(transform, false);
        muzzleObject.transform.localPosition = Vector3.up * 0.25f;
        muzzle = muzzleObject.transform;
    }

    private void ResetDurability()
    {
        float total = Mathf.Max(10f, maxDurability);
        durability = new ShipDurabilityState
        {
            MaxShield = total * 0.4f,
            Shield = total * 0.4f,
            MaxArmor = total * 0.3f,
            Armor = total * 0.3f,
            MaxHull = total * 0.3f,
            Hull = total * 0.3f
        };
    }

    private void BindDamageReceiver()
    {
        damageReceiver.Initialize(
            CombatFaction.Player,
            () => durability,
            state => durability = state,
            HandleDestroyed);
    }

    private void HandleDestroyed()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        respawnTimer = Mathf.Max(0f, respawnDelay);
        currentTarget = null;
        SetCombatVisualActive(false);
    }

    private void Respawn()
    {
        ResetDurability();
        BindDamageReceiver();
        isDead = false;
        respawnTimer = 0f;
        currentTarget = null;
        followVelocity = Vector3.zero;
        if (playerTransform != null)
        {
            // Возрождаемся сразу на орбите вокруг игрока.
            transform.position = playerTransform.position + new Vector3(
                Mathf.Cos(orbitPhase) * Mathf.Max(0.5f, followDistance),
                Mathf.Sin(orbitPhase) * Mathf.Max(0.5f, followDistance),
                0f);
        }

        SetCombatVisualActive(true);
    }

    private void SetCombatVisualActive(bool active)
    {
        droneCollider = GetComponent<Collider2D>();
        if (droneCollider != null)
        {
            droneCollider.enabled = active;
        }

        if (visualRenderer == null)
        {
            visualRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (visualRenderer != null)
        {
            visualRenderer.enabled = active;
        }
    }
}
