using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

public sealed class BackgroundController : MonoBehaviour
{
    [Header("Фон и параллакс")]
    [Tooltip("Слои бесконечного фона. Если список пустой, компонент использует старые настройки из SpaceCombatSceneController или создаст простой runtime-fallback из звезд и туманности.")]
    [SerializeField] private List<BackgroundLayerConfig> backgroundLayers = new List<BackgroundLayerConfig>();

    [Header("Космические объекты")]
    [SerializeField] private List<Sprite> distantPlanetSprites = new List<Sprite>();
    [SerializeField] private List<Sprite> midgroundWreckSprites = new List<Sprite>();
    [SerializeField] private List<Sprite> foregroundAsteroidSprites = new List<Sprite>();

    private readonly List<BackgroundLayerConfig> effectiveLayers = new List<BackgroundLayerConfig>();
    private Transform starRoot;
    private Transform playerTransform;
    private IPoolService poolService;
    private IBackgroundParallaxService backgroundParallaxService;
    private Sprite fallbackCircleSprite;
    private GameObject runtimeStarLayerPrefab;
    private GameObject runtimeNebulaLayerPrefab;
    private GameObject runtimeAsteroidLayerPrefab;
    private bool warnedMissingLayers;
    private Transform spaceObjectsRoot;
    private Transform eveAtmosphereTransform;
    private readonly List<SpaceObjectState> spaceObjects = new List<SpaceObjectState>();
    private Vector3 lastSpacePlayerPosition;
    private bool hasLastSpacePlayerPosition;
    private readonly List<SpriteRenderer> speedLineRenderers = new List<SpriteRenderer>();
    private readonly List<Vector3> speedLineOffsets = new List<Vector3>();
    private Transform speedLinesRoot;
    private Vector3 lastPlayerPos;
    private bool hasLastPlayerPos;

    private const float FixedWrapHalfWidth = 110f;
    private const float FixedWrapHalfHeight = 76f;

    private sealed class SpaceObjectState
    {
        public Transform Transform;
        public float ParallaxFactor;
        public Vector2 DriftVelocity;
        public float RotationSpeed;
        public float WrapMargin;
    }

    internal void Initialize(
        Transform worldRoot,
        PlayerShip player,
        IPoolService newPoolService,
        IBackgroundParallaxService newBackgroundParallaxService,
        Sprite newFallbackCircleSprite,
        IReadOnlyList<BackgroundLayerConfig> fallbackLayers)
    {
        poolService = newPoolService;
        backgroundParallaxService = newBackgroundParallaxService;
        fallbackCircleSprite = newFallbackCircleSprite;
        SetPlayer(player);

        if (worldRoot == null)
        {
            Debug.LogWarning("BackgroundController: корневой объект мира не назначен, фон не будет создан.", this);
            return;
        }

        if (starRoot == null)
        {
            starRoot = new GameObject("Stars").transform;
            starRoot.SetParent(worldRoot, false);
        }
        else if (starRoot.parent != worldRoot)
        {
            starRoot.SetParent(worldRoot, false);
        }

        BuildStarfield(fallbackLayers);
        EnsureSpaceAtmosphereBackdrop(worldRoot);
        BuildSpaceObjects(worldRoot);
        EnsureFlightSpeedLines(worldRoot);
    }

