using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

public sealed class PlayerShipController : MonoBehaviour
{
    private const float RuntimeMuzzleForwardOffset = 0.32f;

    [Header("Player Dodge")]
    [SerializeField] private bool playerProjectileDodgeEnabled = true;
    [SerializeField, Range(0f, 1f)] private float playerProjectileDodgeChance = 0.06f;
    [SerializeField, Range(0f, 1f)] private float playerMissileDodgeMinDamageMultiplier = 0.25f;
    [SerializeField, Range(0f, 1f)] private float playerMissileDodgeMaxDamageMultiplier = 0.65f;
    [SerializeField, Min(0f)] private float playerProjectileDodgeCooldown = 0.85f;
    [SerializeField, Min(0.05f)] private float playerDodgeDuration = 0.62f;
    [SerializeField, Min(0f)] private float playerDodgePhysicalDistance = 1.45f;
    [SerializeField, Min(0f)] private float playerDodgeVisualDistance = 0f;

    private PlayerShip player;
    private ShipEquipmentState equipmentState;
    private Transform weaponSlotsRoot;
    private GameObject playerVisualInstance;
    private Material shieldHitMaterial;
    private Sprite shieldFallbackSprite;
    private Action<ShipEquipmentState> equipmentChanged;
    private Action<string, string> combatLogMessage;
    private float appliedCapacitorBonus;
    private float appliedCapacitorRechargeRateBonus;
    private float appliedShieldBonus;
    private float appliedArmorBonus;
    private float appliedHullBonus;
    private float appliedSpeedBonus;
    private float appliedAccelerationBonus;
    private int nextDodgeSide = 1;

    public PlayerShip Player => player;
    public ShipEquipmentState EquipmentState => equipmentState;

    internal void Initialize(
        ShipEquipmentState sharedEquipmentState,
        Material newShieldHitMaterial,
        Sprite newShieldFallbackSprite,
        Action<ShipEquipmentState> equipmentChangedCallback,
        Action<string, string> logMessageCallback = null)
    {
        equipmentState = sharedEquipmentState ?? new ShipEquipmentState();
        shieldHitMaterial = newShieldHitMaterial;
        shieldFallbackSprite = newShieldFallbackSprite;
        equipmentChanged = equipmentChangedCallback;
        combatLogMessage = logMessageCallback;
    }

    public PlayerShip SpawnPlayer(Transform worldRoot)
    {
        if (worldRoot == null)
        {
            Debug.LogWarning("PlayerShipController: корневой объект мира не назначен, корабль игрока не создан.", this);
            return null;
        }

        if (player != null && player.Transform != null)
        {
            player.Transform.SetParent(worldRoot, false);
            return player;
        }

        // Если корабль уже есть в сцене, подхватываем его вместо создания дубля.
        Transform existingPlayerTransform = worldRoot.Find("PlayerShip");
        if (existingPlayerTransform == null)
        {
            GameObject existingPlayerObject = GameObject.Find("PlayerShip");
            if (existingPlayerObject != null)
            {
                existingPlayerTransform = existingPlayerObject.transform;
            }
        }

        GameObject playerObject = existingPlayerTransform != null
            ? existingPlayerTransform.gameObject
            : new GameObject("PlayerShip");

        playerObject.transform.SetParent(worldRoot, false);

        TeamMember playerTeam = playerObject.GetComponent<TeamMember>();
        if (playerTeam == null)
        {
            playerTeam = playerObject.AddComponent<TeamMember>();
        }

        playerTeam.SetFaction(CombatFaction.Player);

        player = new PlayerShip
        {
            Transform = playerObject.transform,
            TeamMember = playerTeam
        };

        return player;
    }

    public void ApplyShipDefinition(ShipDataSO ship, bool resetProgress)
    {
        if (player == null || player.Transform == null || ship == null)
        {
            return;
        }

        appliedCapacitorBonus = 0f;
        appliedCapacitorRechargeRateBonus = 0f;
        appliedShieldBonus = 0f;
        appliedArmorBonus = 0f;
        appliedHullBonus = 0f;
        appliedSpeedBonus = 0f;
        appliedAccelerationBonus = 0f;

        player.Speed = Mathf.Max(0.1f, ship.maxSpeed);
        player.Acceleration = Mathf.Max(0.1f, ship.acceleration);
        player.Drag = Mathf.Max(0f, ship.drag);
        player.RotationResponsiveness = Mathf.Max(0.1f, ship.rotationSpeed);
        player.SpeedMultiplier = 1f;
        player.DamageMultiplier = Mathf.Max(0.1f, ship.damageMultiplier);
        player.RepairMultiplier = Mathf.Max(0.1f, ship.repairMultiplier);
        player.MaxShield = Mathf.Max(1f, ship.maxShield);
        player.Shield = player.MaxShield;
        player.MaxArmor = Mathf.Max(1f, ship.maxArmor);
        player.Armor = player.MaxArmor;
        player.MaxHull = Mathf.Max(1f, ship.maxHull);
        player.Hull = player.MaxHull;
        player.MaxCapacitor = Mathf.Max(1f, ship.capacitor);
        player.Capacitor = player.MaxCapacitor;
        player.CapacitorRechargeTime = Mathf.Max(1f, ship.capacitorRechargeTime);
        player.CapacitorRechargeRate = Mathf.Max(0.1f, ship.capacitorRechargeRate);
        player.BonusWeaponDamage = 0f;
        player.BonusWeaponRange = 0f;
        player.BonusPickupRange = 0f;
        player.BonusMissileExplosionRadius = 0f;
        player.ExtraProjectileCount = 0;
        PrepareForNextEncounter();

        ApplyShipVisualFromPrefab(ship);
        ConfigureEquipment(ship);
        ResetEnergyDistribution();
        ConfigurePlayerDamageReceiver();

        if (resetProgress)
        {
            player.Level = 1;
            player.Experience = 0;
            player.ExperienceToNext = 100;
        }
    }

    public void PrepareForNextEncounter()
    {
        if (player == null || player.Transform == null)
        {
            return;
        }

        ShipDock dock = FindAnyObjectByType<ShipDock>();
        player.Transform.position = (dock != null && dock.gameObject.activeInHierarchy)
            ? dock.transform.position
            : Vector3.zero;
        // player.Transform.rotation = Quaternion.identity; // Убрали сброс поворота
        player.Velocity = Vector2.zero;
        player.MoveCommandActive = false;
    }

