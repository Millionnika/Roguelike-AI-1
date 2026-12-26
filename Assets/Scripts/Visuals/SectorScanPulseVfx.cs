using UnityEngine;

/// <summary>
/// Ultra-lightweight tactical sonar scan VFX using 2 concentric LineRenderer rings
/// (shared additive material + precomputed unit circle table).
/// Zero fullscreen quad overdraw, zero per-frame allocations, crisp sci-fi aesthetic!
/// </summary>
[DisallowMultipleComponent]
public sealed class SectorScanPulseVfx : MonoBehaviour
{
    private const int Segments = 48;
    private static Vector3[] unitCircle;
    private static Material sharedRingMaterial;

    [Header("Animation")]
    [SerializeField, Min(0.05f)] private float lifetime = 1.2f;
    [SerializeField, Min(0.01f)] private float startRadius = 0.8f;
    [SerializeField, Min(0.2f)] private float endRadius = 22f;
    [SerializeField, Range(0f, 3f)] private float startAlphaMultiplier = 1f;
    [SerializeField, Range(0f, 3f)] private float endAlphaMultiplier = 0f;

    private LineRenderer mainRing;
    private LineRenderer echoRing;
    private Color startColor;
    private float elapsed;
    private float baseWidth = 0.14f;
    private Transform followTarget;
    private Vector3 followOffset;

    public void Initialize(Vector3 center, Color color, float duration, float finalRadius, float width, int sortingOrder, Sprite spriteOverride = null)
    {
        Initialize(center, color, duration, finalRadius, width, sortingOrder, spriteOverride, null);
    }

    public void Initialize(Vector3 center, Color color, float duration, float finalRadius, float width, int sortingOrder, Sprite spriteOverride, Transform followTransform)
    {
        EnsureSharedResources();
        transform.position = new Vector3(center.x, center.y, 0f);
        startColor = color;
        lifetime = Mathf.Max(0.05f, duration);
        // Tactile radar ring: lightweight even at larger radius (no giant filled quad overdraw!).
        endRadius = Mathf.Clamp(finalRadius, 1.5f, GameSettingsService.IsLowEndGraphics ? 16f : 26f);
        baseWidth = Mathf.Clamp(width > 0.01f ? width * 1.6f : 0.14f, 0.08f, 0.36f);
        elapsed = 0f;
        followTarget = followTransform;
        followOffset = followTransform != null ? transform.position - followTransform.position : Vector3.zero;
        NebulaStealthZone.NotifyScanPulse(center, finalRadius);

        // Disable legacy SpriteRenderer if attached on a prefab
        SpriteRenderer legacySr = GetComponent<SpriteRenderer>();
        if (legacySr != null) legacySr.enabled = false;

        mainRing = CreateRing("SonarMainRing", sortingOrder + 1);
        if (!GameSettingsService.IsLowEndGraphics)
        {
            echoRing = CreateRing("SonarEchoRing", sortingOrder);
        }

        ApplyState(0f, 0f);
    }

    private LineRenderer CreateRing(string ringName, int sortingOrder)
    {
        GameObject child = new GameObject(ringName);
        child.transform.SetParent(transform, false);
        LineRenderer lr = child.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = Segments;
        lr.SetPositions(unitCircle);
        lr.sortingOrder = sortingOrder;
        lr.numCornerVertices = 2;
        lr.numCapVertices = 2;
        if (sharedRingMaterial != null) lr.sharedMaterial = sharedRingMaterial;
        return lr;
    }

    private void Update()
    {
        if (followTarget != null)
        {
            transform.position = new Vector3(followTarget.position.x + followOffset.x, followTarget.position.y + followOffset.y, 0f);
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        float eased = 1f - (1f - t) * (1f - t);
        ApplyState(eased, t);

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void ApplyState(float eased, float t)
    {
        float radius = Mathf.Lerp(startRadius, endRadius, eased);
        float alpha = Mathf.Clamp01(Mathf.Lerp(startColor.a * startAlphaMultiplier, startColor.a * endAlphaMultiplier, t * t));

        if (mainRing != null)
        {
            mainRing.transform.localScale = new Vector3(radius, radius, 1f);
            float w = Mathf.Lerp(baseWidth * 1.35f, baseWidth * 0.25f, t);
            mainRing.startWidth = w;
            mainRing.endWidth = w;
            Color c = new Color(startColor.r, startColor.g, startColor.b, alpha * 1.15f);
            mainRing.startColor = c;
            mainRing.endColor = c;
        }

        if (echoRing != null)
        {
            float echoT = Mathf.Clamp01(t * 1.18f - 0.14f);
            float echoEased = 1f - (1f - echoT) * (1f - echoT);
            float echoRad = Mathf.Lerp(startRadius * 0.85f, endRadius * 0.78f, echoEased);
            echoRing.transform.localScale = new Vector3(echoRad, echoRad, 1f);
            float ew = Mathf.Lerp(baseWidth * 0.75f, baseWidth * 0.12f, echoT);
            echoRing.startWidth = ew;
            echoRing.endWidth = ew;
            float ea = echoT <= 0.001f ? 0f : alpha * 0.45f;
            Color ec = new Color(startColor.r * 0.8f, startColor.g, startColor.b, ea);
            echoRing.startColor = ec;
            echoRing.endColor = ec;
        }
    }

    private static void EnsureSharedResources()
    {
        if (unitCircle == null)
        {
            unitCircle = new Vector3[Segments];
            for (int i = 0; i < Segments; i++)
            {
                float a = (Mathf.PI * 2f * i) / Segments;
                unitCircle[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            }
        }

        if (sharedRingMaterial == null)
        {
            Shader sh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                sharedRingMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                if (sh.name.Contains("AdditiveGlow2D")) sharedRingMaterial.SetFloat("_Intensity", 1.35f);
            }
        }
    }
}
