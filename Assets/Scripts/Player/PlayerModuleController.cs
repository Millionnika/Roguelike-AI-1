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
    [Header("Р В РЎС™Р В РЎвЂўР В РўвЂР РЋРЎвЂњР В Р’В»Р В РЎвЂ Р В РЎвЂР В РЎвЂ“Р РЋР вЂљР В РЎвЂўР В РЎвЂќР В Р’В°")]
    [Tooltip("Р В РЎСџР В Р’В°Р В Р вЂ¦Р В Р’ВµР В Р’В»Р РЋР Р‰ Р РЋР С“Р В Р’В»Р В РЎвЂўР РЋРІР‚С™Р В РЎвЂўР В Р вЂ  Р В РЎВР В РЎвЂўР В РўвЂР РЋРЎвЂњР В Р’В»Р В Р’ВµР В РІвЂћвЂ“ Р В Р’В±Р В РЎвЂўР В Р’ВµР В Р вЂ Р В РЎвЂўР В РЎвЂ“Р В РЎвЂў HUD. Р В РЎС™Р В РЎвЂўР В Р’В¶Р В Р’ВµР РЋРІР‚С™ Р В Р’В±Р РЋРІР‚в„–Р РЋРІР‚С™Р РЋР Р‰ Р В Р вЂ¦Р В Р’В°Р В Р’В·Р В Р вЂ¦Р В Р’В°Р РЋРІР‚РЋР В Р’ВµР В Р вЂ¦Р В Р’В° Р В РЎвЂР В Р’В· authored HUD Р В РЎвЂР В Р’В»Р В РЎвЂ Р РЋР С“Р В РЎвЂўР В Р’В·Р В РўвЂР В Р’В°Р В Р вЂ¦Р В Р’В° runtime-fallback.")]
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

        WeaponDataSO primaryWeapon = GetPrimaryWeapon(ship);
        modules.Add(CreateWeaponModule(primaryWeapon));

        int moduleButtons = 5;
        for (int i = 0; i < moduleButtons; i++)
        {
            ModuleDataSO moduleData = ship != null && ship.startingModules != null && i < ship.startingModules.Count
                ? ship.startingModules[i]
                : null;
            modules.Add(CreateModuleFromData(moduleData, i + 1));
        }

        modules.Add(CreateShipAbilityModule(ship));
        BindModuleSlots();
        ResetModules();
    }

public void ResetModules()
    {
        autopilotCombatModulesEnabled = false;
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module == null)
            {
                continue;
            }

            module.Active = module.Type == ModuleType.Reactor || module.Type == ModuleType.Weapon;
            module.WeaponTimer = 0f;
            module.CooldownRemaining = 0f;
            module.EffectRemaining = 0f;
            if (module.Type == ModuleType.Afterburner && player != null)
            {
                player.SpeedMultiplier = 1f;
            }
            updateModuleVisual?.Invoke(module);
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
        if (module == null || module.Type == ModuleType.Empty)
        {
            return;
        }

        if (module.Type == ModuleType.ShipAbility)
        {
            if (!IsToggleShipAbility(module))
            {
                TryActivateShipAbility(module);
                return;
            }

            module.Active = !module.Active;
            if (!module.Active)
            {
                module.EffectRemaining = 0f;
                updateModuleVisual?.Invoke(module);
                logMessage?.Invoke(module.Name + Localize("log_module_off"), "info");
                return;
            }

            if (module.CooldownRemaining <= 0f)
            {
                TryActivateShipAbility(module);
            }

            updateModuleVisual?.Invoke(module);
            logMessage?.Invoke(module.Name + Localize("log_module_on"), "info");
            return;
        }

        module.Active = !module.Active;
        if (!module.Active)
        {
            module.CooldownRemaining = 0f;
            module.EffectRemaining = 0f;
            if (module.Type == ModuleType.Afterburner && player != null)
            {
                player.SpeedMultiplier = 1f;
            }

            updateModuleVisual?.Invoke(module);
            logMessage?.Invoke(module.Name + Localize("log_module_off"), "info");
            return;
        }

        if (module.Type != ModuleType.Weapon && module.Type != ModuleType.Reactor)
        {
            TryActivateBurstModule(module, false);
        }

        updateModuleVisual?.Invoke(module);
    }

