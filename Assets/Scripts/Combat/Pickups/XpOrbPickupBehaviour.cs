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

        Vector2 scatter = UnityEngine.Random.insideUnitCircle * 0.45f;
        go.transform.position = new Vector3(worldPosition.x + scatter.x, worldPosition.y + scatter.y, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSphereQuadSprite();
        sr.sortingOrder = 22;
        sr.color = Color.white;

        // Animated glowing 3D cyan-blue plasma spheres for XP (distinct from warm amber Scrap!)
        Material mat;
        Color haloColor;
        float scale;
        float haloDiameter;
        switch (orbKind)
        {
            case OrbKind.MediumXp:
                mat = GetOrCreateOrbMaterial(ref cachedMediumXpMat,
                    new Color(0.95f, 1.0f, 1.0f, 1f),
                    new Color(0.18f, 0.88f, 1.0f, 1f),
                    new Color(0.02f, 0.48f, 1.0f, 1f),
                    4.4f, 2.05f);
                haloColor = new Color(0.18f, 0.86f, 1f, 0.90f);
                scale = 0.72f;
                haloDiameter = 3.1f;
                break;
            case OrbKind.EliteXp:
                mat = GetOrCreateOrbMaterial(ref cachedEliteXpMat,
                    new Color(1.0f, 1.0f, 1.0f, 1f),
                    new Color(0.32f, 0.94f, 1.0f, 1f),
                    new Color(0.08f, 0.56f, 1.0f, 1f),
                    5.4f, 2.30f);
                haloColor = new Color(0.28f, 0.92f, 1f, 1.0f);
                scale = 0.92f;
                haloDiameter = 3.6f;
                break;
            case OrbKind.MagnetSurge:
                mat = GetOrCreateOrbMaterial(ref cachedMagnetMat,
                    new Color(0.96f, 0.90f, 1.0f, 1f),
                    new Color(0.68f, 0.30f, 1.0f, 1f),
                    new Color(0.36f, 0.10f, 0.95f, 1f),
                    5.2f, 1.95f);
                haloColor = new Color(0.76f, 0.28f, 1f, 0.90f);
                scale = 0.80f;
                haloDiameter = 3.2f;
                break;
            case OrbKind.NanoRepair:
                mat = GetOrCreateOrbMaterial(ref cachedRepairMat,
                    new Color(0.92f, 1.0f, 0.95f, 1f),
                    new Color(0.18f, 1.0f, 0.48f, 1f),
                    new Color(0.04f, 0.74f, 0.26f, 1f),
                    3.4f, 1.92f);
                haloColor = new Color(0.20f, 1f, 0.46f, 0.88f);
                scale = 0.74f;
                haloDiameter = 3.0f;
                break;
            default:
                mat = GetOrCreateOrbMaterial(ref cachedSmallXpMat,
                    new Color(0.90f, 0.99f, 1.0f, 1f),
                    new Color(0.14f, 0.76f, 1.0f, 1f),
                    new Color(0.02f, 0.40f, 1.0f, 1f),
                    3.8f, 1.88f);
                haloColor = new Color(0.14f, 0.80f, 1f, 0.84f);
                scale = 0.58f;
                haloDiameter = 2.85f;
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
        go.transform.localScale = Vector3.one * scale;
        CombatGlowUtility.AddGlow(go.transform, "XpHalo", Vector3.zero, haloColor, haloDiameter, 21, 0f, 0f);

        XpOrbPickupBehaviour orb = go.AddComponent<XpOrbPickupBehaviour>();
        orb.kind = orbKind;
        orb.xpAmount = Mathf.Max(1, xp);
        orb.playerShip = player;
        orb.playerTransform = player != null ? player.Transform : null;
        orb.baseScale = go.transform.localScale;
        orb.pulsePhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        orb.onXpCollected = xpCallback;
        orb.onMagnetSurgeTriggered = magnetSurgeCallback;
        return orb;
    }

    private void Update()
    {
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

        pulsePhase += Time.deltaTime * 4.6f;
        float pulse = 1f + Mathf.Sin(pulsePhase) * 0.14f;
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
            currentPullSpeed = Mathf.Min(28f, currentPullSpeed + Time.deltaTime * 24f);
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, currentPullSpeed * Time.deltaTime);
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

        Destroy(gameObject);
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
