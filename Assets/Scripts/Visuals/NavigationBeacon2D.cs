using UnityEngine;

/// <summary>
/// Subtle blinking sci-fi navigation/dock strobe beacon with soft additive glow halo.
/// Attached to ShipDock and AlliedRepairBase corners/pylons.
/// </summary>
[DisallowMultipleComponent]
public sealed class NavigationBeacon2D : MonoBehaviour
{
    [SerializeField] private Color beaconColor = new Color(0.25f, 0.95f, 1f, 1f);
    [SerializeField, Min(0.1f)] private float blinkSpeed = 2.2f;
    [SerializeField] private float phaseOffset;
    [SerializeField, Min(0.05f)] private float coreScale = 0.22f;
    [SerializeField, Min(0.1f)] private float haloScale = 0.95f;
    [SerializeField, Range(0f, 1f)] private float minIntensity = 0.12f;
    [SerializeField] private int sortingOrder = 8;

    private static Sprite cachedGlowSprite;
    private static Material sharedBeaconMaterial;
    private SpriteRenderer coreRenderer;
    private SpriteRenderer haloRenderer;

    public static NavigationBeacon2D Create(Transform parent, string name, Vector3 localPos, Color color, float speed, float phase, float core = 0.22f, float halo = 0.95f, int order = 8)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        NavigationBeacon2D beacon = go.AddComponent<NavigationBeacon2D>();
        beacon.beaconColor = color;
        beacon.blinkSpeed = speed;
        beacon.phaseOffset = phase;
        beacon.coreScale = core;
        beacon.haloScale = halo;
        beacon.sortingOrder = order;
        beacon.Build();
        return beacon;
    }

    private void Awake()
    {
        Build();
    }

    private void Build()
    {
        if (coreRenderer == null)
        {
            Transform existingCore = transform.Find("Core");
            if (existingCore != null) coreRenderer = existingCore.GetComponent<SpriteRenderer>();
        }
        if (haloRenderer == null)
        {
            Transform existingHalo = transform.Find("Halo");
            if (existingHalo != null) haloRenderer = existingHalo.GetComponent<SpriteRenderer>();
        }
        if (coreRenderer != null && haloRenderer != null) return;
        Sprite spr = GetOrCreateGlowSprite();
        Material addMat = CreateAdditiveMaterial();

        if (haloRenderer == null)
        {
            GameObject haloGo = new GameObject("Halo", typeof(SpriteRenderer));
            haloGo.transform.SetParent(transform, false);
            haloRenderer = haloGo.GetComponent<SpriteRenderer>();
            haloRenderer.sprite = spr;
            haloRenderer.sharedMaterial = addMat;
            haloRenderer.sortingOrder = sortingOrder;
            haloGo.transform.localScale = Vector3.one * haloScale;
        }

        if (coreRenderer == null)
        {
            GameObject coreGo = new GameObject("Core", typeof(SpriteRenderer));
            coreGo.transform.SetParent(transform, false);
            coreRenderer = coreGo.GetComponent<SpriteRenderer>();
            coreRenderer.sprite = spr;
            coreRenderer.sharedMaterial = addMat;
            coreRenderer.sortingOrder = sortingOrder + 1;
            coreGo.transform.localScale = Vector3.one * coreScale;
        }
    }

    private void Update()
    {
        if (coreRenderer == null || haloRenderer == null) return;
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * blinkSpeed + phaseOffset);
        // Sharp strobe pulse: dark pause -> bright flash
        float strobe = Mathf.Pow(wave, 3.2f);
        float intensity = Mathf.Lerp(minIntensity, 1f, strobe);

        Color coreCol = Color.Lerp(beaconColor, Color.white, 0.06f * strobe);
        coreCol.a = intensity * 0.86f;
        coreRenderer.color = coreCol;

        Color haloCol = beaconColor;
        haloCol.a = intensity * 0.34f;
        haloRenderer.color = haloCol;
    }

    private static Material CreateAdditiveMaterial()
    {
        if (sharedBeaconMaterial == null)
        {
            Shader shader = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            sharedBeaconMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (sharedBeaconMaterial.HasProperty("_Intensity"))
            {
                sharedBeaconMaterial.SetFloat("_Intensity", 0.82f);
            }
        }
        return sharedBeaconMaterial;
    }

    private static Sprite GetOrCreateGlowSprite()
    {
        if (cachedGlowSprite != null) return cachedGlowSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - r, 2.4f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        cachedGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedGlowSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedGlowSprite;
    }
}
