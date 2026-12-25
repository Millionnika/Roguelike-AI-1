using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Shared helper for adding emissive glow to dynamic combat/scene objects:
/// an additive radial glow sprite (bloom-friendly) plus an optional Point Light 2D
/// that actually casts light onto nearby volumetric-sprite hulls.
/// Used for the warp gate/portal, dock/station core, explosions/impacts and warp stars.
/// </summary>
public static class CombatGlowUtility
{
    private static Sprite cachedGlowSprite;
    private static Material cachedAdditiveMaterial;

    private static Sprite GetGlowSprite()
    {
        if (cachedGlowSprite != null) return cachedGlowSprite;
        const int size = 96;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                // Soft core + wide falloff so it reads as emitted light, not a hard disc.
                float a = Mathf.Pow(1f - r, 2.6f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        cachedGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedGlowSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedGlowSprite;
    }

    private static Material GetAdditiveMaterial()
    {
        if (cachedAdditiveMaterial == null)
        {
            Shader shader = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            cachedAdditiveMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (cachedAdditiveMaterial.HasProperty("_Intensity"))
            {
                cachedAdditiveMaterial.SetFloat("_Intensity", 1.15f);
            }
        }
        return cachedAdditiveMaterial;
    }

    private static System.Reflection.FieldInfo normalQualityField;
    private static System.Reflection.FieldInfo normalDistanceField;
    private static bool normalFieldsCached;

    private static void EnableNormalMapOnLight(Light2D light, float normalDistance)
    {
        if (!normalFieldsCached)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            normalQualityField = typeof(Light2D).GetField("m_NormalMapQuality", flags);
            normalDistanceField = typeof(Light2D).GetField("m_NormalMapDistance", flags);
            normalFieldsCached = true;
        }

        if (normalQualityField != null)
        {
            normalQualityField.SetValue(light, Light2D.NormalMapQuality.Accurate);
        }
        if (normalDistanceField != null)
        {
            normalDistanceField.SetValue(light, normalDistance);
        }
    }

    /// <summary>
    /// Configures a URP 2D Point Light so it actually adds light (blendStyleIndex = 1 Additive)
    /// and illuminates sprite Normal Maps (Accurate quality), matching Laigter preview lighting.
    /// </summary>
    public static void ConfigurePointLight(Light2D light, Color color, float intensity, float range, float normalDistance = 2.8f)
    {
        if (light == null) return;
        light.lightType = Light2D.LightType.Point;
        light.blendStyleIndex = 1; // Renderer2D.asset: 0=Multiply, 1=Additive
        light.overlapOperation = Light2D.OverlapOperation.Additive;
        light.lightOrder = 0;
        light.color = new Color(color.r, color.g, color.b, 1f);
        light.intensity = intensity;
        light.pointLightInnerRadius = Mathf.Max(0.1f, range * 0.14f);
        light.pointLightOuterRadius = Mathf.Max(0.25f, range);
        light.falloffIntensity = 0.55f;
        light.shadowsEnabled = false;
        EnableNormalMapOnLight(light, normalDistance);
    }

    /// <summary>
    /// Attach an additive glow sprite (and optional point light) under <paramref name="parent"/>.
    /// </summary>
    /// <param name="parent">Object to parent the glow to.</param>
    /// <param name="name">Child object name.</param>
    /// <param name="localPos">Local position of the glow.</param>
    /// <param name="color">Glow tint (alpha drives intensity).</param>
    /// <param name="diameter">World diameter of the glow disc.</param>
    /// <param name="sortingOrder">Sprite sorting order.</param>
    /// <param name="lightIntensity">Point Light 2D intensity; 0 disables the light.</param>
    /// <param name="lightRange">Point Light 2D range (world units).</param>
    public static void AddGlow(
        Transform parent,
        string name,
        Vector3 localPos,
        Color color,
        float diameter,
        int sortingOrder,
        float lightIntensity = 0f,
        float lightRange = 6f)
    {
        if (parent == null) return;

        GameObject glowGo = new GameObject(name, typeof(SpriteRenderer));
        glowGo.transform.SetParent(parent, false);
        glowGo.transform.localPosition = localPos;
        glowGo.transform.localScale = Vector3.one * Mathf.Max(0.01f, diameter);

        SpriteRenderer sr = glowGo.GetComponent<SpriteRenderer>();
        sr.sprite = GetGlowSprite();
        sr.sharedMaterial = GetAdditiveMaterial();
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        // Option B: pure additive glow sprites (bloom-friendly) with zero Light2D blowout on hulls.
        if (lightIntensity > 0.0001f)
        {
            // Intentionally disabled to prevent stacked additive Point Light 2D clipping on ships.
            _ = lightRange;
        }
    }
}