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
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Sprites/Mask");
            cachedAdditiveMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            cachedAdditiveMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            cachedAdditiveMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            cachedAdditiveMaterial.EnableKeyword("_COLOR_OVERLAY_ON");
        }
        return cachedAdditiveMaterial;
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

        if (lightIntensity > 0.0001f)
        {
            Light2D light = glowGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = lightIntensity;
            light.pointLightOuterRadius = Mathf.Max(0.1f, lightRange);
        }
    }
}