using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ModuleInventoryPanelController : MonoBehaviour
{
    private const int InventoryColumns = ShipEquipmentState.InventoryColumns;
    private const int InventoryRows = ShipEquipmentState.InventoryRows;
    private const int MinInventorySlots = ShipEquipmentState.InventoryCapacity;

    [Header("Связь со сценой")]
    [SerializeField] private SpaceCombatSceneController sceneController;

    private readonly List<EquipmentSlotView> weaponSlots = new List<EquipmentSlotView>();
    private readonly List<EquipmentSlotView> moduleSlots = new List<EquipmentSlotView>();
    private readonly List<EquipmentSlotView> inventorySlots = new List<EquipmentSlotView>();

    private RectTransform rootRect;
        private RectTransform weaponsReserveContainer;
private RectTransform weaponsContainer;
        private RectTransform modulesReserveContainer;
private RectTransform modulesContainer;
    private RectTransform inventoryContainer;
    private Image shipPortraitImage;
    private TMP_Text shipNameText;
    private TMP_Text shipRoleText;
    private TMP_Text statsText;
    private TMP_Text hintText;
    private RectTransform tooltipRect;
    private Image tooltipBackground;
    private Image tooltipIcon;
    private TMP_Text tooltipTitleText;
    private TMP_Text tooltipRarityText;
    private TMP_Text tooltipStatsText;
    private RectTransform trashSlotRect;
    private Image trashSlotImage;
    private TMP_Text trashSlotLabel;
    private Button closeButton;
    private bool subscribed;

    // Режим выбора корабля (меню базы / док): инвентарь показывает корпуса вместо модулей.
    private bool shipSelectionMode;
    private GameObject shipDescFrameObject;
    private TMP_Text shipClassText;
    private TMP_Text shipDescriptionText;
    private TMP_Text inventoryFrameLabel;
    private Button mergeModulesButton;
    private Button backToStationButton;
    private Action onBackToStation;
    private int draggedWeaponSlotIndex = -1;
    private int draggedOwnedModuleIndex = -1;
    private int draggedOwnedWeaponIndex = -1;
    private int draggedInstalledModuleIndex = -1;
    private DraggedItemKind draggedItemKind = DraggedItemKind.None;
    private Sprite draggedIcon;
    private RectTransform dragGhostRect;
    private Image dragGhostImage;
    private Canvas dragCanvas;
    private Camera dragCamera;

    private enum DraggedItemKind
    {
        None,
        Weapon,
        OwnedModule,
        OwnedWeapon,
        InstalledModule
    }

    private void OnEnable()
    {
        Bind(sceneController != null ? sceneController : GetComponentInParent<SpaceCombatSceneController>());
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

public void Bind(SpaceCombatSceneController controller)
    {
        if (sceneController == controller && subscribed)
        {
            return;
        }

        Unsubscribe();
        sceneController = controller;
        if (sceneController == null)
        {
            return;
        }

        sceneController.EquipmentStateChanged += Refresh;
        subscribed = true;
        EnsureUi();
        SetVisible(false);
        Refresh(sceneController.CurrentEquipmentState);
    }

    public void SetVisible(bool visible)
    {
        EnsureUi();
        if (!visible)
        {
            HideTooltip();
            ResetDragState();
            // При закрытии меню выходим из режима выбора корабля.
            shipSelectionMode = false;
            onBackToStation = null;
        }

        if (backToStationButton != null)
        {
            backToStationButton.gameObject.SetActive(visible && onBackToStation != null);
        }

        Transform upgBtn = rootRect != null ? rootRect.Find("Panel/StationPortUpgradesButton") : null;
        if (upgBtn != null)
        {
            upgBtn.gameObject.SetActive(visible && shipSelectionMode);
        }

        if (rootRect != null)
        {
            rootRect.gameObject.SetActive(visible);
            if (visible)
            {
                rootRect.SetAsLastSibling();
            }
        }

        Time.timeScale = visible ? 0f : 1f;
        sceneController?.SetEquipmentMenuOpenState(visible);
        if (visible)
        {
            Refresh(sceneController != null ? sceneController.CurrentEquipmentState : null);
        }
    }

    public void ToggleVisible()
    {
        SetVisible(rootRect == null || !rootRect.gameObject.activeSelf);
    }

    /// <summary>
    /// Открыть меню в режиме выбора корабля (меню базы / док):
    /// блок «Выбор корабля» показывает корпуса вместо модулей, под слотами — описание корабля.
    /// </summary>
    public void OpenShipSelection(Action returnToStationCallback = null)
    {
        shipSelectionMode = true;
        onBackToStation = returnToStationCallback;
        SetVisible(true);
    }

    public bool IsVisible()
    {
        return rootRect != null && rootRect.gameObject.activeSelf;
    }

    public void Refresh(ShipEquipmentState state)
    {
        EnsureUi();
        if (rootRect == null)
        {
            return;
        }

        HideTooltip();
        ResetDragState();

        ShipDataSO ship = state != null ? state.ShipData : null;
        RefreshShip(ship);
        RefreshStats(state);
        RefreshShipDescription(ship);

        int shipWeaponCapacity = ship != null ? Mathf.Max(1, ship.weaponSlotCount) : (state != null ? Mathf.Max(1, state.InstalledWeapons.Count) : 6);
        int shipModuleCapacity = ship != null ? Mathf.Max(1, ship.moduleSlotCount) : (state != null ? Mathf.Max(1, state.InstalledModules.Count) : 6);
        if (weaponsReserveContainer != null) weaponsReserveContainer.gameObject.SetActive(false);
        if (modulesReserveContainer != null) modulesReserveContainer.gameObject.SetActive(false);

        int weaponCount = shipWeaponCapacity;
        int moduleCount = shipModuleCapacity;
        int inventoryCount = shipSelectionMode
            ? Mathf.Max(15, sceneController != null && sceneController.GetAvailableShips() != null ? sceneController.GetAvailableShips().Count : 15)
            : Mathf.Max(MinInventorySlots, ShipEquipmentState.InventoryCapacity);

        ConfigureInventoryGridForMode();
        ApplyModeResponsiveLayout(shipWeaponCapacity, shipModuleCapacity);

        EnsureSlots(weaponSlots, weaponCount, "WeaponSlot", weaponsContainer);
        EnsureSlots(moduleSlots, moduleCount, "ModuleSlot", modulesContainer);
        EnsureSlots(inventorySlots, inventoryCount, "InventorySlot", inventoryContainer);

        int[] ownerRoots = new int[weaponSlots.Count];
        WeaponGridLayout.BuildSlotOccupancyMap(state != null ? state.InstalledWeapons : null, Mathf.Min(shipWeaponCapacity, weaponSlots.Count), ownerRoots);

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            int weaponSlotIndex = i;
            int ownerRoot = ownerRoots[i];
            if (ownerRoot == i && state != null && i < state.InstalledWeapons.Count && state.InstalledWeapons[i] != null)
            {
                WeaponDataSO weapon = state.InstalledWeapons[i];
                string sizeTag = weapon.TotalSlotCount > 1 ? $"{weapon.SlotWidth}x{weapon.SlotHeight}" : weapon.name;
                Color slotAccent = ResolveWeaponSlotTint(weapon);
                weaponSlots[i].Bind(
                    true,
                    weapon.icon,
                    sizeTag,
                    true,
                    () => { if (sceneController != null && sceneController.TryUnequipWeaponToInventory(weaponSlotIndex)) Refresh(sceneController.CurrentEquipmentState); },
                    () => ShowWeaponTooltip(weapon, weaponSlots[weaponSlotIndex].RectTransform),
                    HideTooltip,
                    () => BeginDragWeapon(weaponSlotIndex),
                    UpdateDragGhost,
                    EndDragModule,
                    () => TryDropOnWeaponSlot(weaponSlotIndex),
                    slotAccent);
            }
            else if (ownerRoot >= 0 && ownerRoot != i && state != null && ownerRoot < state.InstalledWeapons.Count && state.InstalledWeapons[ownerRoot] != null)
            {
                WeaponDataSO ownerWeapon = state.InstalledWeapons[ownerRoot];
                int capturedRoot = ownerRoot;
                Color rarityCol = ResolveWeaponSlotTint(ownerWeapon);
                weaponSlots[i].BindMultiSlotContinuation(
                    ownerWeapon.icon,
                    $"{ownerWeapon.SlotWidth}x{ownerWeapon.SlotHeight}",
                    () => ShowWeaponTooltip(ownerWeapon, weaponSlots[weaponSlotIndex].RectTransform),
                    HideTooltip,
                    () => BeginDragWeapon(capturedRoot),
                    UpdateDragGhost,
                    EndDragModule,
                    rarityCol);
            }
            else
            {
                weaponSlots[i].Bind(false, null, string.Empty, false, null, null, null, null, null, null, () => TryDropOnWeaponSlot(weaponSlotIndex), null);
            }
        }

        RefreshWeaponMultiSlotSpans(state, shipWeaponCapacity);

        int[] moduleOwners = new int[moduleSlots.Count];
        WeaponGridLayout.BuildModuleSlotOccupancyMap(state != null ? state.InstalledModules : null, Mathf.Min(shipModuleCapacity, moduleSlots.Count), moduleOwners);

        for (int i = 0; i < moduleSlots.Count; i++)
        {
            int slotIndex = i;
            int mOwner = moduleOwners[i];
            EquipmentSlotView view = moduleSlots[i];
            if (mOwner == i && state != null && i < state.InstalledModules.Count && state.InstalledModules[i] != null)
            {
                ModuleDataSO module = state.InstalledModules[i];
                string label = module.TotalSlotCount > 1 ? $"{module.SlotWidth}x{module.SlotHeight}" : module.displayName;
                Color rarityCol = GetRarityColor(module.rarity);
                view.Bind(
                    true,
                    module.icon,
                    label,
                    true,
                    () => sceneController.TryUnequipModule(slotIndex),
                    () => ShowModuleTooltip(module, view.RectTransform),
                    HideTooltip,
                    () => BeginDragInstalledModule(slotIndex),
                    UpdateDragGhost,
                    EndDragModule,
                    () => TryDropOnModuleSlot(slotIndex),
                    rarityCol);
            }
            else if (mOwner >= 0 && mOwner != i && state != null && mOwner < state.InstalledModules.Count && state.InstalledModules[mOwner] != null)
            {
                ModuleDataSO ownerModule = state.InstalledModules[mOwner];
                int capturedRoot = mOwner;
                Color rarityCol = GetRarityColor(ownerModule.rarity);
                view.BindMultiSlotContinuation(
                    ownerModule.icon,
                    $"{ownerModule.SlotWidth}x{ownerModule.SlotHeight}",
                    () => ShowModuleTooltip(ownerModule, view.RectTransform),
                    HideTooltip,
                    () => BeginDragInstalledModule(capturedRoot),
                    UpdateDragGhost,
                    EndDragModule,
                    rarityCol);
            }
            else
            {
                view.Bind(false, null, string.Empty, false, null, null, null, null, null, null, () => TryDropOnModuleSlot(slotIndex), null);
            }
        }

        RefreshModuleMultiSlotSpans(state, shipModuleCapacity);

        if (shipSelectionMode)
        {
            RefreshInventoryMultiSlotSpans(null);
            RefreshShipSelectionSlots(inventorySlots);
        }
        else
        {
            int[] invOwners = new int[inventorySlots.Count];
            bool[] invIsWeapon = new bool[inventorySlots.Count];
            WeaponGridLayout.BuildCombinedInventoryOccupancyMap(
                state != null ? state.OwnedModules : null,
                state != null ? state.OwnedWeapons : null,
                ShipEquipmentState.InventoryColumns,
                ShipEquipmentState.InventoryRows,
                invOwners,
                invIsWeapon);

            for (int i = 0; i < inventorySlots.Count; i++)
            {
                int ownedIndex = i;
                EquipmentSlotView view = inventorySlots[i];
                bool isWeaponCell = invOwners[i] >= 0 && invIsWeapon[i];

                if (isWeaponCell)
                {
                    int wRoot = invOwners[i];
                    WeaponDataSO weapon = state != null && wRoot < state.OwnedWeapons.Count ? state.OwnedWeapons[wRoot] : null;
                    if (weapon != null)
                    {
                        Color tint = ResolveWeaponSlotTint(weapon);
                        if (wRoot == i)
                        {
                            view.Bind(
                                true,
                                weapon.icon,
                                weapon.TotalSlotCount > 1 ? $"{weapon.SlotWidth}x{weapon.SlotHeight}" : weapon.name,
                                true,
                                () => { if (sceneController != null && sceneController.TryEquipOwnedWeapon(wRoot)) Refresh(sceneController.CurrentEquipmentState); },
                                () => ShowWeaponTooltip(weapon, view.RectTransform),
                                HideTooltip,
                                () => BeginDragOwnedWeapon(wRoot),
                                UpdateDragGhost,
                                EndDragModule,
                                () => TryDropOnInventorySlot(ownedIndex),
                                tint);
                        }
                        else
                        {
                            view.BindMultiSlotContinuation(
                                weapon.icon,
                                $"{weapon.SlotWidth}x{weapon.SlotHeight}",
                                () => ShowWeaponTooltip(weapon, view.RectTransform),
                                HideTooltip,
                                () => BeginDragOwnedWeapon(wRoot),
                                UpdateDragGhost,
                                EndDragModule,
                                tint);
                        }
                        if (view.RectTransform != null)
                        {
                            MenuTheme.EnsureBorder(view.RectTransform.gameObject, tint, 1.3f);
                        }
                        continue;
                    }
                }

                bool isModuleCell = invOwners[i] >= 0 && !invIsWeapon[i];
                if (isModuleCell)
                {
                    int mRoot = invOwners[i];
                    ModuleDataSO module = state != null && mRoot < state.OwnedModules.Count ? state.OwnedModules[mRoot] : null;
                    if (module != null)
                    {
                        Color rarityCol = GetRarityColor(module.rarity);
                        if (mRoot == i)
                        {
                            string label = module.TotalSlotCount > 1 ? $"{module.SlotWidth}x{module.SlotHeight}" : module.displayName;
                            view.Bind(
                                true,
                                module.icon,
                                label,
                                true,
                                () => sceneController.TryEquipOwnedModule(mRoot),
                                () => ShowModuleTooltip(module, view.RectTransform),
                                HideTooltip,
                                () => BeginDragOwnedModule(mRoot),
                                UpdateDragGhost,
                                EndDragModule,
                                () => TryDropOnInventorySlot(ownedIndex),
                                rarityCol);
                        }
                        else
                        {
                            view.BindMultiSlotContinuation(
                                module.icon,
                                $"{module.SlotWidth}x{module.SlotHeight}",
                                () => ShowModuleTooltip(module, view.RectTransform),
                                HideTooltip,
                                () => BeginDragOwnedModule(mRoot),
                                UpdateDragGhost,
                                EndDragModule,
                                rarityCol);
                        }
                        if (view.RectTransform != null)
                        {
                            MenuTheme.EnsureBorder(view.RectTransform.gameObject, rarityCol, 1.3f);
                        }
                        continue;
                    }
                }

                view.Bind(false, null, string.Empty, false, null, null, null, null, null, null, () => TryDropOnInventorySlot(ownedIndex), null);
                if (view.RectTransform != null)
                {
                    MenuTheme.EnsureBorder(view.RectTransform.gameObject, MenuTheme.PrimaryFrameOutline, 1.2f);
                }
            }

            RefreshInventoryMultiSlotSpans(state);
        }

        if (inventoryFrameLabel != null)
        {
            inventoryFrameLabel.text = shipSelectionMode ? "ВЫБОР КОРАБЛЯ" : "ИНВЕНТАРЬ [РПГ-РЕЖИМ]";
        }

        if (mergeModulesButton != null)
        {
            mergeModulesButton.gameObject.SetActive(!shipSelectionMode);
        }

        if (hintText != null)
        {
            if (shipSelectionMode)
            {
                hintText.text = "Клик по иконке корабля - выбрать. Esc - закрыть.";
            }
            else
            {
                bool ru = GameSettingsService.IsRussian;
                ModuleSynergyService.AdjacencySummary syn = state != null
                    ? ModuleSynergyService.ComputeAdjacency(state.InstalledModules, state.InstalledWeapons != null ? state.InstalledWeapons.Count : 0)
                    : default;
                string synTxt = syn.BuildSummaryText(ru);
                string rpgTxt = ItemRpgProgressionService.GetSummaryText(ship, ru);
                string baseHint = ru
                    ? "I / Esc — закрыть. ЛКМ — снять/надеть. ОБЪЕДИНИТЬ x2 — улучшить пару."
                    : "I / Esc — close. LMB — swap. MERGE x2 — upgrade a pair.";
                hintText.text = string.IsNullOrEmpty(synTxt)
                    ? (string.IsNullOrEmpty(rpgTxt) ? baseHint : rpgTxt + "  |  " + baseHint)
                    : rpgTxt + "  |  " + synTxt;
            }
        }

        if (trashSlotRect != null)
        {
            trashSlotRect.gameObject.SetActive(!shipSelectionMode);
        }
    }

    /// <summary>
    /// Режим выбора корабля: слоты «Выбор корабля» показывают корпуса вместо модулей.
    /// Доступные — иконка + клик (выбор), остальные — «?» (будущие корабли).
    /// </summary>
    private void RefreshShipSelectionSlots(List<EquipmentSlotView> slots)
    {
        System.Collections.Generic.IReadOnlyList<ShipDataSO> ships =
            sceneController != null ? sceneController.GetAvailableShips() : null;
        int shipCount = ships != null ? ships.Count : 0;
        int selected = sceneController != null ? sceneController.GetSelectedShipIndex() : -1;

        for (int i = 0; i < slots.Count; i++)
        {
            int shipIndex = i;
            ShipDataSO ship = shipIndex < shipCount ? ships[shipIndex] : null;
            bool unlocked = ship == null || MetaProgressionService.IsShipUnlocked(ship);
            EquipmentSlotView view = slots[shipIndex];
            view.Bind(
                ship != null,
                ship != null ? ship.shipIcon : null,
                ship != null && !string.IsNullOrWhiteSpace(ship.displayName) ? ship.displayName : "КОРАБЛЬ",
                ship != null && unlocked,
                ship != null && unlocked ? (UnityEngine.Events.UnityAction)(() => SelectShipFromUi(shipIndex)) : null,
                ship != null ? (UnityEngine.Events.UnityAction)(() => ShowShipTooltip(ship, view.RectTransform)) : null,
                ship != null ? (UnityEngine.Events.UnityAction)HideTooltip : null,
                null,
                null,
                null,
                null,
                ship != null ? (unlocked ? GetRarityColor(ModuleRarity.Prototype) : new Color(0.28f, 0.30f, 0.34f, 0.8f)) : (Color?)null);

            if (view.RectTransform != null)
            {
                Image bgImg = view.RectTransform.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.color = unlocked ? MenuTheme.ButtonBg : new Color(0.10f, 0.12f, 0.15f, 0.92f);
                }
                Image iconImg = view.RectTransform.Find("Icon")?.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.color = unlocked ? Color.white : new Color(0.28f, 0.30f, 0.35f, 0.55f);
                }
                Color borderColor = !unlocked
                    ? new Color(0.35f, 0.38f, 0.44f, 0.8f)
                    : (ship != null && shipIndex == selected
                        ? Color.Lerp(MenuTheme.HeroFrameOutline, ship.accentColor, 0.5f)
                        : MenuTheme.PrimaryFrameOutline);
                MenuTheme.EnsureBorder(view.RectTransform.gameObject, borderColor, shipIndex == selected && unlocked ? 1.8f : 1.2f);
            }
        }
    }

    private void ConfigureInventoryGridForMode()
    {
        if (inventoryContainer == null)
        {
            return;
        }

        GridLayoutGroup grid = inventoryContainer.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            return;
        }

        if (shipSelectionMode)
        {
            grid.cellSize = new Vector2(72f, 72f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.UpperCenter;
        }
        else
        {
            grid.cellSize = new Vector2(41f, 41f);
            grid.spacing = new Vector2(6f, 6f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = InventoryColumns;
            grid.childAlignment = TextAnchor.UpperLeft;
        }
    }

    private void ApplyModeResponsiveLayout(int weaponCap, int moduleCap)
    {
        Transform panel = rootRect != null ? rootRect.Find("Panel") : null;
        if (panel == null)
        {
            return;
        }

        if (panel is RectTransform panelRt)
        {
            panelRt.sizeDelta = new Vector2(1060f, 580f);
        }

        if (panel.Find("ShipFrame") is RectTransform shipRect)
        {
            MenuTheme.SetAnchoredRect(shipRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -60f), new Vector2(206f, -180f));
        }

        bool compactWeapons = weaponCap <= 4;
        float weaponsBottom = compactWeapons ? -154f : -184f;
        float modulesTop = weaponsBottom - 6f;
        float modulesBottom = modulesTop - 102f;

        if (panel.Find("WeaponsFrame") is RectTransform weaponsRect)
        {
            MenuTheme.SetAnchoredRect(weaponsRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(216f, -60f), new Vector2(518f, weaponsBottom));
            FitEquipmentSlotGrid(weaponsRect, "WeaponsContent", true, weaponCap);
        }

        if (panel.Find("ModulesFrame") is RectTransform modulesRect)
        {
            MenuTheme.SetAnchoredRect(modulesRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(216f, modulesTop), new Vector2(518f, modulesBottom));
            FitEquipmentSlotGrid(modulesRect, "ModulesContent", false, moduleCap);
        }

        EnsureDroneHangarFrame(panel, modulesBottom - 6f);
        EnsureAbilitiesFrame(panel, modulesBottom - 104f);

        if (panel.Find("StatsFrame") is RectTransform statsRect)
        {
            MenuTheme.SetAnchoredRect(statsRect, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(20f, 44f), new Vector2(206f, -190f));
        }

        if (panel.Find("InventoryFrame") is RectTransform invRect)
        {
            float bottomOffset = shipSelectionMode ? 186f : 56f;
            MenuTheme.SetAnchoredRect(invRect, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(528f, bottomOffset), new Vector2(-20f, -60f));
        }

        if (shipDescFrameObject != null && shipDescFrameObject.transform is RectTransform descRect)
        {
            MenuTheme.SetAnchoredRect(descRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(216f, 44f), new Vector2(-20f, 176f));
        }

        if (hintText != null)
        {
            MenuTheme.SetAnchoredRect(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 10f), new Vector2(-132f, 36f));
        }

        if (backToStationButton != null)
        {
            backToStationButton.gameObject.SetActive(onBackToStation != null);
        }
    }

    private void EnsureDroneHangarFrame(Transform panel, float topY = -306f)
    {
        if (panel == null)
        {
            return;
        }

        Transform existing = panel.Find("DronesFrame");
        if (shipSelectionMode)
        {
            if (existing != null) existing.gameObject.SetActive(false);
            return;
        }

        RectTransform frameRect;
        if (existing != null)
        {
            frameRect = existing as RectTransform;
            frameRect.gameObject.SetActive(true);
        }
        else
        {
            frameRect = MenuTheme.CreateFrame(panel, "DronesFrame", MenuTheme.StatsFrameBg, MenuTheme.AccentFrameOutline);
            MenuTheme.CreateFrameHeader(frameRect, "АНГАР ДРОНОВ", MenuTheme.AccentFrameOutline);
            UiButtonView hangarToggleBtn = MenuTheme.CreateButton(
                frameRect,
                "DroneHangarToggleBtn",
                GameSettingsService.IsRussian ? "В АНГАР" : "DOCK",
                new Vector2(1f, 1f),
                new Vector2(-58f, -15f),
                new Vector2(104f, 22f),
                MenuTheme.GetOrCreateSquareSprite(),
                false,
                11);
            if (hangarToggleBtn != null)
            {
                bool recalledState = false;
                MenuTheme.RebindClick(hangarToggleBtn, () =>
                {
                    recalledState = !recalledState;
                    CompanionDrone[] drones = UnityEngine.Object.FindObjectsByType<CompanionDrone>(FindObjectsSortMode.None);
                    for (int d = 0; d < drones.Length; d++)
                    {
                        if (drones[d] != null) drones[d].RecallToHangar(recalledState);
                    }
                    if (hangarToggleBtn.Label != null)
                    {
                        bool ru = GameSettingsService.IsRussian;
                        hangarToggleBtn.Label.text = recalledState ? (ru ? "ВЗЛЁТ" : "LAUNCH") : (ru ? "В АНГАР" : "DOCK");
                    }
                });
            }
        }

        if (frameRect != null)
        {
            MenuTheme.SetAnchoredRect(frameRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(216f, topY), new Vector2(518f, topY - 92f));
        }

        Transform oldInfo = frameRect != null ? frameRect.Find("DroneInfoText") : null;
        if (oldInfo != null) oldInfo.gameObject.SetActive(false);

        Transform slotsRoot = frameRect != null ? frameRect.Find("DroneSlotsRow") : null;
        if (slotsRoot == null && frameRect != null)
        {
            GameObject rowGo = new GameObject("DroneSlotsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(frameRect, false);
            RectTransform rowRect = rowGo.GetComponent<RectTransform>();
            MenuTheme.SetAnchoredRect(rowRect, Vector2.zero, Vector2.one, new Vector2(14f, 10f), new Vector2(-14f, -36f));

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            slotsRoot = rowGo.transform;

            for (int i = 0; i < 4; i++)
            {
                GameObject slotGo = new GameObject("DroneSlot_" + (i + 1), typeof(RectTransform), typeof(Image), typeof(EventTrigger));
                slotGo.transform.SetParent(slotsRoot, false);
                slotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 48f);
                Image bg = slotGo.GetComponent<Image>();
                bg.color = MenuTheme.EmptyChipBg;

                Image iconImg = MenuTheme.CreateImage("Icon", slotGo.transform, Color.white);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                MenuTheme.Stretch(iconImg.rectTransform, new Vector2(5f, 5f), new Vector2(-5f, -5f));

                TMP_Text badge = MenuTheme.CreateText("Badge", slotGo.transform, string.Empty, 10, FontStyles.Bold, MenuTheme.GoldAccentColor);
                badge.alignment = TextAlignmentOptions.BottomRight;
                MenuTheme.SetAnchoredRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-3f, -2f));
            }
        }

        if (slotsRoot != null)
        {
            ShipDataSO activeShip = sceneController != null && sceneController.CurrentEquipmentState != null
                ? sceneController.CurrentEquipmentState.ShipData
                : null;
            int shipBase = activeShip != null
                ? Mathf.Max(1, activeShip.startingDroneCount) + (activeShip.spawnSupportCorvette ? 1 : 0)
                : 1;
            int shipMax = activeShip != null ? Mathf.Max(shipBase, activeShip.maxDroneSlots) : 4;
            int activeCount = Mathf.Clamp(shipBase + CompanionDroneService.BonusDroneSlots, 1, shipMax);
            int displaySlotCount = Mathf.Max(4, shipMax);

            // Ensure DroneSlotsRow has enough slots for ships with >4 hangar slots (e.g. 6 drones)
            while (slotsRoot.childCount < displaySlotCount)
            {
                int slotIdx = slotsRoot.childCount + 1;
                GameObject slotGo = new GameObject("DroneSlot_" + slotIdx, typeof(RectTransform), typeof(Image), typeof(EventTrigger));
                slotGo.transform.SetParent(slotsRoot, false);
                slotGo.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 48f);
                Image bg = slotGo.GetComponent<Image>();
                bg.color = MenuTheme.EmptyChipBg;

                Image iconImg = MenuTheme.CreateImage("Icon", slotGo.transform, Color.white);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                MenuTheme.Stretch(iconImg.rectTransform, new Vector2(5f, 5f), new Vector2(-5f, -5f));

                TMP_Text badge = MenuTheme.CreateText("Badge", slotGo.transform, string.Empty, 10, FontStyles.Bold, MenuTheme.GoldAccentColor);
                badge.alignment = TextAlignmentOptions.BottomRight;
                MenuTheme.SetAnchoredRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-3f, -2f));
            }

            // Fit 5+ slots neatly inside the hangar row width
            HorizontalLayoutGroup hlgFit = slotsRoot.GetComponent<HorizontalLayoutGroup>();
            float slotSize = displaySlotCount <= 4 ? 48f : (displaySlotCount == 5 ? 44f : 38f);
            if (hlgFit != null) hlgFit.spacing = displaySlotCount <= 4 ? 12f : 6f;

            bool isRu = GameSettingsService.IsRussian;
            Sprite droneSprite = ResolveCurrentDroneSprite();
            string variantName = CompanionDroneService.GetVariantDisplayName(isRu);

            for (int i = 0; i < slotsRoot.childCount; i++)
            {
                Transform slotTf = slotsRoot.GetChild(i);
                bool visible = i < displaySlotCount;
                slotTf.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransform droneSlotRt = slotTf as RectTransform;
                if (droneSlotRt != null) droneSlotRt.sizeDelta = new Vector2(slotSize, slotSize);
                bool unlocked = i < activeCount;
                Image bg = slotTf.GetComponent<Image>();
                if (bg != null) bg.color = unlocked ? MenuTheme.PrimaryFrameBg : MenuTheme.EmptyChipBg;
                MenuTheme.EnsureBorder(slotTf.gameObject, unlocked ? MenuTheme.AccentFrameOutline : MenuTheme.StatsFrameOutline, unlocked ? 1.4f : 1f);

                Image iconImg = slotTf.Find("Icon")?.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.sprite = unlocked ? droneSprite : null;
                    iconImg.enabled = unlocked && droneSprite != null;
                    iconImg.color = unlocked ? Color.white : Color.clear;
                }

                TMP_Text badge = slotTf.Find("Badge")?.GetComponent<TMP_Text>();
                if (badge != null)
                {
                    badge.text = unlocked ? "D" + (i + 1) : (i >= shipMax ? "MAX" : "LOCK");
                    badge.color = unlocked ? MenuTheme.GoldAccentColor : MenuTheme.MutedTextColor;
                }

                Transform lvlTf = slotTf.Find("LevelBadge");
                TMP_Text lvlBadge = lvlTf != null ? lvlTf.GetComponent<TMP_Text>() : null;
                if (lvlBadge == null)
                {
                    lvlBadge = MenuTheme.CreateText("LevelBadge", slotTf, string.Empty, 9, FontStyles.Bold, MenuTheme.AccentFrameOutline);
                    lvlBadge.alignment = TextAlignmentOptions.TopLeft;
                    MenuTheme.SetAnchoredRect(lvlBadge.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 2f), new Vector2(-2f, -2f));
                }
                var pShip = sceneController != null ? sceneController.GetPlayerShipForExternalSystems() : null;
                int dLvl = pShip != null ? Mathf.Max(1, pShip.Level) : 1;
                lvlBadge.text = unlocked ? ((isRu ? "Ур." : "Lv.") + dLvl) : string.Empty;

                EventTrigger trigger = slotTf.GetComponent<EventTrigger>();
                if (trigger != null)
                {
                    trigger.triggers.Clear();
                    RectTransform slotRt = slotTf as RectTransform;
                    int slotIdx = i;
                    AddEventTrigger(trigger, EventTriggerType.PointerEnter, () => ShowDroneTooltip(slotIdx, unlocked, variantName, slotRt));
                    AddEventTrigger(trigger, EventTriggerType.PointerExit, HideTooltip);
                }
            }
        }
    }

    private Sprite ResolveCurrentDroneSprite()
    {
        if (CompanionDroneService.Current != null)
        {
            SpriteRenderer sr = CompanionDroneService.Current.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null) return sr.sprite;
        }
        ShipDataSO ship = sceneController != null && sceneController.CurrentEquipmentState != null ? sceneController.CurrentEquipmentState.ShipData : null;
        if (ship != null && ship.companionDronePrefab != null)
        {
            SpriteRenderer sr = ship.companionDronePrefab.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) return sr.sprite;
        }
        return null;
    }

    private void ShowDroneTooltip(int slotIndex, bool unlocked, string variantName, RectTransform sourceRect)
    {
        Transform panel = rootRect != null ? rootRect.Find("Panel") : null;
        EnsureTooltip(panel != null ? panel : transform);
        if (tooltipRect == null) return;

        bool isRu = GameSettingsService.IsRussian;
        tooltipRect.gameObject.SetActive(true);
        tooltipRect.SetAsLastSibling();
        if (tooltipIcon != null)
        {
            Sprite s = ResolveCurrentDroneSprite();
            tooltipIcon.sprite = unlocked ? s : null;
            tooltipIcon.color = Color.white;
            tooltipIcon.preserveAspect = true;
            tooltipIcon.enabled = unlocked && s != null;
            SetRect(tooltipIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -74f), new Vector2(70f, -18f));
        }
        if (tooltipTitleText != null)
        {
            bool isCorvetteSlot = slotIndex == 3 && sceneController?.CurrentEquipmentState?.ShipData?.spawnSupportCorvette == true;
            string roleName = isCorvetteSlot ? (isRu ? "Корвет" : "Corvette") : variantName;
            tooltipTitleText.text = unlocked
                ? (isRu ? $"Дрон <color=#FFD740>{roleName}</color> #{slotIndex + 1}" : $"Drone <color=#FFD740>{roleName}</color> #{slotIndex + 1}")
                : (isRu ? "Заблокированный слот" : "Locked Slot");
            tooltipTitleText.color = unlocked ? Color.white : MenuTheme.MutedTextColor;
            tooltipTitleText.fontSize = 14f;
            tooltipTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            SetRect(tooltipTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(82f, -40f), new Vector2(-14f, -14f));
        }
        if (tooltipRarityText != null)
        {
            tooltipRarityText.text = unlocked ? (isRu ? "АКТИВЕН | Автономный" : "ACTIVE | Autonomous") : (isRu ? "ТРЕБУЕТСЯ ПЕРК [ДРОН +1]" : "REQUIRES [DRONE +1] PERK");
            tooltipRarityText.color = unlocked ? MenuTheme.AccentFrameOutline : MenuTheme.MutedTextColor;
            tooltipRarityText.fontSize = 11.5f;
            tooltipRarityText.textWrappingMode = TextWrappingModes.NoWrap;
            SetRect(tooltipRarityText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(82f, -64f), new Vector2(-14f, -42f));
        }
        if (tooltipStatsText != null)
        {
            var playerShip = sceneController != null ? sceneController.GetPlayerShipForExternalSystems() : null;
            int droneLevel = playerShip != null ? Mathf.Max(1, playerShip.Level) : 1;
            float hpScale = (1f + (droneLevel - 1) * 0.15f) * HomeSectorUpgradeService.GetDroneDurabilityMultiplier();
            float dmgScale = (1f + (droneLevel - 1) * 0.12f) * HomeSectorUpgradeService.GetDroneDamageMultiplier();
            int hpBonusPct = Mathf.RoundToInt((hpScale - 1f) * 100f);
            int dmgBonusPct = Mathf.RoundToInt((dmgScale - 1f) * 100f);

            tooltipStatsText.text = unlocked
                ? (isRu
                    ? $"• Уровень дрона: {droneLevel}\n• Прочность: +{hpBonusPct}%  |  Урон: +{dmgBonusPct}%\n• Автономно атакует врагов и маневрирует"
                    : $"• Drone Level: {droneLevel}\n• Durability: +{hpBonusPct}%  |  Damage: +{dmgBonusPct}%\n• Autonomously engages enemies")
                : (isRu
                    ? "Выберите перк «Дрон +1» при повышении уровня, чтобы разблокировать дополнительный слот."
                    : "Pick [Drone +1] on Level Up to unlock this extra drone bay.");
            SetRect(tooltipStatsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -84f));
        }
        // Скрываем любые лишние дочерние Image (например, старый белый квадрат сравнения), оставляя только фон, иконку и рамку
        for (int c = 0; c < tooltipRect.childCount; c++)
        {
            Transform child = tooltipRect.GetChild(c);
            if (child == null) continue;
            if (tooltipIcon != null && child == tooltipIcon.transform) continue;
            if (child.name == "UIRectBorder" || child.name.Contains("Border")) continue;
            Image extraImg = child.GetComponent<Image>();
            if (extraImg != null && extraImg.sprite == null && extraImg.color.r > 0.9f && extraImg.color.g > 0.9f)
            {
                child.gameObject.SetActive(false);
            }
        }
        PositionTooltip(sourceRect);
    }

    private static void FitEquipmentSlotGrid(Transform frame, string gridName, bool isWeapon, int capacity)
    {
        Transform gridTf = frame != null ? frame.Find(gridName) : null;
        if (gridTf is RectTransform gridRt)
        {
            gridRt.anchorMin = Vector2.zero;
            gridRt.anchorMax = Vector2.one;
            gridRt.offsetMin = new Vector2(12f, 8f);
            gridRt.offsetMax = new Vector2(-12f, -32f);
        }
        GridLayoutGroup grid = gridTf != null ? gridTf.GetComponent<GridLayoutGroup>() : null;
        if (grid != null)
        {
            grid.cellSize = new Vector2(36f, 36f);
            grid.spacing = new Vector2(6f, 6f);
            if (isWeapon)
            {
                if (capacity <= 4)
                {
                    grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                    grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                    grid.constraintCount = 1;
                }
                else
                {
                    grid.startAxis = GridLayoutGroup.Axis.Vertical;
                    grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                    grid.constraintCount = WeaponGridLayout.GridRows;
                }
            }
            else
            {
                if (capacity <= 3)
                {
                    grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                    grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                    grid.constraintCount = 1;
                }
                else
                {
                    grid.startAxis = GridLayoutGroup.Axis.Vertical;
                    grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                    grid.constraintCount = WeaponGridLayout.GridRows;
                }
            }
            grid.childAlignment = TextAnchor.MiddleCenter;
        }
    }

    private static Color ResolveWeaponSlotTint(WeaponDataSO weapon)
    {
        if (weapon == null) return MenuTheme.PrimaryFrameOutline;
        if (weapon.fireMode == FireMode.Beam || weapon.fireMode == FireMode.Hitscan || weapon.name.Contains("ChainLightning"))
        {
            return new Color(0.28f, 0.78f, 1f, 1f);
        }
        if (weapon.fireMode == FireMode.Missile || weapon.name.Contains("Torpedo"))
        {
            return new Color(0.98f, 0.64f, 0.22f, 1f);
        }
        return new Color(0.26f, 0.90f, 0.46f, 1f);
    }

    private void EnsureAbilitiesFrame(Transform panel, float topY)
    {
        if (panel == null) return;
        Transform existing = panel.Find("AbilitiesFrame");
        if (shipSelectionMode)
        {
            if (existing != null) existing.gameObject.SetActive(false);
            return;
        }

        bool isRu = GameSettingsService.IsRussian;
        RectTransform frameRect;
        if (existing != null)
        {
            frameRect = existing as RectTransform;
            frameRect.gameObject.SetActive(true);
        }
        else
        {
            frameRect = MenuTheme.CreateFrame(panel, "AbilitiesFrame", MenuTheme.StatsFrameBg, MenuTheme.HeroFrameOutline);
            MenuTheme.CreateFrameHeader(frameRect, isRu ? "УМЕНИЯ" : "ABILITIES", MenuTheme.HeroFrameOutline);

            GameObject rowGo = new GameObject("AbilitySlotsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(frameRect, false);
            MenuTheme.SetAnchoredRect(rowGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(8f, 6f), new Vector2(-8f, -28f));
            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 5f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            for (int s = 0; s < 5; s++)
            {
                GameObject sGo = new GameObject("AbilitySlot_" + (s + 1), typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
                sGo.transform.SetParent(rowGo.transform, false);
                sGo.GetComponent<RectTransform>().sizeDelta = new Vector2(52f, 50f);
                sGo.GetComponent<Image>().color = MenuTheme.EmptyChipBg;

                TMP_Text title = MenuTheme.CreateText("Name", sGo.transform, string.Empty, 8, FontStyles.Bold, Color.white);
                title.alignment = TextAlignmentOptions.Top;
                title.textWrappingMode = TextWrappingModes.Normal;
                title.enableAutoSizing = true;
                title.fontSizeMin = 5.2f;
                title.fontSizeMax = 8f;
                MenuTheme.SetAnchoredRect(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 13f), new Vector2(-2f, -2f));

                TMP_Text badge = MenuTheme.CreateText("Badge", sGo.transform, string.Empty, 8, FontStyles.Bold, MenuTheme.GoldAccentColor);
                badge.alignment = TextAlignmentOptions.BottomRight;
                MenuTheme.SetAnchoredRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-4f, -2f));
            }
        }

        MenuTheme.SetAnchoredRect(frameRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(216f, topY), new Vector2(518f, topY - 92f));
        Transform rowTf = frameRect.Find("AbilitySlotsRow");
        if (rowTf == null) return;

        ShipDataSO ship = sceneController?.CurrentEquipmentState?.ShipData;
        CombatSpellAndVfxController spellCtrl = sceneController != null ? sceneController.GetComponent<CombatSpellAndVfxController>() : null;
        var activeSpells = new List<CombatSpellAndVfxController.SpellUiSnapshot>(5);
        spellCtrl?.CollectSpellUiSnapshots(activeSpells, isRu);

        for (int i = 0; i < rowTf.childCount; i++)
        {
            Transform child = rowTf.GetChild(i);
            Image bg = child.GetComponent<Image>();
            TMP_Text label = child.Find("Name")?.GetComponent<TMP_Text>();
            TMP_Text badge = child.Find("Badge")?.GetComponent<TMP_Text>();
            Button btn = child.GetComponent<Button>();
            EventTrigger trig = child.GetComponent<EventTrigger>();
            RectTransform rt = child as RectTransform;

            if (i == 0)
            {
                ShipSkillLoadoutService.ResolveSkillStats(
                    ship,
                    out ShipAbilityType resolvedAbility,
                    out string skillName,
                    out float skillCooldown,
                    out float skillCapCost);
                bool hasShipSkill = ship != null && resolvedAbility != ShipAbilityType.None;
                string shortSkillName = hasShipSkill ? ShipSkillLoadoutService.GetSkillShortName(resolvedAbility, isRu) : (isRu ? "Нет" : "None");
                string skillDesc = hasShipSkill ? ShipSkillLoadoutService.GetSkillDescription(resolvedAbility, isRu) : string.Empty;
                Color col = hasShipSkill ? MenuTheme.HeroFrameOutline : MenuTheme.StatsFrameOutline;
                if (bg != null) bg.color = hasShipSkill ? MenuTheme.PrimaryFrameBg : MenuTheme.EmptyChipBg;
                MenuTheme.EnsureBorder(child.gameObject, col, 1.3f);
                if (label != null) label.text = shortSkillName;
                if (badge != null) badge.text = isRu ? "КОРП" : "HULL";
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    if (ship != null)
                    {
                        btn.onClick.AddListener(() =>
                        {
                            var list = ShipSkillLoadoutService.SelectableSkills;
                            int curIdx = System.Array.IndexOf(list, resolvedAbility);
                            ShipAbilityType nextSkill = list[(curIdx + 1) % list.Length];
                            sceneController?.SelectShipSkillFromUi(nextSkill);
                            Refresh(sceneController?.CurrentEquipmentState);
                        });
                    }
                }
                if (trig != null)
                {
                    trig.triggers.Clear();
                    if (hasShipSkill)
                    {
                        AddEventTrigger(trig, EventTriggerType.PointerEnter, () => ShowCustomAbilityTooltip(
                            skillName,
                            isRu ? "БОРТОВОЙ НАВЫК [6]" : "SHIP ABILITY [6]",
                            isRu
                                ? $"{skillDesc}\n\nПерезарядка: {skillCooldown:0.#} сек.\nРасход энергии: {skillCapCost:0}\n\nЛКМ: сменить навык корпуса"
                                : $"{skillDesc}\n\nCooldown: {skillCooldown:0.#}s\nCost: {skillCapCost:0}\n\nLMB: cycle hull skill",
                            col,
                            rt));
                        AddEventTrigger(trig, EventTriggerType.PointerExit, HideTooltip);
                    }
                }
                continue;
            }

            int spellSlotIdx = i - 1;
            bool hasSpell = spellCtrl != null && spellSlotIdx < activeSpells.Count;
            if (hasSpell)
            {
                var snap = activeSpells[spellSlotIdx];
                if (bg != null) bg.color = Color.Lerp(MenuTheme.PrimaryFrameBg, snap.Accent, 0.22f);
                MenuTheme.EnsureBorder(child.gameObject, snap.Accent, 1.4f);
                if (label != null) label.text = snap.Name;
                if (badge != null) badge.text = snap.Rank > 1 ? ("Ур." + snap.Rank) : "Ур.1";

                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() =>
                    {
                        CycleOrReplaceAbility(spellCtrl, snap.Id);
                        Refresh(sceneController?.CurrentEquipmentState);
                    });
                }
                if (trig != null)
                {
                    trig.triggers.Clear();
                    AddEventTrigger(trig, EventTriggerType.PointerEnter, () => ShowCustomAbilityTooltip(
                        snap.Name,
                        (isRu ? "БОЕВОЕ УМЕНИЕ | Уровень " : "COMBAT ABILITY | Lv.") + snap.Rank,
                        GetCombatSpellDescription(snap.Id, isRu) + (isRu ? "\n\nАвтоматически активируется в бою.\nЛКМ: заменить на другое\nПКМ: удалить умение" : "\n\nAuto-activates in combat.\nLMB: replace with another\nRMB: remove ability"),
                        snap.Accent,
                        rt));
                    AddEventTrigger(trig, EventTriggerType.PointerExit, HideTooltip);
                    AddEventTrigger(trig, EventTriggerType.PointerClick, ev =>
                    {
                        if (ev is PointerEventData ped && ped.button == PointerEventData.InputButton.Right)
                        {
                            spellCtrl.RemoveSpell(snap.Id);
                            HideTooltip();
                            Refresh(sceneController?.CurrentEquipmentState);
                        }
                    });
                }
            }
            else
            {
                if (bg != null) bg.color = MenuTheme.EmptyChipBg;
                MenuTheme.EnsureBorder(child.gameObject, MenuTheme.StatsFrameOutline, 1.0f);
                if (label != null) label.text = "+";
                if (badge != null) badge.text = string.Empty;
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    if (spellCtrl != null)
                    {
                        btn.onClick.AddListener(() =>
                        {
                            UnlockFirstAvailableAbility(spellCtrl);
                            Refresh(sceneController?.CurrentEquipmentState);
                        });
                    }
                }
                if (trig != null)
                {
                    trig.triggers.Clear();
                    AddEventTrigger(trig, EventTriggerType.PointerEnter, () => ShowCustomAbilityTooltip(
                        isRu ? "Пустая ячейка умения" : "Empty Ability Slot",
                        isRu ? "СЛОТ СИСТЕМЫ УМЕНИЙ" : "ABILITY BAY",
                        isRu ? "Нажмите ЛКМ, чтобы активировать бортовое умение." : "Click to equip an available combat ability.",
                        MenuTheme.StatsFrameOutline,
                        rt));
                    AddEventTrigger(trig, EventTriggerType.PointerExit, HideTooltip);
                }
            }
        }
    }

    private static void UnlockFirstAvailableAbility(CombatSpellAndVfxController spellCtrl)
    {
        if (spellCtrl == null) return;
        for (int i = 0; i < 5; i++)
        {
            var id = (CombatSpellAndVfxController.SpellId)i;
            if (spellCtrl.GetSpellRank(id) <= 0)
            {
                spellCtrl.UpgradeSpell(id);
                return;
            }
        }
    }

    private static string GetCombatSpellDescription(CombatSpellAndVfxController.SpellId id, bool isRu)
    {
        switch (id)
        {
            case CombatSpellAndVfxController.SpellId.ChainLightning:
                return isRu ? "Бьёт дугой молнии, перескакивающей между ближайшими врагами." : "Fires an arc of lightning chaining between nearby enemies.";
            case CombatSpellAndVfxController.SpellId.PlasmaNova:
                return isRu ? "Выпускает вокруг корабля волну плазмы, наносящую урон всем врагам в радиусе." : "Releases an expanding plasma ring damaging all nearby enemies.";
            case CombatSpellAndVfxController.SpellId.OrbitBlades:
                return isRu ? "Запускает защитные орбитальные дроны-спутники, поражающие врагов при контакте." : "Deploys orbiting defense satellites that strike enemies on contact.";
            case CombatSpellAndVfxController.SpellId.MeteorStrike:
                return isRu ? "Вызывает удар тяжёлых осколков по скоплению врагов с уроном по области." : "Calls down heavy shard impacts dealing area damage to enemy clusters.";
            case CombatSpellAndVfxController.SpellId.ArcaneBarrage:
                return isRu ? "Выпускает залп самонаводящихся энерго-снарядов по целям вокруг." : "Launches a volley of homing energy bolts at surrounding targets.";
            default:
                return isRu ? "Боевая система корабля." : "Ship combat system.";
        }
    }

    private static void CycleOrReplaceAbility(CombatSpellAndVfxController spellCtrl, CombatSpellAndVfxController.SpellId currentId)
    {
        if (spellCtrl == null) return;
        int cur = (int)currentId;
        for (int step = 1; step <= 5; step++)
        {
            var candidate = (CombatSpellAndVfxController.SpellId)((cur + step) % 5);
            if (spellCtrl.GetSpellRank(candidate) <= 0)
            {
                spellCtrl.RemoveSpell(currentId);
                spellCtrl.UpgradeSpell(candidate);
                return;
            }
        }
    }

    private void ShowCustomAbilityTooltip(string title, string sub, string desc, Color borderCol, RectTransform sourceRect)
    {
        Transform panel = rootRect != null ? rootRect.Find("Panel") : null;
        EnsureTooltip(panel != null ? panel : transform);
        if (tooltipRect == null) return;

        NormalizeTooltipLayout();
        tooltipRect.gameObject.SetActive(true);
        tooltipRect.SetAsLastSibling();

        Outline outline = tooltipRect.GetComponent<Outline>();
        if (outline != null) outline.effectColor = borderCol;
        if (tooltipIcon != null) tooltipIcon.enabled = false;
        if (tooltipTitleText != null)
        {
            tooltipTitleText.text = title;
            tooltipTitleText.color = borderCol;
        }
        if (tooltipRarityText != null)
        {
            tooltipRarityText.text = sub;
            tooltipRarityText.color = MenuTheme.GoldAccentColor;
        }
        if (tooltipStatsText != null)
        {
            tooltipStatsText.text = desc;
        }
        PositionTooltip(sourceRect);
    }

    private void RefreshInventoryMultiSlotSpans(ShipEquipmentState state)
    {
        if (inventoryContainer == null) return;
        Transform invFrame = inventoryContainer.parent;
        if (invFrame == null) return;

        Transform overlayTf = invFrame.Find("MultiSlotSpansOverlay");
        if (overlayTf != null)
        {
            for (int c = overlayTf.childCount - 1; c >= 0; c--)
            {
                GameObject old = overlayTf.GetChild(c).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
        }

        if (state == null || (state.OwnedWeapons == null && state.OwnedModules == null)) return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(inventoryContainer);

        bool createdAny = false;
        List<int> coveredCells = new List<int>(6);
        int limitW = state.OwnedWeapons != null ? Mathf.Min(state.OwnedWeapons.Count, inventorySlots.Count) : 0;
        for (int i = 0; i < limitW; i++)
        {
            WeaponDataSO w = state.OwnedWeapons[i];
            if (w == null || w.TotalSlotCount <= 1) continue;

            if (overlayTf == null)
            {
                GameObject ovGo = new GameObject("MultiSlotSpansOverlay", typeof(RectTransform));
                ovGo.transform.SetParent(invFrame, false);
                RectTransform ovRt = ovGo.GetComponent<RectTransform>();
                ovRt.anchorMin = inventoryContainer.anchorMin;
                ovRt.anchorMax = inventoryContainer.anchorMax;
                ovRt.offsetMin = inventoryContainer.offsetMin;
                ovRt.offsetMax = inventoryContainer.offsetMax;
                overlayTf = ovGo.transform;
            }
            overlayTf.SetAsLastSibling();

            WeaponGridLayout.CollectInventoryRectIndices(i, w.SlotWidth, w.SlotHeight, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows, coveredCells);
            if (coveredCells.Count == 0) continue;

            if (TryCreateSpanCard(overlayTf, inventorySlots, coveredCells, $"InvWepSpan_{i}_{w.SlotWidth}x{w.SlotHeight}", w.icon, ResolveWeaponSlotTint(w), $"{w.SlotWidth}x{w.SlotHeight}", 10))
            {
                createdAny = true;
            }
        }

        int limitM = state.OwnedModules != null ? Mathf.Min(state.OwnedModules.Count, inventorySlots.Count) : 0;
        for (int i = 0; i < limitM; i++)
        {
            ModuleDataSO m = state.OwnedModules[i];
            if (m == null || m.TotalSlotCount <= 1) continue;

            if (overlayTf == null)
            {
                GameObject ovGo = new GameObject("MultiSlotSpansOverlay", typeof(RectTransform));
                ovGo.transform.SetParent(invFrame, false);
                RectTransform ovRt = ovGo.GetComponent<RectTransform>();
                ovRt.anchorMin = inventoryContainer.anchorMin;
                ovRt.anchorMax = inventoryContainer.anchorMax;
                ovRt.offsetMin = inventoryContainer.offsetMin;
                ovRt.offsetMax = inventoryContainer.offsetMax;
                overlayTf = ovGo.transform;
            }
            overlayTf.SetAsLastSibling();

            WeaponGridLayout.CollectInventoryRectIndices(i, m.SlotWidth, m.SlotHeight, ShipEquipmentState.InventoryColumns, ShipEquipmentState.InventoryRows, coveredCells);
            if (coveredCells.Count == 0) continue;

            if (TryCreateSpanCard(overlayTf, inventorySlots, coveredCells, $"InvModSpan_{i}_{m.SlotWidth}x{m.SlotHeight}", m.icon, GetRarityColor(m.rarity), $"{m.SlotWidth}x{m.SlotHeight}", 10))
            {
                createdAny = true;
            }
        }

        if (overlayTf != null) overlayTf.gameObject.SetActive(createdAny);
    }

    private void RefreshModuleMultiSlotSpans(ShipEquipmentState state, int shipModuleCapacity)
    {
        if (modulesContainer == null) return;
        Transform modulesFrame = modulesContainer.parent;
        if (modulesFrame == null) return;

        Transform overlayTf = modulesFrame.Find("MultiSlotSpansOverlay");
        if (overlayTf != null)
        {
            for (int c = overlayTf.childCount - 1; c >= 0; c--)
            {
                GameObject oldSpan = overlayTf.GetChild(c).gameObject;
                oldSpan.SetActive(false);
                Destroy(oldSpan);
            }
        }

        if (state == null || state.InstalledModules == null) return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(modulesContainer);

        bool createdAny = false;
        List<int> coveredCells = new List<int>(6);
        int limit = Mathf.Min(state.InstalledModules.Count, Mathf.Min(shipModuleCapacity, moduleSlots.Count));
        for (int i = 0; i < limit; i++)
        {
            ModuleDataSO m = state.InstalledModules[i];
            if (m == null || m.TotalSlotCount <= 1) continue;

            if (overlayTf == null)
            {
                GameObject ovGo = new GameObject("MultiSlotSpansOverlay", typeof(RectTransform));
                ovGo.transform.SetParent(modulesFrame, false);
                RectTransform ovRt = ovGo.GetComponent<RectTransform>();
                ovRt.anchorMin = modulesContainer.anchorMin;
                ovRt.anchorMax = modulesContainer.anchorMax;
                ovRt.offsetMin = modulesContainer.offsetMin;
                ovRt.offsetMax = modulesContainer.offsetMax;
                overlayTf = ovGo.transform;
            }
            overlayTf.SetAsLastSibling();

            WeaponGridLayout.CollectModuleOccupiedIndices(i, m, limit, coveredCells);
            if (coveredCells.Count == 0) continue;

            if (TryCreateSpanCard(overlayTf, moduleSlots, coveredCells, $"ModSpan_{i}_{m.SlotWidth}x{m.SlotHeight}", m.icon, GetRarityColor(m.rarity), $"{m.SlotWidth}x{m.SlotHeight}", 9))
            {
                createdAny = true;
            }
        }

        if (overlayTf != null) overlayTf.gameObject.SetActive(createdAny);
    }

    private bool TryCreateSpanCard(Transform overlayTf, List<EquipmentSlotView> slots, List<int> coveredCells, string cardName, Sprite icon, Color accent, string sizeBadge, int badgeFontSize)
    {
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        bool hasBounds = false;
        for (int c = 0; c < coveredCells.Count; c++)
        {
            int idx = coveredCells[c];
            if (idx < 0 || idx >= slots.Count) continue;
            RectTransform cellRt = slots[idx]?.RectTransform;
            if (cellRt == null) continue;
            float cMinX = cellRt.anchoredPosition.x - cellRt.rect.width * cellRt.pivot.x;
            float cMaxX = cellRt.anchoredPosition.x + cellRt.rect.width * (1f - cellRt.pivot.x);
            float cMaxY = cellRt.anchoredPosition.y + cellRt.rect.height * (1f - cellRt.pivot.y);
            float cMinY = cellRt.anchoredPosition.y - cellRt.rect.height * cellRt.pivot.y;
            if (!hasBounds) { minX = cMinX; maxX = cMaxX; minY = cMinY; maxY = cMaxY; hasBounds = true; }
            else { minX = Mathf.Min(minX, cMinX); maxX = Mathf.Max(maxX, cMaxX); minY = Mathf.Min(minY, cMinY); maxY = Mathf.Max(maxY, cMaxY); }
        }

        if (!hasBounds) return false;
        GameObject card = new GameObject(cardName, typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlayTf, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0f, 1f);
        cardRt.anchorMax = new Vector2(0f, 1f);
        cardRt.pivot = new Vector2(0f, 1f);
        cardRt.anchoredPosition = new Vector2(minX, maxY);
        cardRt.sizeDelta = new Vector2(Mathf.Max(36f, maxX - minX), Mathf.Max(36f, maxY - minY));

        Image bg = card.GetComponent<Image>();
        bg.color = Color.Lerp(new Color(0.08f, 0.16f, 0.25f, 0.96f), accent, 0.28f);
        bg.raycastTarget = false;
        MenuTheme.EnsureBorder(card, accent, 1.8f);

        if (icon != null)
        {
            Image ico = CreateImage("SpanIcon", cardRt, Color.white);
            ico.sprite = icon;
            ico.preserveAspect = true;
            ico.raycastTarget = false;
            SetRect(ico.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 5f), new Vector2(-5f, -5f));
        }

        TMP_Text badge = CreateText("SpanBadge", cardRt, sizeBadge, badgeFontSize, FontStyle.Bold, MenuTheme.GoldAccentColor);
        badge.alignment = TextAlignmentOptions.BottomRight;
        SetRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-4f, -2f));
        return true;
    }

    private void RefreshWeaponMultiSlotSpans(ShipEquipmentState state, int shipWeaponCapacity)
    {
        if (weaponsContainer == null)
        {
            return;
        }

        Transform weaponsFrame = weaponsContainer.parent;
        if (weaponsFrame == null)
        {
            return;
        }

        Transform overlayTf = weaponsFrame.Find("MultiSlotSpansOverlay");
        if (overlayTf != null)
        {
            for (int c = overlayTf.childCount - 1; c >= 0; c--)
            {
                GameObject oldSpan = overlayTf.GetChild(c).gameObject;
                oldSpan.SetActive(false);
                Destroy(oldSpan);
            }
        }

        if (state == null || state.InstalledWeapons == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(weaponsContainer);

        bool createdAny = false;
        List<int> coveredCells = new List<int>(6);
        int limit = Mathf.Min(state.InstalledWeapons.Count, Mathf.Min(shipWeaponCapacity, weaponSlots.Count));
        for (int i = 0; i < limit; i++)
        {
            WeaponDataSO w = state.InstalledWeapons[i];
            if (w == null || w.TotalSlotCount <= 1)
            {
                continue;
            }

            if (overlayTf == null)
            {
                GameObject ovGo = new GameObject("MultiSlotSpansOverlay", typeof(RectTransform));
                ovGo.transform.SetParent(weaponsFrame, false);
                RectTransform ovRt = ovGo.GetComponent<RectTransform>();
                ovRt.anchorMin = weaponsContainer.anchorMin;
                ovRt.anchorMax = weaponsContainer.anchorMax;
                ovRt.offsetMin = weaponsContainer.offsetMin;
                ovRt.offsetMax = weaponsContainer.offsetMax;
                overlayTf = ovGo.transform;
            }
            overlayTf.SetAsLastSibling();

            WeaponGridLayout.CollectOccupiedIndices(i, w, limit, coveredCells);
            if (coveredCells.Count == 0) continue;

            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            bool hasBounds = false;

            for (int c = 0; c < coveredCells.Count; c++)
            {
                int idx = coveredCells[c];
                if (idx < 0 || idx >= weaponSlots.Count) continue;
                RectTransform cellRt = weaponSlots[idx]?.RectTransform;
                if (cellRt == null) continue;

                float cMinX = cellRt.anchoredPosition.x - cellRt.rect.width * cellRt.pivot.x;
                float cMaxX = cellRt.anchoredPosition.x + cellRt.rect.width * (1f - cellRt.pivot.x);
                float cMaxY = cellRt.anchoredPosition.y + cellRt.rect.height * (1f - cellRt.pivot.y);
                float cMinY = cellRt.anchoredPosition.y - cellRt.rect.height * cellRt.pivot.y;

                if (!hasBounds)
                {
                    minX = cMinX; maxX = cMaxX; minY = cMinY; maxY = cMaxY;
                    hasBounds = true;
                }
                else
                {
                    if (cMinX < minX) minX = cMinX;
                    if (cMaxX > maxX) maxX = cMaxX;
                    if (cMinY < minY) minY = cMinY;
                    if (cMaxY > maxY) maxY = cMaxY;
                }
            }

            if (hasBounds)
            {
                Color rarityCol = GetRarityColor(w.rarity);
                float width = Mathf.Max(36f, maxX - minX);
                float height = Mathf.Max(36f, maxY - minY);

                GameObject card = new GameObject($"MultiSpan_{i}_{w.SlotWidth}x{w.SlotHeight}", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(overlayTf, false);
                RectTransform cardRt = card.GetComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0f, 1f);
                cardRt.anchorMax = new Vector2(0f, 1f);
                cardRt.pivot = new Vector2(0f, 1f);
                cardRt.anchoredPosition = new Vector2(minX, maxY);
                cardRt.sizeDelta = new Vector2(width, height);

                Image bg = card.GetComponent<Image>();
                bg.color = Color.Lerp(new Color(0.08f, 0.16f, 0.25f, 0.96f), rarityCol, 0.30f);
                bg.raycastTarget = false;
                MenuTheme.EnsureBorder(card, rarityCol, 1.8f);

                if (w.icon != null)
                {
                    Image ico = CreateImage("SpanIcon", cardRt, Color.white);
                    ico.sprite = w.icon;
                    ico.preserveAspect = true;
                    ico.raycastTarget = false;
                    SetRect(ico.rectTransform, Vector2.zero, Vector2.one, new Vector2(5f, 6f), new Vector2(-5f, -5f));
                }

                TMP_Text badge = CreateText("SpanBadge", cardRt, $"{w.SlotWidth}x{w.SlotHeight}", 9, FontStyle.Bold, MenuTheme.GoldAccentColor);
                badge.alignment = TextAlignmentOptions.BottomRight;
                SetRect(badge.rectTransform, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-4f, -2f));
                createdAny = true;
            }
        }

        if (overlayTf != null)
        {
            overlayTf.gameObject.SetActive(createdAny);
        }
    }

    private void SelectShipFromUi(int shipIndex)
    {
        if (sceneController == null)
        {
            return;
        }

        var ships = sceneController.GetAvailableShips();
        if (ships != null && shipIndex >= 0 && shipIndex < ships.Count && !MetaProgressionService.IsShipUnlocked(ships[shipIndex]))
        {
            return;
        }
        sceneController.SelectShipFromUi(shipIndex);
        Refresh(sceneController.CurrentEquipmentState);
    }

    /// <summary>Класс и краткое описание корабля под блоками Оружие/Модули.</summary>
    private void RefreshShipDescription(ShipDataSO ship)
    {
        if (shipDescFrameObject != null)
        {
            shipDescFrameObject.SetActive(shipSelectionMode);
        }

        if (shipClassText != null)
        {
            shipClassText.text = ship != null ? BuildShipClassLabel(ship) : "КЛАСС КОРАБЛЯ";
        }

        if (shipDescriptionText != null)
        {
            shipDescriptionText.text = ship != null ? BuildShipDescription(ship) : "-";
        }
    }

    private static string BuildShipClassLabel(ShipDataSO ship)
    {
        switch (ship.shipClass)
        {
            case ShipClass.Light: return "ЛЕГКИЙ КЛАСС";
            case ShipClass.Heavy: return "ТЯЖЁЛЫЙ КЛАСС";
            default: return "СРЕДНИЙ КЛАСС";
        }
    }

    private static string BuildShipDescription(ShipDataSO ship)
    {
        string role = !string.IsNullOrWhiteSpace(ship.roleRu) ? ship.roleRu : ship.role;
        string description = !string.IsNullOrWhiteSpace(ship.descriptionRu) ? ship.descriptionRu : ship.description;

        System.Text.StringBuilder builder = new System.Text.StringBuilder(200);
        if (!string.IsNullOrWhiteSpace(role))
        {
            builder.AppendLine(role);
        }

        int weaponFilled = ShipLoadoutSummaryView.CountNonNull(ship.startingWeapons);
        int moduleFilled = ShipLoadoutSummaryView.CountNonNull(ship.startingModules);
        string ability = ShipLoadoutSummaryView.GetAbilityLabel(ship, null);
        string abilityRu = ship.shipAbility == ShipAbilityType.TeleportBehindTarget
            ? "Телепорт"
            : ship.shipAbility == ShipAbilityType.RepairAura
                ? "Ремонтная аура"
                : "Нет";

        builder.Append("Оружие ").Append(weaponFilled).Append('/').Append(Mathf.Max(0, ship.weaponSlotCount))
            .Append(" | Модули ").Append(moduleFilled).Append('/').Append(Mathf.Max(0, ship.moduleSlotCount))
            .Append(" | Навык: ").Append(abilityRu)
            .Append(" | Дрон: ").Append(ship.companionDroneEnabled ? "Да" : "Нет")
            .AppendLine();

        builder.Append("Скорость ").Append(ship.maxSpeed.ToString("0.0"))
            .Append(" | Щит ").Append(Mathf.RoundToInt(ship.maxShield))
            .Append(" | Броня ").Append(Mathf.RoundToInt(ship.maxArmor))
            .Append(" | Корпус ").Append(Mathf.RoundToInt(ship.maxHull))
            .AppendLine();

        if (!string.IsNullOrWhiteSpace(description))
        {
            builder.Append(description);
        }

        return builder.ToString();
    }

    private void ShowShipTooltip(ShipDataSO ship, RectTransform sourceRect)
    {
        if (ship == null)
        {
            HideTooltip();
            return;
        }

        EnsureTooltip(rootRect != null ? rootRect : transform);
        if (tooltipRect == null)
        {
            return;
        }

        tooltipRect.gameObject.SetActive(true);
        tooltipRect.SetAsLastSibling();

        Outline outline = tooltipRect.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = ship.accentColor;
        }

        bool unlocked = MetaProgressionService.IsShipUnlocked(ship);
        if (tooltipIcon != null)
        {
            tooltipIcon.sprite = ship.shipIcon;
            tooltipIcon.color = !unlocked
                ? new Color(0.28f, 0.30f, 0.35f, 0.6f)
                : (ship.shipIcon != null ? Color.white : ship.accentColor);
            tooltipIcon.enabled = true;
        }

        if (tooltipTitleText != null)
        {
            tooltipTitleText.text = ship.displayName;
            tooltipTitleText.color = !unlocked ? new Color(0.62f, 0.66f, 0.72f, 1f) : ship.accentColor;
        }

        if (tooltipRarityText != null)
        {
            tooltipRarityText.text = !unlocked
                ? (GameSettingsService.IsRussian ? "КОРПУС ЗАБЛОКИРОВАН" : "HULL LOCKED")
                : (BuildShipClassLabel(ship) + "  |  " + (!string.IsNullOrWhiteSpace(ship.roleRu) ? ship.roleRu : ship.role));
            tooltipRarityText.color = !unlocked ? MenuTheme.GoldAccentColor : new Color(0.82f, 0.92f, 1f);
        }

        if (tooltipStatsText != null)
        {
            tooltipStatsText.text = !unlocked
                ? MetaProgressionService.GetUnlockQuestText(ship, GameSettingsService.IsRussian)
                : BuildShipDescription(ship);
        }

        PositionTooltip(sourceRect);
    }

    private void EnsureUi()
    {
        if (rootRect != null)
        {
            return;
        }

        Canvas canvas = GetCanvas();
        if (canvas == null)
        {
            return;
        }

        Transform authoredRoot = canvas.transform.Find("EquipmentMenu");
        if (authoredRoot != null && BindAuthoredUi(authoredRoot))
        {
            return;
        }

        BuildFallbackUi(canvas.transform);
    }

    private bool BindAuthoredUi(Transform root)
    {
        rootRect = root as RectTransform;
        if (rootRect == null)
        {
            return false;
        }

        Transform panel = root.Find("Panel");
        if (panel == null)
        {
            return false;
        }

                weaponsContainer = FindRect(panel, "WeaponsFrame/WeaponsContent");
        weaponsReserveContainer = FindRect(panel, "WeaponsFrame/WeaponsReserveContent");
                modulesContainer = FindRect(panel, "ModulesFrame/ModulesContent");
        modulesReserveContainer = FindRect(panel, "ModulesFrame/ModulesReserveContent");
        inventoryContainer = FindRect(panel, "InventoryFrame/Content");
        shipPortraitImage = FindImage(panel, "ShipFrame/ShipPortrait");
        shipNameText = FindText(panel, "ShipFrame/ShipName");
        shipRoleText = FindText(panel, "ShipFrame/ShipRole");
        statsText = FindText(panel, "StatsFrame/StatsText");
        hintText = FindText(panel, "Hint");
        closeButton = FindButton(panel, "CloseButton");

        // Авторенная рамка описания корабля (класс + краткое описание) под блоками Оружие/Модули.
        Transform shipDescFrame = panel.Find("ShipDescFrame");
        shipDescFrameObject = shipDescFrame != null ? shipDescFrame.gameObject : null;
        shipClassText = FindText(panel, "ShipDescFrame/ShipClassLabel");
        shipDescriptionText = FindText(panel, "ShipDescFrame/ShipDescription");
        inventoryFrameLabel = FindText(panel, "InventoryFrame/Label");

        if (weaponsContainer == null || modulesContainer == null || inventoryContainer == null)
        {
            return false;
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() => SetVisible(false));
        }

        EnsureTrashSlot(panel);
        EnsureTooltip(panel);
        EnsureMergeButton(panel);
        EnsureBackToStationButton(panel);
        ApplyUnifiedEquipmentStyle(panel);
        return true;
    }

    private void EnsureMergeButton(Transform panel)
    {
        if (panel == null || mergeModulesButton != null) return;
        Transform invFrame = panel.Find("InventoryFrame");
        if (invFrame == null) return;
        Transform existing = invFrame.Find("MergeModulesButton");
        if (existing != null)
        {
            mergeModulesButton = existing.GetComponent<Button>();
            return;
        }
        UiButtonView bv = MenuTheme.CreateButton(
            invFrame,
            "MergeModulesButton",
            GameSettingsService.IsRussian ? "ОБЪЕДИНИТЬ x2" : "MERGE x2",
            new Vector2(1f, 1f),
            new Vector2(-88f, -18f),
            new Vector2(150f, 26f),
            null,
            false,
            11);
        mergeModulesButton = bv != null && bv.Rect != null ? bv.Rect.GetComponent<Button>() : null;
        if (invFrame.Find("OpenBayModeButton") == null)
        {
            UiButtonView bayBv = MenuTheme.CreateButton(
                invFrame,
                "OpenBayModeButton",
                GameSettingsService.IsRussian ? "ОТСЕК [G]" : "BAY [G]",
                new Vector2(1f, 1f),
                new Vector2(-248f, -18f),
                new Vector2(118f, 26f),
                null,
                true,
                11);
            MenuTheme.RebindClick(bayBv, () =>
            {
                SetVisible(false);
                if (sceneController != null)
                {
                    ShipBayGodOfWeaponsUI bay = sceneController.GetComponent<ShipBayGodOfWeaponsUI>();
                    if (bay == null)
                    {
                        bay = sceneController.gameObject.AddComponent<ShipBayGodOfWeaponsUI>();
                        bay.Initialize(sceneController);
                    }
                    bay.SetOpen(true);
                }
            });
        }
        if (mergeModulesButton != null)
        {
            mergeModulesButton.onClick.RemoveAllListeners();
            mergeModulesButton.onClick.AddListener(() =>
            {
                ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
                if (state != null && ModuleSynergyService.TryMergeDuplicateModules(state.OwnedModules, out string merged))
                {
                    CombatJuiceAudio.PlayLevelUp();
                    Refresh(state);
                    if (hintText != null) hintText.text = (GameSettingsService.IsRussian ? "★ Объединено: " : "★ Merged: ") + merged;
                }
                else if (hintText != null)
                {
                    hintText.text = GameSettingsService.IsRussian
                        ? "Нужно 2 одинаковых модуля одной редкости в инвентаре."
                        : "Need 2 identical modules of the same rarity in inventory.";
                }
            });
        }
    }

    private void EnsureBackToStationButton(Transform panel)
    {
        if (panel == null || backToStationButton != null)
        {
            return;
        }

        Transform existing = panel.Find("BackToStationButton");
        if (existing != null)
        {
            backToStationButton = existing.GetComponent<Button>();
        }
        else
        {
            UiButtonView backView = MenuTheme.CreateButton(
                panel,
                "BackToStationButton",
                "< НА СТАНЦИЮ",
                new Vector2(0f, 1f),
                new Vector2(96f, -24f),
                new Vector2(150f, 30f),
                null,
                false,
                12);
            backToStationButton = backView.Rect.GetComponent<Button>();
        }

        if (backToStationButton != null)
        {
            backToStationButton.onClick.RemoveAllListeners();
            backToStationButton.onClick.AddListener(ReturnToStationFromEquipment);
            backToStationButton.gameObject.SetActive(false);
        }

        if (panel.Find("StationPortUpgradesButton") == null)
        {
            UiButtonView upgView = MenuTheme.CreateButton(
                panel,
                "StationPortUpgradesButton",
                GameSettingsService.IsRussian ? "УЛУЧШЕНИЯ ПОРТА" : "PORT UPGRADES",
                new Vector2(0f, 1f),
                new Vector2(262f, -24f),
                new Vector2(165f, 30f),
                null,
                true,
                12);
            MenuTheme.RebindClick(upgView, () =>
            {
                SetVisible(false);
                sceneController?.OpenStationAndPortUpgradesFromUi();
            });
            upgView.Rect.gameObject.SetActive(false);
        }
    }

    private void ReturnToStationFromEquipment()
    {
        Action callback = onBackToStation;
        SetVisible(false);
        callback?.Invoke();
    }

    private void ApplyUnifiedEquipmentStyle(Transform panel)
    {
        if (panel == null)
        {
            return;
        }

        Image panelBg = panel.GetComponent<Image>();
        if (panelBg != null)
        {
            panelBg.color = MenuTheme.WindowBg;
        }
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.WindowOutline, 1.6f);
        MenuTheme.AttachPanelAnimation(panel.gameObject);

        StyleFrameBorder(panel, "ShipFrame", MenuTheme.HeroFrameBg, MenuTheme.HeroFrameOutline);
        StyleFrameBorder(panel, "WeaponsFrame", MenuTheme.PrimaryFrameBg, MenuTheme.AccentFrameOutline);
        StyleFrameBorder(panel, "ModulesFrame", MenuTheme.PrimaryFrameBg, MenuTheme.PrimaryFrameOutline);
        StyleFrameBorder(panel, "StatsFrame", MenuTheme.StatsFrameBg, MenuTheme.StatsFrameOutline);
        StyleFrameBorder(panel, "InventoryFrame", MenuTheme.PrimaryFrameBg, MenuTheme.DangerFrameOutline);
        StyleFrameBorder(panel, "ShipDescFrame", MenuTheme.StatsFrameBg, MenuTheme.StatsFrameOutline);

        if (closeButton != null)
        {
            Image closeBg = closeButton.GetComponent<Image>();
            if (closeBg != null)
            {
                closeBg.color = MenuTheme.ButtonBg;
            }
            MenuTheme.ConfigureButtonStyle(closeButton, closeBg);
            MenuTheme.EnsureBorder(closeButton.gameObject, MenuTheme.ButtonOutline, 1.3f);
            MenuTheme.EnsureButtonAnimator(closeButton.gameObject);
        }

        TMP_Text[] allTexts = panel.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < allTexts.Length; i++)
        {
            if (allTexts[i] != null)
            {
                bool isHeader = allTexts[i].fontSize >= 16f && (allTexts[i].fontStyle & FontStyles.Bold) != 0;
                MenuTheme.ApplyTextStyle(allTexts[i], isHeader);
            }
        }
    }

    private static void StyleFrameBorder(Transform panel, string frameName, Color bgColor, Color borderColor)
    {
        Transform frame = panel.Find(frameName);
        if (frame == null)
        {
            return;
        }

        Image img = frame.GetComponent<Image>();
        if (img != null)
        {
            img.color = bgColor;
        }
        MenuTheme.EnsureBorder(frame.gameObject, borderColor, 1.35f);
    }

    private void BuildFallbackUi(Transform parent)
    {
        GameObject root = new GameObject("EquipmentMenu", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        rootRect = root.GetComponent<RectTransform>();
        Stretch(rootRect);

        Image panel = CreateImage("Panel", rootRect, new Color(0.05f, 0.09f, 0.13f, 0.98f));
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(980f, 560f);
        panelRect.anchoredPosition = Vector2.zero;
        AddOutline(panel.gameObject, new Color(0.18f, 0.42f, 0.58f, 1f));

        TMP_Text title = CreateText("Title", panel.transform, "МЕНЮ СНАРЯЖЕНИЯ", 24, FontStyle.Bold, Color.white);
        title.alignment = TextAlignmentOptions.Center;
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -10f), new Vector2(-24f, -38f));

        closeButton = CreateButton(panel.transform, "CloseButton", "Закрыть", new Vector2(110f, 30f));
        SetRect(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-124f, -12f), new Vector2(-14f, -42f));
        closeButton.onClick.AddListener(() => SetVisible(false));

        RectTransform shipFrame = CreateFrame(panel.transform, "ShipFrame", new Color(0.08f, 0.08f, 0.02f, 0.98f), new Color(0.95f, 0.9f, 0.15f, 1f));
        SetRect(shipFrame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -50f), new Vector2(168f, -164f));
        shipPortraitImage = CreateImage("ShipPortrait", shipFrame, new Color(0.12f, 0.15f, 0.18f, 1f));
        SetRect(shipPortraitImage.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -8f), new Vector2(-8f, -58f));
        shipNameText = CreateText("ShipName", shipFrame, string.Empty, 16, FontStyle.Bold, Color.white);
        shipNameText.alignment = TextAlignmentOptions.Center;
        SetRect(shipNameText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -62f));
        shipRoleText = CreateText("ShipRole", shipFrame, string.Empty, 12, FontStyle.Normal, new Color(0.8f, 0.9f, 1f));
        shipRoleText.alignment = TextAlignmentOptions.Center;
        SetRect(shipRoleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 30f), new Vector2(-8f, -84f));

        RectTransform weaponsFrame = CreateFrame(panel.transform, "WeaponsFrame", new Color(0.05f, 0.18f, 0.26f, 0.98f), new Color(0.08f, 0.62f, 0.92f, 1f));
        SetRect(weaponsFrame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(182f, -50f), new Vector2(492f, -164f));
        CreateFrameLabel(weaponsFrame, "ОРУЖИЕ");
                weaponsContainer = CreateGridContent(weaponsFrame, "WeaponsContent", 3, 42f, new Vector2(12f, 12f), new Vector2(-12f, -38f));

        RectTransform modulesFrame = CreateFrame(panel.transform, "ModulesFrame", new Color(0.05f, 0.15f, 0.21f, 0.98f), new Color(0.16f, 0.48f, 0.66f, 1f));
        SetRect(modulesFrame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(182f, -176f), new Vector2(492f, -290f));
        CreateFrameLabel(modulesFrame, "МОДУЛИ");
                modulesContainer = CreateGridContent(modulesFrame, "ModulesContent", 3, 42f, new Vector2(12f, 12f), new Vector2(-12f, -38f));

        RectTransform statsFrame = CreateFrame(panel.transform, "StatsFrame", new Color(0.11f, 0.11f, 0.12f, 0.98f), new Color(0.5f, 0.5f, 0.5f, 1f));
        SetRect(statsFrame, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(18f, 18f), new Vector2(168f, -176f));
        CreateFrameLabel(statsFrame, "ХАРАКТЕРИСТИКИ");
        statsText = CreateText("StatsText", statsFrame, string.Empty, 13, FontStyle.Normal, Color.white);
        statsText.alignment = TextAlignmentOptions.TopLeft;
        statsText.textWrappingMode = TextWrappingModes.Normal;
        SetRect(statsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 12f), new Vector2(-10f, -38f));

        RectTransform inventoryFrame = CreateFrame(panel.transform, "InventoryFrame", new Color(0.12f, 0.06f, 0.08f, 0.98f), new Color(1f, 0.18f, 0.2f, 1f));
        SetRect(inventoryFrame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(512f, -50f), new Vector2(-18f, -290f));
        CreateFrameLabel(inventoryFrame, "ИНВЕНТАРЬ");
        inventoryContainer = CreateGridContent(inventoryFrame, "Content", InventoryColumns, 42f, new Vector2(12f, 12f), new Vector2(-12f, -38f));

        hintText = CreateText("Hint", panel.transform, string.Empty, 12, FontStyle.Normal, new Color(0.7f, 0.82f, 0.92f));
        hintText.alignment = TextAlignmentOptions.Center;
        SetRect(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 8f), new Vector2(-24f, 28f));

        EnsureTrashSlot(panel.transform);
        EnsureTooltip(panel.transform);
    }

    private void RefreshShip(ShipDataSO ship)
    {
        if (shipPortraitImage != null)
        {
            shipPortraitImage.sprite = ship != null ? ship.shipIcon : null;
            shipPortraitImage.preserveAspect = true;
            shipPortraitImage.color = ship != null && ship.shipIcon != null ? Color.white : new Color(0.12f, 0.15f, 0.18f, 1f);
        }

        if (shipNameText != null)
        {
            shipNameText.text = ship != null && !string.IsNullOrWhiteSpace(ship.displayName) ? ship.displayName : "КОРАБЛЬ";
        }

        if (shipRoleText != null)
        {
            shipRoleText.text = ship != null ? (string.IsNullOrWhiteSpace(ship.roleRu) ? ship.role : ship.roleRu) : string.Empty;
        }
    }

