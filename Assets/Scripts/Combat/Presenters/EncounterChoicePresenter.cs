using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class EncounterChoicePresenter : MonoBehaviour
{
    private const int MaxChoices = 3;

    [Header("Выбор следующей локации")]
    [Tooltip("Корневой объект панели выбора следующей локации. Включается при показе вариантов и выключается при скрытии.")]
    [SerializeField] private GameObject panelObject;
    [Tooltip("Текст заголовка панели выбора. Обычно показывает приглашение выбрать следующую локацию.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Текст описания панели выбора. Используется для краткого пояснения источника вариантов.")]
    [SerializeField] private TMP_Text bodyText;
    [Tooltip("Кнопки вариантов локаций. Используются первые 1-3 кнопки по количеству доступных EncounterSO.")]
    [SerializeField] private List<Button> choiceButtons = new List<Button>();
    [Tooltip("Текстовые подписи кнопок вариантов. Индекс подписи должен соответствовать индексу кнопки.")]
    [SerializeField] private List<TMP_Text> choiceLabels = new List<TMP_Text>();

    private readonly List<EncounterSO> currentChoices = new List<EncounterSO>();
    private readonly UIRectBorder[] rowBorders = new UIRectBorder[MaxChoices];
    private readonly TMP_Text[] rowMetaTexts = new TMP_Text[MaxChoices];

    private RectTransform windowPanel;
    private Action<EncounterSO> onSelected;
    private bool builtModernUi;

    public bool HasPanel => panelObject != null;
    public bool IsVisible => panelObject != null && panelObject.activeSelf;

    public void Configure(GameObject panel, TMP_Text title, TMP_Text body, IReadOnlyList<Button> buttons, IReadOnlyList<TMP_Text> labels)
    {
        panelObject = panel;
        titleText = title;
        bodyText = body;
        choiceButtons.Clear();
        choiceLabels.Clear();

        if (buttons != null)
        {
            for (int i = 0; i < buttons.Count; i++) choiceButtons.Add(buttons[i]);
        }

        if (labels != null)
        {
            for (int i = 0; i < labels.Count; i++) choiceLabels.Add(labels[i]);
        }

        if (panelObject != null) EnsureModernUi(panelObject.transform);
        Hide();
    }

    public void BindOrUpgrade(Transform uiRoot)
    {
        if (panelObject == null && uiRoot != null)
        {
            Transform found = uiRoot.Find("EncounterChoicePanel");
            if (found != null) panelObject = found.gameObject;
        }

        if (panelObject != null)
        {
            bool wasActive = panelObject.activeSelf;
            EnsureModernUi(panelObject.transform);
            panelObject.SetActive(wasActive);
        }
    }

    public void ShowChoices(IReadOnlyList<EncounterSO> choices, Action<EncounterSO> selectedCallback)
    {
        currentChoices.Clear();
        onSelected = selectedCallback;

        if (choices != null)
        {
            for (int i = 0; i < choices.Count && i < MaxChoices; i++)
            {
                if (choices[i] != null) currentChoices.Add(choices[i]);
            }
        }

        if (currentChoices.Count == 0)
        {
            Hide();
            return;
        }

        if (panelObject != null) EnsureModernUi(panelObject.transform);

        bool isRu = GameSettingsService.IsRussian;
        if (titleText != null) titleText.text = isRu ? "ВЫБОР МАРШРУТА" : "NEXT SECTOR";
        if (bodyText != null)
        {
            bodyText.text = isRu
                ? "Выберите следующий узел для прыжка ([1-3] или клик)"
                : "Select the next jump destination ([1-3] or click)";
        }

        for (int i = 0; i < choiceButtons.Count; i++)
        {
            Button button = choiceButtons[i];
            bool isActive = i < currentChoices.Count;
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.gameObject.SetActive(isActive);
                if (isActive)
                {
                    button.interactable = true;
                    int capturedIndex = i;
                    button.onClick.AddListener(() => SelectByIndex(capturedIndex));
                }
            }

            if (!isActive) continue;

            EncounterSO encounter = currentChoices[i];
            Color accentColor = ResolveNodeAccent(encounter.nodeType);
            if (i < rowBorders.Length && rowBorders[i] != null)
            {
                rowBorders[i].color = accentColor;
            }

            TMP_Text label = i < choiceLabels.Count ? choiceLabels[i] : null;
            if (label != null)
            {
                string title = !string.IsNullOrWhiteSpace(encounter.displayName) ? encounter.displayName : encounter.name;
                string typeName = GetNodeTypeDisplayName(encounter.nodeType, isRu);
                label.text = $"[{i + 1}]  {title}  ({typeName})";
            }

            if (i < rowMetaTexts.Length && rowMetaTexts[i] != null)
            {
                bool isCombat = encounter.nodeType == LocationNodeType.Combat ||
                                encounter.nodeType == LocationNodeType.Elite ||
                                encounter.nodeType == LocationNodeType.Boss;
                rowMetaTexts[i].text = isCombat
                    ? (isRu ? $"УГРОЗА {encounter.dangerLevel}" : $"THREAT {encounter.dangerLevel}")
                    : (isRu ? "МИРНЫЙ" : "SAFE");
                rowMetaTexts[i].color = accentColor;
            }
        }

        if (panelObject != null)
        {
            panelObject.SetActive(true);
            MenuTheme.BringToFront(panelObject.transform);
            MenuPanelAnimator animator = windowPanel != null ? windowPanel.GetComponent<MenuPanelAnimator>() : null;
            if (animator != null) animator.PlayShow();
        }
    }

    public void Hide()
    {
        for (int i = 0; i < choiceButtons.Count; i++)
        {
            if (choiceButtons[i] != null) choiceButtons[i].onClick.RemoveAllListeners();
        }

        currentChoices.Clear();
        onSelected = null;
        if (panelObject != null) panelObject.SetActive(false);
    }

    public bool TrySelectAt(Vector2 screenPosition)
    {
        if (!IsVisible) return false;

        for (int i = 0; i < currentChoices.Count && i < choiceButtons.Count; i++)
        {
            Button button = choiceButtons[i];
            RectTransform rect = button != null ? button.GetComponent<RectTransform>() : null;
            if (rect != null && rect.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, null))
            {
                Select(i);
                return true;
            }
        }

        return false;
    }

    public bool SelectByIndex(int index)
    {
        if (!IsVisible || index < 0 || index >= currentChoices.Count) return false;
        Select(index);
        return true;
    }

    public void TickInput()
    {
        if (!IsVisible || Keyboard.current == null) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectByIndex(0);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectByIndex(1);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame) SelectByIndex(2);
    }

    private void EnsureModernUi(Transform rootTransform)
    {
        if (rootTransform == null) return;
        if (builtModernUi && rootTransform.Find("Panel/WindowHeader") != null && rootTransform.Find("Panel/Row_1") != null) return;

        MenuTheme.Stretch(rootTransform.gameObject);

        Image backdrop = MenuTheme.GetOrAddComponent<Image>(rootTransform.gameObject);
        backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.76f);
        backdrop.raycastTarget = true;

        MenuTheme.ClearChildren(rootTransform);

        windowPanel = MenuTheme.CreateFrame(rootTransform, "Panel", MenuTheme.WindowBg, MenuTheme.AccentFrameOutline);
        windowPanel.anchorMin = new Vector2(0.5f, 0.5f);
        windowPanel.anchorMax = new Vector2(0.5f, 0.5f);
        windowPanel.pivot = new Vector2(0.5f, 0.5f);
        windowPanel.sizeDelta = new Vector2(600f, 360f);
        windowPanel.anchoredPosition = Vector2.zero;
        MenuTheme.EnsureBorder(windowPanel.gameObject, MenuTheme.AccentFrameOutline, 1.5f);

        MenuTheme.CreateModalHeader(
            windowPanel,
            out titleText,
            out bodyText,
            "ВЫБОР МАРШРУТА",
            "Выберите следующий узел для прыжка",
            MenuTheme.AccentFrameOutline);

        choiceButtons.Clear();
        choiceLabels.Clear();

        for (int i = 0; i < MaxChoices; i++)
        {
            UiButtonView btnView = MenuTheme.CreateButton(
                windowPanel,
                $"Row_{i + 1}",
                string.Empty,
                new Vector2(0.5f, 1f),
                new Vector2(0f, -124f - i * 66f),
                new Vector2(540f, 52f),
                null,
                false,
                15);

            if (btnView.Label != null)
            {
                btnView.Label.alignment = TextAlignmentOptions.MidlineLeft;
                MenuTheme.SetAnchoredRect(btnView.Label.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 2f), new Vector2(-120f, -2f));
            }

            TMP_Text metaText = MenuTheme.CreateText("Meta", btnView.Rect, string.Empty, 12, FontStyles.Bold, MenuTheme.SubtitleColor);
            metaText.alignment = TextAlignmentOptions.MidlineRight;
            MenuTheme.SetAnchoredRect(metaText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-118f, 2f), new Vector2(-14f, -2f));
            rowMetaTexts[i] = metaText;

            Transform borderTf = btnView.Rect.Find("_Border");
            rowBorders[i] = borderTf != null ? borderTf.GetComponent<UIRectBorder>() : null;

            choiceButtons.Add(btnView.Rect.GetComponent<Button>());
            choiceLabels.Add(btnView.Label);
        }

        MenuTheme.AttachPanelAnimation(windowPanel.gameObject);
        builtModernUi = true;
    }

    private void Select(int index)
    {
        if (index < 0 || index >= currentChoices.Count) return;
        onSelected?.Invoke(currentChoices[index]);
    }

    private static Color ResolveNodeAccent(LocationNodeType nodeType)
    {
        switch (nodeType)
        {
            case LocationNodeType.Elite: return MenuTheme.HeroFrameOutline;
            case LocationNodeType.Boss: return MenuTheme.DangerFrameOutline;
            case LocationNodeType.Shop:
            case LocationNodeType.Repair:
            case LocationNodeType.Rest:
            case LocationNodeType.Resource: return MenuTheme.StatsFrameOutline;
            default: return MenuTheme.AccentFrameOutline;
        }
    }

    private static string GetNodeTypeDisplayName(LocationNodeType nodeType, bool isRu)
    {
        if (isRu)
        {
            switch (nodeType)
            {
                case LocationNodeType.Combat: return "Бой";
                case LocationNodeType.Elite: return "Элита";
                case LocationNodeType.Shop: return "Магазин";
                case LocationNodeType.Repair: return "Ремонт";
                case LocationNodeType.Event: return "Событие";
                case LocationNodeType.Rest: return "Отдых";
                case LocationNodeType.Resource: return "Ресурсы";
                case LocationNodeType.Boss: return "Босс";
                default: return nodeType.ToString();
            }
        }

        return nodeType.ToString();
    }
}
