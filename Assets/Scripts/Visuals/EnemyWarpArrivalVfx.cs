using System.Collections.Generic;
using UnityEngine;

public enum EnemyArrivalStyle
{
    WarpStreak = 0,
    SpatialRift = 1,
    QuantumFlash = 2,
    BeaconDrop = 3
}

/// <summary>
/// Plays multi-variant warp arrival VFX (hyperspace streak, spatial rift, quantum flash, beacon drop)
/// and smooth scale/position materialization when enemy ships arrive in a sector.
/// Pool-safe: restores final scale on disable and destroys/cleans detached VFX children automatically.
/// </summary>
[DisallowMultipleComponent]
public sealed class EnemyWarpArrivalVfx : MonoBehaviour
{
    private const float DefaultDuration = 0.58f;

    private static Sprite softCircleSprite;
    private static Sprite crossFlareSprite;
    private static Sprite sharpRingSprite;
    private static Sprite unitQuadSprite;
    private static Material sharedRiftMaterial;
    private static Material sharedArrivalParticleMaterial;
    private static MaterialPropertyBlock sharedRiftMpb;

    private Vector3 targetScale = Vector3.one;
    private Vector3 targetPosition;
    private Vector3 slideOffset;
    private EnemyArrivalStyle style;
    private float elapsed;
    private float duration = DefaultDuration;
    private bool active;
    private static int roundRobinCounter;

    public static void TriggerArrival(GameObject enemyObject, bool isElite, bool isBoss, Color accentColor)
    {
        if (enemyObject == null)
        {
            return;
        }

        EnemyWarpArrivalVfx arrival = enemyObject.GetComponent<EnemyWarpArrivalVfx>();
        if (arrival == null)
        {
            arrival = enemyObject.AddComponent<EnemyWarpArrivalVfx>();
        }

        EnemyArrivalStyle chosenStyle;
        if (isBoss)
        {
            chosenStyle = EnemyArrivalStyle.SpatialRift;
        }
        else if (isElite)
        {
            chosenStyle = (roundRobinCounter++ & 1) == 0 ? EnemyArrivalStyle.SpatialRift : EnemyArrivalStyle.BeaconDrop;
        }
        else
        {
            chosenStyle = (EnemyArrivalStyle)(roundRobinCounter++ % 4);
        }

        arrival.Begin(chosenStyle, isElite, isBoss, accentColor);
    }

    public static void NotifyExternalScaleChanged(Transform target, float scaleMultiplier)
    {
        if (target == null)
        {
            return;
        }

        EnemyWarpArrivalVfx arrival = target.GetComponent<EnemyWarpArrivalVfx>();
        if (arrival != null && arrival.active)
        {
            arrival.targetScale *= scaleMultiplier;
        }
    }

    private void Begin(EnemyArrivalStyle arrivalStyle, bool isElite, bool isBoss, Color accentColor)
    {
        targetScale = transform.localScale;
        targetPosition = transform.position;
        style = arrivalStyle;
        elapsed = 0f;
        duration = isBoss ? 0.85f : (isElite ? 0.68f : DefaultDuration);
        active = true;

        float vfxRadius = Mathf.Max(targetScale.x, targetScale.y) * (isBoss ? 2.4f : (isElite ? 1.85f : 1.45f));
        Color primaryCol = isBoss
            ? new Color(1f, 0.32f, 0.18f, 1f)
            : (isElite ? new Color(1f, 0.72f, 0.22f, 1f) : new Color(0.32f, 0.86f, 1.0f, 1f));
        if (accentColor.a > 0.05f && !isBoss && !isElite)
        {
            primaryCol = Color.Lerp(primaryCol, new Color(accentColor.r, accentColor.g, accentColor.b, 1f), 0.35f);
        }

        if (arrivalStyle == EnemyArrivalStyle.WarpStreak)
        {
            Vector2 rndDir = Random.insideUnitCircle.normalized;
            if (rndDir.sqrMagnitude < 0.01f) rndDir = Vector2.up;
            float slideDist = isBoss ? 5.5f : 3.8f;
            slideOffset = new Vector3(rndDir.x, rndDir.y, 0f) * slideDist;
            transform.position = targetPosition + slideOffset;
            transform.localScale = new Vector3(targetScale.x * 0.45f, targetScale.y * 1.35f, targetScale.z);
        }
        else
        {
            slideOffset = Vector3.zero;
            transform.localScale = targetScale * 0.12f;
        }

        SpawnDetachedArrivalVfx(targetPosition, arrivalStyle, vfxRadius, duration, primaryCol, slideOffset);
    }

