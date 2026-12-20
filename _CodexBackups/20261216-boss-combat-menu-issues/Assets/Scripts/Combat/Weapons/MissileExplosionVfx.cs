using UnityEngine;

/// <summary>Lightweight expanding shock rings used for missile impacts.</summary>
public sealed class MissileExplosionVfx : MonoBehaviour
{
    private const int TextureSize = 64;
    private static Sprite cachedRingSprite;

    private SpriteRenderer leadingRing;
    private SpriteRenderer trailingRing;
    private float lifetime;
    private float elapsed;
    private float endScale;

    public static void Spawn(Vector2 position, float radius)
    {
        GameObject effectObject = new GameObject("MissileExplosionVfx");
        effectObject.transform.position = new Vector3(position.x, position.y, 0f);

        MissileExplosionVfx effect = effectObject.AddComponent<MissileExplosionVfx>();
        effect.Initialize(radius);
    }

    private void Awake()
    {
        GameObject leading = new GameObject("LeadingShockRing", typeof(SpriteRenderer));
        leading.transform.SetParent(transform, false);
        leadingRing = leading.GetComponent<SpriteRenderer>();
        leadingRing.sprite = GetRingSprite();
        leadingRing.color = new Color(1f, 0.76f, 0.32f, 0.82f);
        leadingRing.sortingOrder = 5000;

        GameObject trailing = new GameObject("TrailingShockRing", typeof(SpriteRenderer));
        trailing.transform.SetParent(transform, false);
        trailingRing = trailing.GetComponent<SpriteRenderer>();
        trailingRing.sprite = GetRingSprite();
        trailingRing.color = new Color(1f, 0.34f, 0.12f, 0.62f);
        trailingRing.sortingOrder = 4999;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = lifetime > 0.0001f ? Mathf.Clamp01(elapsed / lifetime) : 1f;

        float leadingProgress = Mathf.SmoothStep(0f, 1f, progress);
        float trailingProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - 0.14f) / 0.86f));
        SetRing(leadingRing, leadingProgress, Mathf.Lerp(0.8f, 0f, progress));
        SetRing(trailingRing, trailingProgress, Mathf.Lerp(0.55f, 0f, progress));

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void Initialize(float radius)
    {
        endScale = Mathf.Max(0.9f, Mathf.Max(0.5f, radius) * 1.65f);
        lifetime = Mathf.Clamp(0.32f + Mathf.Max(0f, radius) * 0.025f, 0.38f, 0.72f);
    }

    private void SetRing(SpriteRenderer renderer, float progress, float alpha)
    {
        if (renderer == null) return;

        float start = Mathf.Max(0.12f, endScale * 0.12f);
        float scale = Mathf.Lerp(start, endScale, progress);
        renderer.transform.localScale = Vector3.one * scale;
        Color color = renderer.color;
        color.a = alpha;
        renderer.color = color;
    }

    private static Sprite GetRingSprite()
    {
        if (cachedRingSprite != null) return cachedRingSprite;

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.name = "MissileShockRingTexture";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[TextureSize * TextureSize];
        float half = (TextureSize - 1f) * 0.5f;
        float outerRadius = half - 1f;
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float normalized = Mathf.Sqrt(dx * dx + dy * dy) / outerRadius;
                float ring = 1f - Mathf.SmoothStep(0.025f, 0.12f, Mathf.Abs(normalized - 0.77f));
                float edgeFade = 1f - Mathf.SmoothStep(0.88f, 1f, normalized);
                float alpha = Mathf.Clamp01(ring * edgeFade);
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);
        cachedRingSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f),
            TextureSize);
        return cachedRingSprite;
    }
}
