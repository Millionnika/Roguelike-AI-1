using UnityEngine;

[DisallowMultipleComponent]
public sealed class MissileSmokeSpriteAnimator : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform spriteTransform;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(0.05f)] private float duration = 0.62f;
    [SerializeField] private bool randomStartFrame = true;
    [SerializeField] private bool rotateFrames = true;
    [SerializeField] private bool destroyOnComplete;

    [Header("Look")]
    [SerializeField] private Color tint = new Color(1f, 1f, 1f, 0.72f);
    [SerializeField, Min(0.01f)] private float startScale = 0.22f;
    [SerializeField, Min(0.01f)] private float endScale = 0.62f;

    private float elapsed;
    private float initialRotation;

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

        initialRotation = Random.Range(0f, 360f);
        if (randomStartFrame && frames != null && frames.Length > 0)
        {
            elapsed = Random.Range(0f, duration * 0.35f);
        }
    }

private void OnEnable()
    {
        // Apply a frame immediately when the puff is instantiated or reused from a pool.
        ApplyVisualState();
    }


private void Update()
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0)
        {
            return;
        }

        elapsed += Time.deltaTime;
        float normalizedTime = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
        ApplyVisualState(normalizedTime);

        if (elapsed >= duration)
        {
            enabled = false;
            if (destroyOnComplete)
            {
                Destroy(gameObject);
            }
        }
    }

private void ApplyVisualState()
    {
        float normalizedTime = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));
        ApplyVisualState(normalizedTime);
    }

    private void ApplyVisualState(float normalizedTime)
    {
        if (spriteRenderer == null || frames == null || frames.Length == 0 || spriteTransform == null)
        {
            return;
        }

        int frameIndex = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(normalizedTime * frames.Length));
        Sprite frame = frames[frameIndex];
        if (frame == null)
        {
            return;
        }

        spriteRenderer.sprite = frame;
        spriteTransform.localPosition = -frame.bounds.center;

        Color color = tint;
        color.a = tint.a * (1f - normalizedTime) * (0.9f + 0.1f * Mathf.Sin(normalizedTime * Mathf.PI));
        spriteRenderer.color = color;

        float scaleT = Mathf.SmoothStep(0f, 1f, normalizedTime);
        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, scaleT);
        if (rotateFrames)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, initialRotation + normalizedTime * 28f);
        }
    }

}