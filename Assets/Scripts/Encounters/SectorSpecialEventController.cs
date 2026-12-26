using System;
using UnityEngine;

/// <summary>
/// Phase 3 dynamic risk-reward sector events (DRG: Survivor / FTL inspired):
/// - DerelictCache: hold inside a glowing golden salvage ring for 4s to crack a vault (ambush + loot jackpot).
/// - GoldenCourier: intercept a fast unarmored golden transport fleeing across the sector before it jumps out!
/// </summary>
public sealed class SectorSpecialEventController : MonoBehaviour
{
    public enum EventMode { None, DerelictCache, GoldenCourier }

    public bool IsActive { get; private set; }
    public bool IsCompleted { get; private set; }
    public EventMode ActiveMode { get; private set; }
    public float Progress01 { get; private set; }
    public Transform EventTargetTransform => eventGo != null ? eventGo.transform : null;

    public string StatusText
    {
        get
        {
            if (ActiveMode == EventMode.None) return string.Empty;
            bool ru = GameSettingsService.IsRussian;
            if (IsCompleted)
            {
                return ActiveMode == EventMode.DerelictCache
                    ? (ru ? "★ ТАЙНИК ВСКРЫТ! Джекпот получен." : "★ CACHE CRACKED! Jackpot granted.")
                    : (ru ? "★ КУРЬЕР ПЕРЕХВАЧЕН! Джекпот получен." : "★ COURIER INTERCEPTED! Jackpot granted.");
            }
            if (!IsActive)
            {
                return ru ? "Курьер ушёл в прыжок..." : "Courier escaped...";
            }
            if (ActiveMode == EventMode.DerelictCache)
            {
                return ru
                    ? $"Тайник: взлом {Mathf.RoundToInt(Progress01 * 100f)}% (удержитесь в золотом кольце)"
                    : $"Cache: hacking {Mathf.RoundToInt(Progress01 * 100f)}% (hold golden ring)";
            }
            return ru
                ? $"Золотой курьер: побег через {Mathf.Max(0f, courierTimeLeft):0.0}с (уничтожьте!)"
                : $"Golden Courier: jumps in {Mathf.Max(0f, courierTimeLeft):0.0}s (destroy!)";
        }
    }

    private GameObject eventGo;
    private GameObject cacheCoreGo;
    private LineRenderer zoneRing;
    private LineRenderer innerHackRing;
    private Transform courierTarget;
    private Vector3 cachePos;
    private Vector3 courierStart;
    private Vector3 courierEnd;
    private float cacheRadius = 6.2f;
    private float cacheDuration = 4.0f;
    private float cacheTimer;
    private float courierTimeLeft;
    private const float CourierEscapeSeconds = 22f;
    private Action<Vector3> onCacheOpened;
    private Action<Vector3> onCacheAmbush;
    private Action<Vector3> onCacheGuardsCall;
    private readonly System.Collections.Generic.List<EnemyShip> cacheGuards = new System.Collections.Generic.List<EnemyShip>();
    private float guardReinforceCooldown;
    private int guardReinforceWavesSent;
    private const int MaxGuardReinforceWaves = 3;
    private bool ambushWave1Sent;
    private bool ambushWave2Sent;
    private Action<Vector3> onCourierKilled;
    private float courierHp = 420f;
    private float courierMaxHp = 420f;
    private ShipDamageReceiver courierReceiver;

    internal void RegisterCacheGuard(EnemyShip guard)
    {
        if (guard != null && !cacheGuards.Contains(guard))
            cacheGuards.Add(guard);
    }

