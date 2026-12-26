using UnityEngine;
using System.Collections.Generic;

public enum CombatFaction
{
    Neutral = 0,
    Player = 1,
    Enemy = 2
}

public enum FireMode
{
    Projectile = 0,
    Hitscan = 1,
    Beam = 2,
    Missile = 3
}

public struct DamageInfo
{
    public float Amount;
    public CombatFaction SourceFaction;
    public GameObject Source;
    public WeaponDataSO WeaponData;
    public Vector2 HitPoint;
    public Vector2 Direction;
    public bool WasDodged;
    public bool HitShieldSurface;
}

public enum DamageLayerType
{
    Shield = 0,
    Armor = 1,
    Hull = 2
}

[System.Serializable]
public struct DamageLayerShare
{
    [Tooltip("Тип слоя защиты, которому назначается процент урона.")]
    public DamageLayerType layer;
    [Tooltip("Доля урона в процентах для указанного слоя.")]
    [Range(0f, 100f)] public float percent;
}

public interface IDamageable
{
    void TakeDamage(DamageInfo info);
}

public struct ShipDurabilityState
{
    public float MaxShield;
    public float Shield;
    public float MaxArmor;
    public float Armor;
    public float MaxHull;
    public float Hull;
}

public struct DamageResolutionResult
{
    public ShipDurabilityState State;
    public float AppliedShieldDamage;
    public float AppliedArmorDamage;
    public float AppliedHullDamage;
    public bool Destroyed;
}

public static class DamageService
{
    private static readonly DamageLayerType[] LayerPriority =
    {
        DamageLayerType.Shield,
        DamageLayerType.Armor,
        DamageLayerType.Hull
    };

    public static DamageResolutionResult ResolveDamage(ShipDurabilityState currentState, float incomingDamage)
    {
        DamageLayerShare[] fallbackShares =
        {
            new DamageLayerShare { layer = DamageLayerType.Shield, percent = 100f },
            new DamageLayerShare { layer = DamageLayerType.Armor, percent = 0f },
            new DamageLayerShare { layer = DamageLayerType.Hull, percent = 0f }
        };
        return ApplyDamage(currentState, incomingDamage, fallbackShares);
    }

    public static DamageResolutionResult ResolveDamage(ShipDurabilityState currentState, DamageInfo info)
    {
        DamageDistributionProfileSO profile = info.WeaponData != null ? info.WeaponData.damageProfile : null;
        if (profile == null || profile.shares == null || profile.shares.Count == 0)
        {
            return ResolveDamage(currentState, info.Amount);
        }

        return ApplyDamage(currentState, info.Amount, profile.shares);
    }

