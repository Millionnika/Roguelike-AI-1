#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-time builder: fills Assets/Prefabs/Bases/ShipDock.prefab with the full
/// hand-editable visual hierarchy (DockVisualRoot + all children) so the owner
/// can tune sprites, sizes and positions directly in the prefab editor.
/// Runtime ShipDock.EnsureDockVisual() keeps only authored parts as-is and
/// creates anything missing.
/// Run via menu: Tools > Roguelike > Rebuild ShipDock Prefab Visuals.
/// </summary>
public static class ShipDockPrefabBuilder
{
    private const string PrefabPath = "Assets/Prefabs/Bases/ShipDock.prefab";
    private const string PadSpritePath = "Assets/Generated/DockPadGlow.png";

    //[MenuItem("Tools/Roguelike/Rebuild ShipDock Prefab Visuals")]
    public static void Rebuild()
    {
        if (!File.Exists(PrefabPath))
        {
            Debug.LogError($"[ShipDockPrefabBuilder] Prefab not found: {PrefabPath}");
            return;
        }

        Sprite platformSprite = FindAssignedDockPlatformSprite();
        Sprite padSprite = EnsurePadGlowSpriteAsset();

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform visualRoot = root.transform.Find("DockVisualRoot");
            if (visualRoot == null)
            {
                GameObject vrGo = new GameObject("DockVisualRoot");
                vrGo.transform.SetParent(root.transform, false);
                vrGo.transform.localPosition = Vector3.zero;
                visualRoot = vrGo.transform;
            }

            BuildPlatformSprite(visualRoot, platformSprite);
            BuildPad(visualRoot, padSprite);
            BuildRings(visualRoot);
            BuildMarkers(visualRoot);
            BuildTexts(visualRoot);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"[ShipDockPrefabBuilder] Rebuilt visuals in {PrefabPath}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static Sprite FindAssignedDockPlatformSprite()
    {
        // Read the serialized dockPlatformSprite field from the prefab component.
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var dock = root.GetComponent<ShipDock>();
            if (dock == null)
            {
                return null;
            }

            var so = new SerializedObject(dock);
            SerializedProperty prop = so.FindProperty("dockPlatformSprite");
            return prop != null ? prop.objectReferenceValue as Sprite : null;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void BuildPlatformSprite(Transform visualRoot, Sprite sprite)
    {
        Transform existing = FindChild(visualRoot, "DockPlatformSprite");
        GameObject go = existing != null ? existing.gameObject : null;
        if (go == null)
        {
            go = new GameObject("DockPlatformSprite", typeof(SpriteRenderer));
            go.transform.SetParent(visualRoot, false);
            go.transform.localPosition = Vector3.zero;
        }

        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            sr.sprite = sprite;
        }

        sr.color = new Color(0.88f, 0.94f, 1f, 0.88f);
        sr.sortingOrder = -21;
        go.transform.localScale = new Vector3(1.65f, 1.65f, 1f);
    }

    private static void BuildPad(Transform visualRoot, Sprite padSprite)
    {
        GameObject go = GetOrCreateChild(visualRoot, "DockPad", typeof(SpriteRenderer));
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (padSprite != null)
        {
            sr.sprite = padSprite;
        }

        sr.color = new Color(0.10f, 0.48f, 0.72f, 0.14f);
        sr.sortingOrder = -20;
        go.transform.localScale = new Vector3(8f, 8f, 1f); // diameter = interactionRadius(4) * 2
    }

    private static void BuildRings(Transform visualRoot)
    {
        BuildCircle(visualRoot, "OuterRing", 4f, 56, 0.08f, new Color(0.18f, 0.72f, 0.96f, 0.55f), -19);
        BuildCircle(visualRoot, "InnerOctagon", 4f * 0.56f, 8, 0.055f, new Color(0.24f, 0.82f, 1f, 0.45f), -19);
    }

    private static void BuildCircle(Transform parent, string name, float radius, int segments, float width, Color color, int sortingOrder)
    {
        GameObject go = GetOrCreateChild(parent, name, typeof(LineRenderer));
        LineRenderer lr = go.GetComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
        }

        lr.startWidth = width;
        lr.endWidth = width;
        lr.startColor = color;
        lr.endColor = color;
        lr.sortingOrder = sortingOrder;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            lr.material = new Material(shader);
        }
    }

    private static void BuildMarkers(Transform visualRoot)
    {
        // Remove auto-generated duplicates, then rebuild 4 markers.
        for (int i = visualRoot.childCount - 1; i >= 0; i--)
        {
            if (visualRoot.GetChild(i).name == "DockMarker")
            {
                Object.DestroyImmediate(visualRoot.GetChild(i).gameObject);
            }
        }

        BuildMarker(visualRoot, "DockMarker_N", new Vector3(0f, 4f, 0f), 0f);
        BuildMarker(visualRoot, "DockMarker_S", new Vector3(0f, -4f, 0f), 180f);
        BuildMarker(visualRoot, "DockMarker_E", new Vector3(4f, 0f, 0f), -90f);
        BuildMarker(visualRoot, "DockMarker_W", new Vector3(-4f, 0f, 0f), 90f);
    }

    private static void BuildMarker(Transform parent, string name, Vector3 localPos, float zRotation)
    {
        GameObject go = new GameObject(name, typeof(LineRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, zRotation);

        LineRenderer marker = go.GetComponent<LineRenderer>();
        marker.useWorldSpace = false;
        marker.loop = false;
        marker.positionCount = 3;
        marker.SetPosition(0, new Vector3(-0.35f, -0.25f, 0f));
        marker.SetPosition(1, new Vector3(0f, 0.15f, 0f));
        marker.SetPosition(2, new Vector3(0.35f, -0.25f, 0f));
        marker.startWidth = 0.06f;
        marker.endWidth = 0.06f;
        marker.startColor = new Color(0.45f, 0.90f, 1f, 0.85f);
        marker.endColor = new Color(0.45f, 0.90f, 1f, 0.85f);
        marker.sortingOrder = -18;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            marker.material = new Material(shader);
        }
    }

    private static void BuildTexts(Transform visualRoot)
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        GameObject titleGo = GetOrCreateChild(visualRoot, "DockTitle", typeof(TextMeshPro));
        titleGo.transform.localPosition = new Vector3(0f, -4.55f, 0f);
        TextMeshPro title = titleGo.GetComponent<TextMeshPro>();
        if (font != null)
        {
            title.font = font;
        }

        title.text = "ДОК";
        title.fontSize = 3.2f;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(0.58f, 0.88f, 1f, 0.88f);
        MeshRenderer titleRenderer = titleGo.GetComponent<MeshRenderer>();
        if (titleRenderer != null)
        {
            titleRenderer.sortingOrder = 5;
        }

        GameObject hintGo = GetOrCreateChild(visualRoot, "DockHint", typeof(TextMeshPro));
        hintGo.transform.localPosition = new Vector3(0f, -5.05f, 0f);
        TextMeshPro hint = hintGo.GetComponent<TextMeshPro>();
        if (font != null)
        {
            hint.font = font;
        }

        hint.text = "[E] КОРАБЛИ И СНАРЯЖЕНИЕ";
        hint.fontSize = 2.4f;
        hint.alignment = TextAlignmentOptions.Center;
        hint.color = new Color(0.28f, 0.95f, 0.65f, 0.90f);
        MeshRenderer hintRenderer = hintGo.GetComponent<MeshRenderer>();
        if (hintRenderer != null)
        {
            hintRenderer.sortingOrder = 5;
        }

        hintGo.SetActive(false); // runtime shows it when the player is in range
    }

    private static GameObject GetOrCreateChild(Transform parent, string name, params System.Type[] components)
    {
        Transform existing = FindChild(parent, name);
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        return go;
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>
    /// Bakes the radial-glow pad sprite (same look as the runtime procedural one)
    /// into Assets/Generated/DockPadGlow.png so the prefab can reference a real asset.
    /// </summary>
    private static Sprite EnsurePadGlowSpriteAsset()
    {
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(PadSpritePath);
        if (existing != null)
        {
            return existing;
        }

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float maxR = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                float a = d <= 1f ? Mathf.SmoothStep(1f, 0f, d) * 0.6f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        byte[] png = UnityEngine.ImageConversion.EncodeToPNG(tex);
        Object.DestroyImmediate(tex);

        if (png == null)
        {
            Debug.LogWarning("[ShipDockPrefabBuilder] ImageConversion not available; DockPad will keep its existing sprite.");
            return null;
        }

        string dir = Path.GetDirectoryName(PadSpritePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllBytes(PadSpritePath, png);
        AssetDatabase.ImportAsset(PadSpritePath);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(PadSpritePath);
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(PadSpritePath);
    }
}
#endif