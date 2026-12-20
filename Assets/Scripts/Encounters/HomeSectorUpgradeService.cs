using UnityEngine;

/// <summary>
/// Мета-прогрессия и развитие домашнего сектора (столп H):
/// постоянные улучшения станции, ангара дронов, оружейной и реакторного узла за Лом.
/// </summary>
public static class HomeSectorUpgradeService
{
    public enum UpgradeType
    {
        BaseFortification = 0,
        DroneBay = 1,
        Armory = 2,
        ReactorGrid = 3
    }

    public const int MaxLevel = 5;
    private const string KeyPrefix = "HomeSectorUpgrade_";

    public static int GetLevel(UpgradeType type)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(KeyPrefix + (int)type, 0), 0, MaxLevel);
    }

    public static int GetNextCost(UpgradeType type)
    {
        int lvl = GetLevel(type);
        if (lvl >= MaxLevel) return 0;
        int baseCost = type switch
        {
            UpgradeType.BaseFortification => 60,
            UpgradeType.DroneBay => 75,
            UpgradeType.Armory => 80,
            UpgradeType.ReactorGrid => 65,
            _ => 70
        };
        return baseCost * (lvl + 1);
    }

    public static bool TryUpgrade(UpgradeType type, ref int scrapBalance)
    {
        int lvl = GetLevel(type);
        if (lvl >= MaxLevel) return false;
        int cost = GetNextCost(type);
        if (scrapBalance < cost) return false;

        scrapBalance -= cost;
        PlayerPrefs.SetInt(KeyPrefix + (int)type, lvl + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static float GetBaseDefenseMultiplier() => 1f + GetLevel(UpgradeType.BaseFortification) * 0.15f;
    public static float GetDroneDamageMultiplier() => 1.10f + GetLevel(UpgradeType.DroneBay) * 0.15f;
    public static float GetDroneDurabilityMultiplier() => 1.10f + GetLevel(UpgradeType.DroneBay) * 0.18f;
    public static float GetPlayerWeaponDamageMultiplier() => 1.20f + GetLevel(UpgradeType.Armory) * 0.10f;
    public static float GetPlayerSpeedMultiplier() => 1f + GetLevel(UpgradeType.ReactorGrid) * 0.07f;

    public static string GetTitle(UpgradeType type, bool isRu)
    {
        return type switch
        {
            UpgradeType.BaseFortification => isRu ? "Модернизация Станции" : "Station Upgrade",
            UpgradeType.DroneBay => isRu ? "Расширение Дока" : "Dock Expansion",
            UpgradeType.Armory => isRu ? "Оружейный цех" : "Armory Bay",
            UpgradeType.ReactorGrid => isRu ? "Синтезатор реактора" : "Reactor Grid",
            _ => type.ToString()
        };
    }

    public static string GetBonusSummary(UpgradeType type, bool isRu)
    {
        int lvl = GetLevel(type);
        return type switch
        {
            UpgradeType.BaseFortification => isRu ? $"Защита и ремонт станции +{lvl * 15}%" : $"Station Def +{lvl * 15}%",
            UpgradeType.DroneBay => isRu ? $"Док: урон дронов +{lvl * 15}%, прочн. +{lvl * 18}%" : $"Dock: Drones Dmg +{lvl * 15}%, HP +{lvl * 18}%",
            UpgradeType.Armory => isRu ? $"Урон оружия +{lvl * 10}% (база +20%)" : $"Weapon Dmg +{lvl * 10}%",
            UpgradeType.ReactorGrid => isRu ? $"Скорость +{lvl * 7}%" : $"Speed +{lvl * 7}%",
            _ => string.Empty
        };
    }
}
