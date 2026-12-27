using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ProjectileBehaviour : MonoBehaviour
{
    private const string WeaponDebugPrefix = "[WeaponDebug]";
    private const bool EnableWeaponDebugLogs = false;
    private const string RuntimeTrailName = "ProjectileTrailInstance";
    private Rigidbody2D body;
    private Collider2D projectileCollider;
    private SpriteRenderer missileRenderer;
    private SpacePointLight2D projectileLight;
    private Sprite missileBaseSprite;
    private Color missileBaseColor = Color.white;
    private bool hasMissileBaseColor;
    private static Sprite enemyMissileSprite;
    private static Sprite empBoltSprite;
    private bool isEmpBolt;
    private IPoolService poolService;
    private GameObject prefabKey;
    private GameObject ownerObject;
    private CombatFaction ownerFaction;
    private WeaponDataSO weaponData;
    private Vector2 direction;
    private float damage;
    private float speed;
    private float maxDistance;
    private float maxLifetime;
    private float lifeTimer;
    private float traveledDistance;
    private Vector2 previousPosition;
    private bool activeProjectile;
    private bool isMissile;
    private float missileTurnSpeed;
    private float missileSeekRadius;
    private float missileWobbleAmplitude;
    private float missileWobbleFrequency;
    private float missileSpeedCurrent;
    private float missileAcceleration;
    private float missileTimer;
    private float missileLaunchSpeedMultiplier;
    private float missileLaunchDuration;
    private float missileAimPauseDuration;
    private float missileAimPauseSpeedMultiplier;
    private float missileBoostSpeedMultiplier;
    private float missileBoostAcceleration;
    private float missileExplosionRadius;
    private float missileExplosionEdgeDamageMultiplier;
    private Vector2 missileTargetLocalOffset;
    private int remainingPierce;
    private int remainingRicochet;
    private readonly System.Collections.Generic.HashSet<Collider2D> hitColliders = new System.Collections.Generic.HashSet<Collider2D>();

    public void SetPierceAndRicochet(int pierce, int ricochet)
    {
        remainingPierce = Mathf.Max(0, pierce);
        remainingRicochet = Mathf.Max(0, ricochet);
        hitColliders.Clear();
    }
    private Vector2 preferredTargetPoint;
    private Transform missileTarget;
    private bool hasExplicitMissileTarget;
    private GameObject impactVfxPrefab;
    private float impactVfxLifetime;
    private float impactVfxScale = 1f;
    private GameObject projectileTrailPrefab;
    private float projectileTrailScale = 1f;
    private bool detachTrailOnDespawn = true;
    private float detachedTrailLifetime = 0.4f;
    private Transform runtimeTrailInstance;
    private readonly List<Collider2D> ignoredOwnerColliders = new List<Collider2D>();
    private readonly List<Collider2D> projectileColliders = new List<Collider2D>();

    // Explicit missile targets are supplied by the combat service for player-fired projectiles.
    internal void Initialize(
        IPoolService runtimePoolService,
        GameObject sourcePrefab,
        GameObject sourceOwner,
        CombatFaction sourceFaction,
        WeaponDataSO sourceWeaponData,
        Vector2 startDirection,
        Vector2 preferredTargetPoint,
        float projectileDamage,
        float projectileSpeed,
        float projectileMaxDistance,
        float projectileLifetime,
        GameObject sourceImpactVfxPrefab,
        float sourceImpactVfxLifetime,
        float sourceImpactVfxScale,
        GameObject sourceProjectileTrailPrefab,
        float sourceProjectileTrailScale,
        bool sourceDetachTrailOnDespawn,
        float sourceDetachedTrailLifetime,
        float sourceMissileExplosionRadiusBonus = 0f,
        Transform preferredTargetTransform = null)
    {
        poolService = runtimePoolService;
        prefabKey = sourcePrefab;
        ownerObject = sourceOwner;
        ownerFaction = sourceFaction;
        weaponData = sourceWeaponData;
        direction = startDirection.sqrMagnitude > 0.0001f ? startDirection.normalized : Vector2.up;
        damage = Mathf.Max(0f, projectileDamage);
        speed = Mathf.Max(0.01f, projectileSpeed * 0.80f);
        maxDistance = Mathf.Max(0f, projectileMaxDistance);
        maxLifetime = Mathf.Max(0f, projectileLifetime);
        impactVfxPrefab = sourceImpactVfxPrefab;
        impactVfxLifetime = Mathf.Max(0f, sourceImpactVfxLifetime);
        impactVfxScale = Mathf.Max(0.01f, sourceImpactVfxScale);
        projectileTrailPrefab = sourceProjectileTrailPrefab;
        projectileTrailScale = Mathf.Max(0.01f, sourceProjectileTrailScale);
        detachTrailOnDespawn = sourceDetachTrailOnDespawn;
        detachedTrailLifetime = Mathf.Max(0f, sourceDetachedTrailLifetime);
        lifeTimer = 0f;
        traveledDistance = 0f;
        // Pooled projectiles must not remember colliders hit during their previous flight.
        // Otherwise a reused missile can be ignored at a shield and remain stuck on its surface.
        hitColliders.Clear();
        remainingPierce = 0;
        remainingRicochet = 0;
        previousPosition = transform.position;
        activeProjectile = true;
        missileTimer = 0f;
        missileTarget = preferredTargetTransform;
        hasExplicitMissileTarget = missileTarget != null;
        this.preferredTargetPoint = preferredTargetPoint;
        missileTargetLocalOffset = missileTarget != null
            ? (Vector2)missileTarget.InverseTransformPoint(preferredTargetPoint)
            : Vector2.zero;

        EnsurePhysicsComponents();
        // Pool reparenting can leave a kinematic Rigidbody at its previous world position
        // until the next physics sync. Start the sweep from the actual launch transform.
        body.position = transform.position;
        body.rotation = transform.eulerAngles.z;
        CleanupProjectileTrail(false);
        ConfigureOwnerCollisionIgnores();
        AttachProjectileTrail();

        isMissile = weaponData != null && weaponData.fireMode == FireMode.Missile;
        missileTurnSpeed = weaponData != null ? Mathf.Max(1f, weaponData.missileTurnSpeed) : 180f;
        missileSeekRadius = weaponData != null ? Mathf.Max(0.1f, weaponData.missileSeekRadius) : 12f;
        missileWobbleAmplitude = weaponData != null ? Mathf.Max(0f, weaponData.missileWobbleAmplitude) : 0f;
        missileWobbleFrequency = weaponData != null ? Mathf.Max(0f, weaponData.missileWobbleFrequency) : 0f;
        missileAcceleration = weaponData != null ? Mathf.Max(0f, weaponData.missileAcceleration) : 0f;
        missileLaunchSpeedMultiplier = weaponData != null ? Mathf.Max(0.01f, weaponData.missileLaunchSpeedMultiplier) : 0.35f;
        missileLaunchDuration = weaponData != null ? Mathf.Max(0f, weaponData.missileLaunchDuration) : 0.2f;
        missileAimPauseDuration = weaponData != null ? Mathf.Max(0f, weaponData.missileAimPauseDuration) : 0.12f;
        missileAimPauseSpeedMultiplier = weaponData != null ? Mathf.Max(0f, weaponData.missileAimPauseSpeedMultiplier) : 0.05f;
        missileBoostSpeedMultiplier = weaponData != null ? Mathf.Max(0.1f, weaponData.missileBoostSpeedMultiplier) : 2.8f;
        missileBoostAcceleration = weaponData != null ? Mathf.Max(0f, weaponData.missileBoostAcceleration) : 42f;
        missileExplosionRadius = weaponData != null
            ? Mathf.Max(0f, weaponData.missileExplosionRadius + Mathf.Max(0f, sourceMissileExplosionRadiusBonus))
            : 0f;
        missileExplosionEdgeDamageMultiplier = weaponData != null ? Mathf.Clamp01(weaponData.missileExplosionEdgeDamageMultiplier) : 0.5f;
        missileSpeedCurrent = isMissile ? speed * missileLaunchSpeedMultiplier : speed;
        if (isMissile && !hasExplicitMissileTarget)
        {
            AcquireMissileTarget();
        }

        ApplyFactionMissileTint();

        // Replace plain plasma/yellow orb with a crisp electrified cyan-violet EMP energy bolt!
        isEmpBolt = weaponData != null && weaponData.name.IndexOf("Emp", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (isEmpBolt)
        {
            CacheMissileRenderer();
            if (missileRenderer != null)
            {
                missileRenderer.sprite = GetEmpBoltSprite();
                missileRenderer.color = new Color(0.55f, 0.96f, 1f, 1f);
                missileRenderer.sortingOrder = 15;
            }
            transform.localScale = Vector3.one * Mathf.Max(0.45f, transform.localScale.x * 1.15f);
            TrailRenderer tr = GetComponent<TrailRenderer>();
            if (tr != null)
            {
                tr.startColor = new Color(0.42f, 0.96f, 1f, 0.9f);
                tr.endColor = new Color(0.48f, 0.25f, 1f, 0f);
                tr.sortingOrder = 13;
            }
        }
        else if (hasMissileBaseColor && missileRenderer != null && !isMissile)
        {
            missileRenderer.sprite = missileBaseSprite;
            missileRenderer.color = missileBaseColor;
        }

        float visualOffset = GetVisualRotationOffset();
        transform.rotation = Quaternion.FromToRotation(Vector3.up, direction) * Quaternion.Euler(0f, 0f, visualOffset);
        MoveProjectile(direction * speed, 0f);
        string wn = weaponData != null ? (weaponData.name ?? string.Empty) : string.Empty;
        // Attach live dynamic light only to bright ordnance (EMP/missile/plasma/green) to keep ActiveLights lean in hordes;
        // standard tiny pellets still flash on muzzle & impact!
        bool hasBrightOrdnanceLight = isEmpBolt || isMissile ||
            wn.IndexOf("Plasma", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            wn.IndexOf("Plazma", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            wn.IndexOf("Green", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (!hasBrightOrdnanceLight)
        {
            if (projectileLight != null) projectileLight.enabled = false;
        }
        else
        {
            Color projLightCol;
            float projLightInt;
            float projLightRad;
            if (isEmpBolt)
            {
                projLightCol = new Color(0.46f, 0.62f, 1.0f, 1f);
                projLightInt = 1.35f;
                projLightRad = 5.8f;
            }
            else if (isMissile)
            {
                projLightCol = new Color(1.0f, 0.56f, 0.16f, 1f);
                projLightInt = 1.30f;
                projLightRad = 5.6f;
            }
            else if (wn.IndexOf("Plasma", System.StringComparison.OrdinalIgnoreCase) >= 0 || wn.IndexOf("Plazma", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                projLightCol = new Color(0.18f, 0.88f, 1.0f, 1f);
                projLightInt = 1.35f;
                projLightRad = 5.4f;
            }
            else
            {
                projLightCol = new Color(0.28f, 1.0f, 0.45f, 1f);
                projLightInt = 1.08f;
                projLightRad = 4.8f;
            }
            if (projectileLight == null) projectileLight = SpacePointLight2D.Attach(gameObject, projLightCol, projLightInt, projLightRad);
            else
            {
                projectileLight.color = projLightCol;
                projectileLight.intensity = projLightInt;
                projectileLight.radius = projLightRad;
                projectileLight.enabled = true;
            }
            if (projectileLight != null)
            {
                projectileLight.pulseSpeed = isEmpBolt ? 24f : (isMissile ? 19f : 14f);
                projectileLight.pulseAmount = isEmpBolt ? 0.42f : (isMissile ? 0.30f : 0.20f);
                projectileLight.pulsePhase = (GetInstanceID() & 1023) * 0.13f;
            }
        }
        if (EnableWeaponDebugLogs)
        {
            Debug.Log(
                $"{WeaponDebugPrefix} Projectile init: projectile={name} owner={(ownerObject != null ? ownerObject.name : "None")} team={ownerFaction} damage={damage:0.##}");
        }
    }

    public void ForceDespawn()
    {
        if (!activeProjectile)
        {
            return;
        }

        Despawn();
    }

    private void Awake()
    {
        EnsurePhysicsComponents();
        CacheMissileRenderer();
    }

    private void CacheMissileRenderer()
    {
        if (missileRenderer != null)
        {
            return;
        }

        missileRenderer = GetComponent<SpriteRenderer>();
        if (missileRenderer != null && !hasMissileBaseColor)
        {
            missileBaseSprite = missileRenderer.sprite;
            missileBaseColor = missileRenderer.color;
            hasMissileBaseColor = true;
        }
    }

    private void ApplyFactionMissileTint()
    {
        if (!isMissile)
        {
            return;
        }

        CacheMissileRenderer();
        if (missileRenderer != null && hasMissileBaseColor)
        {
            if (ownerFaction == CombatFaction.Enemy)
            {
                missileRenderer.sprite = GetEnemyMissileSprite();
                missileRenderer.color = Color.Lerp(missileBaseColor, new Color(1f, 0.68f, 0.36f, missileBaseColor.a), 0.28f);
            }
            else
            {
                missileRenderer.sprite = missileBaseSprite;
                missileRenderer.color = missileBaseColor;
            }
        }

        if (runtimeTrailInstance != null)
        {
            MissileSpriteSmokeTrail[] smokeTrails = runtimeTrailInstance.GetComponentsInChildren<MissileSpriteSmokeTrail>(true);
            for (int i = 0; i < smokeTrails.Length; i++)
            {
                if (smokeTrails[i] != null)
                {
                    smokeTrails[i].SetFactionTint(ownerFaction);
                }
            }
        }
    }

    private static Sprite GetEnemyMissileSprite()
    {
        if (enemyMissileSprite != null)
        {
            return enemyMissileSprite;
        }

        const int width = 20;
        const int height = 36;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int centerDistance = Mathf.Abs(x - width / 2);
                bool fuselage = y >= 7 && y <= 29 && centerDistance <= 3;
                bool nose = y > 29 && centerDistance <= Mathf.Max(0, (height - y) / 2);
                bool leftFin = y >= 5 && y <= 12 && x >= 2 && x <= 8 - (y - 5) / 2;
                bool rightFin = y >= 5 && y <= 12 && x >= 11 + (y - 5) / 2 && x <= 17;
                bool exhaust = y <= 6 && centerDistance <= 1;
                if (fuselage || nose || leftFin || rightFin || exhaust)
                {
                    pixels[y * width + x] = Color.white;
                }
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        enemyMissileSprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 32f);
        enemyMissileSprite.name = "EnemyMissile_Finned_Runtime";
        return enemyMissileSprite;
    }

    private static Sprite GetEmpBoltSprite()
    {
        if (empBoltSprite != null) return empBoltSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float dx = (x - half) / half;
            float dy = (y - half) / half;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx);
            // Bright core + electric ring + 4 crackling lightning prongs
            float core = Mathf.Exp(-r * r * 14f);
            float ring = Mathf.Exp(-Mathf.Pow((r - 0.58f) / 0.11f, 2f)) * (0.65f + 0.35f * Mathf.Sin(ang * 6f));
            float arc = (r > 0.22f && r < 0.88f) ? Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 4f + r * 7f)), 10f) * (1f - r) : 0f;
            float a = Mathf.Clamp01(core + ring * 0.9f + arc * 0.95f);
            Color col = Color.Lerp(new Color(0.28f, 0.72f, 1f, 1f), Color.white, Mathf.Clamp01(core * 1.15f + arc * 0.5f));
            col.a = a;
            tex.SetPixel(x, y, col);
        }
        tex.Apply(false, true);
        empBoltSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        empBoltSprite.hideFlags = HideFlags.HideAndDontSave;
        return empBoltSprite;
    }

    private void OnEnable()
    {
        previousPosition = transform.position;
    }

    private void OnDisable()
    {
        RestoreOwnerCollisionIgnores();
        CleanupProjectileTrail(false);
    }

    private void FixedUpdate()
    {
        if (!activeProjectile)
        {
            return;
        }

        Vector2 stepStart = body != null ? body.position : transform.position;
        if (isMissile)
        {
            UpdateMissileMotion(Time.fixedDeltaTime);
        }
        else
        {
            MoveProjectile(direction * speed, Time.fixedDeltaTime);
        }

        Vector2 currentPosition = body != null
            ? stepStart + direction * (isMissile ? missileSpeedCurrent : speed) * Time.fixedDeltaTime
            : (Vector2)transform.position;
        // Kinematic trigger colliders can skip thin ship/shield colliders at high
        // speed. Sweep every projectile's actual fixed-step path, not missiles only.
        if (isEmpBolt && missileRenderer != null)
        {
            float flicker = 0.85f + 0.30f * Mathf.Sin(Time.time * 42f + GetInstanceID());
            missileRenderer.color = Color.Lerp(new Color(0.32f, 0.94f, 1f, 1f), new Color(0.76f, 0.52f, 1f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.time * 28f));
            transform.Rotate(0f, 0f, 540f * Time.fixedDeltaTime);
            float baseSz = Mathf.Clamp(weaponData != null ? weaponData.projectileVisualScale * 1.15f : 0.72f, 0.55f, 1.05f);
            transform.localScale = new Vector3(baseSz * flicker, baseSz * flicker, 1f);
        }
        if (CheckSweptProjectileImpact(stepStart, currentPosition))
        {
            return;
        }

        lifeTimer += Time.fixedDeltaTime;
        traveledDistance += Vector2.Distance(previousPosition, currentPosition);
        previousPosition = currentPosition;

        if (maxLifetime > 0f && lifeTimer >= maxLifetime)
        {
            if (isMissile)
            {
                TriggerProximityOrExpiryMissileDetonation(currentPosition);
                return;
            }

            Despawn();
            return;
        }

        if (maxDistance > 0f && traveledDistance >= maxDistance)
        {
            if (isMissile)
            {
                TriggerProximityOrExpiryMissileDetonation(currentPosition);
                return;
            }

            Despawn();
        }
    }

    private static readonly RaycastHit2D[] ProjectileSweepBuffer = new RaycastHit2D[16];

    private bool CheckSweptProjectileImpact(Vector2 startPos, Vector2 endPos)
    {
        if (!activeProjectile)
        {
            return false;
        }

        Vector2 delta = endPos - startPos;
        float distance = delta.magnitude;
        Vector2 sweepDir = distance > 0.0001f ? delta / distance : direction;
        const float sweepRadius = 0.26f;

        int hitCount = Physics2D.CircleCastNonAlloc(startPos, sweepRadius, sweepDir, ProjectileSweepBuffer, distance);
        if (hitCount <= 0)
        {
            return false;
        }

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = ProjectileSweepBuffer[i].collider;
            if (col == null || IsOwnerCollider(col))
            {
                continue;
            }

            TeamMember tm = ResolveTeamMember(col);
            if (tm == null || (ownerFaction != CombatFaction.Neutral && tm.Faction == ownerFaction))
            {
                continue;
            }

            if (ResolveDamageable(col) == null)
            {
                continue;
            }

            transform.position = new Vector3(ProjectileSweepBuffer[i].point.x, ProjectileSweepBuffer[i].point.y, transform.position.z);
            TryApplyHit(col, ProjectileSweepBuffer[i].point);
            return !activeProjectile;
        }

        return false;
    }

    private void TriggerProximityOrExpiryMissileDetonation(Vector2 center)
    {
        if (!activeProjectile)
        {
            return;
        }

        Collider2D[] nearby = Physics2D.OverlapCircleAll(center, Mathf.Max(0.45f, missileExplosionRadius * 0.45f));
        for (int i = 0; i < nearby.Length; i++)
        {
            Collider2D col = nearby[i];
            if (col == null || IsOwnerCollider(col)) continue;
            TeamMember tm = ResolveTeamMember(col);
            if (tm == null || (ownerFaction != CombatFaction.Neutral && tm.Faction == ownerFaction)) continue;
            if (ResolveDamageable(col) == null) continue;
            TryApplyHit(col);
            return;
        }

        if (missileExplosionRadius > 0f)
        {
            ApplyMissileSplashDamage(center, null, null);
        }
        SpawnMissileExplosionVfx(center);
        SpawnImpactVfx(center);
        Despawn();
    }

    private void UpdateMissileMotion(float deltaTime)
    {
        missileTimer += Mathf.Max(0f, deltaTime);
        if (missileTarget == null || !missileTarget.gameObject.activeInHierarchy)
        {
            AcquireMissileTarget();
        }

        Vector2 steerDirection = direction;
        if (missileTarget != null)
        {
            Vector2 targetPoint = missileTarget.TransformPoint(missileTargetLocalOffset);
            Vector2 toTarget = targetPoint - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                Vector2 desired = toTarget.normalized;
                float maxRadians = missileTurnSpeed * Mathf.Deg2Rad * Mathf.Max(0f, deltaTime);
                Vector3 rotated = Vector3.RotateTowards(direction, desired, maxRadians, 0f);
                steerDirection = new Vector2(rotated.x, rotated.y);
            }
        }
        else if ((preferredTargetPoint - (Vector2)transform.position).sqrMagnitude > 0.04f)
        {
            Vector2 toPreferred = (preferredTargetPoint - (Vector2)transform.position).normalized;
            float maxRadians = missileTurnSpeed * Mathf.Deg2Rad * Mathf.Max(0f, deltaTime);
            Vector3 rotated = Vector3.RotateTowards(direction, toPreferred, maxRadians, 0f);
            steerDirection = new Vector2(rotated.x, rotated.y);
        }

        if (missileWobbleAmplitude > 0f && missileWobbleFrequency > 0f)
        {
            Vector2 perpendicular = new Vector2(-steerDirection.y, steerDirection.x);
            float wobble = Mathf.Sin(missileTimer * missileWobbleFrequency) * missileWobbleAmplitude;
            steerDirection = (steerDirection + perpendicular * wobble).normalized;
        }

        direction = steerDirection.sqrMagnitude > 0.0001f ? steerDirection.normalized : direction;

        float phaseOneEnd = missileLaunchDuration;
        float phaseTwoEnd = phaseOneEnd + missileAimPauseDuration;
        float targetSpeed;
        float acceleration;

        if (missileTimer <= phaseOneEnd)
        {
            targetSpeed = speed * missileLaunchSpeedMultiplier;
            acceleration = Mathf.Max(0f, missileAcceleration);
        }
        else if (missileTimer <= phaseTwoEnd)
        {
            targetSpeed = speed * missileAimPauseSpeedMultiplier;
            acceleration = Mathf.Max(0f, missileBoostAcceleration);
        }
        else
        {
            targetSpeed = speed * missileBoostSpeedMultiplier;
            acceleration = Mathf.Max(0f, missileBoostAcceleration);
        }

        if (acceleration <= 0.0001f)
        {
            missileSpeedCurrent = targetSpeed;
        }
        else
        {
            missileSpeedCurrent = Mathf.MoveTowards(missileSpeedCurrent, targetSpeed, acceleration * deltaTime);
        }

        missileSpeedCurrent = Mathf.Max(0f, missileSpeedCurrent);

        MoveProjectile(direction * missileSpeedCurrent, deltaTime);

        float visualOffset = GetVisualRotationOffset();
        transform.rotation = Quaternion.FromToRotation(Vector3.up, direction) * Quaternion.Euler(0f, 0f, visualOffset);
    }

    private float GetVisualRotationOffset()
    {
        // The generated enemy missile sprite points up; player missile artwork keeps
        // using its authored WeaponDataSO offset.
        return isMissile && ownerFaction == CombatFaction.Enemy
            ? 0f
            : (weaponData != null ? weaponData.projectileRotationOffset : 0f);
    }

    private void AcquireMissileTarget()
    {
        TeamMember[] teamMembers = FindObjectsByType<TeamMember>();
        Transform best = null;
        float bestSqr = float.MaxValue;
        Vector2 current = transform.position;
        float maxSqr = missileSeekRadius * missileSeekRadius;

        for (int i = 0; i < teamMembers.Length; i++)
        {
            TeamMember team = teamMembers[i];
            if (team == null || team.gameObject == ownerObject)
            {
                continue;
            }

            if (ownerFaction != CombatFaction.Neutral && team.Faction == ownerFaction)
            {
                continue;
            }

            float sqr = ((Vector2)team.transform.position - current).sqrMagnitude;
            if (sqr > maxSqr || sqr >= bestSqr)
            {
                continue;
            }

            bestSqr = sqr;
            best = team.transform;
        }

        missileTarget = best;
        missileTargetLocalOffset = Vector2.zero;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!activeProjectile)
        {
            return;
        }

        TryApplyHit(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!activeProjectile)
        {
            return;
        }

        TryApplyHit(collision.collider);
    }

    private void TryApplyHit(Collider2D other)
    {
        if (other == null)
        {
            return;
        }

        TryApplyHit(other, other.ClosestPoint(transform.position));
    }

    private void TryApplyHit(Collider2D other, Vector2 hitPoint)
    {
        if (other == null)
        {
            return;
        }

        if (EnableWeaponDebugLogs)
        {
            Debug.Log($"{WeaponDebugPrefix} Projectile hit candidate: {other.name}");
        }

        if (IsOwnerCollider(other))
        {
            if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Projectile ignored {other.name}: owner collider.");
            return;
        }

        TeamMember targetTeamMember = ResolveTeamMember(other);
        if (targetTeamMember == null)
        {
            if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Projectile ignored {other.name}: no TeamMember.");
            return;
        }

        IDamageable damageable = ResolveDamageable(other);
        if (damageable == null)
        {
            if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Projectile ignored {other.name}: no IDamageable.");
            return;
        }

        if (ownerFaction != CombatFaction.Neutral && targetTeamMember.Faction == ownerFaction)
        {
            if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Projectile ignored {other.name}: same team {ownerFaction}.");
            return;
        }

        if (hitColliders.Contains(other))
        {
            return;
        }
        hitColliders.Add(other);

        DamageInfo info = new DamageInfo
        {
            Amount = damage,
            SourceFaction = ownerFaction,
            Source = ownerObject,
            WeaponData = weaponData,
            HitPoint = hitPoint,
            Direction = direction,
            HitShieldSurface = IsShieldCollider(other)
        };

        damageable.TakeDamage(info);
        if (isMissile)
        {
            if (missileExplosionRadius > 0f)
            {
                ApplyMissileSplashDamage(hitPoint, damageable, targetTeamMember);
            }
            SpawnMissileExplosionVfx(hitPoint);
        }
        SpawnImpactVfx(hitPoint);
        if (EnableWeaponDebugLogs)
        {
            Debug.Log($"{WeaponDebugPrefix} Projectile damage applied to {other.name}: {damage:0.##}");
        }
        if (remainingPierce > 0)
        {
            remainingPierce--;
            return;
        }

        if (!isMissile && remainingRicochet > 0 && TryRicochetToNearestTarget(hitPoint, other))
        {
            remainingRicochet--;
            return;
        }

        Despawn(!IsShieldCollider(other));
    }

    private bool TryRicochetToNearestTarget(Vector2 fromPoint, Collider2D excludeCollider)
    {
        Collider2D[] nearby = Physics2D.OverlapCircleAll(fromPoint, 8.5f);
        Collider2D best = null;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < nearby.Length; i++)
        {
            Collider2D c = nearby[i];
            if (c == null || c == excludeCollider || hitColliders.Contains(c)) continue;
            TeamMember tm = ResolveTeamMember(c);
            if (tm == null || (ownerFaction != CombatFaction.Neutral && tm.Faction == ownerFaction)) continue;
            if (ResolveDamageable(c) == null) continue;
            float sqr = ((Vector2)c.bounds.center - fromPoint).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = c;
            }
        }

        if (best == null) return false;
        Vector2 newDir = ((Vector2)best.bounds.center - fromPoint).normalized;
        if (newDir.sqrMagnitude > 0.001f)
        {
            direction = newDir;
            transform.up = direction;
        }
        return true;
    }

    private void ApplyMissileSplashDamage(Vector2 hitPoint, IDamageable directDamageable, TeamMember directTargetTeamMember)
    {
        Collider2D[] splashHits = Physics2D.OverlapCircleAll(hitPoint, missileExplosionRadius);
        if (splashHits == null || splashHits.Length == 0)
        {
            return;
        }

        Component directDamageableComponent = directDamageable as Component;
        GameObject directDamageableObject = directDamageableComponent != null ? directDamageableComponent.gameObject : null;
        GameObject directTargetObject = directTargetTeamMember != null ? directTargetTeamMember.gameObject : null;
        HashSet<GameObject> damagedObjects = new HashSet<GameObject>();

        for (int i = 0; i < splashHits.Length; i++)
        {
            Collider2D splashCollider = splashHits[i];
            if (splashCollider == null || IsOwnerCollider(splashCollider))
            {
                continue;
            }

            TeamMember splashTeamMember = ResolveTeamMember(splashCollider);
            if (splashTeamMember == null)
            {
                continue;
            }

            if (ownerFaction != CombatFaction.Neutral && splashTeamMember.Faction == ownerFaction)
            {
                continue;
            }

            IDamageable splashDamageable = ResolveDamageable(splashCollider);
            if (splashDamageable == null)
            {
                continue;
            }

            Component splashDamageableComponent = splashDamageable as Component;
            GameObject splashObject = splashDamageableComponent != null ? splashDamageableComponent.gameObject : splashCollider.gameObject;
            if (splashObject == null)
            {
                continue;
            }

            if (splashObject == directDamageableObject || splashObject == directTargetObject)
            {
                continue;
            }

            if (!damagedObjects.Add(splashObject))
            {
                continue;
            }

            Vector2 splashPoint = splashCollider.ClosestPoint(hitPoint);
            float distance = Vector2.Distance(hitPoint, splashPoint);
            float normalizedDistance = missileExplosionRadius > 0.0001f ? Mathf.Clamp01(distance / missileExplosionRadius) : 1f;
            float splashDamageMultiplier = Mathf.Lerp(1f, missileExplosionEdgeDamageMultiplier, normalizedDistance);
            float splashDamage = Mathf.Max(0f, damage * splashDamageMultiplier);
            if (splashDamage <= 0f)
            {
                continue;
            }

            DamageInfo splashInfo = new DamageInfo
            {
                Amount = splashDamage,
                SourceFaction = ownerFaction,
                Source = ownerObject,
                WeaponData = weaponData,
                HitPoint = hitPoint,
                Direction = direction
            };

            splashDamageable.TakeDamage(splashInfo);
            if (EnableWeaponDebugLogs)
            {
                Debug.Log($"{WeaponDebugPrefix} Missile splash damage applied to {splashCollider.name}: {splashDamage:0.##}");
            }
        }
    }

    private void SpawnImpactVfx(Vector2 hitPoint)
    {
        if (impactVfxPrefab == null)
        {
            return;
        }

        GameObject impactObject = Instantiate(impactVfxPrefab);
        if (impactObject == null)
        {
            return;
        }

        Transform impactTransform = impactObject.transform;
        impactTransform.position = new Vector3(hitPoint.x, hitPoint.y, 0f);
        impactTransform.rotation = Quaternion.FromToRotation(Vector3.up, direction);
        impactTransform.localScale = Vector3.one * impactVfxScale;

        Destroy(impactObject, Mathf.Max(0.01f, impactVfxLifetime));
    }

    private void SpawnMissileExplosionVfx(Vector2 hitPoint)
    {
        MissileExplosionVfx.Spawn(hitPoint, Mathf.Max(1.25f, missileExplosionRadius));
    }

    private static bool IsShieldCollider(Collider2D collider)
    {
        if (collider == null)
        {
            return false;
        }

        string objectName = collider.gameObject.name;
        return objectName.IndexOf("shield", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               objectName.IndexOf("aura", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void Despawn(bool allowTrailDetach = true)
    {
        activeProjectile = false;
        if (projectileLight != null)
        {
            SpacePointLight2D.Flash(transform.position, projectileLight.color, isMissile ? 1.85f : 1.18f, isMissile ? 7.2f : 4.6f, isMissile ? 0.20f : 0.11f);
            projectileLight.enabled = false;
        }
        CleanupProjectileTrail(allowTrailDetach);
        RestoreOwnerCollisionIgnores();
        MoveProjectile(Vector2.zero, 0f);

        if (poolService != null && prefabKey != null)
        {
            poolService.Return(prefabKey, gameObject);
            return;
        }

        Destroy(gameObject);
    }

private void AttachProjectileTrail()
{
    if (projectileTrailPrefab == null || !isActiveAndEnabled || gameObject == null)
    {
        return;
    }

    GameObject trailObject = Instantiate(projectileTrailPrefab, transform);
    if (trailObject == null)
    {
        return;
    }

    runtimeTrailInstance = trailObject.transform;
    runtimeTrailInstance.name = RuntimeTrailName;
    runtimeTrailInstance.localPosition = Vector3.zero;
    runtimeTrailInstance.localRotation = Quaternion.identity;
    runtimeTrailInstance.localScale = Vector3.one * projectileTrailScale;

    DisableTrailGameplayComponents(trailObject);
    RestartTrailVisuals(trailObject);
}

    private void CleanupProjectileTrail(bool allowDetach)
    {
        if (runtimeTrailInstance == null)
        {
            Transform existingTrail = transform.Find(RuntimeTrailName);
            if (existingTrail != null)
            {
                runtimeTrailInstance = existingTrail;
            }
        }

        if (runtimeTrailInstance == null)
        {
            return;
        }

        Transform trailTransform = runtimeTrailInstance;
        runtimeTrailInstance = null;

        if (allowDetach && detachTrailOnDespawn && detachedTrailLifetime > 0f)
        {
            // Sprite puffs are already world-space instances; avoid reparenting a trail during destruction.
            StopTrailEmission(trailTransform.gameObject, false);
            if (trailTransform.gameObject != null)
            {
                Destroy(trailTransform.gameObject, detachedTrailLifetime);
            }
            return;
        }

        StopTrailEmission(trailTransform.gameObject, true);
        Destroy(trailTransform.gameObject);
    }

    private static void DisableTrailGameplayComponents(GameObject trailObject)
    {
        Collider2D[] trailColliders = trailObject.GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < trailColliders.Length; i++)
        {
            if (trailColliders[i] != null)
            {
                trailColliders[i].enabled = false;
            }
        }

        Rigidbody2D[] trailBodies = trailObject.GetComponentsInChildren<Rigidbody2D>(true);
        for (int i = 0; i < trailBodies.Length; i++)
        {
            if (trailBodies[i] != null)
            {
                trailBodies[i].simulated = false;
            }
        }
    }

    private static void RestartTrailVisuals(GameObject trailObject)
    {
        ParticleSystem[] particleSystems = trailObject.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem particleSystem = particleSystems[i];
            if (particleSystem == null)
            {
                continue;
            }

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            emission.enabled = true;
            particleSystem.Clear(true);
            particleSystem.Play(true);
        }

        TrailRenderer[] trailRenderers = trailObject.GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trailRenderers.Length; i++)
        {
            TrailRenderer trailRenderer = trailRenderers[i];
            if (trailRenderer == null)
            {
                continue;
            }

            trailRenderer.enabled = true;
            trailRenderer.emitting = true;
            trailRenderer.Clear();
        }
    }

    private static void StopTrailEmission(GameObject trailObject, bool clearTrailRenderer)
    {
        if (trailObject == null)
        {
            return;
        }

        MissileSpriteSmokeTrail[] spriteSmokeTrails = trailObject.GetComponentsInChildren<MissileSpriteSmokeTrail>(true);
        for (int i = 0; i < spriteSmokeTrails.Length; i++)
        {
            if (spriteSmokeTrails[i] != null)
            {
                spriteSmokeTrails[i].StopEmission(clearTrailRenderer);
            }
        }

        ParticleSystem[] particleSystems = trailObject.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particleSystems.Length; i++)
        {
            ParticleSystem particleSystem = particleSystems[i];
            if (particleSystem == null)
            {
                continue;
            }

            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (clearTrailRenderer)
            {
                particleSystem.Clear(true);
            }
        }

        TrailRenderer[] trailRenderers = trailObject.GetComponentsInChildren<TrailRenderer>(true);
        for (int i = 0; i < trailRenderers.Length; i++)
        {
            TrailRenderer trailRenderer = trailRenderers[i];
            if (trailRenderer == null)
            {
                continue;
            }

            trailRenderer.emitting = false;
            if (clearTrailRenderer)
            {
                trailRenderer.Clear();
            }
        }
    }

    private void EnsurePhysicsComponents()
    {
        body = GetComponent<Rigidbody2D>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody2D>();
        }

        body.bodyType = RigidbodyType2D.Kinematic;
        body.useFullKinematicContacts = true;
        body.gravityScale = 0f;
        body.linearDamping = 0f;
        body.angularDamping = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        projectileCollider = GetComponent<Collider2D>();
        if (projectileCollider == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.08f;
            projectileCollider = circle;
        }

        projectileCollider.isTrigger = true;
    }

    private void MoveProjectile(Vector2 velocity, float deltaTime)
    {
        if (body == null)
        {
            if (deltaTime > 0f)
            {
                transform.position += (Vector3)(velocity * deltaTime);
            }
            return;
        }

        if (deltaTime <= 0f)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        body.MovePosition(body.position + velocity * deltaTime);
    }

    private void ConfigureOwnerCollisionIgnores()
    {
        RestoreOwnerCollisionIgnores();

        if (ownerObject == null)
        {
            return;
        }

        projectileColliders.Clear();
        GetComponentsInChildren(true, projectileColliders);
        if (projectileColliders.Count == 0)
        {
            return;
        }

        Collider2D[] ownerColliders = ownerObject.GetComponentsInChildren<Collider2D>(true);
        for (int ownerIndex = 0; ownerIndex < ownerColliders.Length; ownerIndex++)
        {
            Collider2D ownerCollider = ownerColliders[ownerIndex];
            if (ownerCollider == null)
            {
                continue;
            }

            for (int projectileIndex = 0; projectileIndex < projectileColliders.Count; projectileIndex++)
            {
                Collider2D currentProjectileCollider = projectileColliders[projectileIndex];
                if (currentProjectileCollider == null)
                {
                    continue;
                }

                Physics2D.IgnoreCollision(currentProjectileCollider, ownerCollider, true);
            }

            ignoredOwnerColliders.Add(ownerCollider);
        }
    }

    private void RestoreOwnerCollisionIgnores()
    {
        if (ignoredOwnerColliders.Count == 0 || projectileColliders.Count == 0)
        {
            ignoredOwnerColliders.Clear();
            return;
        }

        for (int ownerIndex = 0; ownerIndex < ignoredOwnerColliders.Count; ownerIndex++)
        {
            Collider2D ownerCollider = ignoredOwnerColliders[ownerIndex];
            if (ownerCollider == null)
            {
                continue;
            }

            for (int projectileIndex = 0; projectileIndex < projectileColliders.Count; projectileIndex++)
            {
                Collider2D currentProjectileCollider = projectileColliders[projectileIndex];
                if (currentProjectileCollider == null)
                {
                    continue;
                }

                Physics2D.IgnoreCollision(currentProjectileCollider, ownerCollider, false);
            }
        }

        ignoredOwnerColliders.Clear();
    }

    private bool IsOwnerCollider(Collider2D other)
    {
        if (ownerObject == null || other == null)
        {
            return false;
        }

        Transform ownerTransform = ownerObject.transform;
        return other.transform == ownerTransform || other.transform.IsChildOf(ownerTransform);
    }

    private static TeamMember ResolveTeamMember(Collider2D other)
    {
        if (other == null)
        {
            return null;
        }

        Transform hierarchyRoot = other.transform.root;
        TeamMember rootMember = hierarchyRoot != null ? hierarchyRoot.GetComponent<TeamMember>() : null;
        return rootMember != null ? rootMember : other.GetComponentInParent<TeamMember>();
    }

    private TeamMember ResolveLockedMissileTarget()
    {
        if (missileTarget == null)
        {
            return null;
        }

        Transform root = missileTarget.root;
        return missileTarget.GetComponent<TeamMember>() ??
               missileTarget.GetComponentInParent<TeamMember>() ??
               (root != null ? root.GetComponent<TeamMember>() : null);
    }

    private static IDamageable ResolveDamageable(Collider2D other)
    {
        if (other == null)
        {
            return null;
        }

        Transform hierarchyRoot = other.transform.root;
        IDamageable rootDamageable = hierarchyRoot != null ? hierarchyRoot.GetComponent<IDamageable>() : null;
        return rootDamageable != null ? rootDamageable : other.GetComponentInParent<IDamageable>();
    }
}
