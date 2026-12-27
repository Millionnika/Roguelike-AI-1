using UnityEngine;

public enum ControlSchemeMode
{
    Auto = 0,
    Desktop = 1,
    VirtualJoystick = 2
}

public enum GraphicsQualityMode
{
    Original = 0,
    LowEnd = 1
}

/// <summary>
/// Единый сервис хранения и применения настроек игры (язык, FPS, громкость, управление, выбранный корабль).
/// Используется как в главном меню (MainMenuScene), так и в боевой сцене (GameScene).
/// </summary>
public static class GameSettingsService
{
    public const string MasterVolumePrefKey = "space_master_volume";
    public const string SelectedShipPrefKey = "space_selected_ship";
    public const string LanguagePrefKey = "space_language";
    public const string FpsPrefKey = "space_fps_index";
    public const string ControlModePrefKey = "space_control_mode";
    public const string JoystickOnRightPrefKey = "space_joystick_on_right";
    public const string VSyncPrefKey = "space_vsync_enabled";
    public const string GraphicsQualityPrefKey = "space_graphics_quality";

    public static readonly int[] FpsOptions = { 30, 60, 90, 120, 144 };

    /// <summary>Флаг перехода из внешнего главного меню, чтобы GameScene не показывала стартовое меню повторно.</summary>
    public static bool LaunchedFromExternalMenu { get; set; }

    public static bool IsRussian
    {
        get => PlayerPrefs.GetInt(LanguagePrefKey, 0) == 0;
        set
        {
            PlayerPrefs.SetInt(LanguagePrefKey, value ? 0 : 1);
            PlayerPrefs.Save();
        }
    }

    public static int SelectedFpsIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(FpsPrefKey, 3), 0, FpsOptions.Length - 1);
        set
        {
            int clamped = Mathf.Clamp(value, 0, FpsOptions.Length - 1);
            PlayerPrefs.SetInt(FpsPrefKey, clamped);
            PlayerPrefs.Save();
            ApplyPerformance();
        }
    }

    public static bool VSyncEnabled
    {
        get => PlayerPrefs.GetInt(VSyncPrefKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(VSyncPrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            ApplyPerformance();
        }
    }

    public static GraphicsQualityMode GraphicsQuality
    {
        get
        {
            int raw = PlayerPrefs.GetInt(GraphicsQualityPrefKey, 0);
            return raw == 1 ? GraphicsQualityMode.LowEnd : GraphicsQualityMode.Original;
        }
        set
        {
            PlayerPrefs.SetInt(GraphicsQualityPrefKey, (int)value);
            PlayerPrefs.Save();
            ApplyGraphicsQuality();
        }
    }

    public static bool IsLowEndGraphics => GraphicsQuality == GraphicsQualityMode.LowEnd;

    public static float MasterVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumePrefKey, 1f));
        set
        {
            float clamped = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolumePrefKey, clamped);
            PlayerPrefs.Save();
            ApplyAudio();
        }
    }

    public static int SelectedShipIndex
    {
        get => Mathf.Max(0, PlayerPrefs.GetInt(SelectedShipPrefKey, 0));
        set
        {
            PlayerPrefs.SetInt(SelectedShipPrefKey, Mathf.Max(0, value));
            PlayerPrefs.Save();
        }
    }

    public static bool JoystickOnRight
    {
        get => PlayerPrefs.GetInt(JoystickOnRightPrefKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(JoystickOnRightPrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static ControlSchemeMode ControlMode
    {
        get
        {
            int raw = PlayerPrefs.GetInt(ControlModePrefKey, 0);
            return raw >= 0 && raw <= 2 ? (ControlSchemeMode)raw : ControlSchemeMode.Auto;
        }
        set
        {
            PlayerPrefs.SetInt(ControlModePrefKey, (int)value);
            PlayerPrefs.Save();
        }
    }

    internal static bool ShouldUseVirtualJoystick(IPlatformService platformService)
    {
        switch (ControlMode)
        {
            case ControlSchemeMode.Desktop:
                return false;
            case ControlSchemeMode.VirtualJoystick:
                return true;
            default:
                return platformService != null && platformService.ShouldUseVirtualJoystick();
        }
    }

    public static void ApplyAll()
    {
        ApplyPerformance();
        ApplyGraphicsQuality();
        ApplyAudio();
    }

    public static void ApplyPerformance()
    {
        QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
        Application.targetFrameRate = FpsOptions[SelectedFpsIndex];
    }

    public static void ApplyGraphicsQuality()
    {
        bool low = IsLowEndGraphics;
        QualitySettings.globalTextureMipmapLimit = low ? 1 : 0;
        SpacePointLight2D.MaxEffectiveLights = low ? 2 : 12;

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            var urpData = mainCam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (urpData != null)
            {
                urpData.renderPostProcessing = !low;
            }
        }
    }

    public static bool ArcaneSurvivalMode
    {
        get => PlayerPrefs.GetInt("ArcaneSurvivalMode", 0) == 1;
        set
        {
            PlayerPrefs.SetInt("ArcaneSurvivalMode", value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void ApplyAudio()
    {
        AudioListener.volume = MasterVolume;
    }
}