    public void RestoreHull(float percent)
    {
        if (player == null)
        {
            return;
        }

        float amount = Mathf.Max(0f, percent) * player.MaxHull * Mathf.Max(0.1f, player.RepairMultiplier);
        player.Hull = Mathf.Min(player.MaxHull, player.Hull + amount);
    }

    public float GetHullPercent()
    {
        return player != null ? player.HullPercent : 0f;
    }

    public void SetEnergyDistribution(float weaponShare, float shieldShare, float engineShare)
    {
        if (equipmentState != null)
        {
            equipmentState.SetEnergyDistribution(weaponShare, shieldShare, engineShare);
        }

        if (player != null)
        {
            player.SetEnergyDistribution(weaponShare, shieldShare, engineShare);
        }

        equipmentChanged?.Invoke(equipmentState);
    }

    public void ResetEnergyDistribution()
    {
        SetEnergyDistribution(1f, 1f, 1f);
    }

    public void AddOwnedModule(ModuleDataSO module)
    {
        if (module == null || equipmentState == null)
        {
            return;
        }

        equipmentState.OwnedModules.Add(module);
        equipmentChanged?.Invoke(equipmentState);
    }

    public int ResolveWeaponRootSlot(int slotIndex)
    {
        if (equipmentState == null || equipmentState.InstalledWeapons == null || slotIndex < 0 || slotIndex >= equipmentState.InstalledWeapons.Count)
        {
            return -1;
        }

        if (equipmentState.InstalledWeapons[slotIndex] != null)
        {
            return slotIndex;
        }

        int[] owners = new int[equipmentState.InstalledWeapons.Count];
        WeaponGridLayout.BuildSlotOccupancyMap(equipmentState.InstalledWeapons, equipmentState.InstalledWeapons.Count, owners);
        return owners[slotIndex];
    }

    public bool DestroyInstalledWeapon(int slotIndex)
    {
        if (equipmentState == null || slotIndex < 0)
        {
            return false;
        }

        int rootSlot = ResolveWeaponRootSlot(slotIndex);
        if (rootSlot >= 0)
        {
            slotIndex = rootSlot;
        }

        EnsureWeaponSlotCapacity(slotIndex);

        if (equipmentState.InstalledWeapons[slotIndex] == null)
        {
            return false;
        }

        equipmentState.InstalledWeapons[slotIndex] = null;
        if (slotIndex < equipmentState.RuntimeWeapons.Count)
        {
            equipmentState.RuntimeWeapons[slotIndex] = null;
        }

        if (slotIndex < equipmentState.WeaponTimers.Count)
        {
            equipmentState.WeaponTimers[slotIndex] = 0f;
        }

        if (slotIndex < equipmentState.WeaponMuzzles.Count)
        {
            AttachWeaponVisual(null, equipmentState.WeaponMuzzles[slotIndex]);
        }

        equipmentChanged?.Invoke(equipmentState);
        return true;
    }

    public bool SwapInstalledWeapons(int fromSlotIndex, int toSlotIndex)
    {
        if (equipmentState == null || fromSlotIndex < 0 || toSlotIndex < 0)
        {
            return false;
        }

        int fromRoot = ResolveWeaponRootSlot(fromSlotIndex);
        if (fromRoot >= 0) fromSlotIndex = fromRoot;

        WeaponDataSO fromWeapon = fromSlotIndex < equipmentState.InstalledWeapons.Count
            ? equipmentState.InstalledWeapons[fromSlotIndex]
            : null;
        if (fromWeapon == null)
        {
            return false;
        }

        int toRoot = ResolveWeaponRootSlot(toSlotIndex);
        if (toRoot >= 0)
        {
            toSlotIndex = toRoot;
        }
        else
        {
            toSlotIndex = WeaponGridLayout.NormalizeDropRootIndex(toSlotIndex, fromWeapon);
        }

        if (fromSlotIndex == toSlotIndex)
        {
            return false;
        }

        EnsureWeaponSlotCapacity(Mathf.Max(fromSlotIndex, toSlotIndex));
        int capacity = equipmentState.InstalledWeapons.Count;

        int resolvedTo = WeaponGridLayout.NormalizeDropRootIndex(toSlotIndex, fromWeapon, capacity);
        WeaponDataSO directTarget = toSlotIndex >= 0 && toSlotIndex < capacity ? equipmentState.InstalledWeapons[toSlotIndex] : null;
        if (directTarget != null && directTarget != fromWeapon)
        {
            resolvedTo = toSlotIndex;
        }
        toSlotIndex = resolvedTo;
        if (fromSlotIndex == toSlotIndex)
        {
            return false;
        }

        WeaponDataSO toWeapon = equipmentState.InstalledWeapons[toSlotIndex];
        if (toWeapon == null || toWeapon == fromWeapon)
        {
            if (!WeaponGridLayout.CanPlaceWeaponAt(equipmentState.InstalledWeapons, capacity, toSlotIndex, fromWeapon, fromSlotIndex))
            {
                return false;
            }
            toWeapon = null;
        }
        else if (fromWeapon.SlotWidth != toWeapon.SlotWidth || fromWeapon.SlotHeight != toWeapon.SlotHeight)
        {
            return false;
        }

        equipmentState.InstalledWeapons[fromSlotIndex] = toWeapon;
        equipmentState.InstalledWeapons[toSlotIndex] = fromWeapon;
        RebuildRuntimeWeapon(fromSlotIndex);
        RebuildRuntimeWeapon(toSlotIndex);
        RefreshWeaponVisuals(equipmentState.InstalledWeapons, equipmentState.WeaponMuzzles);
        equipmentChanged?.Invoke(equipmentState);
        return true;
    }