    private void Update()
    {
        UpdateSpaceObjects(Time.deltaTime);

        if (eveAtmosphereTransform != null)
        {
            Camera atmoCam = Camera.main;
            Vector3 anchor = atmoCam != null ? atmoCam.transform.position : (playerTransform != null ? playerTransform.position : Vector3.zero);
            eveAtmosphereTransform.position = new Vector3(anchor.x, anchor.y, 0f);
            float camSize = (atmoCam != null && atmoCam.orthographic) ? atmoCam.orthographicSize : 14f;
            float zoomScale = Mathf.Clamp(camSize / 14f, 0.55f, 2.8f);
            eveAtmosphereTransform.localScale = Vector3.one * zoomScale;
        }

        if (playerTransform == null || speedLineRenderers.Count == 0)
        {
            return;
        }

        Vector3 currentPos = playerTransform.position;
        if (!hasLastPlayerPos)
        {
            lastPlayerPos = currentPos;
            hasLastPlayerPos = true;
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0.0001f)
        {
            return;
        }

        Vector3 delta = currentPos - lastPlayerPos;
        lastPlayerPos = currentPos;
        float speed = delta.magnitude / dt;

        speedLinesRoot.position = currentPos;
        bool active = speed > 11.5f;
        if (!active)
        {
            for (int i = 0; i < speedLineRenderers.Count; i++)
            {
                if (speedLineRenderers[i] != null) speedLineRenderers[i].enabled = false;
            }
            return;
        }

        Vector3 moveDir = delta.normalized;
        float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
        float intensity = Mathf.Clamp01((speed - 11.5f) / 14f);
        float streakSpeed = Mathf.Lerp(22f, 65f, intensity);
        float streakLength = Mathf.Lerp(1.1f, 3.8f, intensity);
        Camera cam = Camera.main;
        float halfHeight = cam != null && cam.orthographic ? cam.orthographicSize : 18f;
        float halfWidth = halfHeight * (cam != null ? cam.aspect : 16f / 9f);

        for (int i = 0; i < speedLineRenderers.Count; i++)
        {
            SpriteRenderer sr = speedLineRenderers[i];
            if (sr == null) continue;
            sr.enabled = true;

            // Keep offsets normalized so the streak field expands with the camera viewport.
            Vector3 offset = Vector3.Scale(speedLineOffsets[i], new Vector3(halfWidth, halfHeight, 1f));
            offset -= moveDir * (streakSpeed * dt);
            // Wrap at the current viewport edges, with a small margin for line length.
            float wrapHalfWidth = halfWidth + streakLength;
            float wrapHalfHeight = halfHeight + streakLength;
            if (offset.x > wrapHalfWidth) offset.x -= wrapHalfWidth * 2f;
            else if (offset.x < -wrapHalfWidth) offset.x += wrapHalfWidth * 2f;
            if (offset.y > wrapHalfHeight) offset.y -= wrapHalfHeight * 2f;
            else if (offset.y < -wrapHalfHeight) offset.y += wrapHalfHeight * 2f;

            speedLineOffsets[i] = new Vector3(offset.x / halfWidth, offset.y / halfHeight, 0f);
            sr.transform.localPosition = offset;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            sr.transform.localScale = new Vector3(streakLength, 0.045f, 1f);
            Color c = sr.color;
            c.a = Mathf.Lerp(0.18f, 0.72f, intensity);
            sr.color = c;
        }
    }

    private void EnsureFlightSpeedLines(Transform worldRoot)
    {
        if (speedLinesRoot != null || worldRoot == null)
        {
            return;
        }

        GameObject rootGo = new GameObject("FlightSpeedLinesVFX");
        rootGo.transform.SetParent(worldRoot, false);
        speedLinesRoot = rootGo.transform;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        Sprite lineSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        for (int i = 0; i < 42; i++)
        {
            GameObject lineGo = new GameObject("Streak_" + i);
            lineGo.transform.SetParent(speedLinesRoot, false);
            Vector3 normalizedOffset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            lineGo.transform.localPosition = normalizedOffset;

            SpriteRenderer sr = lineGo.AddComponent<SpriteRenderer>();
            sr.sprite = lineSprite;
            sr.color = (i % 3 == 0) ? new Color(0.55f, 0.9f, 1f, 0f) : new Color(0.9f, 0.96f, 1f, 0f);
            sr.sortingOrder = -4;
            sr.enabled = false;

            speedLineRenderers.Add(sr);
            speedLineOffsets.Add(normalizedOffset);
        }
    }

    public void SetPlayer(PlayerShip player)
    {
        playerTransform = player != null ? player.Transform : null;
    }

    public void ConfigureSpaceObjectSprites(Sprite[] planets, Sprite[] wrecks, Sprite[] asteroids)
    {
        ReplaceSprites(distantPlanetSprites, planets);
        ReplaceSprites(midgroundWreckSprites, wrecks);
        ReplaceSprites(foregroundAsteroidSprites, asteroids);
    }

