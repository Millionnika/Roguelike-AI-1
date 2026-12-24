using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor tool: assign an external normal map to a ship prefab's hull renderer
/// in one click. Creates/reuses a "SpaceFrontier/VolumetricSprite2D" material,
/// fixes the texture import (Normal Map, sRGB off) and patches the prefab.
/// Menu: Tools/Ship/Normal Map Tool
/// </summary>
public class ShipNormalMapTool : EditorWindow
{
    private const string ShaderName = "SpaceFrontier/VolumetricSprite2D";
    private const string MaterialFolder = "Assets/Materials";

    private const string PrefabSearchRoot = "Assets/Prefabs/Ships";

    private string[] prefabPaths;
    private int selectedPrefabIndex;
    private Texture2D normalMapTexture;
    private string rendererName = "Body";
    private float bumpStrength = 2.65f;
    private string lastResult = "";

    [MenuItem("Tools/Ship/Normal Map Tool")]
    private static void Open()
    {
        var window = GetWindow<ShipNormalMapTool>("Normal Map Tool");
        window.minSize = new Vector2(380, 340);
        window.RefreshPrefabList();
    }

    private void OnEnable()
    {
        RefreshPrefabList();
    }

    private void RefreshPrefabList()
    {
        prefabPaths = Directory.Exists(PrefabSearchRoot)
            ? Directory.GetFiles(PrefabSearchRoot, "*.prefab", SearchOption.AllDirectories)
            : new string[0];
        if (selectedPrefabIndex >= prefabPaths.Length)
        {
            selectedPrefabIndex = 0;
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Assign an external normal map to a ship hull.", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Pick a ship prefab and its normal map texture (layout must match the sprite atlas exactly).\n" +
            "The tool fixes the texture import (Normal Map / sRGB off), creates a volumetric material\n" +
            "and assigns it to the hull renderer inside the prefab.", MessageType.Info);

        if (GUILayout.Button("Refresh prefab list"))
        {
            RefreshPrefabList();
        }

        var prefabNames = prefabPaths.Select(p => Path.GetFileNameWithoutExtension(p)).ToArray();
        selectedPrefabIndex = EditorGUILayout.Popup("Ship prefab", selectedPrefabIndex, prefabNames);

        normalMapTexture = (Texture2D)EditorGUILayout.ObjectField(
            "Normal map texture", normalMapTexture, typeof(Texture2D), false);

        var texture = normalMapTexture;

        rendererName = EditorGUILayout.TextField("Hull renderer name", rendererName);
        bumpStrength = EditorGUILayout.Slider("Bump strength", bumpStrength, 0f, 6f);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Apply", GUILayout.Height(30)))
        {
            Apply();
        }
        if (GUILayout.Button("Check import", GUILayout.Height(30)))
        {
            CheckImport();
        }
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(lastResult))
        {
            EditorGUILayout.HelpBox(lastResult, MessageType.None);
        }
    }

    private GameObject GetPrefab()
    {
        if (prefabPaths == null || selectedPrefabIndex < 0 || selectedPrefabIndex >= prefabPaths.Length)
        {
            return null;
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[selectedPrefabIndex]);
    }

    private void CheckImport()
    {
        var texture = normalMapTexture as Texture2D;
        if (texture == null)
        {
            lastResult = "Pick a normal map texture first.";
            return;
        }

        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
        if (importer == null)
        {
            lastResult = "Texture has no importer (not a project asset?).";
            return;
        }

        lastResult = $"Texture: {texture.name}\n" +
                     $"Type: {importer.textureType}\n" +
                     $"sRGB: {importer.sRGBTexture}\n" +
                     $"Size: {texture.width}x{texture.height}";
    }

    private void Apply()
    {
        var prefab = GetPrefab();
        var texture = normalMapTexture as Texture2D;

        if (prefab == null)
        {
            lastResult = "Prefab not found. Refresh the list.";
            return;
        }
        if (texture == null)
        {
            lastResult = "Pick a normal map texture.";
            return;
        }

        var renderer = prefab.GetComponentsInChildren<SpriteRenderer>(true)
            .FirstOrDefault(sr => sr.name == rendererName);
        if (renderer == null)
        {
            lastResult = $"No SpriteRenderer named '{rendererName}' in {prefab.name}.";
            return;
        }

        // 1. Fix texture import: external normal map, linear color space.
        string texturePath = AssetDatabase.GetAssetPath(texture);
        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer != null)
        {
            bool dirty = false;
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                dirty = true;
            }
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                dirty = true;
            }
            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        // 2. Create or reuse the volumetric material with the bump map.
        var shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            lastResult = $"Shader '{ShaderName}' not found.";
            return;
        }

        string materialPath = $"{MaterialFolder}/{prefab.name}VolumetricNormalMat.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader) { name = Path.GetFileNameWithoutExtension(materialPath) };
            ConfigureShipPreset(material);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        else if (material.shader != shader)
        {
            material.shader = shader;
            ConfigureShipPreset(material);
        }

        material.SetTexture("_BumpMap", texture);
        material.SetFloat("_UseBumpMap", 1f);
        material.SetFloat("_BumpStrength", bumpStrength);
        EditorUtility.SetDirty(material);

        // 3. Assign the material to the hull renderer inside the prefab.
        var prefabAsset = PrefabUtility.LoadPrefabContents(prefabPaths[selectedPrefabIndex]);
        try
        {
            var target = prefabAsset.GetComponentsInChildren<SpriteRenderer>(true)
                .FirstOrDefault(sr => sr.name == rendererName);
            if (target == null)
            {
                lastResult = $"Renderer '{rendererName}' disappeared inside prefab contents.";
                return;
            }
            target.sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(prefabAsset, prefabPaths[selectedPrefabIndex]);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabAsset);
        }

        AssetDatabase.SaveAssets();
        lastResult = $"Done.\nMaterial: {materialPath}\nRenderer: {prefab.name}/{rendererName}\n" +
                     $"Bump: {texture.name} ({texture.width}x{texture.height})";
    }

    /// <summary>Ship preset values, mirrored from SpaceVolumetricMaterialUtility.</summary>
    private static void ConfigureShipPreset(Material material)
    {
        material.SetVector("_LightDir", new Vector4(-0.46f, 0.56f, 0.68f, 0f));
        material.SetVector("_TopLightDir", new Vector4(0.46f, 0.56f, 0.68f, 0f));
        material.SetVector("_FillDir", new Vector4(0.50f, -0.56f, 0.66f, 0f));
        material.SetFloat("_BumpStrength", 2.65f);
        material.SetFloat("_EdgeBevel", 0.85f);
        material.SetFloat("_SphereMode", 0f);
        material.SetFloat("_TexLodBias", 0f);
        material.SetColor("_KeyColor", new Color(1.06f, 1.06f, 1.05f, 1f));
        material.SetColor("_TopLightColor", new Color(0.84f, 0.92f, 1.06f, 1f));
        material.SetColor("_FillColor", new Color(0.40f, 0.60f, 0.90f, 1f));
        material.SetColor("_AmbientColor", new Color(0.48f, 0.54f, 0.64f, 1f));
        material.SetFloat("_SpecularPower", 20f);
        material.SetFloat("_SpecularStrength", 0.42f);
        material.SetColor("_RimColor", new Color(0.62f, 0.88f, 1.0f, 1f));
        material.SetFloat("_RimStrength", 0.42f);
        material.SetFloat("_BrightnessBoost", 1.18f);
        material.SetFloat("_DetailSharpen", 0.24f);
        material.SetFloat("_SelfIllumThreshold", 0.92f);
        material.SetFloat("_DistanceHaze", 0f);
    }
}