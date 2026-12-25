using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Упрощённый инструмент настройки света и карт нормалей кораблей с переходом в полный режим.
/// Menu: Tools/Space Frontier/Свет и нормали (также Tools/Ship/Normal Map Tool)
/// </summary>
public class ShipNormalMapTool : EditorWindow
{
    private const string ShaderName = "SpaceFrontier/VolumetricSprite2D";
    private const string MaterialFolder = "Assets/Materials";
    private const string SharedShipsMaterialPath = "Assets/Materials/ShipsVolumetricNormalMat.mat";
    private const string PrefabSearchRoot = "Assets/Prefabs/Ships";

    private string[] prefabPaths;
    private int selectedPrefabIndex;
    private Texture2D normalMapTexture;
    private string rendererName = "Body";
    private float bumpStrength = 3.2f;
    private float brightnessBoost = 1.42f;
    private float specularStrength = 0.62f;
    private bool showAdvanced;
    private Material activeMaterial;
    private string lastResult = "";

    [MenuItem("Tools/Space Frontier/Свет и нормали")]
    [MenuItem("Tools/Ship/Normal Map Tool")]
    private static void Open()
    {
        var window = GetWindow<ShipNormalMapTool>("Свет и нормали");
        window.minSize = new Vector2(400, 420);
        window.RefreshPrefabList();
        window.LoadSharedMaterial();
    }

    private void OnEnable()
    {
        RefreshPrefabList();
        LoadSharedMaterial();
    }

    private void LoadSharedMaterial()
    {
        activeMaterial = AssetDatabase.LoadAssetAtPath<Material>(SharedShipsMaterialPath);
        if (activeMaterial != null)
        {
            bumpStrength = activeMaterial.GetFloat("_BumpStrength");
            brightnessBoost = activeMaterial.GetFloat("_BrightnessBoost");
            specularStrength = activeMaterial.GetFloat("_SpecularStrength");
            normalMapTexture = activeMaterial.GetTexture("_BumpMap") as Texture2D;
        }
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
        EditorGUILayout.LabelField("Свет и карты нормалей (быстрая настройка)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Здесь всё в одном окне:\n" +
            "1. Выберите готовый стиль света (например, «Яркий дневной»).\n" +
            "2. Подкрутите 3 простых ползунка — изменения видны сразу.\n" +
            "3. При желании назначьте карту нормалей на любой корабль.",
            MessageType.Info);

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Быстрые стили света (для всех кораблей)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Яркий дневной", GUILayout.Height(28))) ApplyLightPresetToAll(0);
        if (GUILayout.Button("Красочный космос", GUILayout.Height(28))) ApplyLightPresetToAll(1);
        if (GUILayout.Button("Мрачный", GUILayout.Height(28))) ApplyLightPresetToAll(2);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);
        activeMaterial = (Material)EditorGUILayout.ObjectField("Материал кораблей", activeMaterial, typeof(Material), false);
        if (activeMaterial != null)
        {
            EditorGUI.BeginChangeCheck();
            bumpStrength = EditorGUILayout.Slider("Рельеф нормалей", bumpStrength, 0f, 6f);
            brightnessBoost = EditorGUILayout.Slider("Яркость", brightnessBoost, 0.5f, 2.0f);
            specularStrength = EditorGUILayout.Slider("Сила блика", specularStrength, 0f, 1.5f);
            if (EditorGUI.EndChangeCheck())
            {
                activeMaterial.SetFloat("_BumpStrength", bumpStrength);
                activeMaterial.SetFloat("_BrightnessBoost", brightnessBoost);
                activeMaterial.SetFloat("_SpecularStrength", specularStrength);
                EditorUtility.SetDirty(activeMaterial);
            }

            if (GUILayout.Button("Открыть материал в Inspector"))
            {
                Selection.activeObject = activeMaterial;
                EditorGUIUtility.PingObject(activeMaterial);
            }
        }