    public bool UnequipWeaponToInventory(int slotIndex, int targetInventoryIndex = -1)
    {
        if (equipmentState == null || slotIndex < 0) return false;
        int root = ResolveWeaponRootSlot(slotIndex);
        if (root >= 0) slotIndex = root;
        if (slotIndex < 0 || slotIndex >= equipmentState.InstalledWeapons.Count) return false;

        WeaponDataSO weapon = equipmentState.InstalledWeapons[slotIndex];
        if (weapon == null) return false;

        int normalizedTarget = targetInventoryIndex >= 0
            ? WeaponGridLayout.NormalizeInventoryDropRootIndex(targetInventoryIndex, weapon, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows)
            : -1;
        int invSpot = normalizedTarget >= 0
            ? (WeaponGridLayout.CanPlaceWeaponInInventory(equipmentState.OwnedModules, equipmentState.OwnedWeapons, normalizedTarget, weapon, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows)
                ? normalizedTarget : -1)
            : WeaponGridLayout.FindFirstFreeInventorySpot(equipmentState.OwnedModules, equipmentState.OwnedWeapons, weapon, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);

        if (invSpot < 0) return false;

        while (equipmentState.OwnedWeapons.Count <= invSpot) equipmentState.OwnedWeapons.Add(null);
        equipmentState.OwnedWeapons[invSpot] = weapon;
        equipmentState.InstalledWeapons[slotIndex] = null;
        if (slotIndex < equipmentState.RuntimeWeapons.Count) equipmentState.RuntimeWeapons[slotIndex] = null;
        if (slotIndex < equipmentState.WeaponTimers.Count) equipmentState.WeaponTimers[slotIndex] = 0f;
        if (slotIndex < equipmentState.WeaponMuzzles.Count) AttachWeaponVisual(null, equipmentState.WeaponMuzzles[slotIndex]);
        RefreshWeaponVisuals(equipmentState.InstalledWeapons, equipmentState.WeaponMuzzles);
        equipmentChanged?.Invoke(equipmentState);
        return true;
    }

    public bool EquipOwnedWeapon(int ownedWeaponIndex, int targetWeaponSlot = -1)
    {
        if (equipmentState == null || ownedWeaponIndex < 0 || ownedWeaponIndex >= equipmentState.OwnedWeapons.Count) return false;
        WeaponDataSO weapon = equipmentState.OwnedWeapons[ownedWeaponIndex];
        if (weapon == null) return false;

        int capacity = equipmentState.InstalledWeapons.Count;
        int slotToPlace = -1;
        if (targetWeaponSlot >= 0)
        {
            int normalized = WeaponGridLayout.NormalizeDropRootIndex(targetWeaponSlot, weapon, capacity);
            if (WeaponGridLayout.CanPlaceWeaponAt(equipmentState.InstalledWeapons, capacity, normalized, weapon))
            {
                slotToPlace = normalized;
            }
        }
        else
        {
            for (int i = 0; i < capacity; i++)
            {
                if (WeaponGridLayout.CanPlaceWeaponAt(equipmentState.InstalledWeapons, capacity, i, weapon))
                {
                    slotToPlace = i;
                    break;
                }
            }
        }

        if (slotToPlace < 0) return false;

        equipmentState.OwnedWeapons[ownedWeaponIndex] = null;
        equipmentState.InstalledWeapons[slotToPlace] = weapon;
        RebuildRuntimeWeapon(slotToPlace);
        RefreshWeaponVisuals(equipmentState.InstalledWeapons, equipmentState.WeaponMuzzles);
        equipmentChanged?.Invoke(equipmentState);
        return true;
    }

    public bool MoveOwnedWeapon(int fromOwnedIndex, int toOwnedIndex)
    {
        if (equipmentState == null || fromOwnedIndex < 0 || fromOwnedIndex >= equipmentState.OwnedWeapons.Count) return false;
        WeaponDataSO weapon = equipmentState.OwnedWeapons[fromOwnedIndex];
        if (weapon == null || toOwnedIndex < 0) return false;

        int normalizedTo = WeaponGridLayout.NormalizeInventoryDropRootIndex(toOwnedIndex, weapon, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);
        if (normalizedTo == fromOwnedIndex) return false;

        if (!WeaponGridLayout.CanPlaceWeaponInInventory(equipmentState.OwnedModules, equipmentState.OwnedWeapons, normalizedTo, weapon, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows, fromOwnedIndex))
        {
            return false;
        }

        while (equipmentState.OwnedWeapons.Count <= normalizedTo) equipmentState.OwnedWeapons.Add(null);
        equipmentState.OwnedWeapons[fromOwnedIndex] = null;
        equipmentState.OwnedWeapons[normalizedTo] = weapon;
        equipmentChanged?.Invoke(equipmentState);
        return true;
    }

    public bool DestroyOwnedWeapon(int ownedIndex)
    {
        if (equipmentState == null || ownedIndex < 0 || ownedIndex >= equipmentState.OwnedWeapons.Count) return false;
        if (equipmentState.OwnedWeapons[ownedIndex] == null) return false;
        equipmentState.OwnedWeapons[ownedIndex] = null;
        equipmentChanged?.Invoke(equipmentState);
        return true;
    }

    public void RefreshInstalledModuleBonuses()
    {
        if (player == null || equipmentState == null)
        {
            return;
        }

        float nextCapacitorBonus = 0f;
        float nextRechargeBonus = 0f;
        float nextShieldBonus = 0f;
        float nextArmorBonus = 0f;
        float nextHullBonus = 0f;
        float nextSpeedBonus = 0f;
        float nextAccelerationBonus = 0f;
        for (int i = 0; i < equipmentState.InstalledModules.Count; i++)
        {
            ModuleDataSO module = equipmentState.InstalledModules[i];
            if (module == null)
            {
                continue;
            }

            nextCapacitorBonus += Mathf.Max(0f, module.capacitorFlatBonus);
            nextRechargeBonus += Mathf.Max(0f, module.capacitorRechargeRateBonus);
            nextShieldBonus += Mathf.Max(0f, module.shieldFlatBonus);
            nextArmorBonus += Mathf.Max(0f, module.armorFlatBonus);
            nextHullBonus += Mathf.Max(0f, module.hullFlatBonus);
            nextSpeedBonus += Mathf.Max(0f, module.speedFlatBonus);
            nextAccelerationBonus += Mathf.Max(0f, module.accelerationFlatBonus);
        }

        // Apply live synergy bonus from installed modules & weapons (Shield<->Armor links scale final defense bonuses!)
        int activeWeaponCount = 0;
        if (equipmentState.InstalledWeapons != null)
        {
            for (int w = 0; w < equipmentState.InstalledWeapons.Count; w++)
            {
                if (equipmentState.InstalledWeapons[w] != null) activeWeaponCount++;
            }
        }
        ModuleSynergyService.AdjacencySummary synergy = ModuleSynergyService.ComputeAdjacency(equipmentState.InstalledModules, activeWeaponCount);
        float defMul = synergy.DefenseBonusMultiplier;
        ShipBayGodOfWeaponsUI bayUi = GetComponent<ShipBayGodOfWeaponsUI>();
        if (bayUi != null && bayUi.BayState != null && bayUi.BayState.ShieldArmorLinks > 0)
        {
            defMul = Mathf.Max(defMul, bayUi.BayState.DefenseBonusMultiplier);
        }
        nextShieldBonus *= defMul;
        nextArmorBonus *= defMul;
        nextHullBonus *= defMul;

        ApplyMaxStatDelta(nextShieldBonus - appliedShieldBonus, value => player.MaxShield = value, () => player.MaxShield, value => player.Shield = value, () => player.Shield);
        ApplyMaxStatDelta(nextArmorBonus - appliedArmorBonus, value => player.MaxArmor = value, () => player.MaxArmor, value => player.Armor = value, () => player.Armor);
        ApplyMaxStatDelta(nextHullBonus - appliedHullBonus, value => player.MaxHull = value, () => player.MaxHull, value => player.Hull = value, () => player.Hull);

        float bonusDelta = nextCapacitorBonus - appliedCapacitorBonus;
        float newMaxCapacitor = Mathf.Max(1f, player.MaxCapacitor + bonusDelta);
        float newCapacitor = Mathf.Clamp(player.Capacitor + bonusDelta, 0f, newMaxCapacitor);
        player.MaxCapacitor = newMaxCapacitor;
        player.Capacitor = newCapacitor;

        float rechargeDelta = nextRechargeBonus - appliedCapacitorRechargeRateBonus;
        player.CapacitorRechargeRate = Mathf.Max(0.1f, player.CapacitorRechargeRate + rechargeDelta);
        player.Speed = Mathf.Max(0.1f, player.Speed + nextSpeedBonus - appliedSpeedBonus);
        player.Acceleration = Mathf.Max(0.1f, player.Acceleration + nextAccelerationBonus - appliedAccelerationBonus);

        appliedShieldBonus = nextShieldBonus;
        appliedArmorBonus = nextArmorBonus;
        appliedHullBonus = nextHullBonus;
        appliedCapacitorBonus = nextCapacitorBonus;
        appliedCapacitorRechargeRateBonus = nextRechargeBonus;
        appliedSpeedBonus = nextSpeedBonus;
        appliedAccelerationBonus = nextAccelerationBonus;
    }

