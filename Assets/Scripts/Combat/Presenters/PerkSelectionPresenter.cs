using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class PerkSelectionPresenter : MonoBehaviour
    {
        private const int MaxOptions = 4;

        [SerializeField] private GameObject panelObject;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button[] optionButtons = new Button[MaxOptions];
        [SerializeField] private TMP_Text[] optionTexts = new TMP_Text[MaxOptions];

        private readonly List<PerkChoice> currentChoices = new List<PerkChoice>(MaxOptions);
        private readonly MenuTheme.ChoiceCardView[] cardViews = new MenuTheme.ChoiceCardView[MaxOptions];

        private RectTransform contentRoot;
        private RectTransform cardsGrid;
        private TMP_Text subtitleText;
        private TMP_Text footerHintText;
        private Func<string, string> localize;
        private bool builtUi;

        public Action<int> OnPerkSelected;

        public bool IsVisible => panelObject != null && panelObject.activeSelf;

        public void Initialize(Func<string, string> localizeCallback)
        {
            localize = localizeCallback;
        }

        public void Bind(Transform uiRoot)
        {
            if (uiRoot == null)
            {
                return;
            }

            if (panelObject == null)
            {
                Transform panelTransform = uiRoot.Find("PerkPanel");
                panelObject = panelTransform != null ? panelTransform.gameObject : null;
            }

            if (panelObject == null)
            {
                return;
            }

            bool wasActive = panelObject.activeSelf;
            RebuildInsideRoot(panelObject.transform);
            panelObject.SetActive(wasActive);
        }

        internal void Build(Transform parent, ISpaceCombatUiFactory uiFactory, Font uiFont, Sprite squareSprite)
        {
            if (panelObject != null)
            {
                RebuildInsideRoot(panelObject.transform);
                return;
            }

            if (parent == null)
            {
                return;
            }

            Transform existing = parent.Find("PerkPanel");
            if (existing != null)
            {
                panelObject = existing.gameObject;
                RebuildInsideRoot(panelObject.transform);
                return;
            }

            GameObject root = new GameObject("PerkPanel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            MenuTheme.Stretch(root);

            panelObject = root;
            RebuildInsideRoot(root.transform);
            panelObject.SetActive(false);
        }

        private void RebuildInsideRoot(Transform rootTransform)
        {
            if (rootTransform == null)
            {
                return;
            }

            if (builtUi && rootTransform.Find("Content/WindowHeader") != null && rootTransform.Find("Content/CardsGrid") != null)
            {
                return;
            }

            MenuTheme.Stretch(rootTransform.gameObject);

            Image backdrop = MenuTheme.GetOrAddComponent<Image>(rootTransform.gameObject);
            backdrop.color = new Color(0.02f, 0.03f, 0.06f, 0.80f);
            backdrop.raycastTarget = true;

            MenuTheme.ClearChildren(rootTransform);

            contentRoot = MenuTheme.CreateFrame(rootTransform, "Content", MenuTheme.WindowBg, MenuTheme.HeroFrameOutline);
            contentRoot.anchorMin = new Vector2(0.5f, 0.5f);
            contentRoot.anchorMax = new Vector2(0.5f, 0.5f);
            contentRoot.pivot = new Vector2(0.5f, 0.5f);
            contentRoot.sizeDelta = new Vector2(1140f, 430f);
            contentRoot.anchoredPosition = Vector2.zero;
            MenuTheme.EnsureBorder(contentRoot.gameObject, MenuTheme.HeroFrameOutline, 1.8f);

            MenuTheme.CreateModalHeader(
                contentRoot,
                out titleText,
                out subtitleText,
                L("perk_title", "LEVEL UP! PICK AN UPGRADE"),
                L("perk_subtitle", "CHOOSE ONE SYSTEM ENHANCEMENT FOR THIS RUN"),
                MenuTheme.HeroFrameOutline);

            GameObject gridObject = new GameObject("CardsGrid", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            gridObject.transform.SetParent(contentRoot, false);
            cardsGrid = gridObject.GetComponent<RectTransform>();
            MenuTheme.SetAnchoredRect(cardsGrid, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 54f), new Vector2(-28f, -94f));

            HorizontalLayoutGroup layout = gridObject.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            if (optionButtons == null || optionButtons.Length < MaxOptions)
            {
                optionButtons = new Button[MaxOptions];
            }
            if (optionTexts == null || optionTexts.Length < MaxOptions)
            {
                optionTexts = new TMP_Text[MaxOptions];
            }

            for (int i = 0; i < MaxOptions; i++)
            {
                int capturedIndex = i;
                MenuTheme.ChoiceCardView card = MenuTheme.CreateChoiceCard(
                    cardsGrid,
                    $"PerkCard_{i + 1}",
                    i + 1,
                    false,
                    () => SelectIndex(capturedIndex));
                cardViews[i] = card;
                optionButtons[i] = card.Button;
                optionTexts[i] = card.TitleText;
            }

            footerHintText = MenuTheme.CreateText(
                "FooterHint",
                contentRoot,
                "[1 - 4] " + L("perk_pick_card", "SELECT"),
                12,
                FontStyles.Bold,
                MenuTheme.MutedTextColor);
            footerHintText.alignment = TextAlignmentOptions.Center;
            MenuTheme.SetAnchoredRect(footerHintText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(28f, 14f), new Vector2(-28f, 40f));

            MenuTheme.AttachPanelAnimation(contentRoot.gameObject, cardsGrid);
            builtUi = true;
        }

        public void RefreshLocalizedTexts()
        {
            if (titleText != null)
            {
                titleText.text = L("perk_title", "LEVEL UP! PICK AN UPGRADE");
            }

            if (subtitleText != null)
            {
                subtitleText.text = L("perk_subtitle", "CHOOSE ONE SYSTEM ENHANCEMENT FOR THIS RUN");
            }

            if (footerHintText != null)
            {
                footerHintText.text = L("perk_pick_card", "SELECT A CARD OR PRESS [1 - 4]");
            }

            string actionCaption = GameSettingsService.IsRussian ? "ВЫБРАТЬ" : "SELECT";
            for (int i = 0; i < MaxOptions; i++)
            {
                if (cardViews[i]?.ActionText != null)
                {
                    cardViews[i].ActionText.text = actionCaption;
                }
            }

            if (currentChoices.Count > 0)
            {
                BindChoicesVisuals();
            }
        }

        internal void Show(IReadOnlyList<PerkChoice> choices)
        {
            currentChoices.Clear();
            if (choices != null)
            {
                for (int i = 0; i < choices.Count && i < MaxOptions; i++)
                {
                    currentChoices.Add(choices[i]);
                }
            }

            if (panelObject != null && (!builtUi || panelObject.transform.Find("Content/WindowHeader") == null))
            {
                RebuildInsideRoot(panelObject.transform);
            }

            RefreshLocalizedTexts();
            BindChoicesVisuals();

            if (panelObject != null)
            {
                panelObject.SetActive(true);
                MenuTheme.BringToFront(panelObject.transform);
                MenuPanelAnimator animator = contentRoot != null ? contentRoot.GetComponent<MenuPanelAnimator>() : null;
                if (animator != null)
                {
                    animator.PlayShow();
                }
            }
        }

        public void Hide()
        {
            if (panelObject != null)
            {
                panelObject.SetActive(false);
            }
        }

        public void TickInput()
        {
            if (!IsVisible || Keyboard.current == null || currentChoices.Count == 0)
            {
                return;
            }

            if (Keyboard.current.digit1Key.wasPressedThisFrame && currentChoices.Count >= 1) SelectIndex(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame && currentChoices.Count >= 2) SelectIndex(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame && currentChoices.Count >= 3) SelectIndex(2);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame && currentChoices.Count >= 4) SelectIndex(3);
        }

        private void BindChoicesVisuals()
        {
            for (int i = 0; i < MaxOptions; i++)
            {
                Button button = optionButtons != null && i < optionButtons.Length ? optionButtons[i] : null;
                if (i >= currentChoices.Count)
                {
                    if (button != null)
                    {
                        button.gameObject.SetActive(false);
                    }
                    continue;
                }

                PerkChoice choice = currentChoices[i];
                if (button != null)
                {
                    button.gameObject.SetActive(true);
                    button.interactable = true;
                }

                ResolveCategoryVisuals(choice.Category, out Color frameBg, out Color outlineColor, out Color stripBg, out string catLabel);

                MenuTheme.ChoiceCardView card = cardViews[i];
                MenuTheme.ApplyChoiceCardTheme(card, frameBg, outlineColor, stripBg);

                if (card?.TagText != null) card.TagText.text = catLabel;
                if (card?.BadgeText != null) card.BadgeText.text = $"[{i + 1}]";
                if (optionTexts != null && i < optionTexts.Length && optionTexts[i] != null)
                {
                    optionTexts[i].text = !string.IsNullOrEmpty(choice.Label) ? choice.Label : $"PERK {i + 1}";
                }
                if (card?.DescriptionText != null)
                {
                    card.DescriptionText.text = choice.Description ?? string.Empty;
                }
            }
        }

        private void ResolveCategoryVisuals(
            PerkCategory category,
            out Color frameBg,
            out Color outlineColor,
            out Color stripBg,
            out string label)
        {
            switch (category)
            {
                case PerkCategory.Offense:
                    frameBg = MenuTheme.DangerFrameBg;
                    outlineColor = new Color(0.95f, 0.42f, 0.36f, 0.96f);
                    stripBg = new Color(0.22f, 0.08f, 0.10f, 0.95f);
                    label = L("perk_cat_offense", "[ARMAMENT]");
                    break;
                case PerkCategory.Defense:
                    frameBg = MenuTheme.AccentFrameBg;
                    outlineColor = MenuTheme.AccentFrameOutline;
                    stripBg = new Color(0.06f, 0.16f, 0.24f, 0.95f);
                    label = L("perk_cat_defense", "[DEFENSE]");
                    break;
                case PerkCategory.Reactor:
                    frameBg = MenuTheme.HeroFrameBg;
                    outlineColor = MenuTheme.HeroFrameOutline;
                    stripBg = new Color(0.20f, 0.15f, 0.06f, 0.95f);
                    label = L("perk_cat_reactor", "[REACTOR]");
                    break;
                default:
                    frameBg = MenuTheme.StatsFrameBg;
                    outlineColor = MenuTheme.StatsFrameOutline;
                    stripBg = new Color(0.06f, 0.18f, 0.17f, 0.95f);
                    label = L("perk_cat_systems", "[SYSTEMS]");
                    break;
            }
        }

        private void SelectIndex(int index)
        {
            if (index >= 0 && index < currentChoices.Count)
            {
                OnPerkSelected?.Invoke(index);
            }
        }

        private string L(string key, string fallback)
        {
            if (localize != null)
            {
                string value = localize.Invoke(key);
                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }

            return fallback;
        }
    }