private void RefreshStats(ShipEquipmentState state)
    {
        if (statsText == null)
        {
            return;
        }

        ShipDataSO ship = state != null ? state.ShipData : null;
        if (ship == null)
        {
            statsText.text = string.Empty;
            return;
        }

        float shieldBonus = SumModuleBonus(state, module => module.shieldFlatBonus);
        float armorBonus = SumModuleBonus(state, module => module.armorFlatBonus);
        float hullBonus = SumModuleBonus(state, module => module.hullFlatBonus);
        float capacitorBonus = SumModuleBonus(state, module => module.capacitorFlatBonus);
        float capacitorRegenBonus = SumModuleBonus(state, module => module.capacitorRechargeRateBonus);
        float speedBonus = SumModuleBonus(state, module => module.speedFlatBonus);
        float accelerationBonus = SumModuleBonus(state, module => module.accelerationFlatBonus);
        int weaponSlots = Mathf.Max(ship.weaponSlotCount, state != null && state.InstalledWeapons != null ? state.InstalledWeapons.Count : 0);
        int moduleSlots = Mathf.Max(ship.moduleSlotCount, state != null && state.InstalledModules != null ? state.InstalledModules.Count : 0);

        statsText.text =
            "Скорость: " + FormatStat(ship.maxSpeed, speedBonus, "0.0") + "\n" +
            "Ускорение: " + FormatStat(ship.acceleration, accelerationBonus, "0.0") + "\n" +
            "Поворот: " + ship.rotationSpeed.ToString("0.0") + "\n" +
            "Щит: " + FormatStat(ship.maxShield, shieldBonus, "0") + "\n" +
            "Броня: " + FormatStat(ship.maxArmor, armorBonus, "0") + "\n" +
            "Корпус: " + FormatStat(ship.maxHull, hullBonus, "0") + "\n" +
            "Энергия: " + FormatStat(ship.capacitor, capacitorBonus, "0") + "\n" +
            "Реген. эн.: " + FormatStat(ship.capacitorRechargeRate, capacitorRegenBonus, "0.##") + "\n" +
            "Оружие: " + weaponSlots + "\n" +
            "Модули: " + moduleSlots;
    }

