using UnityEngine;

public enum ControlSchemeMode
{
    Auto = 0,
    Desktop = 1,
    VirtualJoystick = 2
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

    public static readonly int[] FpsOptions = { 60, 90, 120, 144 };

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
        get => Mathf.Clamp(PlayerPrefs.GetInt(FpsPrefKey, 2), 0, FpsOptions.Length - 1);
        set
        {
            int clamped = Mathf.Clamp(value, 0, FpsOptions.Length - 1);
            PlayerPrefs.SetInt(FpsPrefKey, clamped);
            PlayerPrefs.Save();
            ApplyPerformance();
        }
    }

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
        ApplyAudio();
    }

    public static void ApplyPerformance()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FpsOptions[SelectedFpsIndex];
    }

    public static bool SpellBrigadeMode
    {
        get => PlayerPrefs.GetInt("SpellBrigadeMode", 0) == 1;
        set
        {
            PlayerPrefs.SetInt("SpellBrigadeMode", value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void ApplyAudio()
    {
        AudioListener.volume = MasterVolume;
    }
}
