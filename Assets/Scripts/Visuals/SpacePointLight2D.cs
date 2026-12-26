using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight dynamic colored point light for SpaceFrontier/VolumetricSprite2D.
/// Feeds up to 16 closest lights directly into the volumetric hull shader with soft compression,
/// using the warp glancing-glint principle: tight radii, crisp quadratic pulses, and sweeping
/// rim/flank motion so ship normal maps catch vivid 3D light play without flat center washout.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpacePointLight2D : MonoBehaviour
{
    public Color color = new Color(0.18f, 0.94f, 1f, 1f);
    [Min(0f)] public float intensity = 1.0f;
    [Min(0.25f)] public float radius = 10f;
    [Header("Glint Shimmer (optional)")]
    [Min(0f)] public float pulseSpeed = 0f;
    [Range(0f, 1f)] public float pulseAmount = 0f;
    public float pulsePhase = 0f;

    private static readonly List<SpacePointLight2D> ActiveLights = new List<SpacePointLight2D>(64);
    private const int ShaderArraySize = 12;
    private const int MaxShaderLights = 12;
    /// <summary>Adjustable cap controlled by Graphics Quality preset (12 Original, 4 Low-End).</summary>
    public static int MaxEffectiveLights = 12;

    // Zero-allocation ring pool for transient muzzle/impact/laser/explosion & sweeping flashes!
    private struct FlashLightEntry
    {
        public Vector3 StartPosition;
        public Vector3 EndPosition;
        public Color Color;
        public float PeakIntensity;
        public float Radius;
        public float Elapsed;
        public float Duration;
        public bool IsSweep;
        public bool Active;
    }

    private const int MaxFlashLights = 24;
    private static readonly FlashLightEntry[] FlashPool = new FlashLightEntry[MaxFlashLights];
    private static int flashCursor;

    /// <summary>Triggers a zero-allocation dynamic flash that illuminates nearby ships' normal maps.</summary>
    public static void Flash(Vector3 worldPos, Color color, float intensity, float radius, float duration = 0.16f)
    {
        if (!Application.isPlaying || intensity <= 0.01f || radius <= 0.1f || duration <= 0.01f)
        {
            return;
        }
        EnsureUpdater();
        FlashPool[flashCursor] = new FlashLightEntry
        {
            StartPosition = worldPos,
            EndPosition = worldPos,
            Color = color,
            PeakIntensity = intensity,
            Radius = radius,
            Elapsed = 0f,
            Duration = duration,
            IsSweep = false,
            Active = true
        };
        flashCursor = (flashCursor + 1) % MaxFlashLights;
    }

    /// <summary>Triggers a zero-allocation travelling glint that sweeps from startPos to endPos like a warp star.</summary>
    public static void FlashSweep(Vector3 startPos, Vector3 endPos, Color color, float intensity, float radius, float duration = 0.18f)
    {
        if (!Application.isPlaying || GameSettingsService.IsLowEndGraphics || intensity <= 0.01f || radius <= 0.1f || duration <= 0.01f)
        {
            return;
        }
        EnsureUpdater();
        FlashPool[flashCursor] = new FlashLightEntry
        {
            StartPosition = startPos,
            EndPosition = endPos,
            Color = color,
            PeakIntensity = intensity,
            Radius = radius,
            Elapsed = 0f,
            Duration = duration,
            IsSweep = true,
            Active = true
        };
        flashCursor = (flashCursor + 1) % MaxFlashLights;
    }

    private static readonly Vector4[] LightPositions = new Vector4[ShaderArraySize];
    private static readonly Vector4[] LightColors = new Vector4[ShaderArraySize];
    private static readonly int LightCountProp = Shader.PropertyToID("_SpaceLightCount");
    private static readonly int LightPosProp = Shader.PropertyToID("_SpaceLightPos12");
    private static readonly int LightColorProp = Shader.PropertyToID("_SpaceLightColor12");
    private static Camera cachedMainCam;
    private static SpacePointLightUpdater updaterInstance;
    private static bool isQuitting;

    public static SpacePointLight2D Attach(GameObject target, Color lightColor, float lightIntensity, float lightRadius)
    {
        if (target == null) return null;
        SpacePointLight2D light = target.GetComponent<SpacePointLight2D>();
        if (light == null) light = target.AddComponent<SpacePointLight2D>();
        light.color = lightColor;
        light.intensity = lightIntensity;
        light.radius = lightRadius;
        EnsureUpdater();
        return light;
    }

    public static SpacePointLight2D CreateChild(
        Transform parent,
        string name,
        Vector3 localPos,
        Color lightColor,
        float lightIntensity,
        float lightRadius,
        float shimmerSpeed = 0f,
        float shimmerAmount = 0f,
        float shimmerPhase = 0f)
    {
        if (parent == null) return null;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        SpacePointLight2D l = Attach(go, lightColor, lightIntensity, lightRadius);
        if (l != null)
        {
            l.pulseSpeed = shimmerSpeed;
            l.pulseAmount = shimmerAmount;
            l.pulsePhase = shimmerPhase;
        }
        return l;
    }

    private void OnEnable()
    {
        if (!ActiveLights.Contains(this)) ActiveLights.Add(this);
        EnsureUpdater();
    }

    private void OnDisable()
    {
        ActiveLights.Remove(this);
    }

    private static void EnsureUpdater()
    {
        if (!Application.isPlaying || isQuitting) return;
        if (updaterInstance != null) return;
        SpacePointLightUpdater existing = Object.FindAnyObjectByType<SpacePointLightUpdater>();
        if (existing != null)
        {
            updaterInstance = existing;
            return;
        }
        GameObject go = new GameObject("[SpacePointLightUpdater]");
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        updaterInstance = go.AddComponent<SpacePointLightUpdater>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitOnLoad()
    {
        isQuitting = false;
        Shader.SetGlobalFloat(LightCountProp, 0f);
        EnsureUpdater();
    }

    public static void UploadClosestLights(Vector3 focusWorldPos)
    {
        // Clean nulls in case anything was destroyed unusually
        for (int i = ActiveLights.Count - 1; i >= 0; i--)
        {
            if (ActiveLights[i] == null) ActiveLights.RemoveAt(i);
        }

        int total = ActiveLights.Count;
        // Advance transient flash pool & check if any lights are active
        float dt = Time.deltaTime;
        bool hasAnyFlash = false;
        for (int fi = 0; fi < MaxFlashLights; fi++)
        {
            if (!FlashPool[fi].Active) continue;
            FlashPool[fi].Elapsed += dt;
            if (FlashPool[fi].Elapsed >= FlashPool[fi].Duration)
            {
                FlashPool[fi].Active = false;
                continue;
            }
            hasAnyFlash = true;
        }

        if (total == 0 && !hasAnyFlash)
        {
            Shader.SetGlobalFloat(LightCountProp, 0f);
            return;
        }

        // Insertion-select up to 16 lights ranked by intensity-weighted distance to focus
        float now = Time.time;
        int chosen = 0;
        for (int i = 0; i < total; i++)
        {
            SpacePointLight2D l = ActiveLights[i];
            if (l.intensity <= 0.001f || l.radius <= 0.05f || !l.isActiveAndEnabled) continue;

            float effInt = l.intensity;
            if (l.pulseSpeed > 0.01f && l.pulseAmount > 0.001f)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(now * l.pulseSpeed + l.pulsePhase);
                effInt *= Mathf.Lerp(1f - l.pulseAmount, 1f + l.pulseAmount * 0.35f, w * w);
            }
            if (effInt <= 0.005f) continue;

            ConsiderLight(l.transform.position, l.color, effInt, l.radius, focusWorldPos, ref chosen);
        }

        for (int fi = 0; fi < MaxFlashLights; fi++)
        {
            if (!FlashPool[fi].Active) continue;
            float t = Mathf.Clamp01(FlashPool[fi].Elapsed / FlashPool[fi].Duration);
            float fade = FlashPool[fi].IsSweep
                ? Mathf.Sin(t * Mathf.PI)
                : (1f - t) * (1f - t);
            if (FlashPool[fi].IsSweep) fade *= fade;
            float curInt = FlashPool[fi].PeakIntensity * fade;
            if (curInt <= 0.005f) continue;
            Vector3 pos = FlashPool[fi].IsSweep
                ? Vector3.LerpUnclamped(FlashPool[fi].StartPosition, FlashPool[fi].EndPosition, t)
                : FlashPool[fi].StartPosition;
            ConsiderLight(pos, FlashPool[fi].Color, curInt, FlashPool[fi].Radius, focusWorldPos, ref chosen);
        }

        for (int i = chosen; i < ShaderArraySize; i++)
        {
            LightPositions[i] = Vector4.zero;
            LightColors[i] = Vector4.zero;
        }

        Shader.SetGlobalFloat(LightCountProp, chosen);
        Shader.SetGlobalVectorArray(LightPosProp, LightPositions);
        Shader.SetGlobalVectorArray(LightColorProp, LightColors);
    }

    private static void ConsiderLight(Vector3 p, Color color, float intensity, float radius, Vector3 focusWorldPos, ref int chosen)
    {
        float dx = p.x - focusWorldPos.x;
        float dy = p.y - focusWorldPos.y;
        float distSq = dx * dx + dy * dy;
        float maxDist = radius + 24f;
        if (distSq >= maxDist * maxDist) return;

        float dist = Mathf.Sqrt(distSq);
        float score = intensity * Mathf.Clamp01(1.35f - dist / maxDist);
        float invRad = 1f / Mathf.Max(0.1f, radius);
        float radSq = radius * radius;

        int effectiveCap = Mathf.Clamp(MaxEffectiveLights, 0, MaxShaderLights);
        if (chosen < effectiveCap)
        {
            LightPositions[chosen] = new Vector4(p.x, p.y, invRad, radSq);
            LightColors[chosen] = new Vector4(color.r, color.g, color.b, intensity);
            BestScores[chosen] = score;
            chosen++;
            return;
        }
        if (effectiveCap <= 0) return;

        int worstIdx = 0;
        float worstScore = BestScores[0];
        for (int j = 1; j < effectiveCap; j++)
        {
            if (BestScores[j] < worstScore)
            {
                worstScore = BestScores[j];
                worstIdx = j;
            }
        }
        if (score > worstScore)
        {
            BestScores[worstIdx] = score;
            LightPositions[worstIdx] = new Vector4(p.x, p.y, invRad, radSq);
            LightColors[worstIdx] = new Vector4(color.r, color.g, color.b, intensity);
        }
    }

    private static readonly float[] BestScores = new float[MaxShaderLights];

    private sealed class SpacePointLightUpdater : MonoBehaviour
    {
        private void Awake()
        {
            if (updaterInstance != null && updaterInstance != this)
            {
                Destroy(gameObject);
                return;
            }
            updaterInstance = this;
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
            if (updaterInstance == this) updaterInstance = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (updaterInstance == this) updaterInstance = null;
        }

        private int lowEndFrameCounter;

        private void LateUpdate()
        {
            if (isQuitting || updaterInstance != this) return;
            // On Low-End preset, upload dynamic lights every 3rd frame to cut CPU cost by ~66%!
            if (GameSettingsService.IsLowEndGraphics && (++lowEndFrameCounter % 3) != 0)
            {
                return;
            }
            if (cachedMainCam == null || !cachedMainCam.isActiveAndEnabled)
            {
                cachedMainCam = Camera.main;
            }
            Vector3 focus = cachedMainCam != null ? cachedMainCam.transform.position : Vector3.zero;
            UploadClosestLights(focus);
        }
    }
}

