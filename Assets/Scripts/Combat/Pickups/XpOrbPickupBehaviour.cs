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

    private static Sprite cachedSphereQuadSprite;
    private static Material cachedSmallXpMat;
    private static Material cachedMediumXpMat;
    private static Material cachedEliteXpMat;
    private static Material cachedMagnetMat;
    private static Material cachedRepairMat;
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
        sr.sprite = GetSphereQuadSprite();
        sr.sortingOrder = 22;
        sr.color = Color.white;

        // Compact, saturated turquoise / sky-blue 3D plasma spheres.
        // Kept below bloom blowout threshold so they read clearly blue/cyan instead of pure white!
        Material mat;
        Color haloColor;
        float scale;
        float haloDiameter;
        switch (orbKind)
        {
            case OrbKind.MediumXp:
                mat = GetOrCreateOrbMaterial(ref cachedMediumXpMat,
                    new Color(0.45f, 0.98f, 1.0f, 1f),
                    new Color(0.02f, 0.72f, 0.96f, 1f),
                    new Color(0.0f, 0.34f, 0.86f, 1f),
                    4.4f, 0.92f);
                haloColor = new Color(0.06f, 0.76f, 1f, 0.32f);
                scale = 0.34f;
                haloDiameter = 1.70f;
                break;
            case OrbKind.EliteXp:
                mat = GetOrCreateOrbMaterial(ref cachedEliteXpMat,
                    new Color(0.58f, 1.0f, 0.98f, 1f),
                    new Color(0.06f, 0.84f, 1.0f, 1f),
                    new Color(0.02f, 0.40f, 0.92f, 1f),
                    5.4f, 1.02f);
                haloColor = new Color(0.14f, 0.88f, 1f, 0.38f);
                scale = 0.44f;
                haloDiameter = 1.85f;
                break;
            case OrbKind.MagnetSurge:
                mat = GetOrCreateOrbMaterial(ref cachedMagnetMat,
                    new Color(0.86f, 0.62f, 1.0f, 1f),
                    new Color(0.56f, 0.16f, 0.96f, 1f),
                    new Color(0.28f, 0.04f, 0.76f, 1f),
                    5.2f, 0.98f);
                haloColor = new Color(0.68f, 0.24f, 1f, 0.36f);
                scale = 0.40f;
                haloDiameter = 1.78f;
                break;
            case OrbKind.NanoRepair:
                mat = GetOrCreateOrbMaterial(ref cachedRepairMat,
                    new Color(0.52f, 1.0f, 0.68f, 1f),
                    new Color(0.08f, 0.86f, 0.34f, 1f),
                    new Color(0.02f, 0.50f, 0.18f, 1f),
                    3.4f, 0.92f);
                haloColor = new Color(0.16f, 0.94f, 0.42f, 0.34f);
                scale = 0.36f;
                haloDiameter = 1.72f;
                break;
            default:
                mat = GetOrCreateOrbMaterial(ref cachedSmallXpMat,
                    new Color(0.36f, 0.92f, 1.0f, 1f),
                    new Color(0.0f, 0.62f, 0.94f, 1f),
                    new Color(0.0f, 0.28f, 0.78f, 1f),
                    3.8f, 0.84f);
                haloColor = new Color(0.04f, 0.70f, 0.98f, 0.28f);
                scale = 0.28f;
                haloDiameter = 1.55f;
                break;
        }
        if (mat != null)
        {
            sr.sharedMaterial = mat;
        }
        else
        {
            sr.color = new Color(haloColor.r, haloColor.g, haloColor.b, 1f);
        }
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
        float pulse = 1f + Mathf.Sin(pulsePhase) * 0.11f;
        transform.localScale = baseScale * pulse;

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

    private static Material GetOrCreateOrbMaterial(ref Material cache, Color core, Color mid, Color rim, float spinSpeed, float intensity)
    {
        if (cache != null) return cache;
        Shader shader = Shader.Find("SpaceFrontier/PlasmaSphere3D");
        if (shader == null) return null;
        Material mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        mat.SetColor("_CoreColor", core);
        mat.SetColor("_MidColor", mid);
        mat.SetColor("_RimColor", rim);
        mat.SetFloat("_SpinSpeed", spinSpeed);
        mat.SetFloat("_Intensity", intensity);
        cache = mat;
        return cache;
    }

    private static Sprite GetSphereQuadSprite()
    {
        if (cachedSphereQuadSprite != null)
        {
            return cachedSphereQuadSprite;
        }

        // Full opaque white quad so PlasmaSphere3D UVs render an unclipped glowing 3D sphere + corona halo.
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] pixels = new Color32[16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        cachedSphereQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        cachedSphereQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedSphereQuadSprite;
    }
}