private static float SumModuleBonus(ShipEquipmentState state, Func<ModuleDataSO, float> selector)
    {
        if (state == null || state.InstalledModules == null || selector == null)
        {
            return 0f;
        }

        float total = 0f;
        for (int i = 0; i < state.InstalledModules.Count; i++)
        {
            ModuleDataSO module = state.InstalledModules[i];
            if (module != null)
            {
                total += Mathf.Max(0f, selector(module));
            }
        }

        return total;
    }

    private static string FormatStat(float baseValue, float bonus, string format)
    {
        string text = baseValue.ToString(format);
        if (bonus <= 0.0001f)
        {
            return text;
        }

        return text + " <color=#61ff8f>(+" + bonus.ToString(format) + ")</color>";
    }

    private static void ConfigureGridLayout(RectTransform container, int columns)
    {
        if (container == null)
        {
            return;
        }

        GridLayoutGroup grid = container.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            return;
        }

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, columns);
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
    }

    private static int GetMinimumVisibleSlotCount(params RectTransform[] containers)
    {
        if (containers == null || containers.Length == 0)
        {
            return 0;
        }

        int total = 0;
        for (int i = 0; i < containers.Length; i++)
        {
            RectTransform container = containers[i];
            if (container != null)
            {
                total += Mathf.Max(0, container.childCount);
            }
        }

        return total;
    }


    private void EnsureSlots(List<EquipmentSlotView> slots, int targetCount, string prefix, params RectTransform[] containers)
    {
        if (slots == null)
        {
            return;
        }

        slots.Clear();
        if (containers == null || containers.Length == 0)
        {
            return;
        }

        RectTransform fallbackContainer = null;
        int globalIndex = 0;
        for (int containerIndex = 0; containerIndex < containers.Length; containerIndex++)
        {
            RectTransform container = containers[containerIndex];
            if (container == null)
            {
                continue;
            }

            fallbackContainer = container;
            for (int i = 0; i < container.childCount; i++)
            {
                Transform existing = container.GetChild(i);
                bool shouldShow = globalIndex < targetCount;
                if (existing != null)
                {
                    existing.gameObject.SetActive(shouldShow);
                }

                if (shouldShow)
                {
                    slots.Add(CreateOrBindSlot(container, existing, prefix + "_" + (globalIndex + 1)));
                    globalIndex++;
                }
            }
        }

        while (globalIndex < targetCount && fallbackContainer != null)
        {
            slots.Add(CreateOrBindSlot(fallbackContainer, null, prefix + "_" + (globalIndex + 1)));
            globalIndex++;
        }
    }

    private EquipmentSlotView CreateOrBindSlot(RectTransform parent, Transform existing, string name)
    {
        GameObject slotObject;
        if (existing != null)
        {
            slotObject = existing.gameObject;
        }
        else
        {
            slotObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            slotObject.transform.SetParent(parent, false);
        }

        slotObject.name = name;
        RectTransform slotRect = slotObject.GetComponent<RectTransform>();
        NormalizeSlotRect(slotRect, parent);

        Image background = slotObject.GetComponent<Image>();
        if (background == null)
        {
            background = slotObject.AddComponent<Image>();
        }

        background.sprite = null;
        background.raycastTarget = true;

        Button button = slotObject.GetComponent<Button>();
        if (button == null)
        {
            button = slotObject.AddComponent<Button>();
        }

        button.transition = Selectable.Transition.ColorTint;
        button.targetGraphic = background;

        Image icon = FindImage(slotObject.transform, "Icon");
        if (icon == null)
        {
            icon = CreateImage("Icon", slotObject.transform, Color.white);
        }

        icon.gameObject.SetActive(true);
        NormalizeSlotChildRect(icon.rectTransform, new Vector2(5f, 5f), new Vector2(-5f, -5f));

        TMP_Text label = FindText(slotObject.transform, "Label");
        if (label == null)
        {
            label = CreateText("Label", slotObject.transform, string.Empty, 9, FontStyle.Bold, Color.white);
        }

        label.gameObject.SetActive(true);
        label.alignment = TextAlignmentOptions.Center;
        NormalizeSlotChildRect(label.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        if (slotObject.GetComponent<Outline>() == null)
        {
            AddOutline(slotObject, new Color(0.15f, 0.45f, 0.65f, 1f));
        }

        EventTrigger eventTrigger = slotObject.GetComponent<EventTrigger>();
        if (eventTrigger == null)
        {
            eventTrigger = slotObject.AddComponent<EventTrigger>();
        }

        return new EquipmentSlotView(slotRect, background, icon, label, button, eventTrigger);
    }

    private void EnsureTrashSlot(Transform panel)
    {
        if (trashSlotRect != null || panel == null)
        {
            return;
        }

        Transform existing = panel.Find("TrashSlot");
        if (existing != null)
        {
            trashSlotRect = existing as RectTransform;
            trashSlotImage = existing.GetComponent<Image>();
            trashSlotLabel = FindText(existing, "Label");
        }
        else
        {
            GameObject trashObject = new GameObject("TrashSlot", typeof(RectTransform), typeof(Image));
            trashObject.transform.SetParent(panel, false);
            trashSlotRect = trashObject.GetComponent<RectTransform>();
            trashSlotRect.anchorMin = new Vector2(1f, 0f);
            trashSlotRect.anchorMax = new Vector2(1f, 0f);
            trashSlotRect.pivot = new Vector2(1f, 0f);
            trashSlotRect.sizeDelta = new Vector2(104f, 46f);
            trashSlotRect.anchoredPosition = new Vector2(-22f, 12f);
            trashSlotImage = trashObject.GetComponent<Image>();
            MenuTheme.EnsureBorder(trashObject, MenuTheme.DangerButtonOutline, 1.3f);

            trashSlotLabel = CreateText("Label", trashObject.transform, "МУСОР", 12, FontStyle.Bold, MenuTheme.TitleColor);
            trashSlotLabel.alignment = TextAlignmentOptions.Center;
            Stretch(trashSlotLabel.rectTransform);
        }

        if (trashSlotRect != null)
        {
            trashSlotRect.anchorMin = new Vector2(1f, 0f);
            trashSlotRect.anchorMax = new Vector2(1f, 0f);
            trashSlotRect.pivot = new Vector2(1f, 0f);
            trashSlotRect.sizeDelta = new Vector2(96f, 38f);
            trashSlotRect.anchoredPosition = new Vector2(-20f, 10f);
            MenuTheme.EnsureBorder(trashSlotRect.gameObject, MenuTheme.DangerButtonOutline, 1.3f);

            for (int i = 0; i < trashSlotRect.childCount; i++)
            {
                Transform ch = trashSlotRect.GetChild(i);
                if (ch.name == "_Border") continue;
                Image childImg = ch.GetComponent<Image>();
                if (childImg != null)
                {
                    childImg.preserveAspect = true;
                    MenuTheme.Stretch(childImg.rectTransform, new Vector2(6f, 4f), new Vector2(-6f, -4f));
                }
            }
        }

        if (trashSlotImage == null)
        {
            trashSlotImage = trashSlotRect.gameObject.AddComponent<Image>();
        }

        trashSlotImage.color = new Color(0.22f, 0.06f, 0.05f, 0.96f);
        trashSlotImage.raycastTarget = true;

        if (trashSlotLabel == null)
        {
            trashSlotLabel = CreateText("Label", trashSlotRect, "МУСОР", 12, FontStyle.Bold, new Color(1f, 0.84f, 0.78f));
            trashSlotLabel.alignment = TextAlignmentOptions.Center;
            Stretch(trashSlotLabel.rectTransform);
        }

        EventTrigger trigger = trashSlotRect.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = trashSlotRect.gameObject.AddComponent<EventTrigger>();
        }

        trigger.triggers.Clear();
        AddEventTrigger(trigger, EventTriggerType.PointerEnter, () => SetTrashHighlight(true));
        AddEventTrigger(trigger, EventTriggerType.PointerExit, () => SetTrashHighlight(false));
        AddEventTrigger(trigger, EventTriggerType.Drop, TryTrashDraggedModule);
    }

    private void BeginDragOwnedModule(int ownedIndex)
    {
        draggedWeaponSlotIndex = -1;
        draggedOwnedModuleIndex = ownedIndex;
        draggedInstalledModuleIndex = -1;
        draggedItemKind = DraggedItemKind.OwnedModule;
        draggedIcon = GetOwnedModule(ownedIndex)?.icon;
        HideTooltip();
        EnsureDragGhost();
        ShowDragGhost(draggedIcon);
        SetTrashHighlight(true);
    }

    private void BeginDragInstalledModule(int slotIndex)
    {
        draggedWeaponSlotIndex = -1;
        draggedInstalledModuleIndex = slotIndex;
        draggedOwnedModuleIndex = -1;
        draggedItemKind = DraggedItemKind.InstalledModule;
        draggedIcon = GetInstalledModule(slotIndex)?.icon;
        HideTooltip();
        EnsureDragGhost();
        ShowDragGhost(draggedIcon);
        SetTrashHighlight(true);
    }

    private void BeginDragWeapon(int slotIndex)
    {
        draggedWeaponSlotIndex = slotIndex;
        draggedOwnedModuleIndex = -1;
        draggedOwnedWeaponIndex = -1;
        draggedInstalledModuleIndex = -1;
        draggedItemKind = DraggedItemKind.Weapon;
        draggedIcon = GetInstalledWeapon(slotIndex)?.icon;
        HideTooltip();
        EnsureDragGhost();
        ShowDragGhost(draggedIcon);
        SetTrashHighlight(true);
    }

    private void BeginDragOwnedWeapon(int ownedWeaponRootIndex)
    {
        draggedWeaponSlotIndex = -1;
        draggedOwnedModuleIndex = -1;
        draggedOwnedWeaponIndex = ownedWeaponRootIndex;
        draggedInstalledModuleIndex = -1;
        draggedItemKind = DraggedItemKind.OwnedWeapon;
        var state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        draggedIcon = state != null && ownedWeaponRootIndex >= 0 && ownedWeaponRootIndex < state.OwnedWeapons.Count
            ? state.OwnedWeapons[ownedWeaponRootIndex]?.icon
            : null;
        HideTooltip();
        EnsureDragGhost();
        ShowDragGhost(draggedIcon);
        SetTrashHighlight(true);
    }

    private void EndDragModule()
    {
        HideDragGhost();
        SetTrashHighlight(false);
    }

    private void TryDropOnWeaponSlot(int slotIndex)
    {
        bool changed = false;
        if (sceneController != null)
        {
            if (draggedItemKind == DraggedItemKind.Weapon && !IsWeaponSlotBlockedByOtherMultiSlot(slotIndex, draggedWeaponSlotIndex))
            {
                changed = sceneController.TrySwapInstalledWeapons(draggedWeaponSlotIndex, slotIndex);
            }
            else if (draggedItemKind == DraggedItemKind.OwnedWeapon)
            {
                changed = sceneController.TryEquipOwnedWeapon(draggedOwnedWeaponIndex, slotIndex);
            }
        }
        FinishDrop(changed);
    }

    private bool IsWeaponSlotBlockedByOtherMultiSlot(int slotIndex, int ignoreRoot)
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        if (state == null || state.InstalledWeapons == null || slotIndex < 0 || slotIndex >= state.InstalledWeapons.Count) return false;
        int[] owners = new int[state.InstalledWeapons.Count];
        WeaponGridLayout.BuildSlotOccupancyMap(state.InstalledWeapons, state.InstalledWeapons.Count, owners);
        return owners[slotIndex] >= 0 && owners[slotIndex] != slotIndex && owners[slotIndex] != ignoreRoot;
    }

    private void TryDropOnModuleSlot(int slotIndex)
    {
        bool changed = false;
        if (sceneController != null)
        {
            if (draggedItemKind == DraggedItemKind.OwnedModule)
            {
                changed = sceneController.TryEquipOwnedModule(draggedOwnedModuleIndex, slotIndex);
            }
            else if (draggedItemKind == DraggedItemKind.InstalledModule && !IsModuleSlotBlockedByOtherMultiSlot(slotIndex, draggedInstalledModuleIndex))
            {
                changed = sceneController.TrySwapInstalledModules(draggedInstalledModuleIndex, slotIndex);
            }
        }

        FinishDrop(changed);
    }

    private bool IsModuleSlotBlockedByOtherMultiSlot(int slotIndex, int ignoreRoot)
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        if (state == null || state.InstalledModules == null || slotIndex < 0 || slotIndex >= state.InstalledModules.Count) return false;
        int[] owners = new int[state.InstalledModules.Count];
        WeaponGridLayout.BuildModuleSlotOccupancyMap(state.InstalledModules, state.InstalledModules.Count, owners);
        return owners[slotIndex] >= 0 && owners[slotIndex] != slotIndex && owners[slotIndex] != ignoreRoot;
    }

    private void TryDropOnInventorySlot(int ownedIndex)
    {
        bool changed = false;
        if (sceneController != null)
        {
            if (draggedItemKind == DraggedItemKind.OwnedModule)
            {
                changed = sceneController.TryMoveOwnedModule(draggedOwnedModuleIndex, ownedIndex);
            }
            else if (draggedItemKind == DraggedItemKind.InstalledModule)
            {
                changed = sceneController.TryUnequipModuleToInventory(draggedInstalledModuleIndex, ownedIndex);
            }
            else if (draggedItemKind == DraggedItemKind.Weapon)
            {
                changed = sceneController.TryUnequipWeaponToInventory(draggedWeaponSlotIndex, ownedIndex);
            }
            else if (draggedItemKind == DraggedItemKind.OwnedWeapon)
            {
                changed = sceneController.TryMoveOwnedWeapon(draggedOwnedWeaponIndex, ownedIndex);
            }
        }

        FinishDrop(changed);
    }

    private void FinishDrop(bool changed)
    {
        ResetDragState();
        if (changed)
        {
            Refresh(sceneController != null ? sceneController.CurrentEquipmentState : null);
        }
    }

    private void TryTrashDraggedModule()
    {
        bool destroyed = false;
        if (draggedWeaponSlotIndex >= 0)
        {
            destroyed = sceneController != null && sceneController.TryDestroyInstalledWeapon(draggedWeaponSlotIndex);
        }
        else if (draggedOwnedWeaponIndex >= 0)
        {
            destroyed = sceneController != null && sceneController.TryDestroyOwnedWeapon(draggedOwnedWeaponIndex);
        }
        else if (draggedOwnedModuleIndex >= 0)
        {
            destroyed = sceneController != null && sceneController.TryDestroyOwnedModule(draggedOwnedModuleIndex);
        }
        else if (draggedInstalledModuleIndex >= 0)
        {
            destroyed = sceneController != null && sceneController.TryDestroyInstalledModule(draggedInstalledModuleIndex);
        }

        ResetDragState();
        if (destroyed)
        {
            Refresh(sceneController != null ? sceneController.CurrentEquipmentState : null);
        }
    }

    private void ResetDragState()
    {
        draggedWeaponSlotIndex = -1;
        draggedOwnedModuleIndex = -1;
        draggedOwnedWeaponIndex = -1;
        draggedInstalledModuleIndex = -1;
        draggedItemKind = DraggedItemKind.None;
        draggedIcon = null;
        HideDragGhost();
        SetTrashHighlight(false);
    }

    private WeaponDataSO GetInstalledWeapon(int slotIndex)
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        return state != null && slotIndex >= 0 && slotIndex < state.InstalledWeapons.Count
            ? state.InstalledWeapons[slotIndex]
            : null;
    }

    private ModuleDataSO GetInstalledModule(int slotIndex)
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        return state != null && slotIndex >= 0 && slotIndex < state.InstalledModules.Count
            ? state.InstalledModules[slotIndex]
            : null;
    }

    private ModuleDataSO GetOwnedModule(int ownedIndex)
    {
        ShipEquipmentState state = sceneController != null ? sceneController.CurrentEquipmentState : null;
        return state != null && ownedIndex >= 0 && ownedIndex < state.OwnedModules.Count
            ? state.OwnedModules[ownedIndex]
            : null;
    }

    private void EnsureDragGhost()
    {
        if (dragGhostRect != null)
        {
            return;
        }

        RectTransform parent = rootRect != null ? rootRect : transform as RectTransform;
        if (parent == null)
        {
            return;
        }

        dragCanvas = parent.GetComponentInParent<Canvas>();
        dragCamera = dragCanvas != null && dragCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? dragCanvas.worldCamera : null;

        GameObject ghostObject = new GameObject("DragGhost", typeof(RectTransform), typeof(Image));
        ghostObject.transform.SetParent(parent, false);
        dragGhostRect = ghostObject.GetComponent<RectTransform>();
        dragGhostRect.sizeDelta = new Vector2(44f, 44f);
        dragGhostRect.pivot = new Vector2(0.5f, 0.5f);
        dragGhostImage = ghostObject.GetComponent<Image>();
        dragGhostImage.raycastTarget = false;
        dragGhostImage.color = new Color(1f, 1f, 1f, 0.88f);
        AddOutline(ghostObject, new Color(0.42f, 0.82f, 1f, 0.95f));
        ghostObject.SetActive(false);
    }

    private void ShowDragGhost(Sprite icon)
    {
        if (dragGhostRect == null || dragGhostImage == null)
        {
            return;
        }

        dragGhostImage.sprite = icon;
        dragGhostImage.enabled = true;
        dragGhostImage.color = icon != null ? new Color(1f, 1f, 1f, 0.88f) : new Color(0.22f, 0.48f, 0.66f, 0.76f);
        dragGhostRect.gameObject.SetActive(true);
        dragGhostRect.SetAsLastSibling();
    }

    private void HideDragGhost()
    {
        if (dragGhostRect != null)
        {
            dragGhostRect.gameObject.SetActive(false);
        }
    }

    private void UpdateDragGhost(BaseEventData eventData)
    {
        if (dragGhostRect == null || !dragGhostRect.gameObject.activeSelf)
        {
            return;
        }

        PointerEventData pointerData = eventData as PointerEventData;
        if (pointerData == null)
        {
            return;
        }

        RectTransform parentRect = dragGhostRect.parent as RectTransform;
        if (parentRect == null)
        {
            return;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, pointerData.position, dragCamera, out Vector2 localPoint))
        {
            dragGhostRect.anchoredPosition = localPoint;
            dragGhostRect.SetAsLastSibling();
        }
    }

    private void SetTrashHighlight(bool highlighted)
    {
        if (trashSlotImage != null)
        {
            trashSlotImage.color = highlighted
                ? new Color(0.55f, 0.09f, 0.07f, 1f)
                : new Color(0.22f, 0.06f, 0.05f, 0.96f);
        }

        if (trashSlotLabel != null)
        {
            trashSlotLabel.text = highlighted ? "УДАЛИТЬ" : "МУСОР";
        }
    }

    private void EnsureTooltip(Transform parent)
    {
        if (tooltipRect != null || parent == null)
        {
            return;
        }

        Transform existing = parent.Find("Tooltip");
        if (existing != null)
        {
            tooltipRect = existing as RectTransform;
            tooltipBackground = existing.GetComponent<Image>();
        }
        else
        {
            GameObject tooltipObject = new GameObject("Tooltip", typeof(RectTransform), typeof(Image));
            tooltipObject.transform.SetParent(parent, false);
            tooltipRect = tooltipObject.GetComponent<RectTransform>();
            tooltipBackground = tooltipObject.GetComponent<Image>();
            tooltipRect.anchorMin = new Vector2(0f, 1f);
            tooltipRect.anchorMax = new Vector2(0f, 1f);
            tooltipRect.pivot = new Vector2(0f, 1f);
            tooltipRect.sizeDelta = new Vector2(280f, 150f);
            tooltipRect.anchoredPosition = new Vector2(520f, -72f);
            AddOutline(tooltipObject, new Color(0.25f, 0.58f, 0.82f, 1f));
        }

        if (tooltipBackground == null)
        {
            tooltipBackground = tooltipRect.gameObject.AddComponent<Image>();
        }

        tooltipBackground.color = new Color(0.03f, 0.06f, 0.08f, 0.98f);
        tooltipBackground.raycastTarget = false;

        tooltipIcon = FindImage(tooltipRect, "Icon");
        if (tooltipIcon == null)
        {
            tooltipIcon = CreateImage("Icon", tooltipRect, new Color(0.08f, 0.14f, 0.18f, 1f));
            SetRect(tooltipIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(72f, -72f));
            AddOutline(tooltipIcon.gameObject, new Color(0.25f, 0.58f, 0.82f, 1f));
        }

        tooltipTitleText = FindText(tooltipRect, "Title");
        if (tooltipTitleText == null)
        {
            tooltipTitleText = CreateText("Title", tooltipRect, string.Empty, 16, FontStyle.Bold, Color.white);
            tooltipTitleText.alignment = TextAlignmentOptions.TopLeft;
            SetRect(tooltipTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(84f, -12f), new Vector2(-12f, -36f));
        }

        tooltipRarityText = FindText(tooltipRect, "Rarity");
        if (tooltipRarityText == null)
        {
            tooltipRarityText = CreateText("Rarity", tooltipRect, string.Empty, 12, FontStyle.Bold, Color.white);
            tooltipRarityText.alignment = TextAlignmentOptions.TopLeft;
            SetRect(tooltipRarityText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(84f, -38f), new Vector2(-12f, -62f));
        }

        tooltipStatsText = FindText(tooltipRect, "Bonuses");
        if (tooltipStatsText == null)
        {
            tooltipStatsText = CreateText("Bonuses", tooltipRect, string.Empty, 12, FontStyle.Normal, new Color(0.82f, 0.92f, 1f));
            tooltipStatsText.alignment = TextAlignmentOptions.TopLeft;
            tooltipStatsText.textWrappingMode = TextWrappingModes.Normal;
            tooltipStatsText.overflowMode = TextOverflowModes.Overflow;
            SetRect(tooltipStatsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -82f));
        }

        NormalizeTooltipLayout();
        tooltipRect.gameObject.SetActive(false);
    }

    private void NormalizeTooltipLayout()
    {
        if (tooltipRect == null)
        {
            return;
        }

        // Держим authored Tooltip редактируемым, но исправляем базовый layout, если сцена сохранила кривые RectTransform.
        if (tooltipRect.sizeDelta.x < 320f || tooltipRect.sizeDelta.y < 180f)
        {
            tooltipRect.sizeDelta = new Vector2(320f, 180f);
        }

        if (tooltipIcon != null)
        {
            tooltipIcon.gameObject.SetActive(true);
            tooltipIcon.raycastTarget = false;
            SetRect(tooltipIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -72f), new Vector2(72f, -12f));
        }

        if (tooltipTitleText != null)
        {
            tooltipTitleText.gameObject.SetActive(true);
            tooltipTitleText.raycastTarget = false;
            tooltipTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            tooltipTitleText.overflowMode = TextOverflowModes.Truncate;
            SetRect(tooltipTitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(84f, -36f), new Vector2(-12f, -12f));
        }

        if (tooltipRarityText != null)
        {
            tooltipRarityText.gameObject.SetActive(true);
            tooltipRarityText.raycastTarget = false;
            tooltipRarityText.textWrappingMode = TextWrappingModes.NoWrap;
            tooltipRarityText.overflowMode = TextOverflowModes.Truncate;
            SetRect(tooltipRarityText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(84f, -62f), new Vector2(-12f, -38f));
        }

        if (tooltipStatsText != null)
        {
            tooltipStatsText.gameObject.SetActive(true);
            tooltipStatsText.raycastTarget = false;
            tooltipStatsText.textWrappingMode = TextWrappingModes.Normal;
            tooltipStatsText.overflowMode = TextOverflowModes.Overflow;
            SetRect(tooltipStatsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -82f));
        }

        // Скрываем любые лишние дочерние Image-заглушки (например, старый белый квадрат сравнения)
        for (int c = 0; c < tooltipRect.childCount; c++)
        {
            Transform child = tooltipRect.GetChild(c);
            if (child == null) continue;
            if (tooltipIcon != null && child == tooltipIcon.transform) continue;
            if (child.name == "UIRectBorder" || child.name.Contains("Border")) continue;
            if (child.name.StartsWith("Compare"))
            {
                child.gameObject.SetActive(false);
                continue;
            }
            Image extraImg = child.GetComponent<Image>();
            if (extraImg != null && extraImg.sprite == null && extraImg.color.r > 0.85f && extraImg.color.g > 0.85f)
            {
                child.gameObject.SetActive(false);
            }
        }
    }

    private void ShowModuleTooltip(ModuleDataSO module, RectTransform sourceRect)
    {
        if (module == null)
        {
            HideTooltip();
            return;
        }

        EnsureTooltip(rootRect != null ? rootRect : transform);
        if (tooltipRect == null)
        {
            return;
        }

        Color rarityColor = GetRarityColor(module.rarity);
        NormalizeTooltipLayout();
        tooltipRect.gameObject.SetActive(true);
        tooltipRect.SetAsLastSibling();

        Outline outline = tooltipRect.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = rarityColor;
        }

        if (tooltipIcon != null)
        {
            tooltipIcon.sprite = module.icon;
            tooltipIcon.color = module.icon != null ? Color.white : new Color(0.08f, 0.14f, 0.18f, 1f);
            tooltipIcon.enabled = true;
        }

        if (tooltipTitleText != null)
        {
            tooltipTitleText.text = string.IsNullOrWhiteSpace(module.displayName) ? module.name : module.displayName;
            tooltipTitleText.color = rarityColor;
        }

        if (tooltipRarityText != null)
        {
            tooltipRarityText.text = GetRarityLabel(module.rarity);
            tooltipRarityText.color = rarityColor;
        }

        if (tooltipStatsText != null)
        {
            tooltipStatsText.text = BuildModuleBonusText(module);
        }

        PositionTooltip(sourceRect);
    }

    private void ShowWeaponTooltip(WeaponDataSO weapon, RectTransform sourceRect)
    {
        if (weapon == null)
        {
            HideTooltip();
            return;
        }

        EnsureTooltip(rootRect != null ? rootRect : transform);
        if (tooltipRect == null)
        {
            return;
        }

        Color weaponColor = GetRarityColor(weapon.rarity);
        NormalizeTooltipLayout();
        tooltipRect.gameObject.SetActive(true);
        tooltipRect.SetAsLastSibling();

        Outline outline = tooltipRect.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = weaponColor;
        }

        if (tooltipIcon != null)
        {
            tooltipIcon.sprite = weapon.icon;
            tooltipIcon.color = weapon.icon != null ? Color.white : new Color(0.08f, 0.14f, 0.18f, 1f);
            tooltipIcon.enabled = true;
        }

        if (tooltipTitleText != null)
        {
            string rawWeaponName = string.IsNullOrWhiteSpace(weapon.name) ? "Weapon" : weapon.name;
            if (rawWeaponName == "Weapon_HeavyTorpedo") rawWeaponName = "Тяжёлая торпеда";
            else if (rawWeaponName == "Weapon_LaserBlue") rawWeaponName = "Синий лазер";
            else if (rawWeaponName == "Weapon_LaserRed") rawWeaponName = "Красный лазер";
            else if (rawWeaponName == "Weapon_LaserGreen") rawWeaponName = "Зелёный лазер";
            else if (rawWeaponName == "Weapon_EmpBlaster") rawWeaponName = "ЭМИ-бластер";
            tooltipTitleText.text = SpaceCombatLocalizationService.TranslateDisplayName(rawWeaponName, GameSettingsService.IsRussian);
            tooltipTitleText.color = weaponColor;
        }

        if (tooltipRarityText != null)
        {
            tooltipRarityText.text = GetRarityLabel(weapon.rarity) + " / " + GetWeaponFireModeLabel(weapon.fireMode);
            tooltipRarityText.color = weaponColor;
        }

        if (tooltipStatsText != null)
        {
            tooltipStatsText.text = BuildWeaponStatsText(weapon);
        }

        PositionTooltip(sourceRect);
    }

    private void HideTooltip()
    {
        if (tooltipRect != null)
        {
            tooltipRect.gameObject.SetActive(false);
        }
    }

    private void PositionTooltip(RectTransform sourceRect)
    {
        if (tooltipRect != null)
        {
            MenuTheme.EnsureBorder(tooltipRect.gameObject, MenuTheme.AccentFrameOutline, 1.3f);
            if (tooltipBackground != null) tooltipBackground.color = new Color(0.03f, 0.06f, 0.10f, 0.97f);
            TMP_Text[] texts = tooltipRect.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null) MenuTheme.ApplyTextStyle(texts[i]);
            }
        }
        MenuTheme.PositionTooltipSmart(tooltipRect, sourceRect, 12f);
    }

