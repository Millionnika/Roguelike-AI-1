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
    private LineRenderer zoneRing;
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
    private Action<Vector3> onCourierKilled;
    private float courierHp = 420f;
    private float courierMaxHp = 420f;
    private ShipDamageReceiver courierReceiver;

    public void BeginDerelictCache(Transform worldRoot, Vector3 playerPos, Action<Vector3> openedCb)
    {
        Cleanup();
        ActiveMode = EventMode.DerelictCache;
        IsActive = true;
        IsCompleted = false;
        onCacheOpened = openedCb;
        cacheTimer = 0f;
        Progress01 = 0f;

        float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        cachePos = playerPos + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * UnityEngine.Random.Range(14f, 20f);
        cachePos.z = 0f;

        eventGo = new GameObject("DerelictCacheVault");
        if (worldRoot != null) eventGo.transform.SetParent(worldRoot, true);
        eventGo.transform.position = cachePos;
        CombatGlowUtility.AddGlow(eventGo.transform, "CacheGlow", Vector3.zero, new Color(1f, 0.78f, 0.16f, 0.78f), 3.4f, 8, 0f, 0f);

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
            Material mat = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetColor("_Color", new Color(1f, 0.80f, 0.22f, 0.85f));
            mat.SetFloat("_Intensity", 1.25f);
            zoneRing.sharedMaterial = mat;
        }
    }

    public void BeginGoldenCourier(Transform worldRoot, Vector3 playerPos, Sprite shipHullSprite, Action<Vector3> killedCb)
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
        eventGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
        courierTarget = eventGo.transform;

        SpriteRenderer sr = eventGo.AddComponent<SpriteRenderer>();
        sr.sprite = shipHullSprite;
        sr.color = new Color(1f, 0.86f, 0.24f, 1f);
        sr.sortingOrder = 10;
        if (shipHullSprite != null)
        {
            float maxDim = Mathf.Max(0.5f, Mathf.Max(shipHullSprite.bounds.size.x, shipHullSprite.bounds.size.y));
            eventGo.transform.localScale = Vector3.one * (2.0f / maxDim);
        }
        CombatGlowUtility.AddGlow(eventGo.transform, "CourierGoldGlow", Vector3.zero, new Color(1f, 0.82f, 0.16f, 0.72f), 3.6f, 9, 0f, 0f);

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
            }

            if (zoneRing != null)
            {
                float r = cacheRadius * (1f - Progress01 * 0.15f + Mathf.Sin(Time.time * 4f) * 0.03f);
                for (int i = 0; i < zoneRing.positionCount; i++)
                {
                    float a = i * Mathf.PI * 2f / zoneRing.positionCount;
                    zoneRing.SetPosition(i, new Vector3(cachePos.x + Mathf.Cos(a) * r, cachePos.y + Mathf.Sin(a) * r, 0f));
                }
                Color c = inside ? new Color(0.28f, 1f, 0.56f, 0.92f) : new Color(1f, 0.80f, 0.22f, 0.82f);
                zoneRing.startColor = c;
                zoneRing.endColor = c;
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
        zoneRing = null;
        courierTarget = null;
        courierReceiver = null;
    }
}
