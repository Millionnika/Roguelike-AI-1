// Assign the shared ship normal material to the hull (Body) renderer of each ship prefab.
var matPath = "Assets/Materials/ShipsVolumetricNormalMat.mat";
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(matPath);
if (mat == null) { return "MAT NULL"; }

string[] prefabPaths = new string[]
{
    "Assets/Prefabs/Ships/Light/AeXia_Prefab.prefab",
    "Assets/Prefabs/Ships/Light/Ghost_Prefab.prefab",
    "Assets/Prefabs/Ships/Medium/Centurion_Prefab.prefab",
    "Assets/Prefabs/Ships/Destroyer/Archon_Prefab.prefab",
    "Assets/Prefabs/Ships/Destroyer/Titan_Prefab.prefab",
    "Assets/Prefabs/Ships/Dreadnought/Leviathan_Prefab.prefab",
    "Assets/Prefabs/Ships/Enemies/E1_Prefab.prefab",
    "Assets/Prefabs/Ships/Enemies/Elite_E1_Prefab.prefab",
    "Assets/Prefabs/Ships/Enemies/AxeMini_Prefab.prefab",
    "Assets/Prefabs/Ships/Enemies/Tonna_Prefab.prefab"
};

var report = new System.Text.StringBuilder();
foreach (var path in prefabPaths)
{
    var go = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    if (go == null) { report.Append(System.IO.Path.GetFileName(path) + ":LOAD_FAIL;"); continue; }

    SpriteRenderer body = null;
    var renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
    foreach (var sr in renderers)
    {
        string n = sr.name.ToLowerInvariant();
        bool isHull = (n.Contains("body") || n.Contains("hull"));
        bool isFx = n.Contains("shield") || n.Contains("aura") || n.Contains("thruster")
                 || n.Contains("engine") || n.Contains("glow") || n.Contains("ring")
                 || n.Contains("target") || n.Contains("laser") || n.Contains("beam");
        if (isHull && !isFx) { body = sr; break; }
    }
    if (body == null && renderers.Length > 0) { body = renderers[0]; }

    if (body == null)
    {
        report.Append(System.IO.Path.GetFileName(path) + ":NO_RENDERER;");
    }
    else
    {
        body.sharedMaterial = mat;
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path);
        report.Append(System.IO.Path.GetFileName(path) + ":" + body.name + ";");
    }
    UnityEditor.PrefabUtility.UnloadPrefabContents(go);
}

UnityEditor.AssetDatabase.SaveAssets();
return report.ToString();