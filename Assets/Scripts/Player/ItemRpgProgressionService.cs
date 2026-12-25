using SpaceFrontier.Player;
using UnityEngine;

/// <summary>
/// Persistent RPG mastery progression saved in PlayerPrefs across ALL future runs.
/// Playing and clearing sectors permanently levels up each ship hull's gear rank (+4% dmg/def per rank, max rank 10).
/// </summary>
public static class ItemRpgProgressionService
{
    private const int MaxRank = 10;
    private const int XpPerRank = 120;

    public static int GetRank(ShipDataSO ship)
    {
        if (ship == null) return 1;
        int xp = PlayerPrefs.GetInt(Key(ship), 0);
        return Mathf.Clamp(1 + xp / XpPerRank, 1, MaxRank);
    }

    public static int GetXp(ShipDataSO ship)
    {
        return ship == null ? 0 : PlayerPrefs.GetInt(Key(ship), 0);
    }

    public static float GetStatMultiplier(ShipDataSO ship)
    {
        return 1f + (GetRank(ship) - 1) * 0.04f;
    }

    public static bool AddShipXp(ShipDataSO ship, int amount, out int newRank)
    {
        newRank = 1;
        if (ship == null || amount <= 0) return false;
        int prevRank = GetRank(ship);
        int nextXp = PlayerPrefs.GetInt(Key(ship), 0) + amount;
        PlayerPrefs.SetInt(Key(ship), nextXp);
        PlayerPrefs.Save();
        newRank = GetRank(ship);
        return newRank > prevRank;
    }

    public static void ApplyToPlayer(PlayerShip player, ShipDataSO ship)
    {
        if (player == null || ship == null) return;
        float mul = GetStatMultiplier(ship);
        if (mul <= 1.001f) return;
        player.DamageMultiplier *= mul;
        player.MaxShield = Mathf.Round(player.MaxShield * mul);
        player.Shield = player.MaxShield;
        player.MaxArmor = Mathf.Round(player.MaxArmor * mul);
        player.Armor = player.MaxArmor;
        player.MaxHull = Mathf.Round(player.MaxHull * mul);
        player.Hull = player.MaxHull;
    }

    public static string GetSummaryText(ShipDataSO ship, bool isRu)
    {
        if (ship == null) return string.Empty;
        int rank = GetRank(ship);
        int pct = Mathf.RoundToInt((GetStatMultiplier(ship) - 1f) * 100f);
        return isRu
            ? $"Ранг экипировки: Ур.{rank}/{MaxRank} (+{pct}% навсегда)"
            : $"Gear Rank: Lv.{rank}/{MaxRank} (+{pct}% permanent)";
    }

    private static string Key(ShipDataSO ship) => "rpg_ship_xp_" + (ship.name ?? "default");
}