    public static DamageResolutionResult ApplyDamage(
        ShipDurabilityState currentState,
        float totalDamage,
        IReadOnlyList<DamageLayerShare> distribution)
    {
        ShipDurabilityState state = currentState;
        float incomingDamage = Mathf.Max(0f, totalDamage);
        DamageResolutionResult result = new DamageResolutionResult { State = state };

        if (incomingDamage <= 0f || state.Hull <= 0f)
        {
            return result;
        }

        float normalizedSum = 0f;
        if (distribution != null)
        {
            for (int i = 0; i < distribution.Count; i++)
            {
                normalizedSum += Mathf.Max(0f, distribution[i].percent);
            }
        }

        if (normalizedSum <= 0.0001f)
        {
            normalizedSum = 100f;
            DamageLayerShare[] fallbackShares =
            {
                new DamageLayerShare { layer = DamageLayerType.Shield, percent = 100f },
                new DamageLayerShare { layer = DamageLayerType.Armor, percent = 0f },
                new DamageLayerShare { layer = DamageLayerType.Hull, percent = 0f }
            };
            distribution = fallbackShares;
        }

        // Hybrid EVE-inspired protection:
        // - Shield is the primary barrier, AND armor-piercing weapons (Railgun/Missile/AntiHull profiles)
        //   bleed a balanced share straight through to Armor so Armor visibly wears down in combat!
        // - Hull remains strictly protected until BOTH Shield and Armor are depleted.
        float shieldSharePct = 100f;
        float armorBleedPct = 0f;
        for (int i = 0; i < distribution.Count; i++)
        {
            float p = Mathf.Max(0f, distribution[i].percent) / normalizedSum;
            if (distribution[i].layer == DamageLayerType.Shield) shieldSharePct = p * 100f;
            else armorBleedPct += p * 100f;
        }

        // Convert profile's non-shield weight into realistic bleed-through (12%..42%) + layer effectiveness bonus.
        float bleedFraction = state.Shield > 0f ? Mathf.Clamp(armorBleedPct * 0.0056f, 0.12f, 0.42f) : 0f;
        float shieldBonus = shieldSharePct >= 55f ? 1.18f : 1.0f;
        float armorBonus = armorBleedPct >= 60f ? 1.18f : 1.0f;

        if (state.Shield > 0f && state.Armor > 0f && bleedFraction > 0.001f)
        {
            float rawShieldDmg = incomingDamage * (1f - bleedFraction) * shieldBonus;
            float rawArmorDmg = incomingDamage * bleedFraction * armorBonus;

            float shieldAbsorbed = Mathf.Min(state.Shield, rawShieldDmg);
            state.Shield -= shieldAbsorbed;
            result.AppliedShieldDamage += shieldAbsorbed;
            float shieldOverflow = rawShieldDmg - shieldAbsorbed;

            float totalArmorAttempt = rawArmorDmg + (shieldOverflow > 0f ? (shieldOverflow / Mathf.Max(0.1f, shieldBonus)) * armorBonus : 0f);
            float armorAbsorbed = Mathf.Min(state.Armor, totalArmorAttempt);
            state.Armor -= armorAbsorbed;
            result.AppliedArmorDamage += armorAbsorbed;
            float armorOverflow = totalArmorAttempt - armorAbsorbed;

            if (armorOverflow > 0.0001f)
            {
                float hullAbsorbed = Mathf.Min(state.Hull, armorOverflow);
                state.Hull -= hullAbsorbed;
                result.AppliedHullDamage += hullAbsorbed;
            }
        }
        else if (state.Shield <= 0f && state.Armor > 0f)
        {
            float boosted = incomingDamage * armorBonus;
            float armorAbsorbed = Mathf.Min(state.Armor, boosted);
            state.Armor -= armorAbsorbed;
            result.AppliedArmorDamage += armorAbsorbed;
            float armorOverflow = boosted - armorAbsorbed;
            if (armorOverflow > 0.0001f)
            {
                float hullAbsorbed = Mathf.Min(state.Hull, armorOverflow / Mathf.Max(0.1f, armorBonus));
                state.Hull -= hullAbsorbed;
                result.AppliedHullDamage += hullAbsorbed;
            }
        }
        else
        {
            ApplyShareWithOverflow(ref state, ref result, DamageLayerType.Shield, incomingDamage * (state.Shield > 0f ? shieldBonus : 1f));
        }

        ClampState(ref state);
        result.State = state;
        result.Destroyed = state.Hull <= 0f;
        return result;
    }

    private static void ApplyShareWithOverflow(
        ref ShipDurabilityState state,
        ref DamageResolutionResult result,
        DamageLayerType initialLayer,
        float shareDamage)
    {
        float remaining = Mathf.Max(0f, shareDamage);
        int startIndex = GetPriorityIndex(initialLayer);

        for (int i = startIndex; i < LayerPriority.Length && remaining > 0.0001f; i++)
        {
            DamageLayerType layer = LayerPriority[i];
            float available = GetLayerValue(state, layer);
            if (available <= 0f)
            {
                continue;
            }

            float applied = Mathf.Min(available, remaining);
            SetLayerValue(ref state, layer, available - applied);
            AccumulateApplied(ref result, layer, applied);
            remaining -= applied;
        }
    }

    private static int GetPriorityIndex(DamageLayerType layer)
    {
        for (int i = 0; i < LayerPriority.Length; i++)
        {
            if (LayerPriority[i] == layer)
            {
                return i;
            }
        }

        return 0;
    }

    private static float GetLayerValue(in ShipDurabilityState state, DamageLayerType layer)
    {
        switch (layer)
        {
            case DamageLayerType.Shield: return state.Shield;
            case DamageLayerType.Armor: return state.Armor;
            default: return state.Hull;
        }
    }

    private static void SetLayerValue(ref ShipDurabilityState state, DamageLayerType layer, float value)
    {
        float clamped = Mathf.Max(0f, value);
        switch (layer)
        {
            case DamageLayerType.Shield:
                state.Shield = clamped;
                break;
            case DamageLayerType.Armor:
                state.Armor = clamped;
                break;
            default:
                state.Hull = clamped;
                break;
        }
    }

    private static void AccumulateApplied(ref DamageResolutionResult result, DamageLayerType layer, float value)
    {
        if (value <= 0f)
        {
            return;
        }

        switch (layer)
        {
            case DamageLayerType.Shield:
                result.AppliedShieldDamage += value;
                break;
            case DamageLayerType.Armor:
                result.AppliedArmorDamage += value;
                break;
            default:
                result.AppliedHullDamage += value;
                break;
        }
    }

    private static void ClampState(ref ShipDurabilityState state)
    {
        state.Shield = Mathf.Clamp(state.Shield, 0f, Mathf.Max(0f, state.MaxShield));
        state.Armor = Mathf.Clamp(state.Armor, 0f, Mathf.Max(0f, state.MaxArmor));
        state.Hull = Mathf.Clamp(state.Hull, 0f, Mathf.Max(0f, state.MaxHull));
    }
}
