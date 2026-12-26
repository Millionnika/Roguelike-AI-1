using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dynamic moving-ship event: escort an allied transport to a live WarpPortal2D jump gate
/// while timed enemy raider squads warp in to intercept it. On arrival, the transport enters
/// the portal, drops XP & Scrap orbs, and both ship & portal vanish cleanly!
/// </summary>
public sealed class ConvoyEscortEventController : MonoBehaviour
{
    public bool IsActive { get; private set; }
    public bool IsCompleted { get; private set; }
    public float Progress01 { get; private set; }
    public float ShieldPercent => maxHp > 0f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
    public bool PlayerInRange { get; private set; }
    public Transform ConvoyTransform => convoyGo != null ? convoyGo.transform : null;
    public string StatusText
    {
        get
        {
            if (!IsActive) return string.Empty; // Completed events disappear cleanly from Overview!
            string esc = PlayerInRange
                ? (GameSettingsService.IsRussian ? "в эскорте" : "escorting")
                : (GameSettingsService.IsRussian ? "подлетите ближе!" : "move closer!");
            return GameSettingsService.IsRussian
                ? $"Конвой: {Mathf.RoundToInt(Progress01 * 100f)}% | HP {Mathf.RoundToInt(ShieldPercent * 100f)}% | {esc}"
                : $"Convoy: {Mathf.RoundToInt(Progress01 * 100f)}% | HP {Mathf.RoundToInt(ShieldPercent * 100f)}% | {esc}";
        }
    }

    private GameObject convoyGo;
    private GameObject beaconGo;
    private LineRenderer escortRing;
    private LineRenderer pathLine;
    private Vector3[] waypoints;
    private int currentWpIndex;
    private float segmentT;
    private float totalRouteLength;
    private float traveledDist;
    private float maxHp = 650f;
    private Vector3 baseShipScale = Vector3.one;
    private Vector3 endPos;
    private float currentHp = 650f;
    private float speed = 1.65f;
    private float escortRadius = 11f;
    private float waveTimer = 7f;
    private float portalExitTimer = -1f;
    private const float PortalExitDuration = 0.85f;
    private Vector3 exitStartPos;
    private SpriteRenderer convoyBodySr;
    private SpriteRenderer portalSrRef;
    private const float WaveInterval = 13f;
    private Action<Vector3> onSpawnWave;
    private Action<Vector3> onCompleted;