public void ToggleActivationSlot(int slotIndex)
    {
        ModuleState module = GetActivationModuleForSlot(slotIndex);
        if (module == null || module.Type == ModuleType.Empty)
        {
            return;
        }

        ToggleModule(modules.IndexOf(module));
    }

    private ModuleState GetActivationModuleForSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= 5)
        {
            return null;
        }

        int moduleIndex = slotIndex;
        return moduleIndex >= 0 && moduleIndex < modules.Count ? modules[moduleIndex] : null;
    }

    private ModuleState GetSkillModule()
    {
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module != null && module.Type == ModuleType.ShipAbility)
            {
                return module;
            }
        }

        return null;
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
            if (module == null || module.Type == ModuleType.Empty)
            {
                continue;
            }

            bool visualDirty = false;
            if (module.Type == ModuleType.Reactor)
            {
                if (module.Active && player != null)
                {
                    float regen = Mathf.Max(0f, module.CapPerSecond);
                    player.Capacitor = Mathf.Min(player.MaxCapacitor, player.Capacitor + regen * deltaTime);
                }

                continue;
            }

            if (module.CooldownRemaining > 0f)
            {
                module.CooldownRemaining = Mathf.Max(0f, module.CooldownRemaining - deltaTime);
                visualDirty = true;
            }

            if (module.Active && module.Type == ModuleType.ShipAbility && IsToggleShipAbility(module) && module.CooldownRemaining <= 0f)
            {
                TryActivateShipAbility(module);
                visualDirty = false;
            }
            else if (module.Active && module.Type != ModuleType.ShipAbility && module.Type != ModuleType.Weapon && module.Type != ModuleType.Reactor && module.CooldownRemaining <= 0f)
            {
                TryActivateBurstModule(module, true);
                visualDirty = false;
            }

            if (module.EffectRemaining > 0f)
            {
                module.EffectRemaining = Mathf.Max(0f, module.EffectRemaining - deltaTime);
                visualDirty = true;
            }

            if (visualDirty)
            {
                updateModuleVisual?.Invoke(module);
            }
        }
    }

private bool TryActivateShipAbility(ModuleState module)
    {
        if (module == null || module.Type != ModuleType.ShipAbility)
        {
            return false;
        }

        if (module.CooldownRemaining > 0f)
        {
            updateModuleVisual?.Invoke(module);
            return false;
        }

        bool activated = activateShipAbility != null && activateShipAbility(module);
        if (!activated)
        {
            return false;
        }

        bool isToggleAbility = IsToggleShipAbility(module);
        if (!isToggleAbility)
        {
            module.Active = false;
        }

        module.EffectRemaining = Mathf.Max(0.05f, module.EffectDuration > 0f ? module.EffectDuration : 0.2f);
        module.CooldownRemaining = Mathf.Max(0f, module.CooldownDuration);
        updateModuleVisual?.Invoke(module);
        if (!isToggleAbility)
        {
            logMessage?.Invoke(module.Name + " activated", "info");
        }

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

        if (!ShouldActivateBurstModule(module))
        {
            if (module.Type == ModuleType.Afterburner && module.EffectRemaining <= 0f)
            {
                player.SpeedMultiplier = 1f;
            }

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

            updateModuleVisual?.Invoke(module);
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

            if (module.Active == active)
            {
                return true;
            }

            module.Active = active;
            if (!active)
            {
                module.CooldownRemaining = 0f;
                module.EffectRemaining = 0f;

                if (module.Type == ModuleType.Afterburner && player != null)
                {
                    player.SpeedMultiplier = 1f;
                }

                logMessage?.Invoke(module.Name + Localize("log_module_off"), "info");
                return true;
            }

            if (module.Type == ModuleType.ShipAbility)
            {
                TryActivateShipAbility(module);
            }
            else if (module.Type != ModuleType.Weapon && module.Type != ModuleType.Reactor)
            {
                TryActivateBurstModule(module, false);
            }

            updateModuleVisual?.Invoke(module);
            logMessage?.Invoke(module.Name + Localize("log_module_on"), "info");
            return true;
        }

        return false;
    }