private static string BuildModuleBonusText(ModuleDataSO module)
    {
        if (module == null)
        {
            return string.Empty;
        }

        System.Text.StringBuilder builder = new System.Text.StringBuilder(200);
        builder.Append("Размер: ").Append(module.SlotWidth).Append('x').Append(module.SlotHeight)
            .Append(" (").Append(module.TotalSlotCount).Append(" сл.)");
        if (module.TotalSlotCount >= 4) builder.Append("  ★ двойная синергия");
        builder.AppendLine();
        builder.AppendLine("Бонусы:");
        bool hasBonus = false;
        AppendModuleBonus(builder, module.capacitorFlatBonus, "к запасу энергии", ref hasBonus, "0");
        AppendModuleBonus(builder, module.capacitorRechargeRateBonus, "к силе импульса энергии", ref hasBonus, "0.##");
        AppendModuleBonus(builder, module.shieldFlatBonus, "к щитам", ref hasBonus, "0");
        AppendModuleBonus(builder, module.armorFlatBonus, "к броне", ref hasBonus, "0");
        AppendModuleBonus(builder, module.hullFlatBonus, "к корпусу", ref hasBonus, "0");
        AppendModuleBonus(builder, module.speedFlatBonus, "к скорости", ref hasBonus, "0.##");
        AppendModuleBonus(builder, module.accelerationFlatBonus, "к ускорению", ref hasBonus, "0.##");

        if (!hasBonus)
        {
            builder.Append("Нет активных бонусов");
        }

        return builder.ToString();
    }

