using UnityEngine;

[DisallowMultipleComponent]
public sealed class TeleportTrailVfx : MonoBehaviour
{
    private static Material sharedLineMaterial;
    private LineRenderer lineRenderer;
    private Color startColor = Color.cyan;
    private float lifetime = 0.24f;
    private float elapsed;

    public void Initialize(Vector3 from, Vector3 to, Color color, float duration, float width, int sortingOrder)
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        startColor = color;
        lifetime = Mathf.Max(0.05f, duration);
        elapsed = 0f;

        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.SetPosition(0, new Vector3(from.x, from.y, 0f));
        lineRenderer.SetPosition(1, new Vector3(to.x, to.y, 0f));
        lineRenderer.startWidth = Mathf.Max(0.01f, width);
        lineRenderer.endWidth = Mathf.Max(0.01f, width * 0.35f);
        lineRenderer.startColor = startColor;
        lineRenderer.endColor = startColor;
        lineRenderer.sortingOrder = sortingOrder;
        lineRenderer.numCapVertices = 6;
        lineRenderer.numCornerVertices = 2;

        lineRenderer.sharedMaterial = GetSharedLineMaterial();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        float width = Mathf.Lerp(lineRenderer.startWidth, 0.01f, t);
        Color color = startColor;
        color.a = Mathf.Lerp(startColor.a, 0f, t);

        if (lineRenderer != null)
        {
            lineRenderer.startWidth = width;
            lineRenderer.endWidth = width * 0.35f;
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private static Material GetSharedLineMaterial()
    {
        if (sharedLineMaterial == null)
        {
            sharedLineMaterial = new Material(Shader.Find("Sprites/Default"))
            {
                name = "TeleportTrailVfx_LineMaterial"
            };
        }

        return sharedLineMaterial;
    }
}
