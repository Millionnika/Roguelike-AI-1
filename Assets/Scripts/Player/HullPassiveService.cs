using SpaceFrontier.Player;

/// <summary>
/// Phase 4 fleet identity (Brotato / Hades style): every ship hull grants a distinct passive trait!
/// </summary>
public static class HullPassiveService
{
    public static void ApplyHullPassive(PlayerShip player, ShipDataSO ship)
    {
        if (player == null || player.Stats == null || ship == null) return;
        string n = ship.name ?? string.Empty;

        if (n.Contains("Ghost"))
        {
            player.Stats.BonusCritChance = UnityEngine.Mathf.Clamp(player.Stats.BonusCritChance + 0.18f, 0f, 0.75f);
        }
        else if (n.Contains("Summoner") || n.Contains("Valkyrie"))
        {
            player.Stats.BonusSkillCooldownReduction = UnityEngine.Mathf.Clamp(player.Stats.BonusSkillCooldownReduction + 0.15f, 0f, 0.6f);
        }
        else if (n.Contains("Archon"))
        {
            player.Stats.BonusSkillRadiusMultiplier += 0.22f;
        }
        else if (n.Contains("Titan"))
        {
            player.Stats.BonusSkillPowerMultiplier += 0.30f;
            player.MaxArmor = UnityEngine.Mathf.Round(player.MaxArmor * 1.18f);
            player.Armor = player.MaxArmor;
        }
        else if (n.Contains("Centurion"))
        {
            player.Stats.BonusAttackSpeedPercent += 18f;
        }
        else if (n.Contains("Aegis"))
        {
            player.MaxShield = UnityEngine.Mathf.Round(player.MaxShield * 1.25f);
            player.Shield = player.MaxShield;
        }
        else if (n.Contains("AeXia"))
        {
            player.SpeedMultiplier *= 1.16f;
        }
        else if (n.Contains("Tempest"))
        {
            player.DamageMultiplier *= 1.15f;
        }
        else if (n.Contains("Leviathan"))
        {
            player.MaxHull = UnityEngine.Mathf.Round(player.MaxHull * 1.25f);
            player.Hull = player.MaxHull;
            player.MaxArmor = UnityEngine.Mathf.Round(player.MaxArmor * 1.20f);
            player.Armor = player.MaxArmor;
        }
    }

    public static string GetPassiveSummary(ShipDataSO ship, bool isRu)
    {
        if (ship == null) return string.Empty;
        string n = ship.name ?? string.Empty;
        if (n.Contains("Ghost")) return isRu ? "Пассивка: +18% шанс крита" : "Passive: +18% crit chance";
        if (n.Contains("Summoner") || n.Contains("Valkyrie")) return isRu ? "Пассивка: -15% КД навыков" : "Passive: -15% skill CD";
        if (n.Contains("Archon")) return isRu ? "Пассивка: +22% радиус навыков" : "Passive: +22% skill radius";
        if (n.Contains("Titan")) return isRu ? "Пассивка: +30% мощь навыков, +18% броня" : "Passive: +30% skill power, +18% armor";
        if (n.Contains("Centurion")) return isRu ? "Пассивка: +18% скорострельность" : "Passive: +18% fire rate";
        if (n.Contains("Aegis")) return isRu ? "Пассивка: +25% макс. щит" : "Passive: +25% max shield";
        if (n.Contains("AeXia")) return isRu ? "Пассивка: +16% скорость полёта" : "Passive: +16% speed";
        if (n.Contains("Tempest")) return isRu ? "Пассивка: +15% урон" : "Passive: +15% damage";
        if (n.Contains("Leviathan")) return isRu ? "Пассивка: +25% корпус, +20% броня" : "Passive: +25% hull, +20% armor";
        return string.Empty;
    }
}
