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

        equipmentState.OwnedModules.Add(module);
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

        int targetSlot = FindFirstEmptyModuleSlot(state);
        if (targetSlot < 0)
        {
            targetSlot = 0;
        }

        return TryEquipOwnedModule(ownedIndex, targetSlot);
    }

    public bool TryEquipOwnedModule(int ownedIndex, int slotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || ownedIndex < 0 || ownedIndex >= state.OwnedModules.Count)
        {
            return false;
        }

        if (slotIndex < 0 || slotIndex >= state.InstalledModules.Count)
        {
            return false;
        }

        ModuleDataSO module = state.OwnedModules[ownedIndex];
        if (module == null)
        {
            return false;
        }

        ModuleDataSO replacedModule = state.InstalledModules[slotIndex];
        state.OwnedModules.RemoveAt(ownedIndex);
        state.InstalledModules[slotIndex] = module;
        if (replacedModule != null)
        {
            state.OwnedModules.Add(replacedModule);
        }

        NotifyEquipmentStateChanged();
        return true;
    }

    public bool TryUnequipModule(int slotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || slotIndex < 0 || slotIndex >= state.InstalledModules.Count)
        {
            return false;
        }

        ModuleDataSO module = state.InstalledModules[slotIndex];
        if (module == null)
        {
            return false;
        }

        state.InstalledModules[slotIndex] = null;
        state.OwnedModules.Add(module);
        NotifyEquipmentStateChanged();
        return true;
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

        state.OwnedModules.RemoveAt(ownedIndex);
        NotifyEquipmentStateChanged();
        return true;
    }

    public bool TryDestroyInstalledWeapon(int slotIndex)
    {
        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || slotIndex < 0 || slotIndex >= state.InstalledWeapons.Count)
        {
            return false;
        }

        if (playerShipController != null)
        {
            return playerShipController.DestroyInstalledWeapon(slotIndex);
        }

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
        if (state == null || slotIndex < 0 || slotIndex >= state.InstalledModules.Count)
        {
            return false;
        }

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

    public void ShowEquipmentMenu(bool show)
    {
        if (moduleInventoryPanelController != null)
        {
            moduleInventoryPanelController.SetVisible(show);
        }
    }

    public void ToggleEquipmentMenu()
    {
        if (moduleInventoryPanelController != null)
        {
            moduleInventoryPanelController.ToggleVisible();
            return;
        }

        ShowEquipmentMenu(!equipmentMenuOpen);
    }

    public bool IsEquipmentMenuOpen()
    {
        return equipmentMenuOpen;
    }

    public void SetEquipmentMenuOpenState(bool open)
    {
        equipmentMenuOpen = open;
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
}
