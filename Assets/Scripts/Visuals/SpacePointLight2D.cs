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
    private const int MaxShaderLights = 8;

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
        if (total == 0)
        {
            Shader.SetGlobalFloat(LightCountProp, 0f);
            return;
        }

        // Insertion-select up to 8 lights ranked by intensity-weighted distance to focus
        int chosen = 0;
        for (int i = 0; i < total; i++)
        {
            SpacePointLight2D l = ActiveLights[i];
            if (l.intensity <= 0.001f || l.radius <= 0.05f || !l.isActiveAndEnabled) continue;

            Vector3 p = l.transform.position;
            float dx = p.x - focusWorldPos.x;
            float dy = p.y - focusWorldPos.y;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            float score = l.intensity * Mathf.Clamp01(1.35f - dist / (l.radius + 24f));

            if (chosen < MaxShaderLights)
            {
                // Place at end then bubble by intensity-distance using LightPositions.w temporarily? Just store index cleanly:
                LightPositions[chosen] = new Vector4(p.x, p.y, p.z, l.radius);
                LightColors[chosen] = new Vector4(l.color.r, l.color.g, l.color.b, l.intensity);
                BestScores[chosen] = score;
                chosen++;
            }
            else
            {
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
                    LightPositions[worstIdx] = new Vector4(p.x, p.y, p.z, l.radius);
                    LightColors[worstIdx] = new Vector4(l.color.r, l.color.g, l.color.b, l.intensity);
                }
            }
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
