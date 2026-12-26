using UnityEngine;

public partial class SpaceCombatSceneController
{
    public void SetLoadoutEnergyDistribution(float weaponShare, float shieldShare, float engineShare)
    {
        if (playerShipController != null)
        {
            playerShipController.SetEnergyDistribution(weaponShare, shieldShare, engineShare);
            return;
        }

        equipmentState.SetEnergyDistribution(weaponShare, shieldShare, engineShare);
        NotifyEquipmentStateChanged();
    }

    public void ResetLoadoutEnergyDistribution()
    {
        SetLoadoutEnergyDistribution(1f, 1f, 1f);
    }

    public void AddModuleToInventory(ModuleDataSO module)
    {
        if (module == null)
        {
            return;
        }

        if (playerShipController != null)
        {
            playerShipController.AddOwnedModule(module);
            return;
        }

        PlaceOwnedModule(equipmentState.OwnedModules, module, -1);
        NotifyEquipmentStateChanged();
    }

    public bool TryEquipOwnedModule(int ownedIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || ownedIndex < 0 || ownedIndex >= state.OwnedModules.Count)
        {
            return false;
        }

        ModuleDataSO module = state.OwnedModules[ownedIndex];
        if (module == null)
        {
            return false;
        }

        int maxModuleSlots = state.ShipData != null ? Mathf.Max(1, state.ShipData.moduleSlotCount) : 4;
        int targetSlot = WeaponGridLayout.FindFirstFreeModuleSlot(state.InstalledModules, maxModuleSlots, module);
        if (targetSlot < 0 || targetSlot >= maxModuleSlots)
        {
            return false;
        }

