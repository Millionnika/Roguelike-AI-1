using UnityEngine;

/// <summary>
/// Autonomous salvage drone that smoothly fetches Scrap pickups across the sector
/// with a magnetic tractor beam while leaving XP orbs for the player to collect manually.
/// Recalls cleanly into the hangar during sector warp jumps just like combat drones.
/// </summary>
[DisallowMultipleComponent]
public sealed class LootCollectorDrone : MonoBehaviour
{
    private Transform playerTransform;
    private Transform targetScrap;
    private SpriteRenderer bodyRenderer;
    private GameObject glowObject;
    private LineRenderer tractorBeam;
    private Material tractorBeamMat;
    private Vector3 smoothVelocity;
    private float moveSpeed = 13.5f;
    private float orbitAngle;
    private float searchTimer;
    private float beamPulseTimer;
    private bool recallingToHangar;
    private bool dockedInHangar;
    private static Sprite cachedSprite;

    public static LootCollectorDrone Spawn(Transform worldRoot, Transform player)
    {
        GameObject go = new GameObject("LootCollectorDrone");
        if (worldRoot != null) go.transform.SetParent(worldRoot, true);
        go.transform.position = player != null ? player.position + Vector3.right * 2.4f : Vector3.zero;
        LootCollectorDrone drone = go.AddComponent<LootCollectorDrone>();
        drone.Initialize(player);
        return drone;
    }

    public void Initialize(Transform player)
    {
        playerTransform = player;
        orbitAngle = Random.value * Mathf.PI * 2f;

        bodyRenderer = GetComponent<SpriteRenderer>();
        if (bodyRenderer == null) bodyRenderer = gameObject.AddComponent<SpriteRenderer>();
        bodyRenderer.sprite = GetDroneSprite();
        bodyRenderer.color = Color.white;
        bodyRenderer.sortingOrder = 46;
        transform.localScale = Vector3.one * 0.56f;

        glowObject = new GameObject("SalvageGlowHolder");
        glowObject.transform.SetParent(transform, false);
        CombatGlowUtility.AddGlow(glowObject.transform, "SalvageGlow", new Vector3(0f, 0.05f, 0f), new Color(0.24f, 0.96f, 0.88f, 0.45f), 1.65f, 45, 0f, 0f);
        CombatGlowUtility.AddGlow(glowObject.transform, "SalvageThruster", new Vector3(0f, -0.52f, 0f), new Color(1f, 0.78f, 0.24f, 0.72f), 0.75f, 45, 0f, 0f);

        // Animated magnetic tractor beam (pulls scrap smoothly into the drone's front prongs)
        GameObject beamGo = new GameObject("TractorBeam");
        beamGo.transform.SetParent(transform, false);
        tractorBeam = beamGo.AddComponent<LineRenderer>();
        tractorBeam.useWorldSpace = true;
        tractorBeam.positionCount = 2;
        tractorBeam.startWidth = 0.20f;
        tractorBeam.endWidth = 0.06f;
        tractorBeam.sortingOrder = 44;
        Shader addSh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
        if (addSh != null)
        {
            tractorBeamMat = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
            tractorBeamMat.SetColor("_Color", new Color(0.28f, 1f, 0.88f, 0.92f));
            tractorBeamMat.SetFloat("_Intensity", 1.35f);
            tractorBeam.sharedMaterial = tractorBeamMat;
        }
        else
        {
            tractorBeam.material = new Material(Shader.Find("Sprites/Default"));
        }
        tractorBeam.startColor = new Color(0.28f, 1f, 0.88f, 0.92f);
        tractorBeam.endColor = new Color(1f, 0.88f, 0.34f, 0.95f);
        tractorBeam.enabled = false;
    }

    public void RecallToHangar(bool recall)
    {
        recallingToHangar = recall;
        targetScrap = null;
        if (tractorBeam != null) tractorBeam.enabled = false;
        if (!recall)
        {
            dockedInHangar = false;
            smoothVelocity = Vector3.zero;
            if (playerTransform != null)
            {
                transform.position = playerTransform.position + new Vector3(Mathf.Cos(orbitAngle) * 2.8f, Mathf.Sin(orbitAngle) * 2.8f, 0f);
            }
            SetVisualActive(true);
        }
    }

    private void SetVisualActive(bool active)
    {
        if (bodyRenderer != null) bodyRenderer.enabled = active;
        if (glowObject != null) glowObject.SetActive(active);
        if (!active && tractorBeam != null) tractorBeam.enabled = false;
    }

    private void Update()
    {
        if (playerTransform == null) return;
        float dt = Time.deltaTime;

        if (recallingToHangar)
        {
            if (dockedInHangar) return;
            transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, 24f * dt);
            if ((transform.position - playerTransform.position).sqrMagnitude < 0.4f)
            {
                dockedInHangar = true;
                SetVisualActive(false);
            }
            return;
        }

        // Safety catch if player teleported far away
        float gapToPlayer = (transform.position - playerTransform.position).magnitude;
        if (gapToPlayer > 48f)
        {
            transform.position = playerTransform.position + Vector3.right * 2.8f;
            smoothVelocity = Vector3.zero;
            targetScrap = null;
        }

        searchTimer -= dt;
        if (targetScrap == null || searchTimer <= 0f)
        {
            searchTimer = 0.25f;
            targetScrap = FindNearestScrap();
        }

