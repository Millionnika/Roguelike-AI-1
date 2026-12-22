using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AlliedDefenseZoneVisual : MonoBehaviour
{
    [Header("Физические ссылки зоны")]
    [SerializeField] private SpriteRenderer fillRenderer;
    [SerializeField] private SpriteRenderer ringRenderer;
    [SerializeField] private TMP_Text rescueText;
    [SerializeField] private TMP_Text timerText;

    [Header("Размер и цвета")]
    [SerializeField, Min(0.1f)] private float radius = 7.5f;
    [SerializeField] private Color inactiveFillColor = new Color(0.18f, 0.95f, 0.62f, 1f);
    [SerializeField] private Color activeFillColor = new Color(0.18f, 0.95f, 0.62f, 1f);
    [SerializeField] private Color ringColor = new Color(0.18f, 0.95f, 0.62f, 1f);
    [SerializeField] private Color warningRingColor = new Color(1f, 0.64f, 0.18f, 1f);
    [SerializeField] private Color completedRingColor = new Color(0.32f, 0.96f, 1f, 1f);
    [SerializeField, Min(0.01f)] private float pulseSpeed = 2.4f;
    [SerializeField, Min(0.01f)] private float pulseAmount = 0.06f;

    [Header("Анимация исчезновения после захвата")]
    [Tooltip("Длительность плавного исчезновения зоны после завершения эвакуации.")]
    [SerializeField, Min(0.1f)] private float fadeOutDuration = 1.25f;
    [Tooltip("Масштаб зоны в конце исчезновения (1.12 — мягкое расширение, 0.85 — сжатие).")]
    [SerializeField, Min(0.1f)] private float fadeOutScaleMultiplier = 1.12f;

    private static Sprite cachedQuadSprite;
    private Material zoneMaterial;

    private float duration = 1f;
    private float progress;
    private float remaining;
    private bool playerInside;
    private bool completed;
    private float fadeOutElapsed;
    private bool fadeOutFinished;

    public float Radius => radius;

    public void Configure(float zoneRadius, float rescueDuration)
    {
        radius = Mathf.Max(0.1f, zoneRadius);
        duration = Mathf.Max(0.1f, rescueDuration);
        EnsureZoneShaderMaterial();
        ApplyScale();
        RefreshVisual();
    }

    public void SetProgress(float progress01, float remainingSeconds, bool isPlayerInside, bool isCompleted)
    {
        progress = Mathf.Clamp01(progress01);
        remaining = Mathf.Max(0f, remainingSeconds);
        playerInside = isPlayerInside;
        if (isCompleted && !completed)
        {
            completed = true;
            fadeOutElapsed = 0f;
            fadeOutFinished = false;
        }
        else if (!isCompleted)
        {
            completed = false;
            fadeOutElapsed = 0f;
            fadeOutFinished = false;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }
        RefreshVisual();
    }

    private void Awake()
    {
        EnsureZoneShaderMaterial();
        ApplyScale();
        RefreshVisual();
    }

    private void OnDestroy()
    {
        if (zoneMaterial != null)
        {
            Destroy(zoneMaterial);
            zoneMaterial = null;
        }
    }

    private void Update()
    {
        if (completed && !fadeOutFinished)
        {
            fadeOutElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(fadeOutElapsed / Mathf.Max(0.1f, fadeOutDuration));
            float smooth = 1f - Mathf.Pow(1f - t, 3f);
            float alpha = 1f - smooth;

            float diameter = radius * 2f * Mathf.Lerp(1f, fadeOutScaleMultiplier, smooth);
            transform.localScale = Vector3.one * diameter;

            if (zoneMaterial != null)
            {
                Color b = ringColor; b.a *= alpha;
                Color w = warningRingColor; w.a *= alpha;
                Color p = completedRingColor; p.a *= alpha;
                zoneMaterial.SetColor("_BaseColor", b);
                zoneMaterial.SetColor("_WarningColor", w);
                zoneMaterial.SetColor("_ProgressColor", p);
                zoneMaterial.SetFloat("_Completed", 1f);
            }
            if (fillRenderer != null)
            {
                Color fc = fillRenderer.color;
                fc.a = alpha;
                fillRenderer.color = fc;
            }
            if (ringRenderer != null && ringRenderer.enabled)
            {
                Color rc = ringRenderer.color;
                rc.a = alpha;
                ringRenderer.color = rc;
            }
            if (rescueText != null)
            {
                rescueText.alpha = alpha;
            }
            if (timerText != null)
            {
                timerText.alpha = alpha;
            }

            if (t >= 1f)
            {
                fadeOutFinished = true;
                gameObject.SetActive(false);
            }
            return;
        }

        if (zoneMaterial == null && ringRenderer != null && !completed)
        {
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            ringRenderer.transform.localScale = Vector3.one * pulse;
        }
    }

    private void EnsureZoneShaderMaterial()
    {
        Shader shader = Shader.Find("SpaceFrontier/RescueZone2D");
        if (shader == null || fillRenderer == null)
        {
            return;
        }

        if (zoneMaterial == null || zoneMaterial.shader != shader)
        {
            if (zoneMaterial != null) Destroy(zoneMaterial);
            zoneMaterial = new Material(shader)
            {
                name = "RescueZone2D_Runtime",
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        fillRenderer.sprite = GetUnitQuadSprite();
        fillRenderer.sharedMaterial = zoneMaterial;
        fillRenderer.color = Color.white;
        fillRenderer.sortingOrder = 1;

        if (ringRenderer != null)
        {
            // The procedural shader draws both crisp outer perimeter and clockwise capture progress ring
            ringRenderer.enabled = false;
        }
    }

    private void ApplyScale()
    {
        float diameter = radius * 2f;
        transform.localScale = Vector3.one * diameter;

        // Keep world labels at uniform 1:1 world scale regardless of zone radius
        float invScale = diameter > 0.01f ? 1f / diameter : 1f;
        if (rescueText != null)
        {
            rescueText.transform.localScale = Vector3.one * invScale;
            rescueText.transform.localPosition = new Vector3(0f, 0.72f * invScale, 0f);
            rescueText.fontSize = 4.2f;
        }
        if (timerText != null)
        {
            timerText.transform.localScale = Vector3.one * invScale;
            timerText.transform.localPosition = new Vector3(0f, -0.72f * invScale, 0f);
            timerText.fontSize = 3.2f;
        }
    }

    private void RefreshVisual()
    {
        if (zoneMaterial != null)
        {
            zoneMaterial.SetColor("_BaseColor", ringColor);
            zoneMaterial.SetColor("_WarningColor", warningRingColor);
            zoneMaterial.SetColor("_ProgressColor", completedRingColor);
            zoneMaterial.SetFloat("_Progress", completed ? 1f : progress);
            zoneMaterial.SetFloat("_Inside", playerInside ? 1f : 0f);
            zoneMaterial.SetFloat("_Completed", completed ? 1f : 0f);
            zoneMaterial.SetFloat("_RadiusWorld", radius);
        }
        else
        {
            if (fillRenderer != null)
            {
                fillRenderer.color = playerInside || completed ? activeFillColor : inactiveFillColor;
            }

            if (ringRenderer != null)
            {
                ringRenderer.color = completed
                    ? completedRingColor
                    : playerInside
                        ? ringColor
                        : warningRingColor;
            }
        }

        if (rescueText != null)
        {
            bool isRu = GameSettingsService.IsRussian;
            rescueText.text = completed
                ? (isRu ? "ЭКИПАЖ ЭВАКУИРОВАН" : "CREW EVACUATED")
                : (isRu ? $"СПАСЕНИЕ ЭКИПАЖА {Mathf.RoundToInt(progress * 100f)}%" : $"RESCUE {Mathf.RoundToInt(progress * 100f)}%");
            rescueText.color = completed ? completedRingColor : (playerInside ? new Color(0.82f, 1f, 0.92f, 0.96f) : warningRingColor);
        }

        if (timerText != null)
        {
            bool isRu = GameSettingsService.IsRussian;
            timerText.text = completed
                ? (isRu ? "ЗАВЕРШЕНО" : "COMPLETE")
                : playerInside
                    ? (isRu ? $"ОСТАЛОСЬ {remaining:0.0} СЕК" : $"REMAINING {remaining:0.0}S")
                    : (isRu ? "ВОЙДИТЕ В ЗОНУ ОБОРОНЫ" : "ENTER DEFENSE PERIMETER");
            timerText.color = completed ? completedRingColor : new Color(0.88f, 0.96f, 1f, 0.92f);
        }
    }

    private static Sprite GetUnitQuadSprite()
    {
        if (cachedQuadSprite != null) return cachedQuadSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        cachedQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedQuadSprite;
    }

    private void OnValidate()
    {
        radius = Mathf.Max(0.1f, radius);
        pulseSpeed = Mathf.Max(0.01f, pulseSpeed);
        pulseAmount = Mathf.Max(0.01f, pulseAmount);
        ApplyScale();
    }
}
