#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// One-click PlayerSettings configuration and build commands for Windows x64 (.exe) and Android (.apk).
/// </summary>
public static class ProjectBuildTools
{
    public const string CompanyName = "Space Frontier Studio";
    public const string ProductName = "Space Frontier";
    public const string AppVersion = "0.6.345";
    public const int AndroidVersionCode = 345;
    public const string ApplicationId = "com.spacefrontier.roguelite";
    public const string AppIconPath = "Assets/Art/UI/AppIcon_SpaceFrontier.png";

    public const string WindowsOutputPath = "Builds/Windows/SpaceFrontier.exe";
    public const string AndroidOutputPath = "Builds/Android/SpaceFrontier.apk";

    public static readonly string[] AlwaysIncludedShaderPaths =
    {
        "Assets/Shaders/AdditiveGlow2D.shader",
        "Assets/Shaders/BlackHoleVortex2D.shader",
        "Assets/Shaders/DockHoloField2D.shader",
        "Assets/Shaders/EnergyShield2D.shader",
        "Assets/Shaders/ExplosionSphere3D.shader",
        "Assets/Shaders/GravityAnomaly2D.shader",
        "Assets/Shaders/HealWave2D.shader",
        "Assets/Shaders/PlasmaSphere3D.shader",
        "Assets/Shaders/RescueZone2D.shader",
        "Assets/Shaders/SmokeCloud3D.shader",
        "Assets/Shaders/SpaceVolumetricSprite2D.shader",
        "Assets/Shaders/WarpPortal2D.shader",
        "Assets/Shaders/WarpTunnel2D.shader",
        "Assets/VFX/SpaceThrusters/SpaceBoosterFlame2D.shader"
    };

    public static readonly string[] AlwaysIncludedShaderNames =
    {
        "Sprites/Default",
        "Universal Render Pipeline/2D/Sprite-Unlit-Default",
        "Universal Render Pipeline/Particles/Unlit"
    };

