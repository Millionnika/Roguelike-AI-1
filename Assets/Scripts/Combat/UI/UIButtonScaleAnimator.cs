using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class UIButtonScaleAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField, Range(1f, 1.2f)] private float hoverScale = 1.06f;
    [SerializeField, Range(0.8f, 1f)] private float pressedScale = 0.94f;
    [SerializeField, Min(1f)] private float scaleLerpSpeed = 16f;

    private Vector3 authoredBaseScale = Vector3.one;
    private Vector3 baseScale = Vector3.one;
    private float targetScale = 1f;
    private bool hovered;
        [SerializeField] private bool useHoverTint = false;
    [SerializeField] private bool usePressedTint = false;
    [SerializeField] private UnityEngine.UI.Graphic tintGraphic;
    [SerializeField] private Color hoverTint = new Color(1f, 0.26f, 0.24f, 1f);
    [SerializeField] private Color pressedTint = new Color(0.72f, 0.12f, 0.12f, 1f);
    [SerializeField, Min(1f)] private float tintLerpSpeed = 18f;

    private UnityEngine.UI.Graphic cachedGraphic;
    private Color authoredBaseColor = Color.white;
private bool pressed;

private void Awake()
    {
        authoredBaseScale = transform.localScale;
        baseScale = authoredBaseScale;
        cachedGraphic = tintGraphic != null ? tintGraphic : GetComponent<UnityEngine.UI.Graphic>();
        authoredBaseColor = cachedGraphic != null ? cachedGraphic.color : Color.white;
    }

private void OnEnable()
    {
        if (authoredBaseScale.sqrMagnitude <= 0.000001f)
        {
            authoredBaseScale = transform.localScale;
        }

        if (cachedGraphic == null)
        {
            cachedGraphic = tintGraphic != null ? tintGraphic : GetComponent<UnityEngine.UI.Graphic>();
        }

        if (cachedGraphic != null)
        {
            authoredBaseColor = cachedGraphic.color;
        }

        baseScale = authoredBaseScale;
        transform.localScale = authoredBaseScale;
        targetScale = 1f;
        hovered = false;
        pressed = false;

        if (cachedGraphic != null)
        {
            cachedGraphic.color = authoredBaseColor;
        }
    }

private void Update()
    {
        float current = baseScale.x != 0f ? transform.localScale.x / baseScale.x : 1f;
        float next = Mathf.Lerp(current, targetScale, scaleLerpSpeed * Time.unscaledDeltaTime);
        transform.localScale = baseScale * next;
        UpdateTint();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        UpdateTargetScale();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
        UpdateTargetScale();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
        UpdateTargetScale();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
        UpdateTargetScale();
    }

    
    private void UpdateTint()
    {
        if (cachedGraphic == null || !useHoverTint)
        {
            return;
        }

        Color targetColor = authoredBaseColor;
        if (pressed && usePressedTint)
        {
            targetColor = pressedTint;
        }
        else if (hovered)
        {
            targetColor = hoverTint;
        }

        cachedGraphic.color = Color.Lerp(cachedGraphic.color, targetColor, tintLerpSpeed * Time.unscaledDeltaTime);
    }
private void UpdateTargetScale()
    {
        if (pressed)
        {
            targetScale = pressedScale;
            return;
        }

        targetScale = hovered ? hoverScale : 1f;
    }
}
