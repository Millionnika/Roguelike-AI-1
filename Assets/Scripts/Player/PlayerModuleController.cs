using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SpaceFrontier.Player;

[DisallowMultipleComponent]
public sealed class PlayerModuleController : MonoBehaviour
{
    [Header("РњРѕРґСѓР»Рё РёРіСЂРѕРєР°")]
    [Tooltip("РџР°РЅРµР»СЊ СЃР»РѕС‚РѕРІ РјРѕРґСѓР»РµР№ Р±РѕРµРІРѕРіРѕ HUD. РњРѕР¶РµС‚ Р±С‹С‚СЊ РЅР°Р·РЅР°С‡РµРЅР° РёР· authored HUD РёР»Рё СЃРѕР·РґР°РЅР° runtime-fallback.")]
    [SerializeField] private RectTransform modulePanelRect;

    private readonly List<ModuleState> modules = new List<ModuleState>();

    private PlayerShip player;
    private Func<string, string> localize;
    private Action<string, string> logMessage;
    private Action<ModuleState> updateModuleVisual;
    private Action refreshEquipmentUi;
    private Func<ModuleState, bool> activateShipAbility;
    private bool autopilotCombatModulesEnabled;

    internal List<ModuleState> Modules => modules;
    internal IReadOnlyList<ModuleState> ReadOnlyModules => modules;

    internal void Initialize(
        Func<string, string> localizeCallback,
        Action<string, string> logMessageCallback,
        Action<ModuleState> updateModuleVisualCallback,
        Action refreshEquipmentUiCallback,
        Func<ModuleState, bool> activateShipAbilityCallback = null)
    {
        localize = localizeCallback;
        logMessage = logMessageCallback;
        updateModuleVisual = updateModuleVisualCallback;
        refreshEquipmentUi = refreshEquipmentUiCallback;
        activateShipAbility = activateShipAbilityCallback;
    }

    public void SetPlayer(PlayerShip newPlayer)
    {
        player = newPlayer;
    }

    public void CreateModules(int moduleSlotCount, ShipDataSO ship)
    {
        modules.Clear();
        bool hasShipAbility = ship != null && ship.shipAbility != ShipAbilityType.None;
        int supportedSlots = Mathf.Clamp(Mathf.Max(1, moduleSlotCount + (hasShipAbility ? 1 : 0)), 1, 4);
        WeaponDataSO primaryWeapon = GetPrimaryWeapon(ship);
        modules.Add(CreateWeaponModule(primaryWeapon));

        if (supportedSlots > 1)
        {
            modules.Add(CreateShieldRepModule());
        }

        if (supportedSlots > 2)
        {
            modules.Add(CreateArmorRepModule());
        }

        if (supportedSlots > 3)
        {
            if (hasShipAbility)
            {
                modules.Add(CreateShipAbilityModule(ship));
            }
            else
            {
                modules.Add(CreateAfterburnerModule());
            }
        }

        BindModuleSlots();
    }

    public void ResetModules()
    {
        autopilotCombatModulesEnabled = false;
        for (int i = 0; i < modules.Count; i++)
        {
            modules[i].Active = false;
            modules[i].WeaponTimer = 0f;
            modules[i].CooldownRemaining = 0f;
            modules[i].EffectRemaining = 0f;
            if (modules[i].Type == ModuleType.Afterburner && player != null)
            {
                player.SpeedMultiplier = 1f;
            }
            updateModuleVisual?.Invoke(modules[i]);
        }

        refreshEquipmentUi?.Invoke();
    }

    public void ToggleModule(int index)
    {
        if (index < 0 || index >= modules.Count)
        {
            return;
        }

        ModuleState module = modules[index];
        if (module.Type == ModuleType.ShipAbility)
        {
            TryActivateShipAbility(module);
            return;
        }

        if (module.Type == ModuleType.Weapon)
        {
            module.Active = !module.Active;

            updateModuleVisual?.Invoke(module);
            logMessage?.Invoke(module.Name + (module.Active ? Localize("log_module_on") : Localize("log_module_off")), "info");
            return;
        }

        TryActivateBurstModule(module, false);
    }

    public void TickCooldowns(float deltaTime)
    {
        if (deltaTime <= 0f)
        {
            return;
        }

        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module == null)
            {
                continue;
            }