    public void Begin(Transform worldRoot, Vector3 playerPos, Sprite convoySprite, Quaternion bodyLocalRotation, Action<Vector3> spawnWaveCb, Action<Vector3> completedCb)
    {
        Cleanup();
        onSpawnWave = spawnWaveCb;
        onCompleted = completedCb;

        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
        Vector3 p0 = playerPos + dir * 7f;
        Vector3 p1 = p0 + dir * 24f + perp * UnityEngine.Random.Range(-11f, 11f);
        Vector3 p2 = p1 + dir * 26f + perp * UnityEngine.Random.Range(-11f, 11f);
        Vector3 p3 = p2 + dir * 24f;
        p0.z = p1.z = p2.z = p3.z = 0f;
        waypoints = new[] { p0, p1, p2, p3 };
        currentWpIndex = 0;
        segmentT = 0f;
        traveledDist = 0f;
        totalRouteLength = Vector3.Distance(p0, p1) + Vector3.Distance(p1, p2) + Vector3.Distance(p2, p3);
        endPos = p3;

        maxHp = 650f;
        currentHp = maxHp;
        speed = 1.65f;
        Progress01 = 0f;
        IsActive = true;
        IsCompleted = false;
        portalExitTimer = -1f;
        waveTimer = 5f;

        convoyGo = new GameObject("AlliedConvoyShip");
        if (worldRoot != null) convoyGo.transform.SetParent(worldRoot, true);
        convoyGo.transform.position = p0;
        Vector3 initDir = (p1 - p0).normalized;
        // Root +Y ALWAYS points along flight direction; child Body applies the prefab's own nose rotation!
        float rotZ = Mathf.Atan2(initDir.y, initDir.x) * Mathf.Rad2Deg - 90f;
        convoyGo.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

        GameObject bodyGo = new GameObject("Body", typeof(SpriteRenderer));
        bodyGo.transform.SetParent(convoyGo.transform, false);
        bodyGo.transform.localPosition = Vector3.zero;
        bodyGo.transform.localRotation = bodyLocalRotation;
        SpriteRenderer sr = bodyGo.GetComponent<SpriteRenderer>();
        sr.sprite = convoySprite != null ? convoySprite : CreateFallbackSprite();
        sr.color = Color.white;
        sr.sortingOrder = 6;
        convoyBodySr = sr;
        if (convoySprite != null)
        {
            float maxDim = Mathf.Max(0.5f, Mathf.Max(convoySprite.bounds.size.x, convoySprite.bounds.size.y));
            float targetScale = 3.2f / maxDim;
            bodyGo.transform.localScale = Vector3.one * targetScale;
        }
        else
        {
            bodyGo.transform.localScale = new Vector3(1.6f, 2.4f, 1f);
        }
        baseShipScale = convoyGo.transform.localScale;
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(convoyGo, VolumetricSpritePreset.Ship);

        // Smooth radial cyan-blue engine thruster glow strictly behind stern (-Y in root space)!
        CombatGlowUtility.AddGlow(convoyGo.transform, "ConvoyEngineGlow", new Vector3(0f, -1.65f, 0f), new Color(0.22f, 0.88f, 1f, 0.86f), 1.55f, 5, 0f, 0f);

        // Translucent cyan escort zone ring
        GameObject ringGo = new GameObject("EscortRing");
        ringGo.transform.SetParent(convoyGo.transform, false);
        escortRing = ringGo.AddComponent<LineRenderer>();
        escortRing.useWorldSpace = true;
        escortRing.loop = true;
        escortRing.positionCount = 40;
        escortRing.startWidth = 0.08f;
        escortRing.endWidth = 0.08f;
        escortRing.sortingOrder = -1;
        Shader addSh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
        if (addSh != null)
        {
            Material mat = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetColor("_Color", new Color(0.24f, 0.88f, 1f, 0.55f));
            mat.SetFloat("_Intensity", 1.1f);
            escortRing.sharedMaterial = mat;
        }

        // Extraction warp portal vortex at endPos
        beaconGo = new GameObject("ConvoyWarpPortal");
        if (worldRoot != null) beaconGo.transform.SetParent(worldRoot, true);
        beaconGo.transform.position = endPos;
        beaconGo.transform.localScale = new Vector3(4.8f, 4.8f, 1f);
        SpriteRenderer portalSr = beaconGo.AddComponent<SpriteRenderer>();
        portalSr.sprite = CreateFallbackSprite();
        portalSr.sortingOrder = 1;
        portalSrRef = portalSr;
        Shader portalShader = Shader.Find("SpaceFrontier/WarpPortal2D");
        if (portalShader != null)
        {
            Material pMat = new Material(portalShader) { hideFlags = HideFlags.HideAndDontSave };
            portalSr.sharedMaterial = pMat;
        }
        else
        {
            portalSr.color = new Color(0.22f, 0.92f, 1f, 0.72f);
        }

        GameObject lineGo = new GameObject("ConvoyRouteLine");
        lineGo.transform.SetParent(beaconGo.transform, false);
        pathLine = lineGo.AddComponent<LineRenderer>();
        pathLine.useWorldSpace = true;
        pathLine.positionCount = 2;
        pathLine.startWidth = 0.06f;
        pathLine.endWidth = 0.06f;
        pathLine.sortingOrder = -2;
        pathLine.startColor = new Color(0.2f, 0.9f, 0.6f, 0.25f);
        pathLine.endColor = new Color(0.2f, 1f, 0.5f, 0.65f);
        if (addSh != null) pathLine.sharedMaterial = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
    }