    public void SyncWeaponsFromBay()
    {
        if (player == null || player.Transform == null || equipmentState == null)
        {
            return;
        }

        int wepCount = equipmentState.InstalledWeapons != null ? equipmentState.InstalledWeapons.Count : 0;
        if (wepCount > 0)
        {
            EnsureWeaponSlotCapacity(wepCount - 1);
        }
        RebuildWeaponSlots(Mathf.Max(wepCount, equipmentState.ShipData != null ? equipmentState.ShipData.weaponSlotCount : 1));
        for (int i = 0; i < equipmentState.RuntimeWeapons.Count; i++)
        {
            RebuildRuntimeWeapon(i);
        }
        RefreshWeaponVisuals(equipmentState.InstalledWeapons, equipmentState.WeaponMuzzles);
        RefreshInstalledModuleBonuses();
    }

    private void EnsureWeaponSlotCapacity(int targetIndex)
    {
        if (equipmentState == null || targetIndex < 0)
        {
            return;
        }

        EnsureListCapacity(equipmentState.InstalledWeapons, targetIndex, null);
        EnsureListCapacity(equipmentState.RuntimeWeapons, targetIndex, null);
        EnsureListCapacity(equipmentState.WeaponTimers, targetIndex, 0f);
        EnsureListCapacity(equipmentState.WeaponMuzzles, targetIndex, player != null && player.Transform != null ? player.Transform : null);

        if (player != null && player.Transform != null)
        {
            RebuildWeaponSlots(targetIndex + 1);
        }
    }

    private static void EnsureListCapacity<T>(List<T> list, int targetIndex, T filler)
    {
        if (list == null || targetIndex < 0)
        {
            return;
        }

        while (list.Count <= targetIndex)
        {
            list.Add(filler);
        }
    }


    private static void ApplyMaxStatDelta(float delta, Action<float> setMax, Func<float> getMax, Action<float> setCurrent, Func<float> getCurrent)
    {
        if (Mathf.Abs(delta) <= 0.0001f)
        {
            return;
        }

        float newMax = Mathf.Max(1f, getMax() + delta);
        setMax(newMax);
        setCurrent(Mathf.Clamp(getCurrent() + delta, 0f, newMax));
    }

    private void RebuildRuntimeWeapon(int slotIndex)
    {
        if (player == null ||
            player.Transform == null ||
            equipmentState == null ||
            slotIndex < 0 ||
            slotIndex >= equipmentState.RuntimeWeapons.Count)
        {
            return;
        }

        WeaponDataSO weapon = slotIndex < equipmentState.InstalledWeapons.Count
            ? equipmentState.InstalledWeapons[slotIndex]
            : null;
        Transform muzzle = slotIndex < equipmentState.WeaponMuzzles.Count && equipmentState.WeaponMuzzles[slotIndex] != null
            ? equipmentState.WeaponMuzzles[slotIndex]
            : player.Transform;

        equipmentState.RuntimeWeapons[slotIndex] = weapon != null
            ? new WeaponInstance(weapon, player.Transform, muzzle, CombatFaction.Player, player.Transform.gameObject)
            : null;

        if (slotIndex < equipmentState.WeaponTimers.Count)
        {
            equipmentState.WeaponTimers[slotIndex] = 0f;
        }
    }

    private void ConfigureEquipment(ShipDataSO ship)
    {
        if (player == null || player.Transform == null || ship == null || equipmentState == null)
        {
            return;
        }

        equipmentState.ShipData = ship;
        equipmentState.ConfigureSlots(Mathf.Max(0, ship.weaponSlotCount), Mathf.Max(0, ship.moduleSlotCount));
        RebuildWeaponSlots(ship.weaponSlotCount);

        for (int i = 0; i < equipmentState.InstalledWeapons.Count; i++)
        {
            WeaponDataSO configuredWeapon = ship.startingWeapons != null && i < ship.startingWeapons.Count
                ? ship.startingWeapons[i]
                : null;
            if (configuredWeapon != null && !CanShipUseWeapon(ship, configuredWeapon))
            {
                Debug.LogWarning(
                    "PlayerShipController: оружие '" + configuredWeapon.name + "' в корабле '" + ship.displayName +
                    "' в слоте " + (i + 1) + " не совместимо с классом " + ship.shipClass + ".", this);
                configuredWeapon = null;
            }

            equipmentState.InstalledWeapons[i] = configuredWeapon;
            equipmentState.WeaponTimers[i] = 0f;
            equipmentState.RuntimeWeapons[i] = configuredWeapon != null
                ? new WeaponInstance(
                    configuredWeapon,
                    player.Transform,
                    i < equipmentState.WeaponMuzzles.Count ? equipmentState.WeaponMuzzles[i] : player.Transform,
                    CombatFaction.Player,
                    player.Transform.gameObject)
                : null;
        }

        RefreshWeaponVisuals(equipmentState.InstalledWeapons, equipmentState.WeaponMuzzles);

        for (int i = 0; i < equipmentState.InstalledModules.Count; i++)
        {
            ModuleDataSO moduleData = ship.startingModules != null && i < ship.startingModules.Count
                ? ship.startingModules[i]
                : null;
            equipmentState.InstalledModules[i] = moduleData;
        }

        equipmentState.OwnedModules.Clear();
        equipmentChanged?.Invoke(equipmentState);
    }