        return TryEquipOwnedModule(ownedIndex, targetSlot);
    }

    public bool TryEquipOwnedModule(int ownedIndex, int slotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || ownedIndex < 0 || ownedIndex >= state.OwnedModules.Count || slotIndex < 0)
        {
            return false;
        }

        int maxModuleSlots = state.ShipData != null ? Mathf.Max(1, state.ShipData.moduleSlotCount) : 4;
        ModuleDataSO module = state.OwnedModules[ownedIndex];
        if (module == null)
        {
            return false;
        }

        int normalizedSlot = WeaponGridLayout.NormalizeModuleDropRootIndex(slotIndex, module, maxModuleSlots);
        if (normalizedSlot < 0 || normalizedSlot >= maxModuleSlots)
        {
            return false;
        }

        EnsureModuleSlotCapacity(state, maxModuleSlots - 1);

        if (WeaponGridLayout.CanPlaceModuleAt(state.InstalledModules, maxModuleSlots, normalizedSlot, module))
        {
            state.OwnedModules[ownedIndex] = null;
            state.InstalledModules[normalizedSlot] = module;
            NotifyEquipmentStateChanged();
            return true;
        }

        if (module.TotalSlotCount == 1 && normalizedSlot < state.InstalledModules.Count)
        {
            int[] owners = new int[maxModuleSlots];
            WeaponGridLayout.BuildModuleSlotOccupancyMap(state.InstalledModules, maxModuleSlots, owners);
            int owner = owners[normalizedSlot];
            if (owner == normalizedSlot && state.InstalledModules[normalizedSlot] != null && state.InstalledModules[normalizedSlot].TotalSlotCount == 1)
            {
                ModuleDataSO replaced = state.InstalledModules[normalizedSlot];
                state.OwnedModules[ownedIndex] = null;
                state.InstalledModules[normalizedSlot] = module;
                PlaceOwnedModule(state.OwnedModules, replaced, ownedIndex, state.OwnedWeapons);
                NotifyEquipmentStateChanged();
                return true;
            }
        }

        return false;
    }

    public bool TryUnequipModule(int slotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || slotIndex < 0)
        {
            return false;
        }

        EnsureModuleSlotCapacity(state, slotIndex);

        ModuleDataSO module = state.InstalledModules[slotIndex];
        if (module == null)
        {
            return false;
        }

        int freeIdx = WeaponGridLayout.FindFirstFreeModuleInventorySpot(
            state.OwnedModules, state.OwnedWeapons, module,
            ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);
        if (freeIdx < 0)
        {
            return false;
        }

        state.InstalledModules[slotIndex] = null;
        EnsureOwnedInventoryCapacity(state.OwnedModules, freeIdx);
        state.OwnedModules[freeIdx] = module;
        NotifyEquipmentStateChanged();
        return true;
    }

    public bool TryUnequipModuleToInventory(int slotIndex, int ownedIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || slotIndex < 0)
        {
            return false;
        }

        EnsureModuleSlotCapacity(state, slotIndex);

        ModuleDataSO module = state.InstalledModules[slotIndex];
        if (module == null)
        {
            return false;
        }

        int normalizedInv = WeaponGridLayout.NormalizeModuleInventoryDropRootIndex(
            ownedIndex, module, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);
        if (WeaponGridLayout.CanPlaceModuleInInventory(
                state.OwnedModules, state.OwnedWeapons, normalizedInv, module,
                ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows))
        {
            state.InstalledModules[slotIndex] = null;
            EnsureOwnedInventoryCapacity(state.OwnedModules, normalizedInv);
            state.OwnedModules[normalizedInv] = module;
            NotifyEquipmentStateChanged();
            return true;
        }

        state.InstalledModules[slotIndex] = null;
        PlaceOwnedModule(state.OwnedModules, module, -1, state.OwnedWeapons);
        NotifyEquipmentStateChanged();
        return true;
    }

    public bool TrySwapInstalledModules(int fromSlotIndex, int toSlotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null ||
            fromSlotIndex < 0 ||
            toSlotIndex < 0 ||
            fromSlotIndex == toSlotIndex)
        {
            return false;
        }

        int maxModuleSlots = state.ShipData != null ? Mathf.Max(1, state.ShipData.moduleSlotCount) : Mathf.Max(fromSlotIndex, toSlotIndex) + 1;
        EnsureModuleSlotCapacity(state, Mathf.Max(maxModuleSlots - 1, Mathf.Max(fromSlotIndex, toSlotIndex)));

        ModuleDataSO fromModule = state.InstalledModules[fromSlotIndex];
        ModuleDataSO toModule = state.InstalledModules[toSlotIndex];
        if (fromModule == null && toModule == null)
        {
            return false;
        }

        if (fromModule != null && toModule == null)
        {
            int normalizedTo = WeaponGridLayout.NormalizeModuleDropRootIndex(toSlotIndex, fromModule, maxModuleSlots);
            if (normalizedTo == fromSlotIndex) return false;
            if (WeaponGridLayout.CanPlaceModuleAt(state.InstalledModules, maxModuleSlots, normalizedTo, fromModule, fromSlotIndex))
            {
                state.InstalledModules[fromSlotIndex] = null;
                state.InstalledModules[normalizedTo] = fromModule;
                NotifyEquipmentStateChanged();
                return true;
            }
            return false;
        }

        if (fromModule != null && toModule != null && fromModule.TotalSlotCount == 1 && toModule.TotalSlotCount == 1)
        {
            state.InstalledModules[fromSlotIndex] = toModule;
            state.InstalledModules[toSlotIndex] = fromModule;
            NotifyEquipmentStateChanged();
            return true;
        }

        return false;
    }

    public bool TryMoveOwnedModule(int fromOwnedIndex, int toOwnedIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null ||
            fromOwnedIndex < 0 ||
            fromOwnedIndex >= state.OwnedModules.Count)
        {
            return false;
        }

        ModuleDataSO fromModule = state.OwnedModules[fromOwnedIndex];
        if (fromModule == null)
        {
            return false;
        }

        int targetIndex = WeaponGridLayout.NormalizeModuleInventoryDropRootIndex(
            Mathf.Max(0, toOwnedIndex), fromModule,
            ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);
        if (fromOwnedIndex == targetIndex || targetIndex >= ShipEquipmentState.InventoryCapacity)
        {
            return false;
        }

        if (WeaponGridLayout.CanPlaceModuleInInventory(
                state.OwnedModules, state.OwnedWeapons, targetIndex, fromModule,
                ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows, fromOwnedIndex))
        {
            EnsureOwnedInventoryCapacity(state.OwnedModules, targetIndex);
            state.OwnedModules[fromOwnedIndex] = null;
            state.OwnedModules[targetIndex] = fromModule;
            NotifyEquipmentStateChanged();
            return true;
        }

        if (fromModule.TotalSlotCount == 1 && targetIndex < state.OwnedModules.Count)
        {
            ModuleDataSO targetModule = state.OwnedModules[targetIndex];
            if (targetModule != null && targetModule.TotalSlotCount == 1)
            {
                state.OwnedModules[targetIndex] = fromModule;
                state.OwnedModules[fromOwnedIndex] = targetModule;
                NotifyEquipmentStateChanged();
                return true;
            }
        }

        return false;
    }
