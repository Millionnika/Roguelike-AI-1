using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CombatLogPresenter : MonoBehaviour
{
    [Header("Журнал боя")]
    [Tooltip("Заголовок панели журнала боя. Если поле не назначено, заголовок просто не будет обновляться.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Текстовое поле, куда выводятся строки журнала боя. Если поле не назначено, сообщения будут храниться, но не будут видны в интерфейсе.")]
    [SerializeField] private TMP_Text logText;
    [Tooltip("ScrollRect панели журнала. Используется для автоматической прокрутки вниз после новой записи.")]
    [SerializeField] private ScrollRect scrollRect;
    [Tooltip("RectTransform содержимого ScrollRect. Нужен, чтобы высота текста корректно подстраивалась под количество строк.")]
    [SerializeField] private RectTransform contentRect;
    [Tooltip("Максимальное количество строк в журнале. Старые строки удаляются первыми, чтобы журнал не рос бесконечно. Рекомендуемый диапазон: 50-120.")]
    [SerializeField, Min(1)] private int maxLogEntries = 80;
    [Tooltip("Высота панели журнала в раскрытом виде.")]
    [SerializeField, Min(24f)] private float expandedHeight = 200f;
    [Tooltip("Высота панели журнала в свернутом виде.")]
    [SerializeField, Min(24f)] private float collapsedHeight = 28f;

    private readonly List<string> entries = new List<string>();
    private bool shouldSnapToBottom;
    private RectTransform panelRect;
    private Image panelBackground;
    private Outline panelOutline;
    private Button toggleButton;
    private TMP_Text toggleButtonText;
    private bool isCollapsed;

    private void OnValidate()
    {
        maxLogEntries = Mathf.Max(1, maxLogEntries);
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
        isCollapsed = false;
        ApplyExpandedState(true);
        Refresh();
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
        if (string.IsNullOrEmpty(message))
        {
            return;
        }

        entries.Add(GetPrefix(kind) + message);
        while (entries.Count > maxLogEntries)
        {
            entries.RemoveAt(0);
        }

        shouldSnapToBottom = true;
        Refresh();
    }

    public void Refresh()
    {
        if (logText == null)
        {
            return;
        }

        logText.text = string.Join("\n", entries);
        UpdateScroll();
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
        buttonBackground.color = new Color(0.08f, 0.14f, 0.2f, 0.95f);
        buttonBackground.raycastTarget = true;

        toggleButton = buttonObject.GetComponent<Button>();
        toggleButton.transition = Selectable.Transition.ColorTint;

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

        toggleButton.onClick.RemoveAllListeners();
        toggleButton.onClick.AddListener(ToggleCollapsed);
    }

    private void ApplyExpandedState(bool expanded)
    {
        if (panelRect != null)
        {
            float targetHeight = expanded ? Mathf.Max(expandedHeight, collapsedHeight + 8f) : collapsedHeight;
            Vector2 sizeDelta = panelRect.sizeDelta;
            panelRect.sizeDelta = new Vector2(sizeDelta.x, targetHeight);
        }

        if (panelBackground != null)
        {
            panelBackground.enabled = expanded;
        }

        if (panelOutline != null)
        {
            panelOutline.enabled = expanded;
        }

        if (titleText != null)
        {
            titleText.gameObject.SetActive(expanded);
        }

        if (logText != null)
        {
            logText.gameObject.SetActive(expanded);
        }

        if (scrollRect != null)
        {
            scrollRect.enabled = expanded;
        }

        if (contentRect != null)
        {
            contentRect.gameObject.SetActive(expanded);
        }

        if (toggleButtonText != null)
        {
            toggleButtonText.text = expanded ? "−" : "+";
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
    }

    private void UpdateScroll()
    {
        if (isCollapsed || logText == null || contentRect == null)
        {
            return;
        }

        float preferredHeight = Mathf.Max(160f, logText.preferredHeight + 8f);
        contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, preferredHeight);
        SetAnchoredRect(logText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, -preferredHeight));

        if (shouldSnapToBottom && scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 0f;
            shouldSnapToBottom = false;
        }
    }

    private static string GetPrefix(string kind)
    {
        switch (kind)
        {
            case "hit":
                return "[HIT] ";
            case "miss":
                return "[MISS] ";
            case "critical":
                return "[ALERT] ";
            case "warning":
                return "[WARN] ";
            default:
                return "[INFO] ";
        }
    }

    private static void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
