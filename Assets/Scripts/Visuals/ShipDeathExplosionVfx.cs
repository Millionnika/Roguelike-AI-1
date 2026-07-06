using UnityEngine;

public sealed class ShipDeathExplosionVfx : MonoBehaviour
{
    private const int TextureSize = 32;
    private const int FragmentCount = 10;
    private const float Lifetime = 0.48f;
    private static Sprite cachedParticleSprite;

    private readonly SpriteRenderer[] fragments = new SpriteRenderer[FragmentCount];
    private readonly Vector3[] velocities = new Vector3[FragmentCount];
    private readonly float[] angularSpeeds = new float[FragmentCount];
    private SpriteRenderer flashRenderer;
    private float elapsed;
    private float radius;

    public static void Spawn(Vector3 position, float visualRadius)
    {
        GameObject effectObject = new GameObject("ShipDeathExplosionVfx");
        effectObject.transform.position = new Vector3(position.x, position.y, -0.6f);
        ShipDeathExplosionVfx effect = effectObject.AddComponent<ShipDeathExplosionVfx>();
        effect.Initialize(visualRadius);
    }

    private void Initialize(float visualRadius)
    {
        radius = Mathf.Clamp(visualRadius, 0.45f, 2.4f);
        Sprite sprite = GetParticleSprite();

        GameObject flashObject = new GameObject("Flash");
        flashObject.transform.SetParent(transform, false);
        flashRenderer = flashObject.AddComponent<SpriteRenderer>();
        flashRenderer.sprite = sprite;
        flashRenderer.color = new Color(1f, 0.74f, 0.28f, 0.82f);
        flashRenderer.sortingOrder = 5200;
        flashObject.transform.localScale = Vector3.one * radius * 1.8f;

        for (int i = 0; i < FragmentCount; i++)
        {
            float angle = i * Mathf.PI * 2f / FragmentCount;
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

            GameObject fragmentObject = new GameObject("Fragment_" + i);
            fragmentObject.transform.SetParent(transform, false);
            fragmentObject.transform.localPosition = direction * radius * 0.12f;
            fragmentObject.transform.localScale = Vector3.one * Random.Range(radius * 0.16f, radius * 0.32f);

            SpriteRenderer fragment = fragmentObject.AddComponent<SpriteRenderer>();
            fragment.sprite = sprite;
            fragment.color = Color.Lerp(
                new Color(1f, 0.42f, 0.16f, 0.92f),
                new Color(0.64f, 0.9f, 1f, 0.72f),
                Random.value * 0.35f);
            fragment.sortingOrder = 5201;

            fragments[i] = fragment;
            velocities[i] = direction * Random.Range(radius * 2.2f, radius * 4.2f);
            angularSpeeds[i] = Random.Range(-260f, 260f);
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Lifetime);
        float alpha = 1f - t;

        if (flashRenderer != null)
        {
            flashRenderer.transform.localScale = Vector3.one * Mathf.Lerp(radius * 1.8f, radius * 3.1f, t);
            Color color = flashRenderer.color;
            color.a = Mathf.Lerp(0.82f, 0f, t);
            flashRenderer.color = color;
        }

        for (int i = 0; i < fragments.Length; i++)
        {
            SpriteRenderer fragment = fragments[i];
            if (fragment == null)
            {
                continue;
            }

            Transform fragmentTransform = fragment.transform;
            fragmentTransform.localPosition += velocities[i] * Time.deltaTime;
            fragmentTransform.Rotate(0f, 0f, angularSpeeds[i] * Time.deltaTime);

            Color color = fragment.color;
            color.a = alpha;
            fragment.color = color;
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private static Sprite GetParticleSprite()
    {
        if (cachedParticleSprite != null)
        {
            return cachedParticleSprite;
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
                float dx = x - center;
                float dy = y - center;
                float normalized = Mathf.Sqrt(dx * dx + dy * dy) / outerRadius;
                float alpha = normalized <= 1f ? Mathf.SmoothStep(1f, 0f, normalized) : 0f;
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);

        cachedParticleSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f),
            TextureSize);

        return cachedParticleSprite;
    }
}