    private void Update()
    {
        if (!active)
        {
            return;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));

        if (style == EnemyArrivalStyle.WarpStreak)
        {
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            float squashLerp = Mathf.SmoothStep(0f, 1f, t);
            Vector3 startScale = new Vector3(targetScale.x * 0.45f, targetScale.y * 1.35f, targetScale.z);
            transform.localScale = Vector3.Lerp(startScale, targetScale, squashLerp);
            // Only apply slide delta gently so steering can still engage immediately
            if (slideOffset.sqrMagnitude > 0.001f && t < 0.99f)
            {
                float prevEase = 1f - Mathf.Pow(1f - Mathf.Clamp01((elapsed - Time.deltaTime) / Mathf.Max(0.05f, duration)), 3f);
                transform.position -= slideOffset * (easeOut - prevEase);
            }
        }
        else if (style == EnemyArrivalStyle.BeaconDrop)
        {
            // Brief beacon lock before rapid drop-in emergence
            float revealT = Mathf.Clamp01((t - 0.22f) / 0.78f);
            float ease = 1f - Mathf.Pow(1f - revealT, 2.5f);
            transform.localScale = Vector3.Lerp(targetScale * 0.08f, targetScale, ease);
        }
        else
        {
            // Slight overshoot pop on emerge for crisp arcade impact
            float pop = t < 0.75f
                ? Mathf.Lerp(0.12f, 1.07f, Mathf.SmoothStep(0f, 1f, t / 0.75f))
                : Mathf.Lerp(1.07f, 1.0f, (t - 0.75f) / 0.25f);
            transform.localScale = targetScale * pop;
        }

