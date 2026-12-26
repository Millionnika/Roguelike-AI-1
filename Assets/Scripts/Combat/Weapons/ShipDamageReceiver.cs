using System;
using UnityEngine;

public sealed class ShipDamageReceiver : MonoBehaviour, IDamageable
{
    private const bool EnableWeaponDebugLogs = false;
    [Header("Player Dodge")]
    [SerializeField] private bool playerProjectileDodgeEnabled = true;
    [SerializeField, Range(0f, 1f)] private float playerProjectileDodgeChance = 0.06f;
    [SerializeField, Range(0f, 1f)] private float playerMissileDodgeMinDamageMultiplier = 0.25f;
    [SerializeField, Range(0f, 1f)] private float playerMissileDodgeMaxDamageMultiplier = 0.65f;
    [SerializeField, Min(0f)] private float playerProjectileDodgeCooldown = 0.85f;
    [SerializeField, Min(0f)] private float playerProjectileDodgeCapacitorCost = 45f;
    private CombatFaction faction = CombatFaction.Neutral;
    private Func<ShipDurabilityState> readState;
    private Action<ShipDurabilityState> writeState;
    private Func<float, bool> consumeDodgeCapacitor;
    private Action onDestroyed;
    private bool isDestroyed;
    private float nextPlayerProjectileDodgeTime;
    private static SpaceCombatSceneController cachedSceneCtrl;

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
        nextPlayerProjectileDodgeTime = 0f;
        DamageApplied = null;

        TeamMember teamMember = GetComponent<TeamMember>();
        if (teamMember == null)
        {
            teamMember = gameObject.AddComponent<TeamMember>();
        }

        teamMember.SetFaction(ownerFaction);
    }

    public void ConfigurePlayerProjectileDodge(
        bool enabled,
        float chance,
        float missileMinDamageMultiplier,
        float missileMaxDamageMultiplier,
        float cooldown,
        float capacitorCost,
        Func<float, bool> capacitorConsumer)
    {
        playerProjectileDodgeEnabled = enabled;
        // Effective dodge chance scaled down so evasion feels rare and earned (2-9% on current hulls)
        playerProjectileDodgeChance = Mathf.Clamp01(chance * 0.42f);
        playerMissileDodgeMinDamageMultiplier = Mathf.Clamp01(Mathf.Min(missileMinDamageMultiplier, missileMaxDamageMultiplier));
        playerMissileDodgeMaxDamageMultiplier = Mathf.Clamp01(Mathf.Max(missileMinDamageMultiplier, missileMaxDamageMultiplier));
        playerProjectileDodgeCooldown = Mathf.Max(0f, cooldown);
        playerProjectileDodgeCapacitorCost = Mathf.Max(0f, capacitorCost);
        consumeDodgeCapacitor = capacitorConsumer;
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

        // Phase 1+2 Game Feel & Synergies: Critical hits (3x huge gold popup) + Stasis Amplify + Shield/Armor/Hull readability
        bool isCrit = false;
        if (info.SourceFaction == CombatFaction.Player && faction != CombatFaction.Player && info.Amount > 1f)
        {
            float critChance = 0.12f;
            float critMul = 1.8f;
            if (info.Source != null)
            {
                if (cachedSceneCtrl == null) cachedSceneCtrl = FindAnyObjectByType<SpaceCombatSceneController>();
                SpaceFrontier.Player.PlayerShip ps = cachedSceneCtrl != null ? cachedSceneCtrl.GetPlayerShipForExternalSystems() : null;
                if (ps != null && ps.Stats != null)
                {
                    critChance += Mathf.Clamp01(ps.Stats.BonusCritChance);
                    critMul = Mathf.Max(1.5f, ps.Stats.BonusCritMultiplier);
                    if (ps.Stats.SynergyStasisAmplify)
                    {
                        info.Amount *= 1.18f; // Amplifies sustained fire synergized with control builds
                    }
                }
            }
            if (UnityEngine.Random.value < critChance)
            {
                isCrit = true;
                info.Amount *= critMul;
            }
        }

        ShipDurabilityState current = readState();
        DamageResolutionResult result = DamageService.ResolveDamage(current, info);
        writeState(result.State);

        if (info.SourceFaction == CombatFaction.Player && faction != CombatFaction.Player)
        {
            if (isCrit)
            {
                CombatJuiceAudio.PlayCrit();
                Color critCol = (result.AppliedShieldDamage >= result.AppliedArmorDamage && result.AppliedShieldDamage >= result.AppliedHullDamage)
                    ? new Color(0.36f, 0.88f, 1f, 1f)
                    : (result.AppliedArmorDamage >= result.AppliedHullDamage ? new Color(1f, 0.84f, 0.16f, 1f) : new Color(1f, 0.32f, 0.28f, 1f));
                FloatingTextService.Spawn(transform.position, Mathf.RoundToInt(info.Amount) + "!", critCol, 2.95f);
            }
            else
            {
                CombatJuiceAudio.PlayHit();
            }
        }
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
            !playerProjectileDodgeEnabled ||
            info.SourceFaction != CombatFaction.Enemy ||
            info.WeaponData == null ||
            Time.time < nextPlayerProjectileDodgeTime ||
            UnityEngine.Random.value > playerProjectileDodgeChance)
        {
            return false;
        }

        FireMode fireMode = info.WeaponData.fireMode;
        if (fireMode == FireMode.Missile)
        {
            if (!TryConsumeDodgeCapacitor())
            {
                return false;
            }

            float multiplier = UnityEngine.Random.Range(
                playerMissileDodgeMinDamageMultiplier,
                playerMissileDodgeMaxDamageMultiplier);
            info.Amount = Mathf.Max(0f, info.Amount * multiplier);
            info.WasDodged = true;
            nextPlayerProjectileDodgeTime = Time.time + playerProjectileDodgeCooldown;
            return false;
        }

        if (fireMode != FireMode.Projectile)
        {
            return false;
        }

        if (!TryConsumeDodgeCapacitor())
        {
            return false;
        }

        info.Amount = 0f;
        info.WasDodged = true;
        nextPlayerProjectileDodgeTime = Time.time + playerProjectileDodgeCooldown;
        return true;
    }

    private bool TryConsumeDodgeCapacitor()
    {
        if (playerProjectileDodgeCapacitorCost <= 0f)
        {
            return true;
        }

        return consumeDodgeCapacitor == null || consumeDodgeCapacitor(playerProjectileDodgeCapacitorCost);
    }
}