private static void AppendModuleBonus(System.Text.StringBuilder builder, float value, string label, ref bool hasBonus, string format)
    {
        if (builder == null || value <= 0f)
        {
            return;
        }

        builder.Append("+").Append(value.ToString(format)).Append(" ").AppendLine(label);
        hasBonus = true;
    }


    private static string BuildWeaponStatsText(WeaponDataSO weapon)
    {
        if (weapon == null)
        {
            return string.Empty;
        }

        float cooldown = weapon.cooldown > 0f ? weapon.cooldown : weapon.fireRate;
        float range = weapon.maxRange > 0f ? weapon.maxRange : weapon.projectileMaxDistance;
        System.Text.StringBuilder builder = new System.Text.StringBuilder(128);
        builder.AppendLine("Характеристики:");
        builder.Append("Урон: ").Append(weapon.damage.ToString("0.#")).AppendLine();
        builder.Append("Перезарядка: ").Append(cooldown.ToString("0.##")).AppendLine(" сек.");
        builder.Append("Дальность: ").Append(range.ToString("0.#")).AppendLine();
        builder.Append("Сектор: ").Append(weapon.firingAngle.ToString("0")).AppendLine("°");
        builder.Append("Энергия/выстрел: ").Append(weapon.capacitorPerShot.ToString("0.#")).AppendLine();
        if (weapon.fireMode == FireMode.Missile && weapon.missileExplosionRadius > 0f)
        {
            builder.Append("Радиус взрыва: ").Append(weapon.missileExplosionRadius.ToString("0.#")).AppendLine();
        }
        if (weapon.TotalSlotCount > 1)
        {
            builder.Append("Размер: ").Append(weapon.SlotWidth).Append('x').Append(weapon.SlotHeight)
                .Append(" (").Append(weapon.TotalSlotCount).AppendLine(" яч.)");
        }

        return builder.ToString();
    }

    private static string GetWeaponFireModeLabel(FireMode fireMode)
    {
        switch (fireMode)
        {
            case FireMode.Hitscan: return "hitscan";
            case FireMode.Beam: return "beam";
            case FireMode.Missile: return "ракета";
            default: return "снаряд";
        }
    }

    private static string GetRarityLabel(ModuleRarity rarity)
    {
        switch (rarity)
        {
            case ModuleRarity.Uncommon: return "Необычный (лучше базового)";
            case ModuleRarity.Rare: return "Редкий (сильный)";
            case ModuleRarity.Epic: return "Эпический (очень сильный)";
            case ModuleRarity.Prototype: return "Прототип (особый)";
            default: return "Обычный (базовый)";
        }
    }

    private static Color GetRarityColor(ModuleRarity rarity)
    {
        switch (rarity)
        {
            case ModuleRarity.Uncommon: return new Color(0.32f, 0.95f, 0.48f, 1f);
            case ModuleRarity.Rare: return new Color(0.28f, 0.62f, 1f, 1f);
            case ModuleRarity.Epic: return new Color(0.72f, 0.36f, 1f, 1f);
            case ModuleRarity.Prototype: return new Color(1f, 0.78f, 0.18f, 1f);
            default: return new Color(0.76f, 0.82f, 0.86f, 1f);
        }
    }

    private void CreateFrameLabel(RectTransform parent, string text)
    {
        TMP_Text label = CreateText("Label", parent, text, 14, FontStyle.Bold, Color.white);
        label.alignment = TextAlignmentOptions.Center;
        SetRect(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -6f), new Vector2(-8f, -28f));
    }

    private RectTransform CreateGridContent(Transform parent, string name, int columns, float cellSize, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject content = new GameObject(name, typeof(RectTransform), typeof(GridLayoutGroup));
        content.transform.SetParent(parent, false);
        RectTransform rect = content.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = new Vector2(6f, 6f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, columns);
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.padding = new RectOffset(0, 0, 0, 0);
        return rect;
    }

    private Canvas GetCanvas()
    {
        Canvas canvas = sceneController != null ? sceneController.GetComponentInChildren<Canvas>(true) : null;
        if (canvas != null)
        {
            return canvas;
        }

        canvas = GetComponentInParent<Canvas>(true);
        return canvas != null ? canvas : FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
    }

    private void Unsubscribe()
    {
        if (sceneController != null && subscribed)
        {
            sceneController.EquipmentStateChanged -= Refresh;
        }

        subscribed = false;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string content, int size, FontStyle fontStyle, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = content;
        text.fontSize = size;
        text.fontStyle = fontStyle == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        MenuTheme.ApplyTextStyle(text, fontStyle == FontStyle.Bold && size >= 16);
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.08f, 0.16f, 0.22f, 0.98f);

        TMP_Text text = CreateText("Label", go.transform, label, 14, FontStyle.Bold, Color.white);
        text.alignment = TextAlignmentOptions.Center;
        Stretch(text.rectTransform);
        return go.GetComponent<Button>();
    }

    private static RectTransform CreateFrame(Transform parent, string name, Color fillColor, Color outlineColor)
    {
        Image frame = CreateImage(name, parent, fillColor);
        AddOutline(frame.gameObject, outlineColor);
        return frame.rectTransform;
    }

    private static Image FindImage(Transform root, string path)
    {
        Transform found = root != null ? root.Find(path) : null;
        return found != null ? found.GetComponent<Image>() : null;
    }

    private static TMP_Text FindText(Transform root, string path)
    {
        Transform found = root != null ? root.Find(path) : null;
        return found != null ? found.GetComponent<TMP_Text>() : null;
    }

    private static Button FindButton(Transform root, string path)
    {
        Transform found = root != null ? root.Find(path) : null;
        return found != null ? found.GetComponent<Button>() : null;
    }

    private static RectTransform FindRect(Transform root, string path)
    {
        Transform found = root != null ? root.Find(path) : null;
        return found != null ? found as RectTransform : null;
    }

    private static void AddOutline(GameObject target, Color color)
    {
        MenuTheme.EnsureBorder(target, color, 1.25f);
    }

    private static void AddEventTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction action)
    {
        if (trigger == null || action == null)
        {
            return;
        }

        EventTrigger.Entry entry = new EventTrigger.Entry
        {
            eventID = type
        };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private static void AddEventTrigger(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> action)
    {
        if (trigger == null || action == null)
        {
            return;
        }

        EventTrigger.Entry entry = new EventTrigger.Entry
        {
            eventID = type
        };
        entry.callback.AddListener(action.Invoke);
        trigger.triggers.Add(entry);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void NormalizeSlotRect(RectTransform rect, RectTransform parent)
    {
        if (rect == null)
        {
            return;
        }

        Vector2 targetSize = new Vector2(42f, 42f);
        GridLayoutGroup grid = parent != null ? parent.GetComponent<GridLayoutGroup>() : null;
        if (grid != null && grid.cellSize.x > 0f && grid.cellSize.y > 0f)
        {
            targetSize = grid.cellSize;
        }

        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = targetSize;
    }

    private static void NormalizeSlotChildRect(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null)
        {
            return;
        }

        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.anchoredPosition = Vector2.zero;
    }

    private sealed class EquipmentSlotView
    {
        private readonly RectTransform rectTransform;
        private readonly Image background;
        private readonly Image icon;
        private readonly TMP_Text label;
        private readonly Button button;
        private readonly EventTrigger eventTrigger;

        public RectTransform RectTransform => rectTransform;

        public EquipmentSlotView(RectTransform rectTransform, Image background, Image icon, TMP_Text label, Button button, EventTrigger eventTrigger)
        {
            this.rectTransform = rectTransform;
            this.background = background;
            this.icon = icon;
            this.label = label;
            this.button = button;
            this.eventTrigger = eventTrigger;
        }

public void BindLockedSlot()
        {
            if (background != null)
            {
                background.color = new Color(0.03f, 0.05f, 0.07f, 0.45f);
            }
            if (icon != null)
            {
                icon.gameObject.SetActive(false);
                icon.enabled = false;
            }
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = "—";
                label.fontSize = 11f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(0.35f, 0.42f, 0.48f, 0.35f);
            }
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.interactable = false;
            }
            if (eventTrigger != null)
            {
                eventTrigger.triggers.Clear();
            }
        }

        public void BindMultiSlotContinuation(
            Sprite itemIcon,
            string badgeText,
            UnityEngine.Events.UnityAction onPointerEnter,
            UnityEngine.Events.UnityAction onPointerExit,
            UnityEngine.Events.UnityAction onBeginDrag,
            UnityEngine.Events.UnityAction<BaseEventData> onDrag,
            UnityEngine.Events.UnityAction onEndDrag,
            Color rarityTint)
        {
            if (background != null)
            {
                Color baseColor = new Color(0.10f, 0.19f, 0.28f, 0.96f);
                background.color = Color.Lerp(baseColor, rarityTint, 0.36f);
            }
            if (icon != null)
            {
                icon.gameObject.SetActive(itemIcon != null);
                icon.sprite = itemIcon;
                icon.enabled = itemIcon != null;
                icon.color = new Color(1f, 1f, 1f, 0.28f);
                icon.raycastTarget = false;
            }
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.alignment = TextAlignmentOptions.BottomRight;
                label.text = badgeText ?? "4x";
                label.fontSize = 9f;
                label.color = MenuTheme.GoldAccentColor;
                label.raycastTarget = false;
            }
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.interactable = true;
            }
            if (eventTrigger != null)
            {
                eventTrigger.triggers.Clear();
                if (onPointerEnter != null) AddEventTrigger(eventTrigger, EventTriggerType.PointerEnter, onPointerEnter);
                if (onPointerExit != null) AddEventTrigger(eventTrigger, EventTriggerType.PointerExit, onPointerExit);
                if (onBeginDrag != null) AddEventTrigger(eventTrigger, EventTriggerType.BeginDrag, onBeginDrag);
                if (onDrag != null) AddEventTrigger(eventTrigger, EventTriggerType.Drag, onDrag);
                if (onEndDrag != null) AddEventTrigger(eventTrigger, EventTriggerType.EndDrag, onEndDrag);
            }
        }

