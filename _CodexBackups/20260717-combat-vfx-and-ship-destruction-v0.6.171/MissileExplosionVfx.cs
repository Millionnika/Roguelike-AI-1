using UnityEngine;

public sealed class MissileExplosionVfx : MonoBehaviour
{
    private const int TextureSize = 64;
    private static Sprite cachedCircleSprite;

    private SpriteRenderer spriteRenderer;
    private float lifetime;
    private float elapsed;
    private float startScale;
    private float endScale;
    private float startAlpha;

    public static void Spawn(Vector2 position, float radius)
    {
        GameObject effectObject = new GameObject("MissileExplosionVfx");
        effectObject.transform.position = new Vector3(position.x, position.y, -0.5f);

        MissileExplosionVfx effect = effectObject.AddComponent<MissileExplosionVfx>();
        effect.Initialize(radius);
    }

    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetCircleSprite();
        spriteRenderer.color = Color.white;
        spriteRenderer.sortingOrder = 5000;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = lifetime > 0.0001f ? Mathf.Clamp01(elapsed / lifetime) : 1f;

        float scale = Mathf.Lerp(startScale, endScale, progress);
        float alpha = Mathf.Lerp(startAlpha, 0f, progress);

        transform.localScale = Vector3.one * scale;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(1f, 1f, 1f, alpha);
        }

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void Initialize(float radius)
    {
        startScale = Mathf.Max(0.12f, radius * 0.8f);
        endScale = Mathf.Max(startScale * 1.8f, startScale + 0.35f);
        startAlpha = 0.85f;
        lifetime = Mathf.Max(0.08f, 0.18f + radius * 0.01f);
        transform.localScale = Vector3.one * startScale;
    }

    private static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null)
        {
            return cachedCircleSprite;
        }

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[TextureSize * TextureSize];
        float half = (TextureSize - 1f) * 0.5f;
        float radius = half - 1f;

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float normalized = distance / radius;
                float alpha = 0f;

                if (normalized <= 0.82f)
                {
                    alpha = 1f;
                }
                else if (normalized < 1f)
                {
                    alpha = Mathf.InverseLerp(1f, 0.82f, normalized);
                }

                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);

        cachedCircleSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f),
            TextureSize);

        return cachedCircleSprite;
    }
}