        Vector3 dest;
        bool pulling = false;
        if (targetScrap != null)
        {
            Vector3 scrapPos = targetScrap.position;
            float d = Vector2.Distance(transform.position, scrapPos);
            if (d <= 4.2f)
            {
                // Hover calmly nearby while reeling the scrap in with the glowing tractor beam!
                pulling = true;
                dest = scrapPos + (transform.position - scrapPos).normalized * 1.9f;
                beamPulseTimer += dt;
                UpdateTractorBeam(scrapPos);

                if (d <= 2.45f || beamPulseTimer >= 0.45f)
                {
                    ScrapPickupBehaviour pb = targetScrap.GetComponent<ScrapPickupBehaviour>();
                    if (pb != null) pb.ForceVacuumToPlayer(playerTransform);
                    targetScrap = null;
                    beamPulseTimer = 0f;
                    pulling = false;
                }
            }
            else
            {
                dest = scrapPos;
                beamPulseTimer = 0f;
            }
        }
        else
        {
            orbitAngle += dt * 0.85f;
            dest = playerTransform.position + new Vector3(
                Mathf.Cos(orbitAngle) * 3.1f,
                Mathf.Sin(orbitAngle) * 2.3f,
                0f);
            beamPulseTimer = 0f;
        }

        if (tractorBeam != null && !pulling) tractorBeam.enabled = false;

        // Silky SmoothDamp movement (eliminates jitter & sudden snaps!)
        float effectiveSpeed = gapToPlayer > 14f ? Mathf.Max(moveSpeed, 20f) : moveSpeed;
        transform.position = Vector3.SmoothDamp(transform.position, dest, ref smoothVelocity, 0.28f, effectiveSpeed, dt);

        Vector2 lookDir = pulling && targetScrap != null
            ? (Vector2)(targetScrap.position - transform.position)
            : (Vector2)smoothVelocity;
        if (lookDir.sqrMagnitude > 0.04f)
        {
            float targetAng = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, 0f, targetAng), 240f * dt);
        }
    }

    private void UpdateTractorBeam(Vector3 scrapPos)
    {
        if (tractorBeam == null) return;
        tractorBeam.enabled = true;
        Vector3 emitter = transform.position + transform.up * 0.36f;
        tractorBeam.SetPosition(0, new Vector3(emitter.x, emitter.y, 0f));
        tractorBeam.SetPosition(1, new Vector3(scrapPos.x, scrapPos.y, 0f));
        float pulse = 0.78f + 0.32f * Mathf.Sin(Time.time * 24f);
        tractorBeam.startWidth = 0.22f * pulse;
        tractorBeam.endWidth = 0.06f * pulse;
    }

    private float nextScrapScanTime;
    private Transform cachedScrapTarget;

    private Transform FindNearestScrap()
    {
        if (cachedScrapTarget != null && !cachedScrapTarget.gameObject.activeInHierarchy)
        {
            cachedScrapTarget = null;
        }
        if (Time.unscaledTime < nextScrapScanTime)
        {
            return cachedScrapTarget;
        }
        // Throttle full-scene ScrapPickupBehaviour scan to ~4.5 Hz instead of every frame!
        nextScrapScanTime = Time.unscaledTime + 0.22f;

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
        cachedScrapTarget = best;
        return best;
    }

    /// <summary>Crisp 64x64 procedural sci-fi salvage drone with twin front magnetic prongs & glowing cyan core.</summary>
    private static Sprite GetDroneSprite()
    {
        if (cachedSprite != null) return cachedSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float nx = (x - half) / half;
            float ny = (y - half) / half;
            float ax = Mathf.Abs(nx);
            float r = Mathf.Sqrt(nx * nx + ny * ny);

            // Armored hexagonal chassis
            bool chassis = ny >= -0.62f && ny <= 0.36f && ax <= 0.62f - Mathf.Abs(ny + 0.12f) * 0.42f;
            // Twin front magnetic collector prongs (+Y nose)
            bool prongLeft = nx >= -0.52f && nx <= -0.26f && ny >= 0.20f && ny <= 0.86f;
            bool prongRight = nx >= 0.26f && nx <= 0.52f && ny >= 0.20f && ny <= 0.86f;
            bool prongTip = (prongLeft || prongRight) && ny >= 0.72f;
            // Side stabilizer wings
            bool wing = ax >= 0.48f && ax <= 0.82f && ny >= -0.40f && ny <= 0.08f && ax <= 0.82f - (ny + 0.40f) * 0.5f;
            // Central magnetic reactor core
            bool core = r < 0.22f;
            bool coreRing = r >= 0.22f && r < 0.31f;

            if (!chassis && !prongLeft && !prongRight && !wing)
            {
                tex.SetPixel(x, y, Color.clear);
                continue;
            }

            Color col = new Color(0.24f, 0.32f, 0.40f, 1f); // Dark gunmetal hull
            if (chassis && (ax > 0.38f || ny < -0.44f)) col = new Color(0.92f, 0.72f, 0.22f, 1f); // Industrial salvage amber trim
            if (wing) col = new Color(0.32f, 0.40f, 0.48f, 1f);
            if (prongLeft || prongRight) col = prongTip ? new Color(0.34f, 0.98f, 0.92f, 1f) : new Color(0.86f, 0.70f, 0.24f, 1f);
            if (coreRing) col = new Color(0.10f, 0.56f, 0.62f, 1f);
            if (core) col = new Color(0.55f, 1f, 0.96f, 1f);
            tex.SetPixel(x, y, col);
        }
        tex.Apply(false, true);
        cachedSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedSprite;
    }

    private void OnDestroy()
    {
        if (tractorBeamMat != null) Destroy(tractorBeamMat);
    }
}