            if (module.CooldownRemaining > 0f)
            {
                module.CooldownRemaining = Mathf.Max(0f, module.CooldownRemaining - deltaTime);
                updateModuleVisual?.Invoke(module);
            }

            if (module.EffectRemaining > 0f)
            {
                module.EffectRemaining = Mathf.Max(0f, module.EffectRemaining - deltaTime);
                if (module.EffectRemaining <= 0f)
                {
                    module.Active = false;
                    if (module.Type == ModuleType.Afterburner && player != null)
                    {
                        player.SpeedMultiplier = 1f;
                    }

                    updateModuleVisual?.Invoke(module);
                }
            }

        }
    }

    private bool TryActivateShipAbility(ModuleState module)
    {
        if (module == null)
        {
            return false;
        }

        if (module.CooldownRemaining > 0f)
        {
            logMessage?.Invoke(module.Name + " cooldown: " + module.CooldownRemaining.ToString("0.0") + "s", "warning");
            return false;
        }

        bool activated = activateShipAbility != null && activateShipAbility(module);
        if (!activated)
        {
            return false;
        }

        module.Active = true;
        module.EffectRemaining = Mathf.Max(0.05f, module.EffectDuration > 0f ? module.EffectDuration : 0.2f);
        module.CooldownRemaining = Mathf.Max(0f, module.CooldownDuration);
        updateModuleVisual?.Invoke(module);
        logMessage?.Invoke(module.Name + " activated", "info");
        return true;
    }

    private bool TryActivateBurstModule(ModuleState module, bool suppressInsufficientCapacitorLog)
    {
        if (module == null)
        {
            return false;
        }

        if (module.CooldownRemaining > 0f)
        {
            logMessage?.Invoke(module.Name + " cooldown: " + module.CooldownRemaining.ToString("0.0") + "s", "warning");
            return false;
        }

        if (player == null)
        {
            return false;
        }

        float capacitorCost = Mathf.Max(0f, module.CapPerShot);
        if (capacitorCost > 0f && !player.ConsumeCapacitor(capacitorCost))
        {
            if (module.Type == ModuleType.ShieldRep || module.Type == ModuleType.ArmorRep || module.Type == ModuleType.Afterburner)
            {
                module.CooldownRemaining = Mathf.Max(module.CooldownRemaining, 0.12f);
            }

            if (!suppressInsufficientCapacitorLog)
            {
                logMessage?.Invoke(Localize("log_cap_insufficient") + module.Name, "warning");
            }

            return false;
        }

        module.Active = true;
        module.EffectRemaining = Mathf.Max(0.05f, module.EffectDuration);
        module.CooldownRemaining = Mathf.Max(0f, module.CooldownDuration);

        switch (module.Type)
        {
            case ModuleType.ShieldRep:
                player.HealShield(Mathf.Max(0f, module.RepairPerSecond * module.EffectDuration) * player.RepairMultiplier);
                break;
            case ModuleType.ArmorRep:
                player.HealArmor(Mathf.Max(0f, module.RepairPerSecond * module.EffectDuration) * player.RepairMultiplier);
                break;
            case ModuleType.Afterburner:
                player.SpeedMultiplier = Mathf.Max(0.1f, module.SpeedBonus);
                break;
        }

        updateModuleVisual?.Invoke(module);
        logMessage?.Invoke(module.Name + Localize("log_module_on"), "info");
        return true;
    }

    internal bool SetModuleActive(ModuleType type, bool active)
    {
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module == null || module.Type != type)
            {
                continue;
            }

            if (module.Type == ModuleType.Weapon)
            {
                if (module.Active == active)
                {
                    return false;
                }

                module.Active = active;
                updateModuleVisual?.Invoke(module);
                return true;
            }

            if (active)
            {
                return TryActivateBurstModule(module, false);
            }

            if (!module.Active)
            {
                return false;
            }

            module.Active = false;
            module.EffectRemaining = 0f;
            if (module.Type == ModuleType.Afterburner && player != null)
            {
                player.SpeedMultiplier = 1f;
            }

            updateModuleVisual?.Invoke(module);
            return true;
        }

        return false;
    }

    public void EnableAutopilotCombatModules()
    {
        autopilotCombatModulesEnabled = true;
        SetModuleActive(ModuleType.Weapon, true);
        SetModuleActive(ModuleType.ShieldRep, true);
        SetModuleActive(ModuleType.ArmorRep, true);
        SetModuleActive(ModuleType.Afterburner, true);
    }

    public void TickAutopilotCombatModules()
    {
        if (!autopilotCombatModulesEnabled)
        {
            return;
        }

        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module == null || module.CooldownRemaining > 0f)
            {
                continue;
            }

            switch (module.Type)
            {
                case ModuleType.ShieldRep:
                case ModuleType.ArmorRep:
                case ModuleType.Afterburner:
                    TryActivateBurstModule(module, true);
                    break;
                case ModuleType.ShipAbility:
                    TryActivateShipAbility(module);
                    break;
            }
        }
    }

    internal bool TryActivateReadyShipAbility()
    {
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module.Type != ModuleType.ShipAbility || module.CooldownRemaining > 0f)
            {
                continue;
            }

            return TryActivateShipAbility(module);
        }

        return false;
    }

    public void HandleHotkeys(Keyboard keyboard)
    {
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame) ToggleModule(0);
        if (keyboard.digit2Key.wasPressedThisFrame) ToggleModule(1);
        if (keyboard.digit3Key.wasPressedThisFrame) ToggleModule(2);
        if (keyboard.digit4Key.wasPressedThisFrame) ToggleModule(3);
    }

    public bool TryToggleModuleFromHud(Vector2 screenPosition)
    {
        if (modulePanelRect == null)
        {
            return false;
        }

        for (int i = 0; i < modules.Count; i++)
        {
            Transform slotTransform = modulePanelRect.Find("ModuleSlot_" + i);
            RectTransform slotRect = slotTransform != null ? slotTransform.GetComponent<RectTransform>() : null;
            if (slotRect != null && RectTransformUtility.RectangleContainsScreenPoint(slotRect, screenPosition, null))
            {
                ToggleModule(i);
                return true;
            }
        }

        return false;
    }

    public void BindModuleSlots(RectTransform panelRect)
    {
        modulePanelRect = panelRect;
        BindModuleSlots();
    }

    public bool IsModulePanelBlocked(Vector2 screenPosition)
    {
        return modulePanelRect != null && RectTransformUtility.RectangleContainsScreenPoint(modulePanelRect, screenPosition, null);
    }

    private void BindModuleSlots()
    {
        for (int i = 0; i < 4; i++)
        {
            if (modulePanelRect == null)
            {
                continue;
            }

            Transform slotTransform = modulePanelRect.Find("ModuleSlot_" + i);
            if (slotTransform == null)
            {
                continue;
            }

            Image slotImage = slotTransform.GetComponent<Image>();
            TMP_Text slotKey = slotTransform.Find("Key") != null ? slotTransform.Find("Key").GetComponent<TMP_Text>() : null;
            TMP_Text slotTitle = slotTransform.Find("Label") != null ? slotTransform.Find("Label").GetComponent<TMP_Text>() : null;
            Image cooldownOverlay = EnsureCooldownOverlay(slotTransform);
            TMP_Text cooldownText = EnsureCooldownText(slotTransform);

            if (i < modules.Count)
            {
                ModuleState module = modules[i];
                module.SlotImage = slotImage;
                module.CooldownOverlay = cooldownOverlay;
                module.SlotKey = slotKey;
                module.SlotTitle = slotTitle;
                module.CooldownText = cooldownText;
                if (module.SlotKey != null)
                {
                    module.SlotKey.text = (module.KeyLabel ?? string.Empty).Trim('[', ']');
                    module.SlotKey.fontSize = 6.5f;
                    module.SlotKey.alignment = TextAlignmentOptions.Center;
                    module.SlotKey.raycastTarget = false;
                }
                if (module.SlotTitle != null)
                {
                    module.SlotTitle.text = module.Name;
                    module.SlotTitle.fontSize = 8f;
                    module.SlotTitle.alignment = TextAlignmentOptions.Center;
                    module.SlotTitle.raycastTarget = false;
                }
                updateModuleVisual?.Invoke(module);
            }
            else
            {
                if (slotKey != null) slotKey.text = string.Empty;
                if (slotTitle != null) slotTitle.text = string.Empty;
                if (slotImage != null) slotImage.color = new Color(0.05f, 0.1f, 0.14f, 0.45f);
                if (cooldownOverlay != null) cooldownOverlay.gameObject.SetActive(false);
                if (cooldownText != null) cooldownText.gameObject.SetActive(false);
            }
        }
    }

    private static Image EnsureCooldownOverlay(Transform slotTransform)
    {
        Transform existing = slotTransform != null ? slotTransform.Find("CooldownOverlay") : null;
        Image overlay = existing != null ? existing.GetComponent<Image>() : null;
        if (overlay == null && slotTransform != null)
        {
            GameObject overlayObject = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
            overlayObject.transform.SetParent(slotTransform, false);
            RectTransform rect = overlayObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            overlay = overlayObject.GetComponent<Image>();
            overlay.raycastTarget = false;
            overlay.type = Image.Type.Filled;
            overlay.fillMethod = Image.FillMethod.Radial360;
            overlay.fillOrigin = 2;
            overlay.fillClockwise = false;
        }

        if (overlay != null)
        {
            overlay.color = new Color(0f, 0f, 0f, 0.62f);
            overlay.gameObject.SetActive(false);
        }

        return overlay;
    }

    private static TMP_Text EnsureCooldownText(Transform slotTransform)
    {
        Transform existing = slotTransform != null ? slotTransform.Find("CooldownText") : null;
        TMP_Text text = existing != null ? existing.GetComponent<TMP_Text>() : null;
        if (text == null && slotTransform != null)
        {
            GameObject textObject = new GameObject("CooldownText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(slotTransform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            text = textObject.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.fontSize = 14f;
            text.color = new Color(1f, 0.9f, 0.55f, 1f);
            text.raycastTarget = false;
        }

        if (text != null)
        {
            text.gameObject.SetActive(false);
        }

        return text;
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }

    private static WeaponDataSO GetPrimaryWeapon(ShipDataSO ship)
    {
        if (ship == null || ship.startingWeapons == null)
        {
            return null;
        }

        for (int i = 0; i < ship.startingWeapons.Count; i++)
        {
            if (ship.startingWeapons[i] != null)
            {
                return ship.startingWeapons[i];
            }
        }

        return null;
    }

    private static ModuleState CreateWeaponModule(WeaponDataSO primaryWeapon)
    {
        return new ModuleState
        {
            Name = "Weapon Group",
            KeyLabel = "1",
            Type = ModuleType.Weapon,
            CapPerShot = primaryWeapon != null ? primaryWeapon.capacitorPerShot : 0f,
            RateOfFire = primaryWeapon != null
                ? (primaryWeapon.cooldown > 0f ? primaryWeapon.cooldown : primaryWeapon.fireRate)
                : 1f,
            Damage = primaryWeapon != null ? primaryWeapon.damage : 0f,
            OptimalRange = 5.1f,
            FalloffRange = 3.2f,
            WeaponData = primaryWeapon
        };
    }

    private static ModuleState CreateShieldRepModule()
    {
        return new ModuleState
        {
            Name = "Shield Rep",
            KeyLabel = "2",
            Type = ModuleType.ShieldRep,
            CapPerShot = 96f,
            CooldownDuration = 7.5f,
            EffectDuration = 0.35f,
            RepairPerSecond = 132f
        };
    }

    private static ModuleState CreateArmorRepModule()
    {
        return new ModuleState
        {
            Name = "Armor Rep",
            KeyLabel = "3",
            Type = ModuleType.ArmorRep,
            CapPerShot = 88f,
            CooldownDuration = 9f,
            EffectDuration = 0.35f,
            RepairPerSecond = 108f
        };
    }

    private static ModuleState CreateAfterburnerModule()
    {
        return new ModuleState
        {
            Name = "Afterburn",
            KeyLabel = "4",
            Type = ModuleType.Afterburner,
            CapPerShot = 72f,
            CooldownDuration = 6.5f,
            EffectDuration = 2.4f,
            SpeedBonus = 1.48f
        };
    }

    private static ModuleState CreateShipAbilityModule(ShipDataSO ship)
    {
        return new ModuleState
        {
            Name = string.IsNullOrWhiteSpace(ship.shipAbilityDisplayName) ? "Ability" : ship.shipAbilityDisplayName,
            KeyLabel = "4",
            Type = ModuleType.ShipAbility,
            ShipAbility = ship.shipAbility,
            CapPerShot = Mathf.Max(0f, ship.shipAbilityCapacitorCost),
            CooldownDuration = Mathf.Max(0f, ship.shipAbilityCooldown),
            EffectDuration = 0.2f
        };
    }
}




