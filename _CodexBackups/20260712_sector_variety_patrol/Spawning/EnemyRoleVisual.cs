using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyRoleVisual : MonoBehaviour
{
    private const int TextureSize = 64;
    private static Sprite cachedAuraSprite;

    private SpriteRenderer bodyRenderer;
    private SpriteRenderer eliteAuraRenderer;
    private SpriteRenderer kamikazeWarningRenderer;
    private bool isElite;
    private bool isKamikaze;

    public void Configure(SpriteRenderer body, bool elite, bool kamikaze)
    {
        bodyRenderer = body;
        isElite = elite;
        isKamikaze = kamikaze;

        if (isElite)
        {
            eliteAuraRenderer = EnsureRenderer("EliteOutline", new Color(1f, 0.66f, 0.04f, 0.9f), 1.16f);
        }
        else
        {
            SetRendererActive(eliteAuraRenderer, false);
        }

        if (isKamikaze)
        {
            kamikazeWarningRenderer = EnsureRenderer("KamikazeWarning", new Color(1f, 0.08f, 0.04f, 0.85f), 1.55f);
        }
        else
        {
            SetRendererActive(kamikazeWarningRenderer, false);
        }
    }

    private void Update()
    {
        if (isElite && eliteAuraRenderer != null)
        {
            float pulse = 0.75f + Mathf.Sin(Time.time * 4.2f) * 0.2f;
            Color color = eliteAuraRenderer.color;
            color.a = 0.68f + pulse * 0.2f;
            eliteAuraRenderer.color = color;
            eliteAuraRenderer.transform.localScale = Vector3.one * (1.1f + pulse * 0.06f);
        }

        if (isKamikaze && kamikazeWarningRenderer != null)
        {
            float blink = Mathf.Clamp01(0.5f + Mathf.Sin(Time.time * 11f) * 0.5f);
            Color color = kamikazeWarningRenderer.color;
            color.a = 0.12f + blink * 0.78f;
            kamikazeWarningRenderer.color = color;
            kamikazeWarningRenderer.transform.localScale = Vector3.one * (1.35f + blink * 0.28f);
        }
    }

    private SpriteRenderer EnsureRenderer(string objectName, Color color, float scale)
    {
        Transform child = transform.Find(objectName);
        GameObject target = child != null ? child.gameObject : new GameObject(objectName);
        if (child == null)
        {
            target.transform.SetParent(transform, false);
        }

        SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = target.AddComponent<SpriteRenderer>();
        }

        if (renderer.sprite == null)
        {
            renderer.sprite = GetAuraSprite();
        }
        renderer.color = color;
        renderer.sortingLayerID = bodyRenderer != null ? bodyRenderer.sortingLayerID : 0;
        renderer.sortingOrder = bodyRenderer != null ? bodyRenderer.sortingOrder - 1 : -1;
        renderer.transform.localPosition = Vector3.zero;
        renderer.transform.localScale = Vector3.one * scale;
        renderer.enabled = true;
        return renderer;
    }

    private static void SetRendererActive(SpriteRenderer renderer, bool active)
    {
        if (renderer != null)
        {
            renderer.enabled = active;
        }
    }

    private static Sprite GetAuraSprite()
    {
        if (cachedAuraSprite != null)
        {
            return cachedAuraSprite;
        }

        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[TextureSize * TextureSize];
        float center = (TextureSize - 1f) * 0.5f;
        float outerRadius = center - 1f;
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float normalized = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / outerRadius;
                float alpha = normalized < 0.52f ? 0f : Mathf.Clamp01(Mathf.InverseLerp(1.05f, 0.52f, normalized));
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha * 0.9f);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);
        cachedAuraSprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
        return cachedAuraSprite;
    }
}
