using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight dynamic colored point light for SpaceFrontier/VolumetricSprite2D.
/// Feeds up to 8 closest lights directly into the volumetric hull shader with soft compression,
/// so dock lamps, station cores, portals, and explosions visibly illuminate ships' normal maps
/// without ever clipping hulls to solid white like stacked additive URP Light2D.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpacePointLight2D : MonoBehaviour
{
    public Color color = new Color(0.18f, 0.94f, 1f, 1f);
    [Min(0f)] public float intensity = 1.0f;
    [Min(0.25f)] public float radius = 10f;

    private static readonly List<SpacePointLight2D> ActiveLights = new List<SpacePointLight2D>(64);
    private const int MaxShaderLights = 16;

    // Zero-allocation ring pool for transient muzzle/impact/laser/explosion flashes!
    private struct FlashLightEntry
    {
        public Vector3 Position;
        public Color Color;
        public float PeakIntensity;
        public float Radius;
        public float Elapsed;
        public float Duration;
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
            Position = worldPos,
            Color = color,
            PeakIntensity = intensity,
            Radius = radius,
            Elapsed = 0f,
            Duration = duration,
            Active = true
        };
        flashCursor = (flashCursor + 1) % MaxFlashLights;
    }

    private static readonly Vector4[] LightPositions = new Vector4[MaxShaderLights];
    private static readonly Vector4[] LightColors = new Vector4[MaxShaderLights];
    private static readonly int LightCountProp = Shader.PropertyToID("_SpaceLightCount");
    private static readonly int LightPosProp = Shader.PropertyToID("_SpaceLightPos");
    private static readonly int LightColorProp = Shader.PropertyToID("_SpaceLightColor");
    private static bool updaterSpawned;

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

    public static SpacePointLight2D CreateChild(Transform parent, string name, Vector3 localPos, Color lightColor, float lightIntensity, float lightRadius)
    {
        if (parent == null) return null;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return Attach(go, lightColor, lightIntensity, lightRadius);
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
        if (updaterSpawned || !Application.isPlaying) return;
        updaterSpawned = true;
        GameObject go = new GameObject("[SpacePointLightUpdater]");
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideInHierarchy;
        go.AddComponent<SpacePointLightUpdater>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitOnLoad()
    {
        updaterSpawned = false;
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
        int chosen = 0;
        for (int i = 0; i < total; i++)
        {
            SpacePointLight2D l = ActiveLights[i];
            if (l.intensity <= 0.001f || l.radius <= 0.05f || !l.isActiveAndEnabled) continue;

            ConsiderLight(l.transform.position, l.color, l.intensity, l.radius, focusWorldPos, ref chosen);
        }

        for (int fi = 0; fi < MaxFlashLights; fi++)
        {
            if (!FlashPool[fi].Active) continue;
            float t = Mathf.Clamp01(FlashPool[fi].Elapsed / FlashPool[fi].Duration);
            float fade = (1f - t) * (1f - t);
            float curInt = FlashPool[fi].PeakIntensity * fade;
            if (curInt <= 0.005f) continue;
            ConsiderLight(FlashPool[fi].Position, FlashPool[fi].Color, curInt, FlashPool[fi].Radius, focusWorldPos, ref chosen);
        }

        for (int i = chosen; i < MaxShaderLights; i++)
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
        float dist = Mathf.Sqrt(dx * dx + dy * dy);
        float score = intensity * Mathf.Clamp01(1.35f - dist / (radius + 24f));

        if (chosen < MaxShaderLights)
        {
            LightPositions[chosen] = new Vector4(p.x, p.y, p.z, radius);
            LightColors[chosen] = new Vector4(color.r, color.g, color.b, intensity);
            BestScores[chosen] = score;
            chosen++;
            return;
        }

        int worstIdx = 0;
        float worstScore = BestScores[0];
        for (int j = 1; j < MaxShaderLights; j++)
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
            LightPositions[worstIdx] = new Vector4(p.x, p.y, p.z, radius);
            LightColors[worstIdx] = new Vector4(color.r, color.g, color.b, intensity);
        }
    }

    private static readonly float[] BestScores = new float[MaxShaderLights];

    private sealed class SpacePointLightUpdater : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            Vector3 focus = cam != null ? cam.transform.position : Vector3.zero;
            UploadClosestLights(focus);
        }
    }
}
