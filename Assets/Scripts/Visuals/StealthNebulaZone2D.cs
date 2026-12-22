using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drifting volumetric stealth nebula cloud. Enemies inside are cloaked (nearly invisible)
/// until the player ship flies close enough to reveal them.
/// </summary>
[DisallowMultipleComponent]
public sealed class StealthNebulaZone2D : MonoBehaviour
{
    [SerializeField, Min(2f)] private float nebulaRadius = 11f;
    [SerializeField, Min(1f)] private float revealDistance = 9.5f;
    [SerializeField] private Color primaryGasColor = new Color(0.24f, 0.42f, 0.72f, 0.36f);
    [SerializeField] private Color secondaryGasColor = new Color(0.48f, 0.20f, 0.62f, 0.26f);
    [SerializeField] private float driftSpeed = 2.8f;

    private static Sprite cachedCloudSprite;
    private static Material sharedNebulaMaterial;
    private Transform layerA;
    private Transform layerB;
    private Transform playerTransform;
    private float scanTimer;
    private readonly Dictionary<EnemyShip, float> cloakAlpha = new Dictionary<EnemyShip, float>();

    public float Radius => nebulaRadius;

    public static StealthNebulaZone2D Spawn(Transform parent, Vector3 position, float radius = 11f)
    {
        GameObject go = new GameObject("StealthNebulaZone");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0.4f);
        StealthNebulaZone2D zone = go.AddComponent<StealthNebulaZone2D>();
        zone.nebulaRadius = radius;
        zone.revealDistance = radius * 0.85f;
        zone.BuildLayers();
        return zone;
    }

    private void Awake()
    {
        BuildLayers();
    }

    private void BuildLayers()
    {
        if (layerA != null) return;
        Sprite cloud = GetOrCreateCloudSprite();
        Material mat = GetSharedMaterial();

        layerA = CreateLayer("GasLayerA", cloud, mat, primaryGasColor, nebulaRadius * 2.1f, 3);
        layerB = CreateLayer("GasLayerB", cloud, mat, secondaryGasColor, nebulaRadius * 1.7f, 4);
        layerB.localRotation = Quaternion.Euler(0f, 0f, 42f);
    }

    private Transform CreateLayer(string name, Sprite spr, Material mat, Color col, float scale, int order)
    {
        GameObject g = new GameObject(name, typeof(SpriteRenderer));
        g.transform.SetParent(transform, false);
        g.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = g.GetComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.sharedMaterial = mat;
        sr.color = col;
        sr.sortingOrder = order;
        return g.transform;
    }

    private void Update()
    {
        if (layerA != null) layerA.Rotate(0f, 0f, driftSpeed * Time.deltaTime);
        if (layerB != null) layerB.Rotate(0f, 0f, -driftSpeed * 0.7f * Time.deltaTime);

        scanTimer -= Time.deltaTime;
        if (scanTimer > 0f) return;
        scanTimer = 0.15f;

        if (playerTransform == null)
        {
            SpaceCombatSceneController ctrl = FindAnyObjectByType<SpaceCombatSceneController>();
            var player = ctrl != null ? ctrl.GetPlayerShipForExternalSystems() : null;
            playerTransform = player != null ? player.Transform : null;
        }

        float playerDist = playerTransform != null ? Vector2.Distance(playerTransform.position, transform.position) : 999f;
        bool playerRevealsAll = playerDist <= revealDistance;

        TeamMember[] members = FindObjectsByType<TeamMember>();
        for (int i = 0; i < members.Length; i++)
        {
            TeamMember member = members[i];
            if (member == null || member.Faction != CombatFaction.Enemy) continue;
            float d = Vector2.Distance(member.transform.position, transform.position);
            bool inside = d <= nebulaRadius;
            float targetAlpha = (!inside || playerRevealsAll) ? 1f : 0.08f;

            SpriteRenderer[] renderers = member.GetComponentsInChildren<SpriteRenderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                SpriteRenderer sr = renderers[r];
                if (sr == null) continue;
                Color c = sr.color;
                c.a = Mathf.MoveTowards(c.a, targetAlpha, 0.35f);
                sr.color = c;
            }
        }
    }

    private static Material GetSharedMaterial()
    {
        if (sharedNebulaMaterial == null)
        {
            sharedNebulaMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        }
        return sharedNebulaMaterial;
    }

    private static Sprite GetOrCreateCloudSprite()
    {
        if (cachedCloudSprite != null) return cachedCloudSprite;
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float radial = Mathf.Clamp01(1f - r);
                float n1 = Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.4f);
                float n2 = Mathf.PerlinNoise(x * 0.13f + 11.2f, y * 0.13f + 2.8f);
                float cloud = Mathf.Clamp01((n1 * 0.65f + n2 * 0.35f) * 1.15f);
                float a = Mathf.Pow(radial, 1.85f) * cloud;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        cachedCloudSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedCloudSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedCloudSprite;
    }
}