    public void BeginDerelictCache(Transform worldRoot, Vector3 playerPos, Action<Vector3> openedCb, Action<Vector3> ambushCb = null, Action<Vector3> spawnGuardsCb = null, Action<Vector3> guardReinforceCb = null)
    {
        Cleanup();
        ActiveMode = EventMode.DerelictCache;
        IsActive = true;
        IsCompleted = false;
        onCacheOpened = openedCb;
        onCacheAmbush = ambushCb;
        onCacheGuardsCall = guardReinforceCb;
        cacheGuards.Clear();
        guardReinforceCooldown = 2.0f;
        guardReinforceWavesSent = 0;
        ambushWave1Sent = false;
        ambushWave2Sent = false;
        cacheTimer = 0f;
        Progress01 = 0f;

        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        cachePos = playerPos + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * UnityEngine.Random.Range(14f, 20f);
        cachePos.z = 0f;

        eventGo = new GameObject("DerelictCacheVault");
        if (worldRoot != null) eventGo.transform.SetParent(worldRoot, true);
        eventGo.transform.position = cachePos;

        // Animated rotating golden crystalline vault (NOT a flat white circle!)
        cacheCoreGo = new GameObject("CacheVaultCore", typeof(SpriteRenderer));
        cacheCoreGo.transform.SetParent(eventGo.transform, false);
        cacheCoreGo.transform.localScale = Vector3.one * 1.45f;
        SpriteRenderer coreSr = cacheCoreGo.GetComponent<SpriteRenderer>();
        coreSr.sprite = GetVaultSprite();
        coreSr.color = new Color(1f, 0.86f, 0.24f, 1f);
        coreSr.sortingOrder = 14;
        Shader plasmaSh = Shader.Find("SpaceFrontier/PlasmaSphere3D");
        if (plasmaSh != null)
        {
            if (cachedVaultMat == null)
            {
                cachedVaultMat = new Material(plasmaSh) { hideFlags = HideFlags.HideAndDontSave };
                cachedVaultMat.SetColor("_CoreColor", new Color(1f, 0.96f, 0.72f, 1f));
                cachedVaultMat.SetColor("_MidColor", new Color(1f, 0.70f, 0.12f, 1f));
                cachedVaultMat.SetColor("_RimColor", new Color(0.95f, 0.42f, 0.06f, 1f));
                cachedVaultMat.SetFloat("_SpinSpeed", 1.8f);
                cachedVaultMat.SetFloat("_Intensity", 1.55f);
            }
            coreSr.sharedMaterial = cachedVaultMat;
        }

        GameObject ringGo = new GameObject("CacheRing");
        ringGo.transform.SetParent(eventGo.transform, false);
        zoneRing = ringGo.AddComponent<LineRenderer>();
        zoneRing.useWorldSpace = true;
        zoneRing.loop = true;
        zoneRing.positionCount = 36;
        zoneRing.startWidth = 0.09f;
        zoneRing.endWidth = 0.09f;
        zoneRing.sortingOrder = 2;
        Shader addSh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
        if (addSh != null)
        {
            if (cachedZoneRingMat == null)
            {
                cachedZoneRingMat = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
                cachedZoneRingMat.SetColor("_Color", new Color(1f, 0.80f, 0.22f, 0.85f));
                cachedZoneRingMat.SetFloat("_Intensity", 1.25f);
            }
            zoneRing.sharedMaterial = cachedZoneRingMat;
        }

        GameObject innerGo = new GameObject("CacheHackArc");
        innerGo.transform.SetParent(eventGo.transform, false);
        innerHackRing = innerGo.AddComponent<LineRenderer>();
        innerHackRing.useWorldSpace = true;
        innerHackRing.loop = false;
        innerHackRing.positionCount = 24;
        innerHackRing.startWidth = 0.14f;
        innerHackRing.endWidth = 0.14f;
        innerHackRing.sortingOrder = 3;
        if (addSh != null)
        {
            if (cachedHackArcMat == null)
            {
                cachedHackArcMat = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
                cachedHackArcMat.SetColor("_Color", new Color(0.28f, 1f, 0.56f, 0.95f));
                cachedHackArcMat.SetFloat("_Intensity", 1.45f);
            }
            innerHackRing.sharedMaterial = cachedHackArcMat;
        }
        spawnGuardsCb?.Invoke(cachePos);
    }

