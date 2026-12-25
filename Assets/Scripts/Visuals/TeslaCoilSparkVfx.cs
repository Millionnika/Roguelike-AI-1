using UnityEngine;

/// <summary>
/// Crackling miniature electric arcs dancing along Tesla / Chain Lightning weapon coils.
/// Uses additive LineRenderers so the bolts visibly buzz around the barrels instead of tiny glints.
/// </summary>
[DisallowMultipleComponent]
public sealed class TeslaCoilSparkVfx : MonoBehaviour
{
    [SerializeField] private Color arcColor = new Color(0.26f, 0.94f, 1f, 1f);
    [SerializeField] private int arcCount = 3;
    [SerializeField] private float spreadX = 0.24f;
    [SerializeField] private float spreadY = 0.52f;

    private LineRenderer[] arcs;
    private float[] timers;
    private float[] durations;
    private Vector3[] arcStarts;
    private Vector3[] arcEnds;
    private static Material cachedAdditiveMat;

    private void Awake()
    {
        Build();
    }

    private void Build()
    {
        if (arcs != null) return;
        Material mat = GetAdditiveMaterial();
        arcs = new LineRenderer[arcCount];
        timers = new float[arcCount];
        durations = new float[arcCount];
        arcStarts = new Vector3[arcCount];
        arcEnds = new Vector3[arcCount];

        for (int i = 0; i < arcCount; i++)
        {
            GameObject go = new GameObject($"TeslaMiniArc_{i}", typeof(LineRenderer));
            go.transform.SetParent(transform, false);
            LineRenderer lr = go.GetComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 5;
            lr.startWidth = 0.065f;
            lr.endWidth = 0.035f;
            lr.sortingOrder = 14;
            if (mat != null) lr.sharedMaterial = mat;
            lr.startColor = Color.clear;
            lr.endColor = Color.clear;
            arcs[i] = lr;
            timers[i] = Random.Range(0f, 0.25f);
            durations[i] = 0.14f;
        }
    }

    private void Update()
    {
        if (arcs == null) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < arcs.Length; i++)
        {
            LineRenderer lr = arcs[i];
            if (lr == null) continue;
            timers[i] -= dt;
            if (timers[i] <= 0f)
            {
                durations[i] = Random.Range(0.08f, 0.18f);
                timers[i] = durations[i] + Random.Range(0.04f, 0.22f);

                // Arc jumps across/along the twin coil barrels
                float sx = Random.Range(-spreadX, spreadX);
                float sy = Random.Range(-spreadY, spreadY * 0.4f);
                float ex = Random.Range(-spreadX, spreadX);
                float ey = sy + Random.Range(0.28f, spreadY * 0.9f);
                arcStarts[i] = new Vector3(sx, sy, 0f);
                arcEnds[i] = new Vector3(ex, ey, 0f);

                for (int s = 0; s < lr.positionCount; s++)
                {
                    float t = s / (float)(lr.positionCount - 1);
                    Vector3 pt = Vector3.Lerp(arcStarts[i], arcEnds[i], t);
                    if (s > 0 && s < lr.positionCount - 1)
                    {
                        pt.x += Random.Range(-0.14f, 0.14f);
                        pt.y += Random.Range(-0.08f, 0.08f);
                    }
                    lr.SetPosition(s, pt);
                }
            }

            float life = timers[i] / Mathf.Max(0.01f, durations[i]);
            float a = life > 0f && life <= 1f ? Mathf.Sin(life * Mathf.PI) : 0f;
            Color cCore = new Color(0.75f, 0.98f, 1f, a * 0.95f);
            Color cEdge = new Color(arcColor.r, arcColor.g, arcColor.b, a * 0.85f);
            lr.startColor = cCore;
            lr.endColor = cEdge;
        }
    }

    private static Material GetAdditiveMaterial()
    {
        if (cachedAdditiveMat == null)
        {
            Shader sh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                cachedAdditiveMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                if (cachedAdditiveMat.HasProperty("_Intensity"))
                {
                    cachedAdditiveMat.SetFloat("_Intensity", 1.55f);
                }
            }
        }
        return cachedAdditiveMat;
    }
}