    private void ConfigurePlayerDamageReceiver()
    {
        if (player == null || player.Transform == null)
        {
            return;
        }

        ShipDamageReceiver receiver = player.Transform.GetComponent<ShipDamageReceiver>();
        if (receiver == null)
        {
            receiver = player.Transform.gameObject.AddComponent<ShipDamageReceiver>();
        }

        receiver.Initialize(
            CombatFaction.Player,
            ReadPlayerDurability,
            WritePlayerDurability);
        receiver.ConfigurePlayerProjectileDodge(
            playerProjectileDodgeEnabled,
            equipmentState != null && equipmentState.ShipData != null ? equipmentState.ShipData.projectileDodgeChance : playerProjectileDodgeChance,
            playerMissileDodgeMinDamageMultiplier,
            playerMissileDodgeMaxDamageMultiplier,
            equipmentState != null && equipmentState.ShipData != null ? equipmentState.ShipData.projectileDodgeCooldown : playerProjectileDodgeCooldown,
            equipmentState != null && equipmentState.ShipData != null ? equipmentState.ShipData.projectileDodgeCapacitorCost : 0f,
            player.ConsumeCapacitor);
        receiver.DamageApplied += OnPlayerDamageApplied;

        TeamMember teamMember = player.Transform.GetComponent<TeamMember>();
        if (teamMember == null)
        {
            teamMember = player.Transform.gameObject.AddComponent<TeamMember>();
        }

        teamMember.SetFaction(CombatFaction.Player);
        CombatLayerUtility.ApplyShipLayer(player.Transform.gameObject, CombatFaction.Player);

        player.DamageReceiver = receiver;
        player.TeamMember = teamMember;
    }

    private ShipDurabilityState ReadPlayerDurability()
    {
        return new ShipDurabilityState
        {
            MaxShield = player.MaxShield,
            Shield = player.Shield,
            MaxArmor = player.MaxArmor,
            Armor = player.Armor,
            MaxHull = player.MaxHull,
            Hull = player.Hull
        };
    }

    private void WritePlayerDurability(ShipDurabilityState state)
    {
        player.MaxShield = state.MaxShield;
        player.Shield = state.Shield;
        player.MaxArmor = state.MaxArmor;
        player.Armor = state.Armor;
        player.MaxHull = state.MaxHull;
        player.Hull = state.Hull;
    }

    private void OnPlayerDamageApplied(DamageInfo info, DamageResolutionResult result)
    {
        // A full dodge can zero out damage, but a projectile may still have contacted
        // the physical shield surface. Show its local hit response before early returns.
        if (player != null && player.ShieldVisual != null && (result.AppliedShieldDamage > 0f || info.HitShieldSurface))
        {
            player.ShieldVisual.PlayImpact(info.HitPoint, Mathf.Max(result.AppliedShieldDamage, info.HitShieldSurface ? 30f : 0f));
        }

        if (info.WasDodged &&
            result.AppliedShieldDamage <= 0f &&
            result.AppliedArmorDamage <= 0f &&
            result.AppliedHullDamage <= 0f)
        {
            if (player != null)
            {
                player.ThrusterPulse = Mathf.Max(player.ThrusterPulse, 0.65f);
                TriggerDodgeVisual(info.Direction);
            }

            combatLogMessage?.Invoke(ResolveDamageSourceName(info.Source), "player_dodge");
            return;
        }

        if (info.WasDodged && player != null)
        {
            player.ThrusterPulse = Mathf.Max(player.ThrusterPulse, 0.45f);
            TriggerDodgeVisual(info.Direction);
        }

        if (result.AppliedShieldDamage <= 0f && result.AppliedArmorDamage <= 0f && result.AppliedHullDamage <= 0f)
        {
            return;
        }
        int totalTaken = Mathf.RoundToInt(result.AppliedShieldDamage + result.AppliedArmorDamage + result.AppliedHullDamage);
        if (totalTaken > 0 && player != null && player.Transform != null)
        {
            Color inCol = (result.AppliedShieldDamage >= result.AppliedArmorDamage && result.AppliedShieldDamage >= result.AppliedHullDamage)
                ? new Color(0.36f, 0.80f, 1f, 1f)
                : (result.AppliedArmorDamage >= result.AppliedHullDamage ? new Color(1f, 0.80f, 0.18f, 1f) : new Color(1f, 0.30f, 0.28f, 1f));
            FloatingTextService.Spawn(player.Transform.position, "-" + totalTaken, inCol, 0.9f);
        }

        if (combatLogMessage != null)
        {
            string sourceName = ResolveDamageSourceName(info.Source);
            int totalDamage = Mathf.RoundToInt(Mathf.Max(0f, result.AppliedShieldDamage + result.AppliedArmorDamage + result.AppliedHullDamage));
            combatLogMessage(sourceName + "|" + totalDamage, "player_damage_in");
        }
    }

    private void TriggerDodgeVisual(Vector2 incomingDirection)
    {
        if (player == null)
        {
            return;
        }

        if (player.DodgePhysicalTimer > 0.05f || player.Transform == null)
        {
            return;
        }

        Vector2 incoming = incomingDirection.sqrMagnitude > 0.0001f ? incomingDirection.normalized : Vector2.up;
        Vector2 projectileNormal = new Vector2(-incoming.y, incoming.x);
        if (projectileNormal.sqrMagnitude <= 0.0001f)
        {
            projectileNormal = Vector2.right;
        }

        projectileNormal.Normalize();
        Vector2 dodgeDirection = projectileNormal * nextDodgeSide;
        nextDodgeSide *= -1;

        player.DodgeVisualDirection = dodgeDirection;
        player.DodgeVisualDuration = playerDodgeDuration;
        player.DodgeVisualDistance = playerDodgeVisualDistance;
        player.DodgeVisualTimer = player.DodgeVisualDuration;
        player.DodgePhysicalDirection = dodgeDirection;
        player.DodgePhysicalDuration = playerDodgeDuration;
        player.DodgePhysicalDistance = playerDodgePhysicalDistance;
        player.DodgePhysicalAppliedDistance = 0f;
        player.DodgePhysicalTimer = player.DodgePhysicalDuration;
    }

