using System;
using UnityEngine;

/// <summary>
/// Manages per-ship selectable active skill overrides (key 6) and unified skill catalog metadata.
/// </summary>
public static class ShipSkillLoadoutService
{
    private const string PrefPrefix = "space_ship_skill_";

    public static readonly ShipAbilityType[] SelectableSkills =
    {
        ShipAbilityType.RepairAura,
        ShipAbilityType.TeleportBehindTarget,
        ShipAbilityType.EmpPulse,
        ShipAbilityType.StasisField,
        ShipAbilityType.HeavyRam
    };

    public static ShipAbilityType GetSelectedSkill(ShipDataSO ship)
    {
        if (ship == null)
        {
            return ShipAbilityType.RepairAura;
        }

        string key = PrefPrefix + NormalizeShipKey(ship);
        if (PlayerPrefs.HasKey(key))
        {
            int raw = PlayerPrefs.GetInt(key, (int)ship.shipAbility);
            if (IsSelectableSkill((ShipAbilityType)raw))
            {
                return (ShipAbilityType)raw;
            }
        }

        return IsSelectableSkill(ship.shipAbility) ? ship.shipAbility : ShipAbilityType.RepairAura;
    }

    public static void SetSelectedSkill(ShipDataSO ship, ShipAbilityType ability)
    {
        if (ship == null || !IsSelectableSkill(ability))
        {
            return;
        }

        string key = PrefPrefix + NormalizeShipKey(ship);
        PlayerPrefs.SetInt(key, (int)ability);
        PlayerPrefs.Save();
    }

    private static string NormalizeShipKey(ShipDataSO ship)
    {
        if (ship == null || string.IsNullOrWhiteSpace(ship.name)) return "default";
        string n = ship.name.Replace("(Clone)", string.Empty).Trim();
        return string.IsNullOrEmpty(n) ? "default" : n;
    }

    public static bool IsSelectableSkill(ShipAbilityType ability)
    {
        for (int i = 0; i < SelectableSkills.Length; i++)
        {
            if (SelectableSkills[i] == ability)
            {
                return true;
            }
        }

        return false;
    }

    public static void ResolveSkillStats(
        ShipDataSO ship,
        out ShipAbilityType resolvedAbility,
        out string displayName,
        out float cooldown,
        out float capacitorCost)
    {
        resolvedAbility = GetSelectedSkill(ship);
        bool isRu = GameSettingsService.IsRussian;
        bool usingNative = ship != null && ship.shipAbility == resolvedAbility;

        if (usingNative)
        {
            displayName = !string.IsNullOrWhiteSpace(ship.shipAbilityDisplayName)
                ? ship.shipAbilityDisplayName
                : GetSkillDisplayName(resolvedAbility, isRu);
            cooldown = Mathf.Max(1f, ship.shipAbilityCooldown);
            capacitorCost = Mathf.Max(0f, ship.shipAbilityCapacitorCost);
            return;
        }

        displayName = GetSkillDisplayName(resolvedAbility, isRu);
        GetDefaultCooldownAndCost(resolvedAbility, out cooldown, out capacitorCost);
    }

    public static void GetDefaultCooldownAndCost(ShipAbilityType ability, out float cooldown, out float capacitorCost)
    {
        switch (ability)
        {
            case ShipAbilityType.TeleportBehindTarget:
                cooldown = 6.5f;
                capacitorCost = 85f;
                break;
            case ShipAbilityType.EmpPulse:
                cooldown = 9.0f;
                capacitorCost = 95f;
                break;
            case ShipAbilityType.StasisField:
                cooldown = 6.5f;
                capacitorCost = 72f;
                break;
            case ShipAbilityType.HeavyRam:
                cooldown = 8.5f;
                capacitorCost = 105f;
                break;
            case ShipAbilityType.RepairAura:
            default:
                cooldown = 7.5f;
                capacitorCost = 48f;
                break;
        }
    }

    public static string GetSkillShortName(ShipAbilityType ability, bool isRu)
    {
        switch (ability)
        {
            case ShipAbilityType.RepairAura: return isRu ? "Рем.аура" : "Repair";
            case ShipAbilityType.TeleportBehindTarget: return isRu ? "Телепорт" : "Teleport";
            case ShipAbilityType.EmpPulse: return isRu ? "ЭМИ" : "EMP";
            case ShipAbilityType.StasisField: return isRu ? "Стазис" : "Stasis";
            case ShipAbilityType.HeavyRam: return isRu ? "Таран" : "Ram";
            default: return isRu ? "Навык" : "Skill";
        }
    }

    public static string GetSkillDisplayName(ShipAbilityType ability, bool isRu)
    {
        switch (ability)
        {
            case ShipAbilityType.RepairAura: return isRu ? "Рем. аура" : "Repair Aura";
            case ShipAbilityType.TeleportBehindTarget: return isRu ? "Телепорт за цель" : "Teleport Behind Target";
            case ShipAbilityType.EmpPulse: return isRu ? "ЭМИ-импульс" : "EMP Pulse";
            case ShipAbilityType.StasisField: return isRu ? "Стазис-поле" : "Stasis Field";
            case ShipAbilityType.HeavyRam: return isRu ? "Форсаж-таран" : "Boost Ram";
            default: return isRu ? "Навык" : "Skill";
        }
    }

    public static string GetSkillDescription(ShipAbilityType ability, bool isRu)
    {
        switch (ability)
        {
            case ShipAbilityType.RepairAura:
                return isRu
                    ? "Аура восстановления щита, брони, корпуса и заряда."
                    : "Periodic aura restoring shield, armor, hull and capacitor.";
            case ShipAbilityType.TeleportBehindTarget:
                return isRu
                    ? "Мгновенный прыжок за спину цели для фланговой атаки."
                    : "Instant warp behind your current target for flank strikes.";
            case ShipAbilityType.EmpPulse:
                return isRu
                    ? "Импульс вокруг: оглушение врагов и мощный урон по щитам."
                    : "Shockwave pulse stunning nearby enemies and draining shields.";
            case ShipAbilityType.StasisField:
                return isRu
                    ? "Гравитационное поле: сильно замедляет врагов и наносит урон."
                    : "Gravity stasis zone heavily slowing enemies and dealing damage.";
            case ShipAbilityType.HeavyRam:
                return isRu
                    ? "Рывок на форсаже, таран с отбрасыванием и оглушением врагов."
                    : "Afterburner lunge slamming enemies back and stunning them.";
            default:
                return string.Empty;
        }
    }
}