public void EnableAutopilotCombatModules()
    {
        autopilotCombatModulesEnabled = true;
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module == null || module.Type == ModuleType.Empty)
            {
                continue;
            }

            if (module.Type == ModuleType.ShipAbility)
            {
                if (IsToggleShipAbility(module) && !module.Active)
                {
                    module.Active = true;
                    updateModuleVisual?.Invoke(module);
                }

                continue;
            }

            if (module.Active)
            {
                continue;
            }

            module.Active = true;
            updateModuleVisual?.Invoke(module);
        }
    }

public void TickAutopilotCombatModules()
    {
        // Модули автопилота обновляются в основном цикле TickCooldowns().
    }

public bool ToggleShipAbilityActivation()
    {
        ModuleState module = GetSkillModule();
        if (module == null)
        {
            return false;
        }

        if (IsToggleShipAbility(module))
        {
            ToggleModule(modules.IndexOf(module));
            return true;
        }

        return module.CooldownRemaining <= 0f && TryActivateShipAbility(module);
    }

internal bool TryActivateReadyShipAbility()
    {
        ModuleState module = GetSkillModule();
        if (module == null)
        {
            return false;
        }

        if (IsToggleShipAbility(module))
        {
            return module.Active && module.CooldownRemaining <= 0f && TryActivateShipAbility(module);
        }

        return module.CooldownRemaining <= 0f && TryActivateShipAbility(module);
    }
public void HandleHotkeys(Keyboard keyboard)
    {
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame) ToggleActivationSlot(0);
        if (keyboard.digit2Key.wasPressedThisFrame) ToggleActivationSlot(1);
        if (keyboard.digit3Key.wasPressedThisFrame) ToggleActivationSlot(2);
        if (keyboard.digit4Key.wasPressedThisFrame) ToggleActivationSlot(3);
        if (keyboard.digit5Key.wasPressedThisFrame) ToggleActivationSlot(4);
        if (keyboard.digit6Key.wasPressedThisFrame) ToggleShipAbilityActivation();
    }

