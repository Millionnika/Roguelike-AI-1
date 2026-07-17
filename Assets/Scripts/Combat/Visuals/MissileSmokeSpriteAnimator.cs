using UnityEngine;

[DisallowMultipleComponent]
public sealed class MissileSmokeSpriteAnimator : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform spriteTransform;
    [Tooltip("Необязательно: готовые спрайты для старых эффектов. Для нового дыма используйте Texture2D-кадры ниже.")]
    [SerializeField] private Sprite[] frames;
    [Tooltip("Кадры дыма как обычные PNG-текстуры. Спрайты создаются при запуске, поэтому кадры можно безопасно менять в инспекторе.")]
    [SerializeField] private Texture2D[] frameTextures;
    [SerializeField, Min(0.05f)] private float duration = 0.62f;
    [SerializeField] private bool randomStartFrame = true;
    [SerializeField] private bool rotateFrames = true;
    [Tooltip("Случайное отклонение масштаба каждого облачка дыма.")]
    [SerializeField, Range(0f, 0.35f)] private float randomScaleJitter = 0.12f;
    [Tooltip("Случайное отклонение плотности каждого облачка дыма.")]
    [SerializeField, Range(0f, 0.3f)] private float randomAlphaJitter = 0.1f;
    [SerializeField] private bool destroyOnComplete;

    [Header("Look")]
    [SerializeField] private Color tint = new Color(1f, 1f, 1f, 0.72f);
    [SerializeField, Min(0.01f)] private float startScale = 0.22f;
    [SerializeField, Min(0.01f)] private float endScale = 0.62f;

    private float elapsed;
    private float initialRotation;
    private Sprite[] runtimeFrames;
    private float scaleJitter = 1f;
    private float alphaJitter = 1f;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        }

        if (spriteTransform == null)
        {
            spriteTransform = spriteRenderer != null ? spriteRenderer.transform : transform;
        }

        BuildRuntimeFrames();
        if (spriteRenderer != null && frames != null && frames.Length > 0)
        {
            spriteRenderer.sprite = frames[0];
        }

        initialRotation = Random.Range(0f, 360f);
        scaleJitter = Random.Range(1f - randomScaleJitter, 1f + randomScaleJitter);
        alphaJitter = Random.Range(1f - randomAlphaJitter, 1f + randomAlphaJitter);
        if (randomStartFrame && frames != null && frames.Length > 0)
        {
            elapsed = Random.Range(0f, duration * 0.35f);
        }
    }

    private void BuildRuntimeFrames()
    {
        if (frameTextures == null || frameTextures.Length == 0)
        {
            return;
        }

        runtimeFrames = new Sprite[frameTextures.Length];
        for (int i = 0; i < frameTextures.Length; i++)
        {
            Texture2D texture = frameTextures[i];
            if (texture == null)
            {
                continue;
            }

            runtimeFrames[i] = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        frames = runtimeFrames;
    }

    private void OnDestroy()
    {
        if (runtimeFrames == null)
        {
            return;
        }

        for (int i = 0; i < runtimeFrames.Length; i++)
        {
            if (runtimeFrames[i] != null)
            {
                Destroy(runtimeFrames[i]);
            }
        }
    }

    private void Update()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            return;
        }

        elapsed += Time.deltaTime;
        float normalizedTime = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
        int frameIndex = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(normalizedTime * frames.Length));
        spriteRenderer.sprite = frames[frameIndex];
        spriteTransform.localPosition = -spriteRenderer.sprite.bounds.center;

        Color color = tint;
        color.a = tint.a * alphaJitter * (1f - normalizedTime) * (0.9f + 0.1f * Mathf.Sin(normalizedTime * Mathf.PI));
        spriteRenderer.color = color;

        float scaleT = Mathf.SmoothStep(0f, 1f, normalizedTime);
        transform.localScale = Vector3.one * (Mathf.Lerp(startScale, endScale, scaleT) * scaleJitter);
        if (rotateFrames)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, initialRotation + normalizedTime * 28f);
        }

        if (elapsed >= duration)
        {
            enabled = false;
            if (destroyOnComplete)
            {
                Destroy(gameObject);
            }
        }
    }
}
