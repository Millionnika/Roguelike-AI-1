// Verify: each ship prefab Body renderer uses the shared normal material with bump map.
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
var sb = new System.Text.StringBuilder();
foreach (var path in prefabPaths)
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (go == null) { sb.Append(System.IO.Path.GetFileName(path) + ":NULL;"); continue; }
    SpriteRenderer body = null;
    foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
    {
        string n = sr.name.ToLowerInvariant();
        if ((n.Contains("body") || n.Contains("hull")) && !n.Contains("shield") && !n.Contains("aura") && !n.Contains("thruster")) { body = sr; break; }
    }
    if (body == null) { sb.Append(System.IO.Path.GetFileName(path) + ":NOBODY;"); continue; }
    var m = body.sharedMaterial;
    string bump = (m != null && m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) ? ((Texture)m.GetTexture("_BumpMap")).name : "none";
    float useBump = (m != null && m.HasProperty("_UseBumpMap")) ? m.GetFloat("_UseBumpMap") : -1f;
    sb.Append(System.IO.Path.GetFileName(path) + " mat=" + (m != null ? m.name : "null") + " useBump=" + useBump + " bump=" + bump + ";");
}
return sb.ToString();