    private static void ReplaceSprites(List<Sprite> target, Sprite[] source)
    {
        target.Clear();
        if (source == null) return;
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] != null) target.Add(source[i]);
        }
    }

    private void BuildSpaceObjects(Transform worldRoot)
    {
        if (worldRoot == null) return;

        if (spaceObjectsRoot == null)
        {
            spaceObjectsRoot = new GameObject("LayeredSpaceObjects").transform;
        }
        spaceObjectsRoot.SetParent(worldRoot, false);
        for (int i = spaceObjectsRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(spaceObjectsRoot.GetChild(i).gameObject);
        }
        spaceObjects.Clear();
        hasLastSpacePlayerPosition = false;

        if (distantPlanetSprites.Count == 0 && midgroundWreckSprites.Count == 0 && foregroundAsteroidSprites.Count == 0)
        {
            return;
        }

        System.Random random = new System.Random(unchecked(GetInstanceID() * 397 ^ (int)(Time.realtimeSinceStartup * 1000f)));
        List<Sprite> largePlanets = FilterSpritesByMinSize(distantPlanetSprites, 56f);
        if (largePlanets.Count == 0) largePlanets = distantPlanetSprites;

        SpawnSpaceObjectGroup(largePlanets, 4, 14.0f, 23.0f, 0.78f, -55, 0.012f, false, random, VolumetricSpritePreset.Planet);
        SpawnSpaceObjectGroup(midgroundWreckSprites, 7, 1.35f, 2.3f, 0.64f, -26, 0.11f, false, random, VolumetricSpritePreset.Asteroid);
        SpawnSpaceObjectGroup(foregroundAsteroidSprites, 14, 0.40f, 0.85f, 0.82f, -6, 0.30f, true, random, VolumetricSpritePreset.Asteroid);
    }

    private static List<Sprite> FilterSpritesByMinSize(List<Sprite> source, float minPixels)
    {
        List<Sprite> filtered = new List<Sprite>();
        if (source == null) return filtered;
        for (int i = 0; i < source.Count; i++)
        {
            Sprite s = source[i];
            if (s != null && (s.rect.width >= minPixels || s.rect.height >= minPixels))
            {
                filtered.Add(s);
            }
        }
        return filtered;
    }

    private void EnsureSpaceAtmosphereBackdrop(Transform worldRoot)
    {
        if (worldRoot == null) return;
        Transform existingAtmo = worldRoot.Find("EveSpaceAtmosphere");
        if (existingAtmo != null)
        {
            eveAtmosphereTransform = existingAtmo;
            return;
        }

        GameObject atmoGo = new GameObject("EveSpaceAtmosphere");
        atmoGo.transform.SetParent(worldRoot, false);
        atmoGo.transform.localPosition = Vector3.zero;
        eveAtmosphereTransform = atmoGo.transform;

        Sprite radial = CreateSoftRadialGlowSprite();
        // Scale-invariant cosmic starlight and uniform nebula atmosphere
        CreateAtmospherePatch(atmoGo.transform, "DistantStarGlow", radial, new Vector3(22f, 14f, 0f), 72f, new Color(1.0f, 0.80f, 0.50f, 0.22f), -68);
        CreateAtmospherePatch(atmoGo.transform, "DistantStarCore", radial, new Vector3(25f, 17f, 0f), 18f, new Color(1.0f, 0.94f, 0.82f, 0.38f), -67);
        CreateAtmospherePatch(atmoGo.transform, "DeepNebulaFill", radial, new Vector3(-18f, -10f, 0f), 88f, new Color(0.14f, 0.44f, 0.76f, 0.24f), -69);
        CreateAtmospherePatch(atmoGo.transform, "MidNebulaVeil", radial, Vector3.zero, 96f, new Color(0.18f, 0.28f, 0.54f, 0.22f), -70);
        CreateAtmospherePatch(atmoGo.transform, "AmbientCosmicHaze", radial, Vector3.zero, 110f, new Color(0.12f, 0.26f, 0.46f, 0.22f), -71);
    }

    private static void CreateAtmospherePatch(Transform parent, string name, Sprite sprite, Vector3 localPos, float scale, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
    }

    private static Sprite softRadialGlowSprite;
    private static Sprite CreateSoftRadialGlowSprite()
    {
        if (softRadialGlowSprite != null) return softRadialGlowSprite;
        const int sz = 128;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2((sz - 1) * 0.5f, (sz - 1) * 0.5f);
        float maxR = sz * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), c) / maxR);
                float a = Mathf.Pow(1f - d, 2.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        softRadialGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return softRadialGlowSprite;
    }

    private void SpawnSpaceObjectGroup(
        List<Sprite> sprites,
        int count,
        float minScale,
        float maxScale,
        float alpha,
        int sortingOrder,
        float parallax,
        bool drifting,
        System.Random random,
        VolumetricSpritePreset volumetricPreset)
    {
        if (sprites == null || sprites.Count == 0) return;

        Vector2 center = playerTransform != null ? playerTransform.position : Vector2.zero;
        float margin = Mathf.Clamp(maxScale * 1.15f, 3f, 26f);

        for (int i = 0; i < count; i++)
        {
            Sprite sprite = sprites[random.Next(0, sprites.Count)];
            if (sprite == null) continue;

            GameObject item = new GameObject("SpaceObject_" + (spaceObjects.Count + 1));
            item.transform.SetParent(spaceObjectsRoot, false);
            Vector2 offset = new Vector2(
                RandomRange(random, -FixedWrapHalfWidth, FixedWrapHalfWidth),
                RandomRange(random, -FixedWrapHalfHeight, FixedWrapHalfHeight));
            item.transform.position = center + offset;
            float scale = RandomRange(random, minScale, maxScale);
            item.transform.localScale = Vector3.one * scale;
            item.transform.rotation = Quaternion.Euler(0f, 0f, RandomRange(random, -180f, 180f));

            SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.95f, 0.97f, 1f, alpha);
            renderer.sortingOrder = sortingOrder;
            SpaceVolumetricMaterialUtility.ApplyToRenderer(renderer, volumetricPreset);

            if (volumetricPreset == VolumetricSpritePreset.Planet)
            {
                GameObject haloGo = new GameObject("PlanetAtmosphereGlow");
                haloGo.transform.SetParent(item.transform, false);
                haloGo.transform.localScale = Vector3.one * 1.24f;
                SpriteRenderer haloSr = haloGo.AddComponent<SpriteRenderer>();
                haloSr.sprite = CreateSoftRadialGlowSprite();
                haloSr.color = new Color(0.26f, 0.52f, 0.88f, 0.24f);
                haloSr.sortingOrder = sortingOrder - 1;
            }

            Vector2 driftVelocity = Vector2.zero;
            float rotationSpeed = 0f;
            if (drifting)
            {
                float angle = RandomRange(random, 0f, Mathf.PI * 2f);
                float speed = RandomRange(random, 0.10f, 0.34f);
                driftVelocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                rotationSpeed = RandomRange(random, -9f, 9f);
            }

            spaceObjects.Add(new SpaceObjectState
            {
                Transform = item.transform,
                ParallaxFactor = parallax,
                DriftVelocity = driftVelocity,
                RotationSpeed = rotationSpeed,
                WrapMargin = margin
            });
        }
    }

    private void UpdateSpaceObjects(float deltaTime)
    {
        if (playerTransform == null || spaceObjects.Count == 0) return;

        Vector3 playerPosition = playerTransform.position;
        if (!hasLastSpacePlayerPosition)
        {
            lastSpacePlayerPosition = playerPosition;
            hasLastSpacePlayerPosition = true;
            return;
        }

        Vector2 playerDelta = playerPosition - lastSpacePlayerPosition;
        lastSpacePlayerPosition = playerPosition;

        float dt = Mathf.Max(0f, deltaTime);
        for (int i = 0; i < spaceObjects.Count; i++)
        {
            SpaceObjectState item = spaceObjects[i];
            if (item == null || item.Transform == null) continue;

            Vector3 position = item.Transform.position;
            position += (Vector3)(playerDelta * item.ParallaxFactor + item.DriftVelocity * dt);
            if (item.WrapMargin < 5000f)
            {
                Vector2 relative = position - playerPosition;
                float wrapX = FixedWrapHalfWidth + item.WrapMargin;
                float wrapY = FixedWrapHalfHeight + item.WrapMargin;
                if (relative.x > wrapX) relative.x -= wrapX * 2f;
                else if (relative.x < -wrapX) relative.x += wrapX * 2f;
                if (relative.y > wrapY) relative.y -= wrapY * 2f;
                else if (relative.y < -wrapY) relative.y += wrapY * 2f;
                position = new Vector3(playerPosition.x + relative.x, playerPosition.y + relative.y, position.z);
            }
            item.Transform.position = position;
            if (item.RotationSpeed != 0f)
            {
                item.Transform.Rotate(0f, 0f, item.RotationSpeed * dt, Space.Self);
            }
        }
    }

    private static float RandomRange(System.Random random, float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }

    public void Tick()
    {
        if (playerTransform == null || backgroundParallaxService == null)
        {
            return;
        }

        backgroundParallaxService.Update(playerTransform.position);
    }

