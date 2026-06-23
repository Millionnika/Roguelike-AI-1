using UnityEngine;

[DisallowMultipleComponent]
public sealed class TeleportPulseVfx : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Color startColor;
    private float lifetime = 0.32f;
    private float elapsed;
    private float startScale = 0.35f;
    private float endScale = 2.4f;

    public void Initialize(Sprite sprite, Color color, float duration, float initialScale, float finalScale, int sortingOrder)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.sprite = sprite;
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = sortingOrder;
        startColor = color;
        lifetime = Mathf.Max(0.05f, duration);
        startScale = Mathf.Max(0.01f, initialScale);
        endScale = Mathf.Max(startScale, finalScale);
        elapsed = 0f;
        transform.localScale = Vector3.one * startScale;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        float eased = 1f - (1f - t) * (1f - t);
        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, eased);

        if (spriteRenderer != null)
        {
            Color color = startColor;
            color.a = Mathf.Lerp(startColor.a, 0f, t);
            spriteRenderer.color = color;
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
