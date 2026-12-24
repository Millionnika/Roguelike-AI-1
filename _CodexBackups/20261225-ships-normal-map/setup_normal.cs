// Editor helper: configure normal-map import + create shared ship normal material.
var texPath = "Assets/Sprites/Ships/1 ships_n.png";
var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
if (tex == null) { return "TEX NULL"; }

var importer = UnityEditor.AssetImporter.GetAtPath(texPath) as UnityEditor.TextureImporter;
if (importer != null)
{
    importer.textureType = UnityEditor.TextureImporterType.NormalMap;
    importer.sRGBTexture = false;
    importer.mipmapEnabled = false;
    importer.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed;
    importer.SaveAndReimport();
}

// Shared material mirroring SpaceVolumetricMaterialUtility Ship preset + bump map.
var matPath = "Assets/Materials/ShipsVolumetricNormalMat.mat";
var shader = Shader.Find("SpaceFrontier/VolumetricSprite2D");
if (shader == null) { return "SHADER NULL"; }

var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(matPath);
if (mat == null)
{
    mat = new Material(shader) { name = "ShipsVolumetricNormalMat" };
    UnityEditor.AssetDatabase.CreateAsset(mat, matPath);
}
mat.shader = shader;

mat.SetVector("_LightDir", new Vector4(-0.46f, 0.56f, 0.68f, 0f));
mat.SetVector("_TopLightDir", new Vector4(0.46f, 0.56f, 0.68f, 0f));
mat.SetVector("_FillDir", new Vector4(0.50f, -0.56f, 0.66f, 0f));
mat.SetFloat("_BumpStrength", 2.65f);
mat.SetFloat("_EdgeBevel", 0.85f);
mat.SetFloat("_SphereMode", 0f);
mat.SetFloat("_TexLodBias", 0f);
mat.SetColor("_KeyColor", new Color(1.06f, 1.06f, 1.05f, 1f));
mat.SetColor("_TopLightColor", new Color(0.84f, 0.92f, 1.06f, 1f));
mat.SetColor("_FillColor", new Color(0.40f, 0.60f, 0.90f, 1f));
mat.SetColor("_AmbientColor", new Color(0.48f, 0.54f, 0.64f, 1f));
mat.SetFloat("_SpecularPower", 20f);
mat.SetFloat("_SpecularStrength", 0.42f);
mat.SetColor("_RimColor", new Color(0.62f, 0.88f, 1.0f, 1f));
mat.SetFloat("_RimStrength", 0.42f);
mat.SetFloat("_BrightnessBoost", 1.18f);
mat.SetFloat("_DetailSharpen", 0.24f);
mat.SetFloat("_SelfIllumThreshold", 0.92f);
mat.SetFloat("_DistanceHaze", 0f);
mat.SetTexture("_BumpMap", tex);
mat.SetFloat("_UseBumpMap", 1f);
UnityEditor.EditorUtility.SetDirty(mat);
UnityEditor.AssetDatabase.SaveAssets();

return "OK import=" + importer.textureType + " sRGB=" + importer.sRGBTexture + " | mat=" + matPath;