        if (t >= 1f)
        {
            transform.localScale = targetScale;
            active = false;
        }
    }

    private void OnDisable()
    {
        if (active)
        {
            transform.localScale = targetScale;
            active = false;
        }
    }

    private static void SpawnDetachedArrivalVfx(
        Vector3 worldPos,
        EnemyArrivalStyle arrivalStyle,
        float radius,
        float animDuration,
        Color primaryColor,
        Vector3 slideVec)
    {
        GameObject fxGo = new GameObject("EnemyWarpArrival_" + arrivalStyle);
        fxGo.transform.position = worldPos;
        DetachedWarpBurstRunner runner = fxGo.AddComponent<DetachedWarpBurstRunner>();
        runner.Configure(arrivalStyle, radius, animDuration, primaryColor, slideVec);
    }

    private sealed class DetachedWarpBurstRunner : MonoBehaviour
    {
        private EnemyArrivalStyle style;
        private float radius;
        private float duration;
        private float elapsed;
        private Color color;

        private Transform ringA;
        private SpriteRenderer ringASr;
        private Transform ringB;
        private SpriteRenderer ringBSr;
        private Transform flare;
        private SpriteRenderer flareSr;
        private Transform rift;
        private SpriteRenderer riftSr;
        private Transform streak;
        private SpriteRenderer streakSr;

        public void Configure(EnemyArrivalStyle arrivalStyle, float vfxRadius, float dur, Color col, Vector3 slideVec)
        {
            style = arrivalStyle;
            radius = Mathf.Max(0.8f, vfxRadius);
            duration = Mathf.Max(0.3f, dur);
            color = col;

            switch (style)
            {
                case EnemyArrivalStyle.WarpStreak:
                {
                    float ang = slideVec.sqrMagnitude > 0.001f
                        ? Mathf.Atan2(slideVec.y, slideVec.x) * Mathf.Rad2Deg
                        : 0f;
                    streak = CreateLayer("WarpStreak", GetSoftCircleSprite(), new Color(color.r, color.g, color.b, 0.92f), 15);
                    streak.localRotation = Quaternion.Euler(0f, 0f, ang);
                    streak.localPosition = slideVec * 0.55f;
                    streak.localScale = new Vector3(Mathf.Max(3.5f, slideVec.magnitude * 1.4f), radius * 0.32f, 1f);
                    streakSr = streak.GetComponent<SpriteRenderer>();

                    flare = CreateLayer("ExitFlare", GetCrossFlareSprite(), new Color(0.92f, 0.98f, 1f, 0.95f), 16);
                    flare.localScale = Vector3.one * (radius * 1.6f);
                    flareSr = flare.GetComponent<SpriteRenderer>();

                    ringA = CreateLayer("ExitShockRing", GetSharpRingSprite(), new Color(color.r, color.g, color.b, 0.85f), 14);
                    ringA.localScale = Vector3.one * (radius * 0.4f);
                    ringASr = ringA.GetComponent<SpriteRenderer>();
                    break;
                }

                case EnemyArrivalStyle.SpatialRift:
                {
                    Shader portalShader = Shader.Find("SpaceFrontier/WarpPortal2D");
                    rift = CreateLayer("MiniRift", portalShader != null ? GetUnitQuadSprite() : GetSharpRingSprite(), color, 14);
                    rift.localRotation = Quaternion.Euler(0f, 0f, -16f);
                    rift.localScale = Vector3.one * (radius * 0.25f);
                    riftSr = rift.GetComponent<SpriteRenderer>();
                    if (portalShader != null)
                    {
                        if (sharedRiftMaterial == null)
                        {
                            sharedRiftMaterial = new Material(portalShader) { hideFlags = HideFlags.HideAndDontSave };
                        }
                        if (sharedRiftMpb == null)
                        {
                            sharedRiftMpb = new MaterialPropertyBlock();
                        }
                        riftSr.sharedMaterial = sharedRiftMaterial;
                        riftSr.GetPropertyBlock(sharedRiftMpb);
                        sharedRiftMpb.SetColor("_CoreColor", Color.Lerp(Color.white, color, 0.35f));
                        sharedRiftMpb.SetColor("_InnerDiskColor", color);
                        sharedRiftMpb.SetColor("_OuterDiskColor", new Color(color.r * 0.55f, color.g * 0.3f, Mathf.Max(0.65f, color.b), 1f));
                        riftSr.SetPropertyBlock(sharedRiftMpb);
                    }

                    ringA = CreateLayer("RiftPulse", GetSharpRingSprite(), new Color(0.9f, 0.96f, 1f, 0.8f), 15);
                    ringASr = ringA.GetComponent<SpriteRenderer>();
                    break;
                }

                case EnemyArrivalStyle.QuantumFlash:
                {
                    flare = CreateLayer("QuantumStarFlare", GetCrossFlareSprite(), new Color(0.94f, 0.98f, 1f, 1f), 16);
                    flare.localScale = Vector3.one * (radius * 0.6f);
                    flareSr = flare.GetComponent<SpriteRenderer>();

                    ringA = CreateLayer("OuterRing", GetSharpRingSprite(), new Color(color.r, color.g, color.b, 0.92f), 15);
                    ringASr = ringA.GetComponent<SpriteRenderer>();

                    ringB = CreateLayer("InnerRing", GetSharpRingSprite(), new Color(1f, 1f, 1f, 0.9f), 15);
                    ringBSr = ringB.GetComponent<SpriteRenderer>();
                    break;
                }

                case EnemyArrivalStyle.BeaconDrop:
                {
                    ringA = CreateLayer("BeaconTargetRing", GetSharpRingSprite(), new Color(1f, 0.58f, 0.2f, 0.92f), 15);
                    ringA.localScale = Vector3.one * (radius * 2.1f);
                    ringASr = ringA.GetComponent<SpriteRenderer>();

                    ringB = CreateLayer("DropBlastRing", GetSharpRingSprite(), new Color(color.r, color.g, color.b, 0f), 15);
                    ringBSr = ringB.GetComponent<SpriteRenderer>();

                    flare = CreateLayer("DropFlash", GetCrossFlareSprite(), new Color(1f, 0.88f, 0.65f, 0f), 16);
                    flareSr = flare.GetComponent<SpriteRenderer>();
                    break;
                }
            }

            SpawnBurstSparks(worldPos: transform.position, vfxRadius: radius, sparkCol: color);
        }

        private Transform CreateLayer(string childName, Sprite sprite, Color col, int order)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = col;
            sr.sortingOrder = order;
            return go.transform;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            switch (style)
            {
                case EnemyArrivalStyle.WarpStreak:
                {
                    float fade = 1f - t * t;
                    if (streak != null && streakSr != null)
                    {
                        float sx = Mathf.Lerp(radius * 3.8f, 0.4f, t);
                        float sy = Mathf.Lerp(radius * 0.34f, 0.04f, t);
                        streak.localScale = new Vector3(sx, sy, 1f);
                        SetAlpha(streakSr, fade * 0.9f);
                    }
                    if (flare != null && flareSr != null)
                    {
                        float fs = radius * Mathf.Lerp(1.65f, 0.2f, t);
                        flare.localScale = Vector3.one * fs;
                        SetAlpha(flareSr, Mathf.Clamp01(1f - t * 1.4f));
                    }
                    if (ringA != null && ringASr != null)
                    {
                        ringA.localScale = Vector3.one * (radius * Mathf.Lerp(0.4f, 2.3f, t));
                        SetAlpha(ringASr, (1f - t) * 0.78f);
                    }
                    break;
                }

                case EnemyArrivalStyle.SpatialRift:
                {
                    float envelope = t < 0.28f
                        ? Mathf.SmoothStep(0f, 1f, t / 0.28f)
                        : (t < 0.68f ? 1f : Mathf.SmoothStep(1f, 0f, (t - 0.68f) / 0.32f));
                    if (rift != null && riftSr != null)
                    {
                        rift.localScale = Vector3.one * (radius * 2.4f * envelope);
                        SetAlpha(riftSr, Mathf.Clamp01(envelope * 1.15f));
                    }
                    if (ringA != null && ringASr != null)
                    {
                        float rt = Mathf.Clamp01((t - 0.22f) / 0.78f);
                        ringA.localScale = Vector3.one * (radius * Mathf.Lerp(0.35f, 2.1f, rt));
                        SetAlpha(ringASr, (1f - rt) * 0.72f);
                    }
                    break;
                }

                case EnemyArrivalStyle.QuantumFlash:
                {
                    if (flare != null && flareSr != null)
                    {
                        float peak = t < 0.22f ? Mathf.Lerp(0.4f, 2.1f, t / 0.22f) : Mathf.Lerp(2.1f, 0.1f, (t - 0.22f) / 0.78f);
                        flare.localScale = Vector3.one * (radius * peak);
                        flare.localRotation = Quaternion.Euler(0f, 0f, t * 55f);
                        SetAlpha(flareSr, Mathf.Clamp01(1f - Mathf.Max(0f, t - 0.15f) / 0.85f));
                    }
                    if (ringA != null && ringASr != null)
                    {
                        ringA.localScale = Vector3.one * (radius * Mathf.Lerp(0.25f, 2.55f, t));
                        SetAlpha(ringASr, (1f - t) * 0.88f);
                    }
                    if (ringB != null && ringBSr != null)
                    {
                        float bt = Mathf.Clamp01(t * 1.45f);
                        ringB.localScale = Vector3.one * (radius * Mathf.Lerp(0.2f, 1.45f, bt));
                        SetAlpha(ringBSr, (1f - bt) * 0.9f);
                    }
                    break;
                }

                case EnemyArrivalStyle.BeaconDrop:
                {
                    if (ringA != null && ringASr != null)
                    {
                        float lockT = Mathf.Clamp01(t / 0.35f);
                        ringA.localScale = Vector3.one * (radius * Mathf.Lerp(2.2f, 0.65f, lockT));
                        ringA.localRotation = Quaternion.Euler(0f, 0f, t * 90f);
                        SetAlpha(ringASr, t < 0.35f ? 0.92f : Mathf.Clamp01(1f - (t - 0.35f) * 3.5f));
                    }
                    if (ringB != null && ringBSr != null)
                    {
                        float blastT = Mathf.Clamp01((t - 0.24f) / 0.76f);
                        ringB.localScale = Vector3.one * (radius * Mathf.Lerp(0.25f, 2.4f, blastT));
                        SetAlpha(ringBSr, t >= 0.24f ? (1f - blastT) * 0.9f : 0f);
                    }
                    if (flare != null && flareSr != null)
                    {
                        float flashT = Mathf.Clamp01((t - 0.22f) / 0.55f);
                        flare.localScale = Vector3.one * (radius * Mathf.Lerp(1.8f, 0.1f, flashT));
                        SetAlpha(flareSr, t >= 0.22f ? (1f - flashT) * 0.95f : 0f);
                    }
                    break;
                }
            }

            if (t >= 1f)
            {
                if (riftSr != null && riftSr.sharedMaterial != null && riftSr.sharedMaterial.name.Length == 0)
                {
                    Destroy(riftSr.sharedMaterial);
                }
                Destroy(gameObject);
            }
        }

        private static void SetAlpha(SpriteRenderer sr, float alpha)
        {
            Color c = sr.color;
            c.a = Mathf.Clamp01(alpha);
            sr.color = c;
        }
    }

    private static void SpawnBurstSparks(Vector3 worldPos, float vfxRadius, Color sparkCol)
    {
        GameObject psGo = new GameObject("WarpArrivalSparks");
        psGo.transform.position = worldPos;
        ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(vfxRadius * 1.4f, vfxRadius * 3.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(sparkCol, Color.white);
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.maxParticles = 24;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.25f, vfxRadius * 0.35f);
        var psr = psGo.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 17;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            if (sharedArrivalParticleMaterial == null)
            {
                sharedArrivalParticleMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                sharedArrivalParticleMaterial.mainTexture = GetSoftCircleSprite().texture;
            }
            psr.sharedMaterial = sharedArrivalParticleMaterial;
        }
        ps.Play();
    }

    private static Sprite GetSoftCircleSprite()
    {
        if (softCircleSprite != null) return softCircleSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Vector2 c = new Vector2((sz - 1) * 0.5f, (sz - 1) * 0.5f);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c) / (sz * 0.48f);
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2.2f);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply(false, true);
        softCircleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        softCircleSprite.hideFlags = HideFlags.HideAndDontSave;
        return softCircleSprite;
    }

    private static Sprite GetSharpRingSprite()
    {
        if (sharpRingSprite != null) return sharpRingSprite;
        const int sz = 96;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Vector2 c = new Vector2((sz - 1) * 0.5f, (sz - 1) * 0.5f);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c) / (sz * 0.5f);
                float a = Mathf.Exp(-Mathf.Pow((d - 0.78f) * 16f, 2f)) * (d < 0.98f ? 1f : 0f);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply(false, true);
        sharpRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        sharpRingSprite.hideFlags = HideFlags.HideAndDontSave;
        return sharpRingSprite;
    }

    private static Sprite GetCrossFlareSprite()
    {
        if (crossFlareSprite != null) return crossFlareSprite;
        const int sz = 96;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float half = (sz - 1) * 0.5f;
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = Mathf.Abs(x - half) / half;
                float ny = Mathf.Abs(y - half) / half;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float core = Mathf.Exp(-r * 6.5f);
                float rayH = Mathf.Exp(-ny * 22f) * Mathf.Clamp01(1f - nx);
                float rayV = Mathf.Exp(-nx * 22f) * Mathf.Clamp01(1f - ny);
                float a = Mathf.Clamp01(core + (rayH + rayV) * 0.85f) * (r < 1f ? 1f : 0f);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply(false, true);
        crossFlareSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        crossFlareSprite.hideFlags = HideFlags.HideAndDontSave;
        return crossFlareSprite;
    }

    private static Sprite GetUnitQuadSprite()
    {
        if (unitQuadSprite != null) return unitQuadSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        unitQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        unitQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return unitQuadSprite;
    }
}
