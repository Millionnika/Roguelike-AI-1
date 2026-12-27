using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class EquipmentUIController : MonoBehaviour
{
    [Header("Scene Binding")]
    [Tooltip("Inspector: scene controller")]
    [SerializeField] private SpaceCombatSceneController sceneController;

    [Header("UI References")]
    [Tooltip("Inspector: slot prefab")]
    [SerializeField] private SlotUI slotPrefab;
    [Tooltip("Inspector: weapon slots container")]
    [SerializeField] private Transform weaponSlotsContainer;
    [Tooltip("Inspector: module slots container")]
    [SerializeField] private Transform moduleSlotsContainer;

    [Header("Responsive Layout")]
    [Tooltip("Inspector: auto resize slots")]
    [SerializeField] private bool autoResizeSlots = true;
    [Tooltip("Inspector: panel padding")]
    [SerializeField, Min(0f)] private float panelPadding = 10f;
    [Tooltip("Inspector: row spacing")]
    [SerializeField, Min(0f)] private float rowSpacing = 8f;
    [Tooltip("Inspector: slot spacing")]
    [SerializeField, Min(0f)] private float slotSpacing = 10f;
    [Tooltip("Inspector: min row height")]
    [SerializeField, Min(12f)] private float minRowHeight = 32f;
    [Tooltip("Inspector: min slot size")]
    [SerializeField, Min(8f)] private float minSlotSize = 16f;

    private readonly List<SlotUI> weaponSlots = new List<SlotUI>();
    private readonly List<SlotUI> moduleSlots = new List<SlotUI>();
    private readonly List<float> prevWeaponCooldown01 = new List<float>();
    private readonly List<float> weaponFireFlash = new List<float>();
    private SlotUI droneSlot;
    private bool subscribed;
    private bool panelCollapsed;
    private Button collapseToggleBtn;
    private TMP_Text collapseToggleLabel;
    private Image panelBgCache;
    private Outline panelOutlineCache;

    public void Configure(
        SpaceCombatSceneController controller,
        SlotUI prefab,
        Transform weaponContainer,
        Transform moduleContainer,
        bool preserveTransform = false)
    {
        if (prefab != null)
        {
            slotPrefab = prefab;
        }

        if (weaponContainer != null)
        {
            weaponSlotsContainer = weaponContainer;
        }

        if (moduleContainer != null)
        {
            moduleSlotsContainer = moduleContainer;
        }

        preservePanelTransform = preserveTransform;
        Bind(controller);
    }

    private bool preservePanelTransform;


    private void OnEnable()
    {
        if (LooksLikeAuthoredPanel())
        {
            preservePanelTransform = true;
        }

        Bind(sceneController);
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private bool LooksLikeAuthoredPanel()
    {
        Transform root = transform;
        return root != null && (root.Find("WeaponsRow") != null || root.Find("ModulesRow") != null);
    }


    private void OnRectTransformDimensionsChange()
    {
        ApplyResponsiveLayout();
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
        Refresh(sceneController.CurrentEquipmentState);
    }

    public void Refresh(ShipEquipmentState state)
    {
        if (!HasUiReferences())
        {
            return;
        }

        RemoveMissingSlots(weaponSlots);
        RemoveMissingSlots(moduleSlots);

        List<int> visibleWeaponIndices = CollectVisibleWeaponSlotIndices(state);
        int weaponCount = visibleWeaponIndices.Count;
        bool hasModulesContainer = moduleSlotsContainer != null && moduleSlotsContainer.gameObject.activeInHierarchy;
        int moduleCount = hasModulesContainer && state != null ? state.InstalledModules.Count : 0;

        EnsureSlotCount(weaponSlots, weaponSlotsContainer, weaponCount, "WeaponSlot");
        if (moduleSlotsContainer != null)
        {
            EnsureSlotCount(moduleSlots, moduleSlotsContainer, moduleCount, "ModuleSlot");
        }

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            SlotUI slot = weaponSlots[i];
            if (slot == null)
            {
                continue;
            }

            int sourceIndex = visibleWeaponIndices[i];
            WeaponDataSO weapon = state != null && sourceIndex >= 0 && sourceIndex < state.InstalledWeapons.Count
                ? state.InstalledWeapons[sourceIndex]
                : null;
            Sprite icon = weapon != null ? weapon.icon : null;
            slot.Setup(icon, (i + 1).ToString(), weapon != null);
            NormalizeSlotSize(slot, 40f);
        }

        for (int i = 0; i < moduleSlots.Count; i++)
        {
            SlotUI slot = moduleSlots[i];
            if (slot == null)
            {
                continue;
            }

            ModuleDataSO module = state != null ? state.InstalledModules[i] : null;
            Sprite icon = module != null ? module.icon : null;
            slot.Setup(icon, (i + 1).ToString());
        }

        RefreshDroneSlot(state);
        EnforceLeftToRightSlotOrder();
        EnsureCollapseToggleButton();
        ApplyResponsiveLayout();
        FitContainerAndPanelBorders(state);
        RefreshCooldowns(state);
    }

    private void EnsureCollapseToggleButton()
    {
        if (collapseToggleBtn != null || transform == null) return;
        Transform existing = transform.Find("EquipCollapseBtn");
        if (existing != null)
        {
            collapseToggleBtn = existing.GetComponent<Button>();
            collapseToggleLabel = existing.GetComponentInChildren<TMP_Text>(true);
            return;
        }
        GameObject go = new GameObject("EquipCollapseBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(transform, false);
        LayoutElement le = go.GetComponent<LayoutElement>();
        le.ignoreLayout = true;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(22f, 20f);
        rt.anchoredPosition = new Vector2(-4f, -4f);
        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.22f, 0.34f, 0.94f);
        MenuTheme.EnsureBorder(go, new Color(0.28f, 0.84f, 1f, 0.88f), 1.1f);

        GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        lblGo.transform.SetParent(go.transform, false);
        RectTransform lrt = lblGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        collapseToggleLabel = lblGo.GetComponent<TMP_Text>();
        collapseToggleLabel.text = panelCollapsed ? "+" : "-";
        collapseToggleLabel.fontSize = 15f;
        collapseToggleLabel.fontStyle = FontStyles.Bold;
        collapseToggleLabel.color = new Color(0.82f, 0.96f, 1f, 1f);
        collapseToggleLabel.alignment = TextAlignmentOptions.Center;
        collapseToggleLabel.raycastTarget = false;

        collapseToggleBtn = go.GetComponent<Button>();
        collapseToggleBtn.onClick.AddListener(TogglePanelCollapsed);
    }

    private void TogglePanelCollapsed()
    {
        panelCollapsed = !panelCollapsed;
        if (weaponSlotsContainer != null) weaponSlotsContainer.gameObject.SetActive(!panelCollapsed);
        if (moduleSlotsContainer != null) moduleSlotsContainer.gameObject.SetActive(!panelCollapsed);
        if (collapseToggleLabel != null) collapseToggleLabel.text = panelCollapsed ? "+" : "-";
        if (panelBgCache == null) panelBgCache = GetComponent<Image>();
        if (panelBgCache != null)
        {
            Color c = panelBgCache.color;
            c.a = panelCollapsed ? 0f : 0.82f;
            panelBgCache.color = c;
        }
        if (panelOutlineCache == null) panelOutlineCache = GetComponent<Outline>();
        if (panelOutlineCache != null) panelOutlineCache.enabled = !panelCollapsed;
        // Hide MenuTheme.EnsureBorder's "_Border" child (plus legacy "Border" if any)
        Transform uBorder = transform.Find("_Border");
        if (uBorder != null) uBorder.gameObject.SetActive(!panelCollapsed);
        Transform borderChild = transform.Find("Border");
        if (borderChild != null) borderChild.gameObject.SetActive(!panelCollapsed);
    }

    private void EnforceLeftToRightSlotOrder()
    {
        if (weaponSlotsContainer != null)
        {
            Transform backdrop = weaponSlotsContainer.Find("RowBackdrop");
            if (backdrop != null) backdrop.SetAsFirstSibling();

            for (int i = 0; i < weaponSlots.Count; i++)
            {
                if (weaponSlots[i] != null) weaponSlots[i].transform.SetAsLastSibling();
            }

            if (droneSlot != null && droneSlot.gameObject.activeSelf)
            {
                droneSlot.transform.SetAsLastSibling();
            }

            Transform label = weaponSlotsContainer.Find("RowLabel");
            if (label != null) label.SetAsLastSibling();
        }
    }

    private static List<int> CollectVisibleWeaponSlotIndices(ShipEquipmentState state)
    {
        List<int> indices = new List<int>();
        if (state == null || state.InstalledWeapons == null)
        {
            return indices;
        }

        int count = state.InstalledWeapons.Count;
        int[] owners = new int[count];
        WeaponGridLayout.BuildSlotOccupancyMap(state.InstalledWeapons, count, owners);
        for (int i = 0; i < count; i++)
        {
            if (owners[i] == i || owners[i] < 0)
            {
                indices.Add(i);
            }
        }

        return indices;
    }

    private void FitContainerAndPanelBorders(ShipEquipmentState state)
    {
        RectTransform weaponsRect = weaponSlotsContainer as RectTransform;
        RectTransform panelRect = transform as RectTransform;
        if (weaponsRect == null || panelRect == null)
        {
            return;
        }

        int visibleSlots = 0;
        for (int i = 0; i < weaponSlots.Count; i++)
        {
            if (weaponSlots[i] != null && weaponSlots[i].gameObject.activeSelf)
            {
                visibleSlots++;
            }
        }

        if (droneSlot != null && droneSlot.gameObject.activeSelf)
        {
            visibleSlots++;
        }

        HorizontalLayoutGroup hlg = weaponsRect.GetComponent<HorizontalLayoutGroup>();
        float spacing = hlg != null ? hlg.spacing : 8f;
        int padL = hlg != null ? hlg.padding.left : 0;
        int padR = hlg != null ? hlg.padding.right : 0;
        float slotWidth = 40f;

        if (visibleSlots > 6)
        {
            slotWidth = Mathf.Clamp(280f / visibleSlots, 28f, 38f);
        }

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            NormalizeSlotSize(weaponSlots[i], slotWidth);
        }

        if (droneSlot != null && droneSlot.gameObject.activeSelf)
        {
            NormalizeSlotSize(droneSlot, slotWidth);
        }

        float rowWidth = visibleSlots > 0
            ? padL + padR + visibleSlots * slotWidth + Mathf.Max(0, visibleSlots - 1) * spacing
            : 120f;
        weaponsRect.sizeDelta = new Vector2(rowWidth, slotWidth + 10f);

        bool modulesVisible = moduleSlotsContainer != null && moduleSlotsContainer.gameObject.activeSelf;
        float panelHeight = modulesVisible ? (slotWidth * 2f + 26f) : (slotWidth + 18f);
        float panelWidth = Mathf.Max(220f, rowWidth + 24f);
        panelRect.sizeDelta = new Vector2(panelWidth, panelHeight);

        if (hlg != null)
        {
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.reverseArrangement = false;
        }

        ContentSizeFitter fitter = panelRect.GetComponent<ContentSizeFitter>();
        if (fitter != null)
        {
            fitter.enabled = false;
        }

        VerticalLayoutGroup vlg = panelRect.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
        }

        Transform oldBorder = panelRect.Find("ReadableBorder");
        if (oldBorder != null)
        {
            oldBorder.gameObject.SetActive(false);
        }

        MenuTheme.EnsureBorder(panelRect.gameObject, MenuTheme.AccentFrameOutline, 1.3f);
    }

    private void RefreshDroneSlot(ShipEquipmentState state)
    {
        if (weaponSlotsContainer == null)
        {
            return;
        }

        CompanionDrone drone = CompanionDroneService.Current;
        bool hasDrone = drone != null || (state != null && state.ShipData != null && state.ShipData.companionDroneEnabled);
        if (!hasDrone)
        {
            if (droneSlot != null)
            {
                droneSlot.gameObject.SetActive(false);
            }
            return;
        }

        if (droneSlot == null)
        {
            Transform existing = weaponSlotsContainer.Find("DroneSlot");
            if (existing != null)
            {
                droneSlot = existing.GetComponent<SlotUI>();
            }
            if (droneSlot == null)
            {
                droneSlot = slotPrefab != null
                    ? Instantiate(slotPrefab, weaponSlotsContainer)
                    : CreateRuntimeSlot(weaponSlotsContainer, "DroneSlot");
                droneSlot.name = "DroneSlot";
                Button btn = droneSlot.GetComponent<Button>() ?? droneSlot.gameObject.AddComponent<Button>();
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(ToggleAllDronesHangar);
            }
        }

        droneSlot.gameObject.SetActive(true);
        droneSlot.transform.SetAsLastSibling();

        Sprite droneSprite = null;
        if (drone != null)
        {
            SpriteRenderer sr = drone.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) droneSprite = sr.sprite;
        }
        if (droneSprite == null)
        {
            droneSprite = Resources.Load<Sprite>("Drones/CompanionDroneIcon");
        }

        int activeCount = state != null && state.ShipData != null ? Mathf.Max(1, state.ShipData.startingDroneCount) : 1;
        string label = activeCount > 1 ? ("D" + activeCount) : "D";
        float slotSize = 40f;
        droneSlot.Setup(droneSprite, label, true);
        NormalizeSlotSize(droneSlot, slotSize);
    }

    private static bool dronesInHangarManual;

    private static void ToggleAllDronesHangar()
    {
        dronesInHangarManual = !dronesInHangarManual;
        CompanionDrone[] drones = Object.FindObjectsByType<CompanionDrone>(FindObjectsSortMode.None);
        for (int i = 0; i < drones.Length; i++)
        {
            if (drones[i] != null)
            {
                drones[i].RecallToHangar(dronesInHangarManual);
            }
        }
    }

    private static void NormalizeSlotSize(SlotUI slot, float size)
    {
        if (slot == null) return;
        RectTransform rt = slot.transform as RectTransform;
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(size, size);
        }
        LayoutElement le = slot.GetComponent<LayoutElement>();
        if (le == null) le = slot.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = size;
        le.preferredHeight = size;
        le.minWidth = size;
        le.minHeight = size;
    }

    public void RefreshCooldowns(ShipEquipmentState state)
    {
        RemoveMissingSlots(weaponSlots);
        RemoveMissingSlots(moduleSlots);

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            SlotUI slot = weaponSlots[i];
            if (slot == null)
            {
                continue;
            }

            float cooldown01 = 0f;

            if (state != null)
            {
                List<int> visibleIndices = CollectVisibleWeaponSlotIndices(state);
                int sourceIndex = i < visibleIndices.Count ? visibleIndices[i] : i;
                if (sourceIndex >= 0 && sourceIndex < state.InstalledWeapons.Count && sourceIndex < state.WeaponTimers.Count)
                {
                    WeaponDataSO weapon = state.InstalledWeapons[sourceIndex];
                    if (weapon != null)
                    {
                        float cooldownDuration = weapon.cooldown > 0f ? weapon.cooldown : weapon.fireRate;
                        if (cooldownDuration > 0f)
                        {
                            float timer = Mathf.Clamp(state.WeaponTimers[sourceIndex], 0f, cooldownDuration);
                            cooldown01 = timer / cooldownDuration;
                        }
                    }
                }
            }

            slot.SetCooldown01(cooldown01);

            while (prevWeaponCooldown01.Count <= i) prevWeaponCooldown01.Add(0f);
            while (weaponFireFlash.Count <= i) weaponFireFlash.Add(0f);
            if (cooldown01 > prevWeaponCooldown01[i] + 0.08f)
            {
                weaponFireFlash[i] = 1f;
            }
            prevWeaponCooldown01[i] = cooldown01;
            if (weaponFireFlash[i] > 0f)
            {
                weaponFireFlash[i] = Mathf.Max(0f, weaponFireFlash[i] - Time.deltaTime * 4.6f);
                float f = weaponFireFlash[i];
                float s = 1f + f * 0.10f;
                slot.transform.localScale = new Vector3(s, s, 1f);
                Image slotBg = slot.GetComponent<Image>();
                if (slotBg != null)
                {
                    slotBg.color = Color.Lerp(new Color(0.08f, 0.14f, 0.20f, 0.90f), new Color(0.32f, 0.88f, 1f, 0.98f), f);
                }
            }
            else if (slot.transform.localScale.x != 1f)
            {
                slot.transform.localScale = Vector3.one;
            }
        }

        for (int i = 0; i < moduleSlots.Count; i++)
        {
            SlotUI slot = moduleSlots[i];
            if (slot != null)
            {
                slot.SetCooldown01(0f);
            }
        }

        if (droneSlot != null && droneSlot.gameObject.activeSelf)
        {
            CompanionDrone drone = CompanionDroneService.Current;
            if (drone != null && drone.IsDead && drone.RespawnRemaining > 0.05f)
            {
                float ratio = Mathf.Clamp01(drone.RespawnRemaining / Mathf.Max(8f, drone.RespawnRemaining));
                droneSlot.SetCooldown01(ratio);
            }
            else
            {
                droneSlot.SetCooldown01(0f);
            }
        }
    }

    private void Unsubscribe()
    {
        if (sceneController != null && subscribed)
        {
            sceneController.EquipmentStateChanged -= Refresh;
        }

        subscribed = false;
    }

    private bool HasUiReferences()
    {
        if (weaponSlotsContainer == null && moduleSlotsContainer == null)
        {
            Debug.LogError("EquipmentUIController: assign weapon or module container in inspector.", this);
            return false;
        }

        return true;
    }

    private void EnsureSlotCount(List<SlotUI> slots, Transform container, int targetCount, string prefix)
    {
        SyncSlotsFromContainer(slots, container);

        while (slots.Count > targetCount)
        {
            int lastIndex = slots.Count - 1;
            if (slots[lastIndex] != null)
            {
                Destroy(slots[lastIndex].gameObject);
            }

            slots.RemoveAt(lastIndex);
        }

        while (slots.Count < targetCount)
        {
            SlotUI slot = slotPrefab != null
                ? Instantiate(slotPrefab, container)
                : CreateRuntimeSlot(container, prefix + "_" + (slots.Count + 1));
            slot.name = prefix + "_" + (slots.Count + 1);
            slots.Add(slot);
        }
    }

    private static void SyncSlotsFromContainer(List<SlotUI> slots, Transform container)
    {
        if (slots == null)
        {
            return;
        }

        slots.Clear();
        if (container == null)
        {
            return;
        }

        List<KeyValuePair<int, SlotUI>> indexed = new List<KeyValuePair<int, SlotUI>>();
        for (int i = 0; i < container.childCount; i++)
        {
            Transform child = container.GetChild(i);
            if (child.name == "DroneSlot")
            {
                continue;
            }
            SlotUI existing = child.GetComponent<SlotUI>();
            if (existing != null && !slots.Contains(existing))
            {
                int parsedOrder = int.MaxValue;
                int underscore = child.name.LastIndexOf('_');
                if (underscore >= 0 && int.TryParse(child.name.Substring(underscore + 1), out int n))
                {
                    parsedOrder = n;
                }
                indexed.Add(new KeyValuePair<int, SlotUI>(parsedOrder, existing));
            }
        }

        indexed.Sort((a, b) => a.Key.CompareTo(b.Key));
        for (int i = 0; i < indexed.Count; i++)
        {
            slots.Add(indexed[i].Value);
        }
    }

    private static void RemoveMissingSlots(List<SlotUI> slots)
    {
        if (slots == null || slots.Count == 0)
        {
            return;
        }

        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i] == null)
            {
                slots.RemoveAt(i);
            }
        }
    }

    private void ApplyResponsiveLayout()
    {
        if (!autoResizeSlots || preservePanelTransform)
        {
            return;
        }

        RectTransform panelRect = transform as RectTransform;
        RectTransform weaponsRect = weaponSlotsContainer as RectTransform;
        RectTransform modulesRect = moduleSlotsContainer as RectTransform;
        if (panelRect == null || weaponsRect == null || modulesRect == null)
        {
            return;
        }

        NormalizePanelRect(panelRect);
        DisableConflictingPanelLayout(panelRect);

        float panelWidth = Mathf.Max(1f, panelRect.rect.width);
        float panelHeight = Mathf.Max(1f, panelRect.rect.height);
        float usableHeight = Mathf.Max(1f, panelHeight - panelPadding * 2f - rowSpacing);
        float rowHeight = Mathf.Max(minRowHeight, usableHeight * 0.47f);

        SetRowRect(weaponsRect, panelPadding, rowHeight, panelPadding);
        SetRowRect(modulesRect, panelPadding + rowHeight + rowSpacing, rowHeight, panelPadding);

        UpdateRowLayoutGroup(weaponsRect);
        UpdateRowLayoutGroup(modulesRect);
        EnsureRowChrome(weaponsRect, "WEAPONS");
        EnsureRowChrome(modulesRect, "MODULES");
        ResizeSlotsToRow(weaponsRect, weaponSlots);
        ResizeSlotsToRow(modulesRect, moduleSlots);
    }

    private static void NormalizePanelRect(RectTransform panelRect)
    {
        if (panelRect == null)
        {
            return;
        }

        Vector2 anchorMin = panelRect.anchorMin;
        Vector2 anchorMax = panelRect.anchorMax;
        if (anchorMin.x > anchorMax.x)
        {
            float temp = anchorMin.x;
            anchorMin.x = anchorMax.x;
            anchorMax.x = temp;
        }

        if (anchorMin.y > anchorMax.y)
        {
            float temp = anchorMin.y;
            anchorMin.y = anchorMax.y;
            anchorMax.y = temp;
        }

        panelRect.anchorMin = anchorMin;
        panelRect.anchorMax = anchorMax;
        panelRect.localScale = Vector3.one;
    }

    private static void DisableConflictingPanelLayout(RectTransform panelRect)
    {
        if (panelRect == null)
        {
            return;
        }

        VerticalLayoutGroup verticalLayout = panelRect.GetComponent<VerticalLayoutGroup>();
        if (verticalLayout != null && verticalLayout.enabled)
        {
            verticalLayout.enabled = false;
        }

        ContentSizeFitter fitter = panelRect.GetComponent<ContentSizeFitter>();
        if (fitter != null && fitter.enabled)
        {
            fitter.enabled = false;
        }
    }

    private static void SetRowRect(RectTransform rowRect, float topOffset, float height, float horizontalPadding)
    {
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.offsetMin = new Vector2(horizontalPadding, -topOffset - height);
        rowRect.offsetMax = new Vector2(-horizontalPadding, -topOffset);
    }

    private void UpdateRowLayoutGroup(RectTransform rowRect)
    {
        HorizontalLayoutGroup layoutGroup = rowRect.GetComponent<HorizontalLayoutGroup>();
        if (layoutGroup == null)
        {
            return;
        }

        layoutGroup.spacing = slotSpacing;
        layoutGroup.childAlignment = TextAnchor.MiddleLeft;
        layoutGroup.childControlWidth = true;
        layoutGroup.childControlHeight = true;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;

        ContentSizeFitter fitter = rowRect.GetComponent<ContentSizeFitter>();
        if (fitter != null && fitter.enabled)
        {
            fitter.enabled = false;
        }
    }

    private void EnsureRowChrome(RectTransform rowRect, string labelText)
    {
        if (rowRect == null)
        {
            return;
        }

        Transform backdrop = rowRect.Find("RowBackdrop");
        if (backdrop == null)
        {
            GameObject backdropObject = new GameObject("RowBackdrop", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            backdropObject.transform.SetParent(rowRect, false);
            backdropObject.transform.SetSiblingIndex(0);

            RectTransform backdropRect = backdropObject.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = new Vector2(-2f, 2f);
            backdropRect.offsetMax = new Vector2(2f, -2f);

            Image background = backdropObject.GetComponent<Image>();
            background.color = new Color(0.03f, 0.08f, 0.12f, 0.72f);

            LayoutElement layoutElement = backdropObject.GetComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
        }

        Transform label = rowRect.Find("RowLabel");
        if (label == null)
        {
            GameObject labelObject = new GameObject("RowLabel", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            labelObject.transform.SetParent(rowRect, false);
            labelObject.transform.SetAsLastSibling();

            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0.5f);
            labelRect.anchorMax = new Vector2(0f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = new Vector2(10f, 0f);
            labelRect.sizeDelta = new Vector2(96f, 18f);

            TMP_Text tmp = labelObject.GetComponent<TMP_Text>();
            tmp.text = labelText;
            tmp.fontSize = 11f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.color = new Color(0.78f, 0.9f, 1f, 0.78f);
            tmp.raycastTarget = false;

            LayoutElement layoutElement = labelObject.GetComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
        }
        else
        {
            TMP_Text tmp = label.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.text = labelText;
            }
        }
    }

    private void ResizeSlotsToRow(RectTransform rowRect, List<SlotUI> slots)
    {
        if (rowRect == null || slots == null || slots.Count == 0)
        {
            return;
        }

        HorizontalLayoutGroup layoutGroup = rowRect.GetComponent<HorizontalLayoutGroup>();
        float spacing = layoutGroup != null ? layoutGroup.spacing : slotSpacing;
        int paddingLeft = layoutGroup != null ? layoutGroup.padding.left : 0;
        int paddingRight = layoutGroup != null ? layoutGroup.padding.right : 0;
        int paddingTop = layoutGroup != null ? layoutGroup.padding.top : 0;
        int paddingBottom = layoutGroup != null ? layoutGroup.padding.bottom : 0;

        int count = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null)
            {
                count++;
            }
        }
        if (count == 0)
        {
            return;
        }

        float usableWidth = Mathf.Max(1f, rowRect.rect.width - paddingLeft - paddingRight - spacing * Mathf.Max(0, count - 1));
        float usableHeight = Mathf.Max(1f, rowRect.rect.height - paddingTop - paddingBottom);
        float slotSize = Mathf.Max(minSlotSize, Mathf.Min(usableWidth / count, usableHeight) * 0.92f);

        for (int i = 0; i < slots.Count; i++)
        {
            SlotUI slot = slots[i];
            if (slot == null)
            {
                continue;
            }

            RectTransform slotRect = slot.transform as RectTransform;
            if (slotRect != null)
            {
                NormalizeSlotRect(slotRect);
                slotRect.sizeDelta = new Vector2(slotSize, slotSize);
            }

            LayoutElement layoutElement = slot.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = slot.gameObject.AddComponent<LayoutElement>();
            }

            layoutElement.minWidth = minSlotSize;
        layoutElement.minHeight = minSlotSize;
        layoutElement.preferredWidth = slotSize;
        layoutElement.preferredHeight = slotSize;
        layoutElement.flexibleWidth = 0f;
        layoutElement.flexibleHeight = 0f;
        }
    }

    private static void NormalizeSlotRect(RectTransform slotRect)
    {
        if (slotRect == null)
        {
            return;
        }

        slotRect.anchorMin = new Vector2(0.5f, 0.5f);
        slotRect.anchorMax = new Vector2(0.5f, 0.5f);
        slotRect.pivot = new Vector2(0.5f, 0.5f);
        slotRect.anchoredPosition = Vector2.zero;
        slotRect.localScale = Vector3.one;
    }

    private static SlotUI CreateRuntimeSlot(Transform parent, string objectName)
    {
        GameObject root = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(SlotUI));
        root.transform.SetParent(parent, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(32f, 32f);

        Image background = root.GetComponent<Image>();
        background.color = new Color(0.05f, 0.1f, 0.14f, 0.92f);

        LayoutElement layout = root.GetComponent<LayoutElement>();
        layout.preferredWidth = 32f;
        layout.preferredHeight = 32f;
        layout.minWidth = 32f;
        layout.minHeight = 32f;

        GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(root.transform, false);
        RectTransform iconRect = iconGo.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(20f, 20f);
        iconRect.anchoredPosition = Vector2.zero;
        Image iconImage = iconGo.GetComponent<Image>();
        iconImage.color = new Color(1f, 1f, 1f, 0.25f);

        GameObject keyGo = new GameObject("KeyBind", typeof(RectTransform), typeof(TextMeshProUGUI));
        keyGo.transform.SetParent(root.transform, false);
        RectTransform keyRect = keyGo.GetComponent<RectTransform>();
        keyRect.anchorMin = new Vector2(0f, 1f);
        keyRect.anchorMax = new Vector2(1f, 1f);
        keyRect.pivot = new Vector2(0.5f, 1f);
        keyRect.anchoredPosition = new Vector2(0f, -4f);
        keyRect.sizeDelta = new Vector2(0f, 12f);
        TMP_Text keyText = keyGo.GetComponent<TMP_Text>();
        keyText.fontSize = 6.5f;
        keyText.alignment = TextAlignmentOptions.Center;
        keyText.color = Color.white;
        keyText.raycastTarget = false;

        GameObject cooldownGo = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
        cooldownGo.transform.SetParent(root.transform, false);
        RectTransform cooldownRect = cooldownGo.GetComponent<RectTransform>();
        cooldownRect.anchorMin = Vector2.zero;
        cooldownRect.anchorMax = Vector2.one;
        cooldownRect.offsetMin = Vector2.zero;
        cooldownRect.offsetMax = Vector2.zero;
        Image cooldownImage = cooldownGo.GetComponent<Image>();
        cooldownImage.color = new Color(0f, 0f, 0f, 0.55f);
        cooldownImage.type = Image.Type.Filled;
        cooldownImage.fillMethod = Image.FillMethod.Vertical;
        cooldownImage.fillOrigin = (int)Image.OriginVertical.Top;
        cooldownImage.fillAmount = 0f;
        cooldownGo.SetActive(false);

        SlotUI slotUi = root.GetComponent<SlotUI>();
        slotUi.AssignReferences(iconImage, keyText, cooldownImage, background);
        return slotUi;
    }
}
