using UnityEngine;

/// <summary>Lightweight expanding shock rings used for missile impacts.</summary>
public sealed class MissileExplosionVfx : MonoBehaviour
{
    private const int TextureSize = 64;
    private static Material sharedEffectMaterial;
    private static Sprite cachedRingSprite;
    private static Sprite cachedFlashSprite;

    private SpriteRenderer leadingRing;
    private SpriteRenderer trailingRing;
    private SpriteRenderer centerFlash;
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
        GameObject flash = new GameObject("ExplosionCoreFlash", typeof(SpriteRenderer));
        flash.transform.SetParent(transform, false);
        centerFlash = flash.GetComponent<SpriteRenderer>();
        centerFlash.sprite = GetFlashSprite();
        centerFlash.color = new Color(1f, 0.94f, 0.72f, 0.95f);
        centerFlash.sortingOrder = 5001;
        centerFlash.sharedMaterial = GetEffectMaterial();

        GameObject leading = new GameObject("LeadingShockRing", typeof(SpriteRenderer));
        leading.transform.SetParent(transform, false);
        leadingRing = leading.GetComponent<SpriteRenderer>();
        leadingRing.sprite = GetRingSprite();
        leadingRing.color = new Color(1f, 0.76f, 0.32f, 0.82f);
        leadingRing.sortingOrder = 5000;
        leadingRing.sharedMaterial = GetEffectMaterial();

        GameObject trailing = new GameObject("TrailingShockRing", typeof(SpriteRenderer));
        trailing.transform.SetParent(transform, false);
        trailingRing = trailing.GetComponent<SpriteRenderer>();
        trailingRing.sprite = GetRingSprite();
        trailingRing.color = new Color(1f, 0.34f, 0.12f, 0.62f);
        trailingRing.sortingOrder = 4999;
        trailingRing.sharedMaterial = GetEffectMaterial();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = lifetime > 0.0001f ? Mathf.Clamp01(elapsed / lifetime) : 1f;

        float flashProgress = Mathf.Clamp01(elapsed / 0.11f);
        if (centerFlash != null)
        {
            centerFlash.transform.localScale = Vector3.one * Mathf.Lerp(endScale * 0.12f, endScale * 0.48f, flashProgress);
            Color flashColor = centerFlash.color;
            flashColor.a = Mathf.Lerp(0.95f, 0f, flashProgress);
            centerFlash.color = flashColor;
        }

        // The first, thicker shock front expands almost immediately; a dimmer
        // second front follows to make the blast read as a wave rather than a disc.
        float leadingProgress = Mathf.Clamp01(elapsed / 0.22f);
        float trailingProgress = Mathf.Clamp01((elapsed - 0.065f) / 0.27f);
        SetRing(leadingRing, leadingProgress, 0.92f * (1f - Mathf.SmoothStep(0.35f, 1f, leadingProgress)));
        SetRing(trailingRing, trailingProgress, 0.58f * (1f - Mathf.SmoothStep(0.35f, 1f, trailingProgress)));

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void Initialize(float radius)
    {
        endScale = Mathf.Max(1.2f, Mathf.Max(0.5f, radius) * 2.25f);
        lifetime = 0.5f;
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
                float ring = 1f - Mathf.SmoothStep(0.05f, 0.24f, Mathf.Abs(normalized - 0.77f));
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

    private static Sprite GetFlashSprite()
    {
        if (cachedFlashSprite != null) return cachedFlashSprite;

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.name = "MissileExplosionFlashTexture";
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
                float normalized = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                float alpha = normalized < 1f ? Mathf.Pow(1f - normalized, 2.2f) : 0f;
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);
        cachedFlashSprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
        return cachedFlashSprite;
    }

    private static Material GetEffectMaterial()
    {
        if (sharedEffectMaterial != null) return sharedEffectMaterial;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null)
        {
            sharedEffectMaterial = new Material(shader) { name = "MissileExplosionUnlitMaterial" };
        }
        return sharedEffectMaterial;
    }
}