public bool TrySwapInstalledWeapons(int fromSlotIndex, int toSlotIndex)
    {
        if (playerShipController != null)
        {
            return playerShipController.SwapInstalledWeapons(fromSlotIndex, toSlotIndex);
        }

        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null ||
            fromSlotIndex < 0 ||
            toSlotIndex < 0 ||
            fromSlotIndex == toSlotIndex)
        {
            return false;
        }

        EnsureWeaponSlotCapacity(state, Mathf.Max(fromSlotIndex, toSlotIndex));

        WeaponDataSO fromWeapon = state.InstalledWeapons[fromSlotIndex];
        WeaponDataSO toWeapon = state.InstalledWeapons[toSlotIndex];
        if (fromWeapon == null && toWeapon == null)
        {
            return false;
        }

        state.InstalledWeapons[fromSlotIndex] = toWeapon;
        state.InstalledWeapons[toSlotIndex] = fromWeapon;
        if (fromSlotIndex < state.RuntimeWeapons.Count)
        {
            state.RuntimeWeapons[fromSlotIndex] = null;
        }

        if (toSlotIndex < state.RuntimeWeapons.Count)
        {
            state.RuntimeWeapons[toSlotIndex] = null;
        }

        if (fromSlotIndex < state.WeaponTimers.Count)
        {
            state.WeaponTimers[fromSlotIndex] = 0f;
        }

        if (toSlotIndex < state.WeaponTimers.Count)
        {
            state.WeaponTimers[toSlotIndex] = 0f;
        }

        NotifyEquipmentStateChanged();
        return true;
    }

    public bool TryUnequipWeaponToInventory(int weaponSlotIndex, int targetInventoryIndex = -1)
    {
        return playerShipController != null && playerShipController.UnequipWeaponToInventory(weaponSlotIndex, targetInventoryIndex);
    }

    public bool TryEquipOwnedWeapon(int ownedWeaponIndex, int targetWeaponSlot = -1)
    {
        return playerShipController != null && playerShipController.EquipOwnedWeapon(ownedWeaponIndex, targetWeaponSlot);
    }

    public bool TryMoveOwnedWeapon(int fromOwnedIndex, int toOwnedIndex)
    {
        return playerShipController != null && playerShipController.MoveOwnedWeapon(fromOwnedIndex, toOwnedIndex);
    }

    public bool TryDestroyOwnedWeapon(int ownedIndex)
    {
        return playerShipController != null && playerShipController.DestroyOwnedWeapon(ownedIndex);
    }

    public bool TryDestroyOwnedModule(int ownedIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || ownedIndex < 0 || ownedIndex >= state.OwnedModules.Count)
        {
            return false;
        }

        if (state.OwnedModules[ownedIndex] == null)
        {
            return false;
        }

        state.OwnedModules[ownedIndex] = null;
        NotifyEquipmentStateChanged();
        return true;
    }

public bool TryDestroyInstalledWeapon(int slotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || slotIndex < 0)
        {
            return false;
        }

        if (playerShipController != null)
        {
            return playerShipController.DestroyInstalledWeapon(slotIndex);
        }

        EnsureWeaponSlotCapacity(state, slotIndex);

        if (state.InstalledWeapons[slotIndex] == null)
        {
            return false;
        }

        state.InstalledWeapons[slotIndex] = null;
        if (slotIndex < state.RuntimeWeapons.Count)
        {
            state.RuntimeWeapons[slotIndex] = null;
        }

        if (slotIndex < state.WeaponTimers.Count)
        {
            state.WeaponTimers[slotIndex] = 0f;
        }

        NotifyEquipmentStateChanged();
        return true;
    }