public void Bind(
            bool hasItem,
            Sprite itemIcon,
            string fallbackLabel,
            bool interactable,
            UnityEngine.Events.UnityAction onClick,
            UnityEngine.Events.UnityAction onPointerEnter,
            UnityEngine.Events.UnityAction onPointerExit,
            UnityEngine.Events.UnityAction onBeginDrag,
            UnityEngine.Events.UnityAction<BaseEventData> onDrag,
            UnityEngine.Events.UnityAction onEndDrag,
            UnityEngine.Events.UnityAction onDrop,
            Color? rarityTint = null)
        {
            bool isWeaponSlot = rectTransform != null && rectTransform.name.StartsWith("WeaponSlot", StringComparison.OrdinalIgnoreCase);
            bool isInventorySlot = rectTransform != null && rectTransform.name.StartsWith("InventorySlot", StringComparison.OrdinalIgnoreCase);
            string placeholderLabel = string.Empty;
            Color placeholderColor = isWeaponSlot
                ? new Color(0.45f, 0.82f, 1f, 0.42f)
                : new Color(0.58f, 0.92f, 0.78f, 0.42f);

            if (background != null)
            {
                Color baseColor = hasItem
                    ? new Color(0.12f, 0.22f, 0.30f, 1f)
                    : new Color(0.07f, 0.12f, 0.16f, 0.22f);
                background.color = hasItem && rarityTint.HasValue
                    ? Color.Lerp(baseColor, rarityTint.Value, 0.32f)
                    : baseColor;
            }

            if (icon != null)
            {
                icon.gameObject.SetActive(hasItem && itemIcon != null);
                icon.sprite = itemIcon;
                icon.enabled = hasItem && itemIcon != null;
                icon.color = Color.white;
                icon.raycastTarget = false;
            }

            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                if (hasItem && itemIcon == null)
                {
                    label.text = Shorten(fallbackLabel);
                    label.fontSize = 9f;
                    label.color = Color.white;
                }
                else if (!hasItem)
                {
                    label.text = placeholderLabel;
                    label.fontSize = isWeaponSlot ? 19f : (isInventorySlot ? 15f : 17f);
                    label.color = placeholderColor;
                }
                else
                {
                    label.text = string.Empty;
                }
            }

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.interactable = true;
                if (onClick != null && interactable)
                {
                    button.onClick.AddListener(onClick);
                }
            }

            if (eventTrigger != null)
            {
                eventTrigger.triggers.Clear();
                if (onPointerEnter != null)
                {
                    AddEventTrigger(eventTrigger, EventTriggerType.PointerEnter, onPointerEnter);
                }

                if (onPointerExit != null)
                {
                    AddEventTrigger(eventTrigger, EventTriggerType.PointerExit, onPointerExit);
                }

                if (onBeginDrag != null)
                {
                    AddEventTrigger(eventTrigger, EventTriggerType.BeginDrag, onBeginDrag);
                }

                if (onDrag != null)
                {
                    AddEventTrigger(eventTrigger, EventTriggerType.Drag, onDrag);
                }

                if (onEndDrag != null)
                {
                    AddEventTrigger(eventTrigger, EventTriggerType.EndDrag, onEndDrag);
                }

                if (onDrop != null)
                {
                    AddEventTrigger(eventTrigger, EventTriggerType.Drop, onDrop);
                }
            }
        }

        private static string Shorten(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return value.Length <= 4 ? value : value.Substring(0, 4).ToUpperInvariant();
        }
    }
}

