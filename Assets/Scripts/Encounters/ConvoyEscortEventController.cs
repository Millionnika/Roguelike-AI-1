using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dynamic moving-ship event: escort an allied transport to a jump beacon while
/// timed enemy raider squads warp in with a bright flash to intercept it.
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
            if (!IsActive && !IsCompleted) return string.Empty;
            if (IsCompleted) return GameSettingsService.IsRussian
                ? "★ КОНВОЙ СПАСЁН! Награда получена."
                : "★ CONVOY SAVED! Reward granted.";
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
    private Vector3 startPos;
    private Vector3 endPos;
    private float maxHp = 650f;
    private float currentHp = 650f;
    private float speed = 1.65f;
    private float escortRadius = 11f;
    private float waveTimer = 7f;
    private const float WaveInterval = 13f;
    private Action<Vector3> onSpawnWave;
    private Action onCompleted;

    public void Begin(Transform worldRoot, Vector3 playerPos, Sprite convoySprite, Action<Vector3> spawnWaveCb, Action completedCb)
    {
        Cleanup();
        onSpawnWave = spawnWaveCb;
        onCompleted = completedCb;

        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        startPos = playerPos + dir * 7f;
        startPos.z = 0f;
        endPos = startPos + dir * 34f;
        endPos.z = 0f;

        maxHp = 650f;
        currentHp = maxHp;
        Progress01 = 0f;
        IsActive = true;
        IsCompleted = false;
        waveTimer = 5f;

        convoyGo = new GameObject("AlliedConvoyShip");
        if (worldRoot != null) convoyGo.transform.SetParent(worldRoot, true);
        convoyGo.transform.position = startPos;
        float rotZ = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        convoyGo.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

        SpriteRenderer sr = convoyGo.AddComponent<SpriteRenderer>();
        sr.sprite = convoySprite != null ? convoySprite : CreateFallbackSprite();
        sr.color = new Color(0.72f, 0.96f, 1f, 1f);
        sr.sortingOrder = 6;
        if (convoySprite != null)
        {
            float maxDim = Mathf.Max(0.5f, Mathf.Max(convoySprite.bounds.size.x, convoySprite.bounds.size.y));
            float targetScale = 2.6f / maxDim;
            convoyGo.transform.localScale = Vector3.one * targetScale;
        }
        else
        {
            convoyGo.transform.localScale = new Vector3(1.6f, 2.4f, 1f);
        }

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

        // Extraction jump beacon
        beaconGo = new GameObject("ConvoyExtractionBeacon");
        if (worldRoot != null) beaconGo.transform.SetParent(worldRoot, true);
        beaconGo.transform.position = endPos;
        CombatGlowUtility.AddGlow(beaconGo.transform, "BeaconGlow", Vector3.zero, new Color(0.18f, 1f, 0.55f, 0.65f), 4.2f, 0, 0f, 0f);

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
        if (!IsActive || IsCompleted || convoyGo == null) return;

        float dt = Mathf.Max(0f, deltaTime);
        float playerDist = playerTransform != null ? Vector2.Distance(playerTransform.position, convoyGo.transform.position) : 999f;
        PlayerInRange = playerDist <= escortRadius;

        // Convoy advances faster when player stays inside escort ring
        float moveMul = PlayerInRange ? 1.25f : 0.45f;
        float totalDist = Mathf.Max(1f, Vector3.Distance(startPos, endPos));
        Progress01 = Mathf.Clamp01(Progress01 + (speed * moveMul * dt) / totalDist);
        convoyGo.transform.position = Vector3.Lerp(startPos, endPos, Progress01);

        if (PlayerInRange)
        {
            currentHp = Mathf.Min(maxHp, currentHp + 8f * dt);
        }

        // Enemies close to convoy slowly damage it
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

        // Timed warp-in wave of raiders attacking the convoy
        waveTimer -= dt;
        if (waveTimer <= 0f)
        {
            waveTimer = WaveInterval;
            onSpawnWave?.Invoke(convoyGo.transform.position);
        }

        if (Progress01 >= 1f)
        {
            IsCompleted = true;
            IsActive = false;
            ShipDeathExplosionVfx.Spawn(convoyGo.transform.position, 1.4f);
            onCompleted?.Invoke();
            if (convoyGo != null) Destroy(convoyGo);
            if (beaconGo != null) Destroy(beaconGo);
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
        if (pathLine != null && convoyGo != null)
        {
            pathLine.SetPosition(0, convoyGo.transform.position);
            pathLine.SetPosition(1, endPos);
        }
    }

    public void Cleanup()
    {
        IsActive = false;
        IsCompleted = false;
        Progress01 = 0f;
        PlayerInRange = false;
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
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(130, 220, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