    public void BeginGoldenCourier(Transform worldRoot, Vector3 playerPos, Sprite shipHullSprite, Quaternion bodyLocalRotation, Action<Vector3> killedCb)
    {
        Cleanup();
        ActiveMode = EventMode.GoldenCourier;
        IsActive = true;
        IsCompleted = false;
        onCourierKilled = killedCb;
        courierTimeLeft = CourierEscapeSeconds;
        courierMaxHp = 420f;
        courierHp = courierMaxHp;
        Progress01 = 0f;

        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
        courierStart = playerPos + new Vector3(-dir.y, dir.x, 0f) * 14f - dir * 10f;
        courierEnd = courierStart + dir * 48f;
        courierStart.z = 0f;
        courierEnd.z = 0f;

        eventGo = new GameObject("GoldenCourierShip");
        if (worldRoot != null) eventGo.transform.SetParent(worldRoot, true);
        eventGo.transform.position = courierStart;
        // Root +Y strictly faces flight direction; child Body preserves prefab nose orientation!
        eventGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        courierTarget = eventGo.transform;

        GameObject bodyGo = new GameObject("Body", typeof(SpriteRenderer));
        bodyGo.transform.SetParent(eventGo.transform, false);
        bodyGo.transform.localPosition = Vector3.zero;
        bodyGo.transform.localRotation = bodyLocalRotation;
        SpriteRenderer sr = bodyGo.GetComponent<SpriteRenderer>();
        sr.sprite = shipHullSprite;
        sr.color = new Color(1f, 0.86f, 0.24f, 1f);
        sr.sortingOrder = 10;
        if (shipHullSprite != null)
        {
            float maxDim = Mathf.Max(0.5f, Mathf.Max(shipHullSprite.bounds.size.x, shipHullSprite.bounds.size.y));
            bodyGo.transform.localScale = Vector3.one * (2.2f / maxDim);
        }
        CombatGlowUtility.AddGlow(eventGo.transform, "CourierGoldGlow", Vector3.zero, new Color(1f, 0.82f, 0.16f, 0.72f), 3.6f, 9, 0f, 0f);
        CombatGlowUtility.AddGlow(eventGo.transform, "CourierEngineGlow", new Vector3(0f, -1.15f, 0f), new Color(1f, 0.88f, 0.34f, 0.85f), 1.35f, 9, 0f, 0f);

        CircleCollider2D col = eventGo.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 1.15f;

        courierReceiver = eventGo.AddComponent<ShipDamageReceiver>();
        courierReceiver.Initialize(
            CombatFaction.Enemy,
            () => new ShipDurabilityState { Hull = courierHp, MaxHull = courierMaxHp, Shield = 0f, MaxShield = 0f, Armor = 0f, MaxArmor = 0f },
            state => courierHp = state.Hull,
            () =>
            {
                if (!IsActive || IsCompleted) return;
                IsCompleted = true;
                IsActive = false;
                Vector3 pos = eventGo != null ? eventGo.transform.position : courierEnd;
                ShipDeathExplosionVfx.Spawn(pos, 1.5f);
                CombatJuiceAudio.PlayExplosion(true);
                CombatJuiceAudio.TriggerHitStop(0.05f);
                onCourierKilled?.Invoke(pos);
                if (eventGo != null) Destroy(eventGo);
            });
    }

