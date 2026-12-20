using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerProgressionController : MonoBehaviour
{
    private const int LevelUpChoiceCount = 4;
    private const float FlatDamageBonus = 10f;
    private const float FlatDurabilityBonus = 250f;
    private const float FlatCapacitorBonus = 250f;
    private const float ShieldRegenBonus = 8f;
    private const float ArmorRegenBonus = 6f;
    private const float HullRegenBonus = 3f;
    private const float CapacitorRegenBonus = 0.25f;
    private const float WeaponRangeBonus = 4f;
    private const float PickupRangeBonus = 5f;
    private const float MissileExplosionRadiusBonus = 1.2f;
    private const float SpeedBonus = 1f;

    [Header("Прогресс игрока")]
    [Tooltip("Если включено, сейчас ожидается выбор улучшения и gameplay должен быть поставлен на паузу.")]
    [SerializeField] private bool levelUpPending;

    [Header("Кривая прогресса")]
    [SerializeField, Min(50f)] private int baseExperienceToNext = 100;
    [SerializeField, Range(1.05f, 1.5f)] private float experienceGrowthFactor = 1.22f;
    [SerializeField, Min(0f)] private float experienceLevelBonus = 12f;

    [SerializeField, Min(0f)] private float shieldGrowthFlat = 20f;
    [SerializeField, Min(0f)] private float shieldGrowthPercent = 0.08f;
    [SerializeField, Min(0f)] private float armorGrowthFlat = 16f;
    [SerializeField, Min(0f)] private float armorGrowthPercent = 0.06f;
    [SerializeField, Min(0f)] private float hullGrowthFlat = 12f;
    [SerializeField, Min(0f)] private float hullGrowthPercent = 0.05f;

    private readonly List<PerkChoice> activePerks = new List<PerkChoice>();

    private PlayerShip player;
    private PerkSelectionPresenter perkSelectionPresenter;
    private Func<string, string> localize;
    private Action<string, string> logMessage;

    public bool LevelUpPending => levelUpPending;

    public void Initialize(
        PerkSelectionPresenter presenter,
        Func<string, string> localizeCallback,
        Action<string, string> logMessageCallback)
    {
        perkSelectionPresenter = presenter;
        localize = localizeCallback;
        logMessage = logMessageCallback;

        if (perkSelectionPresenter != null)
        {
            perkSelectionPresenter.OnPerkSelected = ApplyPerk;
        }
    }

    public void SetPlayer(PlayerShip newPlayer)
    {
        player = newPlayer;
    }

    public void HandleLevelUpRequested()
    {
        BeginLevelUp();
    }

    public void AddExternalExperience(int amount)
    {
        if (player == null || amount <= 0)
        {
            return;
        }

        player.AddExperience(amount);
        while (player.Experience >= player.ExperienceToNext && player.ExperienceToNext > 0)
        {
            BeginLevelUp();
            if (levelUpPending)
            {
                break;
            }
        }
    }

    public void TickPerkSelectionInput()
    {
        perkSelectionPresenter?.TickInput();
    }

    public void ResetRunState()
    {
        levelUpPending = false;
        activePerks.Clear();
        perkSelectionPresenter?.Hide();
    }

    private void BeginLevelUp()
    {
        if (player == null)
        {
            return;
        }

        player.Level++;
        int experienceSpent = Mathf.Max(0, player.ExperienceToNext);
        player.Experience = Mathf.Max(0, player.Experience - experienceSpent);
        player.ExperienceToNext = CalculateExperienceToNext(player.Level);

        ApplyCoreGrowth(player.Level);
        player.Hull = player.MaxHull;

        levelUpPending = true;
        activePerks.Clear();
        AddRandomLevelUpChoices();

        perkSelectionPresenter?.Show(activePerks);
        logMessage?.Invoke(Localize("log_levelup"), "warning");
    }

    private void ApplyPerk(int index)
    {
        if (index < 0 || index >= activePerks.Count)
        {
            return;
        }

        activePerks[index].Apply?.Invoke();
        levelUpPending = false;
        perkSelectionPresenter?.Hide();
        logMessage?.Invoke(Localize("log_perk_selected") + activePerks[index].Label, "warning");
        activePerks.Clear();
    }

    private int CalculateExperienceToNext(int level)
    {
        int levelIndex = Mathf.Max(1, level);
        float scaled = baseExperienceToNext * Mathf.Pow(experienceGrowthFactor, levelIndex - 1);
        float total = scaled + (levelIndex - 1) * experienceLevelBonus;
        return Mathf.Max(baseExperienceToNext, Mathf.RoundToInt(total));
    }

    private void ApplyCoreGrowth(int level)
    {
        float levelIndex = Mathf.Max(1f, level);
        float shieldGain = shieldGrowthFlat + player.MaxShield * shieldGrowthPercent + (levelIndex - 1f) * 2.5f;
        float armorGain = armorGrowthFlat + player.MaxArmor * armorGrowthPercent + (levelIndex - 1f) * 2f;
        float hullGain = hullGrowthFlat + player.MaxHull * hullGrowthPercent + (levelIndex - 1f) * 1.5f;

        player.MaxShield = Mathf.Round(player.MaxShield + shieldGain);
        player.MaxArmor = Mathf.Round(player.MaxArmor + armorGain);
        player.MaxHull = Mathf.Round(player.MaxHull + hullGain);
    }

    private void AddRandomLevelUpChoices()
    {
        List<PerkChoice> pool = new List<PerkChoice>
        {
            CreateFlatDamagePerk(),
            CreateShieldPerk(),
            CreateArmorPerk(),
            CreateHullPerk(),
            CreateCapacitorPerk(),
            CreateShieldRegenPerk(),
            CreateArmorRegenPerk(),
            CreateHullRegenPerk(),
            CreateCapacitorRegenPerk(),
            CreateWeaponRangePerk(),
            CreatePickupRangePerk(),
            CreateMissileExplosionPerk(),
            CreateSpeedPerk()
        };

        if (player.ExtraProjectileCount <= 0)
        {
            pool.Add(CreateDoubleShotPerk());
        }

        while (activePerks.Count < LevelUpChoiceCount && pool.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            activePerks.Add(pool[index]);
            pool.RemoveAt(index);
        }
    }

    private PerkChoice CreateFlatDamagePerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_flat_damage"),
            Description = Localize("perk_flat_damage_desc"),
            Category = PerkCategory.Offense,
            Apply = () => player.BonusWeaponDamage += FlatDamageBonus
        };
    }

    private PerkChoice CreateShieldPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_flat_shield"),
            Description = Localize("perk_flat_shield_desc"),
            Category = PerkCategory.Defense,
            Apply = () =>
            {
                player.MaxShield += FlatDurabilityBonus;
                player.Shield = Mathf.Min(player.MaxShield, player.Shield + FlatDurabilityBonus);
            }
        };
    }

    private PerkChoice CreateArmorPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_flat_armor"),
            Description = Localize("perk_flat_armor_desc"),
            Category = PerkCategory.Defense,
            Apply = () =>
            {
                player.MaxArmor += FlatDurabilityBonus;
                player.Armor = Mathf.Min(player.MaxArmor, player.Armor + FlatDurabilityBonus);
            }
        };
    }

    private PerkChoice CreateHullPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_flat_hull"),
            Description = Localize("perk_flat_hull_desc"),
            Category = PerkCategory.Defense,
            Apply = () =>
            {
                player.MaxHull += FlatDurabilityBonus;
                player.Hull = Mathf.Min(player.MaxHull, player.Hull + FlatDurabilityBonus);
            }
        };
    }

    private PerkChoice CreateCapacitorPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_flat_capacitor"),
            Description = Localize("perk_flat_capacitor_desc"),
            Category = PerkCategory.Reactor,
            Apply = () =>
            {
                player.MaxCapacitor += FlatCapacitorBonus;
                player.Capacitor = Mathf.Min(player.MaxCapacitor, player.Capacitor + FlatCapacitorBonus);
            }
        };
    }

    private PerkChoice CreateShieldRegenPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_regen_shield"),
            Description = Localize("perk_regen_shield_desc"),
            Category = PerkCategory.Defense,
            Apply = () => player.ShieldRegenPerSecond += ShieldRegenBonus
        };
    }

    private PerkChoice CreateArmorRegenPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_regen_armor"),
            Description = Localize("perk_regen_armor_desc"),
            Category = PerkCategory.Defense,
            Apply = () => player.ArmorRegenPerSecond += ArmorRegenBonus
        };
    }

    private PerkChoice CreateHullRegenPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_regen_hull"),
            Description = Localize("perk_regen_hull_desc"),
            Category = PerkCategory.Defense,
            Apply = () => player.HullRegenPerSecond += HullRegenBonus
        };
    }

    private PerkChoice CreateCapacitorRegenPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_regen_capacitor"),
            Description = Localize("perk_regen_capacitor_desc"),
            Category = PerkCategory.Reactor,
            Apply = () => player.CapacitorRechargeRate += CapacitorRegenBonus
        };
    }

    private PerkChoice CreateWeaponRangePerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_weapon_range"),
            Description = Localize("perk_weapon_range_desc"),
            Category = PerkCategory.Offense,
            Apply = () => player.BonusWeaponRange += WeaponRangeBonus
        };
    }

    private PerkChoice CreatePickupRangePerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_pickup_range"),
            Description = Localize("perk_pickup_range_desc"),
            Category = PerkCategory.Systems,
            Apply = () => player.BonusPickupRange += PickupRangeBonus
        };
    }

    private PerkChoice CreateDoubleShotPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_double_shot"),
            Description = Localize("perk_double_shot_desc"),
            Category = PerkCategory.Offense,
            Apply = () => player.ExtraProjectileCount = Mathf.Max(player.ExtraProjectileCount, 1)
        };
    }

    private PerkChoice CreateMissileExplosionPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_missile_explosion"),
            Description = Localize("perk_missile_explosion_desc"),
            Category = PerkCategory.Offense,
            Apply = () => player.BonusMissileExplosionRadius += MissileExplosionRadiusBonus
        };
    }

    private PerkChoice CreateSpeedPerk()
    {
        return new PerkChoice
        {
            Label = Localize("perk_flat_speed"),
            Description = Localize("perk_flat_speed_desc"),
            Category = PerkCategory.Systems,
            Apply = () => player.Speed += SpeedBonus
        };
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }
}
