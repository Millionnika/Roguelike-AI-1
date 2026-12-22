using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class ModuleSlotHoverLabel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private string hoverText = string.Empty;

    private GameObject contextPanel;
    private TMP_Text contextTitleText;
    private TMP_Text contextStatsText;
    private RectTransform slotRect;
    private Func<string> dynamicTitleProvider;
    private Func<string> dynamicStatsProvider;
    private bool isHovered;

    public void Bind(TMP_Text labelText, string text)
    {
        label = labelText;
        hoverText = text ?? string.Empty;
        dynamicTitleProvider = null;
        dynamicStatsProvider = null;
        isHovered = false;
        SetVisible(false);
    }

    public void Bind(TMP_Text labelText)
    {
        Bind(labelText, labelText != null ? labelText.text : string.Empty);
    }

    public void BindContextTooltip(
        TMP_Text fallbackLabel,
        string fallbackText,
        GameObject tooltipPanel,
        TMP_Text titleText,
        TMP_Text statsText,
        RectTransform ownerSlotRect,
        Func<string> getTitle,
        Func<string> getStats)
    {
        label = fallbackLabel;
        hoverText = fallbackText ?? string.Empty;
        contextPanel = tooltipPanel;
        contextTitleText = titleText;
        contextStatsText = statsText;
        slotRect = ownerSlotRect;
        dynamicTitleProvider = getTitle;
        dynamicStatsProvider = getStats;
        isHovered = false;
        SetVisible(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        SetVisible(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        SetVisible(false);
    }

    private void Update()
    {
        if (isHovered && contextPanel != null && contextPanel.activeSelf)
        {
            RefreshDynamicContent();
        }
    }

    private void OnDisable()
    {
        isHovered = false;
        SetVisible(false);
    }

    private void RefreshDynamicContent()
    {
        if (dynamicTitleProvider != null && contextTitleText != null)
        {
            contextTitleText.text = dynamicTitleProvider() ?? string.Empty;
        }
        if (dynamicStatsProvider != null && contextStatsText != null)
        {
            contextStatsText.text = dynamicStatsProvider() ?? string.Empty;
        }
    }

    private void SetVisible(bool visible)
    {
        if (contextPanel != null && dynamicTitleProvider != null)
        {
            string title = dynamicTitleProvider() ?? string.Empty;
            bool hasContent = !string.IsNullOrWhiteSpace(title);
            if (visible && hasContent)
            {
                RefreshDynamicContent();
                if (slotRect != null)
                {
                    RectTransform panelRt = contextPanel.GetComponent<RectTransform>();
                    if (panelRt != null)
                    {
                        Vector3[] corners = new Vector3[4];
                        slotRect.GetWorldCorners(corners);
                        Vector3 topCenter = (corners[1] + corners[2]) * 0.5f;
                        float uiScale = panelRt.lossyScale.y > 0.01f ? panelRt.lossyScale.y : 1f;
                        panelRt.position = topCenter + new Vector3(0f, 70f * uiScale, 0f);
                    }
                }
                contextPanel.SetActive(true);
                contextPanel.transform.SetAsLastSibling();
            }
            else
            {
                contextPanel.SetActive(false);
            }
        }

        if (label != null)
        {
            bool showLegacy = visible && (contextPanel == null || dynamicTitleProvider == null) && !string.IsNullOrWhiteSpace(hoverText);
            label.text = showLegacy ? hoverText : string.Empty;
            label.gameObject.SetActive(showLegacy);
        }
    }
}
