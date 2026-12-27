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
    [Min(1f)] public float combatEngageDistance = 12f;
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
    private bool recallingToHangar;
    private float respawnTimer;
    private float orbitPhase;
    private float targetRefreshTimer;
    private Transform currentTarget;
    private Vector3 followVelocity;
    private Vector3 playerLastPosition;
    private float playerSmoothSpeed;
    private bool hasPlayerLastPosition;
    private int lastScaledPlayerLevel = 1;
    private int orbitIndex;
    private int orbitTotalCount = 1;
    private Transform hpBarRoot;
    private SpriteRenderer hpBarFill;
    private ShipThrusterEffect thrusterEffect;
    private Vector3 lastFramePosition;
    private bool hasLastFramePosition;
    private float pseudoHeight;
    private float pseudoHeightPhase;
    private int altitudeFloor; // -1 lower, 0 middle (default), +1 upper
    private float floorHoldTimer;
    private float orbitTiltAngle;
    private float orbitEccentricity = 0.58f;
    private float orbitDirSign = 1f;
    private Vector3 pseudoBaseScale = Vector3.one;
    private bool pseudoScaleCaptured;
    private SpriteRenderer[] pseudoRenderers;
    private int[] pseudoBaseSortingOrders;
    private Color[] pseudoBaseColors;
    private Transform dropShadowRoot;
    private SpriteRenderer dropShadowRenderer;
    private TrailRenderer orbitRibbonTrail;
    private static Material sharedRibbonMaterial;
    private static Sprite whitePixelSprite;
    private static Sprite softShadowSprite;

    internal void SetOrbitSlot(int index, int totalCount)
    {
        orbitIndex = Mathf.Max(0, index);
        orbitTotalCount = Mathf.Max(1, totalCount);
        orbitPhase = (Mathf.PI * 2f * orbitIndex) / orbitTotalCount;
        // Atomic electron-shell orbit planes: distinct tilted ellipses & alternating spin!
        orbitTiltAngle = (Mathf.PI / Mathf.Max(2, orbitTotalCount)) * orbitIndex + 0.35f;
        orbitEccentricity = 0.46f + (orbitIndex % 3) * 0.11f;
        orbitDirSign = (orbitIndex % 2 == 0) ? 1f : -1f;
        altitudeFloor = 0;
        floorHoldTimer = 0.8f + (orbitIndex % 4) * 0.55f;
    }

    public void HealFraction(float shieldFrac, float armorFrac, float hullFrac)
    {
        if (isDead) return;
        durability.Shield = Mathf.Min(durability.MaxShield, durability.Shield + durability.MaxShield * Mathf.Max(0f, shieldFrac));
        durability.Armor = Mathf.Min(durability.MaxArmor, durability.Armor + durability.MaxArmor * Mathf.Max(0f, armorFrac));
        durability.Hull = Mathf.Min(durability.MaxHull, durability.Hull + durability.MaxHull * Mathf.Max(0f, hullFrac));
        UpdateHpBar();
    }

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
        orbitPhase = (orbitTotalCount > 1)
            ? (Mathf.PI * 2f * orbitIndex) / orbitTotalCount
            : 0f;
        isDead = false;
        respawnTimer = 0f;
        currentTarget = null;
        targetRefreshTimer = 0f;
        followVelocity = Vector3.zero;
        hasPlayerLastPosition = false;
        playerSmoothSpeed = 0f;
        lastFramePosition = transform.position;
        hasLastFramePosition = true;
        thrusterEffect = GetComponent<ShipThrusterEffect>();

        EnsureTeamAndLayer();
        EnsureMuzzle();
        BuildWeapons();
        ResetDurability();
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(gameObject, VolumetricSpritePreset.Ship);

        damageReceiver = GetComponent<ShipDamageReceiver>();
        if (damageReceiver == null)
        {
            damageReceiver = gameObject.AddComponent<ShipDamageReceiver>();
        }

        BindDamageReceiver();
        EnsureDropShadow();
        EnsureHpBar();
        UpdateHpBar();
        SetCombatVisualActive(true);
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(gameObject, VolumetricSpritePreset.Ship);
    }

    private void LateUpdate()
    {
        if (hpBarRoot != null)
        {
            hpBarRoot.rotation = Quaternion.identity;
            hpBarRoot.position = transform.position + new Vector3(0f, 0.55f, 0f);
            UpdateHpBar();
        }
        UpdateDropShadowVisual();
    }

    public void RecallToHangar(bool recall)
    {
        recallingToHangar = recall;
        if (!recall && !isDead)
        {
            if (playerTransform != null)
            {
                transform.position = playerTransform.position;
            }
            SetCombatVisualActive(true);
        }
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

        if (recallingToHangar)
        {
            if (orbitRibbonTrail != null) orbitRibbonTrail.Clear();
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, 22f * Time.deltaTime);
            if ((transform.position - playerTransform.position).sqrMagnitude < 0.35f)
            {
                SetCombatVisualActive(false);
            }
            return;
        }

        EnsureOrbitRibbonTrail();

        SyncLevelScalingIfNeeded();
        MoveCompanion();

        if (thrusterEffect == null)
        {
            thrusterEffect = GetComponent<ShipThrusterEffect>();
        }
        if (thrusterEffect != null)
        {
            float movedSpeed = 0f;
            if (hasLastFramePosition && Time.deltaTime > 0.0001f)
            {
                movedSpeed = (transform.position - lastFramePosition).magnitude / Time.deltaTime;
            }
            lastFramePosition = transform.position;
            hasLastFramePosition = true;
            float thrust = Mathf.Clamp(Mathf.Max(movedSpeed / 7f, followVelocity.magnitude / 8f), 0f, 1.35f);
            thrusterEffect.SetIntensity(thrust);
        }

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
        float distance = Mathf.Max(0.8f, followDistance * 1.18f);
        float t = Time.time + orbitIndex * 1.7f;
        // Атомные электронные орбиты вокруг ядра (игрока): разные наклонённые эллипсы, плавный ход и широкий радиус манёвров!
        float shellRadiusMul = 1.04f + (orbitIndex % 3) * 0.22f;
        float speedPulse = 0.78f + 0.24f * Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(t * 0.36f));
        float shellSpeedMul = 0.85f + (orbitIndex % 2) * 0.12f;
        orbitPhase += Time.deltaTime * Mathf.Max(0.24f, orbitSpeed * 0.56f) * speedPulse * shellSpeedMul * orbitDirSign;

        float radialBreath = distance * shellRadiusMul + Mathf.Sin(t * 0.65f) * 0.35f;
        float localX = Mathf.Cos(orbitPhase) * radialBreath;
        float localY = Mathf.Sin(orbitPhase) * (radialBreath * orbitEccentricity);
        float cosTilt = Mathf.Cos(orbitTiltAngle);
        float sinTilt = Mathf.Sin(orbitTiltAngle);

        Vector3 orbitPoint = playerTransform.position + new Vector3(
            localX * cosTilt - localY * sinTilt,
            localX * sinTilt + localY * cosTilt,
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
            // Определяем реальный радиус цели, чтобы дроны НИКОГДА не заныривали внутрь врага!
            float enemyRadius = 1.0f;
            CircleCollider2D cc = currentTarget.GetComponent<CircleCollider2D>();
            if (cc != null)
            {
                enemyRadius = Mathf.Max(0.75f, cc.radius * Mathf.Max(currentTarget.localScale.x, currentTarget.localScale.y));
            }
            else
            {
                SpriteRenderer esr = currentTarget.GetComponentInChildren<SpriteRenderer>();
                if (esr != null)
                    enemyRadius = Mathf.Max(0.75f, Mathf.Max(esr.bounds.extents.x, esr.bounds.extents.y));
            }

            // Плавный атомный облёт врага по наклонённому эллипсу (сверху и снизу, как электрон вокруг ядра)!
            // Гарантируем, что дрон реально долетает до врага даже при большом радиусе боя (игнорируем старый префабный предел 7м).
            float swarmAngularSpeed = 1.25f + (orbitIndex % 3) * 0.22f;
            orbitPhase += Time.deltaTime * swarmAngularSpeed * orbitDirSign;
            float swoopWave = 0.5f + 0.5f * Mathf.Sin(t * 0.95f + orbitIndex * 1.9f);
            float orbitRadius = enemyRadius * 1.95f + 1.85f + swoopWave * 1.50f;

            float eLocalX = Mathf.Cos(orbitPhase) * orbitRadius;
            float eLocalY = Mathf.Sin(orbitPhase) * (orbitRadius * orbitEccentricity);
            Vector3 atomOffset = new Vector3(
                eLocalX * cosTilt - eLocalY * sinTilt,
                eLocalX * sinTilt + eLocalY * cosTilt,
                0f);

            Vector3 desiredPos = currentTarget.position + atomOffset;
            Vector3 fromPlayer = desiredPos - playerTransform.position;
            float engageRange = Mathf.Max(18f, Mathf.Max(distance * 2.5f, combatEngageDistance));
            if (fromPlayer.magnitude > engageRange)
            {
                desiredPos = playerTransform.position + fromPlayer.normalized * engageRange;
            }
            moveTarget = desiredPos;
            moveSpeed = Mathf.Max(8.5f, combatMoveSpeed * 1.05f);

            // 3 этажа высоты в бою: мягкий плавный переход между нижним (-1), средним (0) и верхним (+1)
            pseudoHeightPhase += Time.deltaTime * (0.95f + (orbitIndex % 2) * 0.25f);
            float wave = Mathf.Sin(pseudoHeightPhase + orbitIndex * 1.65f);
            altitudeFloor = wave > 0.38f ? 1 : (wave < -0.38f ? -1 : 0);
            pseudoHeight = Mathf.Lerp(pseudoHeight, altitudeFloor, Time.deltaTime * 2.1f);
        }
        else
        {
            // Покой / орбита вокруг игрока: 3 чётких этажа высоты!
            // В основном средний (0), при манёврах смена этажа на верхний (+1) или нижний (-1).
            moveTarget = orbitPoint;
            moveSpeed = Mathf.Max(
                Mathf.Max(1f, baseFollowSpeed) * Mathf.Max(0.1f, followSpeedMultiplier),
                returnToOrbitSpeed);

            floorHoldTimer -= Time.deltaTime;
            if (floorHoldTimer <= 0f)
            {
                if (altitudeFloor == 0)
                {
                    // Переходим на верхний или нижний этаж для манёвра/разворота
                    float sinBias = Mathf.Sin(orbitPhase + orbitIndex * 0.9f);
                    altitudeFloor = sinBias >= 0f ? 1 : -1;
                    // При смене этажа слегка меняем направление для живого манёвра
                    if (Random.value < 0.35f) orbitDirSign = -orbitDirSign;
                    floorHoldTimer = Random.Range(1.5f, 2.7f);
                }
                else
                {
                    // Возвращаемся на основной средний этаж (0)
                    altitudeFloor = 0;
                    floorHoldTimer = Random.Range(2.0f, 3.8f);
                }
            }
            pseudoHeight = Mathf.Lerp(pseudoHeight, altitudeFloor, Time.deltaTime * 3.8f);
        }

        ApplyPseudo3DVisuals();

        // Варп/догон: если игрок далеко — летим вдогонку быстрее его текущей скорости,
        // чтобы дрон не отставал и не дёргался телепортами при перелётах между секторами.
        if (gap > teleportSnapDistance)
        {
            moveSpeed = Mathf.Max(moveSpeed, playerSpeed * 1.5f + 4f);
        }

        // Плавное мягкое движение со сглаживанием — без рывков вокруг игрока и врага!
        float effectiveSmooth = (combatFlight && currentTarget != null)
            ? Mathf.Clamp(followSmoothTime * 1.85f, 0.32f, 0.48f)
            : Mathf.Max(0.36f, followSmoothTime * 1.95f);
        Vector3 nextPos = Vector3.SmoothDamp(
            transform.position,
            moveTarget,
            ref followVelocity,
            effectiveSmooth,
            moveSpeed,
            Time.deltaTime);

        // Жёсткий клиренс: дрон НЕ проходит сквозь текстуру/края игрока или врага!
        float minPlayerClear = EstimateShipRadius(playerTransform) + 1.25f;
        nextPos = PushOutsideRadius(nextPos, playerTransform.position, minPlayerClear);
        if (currentTarget != null)
        {
            float minEnemyClear = EstimateShipRadius(currentTarget) + 1.35f;
            nextPos = PushOutsideRadius(nextPos, currentTarget.position, minEnemyClear);
        }
        transform.position = nextPos;
    }

    private static float EstimateShipRadius(Transform shipTf)
    {
        if (shipTf == null) return 1.0f;
        CircleCollider2D cc = shipTf.GetComponent<CircleCollider2D>();
        if (cc != null)
            return Mathf.Max(0.8f, cc.radius * Mathf.Max(shipTf.localScale.x, shipTf.localScale.y));
        SpriteRenderer sr = shipTf.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
            return Mathf.Max(0.8f, Mathf.Max(sr.bounds.extents.x, sr.bounds.extents.y));
        return 1.2f;
    }

    private static Vector3 PushOutsideRadius(Vector3 pos, Vector3 center, float minRadius)
    {
        Vector2 diff = new Vector2(pos.x - center.x, pos.y - center.y);
        float d = diff.magnitude;
        if (d < minRadius)
        {
            Vector2 dir = d > 0.01f ? diff / d : Vector2.right;
            return new Vector3(center.x + dir.x * minRadius, center.y + dir.y * minRadius, pos.z);
        }
        return pos;
    }

    private void ApplyPseudo3DVisuals()
    {
        if (!pseudoScaleCaptured)
        {
            pseudoBaseScale = transform.localScale;
            pseudoScaleCaptured = true;
            SpriteRenderer[] allSr = GetComponentsInChildren<SpriteRenderer>(true);
            List<SpriteRenderer> bodySr = new List<SpriteRenderer>(allSr.Length);
            for (int i = 0; i < allSr.Length; i++)
            {
                SpriteRenderer sr = allSr[i];
                if (sr == null) continue;
                if (hpBarRoot != null && sr.transform.IsChildOf(hpBarRoot)) continue;
                if (dropShadowRoot != null && sr.transform.IsChildOf(dropShadowRoot)) continue;
                bodySr.Add(sr);
            }
            pseudoRenderers = bodySr.ToArray();
            pseudoBaseSortingOrders = new int[pseudoRenderers.Length];
            pseudoBaseColors = new Color[pseudoRenderers.Length];
            for (int i = 0; i < pseudoRenderers.Length; i++)
            {
                pseudoBaseSortingOrders[i] = pseudoRenderers[i].sortingOrder;
                pseudoBaseColors[i] = pseudoRenderers[i].color;
            }
        }

        // 3 чётких этажа высоты: нижний (-1) ~0.74x, средний (0) 1.0x, верхний (+1) ~1.30x
        float h01 = (pseudoHeight + 1f) * 0.5f;
        float scaleMul = Mathf.Lerp(0.74f, 1.30f, h01);
        transform.localScale = pseudoBaseScale * scaleMul;

        if (pseudoRenderers != null)
        {
            // Чёткое разделение слоёв между этажами + микросдвиг по orbitIndex, чтобы дроны на одном этаже не мерцали
            int orderDelta = pseudoHeight >= 0.25f ? (16 + (orbitIndex % 4)) : (pseudoHeight <= -0.25f ? (-38 + (orbitIndex % 4)) : (orbitIndex % 3));
            float tintMul = Mathf.Lerp(0.76f, 1.12f, h01);
            for (int i = 0; i < pseudoRenderers.Length; i++)
            {
                SpriteRenderer sr = pseudoRenderers[i];
                if (sr == null) continue;
                sr.sortingOrder = Mathf.Max(0, pseudoBaseSortingOrders[i] + orderDelta);
                Color bc = pseudoBaseColors[i];
                sr.color = new Color(Mathf.Min(1f, bc.r * tintMul), Mathf.Min(1f, bc.g * tintMul), Mathf.Min(1f, bc.b * tintMul), bc.a);
            }
        }
    }

    private void EnsureDropShadow()
    {
        if (dropShadowRoot != null) return;
        if (softShadowSprite == null)
        {
            const int sz = 64;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r2 = dx * dx + dy * dy;
                float a = r2 < 1f ? Mathf.Pow(1f - r2, 1.8f) : 0f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
            tex.Apply(false, true);
            softShadowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
            softShadowSprite.hideFlags = HideFlags.HideAndDontSave;
        }

        GameObject shadowGo = new GameObject("DroneDropShadow");
        shadowGo.transform.SetParent(transform, false);
        dropShadowRoot = shadowGo.transform;
        dropShadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
        dropShadowRenderer.sprite = softShadowSprite;
        dropShadowRenderer.color = new Color(0f, 0.02f, 0.05f, 0f);
        dropShadowRenderer.sortingOrder = 10;
    }

    private void UpdateDropShadowVisual()
    {
        if (dropShadowRoot == null || dropShadowRenderer == null) return;
        bool show = !isDead && !recallingToHangar && pseudoHeight > -0.15f;
        dropShadowRenderer.enabled = show;
        if (!show) return;

        float above01 = Mathf.Clamp01((pseudoHeight + 0.15f) / 1.15f);
        // Тень всегда смещена вниз-вправо в мировых координатах (без вращения вместе с дроном!)
        float offsetMag = Mathf.Lerp(0.10f, 0.36f, above01);
        dropShadowRoot.position = transform.position + new Vector3(offsetMag * 0.72f, -offsetMag, 0f);
        dropShadowRoot.rotation = Quaternion.identity;
        float shadowScale = Mathf.Lerp(0.58f, 0.96f, above01);
        // Компенсируем масштаб родительского дрона, чтобы тень оставалась стабильного размера
        float parentScale = Mathf.Max(0.25f, transform.localScale.x);
        dropShadowRoot.localScale = new Vector3((shadowScale * 1.15f) / parentScale, (shadowScale * 0.92f) / parentScale, 1f);
        float alpha = Mathf.Lerp(0.08f, 0.44f, above01);
        dropShadowRenderer.color = new Color(0f, 0.02f, 0.06f, alpha);
        dropShadowRenderer.sortingOrder = pseudoHeight >= 0.25f ? 14 : 6;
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
            float calmTurn = Mathf.Min(rotationSpeed, 240f);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, desired, calmTurn * Time.deltaTime);
        }
    }

    private void UpdateCombat(float deltaTime)
    {
        if (isDead) return;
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
        if (isDead) return;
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
            Amount = Mathf.Max(1f, data.damage * GetPlayerLevelScale(0.12f) * HomeSectorUpgradeService.GetDroneDamageMultiplier()),
            SourceFaction = CombatFaction.Player,
            Source = gameObject,
            WeaponData = data,
            HitPoint = target.position,
            Direction = dir
        };
        damageable.TakeDamage(info);
        SpawnHitscanTracer(origin, target.position);
    }

    private void SpawnHitscanTracer(Vector3 start, Vector3 end)
    {
        start.z = 0f;
        end.z = 0f;
        GameObject tracerGo = new GameObject("DroneTracer");
        LineRenderer lr = tracerGo.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        lr.useWorldSpace = true;
        lr.startWidth = 0.08f;
        lr.endWidth = 0.04f;
        lr.sortingOrder = 15;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = new Color(0.75f, 0.96f, 1f, 0.95f);
        lr.endColor = new Color(0.25f, 0.85f, 1f, 0.6f);
        Destroy(tracerGo, 0.12f);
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

        SpriteRenderer[] renderers = projectileObject.GetComponentsInChildren<SpriteRenderer>(true);
        for (int r = 0; r < renderers.Length; r++)
        {
            if (renderers[r] == null) continue;
            renderers[r].enabled = true;
            renderers[r].sortingOrder = 14;
            Color c = renderers[r].color;
            if (c.a < 0.2f) { c.a = 1f; renderers[r].color = c; }
        }
        TrailRenderer[] trails = projectileObject.GetComponentsInChildren<TrailRenderer>(true);
        for (int t = 0; t < trails.Length; t++)
        {
            if (trails[t] != null) trails[t].sortingOrder = 13;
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

    private float nextHostileScanTime;
    private Transform cachedHostileTarget;
    private TargetingController cachedTargetingController;

    private Transform FindNearestHostileTarget()
    {
        if (cachedHostileTarget != null && (!cachedHostileTarget.gameObject.activeInHierarchy))
        {
            cachedHostileTarget = null;
        }
        if (cachedHostileTarget != null && Time.unscaledTime < nextHostileScanTime)
        {
            return cachedHostileTarget;
        }
        if (Time.unscaledTime < nextHostileScanTime)
        {
            return null;
        }
        // Throttle full-scene TeamMember scan to ~4 Hz (staggered per drone) instead of every frame!
        nextHostileScanTime = Time.unscaledTime + 0.25f + (orbitIndex & 3) * 0.04f;

        TeamMember[] members = FindObjectsByType<TeamMember>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Vector2 origin = transform.position;
        float maxRange = Mathf.Max(14f, ResolveMaxWeaponRange() * 1.6f);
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

        // Общее обнаружение с игроком: если рядом нет отдельного врага, подхватываем цель игрока
        if (best == null && playerTransform != null)
        {
            if (cachedTargetingController == null) cachedTargetingController = FindAnyObjectByType<TargetingController>();
            if (cachedTargetingController != null && cachedTargetingController.TryGetCurrentTargetTransform(out Transform sharedTarget) && sharedTarget != null)
            {
                TeamMember tm = sharedTarget.GetComponentInParent<TeamMember>();
                if (tm != null && tm.Faction == CombatFaction.Enemy &&
                    ((Vector2)sharedTarget.position - (Vector2)playerTransform.position).sqrMagnitude <= 18f * 18f)
                {
                    best = sharedTarget;
                }
            }
        }

        cachedHostileTarget = best;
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
        float total = Mathf.Max(10f, maxDurability) * GetPlayerLevelScale(0.15f) * HomeSectorUpgradeService.GetDroneDurabilityMultiplier();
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
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(gameObject, VolumetricSpritePreset.Ship);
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
            visualRenderer = GetComponent<SpriteRenderer>();
            if (visualRenderer == null)
            {
                visualRenderer = GetComponentInChildren<SpriteRenderer>(true);
            }
        }

        if (visualRenderer != null)
        {
            visualRenderer.enabled = active;
        }

        // Disable thruster object & ALL child flame/spark renderers when docked in hangar
        if (thrusterEffect == null)
        {
            thrusterEffect = GetComponent<ShipThrusterEffect>();
        }
        if (thrusterEffect != null)
        {
            if (!active) thrusterEffect.SetIntensity(0f);
            thrusterEffect.enabled = active;
        }

        Transform thrusterRoot = transform.Find("Thruster");
        if (thrusterRoot != null)
        {
            thrusterRoot.gameObject.SetActive(active);
        }

        SpriteRenderer[] allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < allRenderers.Length; i++)
        {
            SpriteRenderer sr = allRenderers[i];
            if (sr == null) continue;
            if (hpBarRoot != null && sr.transform.IsChildOf(hpBarRoot)) continue;
            sr.enabled = active;
        }

        ParticleSystem[] allParticles = GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < allParticles.Length; i++)
        {
            ParticleSystem ps = allParticles[i];
            if (ps == null) continue;
            if (active) ps.Play(true);
            else ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (hpBarRoot != null)
        {
            hpBarRoot.gameObject.SetActive(active);
        }
        if (dropShadowRoot != null)
        {
            dropShadowRoot.gameObject.SetActive(active);
        }
    }

    private void SyncLevelScalingIfNeeded()
    {
        SpaceCombatSceneController ctrl = FindAnyObjectByType<SpaceCombatSceneController>();
        SpaceFrontier.Player.PlayerShip ship = ctrl != null ? ctrl.GetPlayerShipForExternalSystems() : null;
        int level = ship != null ? Mathf.Max(1, ship.Level) : 1;
        if (level == lastScaledPlayerLevel) return;

        lastScaledPlayerLevel = level;
        float total = Mathf.Max(10f, maxDurability) * GetPlayerLevelScale(0.15f) * HomeSectorUpgradeService.GetDroneDurabilityMultiplier();
        float oldMax = Mathf.Max(1f, durability.MaxShield + durability.MaxArmor + durability.MaxHull);
        float ratio = Mathf.Clamp01((durability.Shield + durability.Armor + durability.Hull) / oldMax);
        durability.MaxShield = total * 0.4f;
        durability.MaxArmor = total * 0.3f;
        durability.MaxHull = total * 0.3f;
        durability.Shield = durability.MaxShield * ratio;
        durability.Armor = durability.MaxArmor * ratio;
        durability.Hull = durability.MaxHull * ratio;
    }

    private float GetPlayerLevelScale(float perLevelBonus)
    {
        SpaceCombatSceneController ctrl = FindFirstObjectByType<SpaceCombatSceneController>();
        SpaceFrontier.Player.PlayerShip ship = ctrl != null ? ctrl.GetPlayerShipForExternalSystems() : null;
        int level = ship != null ? Mathf.Max(1, ship.Level) : 1;
        return 1f + (level - 1) * perLevelBonus;
    }

    private void EnsureHpBar()
    {
        if (hpBarRoot != null)
        {
            return;
        }

        if (whitePixelSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        GameObject rootGo = new GameObject("DroneHpBar");
        rootGo.transform.SetParent(transform, false);
        rootGo.transform.position = transform.position + new Vector3(0f, 0.55f, 0f);
        hpBarRoot = rootGo.transform;

        GameObject bgGo = new GameObject("Bg");
        bgGo.transform.SetParent(hpBarRoot, false);
        bgGo.transform.localScale = new Vector3(0.76f, 0.1f, 1f);
        SpriteRenderer bgSr = bgGo.AddComponent<SpriteRenderer>();
        bgSr.sprite = whitePixelSprite;
        bgSr.color = new Color(0.05f, 0.08f, 0.12f, 0.85f);
        bgSr.sortingOrder = 25;

        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(hpBarRoot, false);
        fillGo.transform.localScale = new Vector3(0.72f, 0.06f, 1f);
        hpBarFill = fillGo.AddComponent<SpriteRenderer>();
        hpBarFill.sprite = whitePixelSprite;
        hpBarFill.color = new Color(0.25f, 0.9f, 0.55f, 0.95f);
        hpBarFill.sortingOrder = 26;
    }

    private void UpdateHpBar()
    {
        if (hpBarFill == null)
        {
            return;
        }

        float maxTotal = Mathf.Max(1f, durability.MaxShield + durability.MaxArmor + durability.MaxHull);
        float curTotal = Mathf.Clamp(durability.Shield + durability.Armor + durability.Hull, 0f, maxTotal);
        float ratio = curTotal / maxTotal;
        hpBarFill.transform.localScale = new Vector3(0.72f * ratio, 0.06f, 1f);
        hpBarFill.transform.localPosition = new Vector3(-0.36f * (1f - ratio), 0f, 0f);
        hpBarFill.color = ratio > 0.5f
            ? new Color(0.25f, 0.9f, 0.55f, 0.95f)
            : (ratio > 0.25f ? new Color(0.95f, 0.75f, 0.2f, 0.95f) : new Color(0.95f, 0.3f, 0.25f, 0.95f));
    }

    private void EnsureOrbitRibbonTrail()
    {
        bool lowEnd = GameSettingsService.IsLowEndGraphics;
        if (orbitRibbonTrail != null)
        {
            orbitRibbonTrail.enabled = !lowEnd && !isDead && !recallingToHangar;
            return;
        }
        if (lowEnd) return;

        GameObject trailGo = new GameObject("OrbitRibbonTrail");
        trailGo.transform.SetParent(transform, false);
        orbitRibbonTrail = trailGo.AddComponent<TrailRenderer>();
        orbitRibbonTrail.time = 0.44f;
        orbitRibbonTrail.minVertexDistance = 0.14f;
        orbitRibbonTrail.startWidth = 0.052f;
        orbitRibbonTrail.endWidth = 0f;
        orbitRibbonTrail.numCornerVertices = 2;
        orbitRibbonTrail.numCapVertices = 2;
        orbitRibbonTrail.sortingOrder = 10;
        orbitRibbonTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        orbitRibbonTrail.receiveShadows = false;
        orbitRibbonTrail.autodestruct = false;

        if (sharedRibbonMaterial == null)
        {
            Shader sh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            sharedRibbonMaterial = new Material(sh) { name = "DroneOrbitRibbon_Shared", hideFlags = HideFlags.HideAndDontSave };
        }
        orbitRibbonTrail.sharedMaterial = sharedRibbonMaterial;

        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.76f, 0.94f, 1f), 0f),
                new GradientColorKey(new Color(0.28f, 0.72f, 1f), 0.45f),
                new GradientColorKey(new Color(0.14f, 0.40f, 0.85f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.62f, 0f),
                new GradientAlphaKey(0.28f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        orbitRibbonTrail.colorGradient = g;
    }
}