    internal void Tick(float deltaTime, Transform playerTransform, IReadOnlyList<EnemyShip> enemies)
    {
        if (!IsActive || convoyGo == null) return;
        float dt = Mathf.Max(0f, deltaTime);

        // Cinematic warp-jump exit: charge flare -> hyper-stretch dive into portal -> crisp flash & ripple fade!
        if (portalExitTimer >= 0f)
        {
            portalExitTimer += dt;
            float t = Mathf.Clamp01(portalExitTimer / PortalExitDuration);

            if (t < 0.42f)
            {
                float charge = t / 0.42f;
                if (convoyBodySr != null)
                {
                    convoyBodySr.color = Color.Lerp(Color.white, new Color(0.55f, 0.96f, 1f, 1f), charge);
                }
                convoyGo.transform.position = Vector3.Lerp(exitStartPos, endPos, charge * 0.25f);
                if (beaconGo != null)
                {
                    float ps = 4.8f * (1f + charge * 0.28f);
                    beaconGo.transform.localScale = new Vector3(ps, ps, 1f);
                }
            }
            else
            {
                float jump = Mathf.Clamp01((t - 0.42f) / 0.58f);
                float easeIn = jump * jump;
                convoyGo.transform.position = Vector3.Lerp(Vector3.Lerp(exitStartPos, endPos, 0.25f), endPos, easeIn);
                // Hyper-jump elongation along ship forward (+Y) axis!
                float stretchX = Mathf.Lerp(1f, 0.14f, easeIn);
                float stretchY = Mathf.Lerp(1f, 2.85f, Mathf.Sin(jump * Mathf.PI));
                convoyGo.transform.localScale = new Vector3(baseShipScale.x * stretchX, baseShipScale.y * stretchY, baseShipScale.z);
                if (convoyBodySr != null)
                {
                    convoyBodySr.color = new Color(0.62f, 0.98f, 1f, 1f - easeIn);
                }
                if (beaconGo != null)
                {
                    float gateClose = 1f - easeIn * easeIn;
                    beaconGo.transform.localScale = new Vector3(6.1f * gateClose, 6.1f * gateClose, 1f);
                }
                if (portalSrRef != null)
                {
                    Color pc = portalSrRef.color;
                    pc.a = 1f - easeIn;
                    portalSrRef.color = pc;
                }
            }

            if (t >= 1f)
            {
                IsCompleted = true;
                IsActive = false;
                Vector3 dropPos = endPos;
                if (convoyGo != null) Destroy(convoyGo);
                if (beaconGo != null) Destroy(beaconGo);
                onCompleted?.Invoke(dropPos);
            }
            return;
        }

        float playerDist = playerTransform != null ? Vector2.Distance(playerTransform.position, convoyGo.transform.position) : 999f;
        PlayerInRange = playerDist <= escortRadius;

        float moveMul = PlayerInRange ? 1.30f : 0.50f;
        float stepDist = speed * moveMul * dt;
        traveledDist = Mathf.Min(totalRouteLength, traveledDist + stepDist);
        Progress01 = Mathf.Clamp01(traveledDist / Mathf.Max(1f, totalRouteLength));

        if (waypoints != null && currentWpIndex < waypoints.Length - 1)
        {
            Vector3 a = waypoints[currentWpIndex];
            Vector3 b = waypoints[currentWpIndex + 1];
            float segLen = Mathf.Max(0.1f, Vector3.Distance(a, b));
            segmentT += stepDist / segLen;
            while (segmentT >= 1f && currentWpIndex < waypoints.Length - 2)
            {
                segmentT -= 1f;
                currentWpIndex++;
                a = waypoints[currentWpIndex];
                b = waypoints[currentWpIndex + 1];
                segLen = Mathf.Max(0.1f, Vector3.Distance(a, b));
            }
            convoyGo.transform.position = Vector3.Lerp(a, b, Mathf.Clamp01(segmentT));
            Vector3 segDir = (b - a);
            if (segDir.sqrMagnitude > 0.01f)
            {
                float targetAng = Mathf.Atan2(segDir.y, segDir.x) * Mathf.Rad2Deg - 90f;
                convoyGo.transform.rotation = Quaternion.Slerp(convoyGo.transform.rotation, Quaternion.Euler(0f, 0f, targetAng), dt * 2.8f);
            }
        }

        if (PlayerInRange)
        {
            currentHp = Mathf.Min(maxHp, currentHp + 8f * dt);
        }

        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyShip e = enemies[i];
                if (e == null || !e.IsAlive() || e.Transform == null) continue;
                float d = Vector2.Distance(e.Transform.position, convoyGo.transform.position);
                if (d < 4.5f)
                {
                    currentHp = Mathf.Max(20f, currentHp - 6f * dt);
                }
            }
        }

        UpdateVisuals();

        waveTimer -= dt;
        if (waveTimer <= 0f)
        {
            waveTimer = WaveInterval;
            onSpawnWave?.Invoke(convoyGo.transform.position);
        }

        if (Progress01 >= 1f)
        {
            portalExitTimer = 0f;
            exitStartPos = convoyGo.transform.position;
            CombatGlowUtility.AddGlow(beaconGo != null ? beaconGo.transform : convoyGo.transform, "ConvoyJumpFlash", Vector3.zero, new Color(0.42f, 0.96f, 1f, 0.95f), 4.6f, 12, 0f, 0f);
            CombatJuiceAudio.PlayLevelUp();
            if (escortRing != null) escortRing.enabled = false;
            if (pathLine != null) pathLine.enabled = false;
        }
    }

    private void UpdateVisuals()
    {
        if (escortRing != null && convoyGo != null)
        {
            Vector3 c = convoyGo.transform.position;
            float pulse = 1f + Mathf.Sin(Time.time * 2.5f) * 0.02f;
            float r = escortRadius * pulse;
            for (int i = 0; i < escortRing.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / escortRing.positionCount;
                escortRing.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r, 0f));
            }
            Color rc = PlayerInRange ? new Color(0.24f, 1f, 0.56f, 0.65f) : new Color(0.24f, 0.85f, 1f, 0.42f);
            escortRing.startColor = rc;
            escortRing.endColor = rc;
        }
        if (pathLine != null && convoyGo != null && waypoints != null && currentWpIndex < waypoints.Length - 1)
        {
            int rem = waypoints.Length - currentWpIndex;
            pathLine.positionCount = rem;
            pathLine.SetPosition(0, convoyGo.transform.position);
            for (int i = 1; i < rem; i++)
            {
                pathLine.SetPosition(i, waypoints[currentWpIndex + i]);
            }
        }
    }

    public void Cleanup()
    {
        IsActive = false;
        IsCompleted = false;
        Progress01 = 0f;
        PlayerInRange = false;
        portalExitTimer = -1f;
        if (convoyGo != null) Destroy(convoyGo);
        if (beaconGo != null) Destroy(beaconGo);
        convoyGo = null;
        beaconGo = null;
        escortRing = null;
        pathLine = null;
    }

    private static Sprite CreateFallbackSprite()
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[256];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
