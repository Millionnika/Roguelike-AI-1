using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RewardChoicePresenter : MonoBehaviour
{
    private const int MaxChoices = 3;

    [Header("Выбор награды")]
    [Tooltip("Корневой объект панели выбора награды.")]
    [SerializeField] private GameObject panelObject;
    [Tooltip("Заголовок панели выбора награды.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Список кнопок выбора награды (до 3).")]
    [SerializeField] private List<Button> choiceButtons = new List<Button>();
    [Tooltip("Подписи кнопок выбора награды.")]
    [SerializeField] private List<TMP_Text> choiceLabels = new List<TMP_Text>();

    private readonly List<RewardSO> currentChoices = new List<RewardSO>();
    private readonly MenuTheme.ChoiceCardView[] cardViews = new MenuTheme.ChoiceCardView[MaxChoices];

    private RectTransform windowPanel;
    private RectTransform cardsGrid;
    private TMP_Text subtitleText;
    private TMP_Text footerHintText;
    private Action<RewardSO> onSelected;
    private bool builtModernUi;

    public bool HasPanel => panelObject != null;
    public bool IsVisible => panelObject != null && panelObject.activeSelf;

    public void Configure(GameObject panel, TMP_Text title, IReadOnlyList<Button> buttons, IReadOnlyList<TMP_Text> labels)
    {
        panelObject = panel;
        titleText = title;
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

    public void Bind(Transform uiRoot)
    {
        Transform root = uiRoot != null ? uiRoot.Find("RewardChoicePanel") : null;
        if (root != null) panelObject = root.gameObject;

        if (panelObject != null)
        {
            bool wasActive = panelObject.activeSelf;
            EnsureModernUi(panelObject.transform);
            panelObject.SetActive(wasActive);
            if (!wasActive) Hide();
        }
    }

    internal void Build(Transform parent, ISpaceCombatUiFactory uiFactory, Font uiFont, Sprite squareSprite)
    {
        if (panelObject == null && parent != null)
        {
            Transform existing = parent.Find("RewardChoicePanel");
            if (existing != null)
            {
                panelObject = existing.gameObject;
            }
            else
            {
                panelObject = new GameObject("RewardChoicePanel", typeof(RectTransform), typeof(Image));
                panelObject.transform.SetParent(parent, false);
            }
        }

        if (panelObject != null)
        {
            EnsureModernUi(panelObject.transform);
            Hide();
        }
    }

    public void Show(IReadOnlyList<RewardSO> choices, Action<RewardSO> selectedCallback)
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
        if (titleText != null) titleText.text = isRu ? "НАГРАДА СЕКТОРА" : "SECTOR REWARD";
        if (subtitleText != null)
        {
            subtitleText.text = isRu
                ? "ВЫБЕРИТЕ ТРОФЕЙ ИЛИ УСИЛЕНИЕ ПО ИТОГАМ БОЯ"
                : "CLAIM ONE SALVAGE REWARD FOR YOUR SHIP";
        }
        if (footerHintText != null)
        {
            footerHintText.text = isRu ? "[1 - 3] ЗАБРАТЬ НАГРАДУ" : "[1 - 3] CLAIM REWARD";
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

            RewardSO reward = currentChoices[i];
            ResolveRarityVisuals(reward.rarity, isRu, out Color frameBg, out Color outlineColor, out Color stripBg, out string rarityTag);

            MenuTheme.ChoiceCardView card = cardViews[i];
            MenuTheme.ApplyChoiceCardTheme(card, frameBg, outlineColor, stripBg);

            if (card?.TagText != null) card.TagText.text = rarityTag;
            if (card?.BadgeText != null) card.BadgeText.text = $"[{i + 1}]";

            TMP_Text label = i < choiceLabels.Count ? choiceLabels[i] : null;
            if (label != null) label.text = !string.IsNullOrWhiteSpace(reward.displayName) ? reward.displayName : reward.name;

            if (card?.StatText != null)
            {
                card.StatText.text = FormatRewardEffect(reward, isRu);
                card.StatText.color = outlineColor;
            }
            if (card?.DescriptionText != null)
            {
                card.DescriptionText.text = !string.IsNullOrWhiteSpace(reward.description)
                    ? reward.description.Trim()
                    : FormatRewardEffect(reward, isRu);
            }
            if (card?.ActionText != null) card.ActionText.text = isRu ? "ПОЛУЧИТЬ" : "CLAIM";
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
        if (builtModernUi && rootTransform.Find("Panel/WindowHeader") != null && rootTransform.Find("Panel/CardsGrid") != null) return;

        MenuTheme.Stretch(rootTransform.gameObject);

        Image backdrop = MenuTheme.GetOrAddComponent<Image>(rootTransform.gameObject);
        backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.80f);
        backdrop.raycastTarget = true;

        MenuTheme.ClearChildren(rootTransform);

        windowPanel = MenuTheme.CreateFrame(rootTransform, "Panel", MenuTheme.WindowBg, MenuTheme.StatsFrameOutline);
        windowPanel.anchorMin = new Vector2(0.5f, 0.5f);
        windowPanel.anchorMax = new Vector2(0.5f, 0.5f);
        windowPanel.pivot = new Vector2(0.5f, 0.5f);
        windowPanel.sizeDelta = new Vector2(980f, 470f);
        windowPanel.anchoredPosition = Vector2.zero;
        MenuTheme.EnsureBorder(windowPanel.gameObject, MenuTheme.StatsFrameOutline, 1.8f);

        MenuTheme.CreateModalHeader(
            windowPanel,
            out titleText,
            out subtitleText,
            "НАГРАДА СЕКТОРА",
            "ВЫБЕРИТЕ ТРОФЕЙ ПО ИТОГАМ БОЯ",
            MenuTheme.StatsFrameOutline);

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
                $"RewardOption_{i}",
                i + 1,
                true,
                null);
            cardViews[i] = card;
            choiceButtons.Add(card.Button);
            choiceLabels.Add(card.TitleText);
        }

        footerHintText = MenuTheme.CreateText("FooterHint", windowPanel, "[1 - 3] ЗАБРАТЬ НАГРАДУ", 12, FontStyles.Bold, MenuTheme.MutedTextColor);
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

    private static string FormatRewardEffect(RewardSO reward, bool isRu)
    {
        int value = Mathf.RoundToInt(reward.amount);
        switch (reward.rewardType)
        {
            case RewardType.Scrap: return isRu ? $"+{value} ЛОМ" : $"+{value} SCRAP";
            case RewardType.HullRepairPercent: return isRu ? $"+{value}% КОРПУС" : $"+{value}% HULL";
            case RewardType.ShieldRestorePercent: return isRu ? $"+{value}% ЩИТЫ" : $"+{value}% SHIELDS";
            case RewardType.DamageMultiplierPercent: return isRu ? $"+{value}% УРОН" : $"+{value}% DAMAGE";
            case RewardType.FireRatePercent: return isRu ? $"+{value}% СКОРОСТРЕЛЬНОСТЬ" : $"+{value}% FIRE RATE";
            case RewardType.CapacitorMaxPercent: return isRu ? $"+{value}% КОНДЕНСАТОР" : $"+{value}% CAPACITOR";
            default: return $"+{value}";
        }
    }

    private static void ResolveRarityVisuals(
        RewardRarity rarity,
        bool isRu,
        out Color frameBg,
        out Color outlineColor,
        out Color stripBg,
        out string rarityTag)
    {
        switch (rarity)
        {
            case RewardRarity.Epic:
                frameBg = MenuTheme.HeroFrameBg;
                outlineColor = MenuTheme.HeroFrameOutline;
                stripBg = new Color(0.20f, 0.14f, 0.05f, 0.95f);
                rarityTag = isRu ? "[ЭПИЧЕСКАЯ]" : "[EPIC]";
                break;
            case RewardRarity.Rare:
                frameBg = MenuTheme.AccentFrameBg;
                outlineColor = MenuTheme.AccentFrameOutline;
                stripBg = new Color(0.06f, 0.16f, 0.24f, 0.95f);
                rarityTag = isRu ? "[РЕДКАЯ]" : "[RARE]";
                break;
            default:
                frameBg = MenuTheme.StatsFrameBg;
                outlineColor = MenuTheme.StatsFrameOutline;
                stripBg = new Color(0.06f, 0.18f, 0.17f, 0.95f);
                rarityTag = isRu ? "[ОБЫЧНАЯ]" : "[COMMON]";
                break;
        }
    }
}
