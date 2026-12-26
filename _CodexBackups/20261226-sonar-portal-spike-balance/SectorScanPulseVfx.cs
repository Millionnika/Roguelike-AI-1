using UnityEngine;

[DisallowMultipleComponent]
public sealed class SectorScanPulseVfx : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Спрайт для пульса. Можно подставить свою картинку из сцены или префаба.")]
    [SerializeField] private Sprite pulseSprite;
    [Tooltip("Материал кольца. Если пусто, используется материал SpriteRenderer.")]
    [SerializeField] private Material pulseMaterial;

    [Header("Animation")]
    [Tooltip("Длительность пульса в секундах.")]
    [SerializeField, Min(0.05f)] private float lifetime = 1.2f;
    [Tooltip("Начальный радиус пульса.")]
    [SerializeField, Min(0.01f)] private float startRadius = 0.6f;
    [Tooltip("Конечный радиус пульса.")]
    [SerializeField, Min(0.2f)] private float endRadius = 14f;
    [Tooltip("Насколько пульс прозрачнее в начале анимации.")]
    [SerializeField, Range(0f, 3f)] private float startAlphaMultiplier = 1f;
    [Tooltip("Насколько пульс прозрачнее в конце анимации.")]
    [SerializeField, Range(0f, 3f)] private float endAlphaMultiplier = 0f;

    private SpriteRenderer spriteRenderer;
    private Color startColor;
    private float elapsed;
    private float spriteScaleFactor = 1f;
    private Transform followTarget;
    private Vector3 followOffset;

    public void Initialize(Vector3 center, Color color, float duration, float finalRadius, float width, int sortingOrder, Sprite spriteOverride = null)
    {
        Initialize(center, color, duration, finalRadius, width, sortingOrder, spriteOverride, null);
    }

    public void Initialize(Vector3 center, Color color, float duration, float finalRadius, float width, int sortingOrder, Sprite spriteOverride, Transform followTransform)
    {
        transform.position = new Vector3(center.x, center.y, 0f);
        startColor = color;
        lifetime = Mathf.Max(0.05f, duration);
        // Cap max radius to avoid giant fullscreen transparent overdraw spikes on arrival scan!
        endRadius = Mathf.Clamp(finalRadius, 0.2f, GameSettingsService.IsLowEndGraphics ? 14f : 22f);
        elapsed = 0f;
        followTarget = followTransform;
        followOffset = followTransform != null ? transform.position - followTransform.position : Vector3.zero;
        NebulaStealthZone.NotifyScanPulse(center, finalRadius);

        if (spriteOverride != null)
        {
            pulseSprite = spriteOverride;
        }

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.sprite = pulseSprite;
        spriteRenderer.sortingOrder = sortingOrder;
        spriteRenderer.sharedMaterial = pulseMaterial != null ? pulseMaterial : spriteRenderer.sharedMaterial;

        if (pulseSprite != null)
        {
            float boundsSize = Mathf.Max(0.01f, Mathf.Max(pulseSprite.bounds.size.x, pulseSprite.bounds.size.y));
            spriteScaleFactor = 1f / boundsSize;
        }
        else
        {
            spriteScaleFactor = 1f;
        }

        ApplyState(0f);
    }

    private void Update()
    {
        if (followTarget != null)
        {
            transform.position = new Vector3(followTarget.position.x + followOffset.x, followTarget.position.y + followOffset.y, 0f);
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        float eased = 1f - (1f - t) * (1f - t);
        ApplyState(eased, t);

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void ApplyState(float eased, float t = 0f)
    {
        if (spriteRenderer == null)
        {
            return;
        }

        float radius = Mathf.Lerp(startRadius, endRadius, eased);
        transform.localScale = new Vector3(radius * spriteScaleFactor, radius * spriteScaleFactor, 1f);

        Color color = startColor;
        color.a = Mathf.Clamp01(Mathf.Lerp(startColor.a * startAlphaMultiplier, startColor.a * endAlphaMultiplier, t));
        spriteRenderer.color = color;
        spriteRenderer.enabled = color.a > 0.001f;
    }
}