public void Cleanup()
    {
        backgroundParallaxService?.Dispose();

        // Runtime fallback prefabs are pool keys. Keep them alive so the pool never
        // tries to reparent a clone whose source prefab was already destroyed.
        if (runtimeStarLayerPrefab != null) runtimeStarLayerPrefab.SetActive(false);
        if (runtimeNebulaLayerPrefab != null) runtimeNebulaLayerPrefab.SetActive(false);
        if (runtimeAsteroidLayerPrefab != null) runtimeAsteroidLayerPrefab.SetActive(false);
    }

    private void BuildStarfield(IReadOnlyList<BackgroundLayerConfig> fallbackLayers)
    {
        EnsureBackgroundLayers(fallbackLayers);

        if (backgroundParallaxService == null)
        {
            Debug.LogWarning("BackgroundController: сервис параллакса не назначен, фон не будет обновляться.", this);
            return;
        }

        backgroundParallaxService.Dispose();
        backgroundParallaxService.Initialize(starRoot, effectiveLayers, poolService);
    }

    private void EnsureBackgroundLayers(IReadOnlyList<BackgroundLayerConfig> fallbackLayers)
    {
        effectiveLayers.Clear();

        if (backgroundLayers != null && backgroundLayers.Count > 0)
        {
            for (int i = 0; i < backgroundLayers.Count; i++)
            {
                BackgroundLayerConfig layer = backgroundLayers[i];
                if (layer != null && layer.prefab != null)
                {
                    effectiveLayers.Add(layer);
                }
            }

            if (effectiveLayers.Count > 0)
            {
                return;
            }
        }

        if (fallbackLayers != null && fallbackLayers.Count > 0)
        {
            for (int i = 0; i < fallbackLayers.Count; i++)
            {
                if (fallbackLayers[i] != null && fallbackLayers[i].prefab != null)
                {
                    effectiveLayers.Add(fallbackLayers[i]);
                }
            }

            if (effectiveLayers.Count > 0)
            {
                return;
            }
        }

        if (fallbackCircleSprite == null)
        {
            if (!warnedMissingLayers)
            {
                Debug.LogWarning("BackgroundController: слои фона не настроены, а fallback-спрайт не передан. Назначьте слой фона в инспекторе.", this);
                warnedMissingLayers = true;
            }
            return;
        }

        effectiveLayers.Add(new BackgroundLayerConfig
        {
            prefab = GetRuntimeNebulaLayerPrefab(),
            parallaxFactor = 0.08f,
            tileSize = 48f,
            gridRadius = 2
        });
        effectiveLayers.Add(new BackgroundLayerConfig
        {
            prefab = GetRuntimeStarLayerPrefab(),
            parallaxFactor = 0.18f,
            tileSize = 36f,
            gridRadius = 2
        });
        if (foregroundAsteroidSprites.Count == 0)
        {
            effectiveLayers.Add(new BackgroundLayerConfig
            {
                prefab = GetRuntimeAsteroidLayerPrefab(),
                parallaxFactor = 0.32f,
                tileSize = 44f,
                gridRadius = 2
            });
        }
    }

    private GameObject GetRuntimeStarLayerPrefab()
    {
        if (runtimeStarLayerPrefab != null)
        {
            return runtimeStarLayerPrefab;
        }

        runtimeStarLayerPrefab = new GameObject("RuntimeStarLayerPrefab");
        runtimeStarLayerPrefab.SetActive(false);
        runtimeStarLayerPrefab.hideFlags = HideFlags.DontSave;

        CreateLayerSprite(runtimeStarLayerPrefab.transform, "StarA", new Vector3(-9f, 7f, 0f), 0.08f, new Color(0.75f, 0.88f, 1f, 0.85f), -20);
        CreateLayerSprite(runtimeStarLayerPrefab.transform, "StarB", new Vector3(12f, 5f, 0f), 0.06f, new Color(0.95f, 0.95f, 1f, 0.8f), -20);
        CreateLayerSprite(runtimeStarLayerPrefab.transform, "StarC", new Vector3(-4f, -11f, 0f), 0.07f, new Color(0.7f, 0.82f, 1f, 0.82f), -20);
        CreateLayerSprite(runtimeStarLayerPrefab.transform, "StarD", new Vector3(8f, -6f, 0f), 0.05f, new Color(1f, 0.98f, 0.86f, 0.7f), -20);
        CreateLayerSprite(runtimeStarLayerPrefab.transform, "StarE", new Vector3(-15f, -2f, 0f), 0.04f, new Color(0.8f, 0.9f, 1f, 0.62f), -20);

        return runtimeStarLayerPrefab;
    }

    private GameObject GetRuntimeNebulaLayerPrefab()
    {
        if (runtimeNebulaLayerPrefab != null)
        {
            return runtimeNebulaLayerPrefab;
        }

        runtimeNebulaLayerPrefab = new GameObject("RuntimeNebulaLayerPrefab");
        runtimeNebulaLayerPrefab.SetActive(false);
        runtimeNebulaLayerPrefab.hideFlags = HideFlags.DontSave;

        // Бесшовные мягкие космические туманности (без квадратных тайлов и швов)
        Sprite softNebula = GetSoftNebulaSprite();
        CreateLayerSprite(runtimeNebulaLayerPrefab.transform, "NebulaCoreA", new Vector3(-6f, 4f, 0f), 14f, new Color(0.08f, 0.28f, 0.48f, 0.14f), -32, softNebula);
        CreateLayerSprite(runtimeNebulaLayerPrefab.transform, "NebulaCoreB", new Vector3(9f, -5f, 0f), 16f, new Color(0.18f, 0.10f, 0.36f, 0.13f), -31, softNebula);
        CreateLayerSprite(runtimeNebulaLayerPrefab.transform, "NebulaAccentC", new Vector3(2f, 9f, 0f), 11f, new Color(0.06f, 0.36f, 0.42f, 0.11f), -30, softNebula);
        CreateLayerSprite(runtimeNebulaLayerPrefab.transform, "NebulaDustD", new Vector3(-11f, -8f, 0f), 12f, new Color(0.14f, 0.20f, 0.42f, 0.12f), -30, softNebula);
        return runtimeNebulaLayerPrefab;
    }

    private GameObject GetRuntimeAsteroidLayerPrefab()
    {
        if (runtimeAsteroidLayerPrefab != null)
        {
            return runtimeAsteroidLayerPrefab;
        }

        runtimeAsteroidLayerPrefab = new GameObject("RuntimeAsteroidLayerPrefab");
        runtimeAsteroidLayerPrefab.SetActive(false);
        runtimeAsteroidLayerPrefab.hideFlags = HideFlags.DontSave;

        CreateLayerSprite(runtimeAsteroidLayerPrefab.transform, "AsteroidA", new Vector3(-11f, 8f, 0f), 0.42f, new Color(0.38f, 0.42f, 0.48f, 0.42f), -12);
        CreateLayerSprite(runtimeAsteroidLayerPrefab.transform, "AsteroidB", new Vector3(10f, -5f, 0f), 0.3f, new Color(0.42f, 0.44f, 0.5f, 0.35f), -12);
        CreateLayerSprite(runtimeAsteroidLayerPrefab.transform, "AsteroidC", new Vector3(2f, 12f, 0f), 0.24f, new Color(0.34f, 0.39f, 0.44f, 0.3f), -12);

        return runtimeAsteroidLayerPrefab;
    }

    private void CreateLayerSprite(Transform parent, string objectName, Vector3 localPosition, float uniformScale, Color color, int sortingOrder, Sprite overrideSprite = null)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = overrideSprite != null ? overrideSprite : fallbackCircleSprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
    }

    private static Sprite softNebulaSprite;
    private static Sprite GetSoftNebulaSprite()
    {
        if (softNebulaSprite != null) return softNebulaSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float maxR = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / maxR;
                float a = d >= 1f ? 0f : Mathf.Exp(-d * d * 4.5f) * (1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        softNebulaSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        return softNebulaSprite;
    }
}
