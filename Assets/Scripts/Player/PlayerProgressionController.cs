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
    private const float ArmorRegenBonus = 10f;
    private const float HullRegenBonus = 3f;
    private const float CapacitorRegenBonus = 0.25f;
    private const float WeaponRangeBonus = 0.12f;
    private const float PickupRangeBonus = 5f;
    private const float MissileExplosionRadiusBonus = 1.2f;
    private const float SpeedBonus = 1f;

    [Header("Прогресс игрока")]
    [Tooltip("Если включено, сейчас ожидается выбор улучшения и gameplay должен быть поставлен на паузу.")]
    [SerializeField] private bool levelUpPending;

    [Header("Кривая прогресса")]
    [SerializeField, Min(30f)] private int baseExperienceToNext = 120;
    [SerializeField, Range(1.05f, 1.5f)] private float experienceGrowthFactor = 1.24f;
    [SerializeField, Min(0f)] private float experienceLevelBonus = 40f;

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

        // Scale external XP rewards (bases/events) smoothly against current player power & level
        float levelDamp = 1f / (1f + Mathf.Max(0, player.Level - 1) * 0.12f);
        float powerRatio = 350f / Mathf.Max(180f, (player.MaxShield + player.MaxArmor + player.MaxHull) * 0.045f + 220f);
        int adjustedAmount = Mathf.Max(8, Mathf.RoundToInt(amount * 0.45f * levelDamp * Mathf.Clamp(powerRatio, 0.45f, 1.35f)));

        player.AddExperience(adjustedAmount);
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
        CombatJuiceAudio.PlayLevelUp();
        if (player.Transform != null)
        {
            FloatingTextService.Spawn(player.Transform.position + Vector3.up * 1.2f, "LEVEL UP!", new Color(1f, 0.88f, 0.24f, 1f), 1.65f);
        }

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
        int baseXp = GameSettingsService.ArcaneSurvivalMode ? 80 : Mathf.Max(110, baseExperienceToNext);
        float growth = GameSettingsService.ArcaneSurvivalMode ? 1.20f : Mathf.Max(1.22f, experienceGrowthFactor);
        float bonus = GameSettingsService.ArcaneSurvivalMode ? 26f : Mathf.Max(36f, experienceLevelBonus);
        float scaled = baseXp * Mathf.Pow(growth, levelIndex - 1);
        float total = scaled + (levelIndex - 1) * bonus;
        return Mathf.Max(baseXp, Mathf.RoundToInt(total));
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
            CreateSpeedPerk(),
            CreateBonusDronePerk(),
            CreateSpellOverloadPerk(),
            CreateSkillCooldownPerk(),
            CreateSkillPowerPerk(),
            CreateSkillRadiusPerk(),
            CreateCritSynergyPerk(),
            CreateStasisSynergyPerk(),
            CreateGlassCannonPerk(),
            CreateOverclockReactorPerk(),
            CreateJuggernautTradeoffPerk()
        };

        if (HasMissileWeapon())
        {
            pool.Add(CreateMissileExplosionPerk());
        }

        if (player.ExtraProjectileCount <= 0)
        {
            pool.Add(CreateDoubleShotPerk());
        }

        pool.Add(CreatePiercePerk());
        pool.Add(CreateRicochetPerk());
        pool.Add(CreateChainTargetsPerk());
        pool.Add(CreateAttackSpeedPerk());

        List<PerkChoice> spellPool = BuildSpellDraftChoices();
        if (GameSettingsService.ArcaneSurvivalMode && spellPool.Count > 0)
        {
            int spellSlots = Mathf.Min(2, spellPool.Count);
            for (int s = 0; s < spellSlots; s++)
            {
                int idx = UnityEngine.Random.Range(0, spellPool.Count);
                activePerks.Add(spellPool[idx]);
                spellPool.RemoveAt(idx);
            }
        }
        else if (spellPool.Count > 0)
        {
            pool.AddRange(spellPool);
        }

        while (activePerks.Count < LevelUpChoiceCount && pool.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            activePerks.Add(pool[index]);
            pool.RemoveAt(index);
        }
    }

    private List<PerkChoice> BuildSpellDraftChoices()
    {
        List<PerkChoice> list = new List<PerkChoice>();
        CombatSpellAndVfxController spells = FindAnyObjectByType<CombatSpellAndVfxController>();
        if (spells == null) return list;

        bool isRu = GameSettingsService.IsRussian;
        for (int i = 0; i < 5; i++)
        {
            CombatSpellAndVfxController.SpellId id = (CombatSpellAndVfxController.SpellId)i;
            int rank = spells.GetSpellRank(id);
            if (rank >= 5) continue;

            string title = CombatSpellAndVfxController.GetSpellDisplayName(id, isRu);
            bool isUnlock = rank <= 0;
            string rankStr = isUnlock
                ? (isRu ? "<color=#4CFF7A>ОТКРЫТЬ УМЕНИЕ (Ранг I)</color>" : "<color=#4CFF7A>UNLOCK ABILITY (Rank I)</color>")
                : (isRu ? $"<color=#4CFF7A>Ранг {rank} -> {rank + 1} (+Урон, +Область)</color>" : $"<color=#4CFF7A>Rank {rank} -> {rank + 1} (+Damage, +Area)</color>");

            list.Add(new PerkChoice
            {
                Label = isUnlock ? $"{title} [NEW]" : $"{title} +{rank + 1}",
                Description = GetSpellFlavorDescription(id, isRu) + "\n" + rankStr,
                Category = PerkCategory.Offense,
                Apply = () => spells.UpgradeSpell(id)
            });
        }
        return list;
    }

    private static string GetSpellFlavorDescription(CombatSpellAndVfxController.SpellId id, bool isRu)
    {
        switch (id)
        {
            case CombatSpellAndVfxController.SpellId.ChainLightning:
                return isRu ? "Молния перескакивает между ближайшими врагами." : "Lightning chains across nearby enemies.";
            case CombatSpellAndVfxController.SpellId.PlasmaNova:
                return isRu ? "Импульсная волна вокруг корабля отбрасывает и сжигает орды." : "Radial plasma pulse damages surrounding swarms.";
            case CombatSpellAndVfxController.SpellId.OrbitBlades:
                return isRu ? "Плазменные сферы вращаются вокруг корабля, рассекая врагов." : "Spinning plasma spheres orbit your ship and slice foes.";
            case CombatSpellAndVfxController.SpellId.MeteorStrike:
                return isRu ? "Орбитальный удар с задержкой обрушивается на скопления врагов." : "Targeted orbital blast strikes dense enemy packs.";
            case CombatSpellAndVfxController.SpellId.ArcaneBarrage:
                return isRu ? "Веер пробивных зарядов вылетает в ближайшую орду." : "Fires piercing fan bolts into nearby enemy swarms.";
            default:
                return string.Empty;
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

    private bool HasMissileWeapon()
    {
        var ctrl = FindAnyObjectByType<SpaceCombatSceneController>();
        var weapons = ctrl != null && ctrl.CurrentEquipmentState != null ? ctrl.CurrentEquipmentState.InstalledWeapons : null;
        if (weapons == null) return false;
        for (int i = 0; i < weapons.Count; i++)
        {
            var w = weapons[i];
            if (w != null && (w.fireMode == FireMode.Missile || w.name.Contains("Missile") || w.name.Contains("Ракет")))
                return true;
        }
        return false;
    }

    private PerkChoice CreateSkillCooldownPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "УСКОРЕНИЕ НАВЫКОВ" : "SKILL HASTE",
            Description = ru
                ? "<color=#58ff8a>▲ -15% перезарядка навыков</color>\nРем. аура, Телепорт, ЭМИ, Стазис, Таран."
                : "<color=#58ff8a>▲ -15% skill cooldown</color>\nApplies to all active ship skills.",
            Category = PerkCategory.Systems,
            Apply = () =>
            {
                if (player != null && player.Stats != null)
                {
                    player.Stats.BonusSkillCooldownReduction = Mathf.Clamp(player.Stats.BonusSkillCooldownReduction + 0.15f, 0f, 0.6f);
                }
            }
        };
    }

    private PerkChoice CreateSkillPowerPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "МОЩЬ НАВЫКОВ" : "SKILL POWER",
            Description = ru
                ? "+25% к урону, длительности оглушения/стазиса и эффекту всех навыков корабля."
                : "+25% damage, stun/stasis duration and effect of all ship skills.",
            Category = PerkCategory.Offense,
            Apply = () =>
            {
                if (player != null && player.Stats != null)
                {
                    player.Stats.BonusSkillPowerMultiplier += 0.25f;
                }
            }
        };
    }

    private PerkChoice CreateSkillRadiusPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "РАДИУС НАВЫКОВ" : "SKILL REACH",
            Description = ru
                ? "+22% к радиусу действия и дистанции активации всех навыков корабля (ЭМИ, Стазис, Рем.аура, Таран)."
                : "+22% area radius and activation range of all ship skills.",
            Category = PerkCategory.Systems,
            Apply = () =>
            {
                if (player != null && player.Stats != null)
                {
                    player.Stats.BonusSkillRadiusMultiplier += 0.22f;
                }
            }
        };
    }

    private PerkChoice CreateCritSynergyPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "ПЕРЕХВАТ КРИТА ★" : "CRIT MATRIX ★",
            Description = ru
                ? "<color=#58ff8a>▲ +10% шанс крита</color>\n<color=#58ff8a>▲ +0.5× сила крита</color>\nДействует на все орудия и умения."
                : "<color=#58ff8a>▲ +10% crit chance</color>\n<color=#58ff8a>▲ +0.5× crit damage</color>",
            Category = PerkCategory.Offense,
            Apply = () =>
            {
                if (player != null && player.Stats != null)
                {
                    player.Stats.BonusCritChance = Mathf.Clamp(player.Stats.BonusCritChance + 0.10f, 0f, 0.75f);
                    player.Stats.BonusCritMultiplier += 0.5f;
                }
            }
        };
    }

    private PerkChoice CreateStasisSynergyPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "ОСКОЛКИ СТАЗИСА ★" : "STASIS SHATTER ★",
            Description = ru
                ? "<color=#58ff8a>▲ +18% урон по всем целям</color>\n<color=#58ff8a>▲ +35% сила стазиса/ЭМИ</color>"
                : "<color=#58ff8a>▲ +18% total damage</color>\n<color=#58ff8a>▲ +35% stasis/EMP power</color>",
            Category = PerkCategory.Offense,
            Apply = () =>
            {
                if (player != null && player.Stats != null)
                {
                    player.Stats.SynergyStasisAmplify = true;
                    player.Stats.BonusSkillPowerMultiplier += 0.35f;
                }
            }
        };
    }

    private PerkChoice CreateGlassCannonPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "СТЕКЛЯННАЯ ПУШКА" : "GLASS CANNON",
            Description = ru
                ? "<color=#58ff8a>▲ +25% весь урон</color>\n<color=#ff5e5e>▼ -22% макс. щитов</color>\nРиск ради максимальной огневой мощи."
                : "<color=#58ff8a>▲ +25% total damage</color>\n<color=#ff5e5e>▼ -22% max shield</color>",
            Category = PerkCategory.Offense,
            Apply = () =>
            {
                if (player == null) return;
                player.DamageMultiplier *= 1.25f;
                player.MaxShield = Mathf.Max(50f, Mathf.Round(player.MaxShield * 0.78f));
                player.Shield = Mathf.Min(player.Shield, player.MaxShield);
            }
        };
    }

    private PerkChoice CreateOverclockReactorPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "ПЕРЕГРУЗКА РЕАКТОРА" : "REACTOR OVERCLOCK",
            Description = ru
                ? "<color=#58ff8a>▲ -20% перезарядка навыков</color>\n<color=#58ff8a>▲ +20% скорострельность</color>\n<color=#ff5e5e>▼ -15% макс. брони</color>"
                : "<color=#58ff8a>▲ -20% skill cooldown</color>\n<color=#58ff8a>▲ +20% fire rate</color>\n<color=#ff5e5e>▼ -15% max armor</color>",
            Category = PerkCategory.Reactor,
            Apply = () =>
            {
                if (player == null || player.Stats == null) return;
                player.Stats.BonusSkillCooldownReduction = Mathf.Clamp(player.Stats.BonusSkillCooldownReduction + 0.20f, 0f, 0.6f);
                player.Stats.BonusAttackSpeedPercent += 20f;
                player.MaxArmor = Mathf.Max(40f, Mathf.Round(player.MaxArmor * 0.85f));
                player.Armor = Mathf.Min(player.Armor, player.MaxArmor);
            }
        };
    }

    private PerkChoice CreateJuggernautTradeoffPerk()
    {
        bool ru = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = ru ? "БРОНЕКРЕЙСЕР" : "JUGGERNAUT",
            Description = ru
                ? "<color=#58ff8a>▲ +35% макс. броня и корпус</color>\n<color=#ff5e5e>▼ -10% скорость полёта</color>\nТяжёлый корпус для прорыва волн."
                : "<color=#58ff8a>▲ +35% max armor & hull</color>\n<color=#ff5e5e>▼ -10% flight speed</color>",
            Category = PerkCategory.Defense,
            Apply = () =>
            {
                if (player == null) return;
                player.MaxArmor = Mathf.Round(player.MaxArmor * 1.35f);
                player.Armor = Mathf.Min(player.MaxArmor, player.Armor * 1.35f);
                player.MaxHull = Mathf.Round(player.MaxHull * 1.35f);
                player.Hull = Mathf.Min(player.MaxHull, player.Hull * 1.35f);
                player.SpeedMultiplier = Mathf.Max(0.55f, player.SpeedMultiplier * 0.90f);
            }
        };
    }

    private PerkChoice CreateSpellOverloadPerk()
    {
        bool isRu = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = isRu ? "Импульсная перегрузка +14%" : "Pulse Overload +14%",
            Description = isRu ? "Увеличивает урон всего оружия, дронов и Плазменной Новы на +14%." : "Boosts all weapon, drone and Plasma Nova damage by +14%.",
            Category = PerkCategory.Offense,
            Apply = () => player.DamageMultiplier *= 1.14f
        };
    }

    private PerkChoice CreateMissileExplosionPerk()
    {
        bool isRu = GameSettingsService.IsRussian;
        float cur = player != null ? player.BonusMissileExplosionRadius : 0f;
        float next = cur + MissileExplosionRadiusBonus;
        return new PerkChoice
        {
            Label = Localize("perk_missile_explosion"),
            Description = Localize("perk_missile_explosion_desc") + (isRu ? $"\n<color=#4CFF7A>Бонус: +{cur:0.0} -> +{next:0.0}</color>" : $"\n<color=#4CFF7A>Bonus: +{cur:0.0} -> +{next:0.0}</color>"),
            Category = PerkCategory.Offense,
            Apply = () => player.BonusMissileExplosionRadius += MissileExplosionRadiusBonus
        };
    }

    private PerkChoice CreatePiercePerk()
    {
        bool isRu = GameSettingsService.IsRussian;
        int cur = player != null ? player.BonusPierceCount : 0;
        return new PerkChoice
        {
            Label = isRu ? "Пробитие насквозь <color=#4CFF7A>+1</color>" : "Projectile Pierce <color=#4CFF7A>+1</color>",
            Description = (isRu ? "Снаряды пробивают врагов насквозь." : "Projectiles pierce through enemies.") + $"\n<color=#4CFF7A>{cur} -> {cur + 1}</color>",
            Category = PerkCategory.Offense,
            Apply = () => player.BonusPierceCount += 1
        };
    }

    private PerkChoice CreateRicochetPerk()
    {
        bool isRu = GameSettingsService.IsRussian;
        int cur = player != null ? player.BonusRicochetCount : 0;
        return new PerkChoice
        {
            Label = isRu ? "Рикошет <color=#4CFF7A>+1</color>" : "Ricochet <color=#4CFF7A>+1</color>",
            Description = (isRu ? "Снаряды отскакивают в ближайшего врага." : "Projectiles bounce to a nearby enemy.") + $"\n<color=#4CFF7A>{cur} -> {cur + 1}</color>",
            Category = PerkCategory.Offense,
            Apply = () => player.BonusRicochetCount += 1
        };
    }

    private PerkChoice CreateChainTargetsPerk()
    {
        bool isRu = GameSettingsService.IsRussian;
        int cur = 2 + (player != null ? player.BonusChainTargets : 0);
        return new PerkChoice
        {
            Label = isRu ? "Цепная молния <color=#4CFF7A>+1 цель</color>" : "Chain Lightning <color=#4CFF7A>+1 Target</color>",
            Description = (isRu ? "Дуговой излучатель поражает ещё одну цель." : "Chain Lightning jumps to one extra target.") + $"\n<color=#4CFF7A>{cur} -> {cur + 1}</color>",
            Category = PerkCategory.Offense,
            Apply = () => player.BonusChainTargets += 1
        };
    }

    private PerkChoice CreateAttackSpeedPerk()
    {
        bool isRu = GameSettingsService.IsRussian;
        int curPct = Mathf.RoundToInt((player != null ? player.BonusAttackSpeedPercent : 0f) * 100f);
        return new PerkChoice
        {
            Label = isRu ? "Скорость атаки <color=#4CFF7A>+12%</color>" : "Attack Speed <color=#4CFF7A>+12%</color>",
            Description = (isRu ? "Ускоряет перезарядку всех орудий корабля." : "Increases fire rate of all ship weapons.") + $"\n<color=#4CFF7A>+{curPct}% -> +{curPct + 12}%</color>",
            Category = PerkCategory.Offense,
            Apply = () => player.BonusAttackSpeedPercent += 0.12f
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

    private PerkChoice CreateBonusDronePerk()
    {
        bool isRu = GameSettingsService.IsRussian;
        return new PerkChoice
        {
            Label = isRu ? $"Дрон <color=#FFD740>{CompanionDroneService.GetVariantDisplayName(true)}</color> +1" : $"Drone <color=#FFD740>{CompanionDroneService.GetVariantDisplayName(false)}</color> +1",
            Description = isRu ? "Открывает дополнительный слот дрона и усиливает поддержку флота." : "Unlocks an extra companion drone slot for fleet support.",
            Category = PerkCategory.Systems,
            Apply = () => CompanionDroneService.AddBonusDroneSlot()
        };
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }
}
