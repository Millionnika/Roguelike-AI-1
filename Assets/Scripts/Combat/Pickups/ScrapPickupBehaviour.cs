using System;
using SpaceFrontier.Player;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ScrapPickupBehaviour : MonoBehaviour
{
    [Header("Параметры Scrap pickup")]
    [Tooltip("Количество Scrap, которое получает игрок при подборе.")]
    [SerializeField, Min(1)] private int amount = 1;
    [Tooltip("Задержка перед включением притяжения к игроку.")]
    [SerializeField, Min(0f)] private float magnetDelay = 0.15f;
    [Tooltip("Радиус, в котором pickup начинает притягиваться к игроку.")]
    [SerializeField, Min(0f)] private float magnetRadius = 2.8f;
    [Tooltip("Скорость подлёта pickup к игроку после входа в радиус притяжения.")]
    [SerializeField, Min(0.1f)] private float magnetSpeed = 8f;

    private RunResources runResources;
    private Transform playerTransform;
    private Action<int, int> collectedCallback;
    private float magnetDelayTimer;
    private float activeMagnetRadius;
    private bool collected;
    private bool vacuumActive;
    private float spinSpeed;
    private SpriteRenderer glowRenderer;
    private static Sprite cachedGlowSprite;
    private static Material sharedGlowMaterial;

    public void Initialize(int scrapAmount, RunResources resources, Transform player, Action<int, int> onCollected = null, float pickupRangeBonus = 0f)
    {
        amount = Mathf.Max(1, scrapAmount);
        runResources = resources;
        playerTransform = player;
        collectedCallback = onCollected;
        magnetDelayTimer = Mathf.Max(0f, magnetDelay);
        activeMagnetRadius = Mathf.Max(0f, magnetRadius + Mathf.Max(0f, pickupRangeBonus));
        collected = false;
        ApplyScrapSpriteAndGlow();
    }

    private void Reset()
    {
        EnsurePhysicsSetup();
    }

    private void Awake()
    {
        EnsurePhysicsSetup();
        activeMagnetRadius = Mathf.Max(0f, magnetRadius);
        spinSpeed = UnityEngine.Random.Range(-55f, 55f);
        ApplyScrapSpriteAndGlow();
    }

    private static Sprite cachedFallbackShardSprite;

    private static Sprite GetFallbackShardSprite()
    {
        if (cachedFallbackShardSprite != null) return cachedFallbackShardSprite;
        const int sz = 24;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        // Angular jagged metallic scrap plate (never a flat yellow circle!)
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float nx = (x - 11.5f) / 10f;
            float ny = (y - 11.5f) / 10f;
            float bevel = Mathf.Abs(nx) * 0.85f + Mathf.Abs(ny) * 0.72f + Mathf.Sin(nx * 2.5f) * 0.14f;
            if (bevel <= 0.88f && !(nx > 0.2f && ny > 0.25f))
            {
                float shade = Mathf.Clamp01(0.55f + (ny - nx) * 0.35f);
                tex.SetPixel(x, y, new Color(0.56f * shade + 0.18f, 0.54f * shade + 0.16f, 0.48f * shade + 0.12f, 1f));
            }
            else if (bevel <= 0.98f && !(nx > 0.2f && ny > 0.25f))
            {
                tex.SetPixel(x, y, new Color(0.95f, 0.72f, 0.26f, 1f));
            }
            else
            {
                tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply(false, true);
        cachedFallbackShardSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedFallbackShardSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedFallbackShardSprite;
    }

    private void ApplyScrapSpriteAndGlow()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Sprite scrapSprite = ScrapVisualConfig.GetRandomScrapSprite();
        if (scrapSprite == null) scrapSprite = GetFallbackShardSprite();
        if (sr != null)
        {
            sr.sprite = scrapSprite;
            sr.color = Color.white;
            sr.sortingOrder = 10;
            // Scale cleanly to ~0.48 world units regardless of sub-sprite pixel dimensions
            float maxDim = Mathf.Max(scrapSprite.bounds.size.x, scrapSprite.bounds.size.y);
            if (maxDim > 0.01f)
            {
                float targetSize = 0.52f;
                transform.localScale = Vector3.one * (targetSize / maxDim);
            }
            transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
        }

        if (transform.Find("ScrapGlow") == null)
        {
            GameObject glowGo = new GameObject("ScrapGlow", typeof(SpriteRenderer));
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = Vector3.zero;
            float invScale = transform.localScale.x > 0.001f ? 1f / transform.localScale.x : 1f;
            glowGo.transform.localScale = Vector3.one * (1.25f * invScale);
            glowRenderer = glowGo.GetComponent<SpriteRenderer>();
            glowRenderer.sprite = GetGlowSprite();
            glowRenderer.sharedMaterial = GetGlowMaterial();
            glowRenderer.color = new Color(1f, 0.78f, 0.24f, 0.45f);
            glowRenderer.sortingOrder = 9;
        }
    }

    private static Material GetGlowMaterial()
    {
        if (sharedGlowMaterial == null)
            sharedGlowMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        return sharedGlowMaterial;
    }

    private static Sprite GetGlowSprite()
    {
        if (cachedGlowSprite != null) return cachedGlowSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - half) / half;
            float dy = (y - half) / half;
            float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
            float a = Mathf.Pow(1f - r, 2.2f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, true);
        cachedGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedGlowSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedGlowSprite;
    }

    public void ForceVacuumToPlayer(Transform target)
    {
        if (target != null) playerTransform = target;
        vacuumActive = true;
        magnetDelayTimer = 0f;
    }

    private void Update()
    {
        if (collected)
        {
            return;
        }

        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        if (glowRenderer != null)
        {
            float pulse = 0.34f + 0.16f * Mathf.Sin(Time.time * 4.5f);
            glowRenderer.color = new Color(1f, 0.80f, 0.28f, pulse);
        }

        if (magnetDelayTimer > 0f)
        {
            magnetDelayTimer = Mathf.Max(0f, magnetDelayTimer - Time.deltaTime);
            return;
        }

        if (playerTransform == null)
        {
            return;
        }

        Vector3 toPlayer = playerTransform.position - transform.position;
        float sqrDistance = toPlayer.sqrMagnitude;
        if (!vacuumActive && sqrDistance > activeMagnetRadius * activeMagnetRadius)
        {
            return;
        }

        if (vacuumActive) magnetSpeed = Mathf.Min(38f, magnetSpeed + 42f * Time.deltaTime);
        float step = Mathf.Max(0.1f, magnetSpeed) * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, step);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryCollect(collision != null ? collision.collider : null);
    }

    private void TryCollect(Collider2D other)
    {
        if (collected || other == null)
        {
            return;
        }

        TeamMember team = other.GetComponentInParent<TeamMember>();
        if (team == null || team.Faction != CombatFaction.Player)
        {
            return;
        }

        collected = true;
        PickupAudioFeedback.PlayScrapClink();
        int collectedAmount = Mathf.Max(1, amount);
        runResources?.AddScrap(collectedAmount);
        collectedCallback?.Invoke(collectedAmount, runResources != null ? runResources.Scrap : collectedAmount);
        Destroy(gameObject);
    }

    private void EnsurePhysicsSetup()
    {
        Collider2D collider = GetComponent<Collider2D>();
        if (collider == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.18f;
            collider = circle;
        }

        collider.isTrigger = true;

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody2D>();
        }

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.simulated = true;
    }
}
