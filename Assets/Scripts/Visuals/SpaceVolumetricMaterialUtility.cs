using System;
using System.Collections.Generic;
using UnityEngine;

public enum VolumetricSpritePreset
{
    Ship = 0,
    Station = 1,
    Dock = 2,
    Planet = 3,
    Asteroid = 4
}

/// <summary>
/// Applies procedural normal-mapped volumetric cosmic lighting (key starlight, nebula fill, rim, specular)
/// to 2D hull/station/planet SpriteRenderers without needing separate read/write textures.
/// </summary>
public static class SpaceVolumetricMaterialUtility
{
    private const string ShaderName = "SpaceFrontier/VolumetricSprite2D";
    private static readonly Dictionary<VolumetricSpritePreset, Material> CachedMaterials = new Dictionary<VolumetricSpritePreset, Material>();
    private static Shader cachedShader;

    public static Material GetSharedMaterial(VolumetricSpritePreset preset)
    {
        if (CachedMaterials.TryGetValue(preset, out Material existing) && existing != null)
        {
            return existing;
        }

        if (cachedShader == null)
        {
            cachedShader = Shader.Find(ShaderName);
        }

        if (cachedShader == null)
        {
            return null;
        }

        Material mat = new Material(cachedShader)
        {
            name = $"VolumetricSprite2D_{preset}",
            hideFlags = HideFlags.HideAndDontSave
        };

        // Dominant warm-white upper-left key + subtle cool shadow fill for rich Laigter-style relief & bevel contrast
        mat.SetVector("_LightDir", new Vector4(-0.62f, 0.64f, 0.45f, 0f));
        mat.SetVector("_TopLightDir", new Vector4(0.54f, 0.52f, 0.66f, 0f));
        mat.SetVector("_FillDir", new Vector4(0.62f, -0.58f, 0.52f, 0f));

        switch (preset)
        {
            case VolumetricSpritePreset.Ship:
                mat.SetFloat("_BumpStrength", 3.45f);
                mat.SetFloat("_EdgeBevel", 0.92f);
                mat.SetFloat("_SphereMode", 0f);
                mat.SetFloat("_TexLodBias", 0f);
                mat.SetColor("_KeyColor", new Color(1.28f, 1.24f, 1.16f, 1f));
                mat.SetColor("_TopLightColor", new Color(0.42f, 0.48f, 0.60f, 1f));
                mat.SetColor("_FillColor", new Color(0.26f, 0.42f, 0.68f, 1f));
                mat.SetColor("_AmbientColor", new Color(0.28f, 0.33f, 0.44f, 1f));
                mat.SetFloat("_SpecularPower", 26f);
                mat.SetFloat("_SpecularStrength", 0.72f);
                mat.SetColor("_RimColor", new Color(0.64f, 0.90f, 1.0f, 1f));
                mat.SetFloat("_RimStrength", 0.46f);
                mat.SetFloat("_BrightnessBoost", 1.18f);
                mat.SetFloat("_DetailSharpen", 0.30f);
                mat.SetFloat("_SelfIllumThreshold", 0.86f);
                mat.SetFloat("_DistanceHaze", 0f);
                break;

            case VolumetricSpritePreset.Station:
                // Soft, crisp architectural lighting (prevents over-embossed / pixelated rivets!)
                mat.SetFloat("_BumpStrength", 1.35f);
                mat.SetFloat("_EdgeBevel", 0.42f);
                mat.SetFloat("_SphereMode", 0f);
                mat.SetFloat("_TexLodBias", 0f);
                mat.SetColor("_KeyColor", new Color(0.96f, 0.94f, 0.90f, 1f));
                mat.SetColor("_TopLightColor", new Color(0.46f, 0.52f, 0.62f, 1f));
                mat.SetColor("_FillColor", new Color(0.30f, 0.42f, 0.62f, 1f));
                mat.SetColor("_AmbientColor", new Color(0.42f, 0.47f, 0.56f, 1f));
                mat.SetFloat("_SpecularPower", 22f);
                mat.SetFloat("_SpecularStrength", 0.28f);
                mat.SetColor("_RimColor", new Color(0.58f, 0.84f, 0.98f, 1f));
                mat.SetFloat("_RimStrength", 0.26f);
                mat.SetFloat("_BrightnessBoost", 1.06f);
                mat.SetFloat("_DetailSharpen", 0.05f);
                mat.SetFloat("_SelfIllumThreshold", 0.86f);
                mat.SetFloat("_DistanceHaze", 0f);
                break;

            case VolumetricSpritePreset.Dock:
                // Clean soft directional light without crunchy/pixelated emboss on dock plating
                mat.SetFloat("_BumpStrength", 1.45f);
                mat.SetFloat("_EdgeBevel", 0.46f);
                mat.SetFloat("_SphereMode", 0f);
                mat.SetFloat("_TexLodBias", 0f);
                mat.SetColor("_KeyColor", new Color(1.00f, 0.98f, 0.94f, 1f));
                mat.SetColor("_TopLightColor", new Color(0.48f, 0.54f, 0.66f, 1f));
                mat.SetColor("_FillColor", new Color(0.30f, 0.44f, 0.66f, 1f));
                mat.SetColor("_AmbientColor", new Color(0.44f, 0.49f, 0.58f, 1f));
                mat.SetFloat("_SpecularPower", 22f);
                mat.SetFloat("_SpecularStrength", 0.30f);
                mat.SetColor("_RimColor", new Color(0.58f, 0.86f, 1.0f, 1f));
                mat.SetFloat("_RimStrength", 0.28f);
                mat.SetFloat("_BrightnessBoost", 1.08f);
                mat.SetFloat("_DetailSharpen", 0.06f);
                mat.SetFloat("_SelfIllumThreshold", 0.84f);
                mat.SetFloat("_DistanceHaze", 0f);
                break;

            case VolumetricSpritePreset.Planet:
                mat.SetFloat("_BumpStrength", 1.4f);
                mat.SetFloat("_EdgeBevel", 0.30f);
                mat.SetFloat("_SphereMode", 0.94f);
                mat.SetFloat("_TexLodBias", 1.35f); // Soft deep-background focus for distant planets
                mat.SetColor("_KeyColor", new Color(1.08f, 0.98f, 0.86f, 1f));
                mat.SetColor("_TopLightColor", Color.black);
                mat.SetColor("_FillColor", new Color(0.36f, 0.56f, 0.84f, 1f));
                mat.SetColor("_AmbientColor", new Color(0.44f, 0.52f, 0.68f, 1f));
                mat.SetFloat("_SpecularPower", 24f);
                mat.SetFloat("_SpecularStrength", 0.14f);
                mat.SetColor("_RimColor", new Color(0.52f, 0.82f, 1.0f, 1f));
                mat.SetFloat("_RimStrength", 0.52f);
                mat.SetFloat("_BrightnessBoost", 1.14f);
                mat.SetFloat("_DetailSharpen", 0f);
                mat.SetFloat("_SelfIllumThreshold", 0.92f);
                mat.SetColor("_DistanceHazeColor", new Color(0.06f, 0.13f, 0.27f, 1f));
                mat.SetFloat("_DistanceHaze", 0.26f);
                break;

            case VolumetricSpritePreset.Asteroid:
                mat.SetFloat("_BumpStrength", 3.2f);
                mat.SetFloat("_EdgeBevel", 0.90f);
                mat.SetFloat("_SphereMode", 0.32f);
                mat.SetFloat("_TexLodBias", 0.4f);
                mat.SetColor("_KeyColor", new Color(1.02f, 0.92f, 0.80f, 1f));
                mat.SetColor("_TopLightColor", new Color(0.28f, 0.34f, 0.46f, 1f));
                mat.SetColor("_FillColor", new Color(0.38f, 0.56f, 0.80f, 1f));
                mat.SetColor("_AmbientColor", new Color(0.52f, 0.58f, 0.70f, 1f));
                mat.SetFloat("_SpecularPower", 12f);
                mat.SetFloat("_SpecularStrength", 0.24f);
                mat.SetColor("_RimColor", new Color(0.50f, 0.76f, 0.96f, 1f));
                mat.SetFloat("_RimStrength", 0.28f);
                mat.SetFloat("_BrightnessBoost", 1.12f);
                mat.SetFloat("_DetailSharpen", 0.12f);
                mat.SetFloat("_SelfIllumThreshold", 0.92f);
                mat.SetColor("_DistanceHazeColor", new Color(0.05f, 0.10f, 0.20f, 1f));
                mat.SetFloat("_DistanceHaze", 0.12f);
                break;
        }

        CachedMaterials[preset] = mat;
        return mat;
    }

