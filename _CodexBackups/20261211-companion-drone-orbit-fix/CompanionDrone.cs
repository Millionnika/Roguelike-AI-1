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
    [Header("Следование")]
    [Tooltip("Дистанция следования за игроком.")]
    [Min(0.5f)] public float followDistance = 2.2f;
    [Tooltip("Скорость облёта вокруг точки следования (рад/с). 0 = висит строго за кораблём.")]
    [Min(0f)] public float orbitSpeed = 1.1f;
    [Tooltip("Множитель скорости догона за игроком.")]
    [Min(0.1f)] public float followSpeedMultiplier = 1.35f;
    [Tooltip("Множитель скорости корабля-игрока, используемый как база для догона (если задан через Initialize). 0 = followSpeed.")]
    [Min(0f)] public float baseFollowSpeed = 8f;
    [Tooltip("Если игрок дальше этого порога (варп/телепорт) — дрон мгновенно переносится к нему.")]
    [Min(1f)] public float teleportSnapDistance = 9f;

    [Header("Прочность и респавн")]
    [Tooltip("Суммарная прочность дрона (щит 40% / броня 30% / корпус 30%).")]
    [Min(10f)] public float maxDurability = 160f;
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
        UpdateCombat(Time.deltaTime);
    }

    private void MoveCompanion()
    {
        float distance = Mathf.Max(0.5f, followDistance);
        orbitPhase += Time.deltaTime * Mathf.Max(0f, orbitSpeed);
        Vector3 offset = new Vector3(
            Mathf.Cos(orbitPhase) * distance * 0.55f,
            -distance + Mathf.Sin(orbitPhase) * distance * 0.25f,
            0f);
        Vector3 target = playerTransform.position + offset;

        // Варп между секторами / телепорт: не летим вдогонку, а встаём рядом сразу.
        if ((transform.position - playerTransform.position).sqrMagnitude >
            teleportSnapDistance * teleportSnapDistance)
        {
            transform.position = target;
            return;
        }

        float moveSpeed = Mathf.Max(1f, baseFollowSpeed) * Mathf.Max(0.1f, followSpeedMultiplier);
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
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

        for (int i = 0; i < weapons.Count; i++)
        {
            WeaponInstance weapon = weapons[i];
            if (weapon == null || weapon.Data == null)
            {
                continue;
            }

            if (!weapon.CanFireAt(currentTarget.position) || !weapon.BeginFire())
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
        SetCombatVisualActive(false);
    }

    private void Respawn()
    {
        ResetDurability();
        BindDamageReceiver();
        isDead = false;
        respawnTimer = 0f;
        currentTarget = null;
        if (playerTransform != null)
        {
            transform.position = playerTransform.position + Vector3.down * Mathf.Max(0.5f, followDistance);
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
