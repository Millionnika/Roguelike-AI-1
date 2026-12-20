using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Переиспользуемый блок отображения стартового вооружения, модулей, навыка корпуса
/// и дрона-компаньона для главного экрана и ангара выбора корабля.
/// </summary>
internal static class ShipLoadoutSummaryView
{
    public static void PopulateLoadoutChips(
        Transform container,
        ShipDataSO ship,
        Func<string, string> localize,
        Sprite squareSprite,
        int maxSlotsToShow = 10)
    {
        if (container == null)
        {
            return;
        }

        MenuTheme.ClearChildren(container);
        if (ship == null)
        {
            return;
        }

        int weaponSlotTotal = Mathf.Max(ship.weaponSlotCount, ship.startingWeapons != null ? ship.startingWeapons.Count : 0);
        int moduleSlotTotal = Mathf.Max(ship.moduleSlotCount, ship.startingModules != null ? ship.startingModules.Count : 0);
        int created = 0;

        int weaponIndex = 0;
        int moduleIndex = 0;
        bool nextIsWeapon = true;
        while (created < maxSlotsToShow && (weaponIndex < weaponSlotTotal || moduleIndex < moduleSlotTotal))
        {
            bool showWeapon = weaponIndex < weaponSlotTotal &&
                (moduleIndex >= moduleSlotTotal || nextIsWeapon);
            if (showWeapon)
            {
                int index = weaponIndex++;
                WeaponDataSO weapon = ship.startingWeapons != null && index < ship.startingWeapons.Count ? ship.startingWeapons[index] : null;
                string title = weapon != null ? FormatWeaponTitle(weapon) : Localize(localize, "slot_empty");
                Color outline = weapon != null ? GetRarityColor(weapon.rarity) : MenuTheme.StatsFrameOutline;
                CreateChip(container, "WeaponChip_" + index, weapon != null ? weapon.icon : null,
                    Localize(localize, "loadout_weapons"), title, weapon != null, outline,
                    MenuTheme.AccentFrameOutline, squareSprite);
            }
            else
            {
                int index = moduleIndex++;
                ModuleDataSO module = ship.startingModules != null && index < ship.startingModules.Count ? ship.startingModules[index] : null;
                string title = module != null ? FormatModuleTitle(module) : Localize(localize, "slot_empty");
                Color outline = module != null ? GetRarityColor(module.rarity) : MenuTheme.StatsFrameOutline;
                CreateChip(container, "ModuleChip_" + index, module != null ? module.icon : null,
                    Localize(localize, "loadout_modules"), title, module != null, outline,
                    MenuTheme.PrimaryFrameOutline, squareSprite);
            }
            nextIsWeapon = !showWeapon;
            created++;
        }
    }

    public static string BuildCompactLoadoutLine(ShipDataSO ship, Func<string, string> localize)
    {
        if (ship == null)
        {
            return string.Empty;
        }

        int weaponsTotal = Mathf.Max(0, ship.weaponSlotCount);
        int weaponsFilled = CountNonNull(ship.startingWeapons);
        int modulesTotal = Mathf.Max(0, ship.moduleSlotCount);
        int modulesFilled = CountNonNull(ship.startingModules);

        string ability = GetAbilityLabel(ship, localize);
        string drone = ship.companionDroneEnabled
            ? (ship.startingDroneCount + "/" + Mathf.Max(ship.startingDroneCount, ship.maxDroneSlots) + (ship.spawnSupportCorvette ? " + КОРВЕТ" : string.Empty))
            : Localize(localize, "drone_none");

        return Localize(localize, "loadout_weapons") + ": " + weaponsFilled + "/" + weaponsTotal +
               "   " + Localize(localize, "loadout_modules") + ": " + modulesFilled + "/" + modulesTotal +
               "\n" + Localize(localize, "loadout_ability") + ": " + ability +
               "   " + Localize(localize, "loadout_drone") + ": " + drone;
    }

    public static string GetAbilityLabel(ShipDataSO ship, Func<string, string> localize)
    {
        if (ship == null)
        {
            return Localize(localize, "ability_none");
        }

        switch (ship.shipAbility)
        {
            case ShipAbilityType.TeleportBehindTarget:
                return Localize(localize, "ability_teleport");
            case ShipAbilityType.RepairAura:
                return Localize(localize, "ability_repair_aura");
            default:
                return Localize(localize, "ability_none");
        }
    }

    public static int CountNonNull<T>(IReadOnlyList<T> items) where T : UnityEngine.Object
    {
        if (items == null)
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null)
            {
                count++;
            }
        }
        return count;
    }

    private static void CreateChip(
        Transform parent,
        string name,
        Sprite iconSprite,
        string tagText,
        string itemTitle,
        bool filled,
        Color outlineColor,
        Color tagColor,
        Sprite squareSprite)
    {
        Image bg = MenuTheme.CreateImage(
            name,
            parent,
            filled ? MenuTheme.ChipBg : MenuTheme.EmptyChipBg,
            squareSprite);
        bg.raycastTarget = false;
        MenuTheme.EnsureOutline(bg.gameObject, filled ? outlineColor : new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.35f), 1.2f);

        Image iconBox = MenuTheme.CreateImage("IconBg", bg.transform, new Color(0.02f, 0.04f, 0.07f, 0.85f), squareSprite);
        iconBox.raycastTarget = false;
        MenuTheme.SetAnchoredRect(iconBox.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, -15f), new Vector2(36f, 15f));

        Image icon = MenuTheme.CreateImage("Icon", iconBox.transform, Color.white, null);
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        MenuTheme.SetAnchoredRect(icon.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
        icon.sprite = iconSprite;
        icon.enabled = filled && iconSprite != null;

        TMP_Text tag = MenuTheme.CreateText("Tag", bg.transform, tagText, 10, FontStyles.Bold, filled ? tagColor : MenuTheme.MutedTextColor);
        tag.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(tag.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(42f, -3f), new Vector2(-6f, -17f));

        TMP_Text title = MenuTheme.CreateText("Title", bg.transform, itemTitle, 12, filled ? FontStyles.Bold : FontStyles.Normal, filled ? MenuTheme.TitleColor : MenuTheme.MutedTextColor);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.overflowMode = TextOverflowModes.Ellipsis;
        MenuTheme.SetAnchoredRect(title.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(42f, 2f), new Vector2(-6f, -16f));
    }

    private static string FormatWeaponTitle(WeaponDataSO weapon)
    {
        if (weapon == null)
        {
            return string.Empty;
        }

        string raw = weapon.name.Replace("_WeaponData", string.Empty).Replace("_Green", string.Empty).Replace("_", " ");
        return raw + " (" + Mathf.RoundToInt(weapon.damage) + ")";
    }

    private static string FormatModuleTitle(ModuleDataSO module)
    {
        if (module == null)
        {
            return string.Empty;
        }

        return !string.IsNullOrWhiteSpace(module.displayName) ? module.displayName : module.name;
    }

    private static Color GetRarityColor(ModuleRarity rarity)
    {
        switch (rarity)
        {
            case ModuleRarity.Uncommon: return new Color(0.32f, 0.95f, 0.48f, 1f);
            case ModuleRarity.Rare: return new Color(0.28f, 0.62f, 1f, 1f);
            case ModuleRarity.Epic: return new Color(0.72f, 0.36f, 1f, 1f);
            case ModuleRarity.Prototype: return new Color(1f, 0.78f, 0.18f, 1f);
            default: return MenuTheme.PrimaryFrameOutline;
        }
    }

    private static string Localize(Func<string, string> localize, string key)
    {
        return localize != null ? localize(key) : key;
    }

}
