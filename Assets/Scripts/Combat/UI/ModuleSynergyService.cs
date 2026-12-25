using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Backpack Hero / Path of Exile inspired module adjacency links & 2-for-1 merge helpers.
/// </summary>
public static class ModuleSynergyService
{
    public struct AdjacencySummary
    {
        public int WeaponReactorLinks;
        public int ShieldArmorLinks;
        public int EngineWeaponLinks;
        public float EnergyCostMultiplier => Mathf.Max(0.55f, 1f - WeaponReactorLinks * 0.12f);
        public float DefenseBonusMultiplier => 1f + ShieldArmorLinks * 0.10f;
        public float FireRateBonusPercent => EngineWeaponLinks * 10f;

        public string BuildSummaryText(bool isRu)
        {
            if (WeaponReactorLinks == 0 && ShieldArmorLinks == 0 && EngineWeaponLinks == 0)
                return string.Empty;
            List<string> parts = new List<string>(3);
            if (WeaponReactorLinks > 0)
                parts.Add(isRu ? $"Связь Реактор↔Оружие: -{WeaponReactorLinks * 12}% эн." : $"Reactor↔Weapon: -{WeaponReactorLinks * 12}% energy");
            if (ShieldArmorLinks > 0)
                parts.Add(isRu ? $"Связь Щит↔Броня: +{ShieldArmorLinks * 10}% защ." : $"Shield↔Armor: +{ShieldArmorLinks * 10}% def");
            if (EngineWeaponLinks > 0)
                parts.Add(isRu ? $"Связь Двиг.↔Оружие: +{EngineWeaponLinks * 10}% скор." : $"Engine↔Weapon: +{EngineWeaponLinks * 10}% ROF");
            return string.Join(" | ", parts);
        }
    }

    public static AdjacencySummary ComputeAdjacency(IReadOnlyList<ModuleDataSO> installedModules, int weaponCount)
    {
        AdjacencySummary s = default;
        if (installedModules == null || installedModules.Count == 0) return s;

        int reactors = 0, shields = 0, armors = 0, engines = 0;
        for (int i = 0; i < installedModules.Count; i++)
        {
            ModuleDataSO m = installedModules[i];
            if (m == null) continue;
            // Multi-slot heavy modules (1x2, 2x1, 2x2) carry stronger synergy weight!
            int weight = m.TotalSlotCount >= 4 ? 2 : 1;
            if (m.capacitorFlatBonus > 0f || m.capacitorRechargeRateBonus > 0f) reactors += weight;
            if (m.shieldFlatBonus > 0f) shields += weight;
            if (m.armorFlatBonus > 0f || m.hullFlatBonus > 0f) armors += weight;
            if (m.speedFlatBonus > 0f || m.accelerationFlatBonus > 0f) engines += weight;
        }

        s.WeaponReactorLinks = Mathf.Min(reactors, Mathf.Max(0, weaponCount));
        s.ShieldArmorLinks = Mathf.Min(shields, armors);
        s.EngineWeaponLinks = Mathf.Min(engines, Mathf.Max(0, weaponCount));
        return s;
    }

    /// <summary>Merge two identical modules inside inventory into one higher-rarity upgraded module (+1 rank).</summary>
    public static bool TryMergeDuplicateModules(List<ModuleDataSO> inventory, out string mergedName)
    {
        mergedName = string.Empty;
        if (inventory == null || inventory.Count < 2) return false;

        int maxRarity = Enum.GetValues(typeof(ModuleRarity)).Length - 1;
        for (int i = 0; i < inventory.Count; i++)
        {
            ModuleDataSO a = inventory[i];
            if (a == null || (int)a.rarity >= maxRarity) continue;
            for (int j = i + 1; j < inventory.Count; j++)
            {
                ModuleDataSO b = inventory[j];
                if (b == null || b.name != a.name || b.rarity != a.rarity) continue;

                ModuleDataSO upgraded = UnityEngine.Object.Instantiate(a);
                upgraded.name = a.name;
                upgraded.rarity = (ModuleRarity)((int)a.rarity + 1);
                upgraded.shieldFlatBonus *= 1.30f;
                upgraded.armorFlatBonus *= 1.30f;
                upgraded.hullFlatBonus *= 1.30f;
                upgraded.capacitorFlatBonus *= 1.30f;
                upgraded.capacitorRechargeRateBonus *= 1.25f;
                upgraded.speedFlatBonus *= 1.22f;
                upgraded.accelerationFlatBonus *= 1.22f;

                inventory.RemoveAt(j);
                inventory[i] = upgraded;
                mergedName = upgraded.name + " [" + upgraded.rarity + "]";
                return true;
            }
        }
        return false;
    }
}
