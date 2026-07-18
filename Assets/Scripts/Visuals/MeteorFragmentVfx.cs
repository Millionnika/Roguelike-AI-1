using UnityEngine;

[DisallowMultipleComponent]
public sealed class MeteorFragmentVfx : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float lifetime = 1.1f;
    [SerializeField, Min(0f)] private float drag = 1.5f;
    [SerializeField] private float rotationSpeed = 220f;

    private SpriteRenderer spriteRenderer;
    private Vector2 velocity;
    private float elapsed;
    private Color initialColor = Color.white;

    public void Launch(Vector2 direction, float speed, float scale)
    {
        velocity = direction.sqrMagnitude > 0.0001f ? direction.normalized * Mathf.Max(0f, speed) : Vector2.up * speed;
        transform.localScale = Vector3.one * Mathf.Max(0.05f, scale);
        transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        rotationSpeed *= Random.value < 0.5f ? -1f : 1f;
    }

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        if (spriteRenderer != null)
        {
            initialColor = spriteRenderer.color;
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        velocity = Vector2.MoveTowards(velocity, Vector2.zero, Mathf.Max(0f, drag) * Time.deltaTime);
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

        if (spriteRenderer != null)
        {
            Color color = initialColor;
            color.a = initialColor.a * (1f - Mathf.Clamp01(elapsed / Mathf.Max(0.1f, lifetime)));
            spriteRenderer.color = color;
        }

        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}