using SpaceFrontier.Player;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AlliedRepairBase : MonoBehaviour
{
    [Header("Прочность")]
    [Min(0f)] [SerializeField] private float maxShield = 600f;
    [Min(0f)] [SerializeField] private float maxArmor = 450f;
    [Min(1f)] [SerializeField] private float maxHull = 900f;

    [Header("Repair")]
    [Tooltip("Доля от максимального запаса (щит/броня/корпус), восстанавливаемая за один тик.")]
    [Range(0f, 1f)] [SerializeField] private float healStrength = 0.2f;
    [Tooltip("Перезарядка между тиками лечения в секундах.")]
    [Min(0.1f)] [SerializeField] private float healCooldownSeconds = 30f;
    [Tooltip("Радиус действия лечения.")]
    [Min(0.5f)] [SerializeField] private float healRadius = 3.2f;
    [Header("Defense")]
    [Tooltip("Оружие союзной базы. Если не задано, база не будет атаковать.")]
    [SerializeField] private WeaponDataSO defenseWeaponData;
    [Header("Visual")]
    [Tooltip("Медленное вращение станции вокруг своей оси (без перемещения).")]
    [SerializeField] private bool idleSpinEnabled = true;
    [Tooltip("Скорость вращения в градусах/сек.")]
    [SerializeField, Range(-30f, 30f)] private float idleSpinSpeed = 3f;

    private SpaceCombatSceneController sceneController;
    private ShipDurabilityState durabilityState;
    private ShipDamageReceiver damageReceiver;
    private ShipShieldVisual shieldVisual;
    private Transform radarRingTransform;
    private static Material sharedDockRingMat;
    private static Vector3[] cachedUnitRing;

    private float nextHealTime;

    [Header("Защита станции")]
    [Tooltip("Сколько секунд требуется игроку внутри зоны, чтобы эвакуировать экипаж.")]
    [SerializeField, Min(1f)] private float crewRescueDuration = 20f;
    [Tooltip("Радиус зоны защиты станции.")]
    [SerializeField, Min(1f)] private float defenseZoneRadius = 9.5f;

    private bool crewRescued;

    public ShipDurabilityState CurrentDurability => durabilityState;
    public bool IsAlive => durabilityState.Hull > 0.01f;
    public ShipDamageReceiver DamageReceiver => damageReceiver;

    public float CrewRescueDuration => Mathf.Max(1f, crewRescueDuration);
    public float DefenseZoneRadius => Mathf.Max(1f, defenseZoneRadius);
    public bool IsCrewRescued => crewRescued;

    public void MarkCrewRescued()
    {
        crewRescued = true;
    }

    /// <summary>Ensures AlliedDefense event stations are readable on-screen and sturdy enough not to die before the player arrives.</summary>
    public void EnsureDefenseEventTuning()
    {
        defenseZoneRadius = Mathf.Clamp(defenseZoneRadius, 6f, 10.5f);
        crewRescueDuration = Mathf.Clamp(crewRescueDuration, 10f, 22f);
        if (durabilityState.MaxShield < 1800f)
        {
            durabilityState.MaxShield = 1800f;
            durabilityState.Shield = 1800f;
        }
        if (durabilityState.MaxArmor < 1400f)
        {
            durabilityState.MaxArmor = 1400f;
            durabilityState.Armor = 1400f;
        }
        if (durabilityState.MaxHull < 2400f)
        {
            durabilityState.MaxHull = 2400f;
            durabilityState.Hull = 2400f;
        }
    }

    public void HealFraction(float shieldFrac, float armorFrac, float hullFrac)
    {
        if (!IsAlive) return;
        durabilityState.Shield = Mathf.Min(durabilityState.MaxShield, durabilityState.Shield + durabilityState.MaxShield * Mathf.Max(0f, shieldFrac));
        durabilityState.Armor = Mathf.Min(durabilityState.MaxArmor, durabilityState.Armor + durabilityState.MaxArmor * Mathf.Max(0f, armorFrac));
        durabilityState.Hull = Mathf.Min(durabilityState.MaxHull, durabilityState.Hull + durabilityState.MaxHull * Mathf.Max(0f, hullFrac));
    }


    private void Awake()
    {
        InitializeDurability();
        sceneController = FindFirstObjectByType<SpaceCombatSceneController>();
        EnsureTeamMember();
        EnsureDamageReceiver();

        EnsureDefenseBattery();
        EnsureTrigger();
        SpriteRenderer[] baseRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < baseRenderers.Length; i++)
        {
            if (baseRenderers[i] != null && baseRenderers[i].sortingOrder > 1)
            {
                baseRenderers[i].sortingOrder = 0;
            }
        }
        EnsureStationShieldVisual();
        EnsureStationBeacons();
        EnsureStationCoreGlow();
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(gameObject, VolumetricSpritePreset.Station);
    }

    private void EnsureStationCoreGlow()
    {
        if (transform.Find("StationCoreGlow") != null) return;
        // Additive emissive core glow + zero-blowout shader point light for ship normal maps.
        CombatGlowUtility.AddGlow(
            transform,
            "StationCoreGlow",
            Vector3.zero,
            new Color(0.18f, 0.96f, 0.56f, 0.36f),
            diameter: 5.5f,
            sortingOrder: -1,
            lightIntensity: 0f,
            lightRange: 0f);
        // Warp-style orbiting emerald glancing rim lights (replaces giant static center blob!).
        Color stationLightCol = new Color(0.20f, 0.98f, 0.58f, 1f);
        SpaceLightSweeper2D.CreateOrbiting(transform, "StationRimSweep_A", Vector3.zero, 3.9f, 1.35f, 0f, stationLightCol, 1.15f, 10.5f, 0.72f, 2.3f);
        SpaceLightSweeper2D.CreateOrbiting(transform, "StationRimSweep_B", Vector3.zero, 3.9f, -1.05f, Mathf.PI, stationLightCol, 0.92f, 9.5f, 0.76f, 2.9f);
        EnsureStationRadarRing();
    }

    private void EnsureStationRadarRing()
    {
        if (transform.Find("StationRadarRing") != null) return;
        const int segs = 64;
        if (cachedUnitRing == null || cachedUnitRing.Length != segs)
        {
            cachedUnitRing = new Vector3[segs];
            for (int i = 0; i < segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                cachedUnitRing[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            }
        }
        if (sharedDockRingMat == null)
        {
            Shader sh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                sharedDockRingMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                if (sh.name.Contains("AdditiveGlow2D")) sharedDockRingMat.SetFloat("_Intensity", 1.1f);
            }
        }
        GameObject ringGo = new GameObject("StationRadarRing");
        ringGo.transform.SetParent(transform, false);
        ringGo.transform.localScale = new Vector3(3.45f, 3.45f, 1f);
        LineRenderer lr = ringGo.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = segs;
        for (int i = 0; i < segs; i++) lr.SetPosition(i, cachedUnitRing[i]);
        lr.numCornerVertices = 2;
        lr.startWidth = 0.048f;
        lr.endWidth = 0.048f;
        lr.sortingOrder = -1;
        Color c = new Color(0.24f, 0.88f, 0.72f, 0.24f);
        lr.startColor = c;
        lr.endColor = c;
        if (sharedDockRingMat != null) lr.sharedMaterial = sharedDockRingMat;
        radarRingTransform = ringGo.transform;
    }

    private void EnsureStationBeacons()
    {
        if (transform.Find("StationBeacon_N") != null) return;
        float r = 2.6f;
        Color green = new Color(0.24f, 1f, 0.62f, 1f);
        Color amber = new Color(1f, 0.72f, 0.18f, 1f);
        NavigationBeacon2D.Create(transform, "StationBeacon_N", new Vector3(0f, r, 0f), green, 2.0f, 0f, 0.26f, 1.25f, 12);
        NavigationBeacon2D.Create(transform, "StationBeacon_S", new Vector3(0f, -r, 0f), green, 2.0f, 1.6f, 0.26f, 1.25f, 12);
        NavigationBeacon2D.Create(transform, "StationBeacon_E", new Vector3(r, 0f, 0f), amber, 2.0f, 0.8f, 0.26f, 1.25f, 12);
        NavigationBeacon2D.Create(transform, "StationBeacon_W", new Vector3(-r, 0f, 0f), amber, 2.0f, 2.4f, 0.26f, 1.25f, 12);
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
        shieldVisual.Initialize(auraSr, null, null, new Color(0.28f, 0.96f, 0.58f, 1f), 0f);
    }

    private void OnDestroy()
    {
        if (damageReceiver != null)
        {
            damageReceiver.DamageApplied -= OnDamageApplied;
        }
        damageReceiver = null;
    }


    private void Update()
    {
        if (idleSpinEnabled)
        {
            float spin = idleSpinSpeed * Time.deltaTime;
            if (Mathf.Abs(spin) > 0.0001f)
            {
                transform.Rotate(0f, 0f, spin, Space.Self);
            }
        }

        if (radarRingTransform != null)
        {
            radarRingTransform.Rotate(0f, 0f, 42f * Time.deltaTime, Space.Self);
        }

        if (shieldVisual != null)
        {
            float pct = durabilityState.MaxShield > 0.01f ? Mathf.Clamp01(durabilityState.Shield / durabilityState.MaxShield) : 1f;
            shieldVisual.SetShieldState(pct, 0f);
        }

        if (Time.time < nextHealTime || sceneController == null)
        {
            return;
        }

        PlayerShip player = sceneController.GetPlayerShipForExternalSystems();
        if (player == null || player.Transform == null)
        {
            return;
        }

        float sqrRange = healRadius * healRadius;
        if ((player.Transform.position - transform.position).sqrMagnitude > sqrRange)
        {
            return;
        }

        ApplyHeal(player);
        nextHealTime = Time.time + Mathf.Max(0.1f, healCooldownSeconds);
    }

    private void ApplyHeal(PlayerShip player)
    {
        float strength = Mathf.Clamp01(healStrength);
        if (strength <= 0f)
        {
            return;
        }

        player.HealShield(player.MaxShield * strength);
        player.HealArmor(player.MaxArmor * strength);
        player.Hull = Mathf.Min(player.MaxHull, player.Hull + player.MaxHull * strength);
    }

    public void ConfigureDefense(float rescueDuration, float zoneRadius)
    {
        crewRescueDuration = Mathf.Max(1f, rescueDuration);
        defenseZoneRadius = Mathf.Max(1f, zoneRadius);
    }

    public void ConfigureHealing(float strength, float cooldownSeconds, float radius)
    {
        healStrength = Mathf.Clamp01(strength);
        healCooldownSeconds = Mathf.Max(0.1f, cooldownSeconds);
        healRadius = Mathf.Max(0.5f, radius);
        EnsureTrigger();
    }

    private void EnsureTrigger()
    {
        CircleCollider2D trigger = GetComponent<CircleCollider2D>();
        if (trigger == null)
        {
            trigger = gameObject.AddComponent<CircleCollider2D>();
        }

        trigger.isTrigger = true;
        trigger.radius = Mathf.Max(0.5f, healRadius);
    }

    private void EnsureTeamMember()
    {
        TeamMember member = GetComponent<TeamMember>();
        if (member == null)
        {
            member = gameObject.AddComponent<TeamMember>();
        }

        member.SetFaction(CombatFaction.Player);
        CombatLayerUtility.ApplyShipLayer(gameObject, CombatFaction.Player);
    }

    private void EnsureDamageReceiver()
    {
        damageReceiver = GetComponent<ShipDamageReceiver>();
        if (damageReceiver == null)
        {
            damageReceiver = gameObject.AddComponent<ShipDamageReceiver>();
        }

        damageReceiver.Initialize(
            CombatFaction.Player,
            ReadDurability,
            WriteDurability,
            OnDestroyedByDamage);
        damageReceiver.DamageApplied += OnDamageApplied;
    }

    private void OnDamageApplied(DamageInfo info, DamageResolutionResult result)
    {
        if (shieldVisual != null && (result.AppliedShieldDamage > 0f || info.HitShieldSurface))
        {
            shieldVisual.PlayImpact(info.HitPoint, Mathf.Max(result.AppliedShieldDamage, 30f));
        }
    }

    private ShipDurabilityState ReadDurability()
    {
        return durabilityState;
    }

    private void WriteDurability(ShipDurabilityState state)
    {
        durabilityState = state;
    }

    private void OnDestroyedByDamage()
    {
        durabilityState.Hull = 0f;
    }


    private void EnsureDefenseBattery()
    {
        BaseDefenseBattery battery = GetComponent<BaseDefenseBattery>();
        if (battery == null)
        {
            battery = gameObject.AddComponent<BaseDefenseBattery>();
        }

        battery.ConfigureFaction(CombatFaction.Player);
        battery.EnsureWeapon(defenseWeaponData);
    }

    private void OnValidate()
    {
        maxShield = Mathf.Max(0f, maxShield);
        maxArmor = Mathf.Max(0f, maxArmor);
        maxHull = Mathf.Max(1f, maxHull);
        crewRescueDuration = Mathf.Max(1f, crewRescueDuration);
        defenseZoneRadius = Mathf.Max(1f, defenseZoneRadius);

        healStrength = Mathf.Clamp01(healStrength);
        healCooldownSeconds = Mathf.Max(0.1f, healCooldownSeconds);
        healRadius = Mathf.Max(0.5f, healRadius);

        if (!Application.isPlaying)
        {
            InitializeDurability();
        }

        CircleCollider2D trigger = GetComponent<CircleCollider2D>();
        if (trigger != null)
        {
            trigger.isTrigger = true;
            trigger.radius = healRadius;
        }
    }

    private void InitializeDurability()
    {
        durabilityState = new ShipDurabilityState
        {
            MaxShield = Mathf.Max(0f, maxShield),
            Shield = Mathf.Max(0f, maxShield),
            MaxArmor = Mathf.Max(0f, maxArmor),
            Armor = Mathf.Max(0f, maxArmor),
            MaxHull = Mathf.Max(1f, maxHull),
            Hull = Mathf.Max(1f, maxHull)
        };
    }
}
