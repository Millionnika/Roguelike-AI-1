using UnityEngine;

/// <summary>
/// Tiny animated electric sparks and soft cyan shimmer for Tesla / Chain Lightning weapon barrels.
/// Auto-attached to matching weapon visuals on player ships.
/// </summary>
[DisallowMultipleComponent]
public sealed class TeslaCoilSparkVfx : MonoBehaviour
{
    [SerializeField] private Color sparkColor = new Color(0.28f, 0.94f, 1f, 1f);
    [SerializeField] private int sparkCount = 4;
    [SerializeField] private float spreadX = 0.16f;
    [SerializeField] private float spreadY = 0.42f;

    private SpriteRenderer[] sparks;
    private float[] timers;
    private float[] durations;
    private static Sprite cachedSparkSprite;
    private static Material cachedAdditiveMat;

    private void Awake()
    {
        Build();
    }

    private void Build()
    {
        if (sparks != null) return;
        Sprite spr = GetSparkSprite();
        Material mat = GetAdditiveMaterial();
        sparks = new SpriteRenderer[sparkCount];
        timers = new float[sparkCount];
        durations = new float[sparkCount];

        for (int i = 0; i < sparkCount; i++)
        {
            GameObject go = new GameObject($"TeslaSpark_{i}", typeof(SpriteRenderer));
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = spr;
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = 13;
            sr.color = new Color(sparkColor.r, sparkColor.g, sparkColor.b, 0f);
            go.transform.localScale = Vector3.one * 0.14f;
            sparks[i] = sr;
            timers[i] = Random.Range(0f, 0.35f);
            durations[i] = Random.Range(0.10f, 0.24f);
        }
    }

    private void Update()
    {
        if (sparks == null) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < sparks.Length; i++)
        {
            SpriteRenderer sr = sparks[i];
            if (sr == null) continue;
            timers[i] -= dt;
            if (timers[i] <= 0f)
            {
                durations[i] = Random.Range(0.08f, 0.22f);
                timers[i] = durations[i] + Random.Range(0.06f, 0.36f);
                sr.transform.localPosition = new Vector3(
                    Random.Range(-spreadX, spreadX),
                    Random.Range(-spreadY, spreadY),
                    0f);
                float sc = Random.Range(0.09f, 0.19f);
                sr.transform.localScale = new Vector3(sc, sc * Random.Range(0.7f, 1.8f), 1f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            }

            float life = timers[i] / Mathf.Max(0.01f, durations[i]);
            float a = life > 0f && life <= 1f ? Mathf.Sin(life * Mathf.PI) * 0.92f : 0f;
            sr.color = new Color(sparkColor.r, sparkColor.g, sparkColor.b, a);
        }
    }

    private static Material GetAdditiveMaterial()
    {
        if (cachedAdditiveMat == null)
        {
            Shader sh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                cachedAdditiveMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                if (cachedAdditiveMat.HasProperty("_Intensity"))
                {
                    cachedAdditiveMat.SetFloat("_Intensity", 1.35f);
                }
            }
        }
        return cachedAdditiveMat;
    }

    private static Sprite GetSparkSprite()
    {
        if (cachedSparkSprite != null) return cachedSparkSprite;
        const int sz = 16;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = Mathf.Abs(x - half) / half;
                float dy = Mathf.Abs(y - half) / half;
                float cross = Mathf.Max(
                    Mathf.Clamp01(1f - dx * 2.4f) * Mathf.Clamp01(1f - dy * 1.1f),
                    Mathf.Clamp01(1f - dy * 2.4f) * Mathf.Clamp01(1f - dx * 1.1f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, cross));
            }
        }
        tex.Apply(false, true);
        cachedSparkSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedSparkSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedSparkSprite;
    }
}
