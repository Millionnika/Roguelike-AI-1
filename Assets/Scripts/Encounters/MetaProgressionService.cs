using UnityEngine;

/// <summary>
/// Мета-прогрессия между забегами: учёт уничтоженных баз, пройденных секторов и боссов,
/// а также автоматическое открытие новых корпусов флота (Титан, Призрак, Архонт).
/// </summary>
public static class MetaProgressionService
{
    private const string BasesKey = "Meta_DestroyedBases";
    private const string SectorsKey = "Meta_ClearedSectors";
    private const string BossesKey = "Meta_DefeatedBosses";

    public const int TempestRequiredBases = 2;
    public const int TitanRequiredBases = 3;
    public const int GhostRequiredSectors = 5;
    public const int ArchonRequiredBosses = 1;
    public const int LeviathanRequiredBosses = 2;

    public static int DestroyedBases => PlayerPrefs.GetInt(BasesKey, 0);
    public static int ClearedSectors => PlayerPrefs.GetInt(SectorsKey, 0);
    public static int DefeatedBosses => PlayerPrefs.GetInt(BossesKey, 0);

    public static void RecordEnemyBaseDestroyed()
    {
        PlayerPrefs.SetInt(BasesKey, DestroyedBases + 1);
        PlayerPrefs.Save();
    }

    public static void RecordCombatSectorCleared()
    {
        PlayerPrefs.SetInt(SectorsKey, ClearedSectors + 1);
        PlayerPrefs.Save();
    }

    public static void RecordBossDefeated()
    {
        PlayerPrefs.SetInt(BossesKey, DefeatedBosses + 1);
        PlayerPrefs.Save();
    }

    public static bool IsShipUnlocked(ShipDataSO ship)
    {
        if (ship == null || string.IsNullOrEmpty(ship.displayName)) return true;
        string nm = ship.displayName;
        if (nm.Contains("Шторм")) return DestroyedBases >= TempestRequiredBases;
        if (nm.Contains("Титан")) return DestroyedBases >= TitanRequiredBases;
        if (nm.Contains("Призрак")) return ClearedSectors >= GhostRequiredSectors;
        if (nm.Contains("Архонт")) return DefeatedBosses >= ArchonRequiredBosses;
        if (nm.Contains("Левиафан")) return DefeatedBosses >= LeviathanRequiredBosses;
        return true;
    }

    public static string GetUnlockQuestText(ShipDataSO ship, bool isRu)
    {
        if (ship == null) return string.Empty;
        string nm = ship.displayName;
        if (nm.Contains("Шторм"))
        {
            int cur = Mathf.Min(DestroyedBases, TempestRequiredBases);
            return isRu
                ? $"ЗАКРЫТО\nУдарный эсминец\n\nЗадание: Уничтожьте базы пиратов ({cur}/{TempestRequiredBases})."
                : $"LOCKED\nStrike Destroyer\n\nQuest: Destroy Pirate Bases ({cur}/{TempestRequiredBases}).";
        }
        if (nm.Contains("Левиафан"))
        {
            int cur = Mathf.Min(DefeatedBosses, LeviathanRequiredBosses);
            return isRu
                ? $"ЗАКРЫТО\nФлагманский дредноут\n\nЗадание: Победите боссов сектора ({cur}/{LeviathanRequiredBosses})."
                : $"LOCKED\nFlagship Dreadnought\n\nQuest: Defeat Sector Bosses ({cur}/{LeviathanRequiredBosses}).";
        }
        if (nm.Contains("Титан"))
        {
            int cur = Mathf.Min(DestroyedBases, TitanRequiredBases);
            return isRu
                ? $"ЗАКРЫТО\nТяжёлый дредноут\n\nЗадание: Уничтожьте базы пиратов ({cur}/{TitanRequiredBases})."
                : $"LOCKED\nHeavy Dreadnought\n\nQuest: Destroy Pirate Bases ({cur}/{TitanRequiredBases}).";
        }
        if (nm.Contains("Призрак"))
        {
            int cur = Mathf.Min(ClearedSectors, GhostRequiredSectors);
            return isRu
                ? $"ЗАКРЫТО\nСтелс-перехватчик\n\nЗадание: Пройдите боевые сектора ({cur}/{GhostRequiredSectors})."
                : $"LOCKED\nStealth Interceptor\n\nQuest: Clear Combat Sectors ({cur}/{GhostRequiredSectors}).";
        }
        if (nm.Contains("Архонт"))
        {
            int cur = Mathf.Min(DefeatedBosses, ArchonRequiredBosses);
            return isRu
                ? $"ЗАКРЫТО\nФлагманский авианосец\n\nЗадание: Победите босса сектора ({cur}/{ArchonRequiredBosses})."
                : $"LOCKED\nFlagship Carrier\n\nQuest: Defeat a Sector Boss ({cur}/{ArchonRequiredBosses}).";
        }
        return string.Empty;
    }
}