/// <summary>
/// Animates a SpacePointLight2D along an orbit or flank rail so static objects (portals, docks,
/// stations) produce moving glancing specular sweeps across ship hulls — matching warp lighting.
/// </summary>
public sealed class SpaceLightSweeper2D : MonoBehaviour
{
    public enum SweepMode { Orbit, LinearRail }

    public SweepMode mode = SweepMode.Orbit;
    public Vector3 centerLocal;
    public float orbitRadius = 3.2f;
    public float orbitSpeed = 1.6f;
    public float startAngleRad;
    public Vector3 railAxis = Vector3.up;
    public float railHalfSpan = 2.2f;
    public float baseIntensity = 0.85f;
    [Range(0f, 1f)] public float glintPulseDepth = 0.65f;
    public float glintPulseSpeed = 2.4f;

    private SpacePointLight2D cachedLight;
    private float angle;

    public static SpacePointLight2D CreateOrbiting(
        Transform parent,
        string name,
        Vector3 center,
        float orbitRadius,
        float orbitSpeedRad,
        float startAngleRad,
        Color color,
        float peakIntensity,
        float lightRadius,
        float pulseDepth = 0.58f,
        float pulseSpeed = 2.2f)
    {
        SpacePointLight2D l = SpacePointLight2D.CreateChild(parent, name, center, color, peakIntensity, lightRadius);
        if (l == null) return null;
        SpaceLightSweeper2D rig = l.gameObject.AddComponent<SpaceLightSweeper2D>();
        rig.mode = SweepMode.Orbit;
        rig.centerLocal = center;
        rig.orbitRadius = orbitRadius;
        rig.orbitSpeed = orbitSpeedRad;
        rig.startAngleRad = startAngleRad;
        rig.baseIntensity = peakIntensity;
        rig.glintPulseDepth = pulseDepth;
        rig.glintPulseSpeed = pulseSpeed;
        rig.angle = startAngleRad;
        rig.cachedLight = l;
        rig.ApplyPose(0f);
        return l;
    }