    /// <summary>
    /// Ensures runtime Shader.Find(...) shaders are never stripped from standalone/Android builds.
    /// </summary>
    [MenuItem("Space Frontier/Build/0. Register Always-Included Shaders")]
    public static void EnsureAlwaysIncludedShaders()
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("[ProjectBuildTools] Could not load ProjectSettings/GraphicsSettings.asset");
            return;
        }

        SerializedObject so = new SerializedObject(assets[0]);
        SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
        if (list == null)
        {
            Debug.LogWarning("[ProjectBuildTools] m_AlwaysIncludedShaders property missing.");
            return;
        }

        int added = 0;
        foreach (string path in AlwaysIncludedShaderPaths)
        {
            Shader sh = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (sh == null)
            {
                Debug.LogWarning($"[ProjectBuildTools] Shader asset not found: {path}");
                continue;
            }
            if (AddUniqueShader(list, sh)) added++;
        }

        foreach (string shaderName in AlwaysIncludedShaderNames)
        {
            Shader sh = Shader.Find(shaderName);
            if (sh == null) continue;
            if (AddUniqueShader(list, sh)) added++;
        }

        if (added > 0)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        Debug.Log($"[ProjectBuildTools] Always-included shaders verified: total={list.arraySize}, newlyAdded={added}");
    }

    private static bool AddUniqueShader(SerializedProperty list, Shader shader)
    {
        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                return false;
        }
        int idx = list.arraySize;
        list.InsertArrayElementAtIndex(idx);
        list.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
        return true;
    }

    [MenuItem("Space Frontier/Build/1. Apply Player Settings & Icon")]
    public static void ApplyPlayerSettings()
    {
        EnsureIconImported();
        EnsureAlwaysIncludedShaders();

        PlayerSettings.companyName = CompanyName;
        PlayerSettings.productName = ProductName;
        PlayerSettings.bundleVersion = AppVersion;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, ApplicationId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);

        // Windows / Desktop settings
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.visibleInBackground = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

        // Android settings (debug-signed APK for direct installation on test devices)
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.Android.forceInternetPermission = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

        // App icon for Default, Standalone, and Android
        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
        if (iconTex != null)
        {
            ApplyIconToTarget(NamedBuildTarget.Unknown, iconTex);
            ApplyIconToTarget(NamedBuildTarget.Standalone, iconTex);
            ApplyIconToTarget(NamedBuildTarget.Android, iconTex);

            PlatformIconKind[] androidKinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
            foreach (PlatformIconKind kind in androidKinds)
            {
                PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                if (slots == null || slots.Length == 0)
                    continue;

                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].maxLayerCount >= 2)
                        slots[i].SetTextures(iconTex, iconTex);
                    else
                        slots[i].SetTexture(iconTex);
                }

                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
            }
        }
        else
        {
            Debug.LogWarning($"[ProjectBuildTools] Icon not found at {AppIconPath}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[ProjectBuildTools] Applied PlayerSettings: {ProductName} v{AppVersion} ({ApplicationId}), icon={(iconTex != null ? iconTex.name : "NONE")}");
    }

    [MenuItem("Space Frontier/Build/2. Build Windows x64 (.exe)")]
    public static void BuildWindowsMenu()
    {
        BuildWindows(true);
    }

    [MenuItem("Space Frontier/Build/3. Build Android (.apk)")]
    public static void BuildAndroidMenu()
    {
        BuildAndroid(true);
    }

    public static string BuildWindows(bool applySettingsFirst = true)
    {
        if (applySettingsFirst)
            ApplyPlayerSettings();

        string[] scenes = GetEnabledScenes();
        if (scenes.Length == 0)
            throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");

        string fullOut = Path.GetFullPath(WindowsOutputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOut));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = fullOut,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        string msg = $"[ProjectBuildTools] Windows build: {summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}, size={summary.totalSize} bytes, time={summary.totalTime}, out={fullOut}";
        if (summary.result == BuildResult.Succeeded)
            Debug.Log(msg);
        else
            Debug.LogError(msg);
        return msg;
    }

    public static string BuildAndroid(bool applySettingsFirst = true)
    {
        if (applySettingsFirst)
            ApplyPlayerSettings();

        string[] scenes = GetEnabledScenes();
        if (scenes.Length == 0)
            throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");

        EditorUserBuildSettings.buildAppBundle = false; // Produce .apk instead of .aab
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            if (!switched)
                throw new InvalidOperationException("Failed to switch active build target to Android.");
        }

        string fullOut = Path.GetFullPath(AndroidOutputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOut));

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = fullOut,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        string msg = $"[ProjectBuildTools] Android build: {summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}, size={summary.totalSize} bytes, time={summary.totalTime}, out={fullOut}";
        if (summary.result == BuildResult.Succeeded)
            Debug.Log(msg);
        else
            Debug.LogError(msg);
        return msg;
    }

    private static string[] GetEnabledScenes()
    {
        return EditorBuildSettings.scenes
            .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
            .Select(s => s.path)
            .ToArray();
    }

    private static void EnsureIconImported()
    {
        AssetDatabase.ImportAsset(AppIconPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(AppIconPath) as TextureImporter;
        if (importer == null)
            return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
        if (importer.maxTextureSize != 1024) { importer.maxTextureSize = 1024; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (changed)
            importer.SaveAndReimport();
    }

    private static void ApplyIconToTarget(NamedBuildTarget target, Texture2D iconTex)
    {
        int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
        if (sizes == null || sizes.Length == 0)
        {
            PlayerSettings.SetIcons(target, new[] { iconTex }, IconKind.Any);
            return;
        }

        Texture2D[] icons = new Texture2D[sizes.Length];
        for (int i = 0; i < icons.Length; i++)
            icons[i] = iconTex;
        PlayerSettings.SetIcons(target, icons, IconKind.Any);
    }
}
#endif
