using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Лёгкий пул мировых всплывающих цифр урона/хила/критов (без спама аллокациями в бою).
/// </summary>
public sealed class FloatingTextService : MonoBehaviour
{
    private static FloatingTextService instance;

    private struct ActiveEntry
    {
        public TextMeshPro Text;
        public Vector3 Velocity;
        public float Timer;
        public float Duration;
        public Color BaseColor;
    }

    private readonly Queue<TextMeshPro> pool = new Queue<TextMeshPro>();
    private readonly List<ActiveEntry> active = new List<ActiveEntry>();
    private Material sharedOutlineMaterial;
    private const int MaxActiveTexts = 45;

    public static void Spawn(Vector3 worldPos, string label, Color color, float scale = 1f)
    {
        if (string.IsNullOrEmpty(label)) return;
        EnsureInstance();
        if (instance == null) return;
        instance.SpawnInternal(worldPos, label, color, scale);
    }

    private static void EnsureInstance()
    {
        if (instance != null) return;
        GameObject go = new GameObject("FloatingTextService");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FloatingTextService>();
    }

    private int spawnCounter;

    private void SpawnInternal(Vector3 worldPos, string label, Color color, float scale)
    {
        if (active.Count >= MaxActiveTexts)
        {
            RecycleAt(0);
        }

        spawnCounter++;
        // Spread simultaneous hit numbers radially in a clean fan so multi-hits stay distinct & readable!
        float fanAngle = (spawnCounter * 2.39996f) % (Mathf.PI * 2f); // golden-angle distribution
        bool isHuge = scale >= 2.2f;
        float spreadRad = isHuge ? Random.Range(0.25f, 0.55f) : Random.Range(0.45f, 1.15f);
        Vector3 offset = new Vector3(Mathf.Cos(fanAngle) * spreadRad, Mathf.Sin(fanAngle) * spreadRad * 0.65f + (isHuge ? 0.55f : 0.25f), 0f);

        TextMeshPro tmp = pool.Count > 0 ? pool.Dequeue() : CreateNewText();
        tmp.gameObject.SetActive(true);
        tmp.transform.position = worldPos + offset;
        tmp.transform.localScale = Vector3.one * Mathf.Clamp(scale, 0.65f, 3.6f);
        tmp.text = label;
        tmp.color = color;
        MeshRenderer mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = isHuge ? 60 : 40;

        active.Add(new ActiveEntry
        {
            Text = tmp,
            Velocity = new Vector3(Mathf.Cos(fanAngle) * (isHuge ? 0.35f : 0.95f), isHuge ? 2.4f : Random.Range(1.5f, 2.3f), 0f),
            Timer = 0f,
            Duration = isHuge ? 0.92f : 0.68f,
            BaseColor = color
        });
    }

    private TextMeshPro CreateNewText()
    {
        GameObject go = new GameObject("DmgNumber", typeof(TextMeshPro));
        go.transform.SetParent(transform, false);
        TextMeshPro tmp = go.GetComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 3.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        if (sharedOutlineMaterial == null && tmp.fontSharedMaterial != null)
        {
            sharedOutlineMaterial = new Material(tmp.fontSharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
            sharedOutlineMaterial.EnableKeyword("OUTLINE_ON");
            sharedOutlineMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.24f);
            sharedOutlineMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.02f, 0.03f, 0.06f, 0.98f));
        }
        if (sharedOutlineMaterial != null)
        {
            tmp.fontSharedMaterial = sharedOutlineMaterial;
        }
        MeshRenderer mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 40;
        return tmp;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            ActiveEntry e = active[i];
            if (e.Text == null) { active.RemoveAt(i); continue; }
            e.Timer += dt;
            float t = Mathf.Clamp01(e.Timer / e.Duration);
            e.Text.transform.position += e.Velocity * (dt * (1f - t * 0.5f));
            Color c = e.BaseColor;
            c.a = t < 0.5f ? 1f : 1f - ((t - 0.5f) / 0.5f);
            e.Text.color = c;
            if (t >= 1f)
            {
                RecycleAt(i);
            }
            else
            {
                active[i] = e;
            }
        }
    }

    private void RecycleAt(int index)
    {
        ActiveEntry e = active[index];
        active.RemoveAt(index);
        if (e.Text != null)
        {
            e.Text.gameObject.SetActive(false);
            pool.Enqueue(e.Text);
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (sharedOutlineMaterial != null)
        {
            Destroy(sharedOutlineMaterial);
            sharedOutlineMaterial = null;
        }
    }
}
