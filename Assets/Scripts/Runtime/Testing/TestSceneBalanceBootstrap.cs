using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// TestScene-only bootstrap that re-applies the current ship with a more
/// readable energy loop for balancing experiments.
/// </summary>
[DefaultExecutionOrder(5000)]
public sealed class TestSceneBalanceBootstrap : MonoBehaviour
{
    private const string TargetSceneName = "TestScene";
    private const string RuntimeProfileSuffix = "_TestProfile";

    [Header("Ship")]
    [SerializeField, Range(0.1f, 2.0f)] private float capacitorMaxMultiplier = 0.82f;
    [SerializeField, Range(0.1f, 2.0f)] private float capacitorRechargeMultiplier = 0.78f;
    [SerializeField, Range(0.1f, 2.0f)] private float shipAbilityCostMultiplier = 1.1f;

    [Header("Weapons")]
    [SerializeField, Range(0.1f, 2.0f)] private float weaponCapacitorPerShotMultiplier = 1.2f;
    [SerializeField, Range(0.1f, 2.0f)] private float weaponCooldownMultiplier = 1.08f;
    [SerializeField, Range(0.1f, 2.0f)] private float weaponDamageMultiplier = 1.06f;

    [Header("Modules")]
    [SerializeField, Range(0.1f, 2.0f)] private float moduleBonusMultiplier = 1.12f;
    [SerializeField, Range(0.1f, 2.0f)] private float moduleCooldownMultiplier = 1.12f;
    [SerializeField, Range(0.1f, 2.0f)] private float moduleCapacitorCostMultiplier = 1.08f;
    [SerializeField, Range(0.1f, 2.0f)] private float moduleEffectDurationMultiplier = 0.92f;
    [SerializeField, Range(0.1f, 2.0f)] private float moduleRepairAmountMultiplier = 1.1f;
    [SerializeField, Range(0.1f, 2.0f)] private float moduleSpeedBonusMultiplier = 0.95f;

    private PlayerShipController playerShipController;
    private PlayerModuleController playerModuleController;
    private ShipDataSO runtimeProfileShip;
    private PlayerShip lastObservedPlayer;
    private bool runtimeProfileApplied;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallIfNeeded()
    {
        if (SceneManager.GetActiveScene().name != TargetSceneName)
        {
            return;
        }

        if (FindAnyObjectByType<TestSceneBalanceBootstrap>() != null)
        {
            return;
        }

        GameObject bootstrap = new GameObject("TestSceneBalanceBootstrap");
        bootstrap.AddComponent<TestSceneBalanceBootstrap>();
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != TargetSceneName)
        {
            Destroy(gameObject);
            return;
        }

