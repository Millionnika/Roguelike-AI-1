using System;
using UnityEngine;

public sealed class ShipDamageReceiver : MonoBehaviour, IDamageable
{
    private const bool EnableWeaponDebugLogs = false;
    private const float PlayerProjectileDodgeChance = 0.5f;
    private const float PlayerMissileDodgeMinDamageMultiplier = 0.2f;
    private const float PlayerMissileDodgeMaxDamageMultiplier = 0.6f;
    private CombatFaction faction = CombatFaction.Neutral;
    private Func<ShipDurabilityState> readState;
    private Action<ShipDurabilityState> writeState;
    private Action onDestroyed;
    private bool isDestroyed;

    public CombatFaction Faction => faction;
    public event Action<DamageInfo, DamageResolutionResult> DamageApplied;

    public void Initialize(
        CombatFaction ownerFaction,
        Func<ShipDurabilityState> stateReader,
        Action<ShipDurabilityState> stateWriter,
        Action destroyedCallback = null)
    {
        faction = ownerFaction;
        readState = stateReader;
        writeState = stateWriter;
        onDestroyed = destroyedCallback;
        isDestroyed = false;
        DamageApplied = null;

        TeamMember teamMember = GetComponent<TeamMember>();
        if (teamMember == null)
        {
            teamMember = gameObject.AddComponent<TeamMember>();
        }

        teamMember.SetFaction(ownerFaction);
    }

    public void TakeDamage(DamageInfo info)
    {
        if (isDestroyed || readState == null || writeState == null)
        {
            return;
        }

        if (info.Source != null && info.Source == gameObject)
        {
            return;
        }

        if (info.SourceFaction != CombatFaction.Neutral && info.SourceFaction == faction)
        {
            return;
        }

        if (TryApplyPlayerProjectileDodge(ref info))
        {
            DamageApplied?.Invoke(info, new DamageResolutionResult { State = readState() });
            return;
        }

        ShipDurabilityState current = readState();
        DamageResolutionResult result = DamageService.ResolveDamage(current, info);
        writeState(result.State);
        string weaponName = info.WeaponData != null ? info.WeaponData.name : "Fallback";
        if (EnableWeaponDebugLogs)
        {
            Debug.Log(
                "[WeaponDebug] Damage resolved: weapon=" + weaponName +
                " total=" + info.Amount.ToString("0.##") +
                " shield=" + result.AppliedShieldDamage.ToString("0.##") +
                " armor=" + result.AppliedArmorDamage.ToString("0.##") +
                " hull=" + result.AppliedHullDamage.ToString("0.##"));
        }
        DamageApplied?.Invoke(info, result);

        if (result.Destroyed)
        {
            isDestroyed = true;
            onDestroyed?.Invoke();
        }
    }

    private bool TryApplyPlayerProjectileDodge(ref DamageInfo info)
    {
        if (faction != CombatFaction.Player ||
            info.SourceFaction != CombatFaction.Enemy ||
            info.WeaponData == null ||
            UnityEngine.Random.value > PlayerProjectileDodgeChance)
        {
            return false;
        }

        FireMode fireMode = info.WeaponData.fireMode;
        if (fireMode == FireMode.Missile)
        {
            float multiplier = UnityEngine.Random.Range(
                PlayerMissileDodgeMinDamageMultiplier,
                PlayerMissileDodgeMaxDamageMultiplier);
            info.Amount = Mathf.Max(0f, info.Amount * multiplier);
            info.WasDodged = true;
            return false;
        }

        if (fireMode != FireMode.Projectile)
        {
            return false;
        }

        info.Amount = 0f;
        info.WasDodged = true;
        return true;
    }
}