    public void Tick(float deltaTime, Transform playerTransform)
    {
        if (!IsActive || IsCompleted || eventGo == null) return;
        float dt = Mathf.Max(0f, deltaTime);

        if (ActiveMode == EventMode.DerelictCache)
        {
            bool inside = playerTransform != null && Vector2.Distance(playerTransform.position, cachePos) <= cacheRadius;
            if (inside)
            {
                cacheTimer = Mathf.Min(cacheDuration, cacheTimer + dt);
                Progress01 = Mathf.Clamp01(cacheTimer / cacheDuration);

                // Teleport in enemy ambush waves WHILE player is cracking the vault!
                if (!ambushWave1Sent && Progress01 >= 0.22f)
                {
                    ambushWave1Sent = true;
                    onCacheAmbush?.Invoke(cachePos);
                }
                else if (!ambushWave2Sent && Progress01 >= 0.65f)
                {
                    ambushWave2Sent = true;
                    onCacheAmbush?.Invoke(cachePos);
                }
            }

            if (cacheCoreGo != null)
            {
                cacheCoreGo.transform.Rotate(0f, 0f, (inside ? 120f : 38f) * dt);
                float bob = 1.42f + Mathf.Sin(Time.time * (inside ? 7f : 3.2f)) * 0.16f;
                cacheCoreGo.transform.localScale = Vector3.one * bob;
            }
            if (zoneRing != null)
            {
                float r = cacheRadius * (1f - Progress01 * 0.12f + Mathf.Sin(Time.time * 4f) * 0.025f);
                for (int i = 0; i < zoneRing.positionCount; i++)
                {
                    float a = i * Mathf.PI * 2f / zoneRing.positionCount + Time.time * 0.35f;
                    zoneRing.SetPosition(i, new Vector3(cachePos.x + Mathf.Cos(a) * r, cachePos.y + Mathf.Sin(a) * r, 0f));
                }
                Color c = inside ? new Color(0.28f, 1f, 0.56f, 0.85f) : new Color(1f, 0.78f, 0.20f, 0.78f);
                zoneRing.startColor = c;
                zoneRing.endColor = c;
            }
            if (innerHackRing != null)
            {
                innerHackRing.enabled = Progress01 > 0.01f;
                if (innerHackRing.enabled)
                {
                    float ir = 2.0f;
                    int segs = innerHackRing.positionCount;
                    float arcMax = Mathf.PI * 2f * Progress01;
                    for (int i = 0; i < segs; i++)
                    {
                        float frac = i / (float)(segs - 1);
                        float a = Mathf.PI * 0.5f - frac * arcMax;
                        innerHackRing.SetPosition(i, new Vector3(cachePos.x + Mathf.Cos(a) * ir, cachePos.y + Mathf.Sin(a) * ir, 0f));
                    }
                }
            }

            // Guard distress call: when any cache guard takes damage or falls, surviving guards call reinforcements!
            if (guardReinforceCooldown > 0f) guardReinforceCooldown -= dt;
            if (cacheGuards.Count > 0 && guardReinforceWavesSent < MaxGuardReinforceWaves && guardReinforceCooldown <= 0f)
            {
                bool alertTriggered = false;
                bool anyAlive = false;
                for (int i = 0; i < cacheGuards.Count; i++)
                {
                    EnemyShip g = cacheGuards[i];
                    if (g == null || !g.IsAlive()) { alertTriggered = true; continue; }
                    anyAlive = true;
                    float totalMax = Mathf.Max(1f, g.MaxShield + g.MaxArmor + g.MaxHull);
                    float totalNow = g.Shield + g.Armor + g.Hull;
                    if (totalNow < totalMax * 0.72f) alertTriggered = true;
                }
                if (alertTriggered && anyAlive)
                {
                    guardReinforceWavesSent++;
                    guardReinforceCooldown = 14f;
                    onCacheGuardsCall?.Invoke(cachePos);
                }
            }

            if (cacheTimer >= cacheDuration)
            {
                IsCompleted = true;
                IsActive = false;
                CombatJuiceAudio.PlayLevelUp();
                ShipDeathExplosionVfx.Spawn(cachePos, 1.3f);
                onCacheOpened?.Invoke(cachePos);
                if (eventGo != null) Destroy(eventGo);
            }
        }
        else if (ActiveMode == EventMode.GoldenCourier && courierTarget != null)
        {
            courierTimeLeft -= dt;
            float t = Mathf.Clamp01(1f - courierTimeLeft / CourierEscapeSeconds);
            Progress01 = t;
            courierTarget.position = Vector3.Lerp(courierStart, courierEnd, t);
            if (courierTimeLeft <= 0f)
            {
                IsActive = false;
                Destroy(eventGo);
            }
        }
    }

    public void Cleanup()
    {
        ActiveMode = EventMode.None;
        IsActive = false;
        IsCompleted = false;
        Progress01 = 0f;
        if (eventGo != null) Destroy(eventGo);
        eventGo = null;
        cacheCoreGo = null;
        zoneRing = null;
        innerHackRing = null;
        onCacheGuardsCall = null;
        cacheGuards.Clear();
        guardReinforceCooldown = 0f;
        guardReinforceWavesSent = 0;
        courierTarget = null;
        courierReceiver = null;
    }

    private static Sprite cachedVaultSprite;
    private static Material cachedVaultMat;
    private static Material cachedZoneRingMat;
    private static Material cachedHackArcMat;
    private static Sprite GetVaultSprite()
    {
        if (cachedVaultSprite != null) return cachedVaultSprite;
        const int sz = 32;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[sz * sz];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedVaultSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedVaultSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedVaultSprite;
    }
}