    private static string ResolveDamageSourceName(GameObject sourceObject)
    {
        if (sourceObject == null)
        {
            return "Попадание";
        }

        EnemyBaseLair baseLair = sourceObject.GetComponentInParent<EnemyBaseLair>();
        if (baseLair != null && !string.IsNullOrWhiteSpace(baseLair.name))
        {
            return baseLair.name;
        }

        return sourceObject.name;
    }

    private void ApplyShipVisualFromPrefab(ShipDataSO ship)
    {
        if (player == null || player.Transform == null)
        {
            return;
        }

        for (int i = player.Transform.childCount - 1; i >= 0; i--)
        {
            Transform child = player.Transform.GetChild(i);
            if (child != null && string.Equals(child.name, "PlayerVisual", StringComparison.Ordinal))
            {
                Destroy(child.gameObject);
            }
        }

        playerVisualInstance = null;

        player.BodyRenderer = null;
        player.AuraRenderer = null;
        player.ThrusterRenderer = null;
        player.VisualRoot = null;
        player.ShieldVisual = null;
        player.ThrusterEffect = null;

        if (ship == null || ship.shipPrefab == null)
        {
            Debug.LogError("PlayerShipController: у корабля '" + (ship != null ? ship.displayName : "null") + "' не назначен shipPrefab.", this);
            return;
        }

        playerVisualInstance = Instantiate(ship.shipPrefab, player.Transform);
        playerVisualInstance.name = "PlayerVisual";
        playerVisualInstance.transform.localPosition = Vector3.zero;
        playerVisualInstance.transform.localRotation = Quaternion.identity;
        float classScale = GetShipClassVisualScale(ship.shipClass) * Mathf.Clamp(ship.hullVisualScale, 0.4f, 2.2f);
        playerVisualInstance.transform.localScale = Vector3.one * classScale;

        ResolvePlayerVisualRenderers(playerVisualInstance.transform, out SpriteRenderer body, out SpriteRenderer aura, out SpriteRenderer thruster);
        if (body != null)
        {
            if (ship.hullSpriteOverride != null)
            {
                body.sprite = ship.hullSpriteOverride;
            }
            if (ship.accentColor.a > 0.01f)
            {
                body.color = Color.Lerp(Color.white, ship.accentColor, 0.28f);
            }
        }
        SpriteRenderer[] allRenderers = playerVisualInstance.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < allRenderers.Length; i++)
        {
            SpriteRenderer sr = allRenderers[i];
            if (sr == null) continue;
            string lower = sr.name.ToLowerInvariant();
            if (lower.Contains("booster") || lower.Contains("flame") || lower.Contains("thruster") || lower.Contains("engine"))
            {
                // Keep engine flames strictly behind the hull body (order 10)
                sr.sortingOrder = 6;
            }
            else if (sr.sortingOrder < 10)
            {
                sr.sortingOrder = 10;
            }
        }
        if (thruster != null) thruster.sortingOrder = 6;
        if (aura != null) aura.sortingOrder = 13;
        player.VisualRoot = playerVisualInstance.transform;
        player.BodyRenderer = body;
        player.AuraRenderer = aura;
        player.ThrusterRenderer = thruster;
        player.BaseBodyLocalRotation = body != null ? body.transform.localRotation : Quaternion.identity;
        player.BaseVisualRootLocalRotation = player.VisualRoot != null ? player.VisualRoot.localRotation : Quaternion.identity;
        player.BaseVisualRootLocalPosition = player.VisualRoot != null ? player.VisualRoot.localPosition : Vector3.zero;
        player.DodgeVisualTimer = 0f;
        player.DodgePhysicalTimer = 0f;
        player.DodgePhysicalAppliedDistance = 0f;
        player.DodgeVisualDirection = Vector2.right;
        player.DodgePhysicalDirection = Vector2.right;
        player.ThrusterEffect = EnsureThrusterEffect(playerVisualInstance);
        if (player.ThrusterEffect != null)
        {
            player.ThrusterEffect.ConfigureFromShipData(ship);
        }