        EditorGUILayout.Space(6);
        showAdvanced = EditorGUILayout.Foldout(showAdvanced, "Полный режим (все параметры света)", true);
        if (showAdvanced && activeMaterial != null)
        {
            EditorGUI.BeginChangeCheck();
            var keyDir = EditorGUILayout.Vector3Field("Направление солнца", activeMaterial.GetVector("_LightDir"));
            var keyCol = EditorGUILayout.ColorField("Цвет солнца", activeMaterial.GetColor("_KeyColor"));
            var topCol = EditorGUILayout.ColorField("Верхний свет", activeMaterial.GetColor("_TopLightColor"));
            var fillCol = EditorGUILayout.ColorField("Заполняющий свет", activeMaterial.GetColor("_FillColor"));
            var ambCol = EditorGUILayout.ColorField("Общий ambient", activeMaterial.GetColor("_AmbientColor"));
            var specPow = EditorGUILayout.Slider("Резкость блика", activeMaterial.GetFloat("_SpecularPower"), 2f, 48f);
            var rimStr = EditorGUILayout.Slider("Контурный свет (Rim)", activeMaterial.GetFloat("_RimStrength"), 0f, 1.5f);
            var rimCol = EditorGUILayout.ColorField("Цвет контура", activeMaterial.GetColor("_RimColor"));
            var bevel = EditorGUILayout.Slider("Фаска краёв", activeMaterial.GetFloat("_EdgeBevel"), 0f, 2f);
            if (EditorGUI.EndChangeCheck())
            {
                activeMaterial.SetVector("_LightDir", new Vector4(keyDir.x, keyDir.y, keyDir.z, 0f));
                activeMaterial.SetColor("_KeyColor", keyCol);
                activeMaterial.SetColor("_TopLightColor", topCol);
                activeMaterial.SetColor("_FillColor", fillCol);
                activeMaterial.SetColor("_AmbientColor", ambCol);
                activeMaterial.SetFloat("_SpecularPower", specPow);
                activeMaterial.SetFloat("_RimStrength", rimStr);
                activeMaterial.SetColor("_RimColor", rimCol);
                activeMaterial.SetFloat("_EdgeBevel", bevel);
                EditorUtility.SetDirty(activeMaterial);
            }
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Назначить карту нормалей на префаб", EditorStyles.boldLabel);
        if (GUILayout.Button("Обновить список кораблей"))
        {
            RefreshPrefabList();
        }

        var prefabNames = prefabPaths.Select(p => Path.GetFileNameWithoutExtension(p)).ToArray();
        selectedPrefabIndex = EditorGUILayout.Popup("Префаб корабля", selectedPrefabIndex, prefabNames);
        normalMapTexture = (Texture2D)EditorGUILayout.ObjectField("Карта нормалей (_n)", normalMapTexture, typeof(Texture2D), false);
        rendererName = EditorGUILayout.TextField("Имя рендерера корпуса", rendererName);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Применить к префабу", GUILayout.Height(28)))
        {
            Apply();
        }
        if (GUILayout.Button("Проверить импорт", GUILayout.Height(28)))
        {
            CheckImport();
        }
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(lastResult))
        {
            EditorGUILayout.HelpBox(lastResult, MessageType.None);
        }
    }

    private void ApplyLightPresetToAll(int preset)
    {
        string[] paths = {
            SharedShipsMaterialPath,
            "Assets/Materials/ValkyrieVolumetricNormalMat.mat",
            "Assets/Materials/AegisVolumetricNormalMat.mat"
        };
        int count = 0;
        foreach (string path in paths)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;
            ApplyLightPreset(mat, preset);
            EditorUtility.SetDirty(mat);
            count++;
        }
        AssetDatabase.SaveAssets();
        LoadSharedMaterial();
        string name = preset == 0 ? "Яркий дневной" : (preset == 1 ? "Красочный космос" : "Мрачный");
        lastResult = $"Применён стиль «{name}» к {count} материалам.";
    }

    private static void ApplyLightPreset(Material mat, int preset)
    {
        if (preset == 0) // Яркий дневной (как на земле)
        {
            mat.SetVector("_LightDir", new Vector4(-0.42f, 0.58f, 0.70f, 0f));
            mat.SetVector("_TopLightDir", new Vector4(0.35f, 0.62f, 0.70f, 0f));
            mat.SetVector("_FillDir", new Vector4(0.45f, -0.50f, 0.74f, 0f));
            mat.SetColor("_KeyColor", new Color(1.25f, 1.20f, 1.10f, 1f));
            mat.SetColor("_TopLightColor", new Color(0.95f, 1.02f, 1.14f, 1f));
            mat.SetColor("_FillColor", new Color(0.55f, 0.72f, 0.96f, 1f));
            mat.SetColor("_AmbientColor", new Color(0.68f, 0.74f, 0.84f, 1f));
            mat.SetFloat("_BumpStrength", 3.4f);
            mat.SetFloat("_SpecularPower", 22f);
            mat.SetFloat("_SpecularStrength", 0.65f);
            mat.SetColor("_RimColor", new Color(0.85f, 0.94f, 1.0f, 1f));
            mat.SetFloat("_RimStrength", 0.35f);
            mat.SetFloat("_BrightnessBoost", 1.42f);
        }
        else if (preset == 1) // Красочный космос
        {
            mat.SetVector("_LightDir", new Vector4(-0.50f, 0.62f, 0.60f, 0f));
            mat.SetVector("_TopLightDir", new Vector4(0.50f, 0.62f, 0.60f, 0f));
            mat.SetVector("_FillDir", new Vector4(0.55f, -0.55f, 0.62f, 0f));
            mat.SetColor("_KeyColor", new Color(1.18f, 1.14f, 1.08f, 1f));
            mat.SetColor("_TopLightColor", new Color(0.82f, 0.96f, 1.18f, 1f));
            mat.SetColor("_FillColor", new Color(0.42f, 0.66f, 1.02f, 1f));
            mat.SetColor("_AmbientColor", new Color(0.48f, 0.56f, 0.72f, 1f));
            mat.SetFloat("_BumpStrength", 3.1f);
            mat.SetFloat("_SpecularPower", 18f);
            mat.SetFloat("_SpecularStrength", 0.58f);
            mat.SetColor("_RimColor", new Color(0.45f, 0.90f, 1.0f, 1f));
            mat.SetFloat("_RimStrength", 0.55f);
            mat.SetFloat("_BrightnessBoost", 1.28f);
        }
        else // Мрачный
        {
            ConfigureShipPreset(mat);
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