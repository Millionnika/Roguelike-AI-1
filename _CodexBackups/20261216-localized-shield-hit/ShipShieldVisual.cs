using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShipShieldVisual : MonoBehaviour
{
    [Header("References")]
    [Tooltip("SpriteRenderer щита (обычно Shield_0 или Aura), у которого будет меняться прозрачность и цвет.")]
    [SerializeField] private SpriteRenderer shieldRenderer;
    [Tooltip("Физический коллайдер слоя щита. Он перехватывает попадания, пока прочность щита выше нуля.")]
    [SerializeField] private CircleCollider2D shieldCollider;
    [Tooltip("Материал щита. Оставьте пустым, если хотите использовать материал со SpriteRenderer.")]
    [SerializeField] private Material shieldMaterial;
    [Tooltip("Спрайт для короткой вспышки/кольца в точке попадания по щиту.")]
    [SerializeField] private Sprite impactSprite;

    [Header("Shield")]
    [Tooltip("Базовый цвет щита. По этому цвету считается итоговая прозрачность.")]
    [SerializeField] private Color baseColor = Color.white;
    [Tooltip("Если включено, базовый цвет автоматически берется из текущего цвета SpriteRenderer.")]
    [SerializeField] private bool readBaseColorFromRenderer = true;
    [Tooltip("Сила дыхания щита (амплитуда пульсации прозрачности).")]
    [SerializeField, Range(0f, 0.6f)] private float pulseAlpha = 0.12f;
    [Tooltip("Скорость дыхания щита.")]
    [SerializeField, Min(0.1f)] private float pulseSpeed = 3.2f;
    [Tooltip("Насколько щит становится ярче в момент попадания.")]
    [SerializeField, Range(0f, 2f)] private float hitAlphaBoost = 0.55f;
    [Tooltip("Сила подкрашивания щита в цвет попадания.")]
    [SerializeField, Range(0f, 1f)] private float hitTintStrength = 0.65f;
    [Tooltip("Цвет подсветки щита в момент попадания.")]
    [SerializeField] private Color hitTint = new Color(0.72f, 0.95f, 1f, 1f);

    [Header("Shield Hit Pulse")]
    [Tooltip("Длительность короткой вспышки щита после поглощения урона щитом, в секундах.")]
    [SerializeField, Min(0.05f)] private float shieldHitPulseDuration = 0.18f;
    [Tooltip("Дополнительная прозрачность щита во время короткой вспышки. Помогает увидеть попадание даже без impact sprite.")]
    [SerializeField, Range(0f, 2f)] private float shieldHitPulseAlphaBoost = 0.45f;
    [Tooltip("Цвет короткой вспышки щита при поглощении урона.")]
    [SerializeField] private Color shieldHitPulseColor = new Color(0.72f, 0.95f, 1f, 1f);
    [Tooltip("Небольшое увеличение масштаба щита во время вспышки. 0 отключает масштабный pulse.")]
    [SerializeField, Range(0f, 0.2f)] private float shieldHitPulseScaleBoost = 0.04f;

    [Header("Hit Ripple")]
    [Tooltip("Длительность вспышки/кольца попадания по щиту (секунды).")]
    [SerializeField, Min(0.05f)] private float impactDuration = 0.24f;
    [Tooltip("Начальный масштаб кольца попадания.")]
    [SerializeField, Min(0f)] private float impactStartScale = 0.08f;
    [Tooltip("Конечный масштаб кольца попадания.")]
    [SerializeField, Min(0.01f)] private float impactEndScale = 0.52f;
    [Tooltip("Максимальная прозрачность вспышки/кольца попадания.")]
    [SerializeField, Range(0f, 2f)] private float impactAlpha = 1.2f;
    [Tooltip("Как сильно урон щиту влияет на яркость вспышки.")]
    [SerializeField, Range(0f, 3f)] private float impactDamageScale = 0.025f;
    [Tooltip("Цвет вспышки/кольца попадания.")]
    [SerializeField] private Color impactColor = new Color(0.78f, 0.97f, 1f, 1f);
    [Tooltip("Смещение sorting order относительно спрайта щита.")]
    [SerializeField] private int impactSortingOrderOffset = 1;

    private readonly List<ImpactRipple> activeRipples = new List<ImpactRipple>();
    private float pulseOffset;
    private float shieldHitPulseTimer;
    private float shieldHitPulseIntensity;
    private Vector3 baseShieldScale = Vector3.one;

    private sealed class ImpactRipple
    {
        public SpriteRenderer Renderer;
        public float Timer;
        public float Intensity;
    }

    public void Initialize(SpriteRenderer renderer, Material material, Sprite rippleSprite, Color fallbackBaseColor, float randomPulseOffset)
    {
        if (shieldRenderer == null)
        {
            shieldRenderer = renderer;
        }

        if (shieldMaterial == null)
        {
            shieldMaterial = material;
        }

        if (impactSprite == null)
        {
            impactSprite = rippleSprite;
        }

        pulseOffset = randomPulseOffset;

        if (shieldRenderer == null)
        {
            return;
        }

        EnsurePhysicalShieldCollider();

        if (shieldMaterial != null)
        {
            shieldRenderer.sharedMaterial = shieldMaterial;
        }

        baseShieldScale = shieldRenderer.transform.localScale;

        Color rendererColor = shieldRenderer.color;
        if (readBaseColorFromRenderer && rendererColor.a > 0.001f)
        {
            baseColor = rendererColor;
        }
        else if (baseColor.a <= 0f)
        {
            baseColor = fallbackBaseColor.a > 0.001f ? fallbackBaseColor : new Color(0.24f, 0.82f, 1f, 0.62f);
        }
        // В покое щит еле заметный (прозрачный с лёгким переливом), ярко проявляется при попадании
        Color targetCol = (baseColor.r > baseColor.b * 1.15f)
            ? new Color(1f, 0.48f, 0.18f, 0.10f)
            : new Color(0.22f, 0.84f, 1f, 0.11f);
        baseColor = targetCol;
        wasShieldUp = true;
    }

    private bool wasShieldUp;
    private float shieldBreakTimer;

    public void SetShieldState(float shieldPercent, float hitFlash)
    {
        if (shieldRenderer == null)
        {
            return;
        }

        float percent = Mathf.Clamp01(shieldPercent);
        if (shieldCollider != null)
        {
            shieldCollider.enabled = percent > 0.001f;
        }

        if (percent <= 0.001f)
        {
            if (wasShieldUp)
            {
                wasShieldUp = false;
                shieldBreakTimer = 0.28f;
            }
            if (shieldBreakTimer > 0f)
            {
                shieldBreakTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(shieldBreakTimer / 0.28f);
                shieldRenderer.enabled = true;
                shieldRenderer.color = new Color(0.55f, 0.92f, 1f, t * 0.85f);
                shieldRenderer.transform.localScale = baseShieldScale * (1f + (1f - t) * 0.28f);
                return;
            }
            shieldRenderer.enabled = false;
            return;
        }

        wasShieldUp = true;
        shieldBreakTimer = 0f;
        float hit = Mathf.Clamp01(hitFlash);
        float localHit = GetShieldHitPulse01();
        float combinedHit = Mathf.Clamp01(Mathf.Max(hit, localHit));
        float pulse = 1f + Mathf.Sin((Time.time + pulseOffset) * pulseSpeed) * 0.25f;
        float shimmer = 0.5f + 0.5f * Mathf.Sin((Time.time + pulseOffset) * 2.1f);
        Color altTint = (baseColor.r > baseColor.b * 1.15f)
            ? new Color(1f, 0.72f, 0.28f, baseColor.a)
            : new Color(0.35f, 0.98f, 0.88f, baseColor.a);
        Color idleTint = Color.Lerp(baseColor, altTint, shimmer);
        float alpha = baseColor.a * percent * pulse + combinedHit * 0.52f;

        Color color = Color.Lerp(idleTint, hitTint, hit * hitTintStrength);
        color = Color.Lerp(color, shieldHitPulseColor, localHit);
        color.a = Mathf.Clamp01(alpha);
        shieldRenderer.color = color;
        shieldRenderer.enabled = color.a > 0.001f;

        if (shieldHitPulseScaleBoost > 0f)
        {
            float scale = 1f + combinedHit * shieldHitPulseScaleBoost;
            shieldRenderer.transform.localScale = baseShieldScale * scale;
        }
    }

    private void EnsurePhysicalShieldCollider()
    {
        if (shieldRenderer == null)
        {
            return;
        }

        string objectName = shieldRenderer.gameObject.name;
        if (objectName.IndexOf("shield", System.StringComparison.OrdinalIgnoreCase) < 0 &&
            objectName.IndexOf("aura", System.StringComparison.OrdinalIgnoreCase) < 0)
        {
            return;
        }

        if (shieldCollider == null)
        {
            shieldCollider = shieldRenderer.GetComponent<CircleCollider2D>();
        }
        if (shieldCollider == null)
        {
            shieldCollider = shieldRenderer.gameObject.AddComponent<CircleCollider2D>();
        }

        shieldCollider.isTrigger = true;
        if (shieldRenderer.sprite != null)
        {
            Bounds spriteBounds = shieldRenderer.sprite.bounds;
            shieldCollider.offset = spriteBounds.center;
            shieldCollider.radius = Mathf.Max(0.05f, Mathf.Max(spriteBounds.extents.x, spriteBounds.extents.y));
        }
    }

    public void PlayImpact(Vector2 worldPoint, float absorbedShieldDamage)
    {
        if (absorbedShieldDamage <= 0f)
        {
            return;
        }

        TriggerShieldPulse(absorbedShieldDamage);

        if (shieldRenderer == null)
        {
            return;
        }

        Sprite rippleSprite = impactSprite != null ? impactSprite : GetFallbackImpactSprite();

        GameObject rippleObject = new GameObject("ShieldImpactRipple");
        rippleObject.transform.SetParent(transform, true);
        rippleObject.transform.position = new Vector3(worldPoint.x, worldPoint.y, shieldRenderer.transform.position.z);
        rippleObject.transform.rotation = Quaternion.identity;

        SpriteRenderer rippleRenderer = rippleObject.AddComponent<SpriteRenderer>();
        rippleRenderer.sprite = rippleSprite;
        rippleRenderer.sortingLayerID = shieldRenderer.sortingLayerID;
        rippleRenderer.sortingOrder = shieldRenderer.sortingOrder + impactSortingOrderOffset;
        rippleRenderer.sharedMaterial = shieldRenderer.sharedMaterial;

        float intensity = Mathf.Clamp01(absorbedShieldDamage * impactDamageScale);
        activeRipples.Add(new ImpactRipple
        {
            Renderer = rippleRenderer,
            Timer = 0f,
            Intensity = Mathf.Max(0.45f, intensity)
        });
    }

    private static Sprite fallbackImpactSprite;
    private static Sprite GetFallbackImpactSprite()
    {
        if (fallbackImpactSprite != null) return fallbackImpactSprite;
        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        float maxR = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / maxR;
                float ring = Mathf.Exp(-Mathf.Pow((d - 0.65f) * 4.5f, 2f));
                float core = Mathf.Clamp01(1f - d) * 0.45f;
                float a = d <= 1f ? Mathf.Clamp01(ring + core) : 0f;
                tex.SetPixel(x, y, new Color(0.55f, 0.92f, 1f, a));
            }
        }
        tex.Apply();
        fallbackImpactSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return fallbackImpactSprite;
    }

    private void Update()
    {
        UpdateShieldPulse(Time.deltaTime);
        UpdateRipples(Time.deltaTime);
    }

    private void OnDisable()
    {
        ResetShieldPulse();
        ClearRipples();
    }

    private void OnDestroy()
    {
        ClearRipples();
    }

    private void UpdateRipples(float deltaTime)
    {
        for (int i = activeRipples.Count - 1; i >= 0; i--)
        {
            ImpactRipple ripple = activeRipples[i];
            if (ripple == null || ripple.Renderer == null)
            {
                activeRipples.RemoveAt(i);
                continue;
            }

            ripple.Timer += Mathf.Max(0f, deltaTime);
            float duration = Mathf.Max(0.05f, impactDuration);
            float t = Mathf.Clamp01(ripple.Timer / duration);
            float fadeOut = 1f - t;
            float eased = 1f - Mathf.Pow(1f - t, 2f);
            float scale = Mathf.Lerp(Mathf.Max(0f, impactStartScale), Mathf.Max(impactStartScale, impactEndScale), eased);

            ripple.Renderer.transform.localScale = new Vector3(scale, scale, 1f);
            Color color = impactColor;
            color.a = Mathf.Clamp01(impactAlpha * ripple.Intensity * fadeOut);
            ripple.Renderer.color = color;

            if (t >= 1f)
            {
                Destroy(ripple.Renderer.gameObject);
                activeRipples.RemoveAt(i);
            }
        }
    }

    private void ClearRipples()
    {
        for (int i = 0; i < activeRipples.Count; i++)
        {
            ImpactRipple ripple = activeRipples[i];
            if (ripple != null && ripple.Renderer != null)
            {
                Destroy(ripple.Renderer.gameObject);
            }
        }

        activeRipples.Clear();
    }

    private void TriggerShieldPulse(float absorbedShieldDamage)
    {
        shieldHitPulseTimer = Mathf.Max(shieldHitPulseTimer, shieldHitPulseDuration);
        shieldHitPulseIntensity = Mathf.Max(shieldHitPulseIntensity, Mathf.Clamp01(absorbedShieldDamage * impactDamageScale));
        shieldHitPulseIntensity = Mathf.Max(0.35f, shieldHitPulseIntensity);
    }

    private void UpdateShieldPulse(float deltaTime)
    {
        if (shieldHitPulseTimer <= 0f)
        {
            return;
        }

        shieldHitPulseTimer = Mathf.Max(0f, shieldHitPulseTimer - Mathf.Max(0f, deltaTime));
        if (shieldHitPulseTimer <= 0f && shieldRenderer != null && shieldHitPulseScaleBoost > 0f)
        {
            shieldRenderer.transform.localScale = baseShieldScale;
        }
    }

    private float GetShieldHitPulse01()
    {
        if (shieldHitPulseTimer <= 0f)
        {
            return 0f;
        }

        float duration = Mathf.Max(0.05f, shieldHitPulseDuration);
        float normalized = Mathf.Clamp01(shieldHitPulseTimer / duration);
        return normalized * normalized * shieldHitPulseIntensity;
    }

    private void ResetShieldPulse()
    {
        shieldHitPulseTimer = 0f;
        shieldHitPulseIntensity = 0f;
        if (shieldRenderer != null && shieldHitPulseScaleBoost > 0f)
        {
            shieldRenderer.transform.localScale = baseShieldScale;
        }
    }
}