        player.BaseBodyColor = body != null ? body.color : ship.accentColor;
        player.BaseAuraColor = aura != null && aura.color.a > 0.001f ? aura.color : ship.auraColor;
        player.ShieldVisual = EnsureShieldVisual(playerVisualInstance, player.AuraRenderer, player.BaseAuraColor, 0f);
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(playerVisualInstance, VolumetricSpritePreset.Ship);
    }

    private static ShipThrusterEffect EnsureThrusterEffect(GameObject shipObject)
    {
        if (shipObject == null)
        {
            return null;
        }

        ShipThrusterEffect effect = shipObject.GetComponent<ShipThrusterEffect>();
        if (effect == null)
        {
            effect = shipObject.AddComponent<ShipThrusterEffect>();
        }

        return effect;
    }

    private static void ResolvePlayerVisualRenderers(Transform visualRoot, out SpriteRenderer body, out SpriteRenderer aura, out SpriteRenderer thruster)
    {
        body = null;
        aura = null;
        thruster = null;
        SpriteRenderer shieldCandidate = null;
        SpriteRenderer auraCandidate = null;

        if (visualRoot == null)
        {
            return;
        }

        SpriteRenderer[] renderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            string lowerName = renderers[i].name.ToLowerInvariant();
            if (body == null && (lowerName.Contains("body") || lowerName.Contains("hull")))
            {
                body = renderers[i];
            }
            else if (shieldCandidate == null && lowerName.Contains("shield"))
            {
                shieldCandidate = renderers[i];
            }
            else if (auraCandidate == null && lowerName.Contains("aura"))
            {
                auraCandidate = renderers[i];
            }
            else if (thruster == null && (lowerName.Contains("thruster") || lowerName.Contains("engine")))
            {
                thruster = renderers[i];
            }
        }

        aura = shieldCandidate != null ? shieldCandidate : auraCandidate;

        if (body == null && renderers.Length > 0)
        {
            body = renderers[0];
        }
    }

    private void RebuildWeaponSlots(int weaponSlotCount)
    {
        int slotCount = Mathf.Max(0, weaponSlotCount);
        Transform prefabSlotsRoot = playerVisualInstance != null ? FindDirectChild(playerVisualInstance.transform, "WeaponSlots") : null;

        if (prefabSlotsRoot != null)
        {
            weaponSlotsRoot = prefabSlotsRoot;
            for (int i = 0; i < slotCount; i++)
            {
                Transform existingSlot = FindDirectChild(prefabSlotsRoot, "WeaponSlot_" + (i + 1));
                Transform prefabSlot;
                if (existingSlot != null)
                {
                    prefabSlot = FindMuzzleTransform(existingSlot, i);
                    if (prefabSlot == null) prefabSlot = EnsureWeaponMount(existingSlot, i);
                }
                else
                {
                    GameObject slotObject = new GameObject("WeaponSlot_" + (i + 1));
                    slotObject.transform.SetParent(prefabSlotsRoot, false);
                    slotObject.transform.localScale = Vector3.one * 0.4f;
                    slotObject.transform.localPosition = GetExtraWeaponHardpointLocalPosition(i);
                    slotObject.transform.localRotation = Quaternion.identity;
                    prefabSlot = EnsureWeaponMount(slotObject.transform, i);
                }

                if (i < equipmentState.WeaponMuzzles.Count)
                {
                    equipmentState.WeaponMuzzles[i] = prefabSlot != null ? prefabSlot : player.Transform;
                }
            }

            // Clear pre-baked turret visuals from any extra prefab slots beyond slotCount
            for (int extra = slotCount; extra < prefabSlotsRoot.childCount; extra++)
            {
                Transform extraChild = prefabSlotsRoot.GetChild(extra);
                if (extraChild == null) continue;
                GameObject stale = FindExistingWeaponVisual(extraChild);
                if (stale != null) Destroy(stale);
                for (int k = 0; k < extraChild.childCount; k++)
                {
                    GameObject nestedStale = FindExistingWeaponVisual(extraChild.GetChild(k));
                    if (nestedStale != null) Destroy(nestedStale);
                }
            }

            return;
        }

        if (weaponSlotsRoot == null || weaponSlotsRoot == prefabSlotsRoot)
        {
            weaponSlotsRoot = new GameObject("WeaponSlots").transform;
            Transform slotsParent = player != null && player.VisualRoot != null ? player.VisualRoot : player.Transform;
            weaponSlotsRoot.SetParent(slotsParent, false);
        }

        for (int i = 0; i < slotCount; i++)
        {
            Transform slotTransform = FindDirectChild(weaponSlotsRoot, "WeaponSlot_" + (i + 1));
            if (slotTransform == null)
            {
                GameObject slotObject = new GameObject("WeaponSlot_" + (i + 1));
                slotObject.transform.SetParent(weaponSlotsRoot, false);
                slotTransform = slotObject.transform;
            }

            float lerp = slotCount <= 1 ? 0.5f : i / (float)(slotCount - 1);
            float x = Mathf.Lerp(-0.38f, 0.38f, lerp);
            float y = Mathf.Lerp(0.58f, 0.66f, 1f - Mathf.Abs(lerp - 0.5f) * 2f);
            slotTransform.localPosition = new Vector3(x, y, 0f);
            slotTransform.localRotation = Quaternion.identity;
            Transform muzzleTransform = EnsureWeaponMount(slotTransform, i);

            if (i < equipmentState.WeaponMuzzles.Count)
            {
                equipmentState.WeaponMuzzles[i] = muzzleTransform != null ? muzzleTransform : slotTransform;
            }
        }
    }

    private static Transform EnsureWeaponMount(Transform slotTransform, int index)
    {
        if (slotTransform == null)
        {
            return null;
        }

        string mountName = "WeaponMount_" + (index + 1);
        Transform mountTransform = FindDirectChild(slotTransform, mountName);
        if (mountTransform == null)
        {
            GameObject mountObject = new GameObject(mountName);
            mountObject.transform.SetParent(slotTransform, false);
            mountTransform = mountObject.transform;
        }

        Transform muzzleTransform = FindDirectChild(mountTransform, "Muzzle");
        if (muzzleTransform == null)
        {
            GameObject muzzleObject = new GameObject("Muzzle");
            muzzleObject.transform.SetParent(mountTransform, false);
            muzzleTransform = muzzleObject.transform;
        }

        // Muzzle должен быть вынесен вперёд от pivot, иначе выстрел выглядит как из центра крепления.
        muzzleTransform.localPosition = Vector3.up * RuntimeMuzzleForwardOffset;
        muzzleTransform.localRotation = Quaternion.identity;
        return muzzleTransform;
    }

    private static bool CanShipUseWeapon(ShipDataSO shipData, WeaponDataSO weaponData)
    {
        if (shipData == null || weaponData == null)
        {
            return false;
        }

        return GetShipClassRank(shipData.shipClass) >= GetShipClassRank(weaponData.requiredClass) &&
               IsWeaponModeAllowed(shipData.allowedWeaponMode, weaponData.fireMode);
    }

    private static bool IsWeaponModeAllowed(ShipWeaponModeRestriction restriction, FireMode fireMode)
    {
        switch (restriction)
        {
            case ShipWeaponModeRestriction.Projectile: return fireMode == FireMode.Projectile;
            case ShipWeaponModeRestriction.Hitscan: return fireMode == FireMode.Hitscan;
            case ShipWeaponModeRestriction.Beam: return fireMode == FireMode.Beam;
            case ShipWeaponModeRestriction.Missile: return fireMode == FireMode.Missile;
            default: return true;
        }
    }

    private static int GetShipClassRank(ShipClass shipClass)
    {
        switch (shipClass)
        {
            case ShipClass.Light: return 0;
            case ShipClass.Medium: return 1;
            case ShipClass.Destroyer: return 2;
            case ShipClass.Heavy: return 3;
            case ShipClass.Dreadnought: return 4;
            default: return 0;
        }
    }

    private static Vector3 GetExtraWeaponHardpointLocalPosition(int index)
    {
        switch (index)
        {
            case 1: return new Vector3(-0.46f, 0.85f, 0f);
            case 2: return new Vector3( 0.46f, 0.85f, 0f);
            case 3: return new Vector3(-0.56f, 0.15f, 0f);
            case 4: return new Vector3( 0.56f, 0.15f, 0f);
            case 5: return new Vector3(-0.58f, -0.35f, 0f);
            case 6: return new Vector3( 0.58f, -0.35f, 0f);
            case 7: return new Vector3( 0.00f, 0.55f, 0f);
            case 8: return new Vector3(-0.34f, -0.60f, 0f);
            case 9: return new Vector3( 0.34f, -0.60f, 0f);
            default:
                int pair = Mathf.Max(0, (index - 10) / 2);
                float side = (index % 2 == 0) ? -1f : 1f;
                return new Vector3(side * (0.44f + pair * 0.16f), -0.48f - pair * 0.18f, 0f);
        }
    }

    private static float GetShipClassVisualScale(ShipClass shipClass)
    {
        switch (shipClass)
        {
            case ShipClass.Light: return 0.88f;
            case ShipClass.Medium: return 1.06f;
            case ShipClass.Destroyer: return 1.18f;
            case ShipClass.Heavy: return 1.32f;
            case ShipClass.Dreadnought: return 1.52f;
            default: return 1f;
        }
    }

    private static void RefreshWeaponVisuals(List<WeaponDataSO> weapons, List<Transform> muzzles)
    {
        if (muzzles == null)
        {
            return;
        }

        for (int i = 0; i < muzzles.Count; i++)
        {
            WeaponDataSO weapon = weapons != null && i < weapons.Count ? weapons[i] : null;
            AttachWeaponVisual(weapon, muzzles[i]);
        }
    }

    private static void AttachWeaponVisual(WeaponDataSO weapon, Transform muzzleTransform)
    {
        Transform mountTransform = GetWeaponMountTransform(muzzleTransform);
        if (mountTransform == null)
        {
            return;
        }

        GameObject firstExisting = FindExistingWeaponVisual(mountTransform);
        PrefabWeaponVisualPose prefabPose = PrefabWeaponVisualPose.CaptureIfMissing(mountTransform, firstExisting, muzzleTransform);

        while (true)
        {
            GameObject existingVisual = FindExistingWeaponVisual(mountTransform);
            if (existingVisual == null) break;
            existingVisual.name = "WeaponVisualDestroyed";
            Destroy(existingVisual);
        }

        if (weapon == null || weapon.visualPrefab == null)
        {
            return;
        }

        if (weapon.projectilePrefab != null && weapon.visualPrefab == weapon.projectilePrefab)
        {
            return;
        }

        GameObject visual = Instantiate(weapon.visualPrefab, mountTransform);
        visual.name = "WeaponVisualInstance";
        visual.transform.localPosition = prefabPose != null ? prefabPose.LocalPosition : Vector3.zero;
        visual.transform.localRotation = weapon.visualPrefab.transform.localRotation;
        visual.transform.localScale = prefabPose != null ? prefabPose.LocalScale : Vector3.one;

        SpriteRenderer[] visualRenderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
        for (int r = 0; r < visualRenderers.Length; r++)
        {
            if (visualRenderers[r] != null && visualRenderers[r].sortingOrder < 12)
            {
                // Leave room at 11 for WeaponDropShadow2D strictly above player hull (10).
                visualRenderers[r].sortingOrder = visualRenderers[r].name == "WeaponShadow" ? 11 : 12;
            }
        }
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(visual, VolumetricSpritePreset.Ship);
        if (weapon != null && (
            weapon.name.IndexOf("Lightning", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            weapon.name.IndexOf("Tesla", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            weapon.name.IndexOf("Shock", System.StringComparison.OrdinalIgnoreCase) >= 0))
        {
            if (visual.GetComponent<TeslaCoilSparkVfx>() == null)
            {
                visual.AddComponent<TeslaCoilSparkVfx>();
            }
        }
    }

    private static Transform GetWeaponMountTransform(Transform muzzleTransform)
    {
        if (muzzleTransform == null)
        {
            return null;
        }

        return muzzleTransform.parent != null ? muzzleTransform.parent : muzzleTransform;
    }

    private static GameObject FindExistingWeaponVisual(Transform mountTransform)
    {
        if (mountTransform == null)
        {
            return null;
        }

        for (int i = 0; i < mountTransform.childCount; i++)
        {
            Transform child = mountTransform.GetChild(i);
            if (string.Equals(child.name, "WeaponVisualInstance", StringComparison.OrdinalIgnoreCase))
            {
                return child.gameObject;
            }
        }

        return null;
    }

    private static Transform FindWeaponMuzzle(Transform root, int index)
    {
        if (root == null)
        {
            return null;
        }

        Transform slotsRoot = FindDirectChild(root, "WeaponSlots");
        if (slotsRoot == null)
        {
            slotsRoot = root;
        }

        Transform indexedSlot = FindDirectChild(slotsRoot, "WeaponSlot_" + (index + 1));
        if (indexedSlot != null)
        {
            Transform muzzle = FindMuzzleTransform(indexedSlot, index);
            return muzzle != null ? muzzle : EnsureWeaponMount(indexedSlot, index);
        }

        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string name = children[i].name;
            if (name.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("weaponslot", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return children[i];
            }
        }

        return root;
    }

    private static Transform FindMuzzleTransform(Transform slot, int index)
    {
        if (slot == null)
        {
            return null;
        }

        string indexedMountName = "WeaponMount_" + (index + 1);
        Transform indexedMount = FindDirectChild(slot, indexedMountName);
        if (indexedMount != null)
        {
            Transform indexedMountMuzzle = FindDirectChild(indexedMount, "Muzzle");
            if (indexedMountMuzzle != null)
            {
                return indexedMountMuzzle;
            }
        }

        Transform directMuzzle = FindDirectChild(slot, "Muzzle");
        if (directMuzzle != null)
        {
            return directMuzzle;
        }

        Transform[] children = slot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string childName = children[i].name;
            if (childName.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("firepoint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("projectileorigin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return children[i];
            }
        }

        return null;
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName))
        {
            return null;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (string.Equals(child.name, childName, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

    private ShipShieldVisual EnsureShieldVisual(GameObject owner, SpriteRenderer renderer, Color baseColor, float pulseOffset)
    {
        if (owner == null || renderer == null)
        {
            return null;
        }

        ShipShieldVisual shieldVisual = owner.GetComponentInChildren<ShipShieldVisual>(true);
        if (shieldVisual == null)
        {
            shieldVisual = owner.AddComponent<ShipShieldVisual>();
        }

        shieldVisual.ConfigureStationStyle(false);
        shieldVisual.Initialize(renderer, shieldHitMaterial, shieldFallbackSprite, baseColor, pulseOffset);
        return shieldVisual;
    }
}