    public static void ApplyToHierarchy(GameObject root, VolumetricSpritePreset preset)
    {
        if (root == null)
        {
            return;
        }

        Material mat = GetSharedMaterial(preset);
        if (mat == null)
        {
            return;
        }

        SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || ShouldSkipRenderer(sr))
            {
                continue;
            }

            sr.sharedMaterial = mat;
        }
    }

    public static void ApplyToRenderer(SpriteRenderer sr, VolumetricSpritePreset preset)
    {
        if (sr == null || ShouldSkipRenderer(sr))
        {
            return;
        }

        Material mat = GetSharedMaterial(preset);
        if (mat != null)
        {
            sr.sharedMaterial = mat;
        }
    }

    private static bool ShouldSkipRenderer(SpriteRenderer sr)
    {
        if (sr.GetComponent<ShipShieldVisual>() != null)
        {
            return true;
        }

        string shaderName = sr.sharedMaterial != null && sr.sharedMaterial.shader != null
            ? sr.sharedMaterial.shader.name
            : string.Empty;
        if (!string.IsNullOrEmpty(shaderName) &&
            !shaderName.Equals("Sprites/Default", StringComparison.OrdinalIgnoreCase) &&
            !shaderName.Equals("Universal Render Pipeline/2D/Sprite-Lit-Default", StringComparison.OrdinalIgnoreCase) &&
            !shaderName.Equals(ShaderName, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Respect artist-authored materials that explicitly enable an external normal map
        if (sr.sharedMaterial != null &&
            sr.sharedMaterial.HasProperty("_UseBumpMap") &&
            sr.sharedMaterial.GetFloat("_UseBumpMap") > 0.5f)
        {
            return true;
        }

        string n = sr.gameObject.name;
        return n.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Aura", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Thruster", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Engine_Fire", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Shadow", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Ring", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Target", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Lock", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Laser", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Beam", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("EliteOutline", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Kamikaze", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("HpBar", StringComparison.OrdinalIgnoreCase) >= 0 ||
               (sr.transform.parent != null && sr.transform.parent.name.IndexOf("HpBar", StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
