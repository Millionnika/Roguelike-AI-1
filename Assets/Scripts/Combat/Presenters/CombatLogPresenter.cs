using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CombatLogPresenter : MonoBehaviour
{
    private const string PlayerColor = "#7FD8FF";
    private const string EnemyColor = "#FF7878";
    private const string DamageColor = "#FFD95A";
    private const string InfoColor = "#9FD7FF";
    private const string WarningColor = "#FFB75A";
    private const string SuccessColor = "#7FE7A0";
    private const string NeutralColor = "#C7D5E0";

    private static readonly Color FilterActiveColor = new Color(0.12f, 0.34f, 0.48f, 0.96f);
    private static readonly Color FilterInactiveColor = new Color(0.06f, 0.12f, 0.18f, 0.85f);
    private static readonly Color FilterActiveTextColor = new Color(0.94f, 0.98f, 1f, 1f);
    private static readonly Color FilterInactiveTextColor = new Color(0.66f, 0.78f, 0.88f, 1f);

    private enum CombatLogFilter
    {
        All = 0,
        OutgoingDamage = 1,
        IncomingDamage = 2,
        System = 3,
    }

    private enum CombatLogCategory
    {
        OutgoingDamage = 0,
        IncomingDamage = 1,
        System = 2,
    }

    private readonly struct CombatLogEntry
    {
        public CombatLogEntry(string formattedMessage, CombatLogCategory category)
        {
            FormattedMessage = formattedMessage;
            Category = category;
        }

        public string FormattedMessage { get; }
        public CombatLogCategory Category { get; }
    }

    private sealed class FilterBinding
    {
        public FilterBinding(Button button, TMP_Text label, CombatLogFilter filter)
        {
            Button = button;
            Label = label;
            Filter = filter;
        }

        public Button Button { get; }
        public TMP_Text Label { get; }
        public CombatLogFilter Filter { get; }
    }

    [Header("Журнал боя")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text logText;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private RectTransform contentRect;
    [SerializeField, Min(1)] private int maxLogEntries = 240;
    [SerializeField, Min(24f)] private float expandedHeight = 200f;
    [SerializeField, Min(24f)] private float collapsedHeight = 28f;
    [SerializeField, Min(0f)] private float refreshThrottleSeconds = 0.05f;

    private readonly List<CombatLogEntry> entries = new List<CombatLogEntry>();
    private readonly List<FilterBinding> filterBindings = new List<FilterBinding>(4);
    private readonly StringBuilder filteredTextBuilder = new StringBuilder(4096);

    private bool shouldSnapToBottom;
    private bool refreshQueued;
    private bool isCollapsed;
    private CombatLogFilter currentFilter = CombatLogFilter.All;
    private float nextRefreshTime;

    private RectTransform panelRect;
    private Image panelBackground;
    private Outline panelOutline;
    private Button toggleButton;
    private TMP_Text toggleButtonText;

    private void OnValidate()
    {
        maxLogEntries = Mathf.Max(1, maxLogEntries);
        refreshThrottleSeconds = Mathf.Max(0f, refreshThrottleSeconds);
    }

    private void LateUpdate()
    {
        if (!refreshQueued || Time.unscaledTime < nextRefreshTime)
        {
            return;
        }

        Refresh();
    }

    public void Configure(TMP_Text newTitleText, TMP_Text newLogText, ScrollRect newScrollRect, RectTransform newContentRect)
    {
        titleText = newTitleText;
        logText = newLogText;
        scrollRect = newScrollRect;
        contentRect = newContentRect;

        CachePanelReferences();
        if (panelRect != null)
        {
            expandedHeight = Mathf.Max(panelRect.sizeDelta.y, collapsedHeight + 8f);
        }

        EnsureToggleButton();
        ConfigureScrollRect();
        if (panelRect != null) MenuTheme.EnsureBorder(panelRect.gameObject, MenuTheme.WindowOutline, 1.3f);
        if (titleText != null) { titleText.color = MenuTheme.TitleColor; MenuTheme.ApplyTextStyle(titleText, true); }
        if (logText != null) { logText.lineSpacing = 4f; MenuTheme.ApplyTextStyle(logText); }
        if (scrollRect != null && scrollRect.transform is RectTransform srt && srt.parent == panelRect) { srt.offsetMax = new Vector2(srt.offsetMax.x, -62f); }
        isCollapsed = false;
        ApplyExpandedState(true);
        Refresh();
    }

    public void ConfigureFilters(Button allButton, Button outgoingButton, Button incomingButton, Button systemButton)
    {
        filterBindings.Clear();
        RegisterFilterButton(allButton, CombatLogFilter.All);
        RegisterFilterButton(outgoingButton, CombatLogFilter.OutgoingDamage);
        RegisterFilterButton(incomingButton, CombatLogFilter.IncomingDamage);
        RegisterFilterButton(systemButton, CombatLogFilter.System);
        RefreshFilterVisuals();
    }

    public void SetTitle(string title)
    {
        if (titleText != null)
        {
            titleText.text = title;
        }
    }

    public void Clear()
    {
        entries.Clear();
        shouldSnapToBottom = true;
        Refresh();
    }

    public void ToggleCollapsed()
    {
        SetCollapsed(!isCollapsed);
    }

    public void SetCollapsed(bool collapsed)
    {
        isCollapsed = collapsed;
        ApplyExpandedState(!collapsed);
    }

    public void LogMessage(string message)
    {
        LogMessage(message, "info");
    }

    public void LogMessage(string message, string kind)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        entries.Add(new CombatLogEntry(FormatEntry(message, kind), ResolveCategory(kind)));
        while (entries.Count > maxLogEntries)
        {
            entries.RemoveAt(0);
        }

        shouldSnapToBottom = true;
        refreshQueued = true;
    }

    public void Refresh()
    {
        if (logText == null)
        {
            return;
        }

        refreshQueued = false;
        nextRefreshTime = Time.unscaledTime + refreshThrottleSeconds;
        logText.text = BuildFilteredText();
        UpdateScroll();
        RefreshFilterVisuals();
    }

    private void RegisterFilterButton(Button button, CombatLogFilter filter)
    {
        if (button == null)
        {
            return;
        }

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => SetFilter(filter));
        filterBindings.Add(new FilterBinding(button, label, filter));
    }

    private void SetFilter(CombatLogFilter filter)
    {
        if (currentFilter == filter)
        {
            return;
        }

        currentFilter = filter;
        shouldSnapToBottom = true;
        Refresh();
    }

    private string BuildFilteredText()
    {
        if (entries.Count == 0)
        {
            return string.Empty;
        }

        filteredTextBuilder.Clear();
        bool hasAnyEntry = false;
        for (int i = 0; i < entries.Count; i++)
        {
            CombatLogEntry entry = entries[i];
            if (!MatchesCurrentFilter(entry))
            {
                continue;
            }

            if (hasAnyEntry)
            {
                filteredTextBuilder.Append('\n');
            }

            filteredTextBuilder.Append(entry.FormattedMessage);
            hasAnyEntry = true;
        }

        return filteredTextBuilder.ToString();
    }

    private bool MatchesCurrentFilter(CombatLogEntry entry)
    {
        switch (currentFilter)
        {
            case CombatLogFilter.OutgoingDamage:
                return entry.Category == CombatLogCategory.OutgoingDamage;
            case CombatLogFilter.IncomingDamage:
                return entry.Category == CombatLogCategory.IncomingDamage;
            case CombatLogFilter.System:
                return entry.Category == CombatLogCategory.System;
            default:
                return true;
        }
    }

    private void RefreshFilterVisuals()
    {
        for (int i = 0; i < filterBindings.Count; i++)
        {
            FilterBinding binding = filterBindings[i];
            if (binding == null || binding.Button == null)
            {
                continue;
            }

            bool active = binding.Filter == currentFilter;
            Image image = binding.Button.targetGraphic as Image;
            if (image == null)
            {
                image = binding.Button.GetComponent<Image>();
            }

            if (image != null)
            {
                image.color = active ? FilterActiveColor : FilterInactiveColor;
            }

            if (binding.Label != null)
            {
                binding.Label.color = active ? FilterActiveTextColor : FilterInactiveTextColor;
                binding.Label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                binding.Label.fontSize = 11f;
                binding.Label.fontStyle = FontStyles.Normal;
                MenuTheme.ApplyTextStyle(binding.Label);
            }
            MenuTheme.EnsureBorder(binding.Button.gameObject, active ? MenuTheme.AccentFrameOutline : MenuTheme.StatsFrameOutline, 1.1f);
        }
    }

    private void CachePanelReferences()
    {
        panelRect = titleText != null ? titleText.transform.parent as RectTransform : null;
        if (panelRect == null && scrollRect != null)
        {
            panelRect = scrollRect.transform as RectTransform;
        }

        if (panelRect != null)
        {
            panelBackground = panelRect.GetComponent<Image>();
            panelOutline = panelRect.GetComponent<Outline>();
        }
    }

    private void EnsureToggleButton()
    {
        if (panelRect == null)
        {
            return;
        }

        Transform existing = panelRect.Find("CombatLogToggle");
        if (existing != null)
        {
            toggleButton = existing.GetComponent<Button>();
            Transform existingLabel = existing.Find("Label");
            toggleButtonText = existingLabel != null ? existingLabel.GetComponent<TMP_Text>() : null;
            HookToggleButton();
            return;
        }

        GameObject buttonObject = new GameObject("CombatLogToggle", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(panelRect, false);
        buttonObject.transform.SetAsLastSibling();

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 1f);
        buttonRect.anchorMax = new Vector2(1f, 1f);
        buttonRect.pivot = new Vector2(1f, 1f);
        buttonRect.sizeDelta = new Vector2(30f, 22f);
        buttonRect.anchoredPosition = new Vector2(-8f, -8f);

        Image buttonBackground = buttonObject.GetComponent<Image>();
        buttonBackground.color = MenuTheme.ButtonBg;
        buttonBackground.raycastTarget = true;
        MenuTheme.EnsureBorder(buttonObject, MenuTheme.ButtonOutline, 1.15f);
        MenuTheme.EnsureButtonAnimator(buttonObject);

        toggleButton = buttonObject.GetComponent<Button>();
        MenuTheme.ConfigureButtonStyle(toggleButton, buttonBackground);

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        toggleButtonText = labelObject.GetComponent<TMP_Text>();
        toggleButtonText.fontSize = 14f;
        toggleButtonText.fontStyle = FontStyles.Bold;
        toggleButtonText.alignment = TextAlignmentOptions.Center;
        toggleButtonText.color = new Color(0.82f, 0.92f, 1f);
        toggleButtonText.raycastTarget = false;

        HookToggleButton();
    }

    private void HookToggleButton()
    {
        if (toggleButton == null)
        {
            return;
        }

        toggleButton.onClick.RemoveListener(ToggleCollapsed);
        toggleButton.onClick.AddListener(ToggleCollapsed);
        UpdateToggleButtonLabel();
        RefreshLanguageHeader();

        for (int i = 0; i < filterBindings.Count; i++)
        {
            FilterBinding binding = filterBindings[i];
            if (binding != null && binding.Button != null)
            {
                binding.Button.gameObject.SetActive(!isCollapsed);
            }
        }
    }

    private void ApplyExpandedState(bool expanded)
    {
        if (panelRect != null)
        {
            Vector2 size = panelRect.sizeDelta;
            size.y = expanded ? expandedHeight : collapsedHeight;
            panelRect.sizeDelta = size;

            Transform gateHint = panelRect.parent != null ? panelRect.parent.Find("GateHint") : null;
            if (gateHint is RectTransform gateRt)
            {
                float logTopY = panelRect.anchoredPosition.y + size.y * (1f - panelRect.pivot.y);
                float gateHalfOrFull = gateRt.sizeDelta.y * gateRt.pivot.y;
                gateRt.anchoredPosition = new Vector2(gateRt.anchoredPosition.x, logTopY + 10f + gateHalfOrFull);
            }
        }

        if (scrollRect != null)
        {
            GameObject scrollObject = scrollRect.gameObject;
            bool scrollIsPanelRoot = panelRect != null && scrollObject == panelRect.gameObject;
            if (!scrollIsPanelRoot)
            {
                scrollObject.SetActive(expanded);
            }
        }

        if (scrollRect != null && scrollRect.viewport != null)
        {
            scrollRect.viewport.gameObject.SetActive(expanded);
        }

        if (contentRect != null)
        {
            contentRect.gameObject.SetActive(expanded);
        }

        if (panelBackground != null) panelBackground.color = MenuTheme.WindowBg;
        if (panelRect != null) MenuTheme.EnsureBorder(panelRect.gameObject, expanded ? MenuTheme.WindowOutline : MenuTheme.StatsFrameOutline, 1.3f);

        UpdateToggleButtonLabel();
        RefreshLanguageHeader();

        for (int i = 0; i < filterBindings.Count; i++)
        {
            FilterBinding binding = filterBindings[i];
            if (binding != null && binding.Button != null)
            {
                binding.Button.gameObject.SetActive(!isCollapsed);
            }
        }

        if (toggleButton != null)
        {
            toggleButton.targetGraphic = toggleButton.GetComponent<Image>();
            toggleButton.gameObject.SetActive(true);
        }

        if (expanded)
        {
            Refresh();
        }
    }

    private void RefreshLanguageHeader()
    {
        bool isRu = GameSettingsService.IsRussian;
        if (panelRect != null)
        {
            Transform labelTf = panelRect.Find("Label");
            if (labelTf != null && labelTf.GetComponent<TMP_Text>() is TMP_Text header)
            {
                header.text = isRu ? "ЖУРНАЛ БОЯ" : "COMBAT LOG";
            }
        }

        for (int i = 0; i < filterBindings.Count; i++)
        {
            FilterBinding binding = filterBindings[i];
            if (binding == null || binding.Label == null) continue;
            switch (binding.Filter)
            {
                case CombatLogFilter.All:
                    binding.Label.text = isRu ? "Все" : "All";
                    break;
                case CombatLogFilter.OutgoingDamage:
                    binding.Label.text = isRu ? "Исх. урон" : "Out";
                    break;
                case CombatLogFilter.IncomingDamage:
                    binding.Label.text = isRu ? "Вх. урон" : "In";
                    break;
                case CombatLogFilter.System:
                    binding.Label.text = isRu ? "Сист." : "Sys";
                    break;
            }
        }
    }

    private void UpdateToggleButtonLabel()
    {
        if (toggleButtonText != null)
        {
            toggleButtonText.text = isCollapsed ? "+" : "-";
        }
    }

    private void ConfigureScrollRect()
    {
        if (scrollRect == null)
        {
            return;
        }

        scrollRect.content = contentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 24f;
        scrollRect.inertia = true;
    }

    private void UpdateScroll()
    {
        if (isCollapsed || logText == null || contentRect == null)
        {
            return;
        }

        float preferredHeight = Mathf.Max(160f, logText.preferredHeight + 8f);
        contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, preferredHeight);

        RectTransform textRect = logText.rectTransform;
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0f, 1f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(0f, preferredHeight);

        if (shouldSnapToBottom && scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 0f;
            shouldSnapToBottom = false;
        }
    }

    private static CombatLogCategory ResolveCategory(string kind)
    {
        switch (kind)
        {
            case "player_damage_out":
            case "ally_damage_out":
            case "hit":
                return CombatLogCategory.OutgoingDamage;
            case "player_damage_in":
            case "player_dodge":
                return CombatLogCategory.IncomingDamage;
            default:
                return CombatLogCategory.System;
        }
    }

    private static string FormatEntry(string message, string kind)
    {
        switch (kind)
        {
            case "player_damage_out":
                return FormatDirectedDamageEntry("Вы", message, true, PlayerColor);
            case "ally_damage_out":
                return FormatDirectedDamageEntry("Союз. база", message, true, SuccessColor);
            case "player_damage_in":
                return FormatDirectedDamageEntry("Вы", message, false, PlayerColor);
            case "player_dodge":
                return WrapColor("[Уворот]", SuccessColor) + " " + WrapColor(EscapeRichText(message), NeutralColor);
            case "miss":
                return WrapColor("[Промах]", WarningColor) + " " + WrapColor(EscapeRichText(message), NeutralColor);
            case "critical":
                return WrapColor("[Крит]", WarningColor) + " " + WrapColor(EscapeRichText(message), DamageColor);
            case "warning":
                return WrapColor("[Вним.]", WarningColor) + " " + WrapColor(EscapeRichText(message), NeutralColor);
            case "hit":
                return WrapColor("[Урон]", WarningColor) + " " + WrapColor(EscapeRichText(message), NeutralColor);
            default:
                return WrapColor("[Инфо]", InfoColor) + " " + WrapColor(EscapeRichText(message), NeutralColor);
        }
    }

    private static string FormatDirectedDamageEntry(string playerLabel, string payload, bool outgoing, string sourceColor)
    {
        ParseActorDamagePayload(payload, out string actorName, out string damageValue);
        string safeActorName = WrapColor(EscapeRichText(actorName), EnemyColor);
        string safePlayerLabel = WrapColor(EscapeRichText(playerLabel), sourceColor);
        string safeDamageValue = WrapColor(EscapeRichText(damageValue), DamageColor);
        string arrow = WrapColor("->", NeutralColor);

        if (outgoing)
        {
            return safePlayerLabel + " " + arrow + " " + safeActorName + " " + safeDamageValue;
        }

        return safeActorName + " " + arrow + " " + safePlayerLabel + " " + safeDamageValue;
    }

    private static void ParseActorDamagePayload(string payload, out string actorName, out string damageValue)
    {
        actorName = "Цель";
        damageValue = "0";

        if (string.IsNullOrWhiteSpace(payload))
        {
            return;
        }

        string[] parts = payload.Split('|');
        if (parts.Length >= 2)
        {
            actorName = string.IsNullOrWhiteSpace(parts[0]) ? actorName : parts[0].Trim();
            damageValue = string.IsNullOrWhiteSpace(parts[1]) ? damageValue : parts[1].Trim();
            return;
        }

        actorName = payload.Trim();
    }

    private static string WrapColor(string text, string color)
    {
        return "<color=" + color + ">" + text + "</color>";
    }

    private static string EscapeRichText(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }
}
