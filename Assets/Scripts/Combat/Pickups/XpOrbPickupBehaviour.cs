using System;
using SpaceFrontier.Player;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class XpOrbPickupBehaviour : MonoBehaviour
{
    public enum OrbKind
    {
        SmallXp = 0,
        MediumXp = 1,
        EliteXp = 2,
        MagnetSurge = 3,
        NanoRepair = 4
    }

    private OrbKind kind;
    private int xpAmount;
    private Transform playerTransform;
    private PlayerShip playerShip;
    private float magnetRadius = 4.8f;
    private float delayTimer = 0.14f;
    private float currentPullSpeed = 6.5f;
    private bool forceMagnetized;
    private bool collected;
    private Vector3 baseScale;
    private float pulsePhase;

    private Action<int> onXpCollected;
    private Action onMagnetSurgeTriggered;

    private static Sprite cachedSmallXpSprite;
    private static Sprite cachedMediumXpSprite;
    private static Sprite cachedEliteXpSprite;
    private static Sprite cachedMagnetSprite;
    private static Sprite cachedRepairSprite;
    private static Material cachedAlphaSpriteMaterial;
    private float spawnPopTimer = 0.28f;
    private const float SpawnPopDuration = 0.28f;
    private Vector3 spawnStartPos;
    private Vector3 spawnTargetPos;
    private bool collectingAnim;
    private float collectTimer;
    private const float CollectAnimDuration = 0.14f;
    private Vector3 collectStartScale;
    private float swirlSign = 1f;
    private Color orbAccentColor = new Color(0.12f, 0.85f, 1f, 1f);
    private SpriteRenderer cachedSr;
    private SpriteRenderer cachedHaloSr;

    public static void MagnetizeAllActiveOrbs()
    {
        XpOrbPickupBehaviour[] all = FindObjectsByType<XpOrbPickupBehaviour>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && !all[i].collected && all[i].kind != OrbKind.MagnetSurge)
            {
                all[i].forceMagnetized = true;
                all[i].currentPullSpeed = Mathf.Max(all[i].currentPullSpeed, 18f);
            }
        }
    }

    public static void ClearAllActiveOrbs()
    {
        XpOrbPickupBehaviour[] all = FindObjectsByType<XpOrbPickupBehaviour>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null)
            {
                Destroy(all[i].gameObject);
            }
        }
    }

    public static XpOrbPickupBehaviour Spawn(
        Transform parent,
        Vector3 worldPosition,
        OrbKind orbKind,
        int xp,
        PlayerShip player,
        Action<int> xpCallback,
        Action magnetSurgeCallback)
    {
        GameObject go = new GameObject("XpEssenceOrb");
        if (parent != null)
        {
            go.transform.SetParent(parent, true);
        }

        Vector2 scatter = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(0.45f, 1.05f);
        Vector3 originPos = new Vector3(worldPosition.x, worldPosition.y, 0f);
        Vector3 landingPos = new Vector3(worldPosition.x + scatter.x, worldPosition.y + scatter.y, 0f);
        go.transform.position = originPos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 22;
        sr.color = Color.white;
        if (cachedAlphaSpriteMaterial == null)
        {
            Shader defaultSh = Shader.Find("Sprites/Default");
            if (defaultSh != null)
                cachedAlphaSpriteMaterial = new Material(defaultSh) { hideFlags = HideFlags.HideAndDontSave };
        }
        if (cachedAlphaSpriteMaterial != null) sr.sharedMaterial = cachedAlphaSpriteMaterial;

        // True alpha-blended 3D-shaded spheres (NEVER additive blowout -> NEVER turns white on bright/purple backgrounds!).
        // Clearly scaled by BOTH OrbKind AND actual XP reward amount (elites drop noticeably larger glowing orbs!).
        Sprite sphereSprite;
        Color haloColor;
        float baseSize;
        float haloDiameter;
        switch (orbKind)
        {
            case OrbKind.MediumXp:
                sphereSprite = GetOrCreate3DSphereSprite(ref cachedMediumXpSprite,
                    new Color(0.0f, 0.42f, 0.62f, 1f),
                    new Color(0.0f, 0.84f, 0.92f, 1f),
                    new Color(0.42f, 1.0f, 0.96f, 1f));
                haloColor = new Color(0.0f, 0.78f, 0.90f, 0.28f);
                baseSize = 0.46f;
                haloDiameter = 1.65f;
                break;
            case OrbKind.EliteXp:
                sphereSprite = GetOrCreate3DSphereSprite(ref cachedEliteXpSprite,
                    new Color(0.02f, 0.46f, 0.74f, 1f),
                    new Color(0.08f, 0.92f, 1.0f, 1f),
                    new Color(0.56f, 1.0f, 1.0f, 1f));
                haloColor = new Color(0.04f, 0.86f, 1.0f, 0.34f);
                baseSize = 0.68f;
                haloDiameter = 1.85f;
                break;
            case OrbKind.MagnetSurge:
                sphereSprite = GetOrCreate3DSphereSprite(ref cachedMagnetSprite,
                    new Color(0.28f, 0.04f, 0.56f, 1f),
                    new Color(0.66f, 0.22f, 0.98f, 1f),
                    new Color(0.88f, 0.62f, 1.0f, 1f));
                haloColor = new Color(0.58f, 0.16f, 0.96f, 0.30f);
                baseSize = 0.54f;
                haloDiameter = 1.72f;
                break;
            case OrbKind.NanoRepair:
                sphereSprite = GetOrCreate3DSphereSprite(ref cachedRepairSprite,
                    new Color(0.02f, 0.36f, 0.14f, 1f),
                    new Color(0.10f, 0.86f, 0.36f, 1f),
                    new Color(0.52f, 1.0f, 0.68f, 1f));
                haloColor = new Color(0.08f, 0.84f, 0.34f, 0.28f);
                baseSize = 0.48f;
                haloDiameter = 1.66f;
                break;
            default:
                sphereSprite = GetOrCreate3DSphereSprite(ref cachedSmallXpSprite,
                    new Color(0.0f, 0.34f, 0.56f, 1f),
                    new Color(0.0f, 0.72f, 0.92f, 1f),
                    new Color(0.32f, 0.94f, 1.0f, 1f));
                haloColor = new Color(0.0f, 0.68f, 0.90f, 0.22f);
                baseSize = 0.30f;
                haloDiameter = 1.50f;
                break;
        }
        sr.sprite = sphereSprite;
        float xpBonusScale = (orbKind == OrbKind.SmallXp || orbKind == OrbKind.MediumXp || orbKind == OrbKind.EliteXp)
            ? Mathf.Clamp((xp - 15f) / 140f, 0f, 0.20f)
            : 0f;
        float scale = baseSize + xpBonusScale;
        go.transform.localScale = Vector3.one * 0.05f;
        CombatGlowUtility.AddGlow(go.transform, "XpHalo", Vector3.zero, haloColor, haloDiameter, 21, 0f, 0f);

        XpOrbPickupBehaviour orb = go.AddComponent<XpOrbPickupBehaviour>();
        orb.kind = orbKind;
        orb.xpAmount = Mathf.Max(1, xp);
        orb.playerShip = player;
        orb.playerTransform = player != null ? player.Transform : null;
        orb.baseScale = Vector3.one * scale;
        orb.pulsePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        orb.spawnStartPos = originPos;
        orb.spawnTargetPos = landingPos;
        orb.spawnPopTimer = SpawnPopDuration;
        orb.swirlSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        orb.orbAccentColor = new Color(haloColor.r, haloColor.g, haloColor.b, 1f);
        orb.cachedSr = sr;
        Transform haloTf = go.transform.Find("XpHalo");
        orb.cachedHaloSr = haloTf != null ? haloTf.GetComponent<SpriteRenderer>() : null;
        orb.onXpCollected = xpCallback;
        orb.onMagnetSurgeTriggered = magnetSurgeCallback;
        return orb;
    }

    private void Update()
    {
        if (collectingAnim)
        {
            collectTimer += Time.deltaTime;
            float ct = Mathf.Clamp01(collectTimer / CollectAnimDuration);
            float popCurve = ct < 0.35f ? Mathf.Lerp(1f, 1.65f, ct / 0.35f) : Mathf.Lerp(1.65f, 0f, (ct - 0.35f) / 0.65f);
            transform.localScale = collectStartScale * Mathf.Max(0.01f, popCurve);
            if (playerTransform != null)
            {
                transform.position = Vector3.Lerp(transform.position, playerTransform.position, Time.deltaTime * 22f);
            }
            if (cachedSr != null)
            {
                Color c = cachedSr.color;
                c.a = 1f - ct;
                cachedSr.color = c;
            }
            if (cachedHaloSr != null)
            {
                Color hc = cachedHaloSr.color;
                hc.a = (1f - ct) * 0.45f;
                cachedHaloSr.color = hc;
            }
            if (ct >= 1f)
            {
                Destroy(gameObject);
            }
            return;
        }

        if (collected)
        {
            return;
        }

        if (playerTransform == null && playerShip != null)
        {
            playerTransform = playerShip.Transform;
        }

        if (playerTransform == null)
        {
            return;
        }

        if (spawnPopTimer > 0f)
        {
            spawnPopTimer = Mathf.Max(0f, spawnPopTimer - Time.deltaTime);
            float pt = 1f - (spawnPopTimer / SpawnPopDuration);
            float easeOut = 1f - Mathf.Pow(1f - pt, 3f);
            // Smooth bounce overshoot on spawn (0 -> 1.24 -> 1.0)
            float scalePop = pt < 0.65f ? Mathf.Lerp(0.08f, 1.24f, pt / 0.65f) : Mathf.Lerp(1.24f, 1f, (pt - 0.65f) / 0.35f);
            Vector3 arc = Vector3.up * (Mathf.Sin(pt * Mathf.PI) * 0.42f);
            transform.position = Vector3.Lerp(spawnStartPos, spawnTargetPos, easeOut) + arc;
            transform.localScale = baseScale * scalePop;
            return;
        }

        pulsePhase += Time.deltaTime * 4.4f;
        float pulse = 1f + Mathf.Sin(pulsePhase) * 0.10f;
        float squish = Mathf.Sin(pulsePhase * 1.45f) * 0.06f;
        transform.localScale = new Vector3(baseScale.x * (pulse + squish), baseScale.y * (pulse - squish), 1f);

        if (delayTimer > 0f)
        {
            delayTimer -= Time.deltaTime;
            return;
        }

        float bonusRange = playerShip != null ? Mathf.Max(0f, playerShip.BonusPickupRange) : 0f;
        float activeRadius = magnetRadius + bonusRange;
        Vector3 toPlayer = playerTransform.position - transform.position;
        float distSqr = toPlayer.sqrMagnitude;

        if (distSqr <= 0.72f * 0.72f)
        {
            CollectNow();
            return;
        }

        if (forceMagnetized || distSqr <= activeRadius * activeRadius)
        {
            forceMagnetized = true;
            float dist = Mathf.Sqrt(distSqr);
            currentPullSpeed = Mathf.Min(30f, currentPullSpeed + Time.deltaTime * 28f);
            Vector3 dir = toPlayer / Mathf.Max(0.001f, dist);
            // Subtle curved swirl pull feels silky and alive!
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f) * (swirlSign * Mathf.Clamp01(dist / 4.5f) * 0.28f);
            Vector3 moveDir = (dir + perp).normalized;
            transform.position += moveDir * (currentPullSpeed * Time.deltaTime);
            // Gentle stretch anticipation when rushing into the ship
            float rushScale = 1f + Mathf.Clamp01(currentPullSpeed / 28f) * 0.22f;
            transform.localScale = baseScale * (pulse * rushScale);
        }
    }

    private void CollectNow()
    {
        if (collected)
        {
            return;
        }

        collected = true;
        PickupAudioFeedback.PlayXpChime();
        switch (kind)
        {
            case OrbKind.MagnetSurge:
                MagnetizeAllActiveOrbs();
                onMagnetSurgeTriggered?.Invoke();
                break;
            case OrbKind.NanoRepair:
                if (playerShip != null && playerShip.IsAlive())
                {
                    playerShip.Shield = Mathf.Min(playerShip.MaxShield, playerShip.Shield + playerShip.MaxShield * 0.22f);
                    playerShip.Armor = Mathf.Min(playerShip.MaxArmor, playerShip.Armor + playerShip.MaxArmor * 0.22f);
                    playerShip.Hull = Mathf.Min(playerShip.MaxHull, playerShip.Hull + playerShip.MaxHull * 0.15f);
                }
                break;
            default:
                onXpCollected?.Invoke(xpAmount);
                break;
        }

        collectingAnim = true;
        collectTimer = 0f;
        collectStartScale = transform.localScale;
        if (playerTransform != null)
        {
            GameObject ringGo = new GameObject("XpPickupRing");
            ringGo.transform.position = transform.position;
            RingPulseVfx2D ring = ringGo.AddComponent<RingPulseVfx2D>();
            ring.Init(0.85f, new Color(orbAccentColor.r, orbAccentColor.g, orbAccentColor.b, 0.72f), 0.22f, 0.055f, false);
        }
    }

    private static Sprite GetOrCreate3DSphereSprite(ref Sprite cache, Color darkRim, Color bodyColor, Color specColor)
    {
        if (cache != null) return cache;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Vector3 lightDir = new Vector3(-0.42f, 0.56f, 0.71f).normalized;
        Vector3 viewDir = Vector3.forward;
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / (half * 0.92f);
                float ny = (y - half) / (half * 0.92f);
                float r2 = nx * nx + ny * ny;
                if (r2 > 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float r = Mathf.Sqrt(r2);
                float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - r2));
                Vector3 n = new Vector3(nx, ny, nz).normalized;

                // Soft anti-aliased sphere edge
                float alpha = Mathf.Clamp01((1f - r) * 14f);

                // Translucent glowing jelly bead: semi-clear middle, brighter glossy rim, vibrant inner core & wet specular!
                float ndl = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                float wrapDiff = Mathf.Clamp01(ndl * 0.72f + 0.28f);
                float fresnel = Mathf.Pow(1f - nz, 1.9f);
                Vector3 halfVec = (lightDir + viewDir).normalized;
                // Broad soft jelly sheen + tiny crisp wet pinpoint glint
                float softSheen = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, halfVec)), 10f);
                float crispGlint = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, halfVec)), 42f);
                // Bright floating inner pearl core (gives strong translucent "jelly" depth)
                float innerDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.08f, -0.10f));
                float innerCore = Mathf.Pow(Mathf.Clamp01(1f - innerDist / 0.52f), 2.0f);
                // Secondary subtle bottom caustic bounce (classic translucent gem/jelly look)
                float caustic = Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.26f, -0.46f)) / 0.42f), 2.2f);

                Color c = Color.Lerp(darkRim, bodyColor, wrapDiff * 0.82f + 0.18f);
                c = Color.Lerp(c, specColor, Mathf.Clamp01(innerCore * 0.58f + caustic * 0.32f + softSheen * 0.40f));
                // Vivid luminous gelatinous rim edge
                c = Color.Lerp(c, Color.Lerp(bodyColor, specColor, 0.35f) * 1.18f, fresnel * 0.65f);
                // Small crisp glossy wet droplet reflection
                c = Color.Lerp(c, new Color(0.92f, 1.0f, 1.0f, 1f), crispGlint * 0.85f);

                // Jelly translucency: clearer body (~0.58), denser bright core (~0.88), crisp glowing rim (~0.92)
                float jellyAlpha = Mathf.Clamp01(0.56f + innerCore * 0.30f + fresnel * 0.34f + crispGlint * 0.42f + caustic * 0.16f);
                c.r = Mathf.Clamp01(c.r);
                c.g = Mathf.Clamp01(c.g);
                c.b = Mathf.Clamp01(c.b);
                c.a = alpha * jellyAlpha;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply(false, true);
        cache = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cache.hideFlags = HideFlags.HideAndDontSave;
        return cache;
    }
}
