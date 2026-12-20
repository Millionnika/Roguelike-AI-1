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
    private readonly MenuTheme.ChoiceCardView[] cardViews = new MenuTheme.ChoiceCardView[MaxChoices];

    private RectTransform windowPanel;
    private RectTransform cardsGrid;
    private TMP_Text footerHintText;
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

        if (panelObject != null)
        {
            EnsureModernUi(panelObject.transform);
        }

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

        if (panelObject != null)
        {
            EnsureModernUi(panelObject.transform);
        }

        bool isRu = GameSettingsService.IsRussian;
        if (titleText != null)
        {
            titleText.text = isRu ? "ВЫБОР МАРШРУТА" : "NEXT SECTOR ROUTE";
        }
        if (bodyText != null)
        {
            bodyText.text = isRu
                ? "УКАЖИТЕ СЛЕДУЮЩУЮ ТОЧКУ ПРЫЖКА ДЛЯ КОРАБЛЯ"
                : "CHOOSE THE NEXT JUMP DESTINATION FOR YOUR SHIP";
        }
        if (footerHintText != null)
        {
            footerHintText.text = isRu ? "[1 - 3] ВЫБРАТЬ СЕКТОР" : "[1 - 3] SELECT SECTOR";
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

            if (!isActive)
            {
                continue;
            }

            EncounterSO encounter = currentChoices[i];
            ResolveNodeVisuals(encounter.nodeType, isRu, out Color frameBg, out Color outlineColor, out Color stripBg, out string typeTag);

            MenuTheme.ChoiceCardView card = cardViews[i];
            MenuTheme.ApplyChoiceCardTheme(card, frameBg, outlineColor, stripBg);

            if (card?.TagText != null) card.TagText.text = typeTag;
            if (card?.BadgeText != null) card.BadgeText.text = BuildDangerLabel(encounter, isRu, i);

            TMP_Text label = i < choiceLabels.Count ? choiceLabels[i] : null;
            if (label != null)
            {
                label.text = !string.IsNullOrWhiteSpace(encounter.displayName) ? encounter.displayName : encounter.name;
            }

            if (card?.DescriptionText != null) card.DescriptionText.text = BuildDescription(encounter, isRu);
            if (card?.ActionText != null) card.ActionText.text = isRu ? "КУРС К СЕКТОРУ" : "SET COURSE";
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

        if (panelObject != null)
        {
            panelObject.SetActive(false);
        }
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
        if (builtModernUi && rootTransform.Find("Panel/WindowHeader") != null && rootTransform.Find("Panel/CardsGrid") != null) return;

        MenuTheme.Stretch(rootTransform.gameObject);

        Image backdrop = MenuTheme.GetOrAddComponent<Image>(rootTransform.gameObject);
        backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.80f);
        backdrop.raycastTarget = true;

        MenuTheme.ClearChildren(rootTransform);

        windowPanel = MenuTheme.CreateFrame(rootTransform, "Panel", MenuTheme.WindowBg, MenuTheme.AccentFrameOutline);
        windowPanel.anchorMin = new Vector2(0.5f, 0.5f);
        windowPanel.anchorMax = new Vector2(0.5f, 0.5f);
        windowPanel.pivot = new Vector2(0.5f, 0.5f);
        windowPanel.sizeDelta = new Vector2(980f, 470f);
        windowPanel.anchoredPosition = Vector2.zero;
        MenuTheme.EnsureBorder(windowPanel.gameObject, MenuTheme.AccentFrameOutline, 1.8f);

        MenuTheme.CreateModalHeader(
            windowPanel,
            out titleText,
            out bodyText,
            "ВЫБОР МАРШРУТА",
            "УКАЖИТЕ СЛЕДУЮЩУЮ ТОЧКУ ПРЫЖКА",
            MenuTheme.AccentFrameOutline);

        GameObject gridObject = new GameObject("CardsGrid", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        gridObject.transform.SetParent(windowPanel, false);
        cardsGrid = gridObject.GetComponent<RectTransform>();
        MenuTheme.SetAnchoredRect(cardsGrid, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 52f), new Vector2(-28f, -94f));

        HorizontalLayoutGroup layout = gridObject.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 18f;
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        choiceButtons.Clear();
        choiceLabels.Clear();

        for (int i = 0; i < MaxChoices; i++)
        {
            MenuTheme.ChoiceCardView card = MenuTheme.CreateChoiceCard(
                cardsGrid,
                $"EncounterCard_{i + 1}",
                i + 1,
                false,
                null);
            cardViews[i] = card;
            choiceButtons.Add(card.Button);
            choiceLabels.Add(card.TitleText);
        }

        footerHintText = MenuTheme.CreateText("FooterHint", windowPanel, "[1 - 3] ВЫБРАТЬ СЕКТОР", 12, FontStyles.Bold, MenuTheme.MutedTextColor);
        footerHintText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(footerHintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(28f, 14f), new Vector2(-28f, 40f));

        MenuTheme.AttachPanelAnimation(windowPanel.gameObject, cardsGrid);
        builtModernUi = true;
    }

    private void Select(int index)
    {
        if (index < 0 || index >= currentChoices.Count) return;
        onSelected?.Invoke(currentChoices[index]);
    }

    private static string BuildDangerLabel(EncounterSO encounter, bool isRu, int index)
    {
        if (encounter.nodeType == LocationNodeType.Combat ||
            encounter.nodeType == LocationNodeType.Elite ||
            encounter.nodeType == LocationNodeType.Boss)
        {
            return isRu ? $"[{index + 1}] УГРОЗА {encounter.dangerLevel}" : $"[{index + 1}] THREAT {encounter.dangerLevel}";
        }

        return isRu ? $"[{index + 1}] МИРНЫЙ" : $"[{index + 1}] SAFE";
    }

    private static string BuildDescription(EncounterSO encounter, bool isRu)
    {
        if (!string.IsNullOrWhiteSpace(encounter.shortDescription)) return encounter.shortDescription.Trim();

        switch (encounter.nodeType)
        {
            case LocationNodeType.Elite:
                return isRu ? "Усиленные патрули и повышенный шанс получить редкие модули." : "Heavy hostile patrols with high-value salvage opportunities.";
            case LocationNodeType.Boss:
                return isRu ? "Командный флагман сектора. Финальное сражение этапа." : "Sector command flagship. High-risk decisive battle.";
            case LocationNodeType.Shop:
                return isRu ? "Торговый аванпост для покупки вооружения и модулей." : "Trade outpost for purchasing weapons and ship modules.";
            case LocationNodeType.Repair:
                return isRu ? "Ремонтный док: восстановление обшивки и систем корабля." : "Repair dock to restore hull integrity and ship systems.";
            case LocationNodeType.Event:
                return isRu ? "Неизученный сигнал. Возможны случайные находки и решения." : "Uncharted anomaly signal with unexpected encounters.";
            case LocationNodeType.Rest:
                return isRu ? "Тихая зона перегруппировки и калибровки энергосистем." : "Quiet zone for crew recovery and reactor stabilization.";
            case LocationNodeType.Resource:
                return isRu ? "Богатое поле обломков и ресурсов для развития корабля." : "Rich debris belt containing valuable scrap reserves.";
            default:
                return isRu ? "Стандартный боевой сектор с патрулями противника." : "Standard hostile sector with enemy patrol forces.";
        }
    }

    private static void ResolveNodeVisuals(
        LocationNodeType nodeType,
        bool isRu,
        out Color frameBg,
        out Color outlineColor,
        out Color stripBg,
        out string typeTag)
    {
        switch (nodeType)
        {
            case LocationNodeType.Elite:
                frameBg = MenuTheme.HeroFrameBg;
                outlineColor = MenuTheme.HeroFrameOutline;
                stripBg = new Color(0.20f, 0.14f, 0.05f, 0.95f);
                typeTag = isRu ? "[ЭЛИТА]" : "[ELITE]";
                break;
            case LocationNodeType.Boss:
                frameBg = MenuTheme.DangerFrameBg;
                outlineColor = new Color(0.96f, 0.36f, 0.36f, 0.98f);
                stripBg = new Color(0.24f, 0.07f, 0.09f, 0.95f);
                typeTag = isRu ? "[БОСС]" : "[BOSS]";
                break;
            case LocationNodeType.Shop:
            case LocationNodeType.Repair:
            case LocationNodeType.Rest:
            case LocationNodeType.Resource:
                frameBg = MenuTheme.StatsFrameBg;
                outlineColor = MenuTheme.StatsFrameOutline;
                stripBg = new Color(0.06f, 0.18f, 0.17f, 0.95f);
                typeTag = "[" + GetNodeTypeDisplayName(nodeType, isRu).ToUpperInvariant() + "]";
                break;
            case LocationNodeType.Event:
                frameBg = MenuTheme.AccentFrameBg;
                outlineColor = MenuTheme.AccentFrameOutline;
                stripBg = new Color(0.06f, 0.16f, 0.24f, 0.95f);
                typeTag = isRu ? "[СОБЫТИЕ]" : "[EVENT]";
                break;
            default:
                frameBg = MenuTheme.PrimaryFrameBg;
                outlineColor = MenuTheme.PrimaryFrameOutline;
                stripBg = new Color(0.06f, 0.11f, 0.18f, 0.95f);
                typeTag = isRu ? "[БОЙ]" : "[COMBAT]";
                break;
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
