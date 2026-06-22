using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ModuleInventoryPanelController : MonoBehaviour
{
    [Header("Связь со сценой")]
    [SerializeField] private SpaceCombatSceneController sceneController;

    private readonly List<ModuleSlotView> installedSlots = new List<ModuleSlotView>();
    private readonly List<ModuleSlotView> inventorySlots = new List<ModuleSlotView>();

    private RectTransform rootRect;
    private Image shipPortraitImage;
    private TMP_Text shipNameText;
    private TMP_Text shipRoleText;
    private TMP_Text statsText;
    private TMP_Text energyText;
    private TMP_Text hintText;
    private RectTransform installedContainer;
    private RectTransform inventoryContainer;
    private bool subscribed;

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
        EnsureRuntimeUi();
        SetVisible(false);
        Refresh(sceneController.CurrentEquipmentState);
    }

    public void SetVisible(bool visible)
    {
        if (rootRect != null)
        {
            rootRect.gameObject.SetActive(visible);
        }

        Time.timeScale = visible ? 0f : 1f;
        if (sceneController != null)
        {
            sceneController.SetEquipmentMenuOpenState(visible);
        }
    }

    public void ToggleVisible()
    {
        SetVisible(rootRect == null || !rootRect.gameObject.activeSelf);
    }

    public bool IsVisible()
    {
        return rootRect != null && rootRect.gameObject.activeSelf;
    }

    public void Refresh(ShipEquipmentState state)
    {
        if (sceneController == null)
        {
            return;
        }

        EnsureRuntimeUi();
        if (rootRect == null)
        {
            return;
        }

        ShipDataSO ship = state != null ? state.ShipData : null;
        UpdateShipHeader(ship);
        UpdateStats(ship);
        UpdateEnergyInfo(state);

        int moduleSlotCount = ship != null ? Mathf.Max(0, ship.moduleSlotCount) : 0;
        int inventoryDisplayCount = Mathf.Max(12, Mathf.Max(state != null ? state.OwnedModules.Count : 0, moduleSlotCount * 2));

        RefreshSection(installedSlots, installedContainer, moduleSlotCount, true);
        RefreshSection(inventorySlots, inventoryContainer, inventoryDisplayCount, false);

        for (int i = 0; i < installedSlots.Count; i++)
        {
            int slotIndex = i;
            ModuleDataSO module = state != null && i < state.InstalledModules.Count ? state.InstalledModules[i] : null;
            installedSlots[i].Bind(
                module,
                module != null ? module.displayName : "Empty",
                module != null ? module.category.ToString() : "Slot",
                module != null ? "Remove" : "Empty",
                module != null,
                module != null ? (UnityEngine.Events.UnityAction)(() => sceneController.TryUnequipModule(slotIndex)) : null,
                module != null ? module.icon : null);
        }

        for (int i = 0; i < inventorySlots.Count; i++)
        {
            int ownedIndex = i;
            ModuleDataSO module = state != null && i < state.OwnedModules.Count ? state.OwnedModules[i] : null;
            inventorySlots[i].Bind(
                module,
                module != null ? module.displayName : "Empty",
                module != null ? module.category.ToString() : string.Empty,
                module != null ? "Equip" : "Empty",
                module != null,
                module != null ? (UnityEngine.Events.UnityAction)(() => sceneController.TryEquipOwnedModule(ownedIndex)) : null,
                module != null ? module.icon : null);
        }

        if (hintText != null)
        {
            hintText.text = "ЛКМ по модулю: экипировать или снять. I - закрыть меню.";
        }
    }

    private void EnsureRuntimeUi()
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

        GameObject rootGo = new GameObject("EquipmentMenu", typeof(RectTransform));
        rootGo.transform.SetParent(canvas.transform, false);
        rootRect = rootGo.GetComponent<RectTransform>();
        Stretch(rootRect);

        Image dim = CreateImage("Dimmer", rootRect, new Color(0f, 0f, 0f, 0.7f));
        Stretch(dim.rectTransform);

        Image panel = CreateImage("Panel", rootRect, new Color(0.04f, 0.08f, 0.12f, 0.98f));
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1080f, 640f);
        panelRect.anchoredPosition = Vector2.zero;
        AddOutline(panel.gameObject, new Color(0.18f, 0.42f, 0.58f, 1f));

        TMP_Text title = CreateText("Title", panel.transform, "МЕНЮ СНАРЯЖЕНИЯ", 28, FontStyle.Bold, new Color(0.85f, 0.95f, 1f));
        title.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -16f), new Vector2(-24f, -54f));

        Button closeButton = CreateButton(panel.transform, "CloseButton", "Закрыть", new Vector2(136f, 38f));
        SetAnchoredRect(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-156f, -16f), new Vector2(-20f, -54f));
        closeButton.onClick.AddListener(() => SetVisible(false));

        RectTransform shipFrame = CreateFrame(panel.transform, "ShipFrame", new Color(0.09f, 0.08f, 0.02f, 0.98f), new Color(0.95f, 0.9f, 0.15f, 1f));
        SetAnchoredRect(shipFrame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -72f), new Vector2(210f, -200f));

        shipPortraitImage = CreateImage("ShipPortrait", shipFrame, new Color(0.12f, 0.15f, 0.18f, 1f));
        RectTransform portraitRect = shipPortraitImage.rectTransform;
        portraitRect.anchorMin = new Vector2(0f, 1f);
        portraitRect.anchorMax = new Vector2(1f, 1f);
        portraitRect.pivot = new Vector2(0.5f, 1f);
        portraitRect.sizeDelta = new Vector2(0f, 84f);
        portraitRect.anchoredPosition = new Vector2(0f, -4f);
        AddOutline(shipPortraitImage.gameObject, new Color(0.95f, 0.9f, 0.15f, 1f));

        shipNameText = CreateText("ShipName", shipFrame, "КОРАБЛЬ", 18, FontStyle.Bold, Color.white);
        shipNameText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(shipNameText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.35f), new Vector2(8f, 6f), new Vector2(-8f, -6f));

        shipRoleText = CreateText("ShipRole", shipFrame, "Роль", 13, FontStyle.Normal, new Color(0.84f, 0.9f, 0.95f));
        shipRoleText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(shipRoleText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.18f), new Vector2(8f, 34f), new Vector2(-8f, -34f));

        RectTransform modulesFrame = CreateFrame(panel.transform, "ModulesFrame", new Color(0.05f, 0.18f, 0.26f, 0.98f), new Color(0.08f, 0.62f, 0.92f, 1f));
        SetAnchoredRect(modulesFrame, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(226f, -72f), new Vector2(480f, -200f));
        TMP_Text modulesLabel = CreateText("ModulesLabel", modulesFrame, "МОДУЛИ", 18, FontStyle.Bold, new Color(0.7f, 0.92f, 1f));
        modulesLabel.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(modulesLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -6f), new Vector2(-8f, -28f));
        installedContainer = CreateContentArea(modulesFrame, new Vector2(16f, 52f), new Vector2(-16f, -12f), 2, 116f, false);

        RectTransform statsFrame = CreateFrame(panel.transform, "StatsFrame", new Color(0.11f, 0.11f, 0.12f, 0.98f), new Color(0.5f, 0.5f, 0.5f, 1f));
        SetAnchoredRect(statsFrame, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(18f, 24f), new Vector2(360f, -214f));
        TMP_Text statsLabel = CreateText("StatsLabel", statsFrame, "ХАРАКТЕРИСТИКИ", 18, FontStyle.Bold, new Color(0.88f, 0.9f, 0.95f));
        statsLabel.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(statsLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -8f), new Vector2(-10f, -30f));
        statsText = CreateText("StatsText", statsFrame, string.Empty, 15, FontStyle.Normal, new Color(0.84f, 0.88f, 0.92f));
        statsText.alignment = TextAlignmentOptions.TopLeft;
        statsText.textWrappingMode = TextWrappingModes.Normal;
        SetAnchoredRect(statsText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 12f), new Vector2(-12f, -46f));

        energyText = CreateText("Energy", statsFrame, string.Empty, 14, FontStyle.Bold, new Color(0.76f, 0.9f, 1f));
        energyText.alignment = TextAlignmentOptions.BottomLeft;
        SetAnchoredRect(energyText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 28f));

        RectTransform inventoryFrame = CreateFrame(panel.transform, "InventoryFrame", new Color(0.12f, 0.06f, 0.08f, 0.98f), new Color(1f, 0.18f, 0.2f, 1f));
        SetAnchoredRect(inventoryFrame, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(496f, -72f), new Vector2(-18f, -24f));
        TMP_Text inventoryLabel = CreateText("InventoryLabel", inventoryFrame, "ИНВЕНТАРЬ", 18, FontStyle.Bold, new Color(1f, 0.75f, 0.75f));
        inventoryLabel.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(inventoryLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -6f), new Vector2(-8f, -28f));
        inventoryContainer = CreateContentArea(inventoryFrame, new Vector2(16f, 52f), new Vector2(-16f, -16f), 3, 180f, true);

        hintText = CreateText("Hint", panel.transform, "ЛКМ по модулю: экипировать/снять. I - закрыть меню.", 13, FontStyle.Normal, new Color(0.7f, 0.82f, 0.92f));
        hintText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(24f, 8f), new Vector2(-24f, 30f));

        rootRect.gameObject.SetActive(false);
    }

    private bool BindAuthoredUi(Transform root)
    {
        if (root == null)
        {
            return false;
        }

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

        shipPortraitImage = FindImage(panel, "ShipFrame/ShipPortrait");
        shipNameText = FindText(panel, "ShipFrame/ShipName");
        shipRoleText = FindText(panel, "ShipFrame/ShipRole");
        statsText = FindText(panel, "StatsFrame/StatsText");
        energyText = FindText(panel, "StatsFrame/Energy");
        hintText = FindText(panel, "Hint");
        installedContainer = FindRect(panel, "ModulesFrame/Content");
        inventoryContainer = FindRect(panel, "InventoryFrame/Content");

        if (shipPortraitImage == null || shipNameText == null || shipRoleText == null || statsText == null || installedContainer == null || inventoryContainer == null)
        {
            return false;
        }

        if (panel.Find("Title") != null)
        {
            panel.Find("Title").gameObject.SetActive(true);
        }

        return true;
    }

    private void UpdateShipHeader(ShipDataSO ship)
    {
        if (shipNameText != null)
        {
            shipNameText.text = ship != null && !string.IsNullOrWhiteSpace(ship.displayName) ? ship.displayName : "КОРАБЛЬ";
        }

        if (shipRoleText != null)
        {
            shipRoleText.text = ship != null ? (string.IsNullOrWhiteSpace(ship.roleRu) ? ship.role : ship.roleRu) : string.Empty;
        }

        if (shipPortraitImage != null)
        {
            shipPortraitImage.sprite = ship != null ? ship.shipIcon : null;
            shipPortraitImage.color = ship != null && ship.shipIcon != null ? Color.white : new Color(0.12f, 0.15f, 0.18f, 1f);
            shipPortraitImage.type = ship != null && ship.shipIcon != null ? Image.Type.Simple : Image.Type.Filled;
        }
    }

    private void UpdateStats(ShipDataSO ship)
    {
        if (statsText == null)
        {
            return;
        }

        if (ship == null)
        {
            statsText.text = "Статистика корабля появится после выбора корпуса.";
            return;
        }

        statsText.text =
            "Скорость: " + ship.maxSpeed.ToString("0.0") + "\n" +
            "Ускорение: " + ship.acceleration.ToString("0.0") + "\n" +
            "Поворот: " + ship.rotationSpeed.ToString("0.0") + "\n" +
            "Щит: " + Mathf.RoundToInt(ship.maxShield) + "\n" +
            "Броня: " + Mathf.RoundToInt(ship.maxArmor) + "\n" +
            "Корпус: " + Mathf.RoundToInt(ship.maxHull) + "\n" +
            "Ячейки оружия: " + Mathf.Max(0, ship.weaponSlotCount) + "\n" +
            "Ячейки модулей: " + Mathf.Max(0, ship.moduleSlotCount);
    }

    private void UpdateEnergyInfo(ShipEquipmentState state)
    {
        if (energyText == null || state == null)
        {
            return;
        }

        energyText.text = "Энергия: орудия " + Mathf.RoundToInt(state.WeaponEnergyShare * 100f) + "%  щит " +
                          Mathf.RoundToInt(state.ShieldEnergyShare * 100f) + "%  двигатель " +
                          Mathf.RoundToInt(state.EngineEnergyShare * 100f) + "%";
    }

    private void RefreshSection(List<ModuleSlotView> slots, RectTransform container, int targetCount, bool installedSection)
    {
        if (container == null)
        {
            return;
        }

        RemoveMissing(slots);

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
            ModuleSlotView view = CreateSlot(container, installedSection ? "InstalledModuleSlot_" : "InventoryModuleSlot_", slots.Count);
            slots.Add(view);
        }
    }

    private ModuleSlotView CreateSlot(Transform parent, string prefix, int index)
    {
        GameObject root = new GameObject(prefix + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(parent, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0f, 78f);

        Image background = root.GetComponent<Image>();
        background.color = new Color(0.05f, 0.1f, 0.14f, 0.94f);
        AddOutline(root, new Color(0.22f, 0.4f, 0.54f, 1f));

        Image icon = CreateImage("Icon", root.transform, Color.white);
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.sizeDelta = new Vector2(52f, 52f);
        iconRect.anchoredPosition = new Vector2(12f, 0f);

        TMP_Text title = CreateText("Title", root.transform, string.Empty, 15, FontStyle.Bold, Color.white);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(74f, -6f), new Vector2(-92f, 0f));

        TMP_Text subtitle = CreateText("Subtitle", root.transform, string.Empty, 12, FontStyle.Normal, new Color(0.7f, 0.84f, 0.95f));
        subtitle.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(subtitle.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(74f, 0f), new Vector2(-92f, -8f));

        TMP_Text action = CreateText("Action", root.transform, string.Empty, 13, FontStyle.Bold, new Color(0.9f, 0.97f, 1f));
        action.alignment = TextAlignmentOptions.MidlineRight;
        SetAnchoredRect(action.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-84f, -8f), new Vector2(-12f, -8f));

        return new ModuleSlotView(root.GetComponent<RectTransform>(), background, icon, title, subtitle, action, root.GetComponent<Button>());
    }

    private RectTransform CreateContentArea(Transform parent, Vector2 offsetMin, Vector2 offsetMax, int columns, float cellWidth, bool stretchHeight)
    {
        GameObject content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup));
        content.transform.SetParent(parent, false);

        RectTransform rect = content.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cellWidth, 78f);
        grid.spacing = new Vector2(8f, 8f);
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, columns);
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.padding = new RectOffset(0, 0, 0, 0);

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        return rect;
    }

    private Canvas GetCanvas()
    {
        if (sceneController != null)
        {
            Canvas canvas = sceneController.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
            {
                return canvas;
            }
        }

        return FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
    }

    private void Unsubscribe()
    {
        if (sceneController != null && subscribed)
        {
            sceneController.EquipmentStateChanged -= Refresh;
        }

        subscribed = false;
    }

    private void RemoveMissing(List<ModuleSlotView> slots)
    {
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i] == null)
            {
                slots.RemoveAt(i);
            }
        }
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
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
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

        TMP_Text text = CreateText("Label", go.transform, label, 16, FontStyle.Bold, Color.white);
        text.alignment = TextAlignmentOptions.Center;
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return go.GetComponent<Button>();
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

    private static RectTransform FindRect(Transform root, string path)
    {
        Transform found = root != null ? root.Find(path) : null;
        return found != null ? found as RectTransform : null;
    }

    private static RectTransform CreateFrame(Transform parent, string name, Color fillColor, Color outlineColor)
    {
        Image frame = CreateImage(name, parent, fillColor);
        RectTransform rect = frame.rectTransform;
        AddOutline(frame.gameObject, outlineColor);
        return rect;
    }

    private static void AddOutline(GameObject target, Color color)
    {
        Outline outline = target.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(1f, -1f);
    }

    private static void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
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

    private sealed class ModuleSlotView
    {
        public readonly RectTransform Rect;
        public readonly Image Background;
        public readonly Image Icon;
        public readonly TMP_Text Title;
        public readonly TMP_Text Subtitle;
        public readonly TMP_Text ActionLabel;
        public readonly Button Button;

        public ModuleSlotView(RectTransform rect, Image background, Image icon, TMP_Text title, TMP_Text subtitle, TMP_Text actionLabel, Button button)
        {
            Rect = rect;
            Background = background;
            Icon = icon;
            Title = title;
            Subtitle = subtitle;
            ActionLabel = actionLabel;
            Button = button;
        }

        public GameObject gameObject => Rect != null ? Rect.gameObject : null;

        public void Bind(ModuleDataSO module, string title, string subtitle, string actionLabel, bool interactable, UnityEngine.Events.UnityAction onClick, Sprite icon)
        {
            if (Background != null)
            {
                Background.color = module != null ? new Color(0.08f, 0.16f, 0.22f, 0.98f) : new Color(0.05f, 0.1f, 0.14f, 0.72f);
            }

            if (Icon != null)
            {
                Icon.sprite = icon;
                Icon.enabled = module != null && icon != null;
                Icon.color = module != null ? Color.white : new Color(1f, 1f, 1f, 0.18f);
            }

            if (Title != null)
            {
                Title.text = title;
            }

            if (Subtitle != null)
            {
                Subtitle.text = subtitle;
            }

            if (ActionLabel != null)
            {
                ActionLabel.text = actionLabel;
            }

            if (Button != null)
            {
                Button.interactable = interactable;
                Button.onClick.RemoveAllListeners();
                if (onClick != null)
                {
                    Button.onClick.AddListener(onClick);
                }
            }
        }
    }
}
