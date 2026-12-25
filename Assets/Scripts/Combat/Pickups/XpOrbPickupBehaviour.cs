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

    private static Sprite cachedDiamondSprite;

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
        sr.sprite = GetDiamondSprite();
        sr.sortingOrder = 22;

        // Distinct vivid electric magenta / violet / cyan crystals with glowing additive halo
        // so XP orbs NEVER blend in with warm amber Scrap debris!
        Color haloColor = new Color(0.76f, 0.22f, 1f, 0.65f);
        float scale = 0.48f;
        switch (orbKind)
        {
            case OrbKind.MediumXp:
                sr.color = new Color(0.32f, 0.96f, 1f, 1f);
                haloColor = new Color(0.22f, 0.78f, 1f, 0.72f);
                scale = 0.58f;
                break;
            case OrbKind.EliteXp:
                sr.color = new Color(1f, 0.42f, 0.95f, 1f);
                haloColor = new Color(1f, 0.28f, 0.85f, 0.85f);
                scale = 0.78f;
                break;
            case OrbKind.MagnetSurge:
                sr.color = new Color(0.95f, 0.38f, 1f, 1f);
                haloColor = new Color(0.86f, 0.24f, 1f, 0.85f);
                scale = 0.72f;
                break;
            case OrbKind.NanoRepair:
                sr.color = new Color(0.28f, 1f, 0.44f, 1f);
                haloColor = new Color(0.22f, 1f, 0.44f, 0.78f);
                scale = 0.64f;
                break;
            default:
                sr.color = new Color(0.88f, 0.36f, 1f, 1f);
                haloColor = new Color(0.72f, 0.18f, 1f, 0.72f);
                scale = 0.48f;
                break;
        }
        go.transform.localScale = Vector3.one * scale;
        CombatGlowUtility.AddGlow(go.transform, "XpHalo", Vector3.zero, haloColor, 2.3f, 21, 0f, 0f);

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

        pulsePhase += Time.deltaTime * 5.2f;
        float pulse = 1f + Mathf.Sin(pulsePhase) * 0.16f;
        transform.localScale = baseScale * pulse;
        transform.Rotate(0f, 0f, 75f * Time.deltaTime);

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

    private static Sprite GetDiamondSprite()
    {
        if (cachedDiamondSprite != null)
        {
            return cachedDiamondSprite;
        }

        const int size = 24;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - half) / half;
                float dy = Mathf.Abs(y - half) / half;
                float manhattan = dx + dy;
                if (manhattan <= 0.92f)
                {
                    float core = 1f - Mathf.Clamp01(manhattan / 0.92f);
                    float edge = manhattan > 0.62f ? 0.65f : 1f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(core * 1.4f) * edge));
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        cachedDiamondSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 24f);
        return cachedDiamondSprite;
    }
}
