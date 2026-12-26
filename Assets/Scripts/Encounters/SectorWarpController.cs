using System;
using SpaceFrontier.Player;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SectorWarpController : MonoBehaviour
{
    [Header("Параметры варпа")]
    [Tooltip("Базовая скорость автоматического перелета между секторами.")]
    [SerializeField, Min(1f)] private float warpSpeed = 50f;
    [Tooltip("Дистанция до точки, на которой перелет считается завершенным.")]
    [SerializeField, Min(0.05f)] private float arrivalDistance = 1f;
    [Tooltip("Кривая множителя скорости по прогрессу перелета (0..1).")]
    [SerializeField] private AnimationCurve speedCurve = AnimationCurve.Linear(0f, 1f, 1f, 1f);
    [Tooltip("Отключать ручное управление кораблем на время варпа.")]
    [SerializeField] private bool disablePlayerInputDuringWarp = true;
    [Tooltip("Сбрасывать текущую скорость корабля в начале варпа.")]
    [SerializeField] private bool clearVelocityOnStart = true;
    [Tooltip("Сбрасывать скорость корабля после прибытия.")]
    [SerializeField] private bool clearVelocityOnArrival = true;
    [Tooltip("Префаб визуального эффекта варпа (необязательно).")]
    [SerializeField] private GameObject warpVfxPrefab;
    [Tooltip("Масштаб визуального эффекта варпа.")]
    [SerializeField, Min(0.01f)] private float warpVfxScale = 1f;

    private PlayerShip activePlayer;
    private Vector3 targetPosition;
    private Action onArrived;
    private GameObject runtimeWarpVfx;
    private ParticleSystem runtimeWarpStreaks;
    private SpacePointLight2D runtimeWarpLight;
    private WarpStreakOverlay tunnelOverlay;
    private Vector3 warpStartPosition;
    private bool hasStartPosition;

    public bool IsWarping { get; private set; }

    public bool StartWarp(PlayerShip player, Vector3 target, Action arrivedCallback)
    {
        if (player == null || player.Transform == null)
        {
            Debug.LogWarning("SectorWarpController: не удалось начать варп, потому что корабль игрока не найден.", this);
            arrivedCallback?.Invoke();
            return false;
        }

        if (IsWarping)
        {
            CleanupVfx();
        }

        activePlayer = player;
        targetPosition = new Vector3(target.x, target.y, player.Transform.position.z);
        onArrived = arrivedCallback;
        IsWarping = true;
        warpStartPosition = player.Transform.position;
        hasStartPosition = true;

        if (clearVelocityOnStart)
        {
            ClearPlayerVelocity(player);
        }

        CombatCameraController startCam = FindAnyObjectByType<CombatCameraController>();
        if (startCam != null)
        {
            startCam.SetTarget(player.Transform);
            startCam.ForceWarpCameraLock = true;
            startCam.SnapToTarget();
        }

        SpawnWarpVfxIfNeeded();
        if (tunnelOverlay == null)
        {
            tunnelOverlay = WarpStreakOverlay.Instance != null ? WarpStreakOverlay.Instance : GetComponent<WarpStreakOverlay>();
            if (tunnelOverlay == null) tunnelOverlay = gameObject.AddComponent<WarpStreakOverlay>();
        }
        Vector2 initDir = ((Vector2)(targetPosition - player.Transform.position)).normalized;
        tunnelOverlay.SetVisible(true, initDir);
        runtimeWarpLight = SpacePointLight2D.CreateChild(
            activePlayer.Transform,
            "WarpTunnelHullLight",
            Vector3.zero,
            new Color(0.28f, 0.84f, 1f, 1f),
            0.72f,
            18f);
        RecallAllDrones(true);
        return true;
    }

    private void Update()
    {
        if (!IsWarping || activePlayer == null || activePlayer.Transform == null)
        {
            return;
        }

        Vector3 current = activePlayer.Transform.position;
        Vector3 toTarget = targetPosition - current;
        float distance = toTarget.magnitude;
        if (distance <= arrivalDistance)
        {
            CompleteWarp();
            return;
        }

        float speedMultiplier = EvaluateSpeedMultiplier(current);
        float step = Mathf.Max(0.01f, warpSpeed * speedMultiplier) * Time.deltaTime;
        Vector3 nextPosition = Vector3.MoveTowards(current, targetPosition, step);
        activePlayer.Transform.position = nextPosition;
        Rigidbody2D warpBody = activePlayer.Transform.GetComponent<Rigidbody2D>();
        if (warpBody != null) warpBody.position = nextPosition;

        Vector2 dir = distance > 0.001f ? ((Vector2)toTarget).normalized : Vector2.zero;
        activePlayer.Velocity = dir * Mathf.Max(0.01f, warpSpeed * speedMultiplier);
        
        if (dir != Vector2.zero)
        {
            activePlayer.Transform.rotation = Quaternion.LookRotation(Vector3.forward, dir);
        }

        if (disablePlayerInputDuringWarp)
        {
            activePlayer.MoveCommandActive = false;
        }

        if (runtimeWarpVfx != null)
        {
            runtimeWarpVfx.transform.position = nextPosition;
            FitStreaksToCamera();
        }
        if (tunnelOverlay != null)
        {
            tunnelOverlay.SetVisible(true, dir);
        }
    }

    /// <summary>
    /// Keep procedural warp streaks covering the whole camera view at any zoom:
    /// emission box spans the viewport, and particle size/speed/lifetime/emission
    /// all scale with the camera's orthographic size so streaks always cross the screen.
    /// </summary>
    private bool loggedStreakFit;

    private void FitStreaksToCamera()
    {
        if (runtimeWarpStreaks == null)
        {
            return;
        }

        Camera cam = ResolveWarpCamera();
        if (cam == null)
        {
            return;
        }

        float ortho = Mathf.Max(0.1f, cam.orthographicSize);

        // Emission box: cover the full viewport (diagonal + margin, box is rotated).
        float viewHalfWidth = ortho * cam.aspect;
        float viewHalfHeight = ortho;
        float coverRadius = Mathf.Sqrt(viewHalfWidth * viewHalfWidth + viewHalfHeight * viewHalfHeight) * 1.3f;
        float boxScale = coverRadius * 2f;

        ParticleSystem.ShapeModule shape = runtimeWarpStreaks.shape;
        shape.scale = new Vector3(boxScale, boxScale, 1f);

        if (!loggedStreakFit)
        {
            loggedStreakFit = true;
            Debug.Log($"[WarpStreaks] cam={cam.name} ortho={ortho:F1} aspect={cam.aspect:F2} boxScale={boxScale:F1} particles={runtimeWarpStreaks.particleCount}", this);
        }

        // Reference view (authored values were tuned for ~18 units half-height).
        const float authoredOrthoSize = 18f;
        float zoomRatio = Mathf.Max(0.2f, ortho / authoredOrthoSize);

        // Fixed streak length regardless of zoom: speed * lifetime * velocityScale.
        // Speed grows with zoom so streaks always cross the screen, lifetime stays short.
        float streakSpeed = 90f * zoomRatio;
        float lifetime = 1.2f;

        ParticleSystem.MainModule main = runtimeWarpStreaks.main;
        // Dot size scales with zoom so streaks stay visible when zoomed out.
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f * zoomRatio, 0.22f * zoomRatio);
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.8f, lifetime * 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(streakSpeed * 0.8f, streakSpeed * 1.2f);
        // Keep on-screen streak density constant: emission rate proportional to box area
        // (authored box was 56x36 with rate 160).
        ParticleSystem.EmissionModule emission = runtimeWarpStreaks.emission;
        emission.rateOverTime = Mathf.Min(3000f, 160f * (boxScale * boxScale) / (56f * 36f));

        ParticleSystemRenderer psr = runtimeWarpStreaks.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.lengthScale = 6f;
            psr.velocityScale = 0.25f;
        }
    }

    /// <summary>
    /// Resolve the camera that renders the warp: combat camera first, then Camera.main,
    /// then any enabled orthographic camera (UI/minimap cameras are excluded).
    /// </summary>
    private Camera ResolveWarpCamera()
    {
        CombatCameraController combatCam = FindAnyObjectByType<CombatCameraController>();
        if (combatCam != null && combatCam.CurrentCamera != null)
        {
            return combatCam.CurrentCamera;
        }

        if (Camera.main != null)
        {
            return Camera.main;
        }

        Camera[] all = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].enabled && all[i].orthographic)
            {
                return all[i];
            }
        }

        return null;
    }

    private static void RecallAllDrones(bool recall)
    {
        CompanionDrone[] drones = FindObjectsByType<CompanionDrone>(FindObjectsSortMode.None);
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i] != null) drones[i].RecallToHangar(recall);
        }
        LootCollectorDrone[] collectors = FindObjectsByType<LootCollectorDrone>(FindObjectsSortMode.None);
        for (int i = 0; i < collectors.Length; i++)
        {
            if (collectors[i] != null) collectors[i].RecallToHangar(recall);
        }
    }

    private float EvaluateSpeedMultiplier(Vector3 current)
    {
        if (!hasStartPosition || speedCurve == null)
        {
            return 1f;
        }

        float totalDistance = Vector3.Distance(warpStartPosition, targetPosition);
        if (totalDistance <= 0.001f)
        {
            return 1f;
        }

        float coveredDistance = Vector3.Distance(warpStartPosition, current);
        float t = Mathf.Clamp01(coveredDistance / totalDistance);
        return Mathf.Max(0.05f, speedCurve.Evaluate(t));
    }

    private void CompleteWarp()
    {
        if (activePlayer != null && activePlayer.Transform != null)
        {
            activePlayer.Transform.position = targetPosition;
            Rigidbody2D finishBody = activePlayer.Transform.GetComponent<Rigidbody2D>();
            if (finishBody != null)
            {
                finishBody.position = targetPosition;
                finishBody.linearVelocity = Vector2.zero;
                finishBody.angularVelocity = 0f;
            }
            if (clearVelocityOnArrival)
            {
                ClearPlayerVelocity(activePlayer);
            }
            else
            {
                // Сбрасываем только линейную скорость, сохраняя текущий поворот
                activePlayer.Velocity = Vector2.zero;
            }
        }

        CleanupVfx();
        RecallAllDrones(false);
        IsWarping = false;
        hasStartPosition = false;
        PlayerShip finishedPlayer = activePlayer;
        Action callback = onArrived;
        activePlayer = null;
        onArrived = null;

        if (finishedPlayer != null && disablePlayerInputDuringWarp)
        {
            finishedPlayer.MoveCommandActive = false;
        }

        callback?.Invoke();

        // Always release warp lock & snap camera dead-center onto final ship position (even if callback jumped to dock or wormhole!)
        CombatCameraController endCam = FindAnyObjectByType<CombatCameraController>();
        if (endCam != null)
        {
            endCam.ForceWarpCameraLock = false;
            if (finishedPlayer != null && finishedPlayer.Transform != null)
            {
                endCam.SetTarget(finishedPlayer.Transform);
            }
            endCam.SnapToTarget();
        }
    }

    private void SpawnWarpVfxIfNeeded()
    {
        CleanupVfx();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return;
        }

        if (warpVfxPrefab != null)
        {
            runtimeWarpVfx = Instantiate(warpVfxPrefab, activePlayer.Transform.position, Quaternion.identity);
            runtimeWarpVfx.transform.localScale = Vector3.one * warpVfxScale;
            return;
        }

        // Default warp uses the 2D radial hyperspace tunnel shader (WarpStreakOverlay) instead of flat parallel particles.
        if (Shader.Find("SpaceFrontier/WarpTunnel2D") != null)
        {
            return;
        }

        // Процедурные варп-полосы (star streaks) вокруг корабля, если префаб не задан.
        GameObject vfxRoot = new GameObject("RuntimeWarpStreaksVFX");
        vfxRoot.transform.position = activePlayer.Transform.position;

        ParticleSystem ps = vfxRoot.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.duration = 2f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(22f, 40f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.55f, 0.85f, 1f, 0.9f),
            new Color(0.85f, 0.95f, 1f, 0.95f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 4000;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 160f;

        Vector3 warpDir = (targetPosition - activePlayer.Transform.position).normalized;
        float angle = Mathf.Atan2(-warpDir.y, -warpDir.x) * Mathf.Rad2Deg;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(56f, 36f, 1f);
        vfxRoot.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        ParticleSystemRenderer psr = vfxRoot.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.lengthScale = 6f;
        psr.velocityScale = 0.25f;
        psr.sortingOrder = 15;
        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader != null)
        {
            Material mat = new Material(spriteShader);
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(8f, 8f)) / 7.5f;
                    float a = d >= 1f ? 0f : Mathf.Clamp01(1f - d * d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            mat.mainTexture = tex;
            psr.material = mat;
        }

        ps.Play();
        runtimeWarpVfx = vfxRoot;
        runtimeWarpStreaks = ps;
        loggedStreakFit = false;
        FitStreaksToCamera();
    }

    private void CleanupVfx()
    {
        if (runtimeWarpVfx != null)
        {
            Destroy(runtimeWarpVfx);
            runtimeWarpVfx = null;
        }
        if (tunnelOverlay != null)
        {
            tunnelOverlay.SetVisible(false, Vector2.up);
        }
        if (runtimeWarpLight != null)
        {
            Destroy(runtimeWarpLight.gameObject);
            runtimeWarpLight = null;
        }

        runtimeWarpStreaks = null;
    }

    private static void ClearPlayerVelocity(PlayerShip player)
    {
        if (player == null)
        {
            return;
        }

        player.Velocity = Vector2.zero;
        player.MoveCommandActive = false;
        if (player.Transform != null)
        {
            Rigidbody2D body = player.Transform.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
        }
    }
}
