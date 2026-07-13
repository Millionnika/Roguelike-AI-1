using UnityEngine;

public sealed class DroneLaserProjectileVisual : MonoBehaviour
{
    [Tooltip("Время полета визуального луча до точки назначения, в секундах.")]
    [SerializeField, Min(0.01f)] private float travelDuration = 0.22f;
    [Tooltip("Поворачивать спрайт луча по направлению его движения.")]
    [SerializeField] private bool rotateToTravelDirection = true;
    [Tooltip("Цвет визуальной части лазерного снаряда.")]
    [SerializeField] private Color tint = new Color(0.18f, 0.9f, 1f, 1f);

    private Vector3 targetPosition;
    private Vector3 startPosition;
    private float elapsed;

    public static void Spawn(GameObject prefab, Vector3 origin, Vector3 target)
    {
        if (prefab == null)
        {
            return;
        }

        GameObject instance = Object.Instantiate(prefab, origin, Quaternion.identity);
        DroneLaserProjectileVisual visual = instance.GetComponent<DroneLaserProjectileVisual>();
        if (visual == null)
        {
            visual = instance.AddComponent<DroneLaserProjectileVisual>();
        }

        visual.Launch(origin, target);
    }

    public void Launch(Vector3 origin, Vector3 target)
    {
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.color = tint;
            spriteRenderer.sortingOrder = 4501;
        }

        startPosition = origin;
        targetPosition = target;
        elapsed = 0f;
        transform.position = origin;
        if (rotateToTravelDirection)
        {
            Vector3 direction = target - origin;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            }
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float duration = Mathf.Max(0.01f, travelDuration);
        float progress = Mathf.Clamp01(elapsed / duration);
        transform.position = Vector3.Lerp(startPosition, targetPosition, progress);

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
