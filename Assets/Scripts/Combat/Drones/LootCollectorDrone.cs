using UnityEngine;

/// <summary>
/// Autonomous salvage drone that actively fetches Scrap pickups across the sector
/// while intentionally leaving XP orbs for the player to collect manually!
/// </summary>
[DisallowMultipleComponent]
public sealed class LootCollectorDrone : MonoBehaviour
{
    private Transform playerTransform;
    private Transform targetScrap;
    private float moveSpeed = 12.5f;
    private float orbitAngle;
    private float searchTimer;
    private static Sprite cachedSprite;

    public static LootCollectorDrone Spawn(Transform worldRoot, Transform player)
    {
        GameObject go = new GameObject("LootCollectorDrone");
        if (worldRoot != null) go.transform.SetParent(worldRoot, true);
        go.transform.position = player != null ? player.position + Vector3.right * 2.2f : Vector3.zero;
        LootCollectorDrone drone = go.AddComponent<LootCollectorDrone>();
        drone.Initialize(player);
        return drone;
    }

    public void Initialize(Transform player)
    {
        playerTransform = player;
        orbitAngle = Random.value * Mathf.PI * 2f;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = GetDroneSprite();
        sr.color = new Color(1f, 0.86f, 0.28f, 1f);
        sr.sortingOrder = 46;
        transform.localScale = Vector3.one * 0.42f;

        // Subtle golden-teal halo so salvage drone is unmistakably different from combat drones
        CombatGlowUtility.AddGlow(transform, "SalvageGlow", Vector3.zero, new Color(1f, 0.82f, 0.24f, 0.48f), 1.6f, 45, 0f, 0f);
    }

    private void Update()
    {
        if (playerTransform == null) return;
        float dt = Time.deltaTime;

        searchTimer -= dt;
        if (targetScrap == null || searchTimer <= 0f)
        {
            searchTimer = 0.25f;
            targetScrap = FindNearestScrap();
        }

        Vector3 dest;
        if (targetScrap != null)
        {
            dest = targetScrap.position;
            float d = Vector2.Distance(transform.position, dest);
            if (d <= 0.9f)
            {
                // Deliver scrap swiftly straight into player's magnet vacuum!
                ScrapPickupBehaviour pb = targetScrap.GetComponent<ScrapPickupBehaviour>();
                if (pb != null) pb.ForceVacuumToPlayer(playerTransform);
                targetScrap = null;
            }
        }
        else
        {
            orbitAngle += dt * 1.4f;
            dest = playerTransform.position + new Vector3(Mathf.Cos(orbitAngle) * 2.6f, Mathf.Sin(orbitAngle) * 2.6f, 0f);
        }

        Vector3 toDest = dest - transform.position;
        if (toDest.sqrMagnitude > 0.02f)
        {
            Vector3 next = Vector3.MoveTowards(transform.position, dest, moveSpeed * dt);
            transform.position = next;
            float ang = Mathf.Atan2(toDest.y, toDest.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 0f, ang), dt * 8f);
        }
    }

    private Transform FindNearestScrap()
    {
        ScrapPickupBehaviour[] all = FindObjectsByType<ScrapPickupBehaviour>(FindObjectsSortMode.None);
        Transform best = null;
        float bestSq = 45f * 45f;
        for (int i = 0; i < all.Length; i++)
        {
            ScrapPickupBehaviour p = all[i];
            if (p == null) continue;
            float sq = (p.transform.position - transform.position).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                best = p.transform;
            }
        }
        return best;
    }

    private static Sprite GetDroneSprite()
    {
        if (cachedSprite != null) return cachedSprite;
        const int sz = 32;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float nx = (x - 15.5f) / 15.5f;
            float ny = (y - 15.5f) / 15.5f;
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float hex = Mathf.Max(Mathf.Abs(nx) * 0.95f + Mathf.Abs(ny) * 0.5f, Mathf.Abs(ny));
            float a = hex < 0.78f ? 1f : 0f;
            Color c = r < 0.35f ? new Color(0.28f, 0.96f, 1f, a) : new Color(0.95f, 0.78f, 0.28f, a);
            tex.SetPixel(x, y, c);
        }
        tex.Apply(false, true);
        cachedSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedSprite;
    }
}