        BindControllers();
        TryApplyProfile();
    }

    private void BindControllers()
    {
        if (playerShipController == null)
        {
            playerShipController = FindAnyObjectByType<PlayerShipController>(FindObjectsInactive.Include);
        }

        if (playerModuleController == null)
        {
            playerModuleController = FindAnyObjectByType<PlayerModuleController>(FindObjectsInactive.Include);
        }
    }

    private void TryApplyProfile()
    {
        if (playerShipController == null || playerShipController.Player == null)
        {
            return;
        }

        PlayerShip currentPlayer = playerShipController.Player;
        if (!ReferenceEquals(lastObservedPlayer, currentPlayer))
        {
            lastObservedPlayer = currentPlayer;
            runtimeProfileApplied = false;
        }

        ShipDataSO currentShip = playerShipController.EquipmentState != null
            ? playerShipController.EquipmentState.ShipData
            : null;

        if (currentShip == null)
        {
            return;
        }

        if (runtimeProfileShip == null || !ReferenceEquals(currentShip, runtimeProfileShip))
        {
            runtimeProfileShip = BuildRuntimeProfile(currentShip);
            runtimeProfileApplied = false;
        }

        if (!runtimeProfileApplied)
        {
            playerShipController.ApplyShipDefinition(runtimeProfileShip, false);
            playerShipController.SetEnergyDistribution(0.45f, 0.3f, 0.25f);
            ApplyRuntimeModuleTuning();
            runtimeProfileApplied = true;

            Debug.Log($"[TestScene] Applied runtime balance profile to {runtimeProfileShip.name}");
        }
    }

    private ShipDataSO BuildRuntimeProfile(ShipDataSO sourceShip)
    {
        ShipDataSO profile = Instantiate(sourceShip);
        profile.name = $"{sourceShip.name}{RuntimeProfileSuffix}";
        profile.hideFlags = HideFlags.HideAndDontSave;

        profile.capacitor = Mathf.Max(1f, sourceShip.capacitor * capacitorMaxMultiplier);
        profile.capacitorRechargeRate = Mathf.Max(0.1f, sourceShip.capacitorRechargeRate * capacitorRechargeMultiplier);
        profile.capacitorRechargeTime = Mathf.Max(1f, sourceShip.capacitorRechargeTime * 1.15f);
        profile.shipAbilityCapacitorCost = Mathf.Max(0f, sourceShip.shipAbilityCapacitorCost * shipAbilityCostMultiplier);

        profile.startingWeapons = CloneWeapons(sourceShip.startingWeapons);
        profile.startingModules = CloneModules(sourceShip.startingModules);

        return profile;
    }

    private List<WeaponDataSO> CloneWeapons(IReadOnlyList<WeaponDataSO> sourceWeapons)
    {
        var result = new List<WeaponDataSO>();
        if (sourceWeapons == null)
        {
            return result;
        }

        result.Capacity = sourceWeapons.Count;
        for (int i = 0; i < sourceWeapons.Count; i++)
        {
            WeaponDataSO sourceWeapon = sourceWeapons[i];
            if (sourceWeapon == null)
            {
                result.Add(null);
                continue;
            }

            WeaponDataSO weapon = Instantiate(sourceWeapon);
            weapon.name = $"{sourceWeapon.name}{RuntimeProfileSuffix}";
            weapon.hideFlags = HideFlags.HideAndDontSave;
            weapon.capacitorPerShot = Mathf.Max(0f, sourceWeapon.capacitorPerShot * weaponCapacitorPerShotMultiplier);
            weapon.cooldown = Mathf.Max(0.01f, sourceWeapon.cooldown * weaponCooldownMultiplier);
            weapon.damage = Mathf.Max(0f, sourceWeapon.damage * weaponDamageMultiplier);
            result.Add(weapon);
        }

        return result;
    }

    private List<ModuleDataSO> CloneModules(IReadOnlyList<ModuleDataSO> sourceModules)
    {
        var result = new List<ModuleDataSO>();
        if (sourceModules == null)
        {
            return result;
        }

        result.Capacity = sourceModules.Count;
        for (int i = 0; i < sourceModules.Count; i++)
        {
            ModuleDataSO sourceModule = sourceModules[i];
            if (sourceModule == null)
            {
                result.Add(null);
                continue;
            }

            ModuleDataSO module = Instantiate(sourceModule);
            module.name = $"{sourceModule.name}{RuntimeProfileSuffix}";
            module.hideFlags = HideFlags.HideAndDontSave;
            module.capacitorFlatBonus *= moduleBonusMultiplier;
            module.capacitorRechargeRateBonus *= moduleBonusMultiplier;
            module.shieldFlatBonus *= moduleBonusMultiplier;
            module.armorFlatBonus *= moduleBonusMultiplier;
            module.hullFlatBonus *= moduleBonusMultiplier;
            module.speedFlatBonus *= moduleSpeedBonusMultiplier;
            module.accelerationFlatBonus *= moduleSpeedBonusMultiplier;
            result.Add(module);
        }

        return result;
    }

    private void ApplyRuntimeModuleTuning()
    {
        if (playerModuleController == null)
        {
            return;
        }

        IReadOnlyList<ModuleState> modules = playerModuleController.ReadOnlyModules;
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module == null)
            {
                continue;
            }

            if (module.Type == ModuleType.Weapon)
            {
                continue;
            }

            module.CapPerShot = Mathf.Max(0f, module.CapPerShot * moduleCapacitorCostMultiplier);
            module.CooldownDuration = Mathf.Max(0.05f, module.CooldownDuration * moduleCooldownMultiplier);
            module.EffectDuration = Mathf.Max(0.05f, module.EffectDuration * moduleEffectDurationMultiplier);
            module.RepairPerSecond *= moduleRepairAmountMultiplier;
            module.SpeedBonus = Mathf.Max(1f, 1f + (module.SpeedBonus - 1f) * moduleSpeedBonusMultiplier);
        }
    }
}