public bool TryToggleModuleFromHud(Vector2 screenPosition)
    {
        if (modulePanelRect == null)
        {
            return false;
        }

        for (int i = 0; i < 6; i++)
        {
            Transform slotTransform = modulePanelRect.Find("ModuleSlot_" + i);
            RectTransform slotRect = slotTransform != null ? slotTransform.GetComponent<RectTransform>() : null;
            if (slotRect != null && RectTransformUtility.RectangleContainsScreenPoint(slotRect, screenPosition, null))
            {
                if (i == 5)
                {
                    ToggleShipAbilityActivation();
                }
                else
                {
                    ToggleActivationSlot(i);
                }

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
        if (modulePanelRect == null)
        {
            return;
        }

        TMP_Text sharedHoverLabel = FindSharedHoverLabel();
        TMP_Text targetRequiredHoverLabel = FindTargetRequiredHoverLabel();

        for (int i = 0; i < 6; i++)
        {
            Transform slotTransform = modulePanelRect.Find("ModuleSlot_" + i);
            if (slotTransform == null)
            {
                continue;
            }

            Image slotImage = slotTransform.GetComponent<Image>();
            TMP_Text slotKey = slotTransform.Find("Key") != null ? slotTransform.Find("Key").GetComponent<TMP_Text>() : null;
            TMP_Text slotTitle = slotTransform.Find("Label") != null ? slotTransform.Find("Label").GetComponent<TMP_Text>() : null;
            Image slotIcon = EnsureSlotIcon(slotTransform);
            Image cooldownOverlay = EnsureCooldownOverlay(slotTransform);
            TMP_Text cooldownText = EnsureCooldownText(slotTransform);
            ModuleSlotHoverLabel hoverLabel = slotTransform.GetComponent<ModuleSlotHoverLabel>();
            if (hoverLabel == null)
            {
                hoverLabel = slotTransform.gameObject.AddComponent<ModuleSlotHoverLabel>();
            }

            ModuleState module = i == 5 ? GetSkillModule() : GetActivationModuleForSlot(i);

            if (module != null)
            {
                module.SlotImage = slotImage;
                module.CooldownOverlay = cooldownOverlay;
                module.SlotKey = slotKey;
                module.SlotTitle = slotTitle;
                module.SlotIcon = slotIcon;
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
                    module.SlotTitle.gameObject.SetActive(false);
                }

                TMP_Text hoverTarget = sharedHoverLabel != null ? sharedHoverLabel : module.SlotTitle;
                string hoverText = module.Name;
                if (module.Type == ModuleType.ShipAbility && module.ShipAbility == ShipAbilityType.TeleportBehindTarget && targetRequiredHoverLabel != null)
                {
                    hoverTarget = targetRequiredHoverLabel;
                    hoverText = "Требует цель";
                }

                hoverLabel.Bind(hoverTarget, hoverText);
                updateModuleVisual?.Invoke(module);
            }
            else
            {
                if (slotKey != null) slotKey.text = string.Empty;
                if (slotTitle != null)
                {
                    slotTitle.text = string.Empty;
                    slotTitle.gameObject.SetActive(false);
                }
                if (slotIcon != null) slotIcon.enabled = false;
                if (slotImage != null) slotImage.color = new Color(0.05f, 0.1f, 0.14f, 0.92f);
                if (cooldownOverlay != null) cooldownOverlay.gameObject.SetActive(false);
                if (cooldownText != null) cooldownText.gameObject.SetActive(false);
                hoverLabel.Bind(sharedHoverLabel != null ? sharedHoverLabel : slotTitle, string.Empty);
            }
        }
    }

    private TMP_Text FindSharedHoverLabel()
    {
        if (modulePanelRect == null)
        {
            return null;
        }

        Transform sharedLabelTransform = modulePanelRect.Find("HoverLabel");
        TMP_Text sharedLabel = sharedLabelTransform != null ? sharedLabelTransform.GetComponent<TMP_Text>() : null;
        if (sharedLabel != null)
        {
            sharedLabel.text = string.Empty;
            sharedLabel.gameObject.SetActive(false);
            sharedLabel.raycastTarget = false;
        }

        return sharedLabel;
    }

    private TMP_Text FindTargetRequiredHoverLabel()
    {
        if (modulePanelRect == null)
        {
            return null;
        }

        Transform labelTransform = modulePanelRect.Find("TargetRequiredHoverLabel");
        TMP_Text labelText = labelTransform != null ? labelTransform.GetComponent<TMP_Text>() : null;
        if (labelText != null)
        {
            labelText.text = string.Empty;
            labelText.gameObject.SetActive(false);
            labelText.raycastTarget = false;
        }

        return labelText;
    }
private static Image EnsureCooldownOverlay(Transform slotTransform)
    {
        Transform existing = slotTransform != null ? slotTransform.Find("CooldownOverlay") : null;
        Image overlay = existing != null ? existing.GetComponent<Image>() : null;
        if (overlay == null && slotTransform != null)
        {
            GameObject overlayObject = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
            overlayObject.transform.SetParent(slotTransform, false);
            RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlay = overlayObject.GetComponent<Image>();
            overlay.color = new Color(0f, 0f, 0f, 0.58f);
            overlay.fillCenter = true;
            overlay.type = Image.Type.Filled;
            overlay.fillMethod = Image.FillMethod.Radial360;
            overlay.fillOrigin = 2;
            overlay.fillClockwise = false;
        }

        if (overlay != null)
        {
            overlay.raycastTarget = false;
            overlay.transform.SetAsLastSibling();
        }

        return overlay;
    }

private static Image EnsureSlotIcon(Transform slotTransform)
    {
        Transform existing = slotTransform != null ? slotTransform.Find("Icon") : null;
        Image icon = existing != null ? existing.GetComponent<Image>() : null;
        if (icon == null && slotTransform != null)
        {
            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(slotTransform, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(34f, 34f);
            iconRect.anchoredPosition = Vector2.zero;
            icon = iconObject.GetComponent<Image>();
            icon.color = Color.white;
            icon.preserveAspect = true;
        }

        if (icon != null)
        {
            icon.raycastTarget = false;
            icon.transform.SetAsFirstSibling();
        }

        return icon;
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

    private bool ShouldActivateBurstModule(ModuleState module)
    {
        if (module == null || player == null)
        {
            return false;
        }

        switch (module.Type)
        {
            case ModuleType.ShieldRep:
                return player.Shield < player.MaxShield - 0.01f;
            case ModuleType.ArmorRep:
                return player.Armor < player.MaxArmor - 0.01f;
            case ModuleType.Afterburner:
                return player.MoveCommandActive || player.Velocity.sqrMagnitude > 0.04f;
            default:
                return true;
        }
    }

    private static bool IsToggleShipAbility(ModuleState module)
    {
        return module != null && module.Type == ModuleType.ShipAbility && module.ShipAbility == ShipAbilityType.RepairAura;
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

private static ModuleState CreateModuleFromData(ModuleDataSO moduleData, int keyIndex)
    {
        if (moduleData == null)
        {
            return CreateEmptyModule(keyIndex);
        }

        ModuleState module;
        if (IsEngineModule(moduleData))
        {
            module = CreateAfterburnerModule();
            module.SpeedBonus = Mathf.Max(module.SpeedBonus, 1.25f + Mathf.Max(0f, moduleData.speedFlatBonus) + Mathf.Max(0f, moduleData.accelerationFlatBonus) * 0.2f);
        }
        else if (IsReactorModule(moduleData))
        {
            module = CreateReactorModule();
            module.CapPerSecond = Mathf.Max(module.CapPerSecond, 90f + Mathf.Max(0f, moduleData.capacitorRechargeRateBonus) * 160f + Mathf.Max(0f, moduleData.capacitorFlatBonus) * 0.08f);
        }
        else if (IsShieldModule(moduleData))
        {
            module = CreateShieldRepModule();
            module.RepairPerSecond = Mathf.Max(module.RepairPerSecond, 90f + Mathf.Max(0f, moduleData.shieldFlatBonus) * 0.35f);
        }
        else
        {
            module = CreateArmorRepModule();
            module.RepairPerSecond = Mathf.Max(module.RepairPerSecond, 85f + Mathf.Max(0f, moduleData.armorFlatBonus + moduleData.hullFlatBonus) * 0.25f);
        }

        module.Name = string.IsNullOrWhiteSpace(moduleData.displayName) ? module.Name : moduleData.displayName;
        module.KeyLabel = keyIndex.ToString();
        module.Icon = moduleData.icon;
        return module;
    }

    private static bool IsReactorModule(ModuleDataSO moduleData)
    {
        return moduleData != null &&
               (moduleData.category == ModuleCategory.Utility ||
                moduleData.capacitorFlatBonus > 0f ||
                moduleData.capacitorRechargeRateBonus > 0f) &&
               moduleData.speedFlatBonus <= 0f;
    }

    private static bool IsEngineModule(ModuleDataSO moduleData)
    {
        return moduleData != null &&
               (moduleData.category == ModuleCategory.Engine ||
                moduleData.speedFlatBonus > 0f ||
                moduleData.accelerationFlatBonus > 0f);
    }

    private static bool IsShieldModule(ModuleDataSO moduleData)
    {
        return moduleData != null &&
               moduleData.shieldFlatBonus > Mathf.Max(moduleData.armorFlatBonus, moduleData.hullFlatBonus);
    }

    private static ModuleState CreateEmptyModule(int keyIndex)
    {
        return new ModuleState
        {
            Name = "Empty",
            KeyLabel = keyIndex.ToString(),
            Type = ModuleType.Empty
        };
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

private static ModuleState CreateReactorModule()
    {
        return new ModuleState
        {
            Type = ModuleType.Reactor,
            Name = "Reactor",
            KeyLabel = "5",
            CooldownDuration = 0f,
            EffectDuration = 0f,
            CapPerSecond = 100f
        };
    }
private static ModuleState CreateShipAbilityModule(ShipDataSO ship)
    {
        string abilityName = ship != null && !string.IsNullOrWhiteSpace(ship.shipAbilityDisplayName)
            ? ship.shipAbilityDisplayName
            : "Ability";

        return new ModuleState
        {
            Type = ModuleType.ShipAbility,
            Name = abilityName,
            KeyLabel = "6",
            ShipAbility = ship != null ? ship.shipAbility : ShipAbilityType.None,
            CapPerShot = ship != null ? Mathf.Max(0f, ship.shipAbilityCapacitorCost) : 0f,
            CooldownDuration = ship != null ? Mathf.Max(0f, ship.shipAbilityCooldown) : 0f,
            EffectDuration = 0.2f
        };
    }
}


