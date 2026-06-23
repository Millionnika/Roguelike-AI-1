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
    [Header("Модули игрока")]
    [Tooltip("Панель слотов модулей боевого HUD. Может быть назначена из authored HUD или создана runtime-fallback.")]
    [SerializeField] private RectTransform modulePanelRect;

    private readonly List<ModuleState> modules = new List<ModuleState>();

    private PlayerShip player;
    private Func<string, string> localize;
    private Action<string, string> logMessage;
    private Action<ModuleState> updateModuleVisual;
    private Action refreshEquipmentUi;
    private Func<ModuleState, bool> activateShipAbility;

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
        float capPerShot = primaryWeapon != null ? primaryWeapon.capacitorPerShot : 0f;
        float rateOfFire = primaryWeapon != null
            ? (primaryWeapon.cooldown > 0f ? primaryWeapon.cooldown : primaryWeapon.fireRate)
            : 1f;
        float damage = primaryWeapon != null ? primaryWeapon.damage : 0f;

        modules.Add(new ModuleState
        {
            Name = "Weapon Group",
            KeyLabel = "1",
            Type = ModuleType.Weapon,
            CapPerShot = capPerShot,
            RateOfFire = rateOfFire,
            Damage = damage,
            OptimalRange = 5.1f,
            FalloffRange = 3.2f,
            WeaponData = primaryWeapon
        });

        if (supportedSlots > 1)
        {
            modules.Add(new ModuleState
            {
                Name = "Shield Rep",
                KeyLabel = "2",
                Type = ModuleType.ShieldRep,
                CapPerSecond = 7f,
                RepairPerSecond = 32f
            });
        }

        if (supportedSlots > 2)
        {
            modules.Add(new ModuleState
            {
                Name = "Armor Rep",
                KeyLabel = "3",
                Type = ModuleType.ArmorRep,
                CapPerSecond = 6f,
                RepairPerSecond = 24f
            });
        }

        if (supportedSlots > 3)
        {
            if (hasShipAbility)
            {
                modules.Add(new ModuleState
                {
                    Name = string.IsNullOrWhiteSpace(ship.shipAbilityDisplayName) ? "Ability" : ship.shipAbilityDisplayName,
                    KeyLabel = "4",
                    Type = ModuleType.ShipAbility,
                    ShipAbility = ship.shipAbility,
                    CapPerShot = Mathf.Max(0f, ship.shipAbilityCapacitorCost),
                    CooldownDuration = Mathf.Max(0f, ship.shipAbilityCooldown)
                });
            }
            else
            {
                modules.Add(new ModuleState
                {
                    Name = "Afterburn",
                    KeyLabel = "4",
                    Type = ModuleType.Afterburner,
                    CapPerSecond = 5f,
                    SpeedBonus = 1.55f
                });
            }
        }

        BindModuleSlots();
    }

    public void ResetModules()
    {
        for (int i = 0; i < modules.Count; i++)
        {
            modules[i].Active = false;
            modules[i].WeaponTimer = 0f;
            modules[i].CooldownRemaining = 0f;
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
            if (IsToggleShipAbility(module))
            {
                module.Active = !module.Active;
                updateModuleVisual?.Invoke(module);
                logMessage?.Invoke(module.Name + (module.Active ? Localize("log_module_on") : Localize("log_module_off")), "info");
                if (module.Active && module.CooldownRemaining <= 0f)
                {
                    TryActivateShipAbility(module);
                }

                return;
            }

            TryActivateShipAbility(module);
            return;
        }

        module.Active = !module.Active;

        if (module.Type == ModuleType.Afterburner && !module.Active && player != null)
        {
            player.SpeedMultiplier = 1f;
        }

        updateModuleVisual?.Invoke(module);
        logMessage?.Invoke(module.Name + (module.Active ? Localize("log_module_on") : Localize("log_module_off")), "info");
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
            if (module.CooldownRemaining > 0f)
            {
                module.CooldownRemaining = Mathf.Max(0f, module.CooldownRemaining - deltaTime);
                updateModuleVisual?.Invoke(module);
            }

            if (module.Active && IsToggleShipAbility(module) && module.CooldownRemaining <= 0f)
            {
                TryActivateShipAbility(module);
            }
        }
    }

    private void TryActivateShipAbility(ModuleState module)
    {
        if (module == null)
        {
            return;
        }

        if (module.CooldownRemaining > 0f)
        {
            logMessage?.Invoke(module.Name + " cooldown: " + module.CooldownRemaining.ToString("0.0") + "s", "warning");
            return;
        }

        bool activated = activateShipAbility != null && activateShipAbility(module);
        if (!activated)
        {
            return;
        }

        module.CooldownRemaining = Mathf.Max(0f, module.CooldownDuration);
        updateModuleVisual?.Invoke(module);
        logMessage?.Invoke(module.Name + " activated", "info");
    }

    internal bool SetModuleActive(ModuleType type, bool active)
    {
        for (int i = 0; i < modules.Count; i++)
        {
            ModuleState module = modules[i];
            if (module.Type != type || module.Active == active)
            {
                continue;
            }

            module.Active = active;
            if (module.Type == ModuleType.Afterburner && !active && player != null)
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
        SetModuleActive(ModuleType.Weapon, true);
        SetModuleActive(ModuleType.ShieldRep, true);
        SetModuleActive(ModuleType.ArmorRep, true);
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

            if (IsToggleShipAbility(module) && !module.Active)
            {
                module.Active = true;
                updateModuleVisual?.Invoke(module);
                logMessage?.Invoke(module.Name + Localize("log_module_on"), "info");
            }

            int beforeCooldown = Mathf.RoundToInt(module.CooldownRemaining);
            TryActivateShipAbility(module);
            return module.CooldownRemaining > beforeCooldown;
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

    private static bool IsToggleShipAbility(ModuleState module)
    {
        return module != null && module.ShipAbility == ShipAbilityType.RepairAura;
    }
}
