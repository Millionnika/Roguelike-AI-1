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
    [Header("Модульные кнопки")]
    [Tooltip("Панель слотов модулей боевого HUD. Может быть назначена из authored HUD или создана runtime-fallback.")]
    [SerializeField] private RectTransform modulePanelRect;

    private readonly List<ModuleState> modules = new List<ModuleState>();

    private PlayerShip player;
    private Func<string, string> localize;
    private Action<string, string> logMessage;
    private Action<ModuleState> updateModuleVisual;
    private Action refreshEquipmentUi;
    private Func<ModuleState, bool> activateShipAbility;
#pragma warning disable CS0414
    private bool autopilotCombatModulesEnabled;
#pragma warning restore CS0414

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
        CombatJuiceAudio.PlaySkill(module.ShipAbility);
        float cdReduction = player != null && player.Stats != null
            ? Mathf.Clamp(player.Stats.BonusSkillCooldownReduction, 0f, 0.6f)
            : 0f;
        module.CooldownRemaining = Mathf.Max(0.5f, module.CooldownDuration * (1f - cdReduction));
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

            if (slotImage != null) slotImage.raycastTarget = true;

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

                EnsureHudModuleTooltip(out GameObject tooltipPanel, out TMP_Text tipTitle, out TMP_Text tipStats);
                TMP_Text hoverTarget = sharedHoverLabel != null ? sharedHoverLabel : module.SlotTitle;
                string hoverText = module.Name;
                if (module.Type == ModuleType.ShipAbility && module.ShipAbility == ShipAbilityType.TeleportBehindTarget && targetRequiredHoverLabel != null)
                {
                    hoverTarget = targetRequiredHoverLabel;
                    hoverText = "Требует цель";
                }

                ModuleState capturedModule = module;
                hoverLabel.BindContextTooltip(
                    hoverTarget,
                    hoverText,
                    tooltipPanel,
                    tipTitle,
                    tipStats,
                    slotTransform as RectTransform,
                    () => FormatModuleTooltipTitle(capturedModule),
                    () => FormatModuleTooltipStats(capturedModule));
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
    private GameObject hudTooltipPanel;
    private TMP_Text hudTooltipTitle;
    private TMP_Text hudTooltipStats;

    private void EnsureHudModuleTooltip(out GameObject panel, out TMP_Text title, out TMP_Text stats)
    {
        if (hudTooltipPanel != null)
        {
            panel = hudTooltipPanel;
            title = hudTooltipTitle;
            stats = hudTooltipStats;
            return;
        }

        Transform parent = modulePanelRect != null && modulePanelRect.parent != null ? modulePanelRect.parent : modulePanelRect;
        if (parent == null)
        {
            panel = null;
            title = null;
            stats = null;
            return;
        }

        GameObject go = new GameObject("ModuleHudContextTooltip", typeof(RectTransform), typeof(Image), typeof(Outline));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(236f, 114f);

        Image bg = go.GetComponent<Image>();
        bg.sprite = MenuTheme.GetOrCreateSquareSprite();
        bg.color = new Color(0.03f, 0.06f, 0.11f, 0.96f);
        bg.raycastTarget = false;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = MenuTheme.AccentFrameOutline;
        outline.effectDistance = new Vector2(1.4f, -1.4f);

        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(go.transform, false);
        RectTransform trt = titleGo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -6f);
        trt.sizeDelta = new Vector2(-16f, 22f);
        TMP_Text t = titleGo.GetComponent<TMP_Text>();
        t.fontSize = 13f;
        t.fontStyle = FontStyles.Bold;
        t.color = MenuTheme.TitleColor;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.raycastTarget = false;

        GameObject statsGo = new GameObject("Stats", typeof(RectTransform), typeof(TextMeshProUGUI));
        statsGo.transform.SetParent(go.transform, false);
        RectTransform srt = statsGo.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(8f, 6f);
        srt.offsetMax = new Vector2(-8f, -28f);
        TMP_Text st = statsGo.GetComponent<TMP_Text>();
        st.fontSize = 11f;
        st.color = MenuTheme.BodyTextColor;
        st.alignment = TextAlignmentOptions.TopLeft;
        st.raycastTarget = false;

        go.SetActive(false);
        hudTooltipPanel = go;
        hudTooltipTitle = t;
        hudTooltipStats = st;
        panel = go;
        title = t;
        stats = st;
    }

    private static string FormatModuleTooltipTitle(ModuleState module)
    {
        if (module == null || module.Type == ModuleType.Empty) return string.Empty;
        string name = SpaceCombatLocalizationService.TranslateDisplayName(module.Name, GameSettingsService.IsRussian);
        return string.IsNullOrWhiteSpace(module.KeyLabel) ? name : $"[{module.KeyLabel}] {name}";
    }

    private static string FormatModuleTooltipStats(ModuleState module)
    {
        if (module == null || module.Type == ModuleType.Empty) return string.Empty;
        bool isRu = GameSettingsService.IsRussian;
        System.Text.StringBuilder sb = new System.Text.StringBuilder(160);

        switch (module.Type)
        {
            case ModuleType.Weapon:
                sb.AppendLine(isRu ? $"Режим атаки: {(module.Active ? "ВКЛ" : "ВЫКЛ")}" : $"Weapon Fire: {(module.Active ? "ON" : "OFF")}");
                if (module.Damage > 0f) sb.AppendLine(isRu ? $"Базовый урон: {module.Damage:0.#}" : $"Base Damage: {module.Damage:0.#}");
                if (module.RateOfFire > 0f) sb.AppendLine(isRu ? $"Интервал: {module.RateOfFire:0.##} с" : $"Interval: {module.RateOfFire:0.##}s");
                if (module.CapPerShot > 0f) sb.AppendLine(isRu ? $"Энергия: {module.CapPerShot:0}" : $"Capacitor: {module.CapPerShot:0}");
                break;

            case ModuleType.ShieldRep:
                sb.AppendLine(isRu ? $"+{module.RepairPerSecond:0} прочности щита" : $"+{module.RepairPerSecond:0} Shield");
                sb.AppendLine(isRu ? $"Перезарядка: {module.CooldownDuration:0.#} с  |  Заряд: {module.CapPerShot:0}" : $"Cooldown: {module.CooldownDuration:0.#}s  |  Cap: {module.CapPerShot:0}");
                break;

            case ModuleType.ArmorRep:
                sb.AppendLine(isRu ? $"+{module.RepairPerSecond:0} ремонта брони" : $"+{module.RepairPerSecond:0} Armor");
                sb.AppendLine(isRu ? $"Перезарядка: {module.CooldownDuration:0.#} с  |  Заряд: {module.CapPerShot:0}" : $"Cooldown: {module.CooldownDuration:0.#}s  |  Cap: {module.CapPerShot:0}");
                break;

            case ModuleType.Afterburner:
                sb.AppendLine(isRu ? $"Скорость: x{module.SpeedBonus:0.00} на {module.EffectDuration:0.#} с" : $"Speed: x{module.SpeedBonus:0.00} for {module.EffectDuration:0.#}s");
                sb.AppendLine(isRu ? $"Перезарядка: {module.CooldownDuration:0.#} с  |  Заряд: {module.CapPerShot:0}" : $"Cooldown: {module.CooldownDuration:0.#}s  |  Cap: {module.CapPerShot:0}");
                break;

            case ModuleType.Reactor:
                sb.AppendLine(isRu ? $"+{module.CapPerSecond:0} к импульсу реактора" : $"+{module.CapPerSecond:0} Capacitor Pulse");
                break;

            case ModuleType.ShipAbility:
                sb.AppendLine(GetShipAbilityTooltipSummary(module.ShipAbility, isRu));
                sb.AppendLine(isRu ? $"Перезарядка: {module.CooldownDuration:0.#} с  |  Заряд: {module.CapPerShot:0}" : $"Cooldown: {module.CooldownDuration:0.#}s  |  Cap: {module.CapPerShot:0}");
                break;
        }

        if (module.SourceModuleData != null)
        {
            ModuleDataSO d = module.SourceModuleData;
            if (d.shieldFlatBonus > 0f) sb.AppendLine(isRu ? $"Пассивно: +{d.shieldFlatBonus:0} щита" : $"Passive: +{d.shieldFlatBonus:0} Shield");
            if (d.armorFlatBonus > 0f) sb.AppendLine(isRu ? $"Пассивно: +{d.armorFlatBonus:0} брони" : $"Passive: +{d.armorFlatBonus:0} Armor");
            if (d.hullFlatBonus > 0f) sb.AppendLine(isRu ? $"Пассивно: +{d.hullFlatBonus:0} корпуса" : $"Passive: +{d.hullFlatBonus:0} Hull");
            if (d.capacitorFlatBonus > 0f) sb.AppendLine(isRu ? $"Пассивно: +{d.capacitorFlatBonus:0} энергии" : $"Passive: +{d.capacitorFlatBonus:0} Cap");
            if (d.speedFlatBonus > 0f) sb.AppendLine(isRu ? $"Пассивно: +{d.speedFlatBonus:0.#} скорости" : $"Passive: +{d.speedFlatBonus:0.#} Speed");
        }

        if (module.CooldownRemaining > 0.05f)
        {
            sb.AppendLine(isRu ? $"Осталось КД: {module.CooldownRemaining:0.0} с" : $"CD Left: {module.CooldownRemaining:0.0}s");
        }
        return sb.ToString().TrimEnd();
    }

    private static string GetShipAbilityTooltipSummary(ShipAbilityType ability, bool isRu)
    {
        switch (ability)
        {
            case ShipAbilityType.TeleportBehindTarget:
                return isRu ? "Мгновенный варп за спину цели" : "Instant warp behind target";
            case ShipAbilityType.RepairAura:
                return isRu ? "Импульс ремонта щита, брони и корпуса" : "Shield, armor & hull repair pulse";
            case ShipAbilityType.EmpPulse:
                return isRu ? "ЭМИ-удар: сжигает щиты и оглушает врагов (2.6 с)" : "EMP blast: strips shields & stuns enemies (2.6s)";
            case ShipAbilityType.StasisField:
                return isRu ? "Стазис-поле: -65% скорости врагов и огня (4.5 с)" : "Stasis field: -65% enemy speed & fire rate (4.5s)";
            case ShipAbilityType.HeavyRam:
                return isRu ? "Таран: рывок вперёд с уроном, отбросом и станом" : "Heavy Ram: forward surge dealing impact & stun";
            default:
                return string.Empty;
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
            RectTransform overlayRect = overlayObject.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlay = overlayObject.GetComponent<Image>();
        }

        if (overlay != null)
        {
            overlay.sprite = MenuTheme.GetOrCreateSquareSprite(overlay.sprite);
            overlay.color = new Color(0.28f, 0.30f, 0.34f, 0.65f);
            overlay.fillCenter = true;
            overlay.type = Image.Type.Filled;
            overlay.fillMethod = Image.FillMethod.Vertical;
            overlay.fillOrigin = (int)Image.OriginVertical.Bottom;
            overlay.raycastTarget = false;
            overlay.transform.SetAsFirstSibling();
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
        module.SourceModuleData = moduleData;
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
    public void RefreshShipAbilityModule(ShipDataSO ship)
    {
        ModuleState updated = CreateShipAbilityModule(ship);
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState m = modules[i];
            if (m == null || m.Type != ModuleType.ShipAbility)
            {
                continue;
            }

            m.Name = updated.Name;
            m.ShipAbility = updated.ShipAbility;
            m.CapPerShot = updated.CapPerShot;
            m.CooldownDuration = updated.CooldownDuration;
            m.EffectDuration = updated.EffectDuration;
            m.Active = false;
            m.CooldownRemaining = 0f;
            m.EffectRemaining = 0f;
            if (m.SlotTitle != null)
            {
                m.SlotTitle.text = m.Name;
            }
            updateModuleVisual?.Invoke(m);
            break;
        }
    }

private static ModuleState CreateShipAbilityModule(ShipDataSO ship)
    {
        ShipSkillLoadoutService.ResolveSkillStats(
            ship,
            out ShipAbilityType resolvedAbility,
            out string abilityName,
            out float cooldown,
            out float capCost);

        return new ModuleState
        {
            Type = ModuleType.ShipAbility,
            Name = abilityName,
            KeyLabel = "6",
            ShipAbility = resolvedAbility,
            CapPerShot = capCost,
            CooldownDuration = cooldown,
            EffectDuration = 0.2f
        };
    }
}


