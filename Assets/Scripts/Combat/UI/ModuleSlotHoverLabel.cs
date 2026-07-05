using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class ModuleSlotHoverLabel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private string hoverText = string.Empty;

    public void Bind(TMP_Text labelText, string text)
    {
        label = labelText;
        hoverText = text ?? string.Empty;
        SetVisible(false);
    }

    public void Bind(TMP_Text labelText)
    {
        Bind(labelText, labelText != null ? labelText.text : string.Empty);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetVisible(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetVisible(false);
    }

    private void OnDisable()
    {
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        if (label == null)
        {
            return;
        }

        bool hasText = !string.IsNullOrWhiteSpace(hoverText);
        label.text = visible && hasText ? hoverText : string.Empty;
        label.gameObject.SetActive(visible && hasText);
    }
}
