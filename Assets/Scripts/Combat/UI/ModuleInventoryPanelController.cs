using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ModuleInventoryPanelController : MonoBehaviour
{
    [Header("Связь со сценой")]
    [SerializeField] private SpaceCombatSceneController sceneController;

    [Header("UI")]
    [SerializeField] private SlotUI slotPrefab;

    private readonly List<ModuleSlotView> installedSlots = new List<ModuleSlotView>();
    private readonly List<ModuleSlotView> inventorySlots = new List<ModuleSlotView>();

    private RectTransform rootRect;
    private RectTransform installedContainer;
    private RectTransform inventoryContainer;
    private TMP_Text titleText;
    private TMP_Text descriptionText;
    private TMP_Text energyText;
    private Button closeButton;
    private bool subscribed;
    private bool suppressEnergyCallbacks;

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

        RefreshSection(installedSlots, installedContainer, state != null ? state.InstalledModules.Count : 0, true);
        RefreshSection(inventorySlots, inventoryContainer, state != null ? state.OwnedModules.Count : 0, false);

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
                module != null
                    ? (UnityEngine.Events.UnityAction)(() => sceneController.TryUnequipModule(slotIndex))
                    : null,
                module != null ? module.icon : null);
        }

        for (int i = 0; i < inventorySlots.Count; i++)
        {
            ModuleDataSO module = state != null && i < state.OwnedModules.Count ? state.OwnedModules[i] : null;
            int ownedIndex = i;
            inventorySlots[i].Bind(
                module,
                module != null ? module.displayName : "Empty",
                module != null ? module.category.ToString() : string.Empty,
                module != null ? "Equip" : "Empty",
                module != null,
                module != null
                    ? (UnityEngine.Events.UnityAction)(() => sceneController.TryEquipOwnedModule(ownedIndex))
                    : null,
                module != null ? module.icon : null);
        }

        if (descriptionText != null)
        {
            descriptionText.text = state != null && state.OwnedModules.Count > 0
                ? "ЛКМ по модулю: экипировать в свободный слот. ЛКМ по установленному модулю: снять."
                : "Инвентарь модулей пуст.";
        }

        UpdateEnergyInfo(state);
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

        GameObject rootGo = new GameObject("EquipmentMenu", typeof(RectTransform));
        rootGo.transform.SetParent(canvas.transform, false);
        rootRect = rootGo.GetComponent<RectTransform>();
        Stretch(rootRect);

        Image dim = CreateImage("Dimmer", rootRect, new Color(0f, 0f, 0f, 0.62f));
        Stretch(dim.rectTransform);

        Image panel = CreateImage("Panel", rootRect, new Color(0.03f, 0.07f, 0.1f, 0.98f));
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(980f, 620f);
        panelRect.anchoredPosition = Vector2.zero;
        AddOutline(panel.gameObject, new Color(0.2f, 0.42f, 0.58f, 1f));

        titleText = CreateText("Title", panel.transform, "МЕНЮ СНАРЯЖЕНИЯ", 26, FontStyle.Bold, new Color(0.82f, 0.94f, 1f));
        titleText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -18f), new Vector2(-24f, -56f));

        descriptionText = CreateText("Description", panel.transform, string.Empty, 16, FontStyle.Normal, new Color(0.72f, 0.84f, 0.95f));
        descriptionText.alignment = TextAlignmentOptions.Center;
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        SetAnchoredRect(descriptionText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -58f), new Vector2(-24f, -116f));

        energyText = CreateText("Energy", panel.transform, string.Empty, 16, FontStyle.Bold, new Color(0.74f, 0.9f, 1f));
        energyText.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(energyText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -100f), new Vector2(-24f, -136f));

        closeButton = CreateButton(panel.transform, "CloseButton", "Закрыть", new Vector2(130f, 38f));
        SetAnchoredRect(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -18f), new Vector2(-18f, -58f));
        closeButton.onClick.AddListener(() => SetVisible(false));

        TMP_Text installedLabel = CreateText("InstalledLabel", panel.transform, "Установлено", 18, FontStyle.Bold, new Color(0.82f, 0.94f, 1f));
        SetAnchoredRect(installedLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(24f, -140f), new Vector2(-24f, -164f));

        TMP_Text inventoryLabel = CreateText("InventoryLabel", panel.transform, "Инвентарь", 18, FontStyle.Bold, new Color(0.82f, 0.94f, 1f));
        SetAnchoredRect(inventoryLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(24f, -140f), new Vector2(-24f, -164f));

        installedContainer = new GameObject("InstalledContainer", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
        installedContainer.SetParent(panel.transform, false);
        ConfigureColumn(installedContainer, new Vector2(24f, 24f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(-16f, -86f));

        inventoryContainer = new GameObject("InventoryContainer", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
        inventoryContainer.SetParent(panel.transform, false);
        ConfigureColumn(inventoryContainer, new Vector2(16f, 24f), new Vector2(1f, 1f), new Vector2(-24f, -170f), new Vector2(0f, -86f));

        rootRect.gameObject.SetActive(false);
    }

    private void ConfigureColumn(RectTransform rect, Vector2 leftOffset, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        VerticalLayoutGroup layout = rect.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    private void RefreshSection(List<ModuleSlotView> slots, RectTransform container, int targetCount, bool installedSection)
    {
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
        background.color = new Color(0.05f, 0.1f, 0.14f, 0.92f);
        AddOutline(root, new Color(0.2f, 0.38f, 0.52f, 1f));

        Image icon = CreateImage("Icon", root.transform, Color.white);
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.sizeDelta = new Vector2(56f, 56f);
        iconRect.anchoredPosition = new Vector2(14f, 0f);

        TMP_Text title = CreateText("Title", root.transform, string.Empty, 16, FontStyle.Bold, Color.white);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(84f, -8f), new Vector2(-120f, 0f));

        TMP_Text subtitle = CreateText("Subtitle", root.transform, string.Empty, 12, FontStyle.Normal, new Color(0.7f, 0.84f, 0.95f));
        subtitle.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(subtitle.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(84f, 0f), new Vector2(-120f, -8f));

        TMP_Text action = CreateText("Action", root.transform, string.Empty, 14, FontStyle.Bold, new Color(0.9f, 0.97f, 1f));
        action.alignment = TextAlignmentOptions.MidlineRight;
        SetAnchoredRect(action.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-110f, -8f), new Vector2(-14f, -8f));

        Button button = root.GetComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;

        return new ModuleSlotView(root.GetComponent<RectTransform>(), background, icon, title, subtitle, action, button);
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