    public static SpacePointLight2D CreateRail(
        Transform parent,
        string name,
        Vector3 center,
        Vector3 axis,
        float halfSpan,
        float speed,
        float startPhaseRad,
        Color color,
        float peakIntensity,
        float lightRadius,
        float pulseDepth = 0.62f,
        float pulseSpeed = 1.9f)
    {
        SpacePointLight2D l = SpacePointLight2D.CreateChild(parent, name, center, color, peakIntensity, lightRadius);
        if (l == null) return null;
        SpaceLightSweeper2D rig = l.gameObject.AddComponent<SpaceLightSweeper2D>();
        rig.mode = SweepMode.LinearRail;
        rig.centerLocal = center;
        rig.railAxis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.up;
        rig.railHalfSpan = halfSpan;
        rig.orbitSpeed = speed;
        rig.startAngleRad = startPhaseRad;
        rig.baseIntensity = peakIntensity;
        rig.glintPulseDepth = pulseDepth;
        rig.glintPulseSpeed = pulseSpeed;
        rig.angle = startPhaseRad;
        rig.cachedLight = l;
        rig.ApplyPose(0f);
        return l;
    }

    private void Awake()
    {
        cachedLight = GetComponent<SpacePointLight2D>();
        angle = startAngleRad;
    }

    private void Update()
    {
        angle += orbitSpeed * Time.deltaTime;
        ApplyPose(Time.time);
    }

    private void ApplyPose(float t)
    {
        if (mode == SweepMode.Orbit)
        {
            transform.localPosition = centerLocal + new Vector3(
                Mathf.Cos(angle) * orbitRadius,
                Mathf.Sin(angle) * orbitRadius,
                0f);
        }
        else
        {
            transform.localPosition = centerLocal + railAxis * (Mathf.Sin(angle) * railHalfSpan);
        }

        if (cachedLight != null)
        {
            float p = 0.5f + 0.5f * Mathf.Sin(t * glintPulseSpeed + startAngleRad * 1.7f);
            float sharp = p * p; // warp-like crisp glancing glint, never a flat steady blob
            cachedLight.intensity = baseIntensity * Mathf.Lerp(1f - glintPulseDepth, 1f, sharp);
        }
    }
}
