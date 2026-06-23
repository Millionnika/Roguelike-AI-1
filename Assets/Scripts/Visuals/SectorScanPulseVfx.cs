using UnityEngine;

[DisallowMultipleComponent]
public sealed class SectorScanPulseVfx : MonoBehaviour
{
    private const int SegmentCount = 64;
    private static Material sharedLineMaterial;

    private LineRenderer lineRenderer;
    private Color startColor;
    private float lifetime = 1.2f;
    private float elapsed;
    private float startRadius = 0.6f;
    private float endRadius = 14f;

    public void Initialize(Vector3 center, Color color, float duration, float finalRadius, float width, int sortingOrder)
    {
        transform.position = new Vector3(center.x, center.y, 0f);
        startColor = color;
        lifetime = Mathf.Max(0.05f, duration);
        endRadius = Mathf.Max(0.2f, finalRadius);
        elapsed = 0f;

        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        lineRenderer.loop = true;
        lineRenderer.useWorldSpace = false;
        lineRenderer.positionCount = SegmentCount;
        lineRenderer.startWidth = Mathf.Max(0.01f, width);
        lineRenderer.endWidth = Mathf.Max(0.01f, width);
        lineRenderer.startColor = startColor;
        lineRenderer.endColor = startColor;
        lineRenderer.sortingOrder = sortingOrder;
        lineRenderer.numCapVertices = 4;
        lineRenderer.sharedMaterial = GetSharedLineMaterial();

        WriteCircle(startRadius);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        float eased = 1f - (1f - t) * (1f - t);
        WriteCircle(Mathf.Lerp(startRadius, endRadius, eased));

        if (lineRenderer != null)
        {
            Color color = startColor;
            color.a = Mathf.Lerp(startColor.a, 0f, t);
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void WriteCircle(float radius)
    {
        if (lineRenderer == null)
        {
            return;
        }

        for (int i = 0; i < SegmentCount; i++)
        {
            float angle = i / (float)SegmentCount * Mathf.PI * 2f;
            lineRenderer.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
        }
    }

    private static Material GetSharedLineMaterial()
    {
        if (sharedLineMaterial == null)
        {
            sharedLineMaterial = new Material(Shader.Find("Sprites/Default"))
            {
                name = "SectorScanPulseVfx_LineMaterial"
            };
        }

        return sharedLineMaterial;
    }
}
