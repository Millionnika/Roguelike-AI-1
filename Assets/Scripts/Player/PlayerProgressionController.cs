using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerProgressionController : MonoBehaviour
{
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

    [SerializeField, Min(0f)] private float damageBonusBase = 0.12f;
    [SerializeField, Min(0f)] private float damageBonusPerLevel = 0.01f;
    [SerializeField, Min(1f)] private float shieldPerkMultiplierBase = 1.18f;
    [SerializeField, Min(0f)] private float shieldPerkMultiplierPerLevel = 0.004f;
    [SerializeField, Min(1f)] private float armorPerkMultiplierBase = 1.16f;
    [SerializeField, Min(0f)] private float armorPerkMultiplierPerLevel = 0.004f;
    [SerializeField, Min(1f)] private float hullPerkMultiplierBase = 1.14f;
    [SerializeField, Min(0f)] private float hullPerkMultiplierPerLevel = 0.003f;
    [SerializeField, Min(1f)] private float capacitorPerkMultiplierBase = 1.15f;
    [SerializeField, Min(0f)] private float capacitorPerkMultiplierPerLevel = 0.004f;
    [SerializeField, Min(0f)] private float speedBonusBase = 0.5f;
    [SerializeField, Min(0f)] private float speedBonusPerLevel = 0.04f;
    [SerializeField, Min(0f)] private float repairBonusBase = 0.2f;
    [SerializeField, Min(0f)] private float repairBonusPerLevel = 0.015f;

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
        player.Shield = player.MaxShield;
        player.Armor = player.MaxArmor;
        player.Hull = player.MaxHull;

        levelUpPending = true;
        activePerks.Clear();

        activePerks.Add(CreateDamagePerk(player.Level));
        activePerks.Add(CreateDefensePerk(player.Level));
        activePerks.Add(CreateUtilityPerk(player.Level));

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

    private PerkChoice CreateDamagePerk(int level)
    {
        float value = damageBonusBase + Mathf.Max(0, level - 1) * damageBonusPerLevel;
        return new PerkChoice
        {
            Label = Localize("perk_damage"),
            Apply = () => player.DamageMultiplier += value
        };
    }

    private PerkChoice CreateDefensePerk(int level)
    {
        int choice = UnityEngine.Random.Range(0, 3);
        float levelIndex = Mathf.Max(0, level - 1);

        switch (choice)
        {
            case 0:
            {
                float multiplier = shieldPerkMultiplierBase + levelIndex * shieldPerkMultiplierPerLevel;
                return new PerkChoice
                {
                    Label = Localize("perk_shield"),
                    Apply = () =>
                    {
                        player.MaxShield = Mathf.Round(player.MaxShield * multiplier);
                        player.Shield = player.MaxShield;
                    }
                };
            }
            case 1:
            {
                float multiplier = armorPerkMultiplierBase + levelIndex * armorPerkMultiplierPerLevel;
                return new PerkChoice
                {
                    Label = Localize("perk_armor"),
                    Apply = () =>
                    {
                        player.MaxArmor = Mathf.Round(player.MaxArmor * multiplier);
                        player.Armor = player.MaxArmor;
                    }
                };
            }
            default:
            {
                float multiplier = hullPerkMultiplierBase + levelIndex * hullPerkMultiplierPerLevel;
                return new PerkChoice
                {
                    Label = Localize("perk_hull"),
                    Apply = () =>
                    {
                        player.MaxHull = Mathf.Round(player.MaxHull * multiplier);
                        player.Hull = player.MaxHull;
                    }
                };
            }
        }
    }

    private PerkChoice CreateUtilityPerk(int level)
    {
        int choice = UnityEngine.Random.Range(0, 3);
        float levelIndex = Mathf.Max(0, level - 1);

        switch (choice)
        {
            case 0:
            {
                float multiplier = capacitorPerkMultiplierBase + levelIndex * capacitorPerkMultiplierPerLevel;
                return new PerkChoice
                {
                    Label = Localize("perk_capacitor"),
                    Apply = () =>
                    {
                        player.MaxCapacitor = Mathf.Round(player.MaxCapacitor * multiplier);
                        player.Capacitor = player.MaxCapacitor;
                    }
                };
            }
            case 1:
            {
                float bonus = speedBonusBase + levelIndex * speedBonusPerLevel;
                return new PerkChoice
                {
                    Label = Localize("perk_speed"),
                    Apply = () => player.Speed += bonus
                };
            }
            default:
            {
                float bonus = repairBonusBase + levelIndex * repairBonusPerLevel;
                return new PerkChoice
                {
                    Label = Localize("perk_repair"),
                    Apply = () => player.RepairMultiplier += bonus
                };
            }
        }
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }
}