public bool TryDestroyInstalledModule(int slotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || slotIndex < 0)
        {
            return false;
        }

        EnsureModuleSlotCapacity(state, slotIndex);

        if (state.InstalledModules[slotIndex] == null)
        {
            return false;
        }

        state.InstalledModules[slotIndex] = null;
        NotifyEquipmentStateChanged();
        return true;
    }

    public bool HasEquipmentMenu()
    {
        return moduleInventoryPanelController != null;
    }

    public void OpenLegacyRpgInventory()
    {
        if (moduleInventoryPanelController != null)
        {
            CloseAlliedBaseInteractionMenu();
            moduleInventoryPanelController.SetVisible(true);
        }
    }

    public ShipBayGodOfWeaponsUI EnsureShipBayUi()
    {
        ShipBayGodOfWeaponsUI bay = GetComponent<ShipBayGodOfWeaponsUI>();
        if (bay == null)
        {
            bay = gameObject.AddComponent<ShipBayGodOfWeaponsUI>();
            bay.Initialize(this);
        }
        return bay;
    }

    public void ShowEquipmentMenu(bool show)
    {
        if (!enableLegacyRpgInventory)
        {
            if (show) CloseAlliedBaseInteractionMenu();
            EnsureShipBayUi().SetOpen(show);
            return;
        }

        if (moduleInventoryPanelController != null)
        {
            if (show)
            {
                CloseAlliedBaseInteractionMenu();
            }

            moduleInventoryPanelController.SetVisible(show);
            return;
        }

        if (show)
        {
            CloseAlliedBaseInteractionMenu();
        }

        if (!show)
        {
            equipmentMenuOpen = false;
            return;
        }

        equipmentMenuOpen = true;
    }

    public void ToggleEquipmentMenu()
    {
        if (!enableLegacyRpgInventory)
        {
            CloseAlliedBaseInteractionMenu();
            EnsureShipBayUi().Toggle();
            return;
        }

        if (moduleInventoryPanelController != null)
        {
            CloseAlliedBaseInteractionMenu();
            moduleInventoryPanelController.ToggleVisible();
            return;
        }

        ShowEquipmentMenu(!equipmentMenuOpen);
    }

    public bool IsEquipmentMenuOpen()
    {
        ShipBayGodOfWeaponsUI bay = GetComponent<ShipBayGodOfWeaponsUI>();
        if (bay != null && bay.IsOpen) return true;
        return equipmentMenuOpen;
    }

    public void SetEquipmentMenuOpenState(bool open)
    {
        equipmentMenuOpen = open;
        if (open)
        {
            suppressPointerMovementUntilRelease = true;
            if (player != null)
            {
                player.MoveCommandActive = false;
                player.Velocity = Vector2.zero;
            }
        }
        else
        {
            suppressPointerMovementUntilRelease = true;
        }
    }

    private static int FindFirstEmptyModuleSlot(ShipEquipmentState state)
    {
        if (state == null)
        {
            return -1;
        }

        for (int i = 0; i < state.InstalledModules.Count; i++)
        {
            if (state.InstalledModules[i] == null)
            {
                return i;
            }
        }

        return -1;
    }

    private static void EnsureModuleSlotCapacity(ShipEquipmentState state, int targetIndex)
    {
        if (state == null || targetIndex < 0 || state.InstalledModules == null)
        {
            return;
        }

        while (state.InstalledModules.Count <= targetIndex)
        {
            state.InstalledModules.Add(null);
        }
    }

    private static void EnsureWeaponSlotCapacity(ShipEquipmentState state, int targetIndex)
    {
        if (state == null || targetIndex < 0 ||
            state.InstalledWeapons == null ||
            state.RuntimeWeapons == null ||
            state.WeaponTimers == null ||
            state.WeaponMuzzles == null)
        {
            return;
        }

        while (state.InstalledWeapons.Count <= targetIndex)
        {
            state.InstalledWeapons.Add(null);
        }

        while (state.RuntimeWeapons.Count <= targetIndex)
        {
            state.RuntimeWeapons.Add(null);
        }

        while (state.WeaponTimers.Count <= targetIndex)
        {
            state.WeaponTimers.Add(0f);
        }

        while (state.WeaponMuzzles.Count <= targetIndex)
        {
            state.WeaponMuzzles.Add(null);
        }
    }


        private static void PlaceOwnedModule(System.Collections.Generic.List<ModuleDataSO> ownedModules, ModuleDataSO module, int preferredIndex, System.Collections.Generic.IReadOnlyList<WeaponDataSO> ownedWeapons = null)
    {
        if (ownedModules == null || module == null)
        {
            return;
        }

        if (preferredIndex >= 0 &&
            WeaponGridLayout.CanPlaceModuleInInventory(ownedModules, ownedWeapons, preferredIndex, module, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows))
        {
            EnsureOwnedInventoryCapacity(ownedModules, preferredIndex);
            ownedModules[preferredIndex] = module;
            return;
        }

        int freeIndex = WeaponGridLayout.FindFirstFreeModuleInventorySpot(ownedModules, ownedWeapons, module, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows);
        if (freeIndex >= 0)
        {
            EnsureOwnedInventoryCapacity(ownedModules, freeIndex);
            ownedModules[freeIndex] = module;
            return;
        }

        ownedModules.Add(module);
    }
private static int FindFirstEmptyOwnedSlot(System.Collections.Generic.List<ModuleDataSO> ownedModules)
    {
        if (ownedModules == null)
        {
            return -1;
        }

        for (int i = 0; i < ownedModules.Count; i++)
        {
            if (ownedModules[i] == null)
            {
                return i;
            }
        }

        return -1;
    }

    private static void EnsureOwnedInventoryCapacity(System.Collections.Generic.List<ModuleDataSO> ownedModules, int targetIndex)
    {
        if (ownedModules == null || targetIndex < 0)
        {
            return;
        }

        while (ownedModules.Count <= targetIndex)
        {
            ownedModules.Add(null);
        }
    }
}
