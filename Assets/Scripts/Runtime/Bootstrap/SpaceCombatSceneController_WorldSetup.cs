using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class SpaceCombatSceneController
{
    private void BuildWorld()
    {
        GameObject existingSceneWorld = GameObject.Find("SpaceWorld");
        if (existingSceneWorld != null)
        {
            Transform existingGate = existingSceneWorld.transform.Find("WarpGate");
            if (existingGate != null)
            {
                existingGate.gameObject.SetActive(false);
            }
        }

        worldRoot = new GameObject("SpaceWorld").transform;
        baseRoot = new GameObject("Bases").transform;
        baseRoot.SetParent(worldRoot, false);
        enemyRoot = new GameObject("Enemies").transform;
        enemyRoot.SetParent(worldRoot, false);
        projectileRoot = new GameObject("Projectiles").transform;
        projectileRoot.SetParent(worldRoot, false);

        BuildGate();
        EnsureSpacePostProcessing();
        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
    }

    private void EnsureSpacePostProcessing()
    {
        Camera cam = mainCamera != null ? mainCamera : Camera.main;
        if (cam != null)
        {
            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = true;
            }
        }

        if (worldRoot == null || worldRoot.Find("SpacePostProcessingVolume") != null)
        {
            return;
        }

        GameObject volGo = new GameObject("SpacePostProcessingVolume");
        volGo.transform.SetParent(worldRoot, false);
        Volume vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.hideFlags = HideFlags.HideAndDontSave;

        Tonemapping tone = profile.Add<Tonemapping>(true);
        tone.mode.value = TonemappingMode.ACES;

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 0.90f;
        bloom.intensity.value = 0.30f;
        bloom.scatter.value = 0.56f;

        ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.value = 0.10f;
        colorAdj.contrast.value = 6f;
        colorAdj.saturation.value = 8f;
        colorAdj.colorFilter.value = new Color(1.0f, 1.0f, 1.02f, 1f);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.value = 0.10f;
        vignette.smoothness.value = 0.58f;
        vignette.color.value = new Color(0.02f, 0.04f, 0.09f, 1f);

        vol.sharedProfile = profile;

        // Only add a runtime global Light2D if the scene does not already have one (avoids URP blend style 0 warning).
        bool hasGlobalLight = false;
        Light2D[] existingLights = FindObjectsByType<Light2D>(FindObjectsInactive.Include);
        for (int i = 0; i < existingLights.Length; i++)
        {
            if (existingLights[i] != null && existingLights[i].lightType == Light2D.LightType.Global)
            {
                hasGlobalLight = true;
                break;
            }
        }
        if (!hasGlobalLight && worldRoot.Find("SpaceGlobalLight2D") == null)
        {
            GameObject lightGo = new GameObject("SpaceGlobalLight2D");
            lightGo.transform.SetParent(worldRoot, false);
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.96f, 0.98f, 1.0f, 1f);
            globalLight.intensity = 1.0f;
        }
    }

    private static Sprite cachedPortalQuadSprite;
    private static Sprite GetPortalQuadSprite()
    {
        if (cachedPortalQuadSprite != null) return cachedPortalQuadSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedPortalQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        cachedPortalQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedPortalQuadSprite;
    }

    private void BuildGate()
    {
        gateTransform = new GameObject("WarpGate").transform;
        gateTransform.SetParent(worldRoot, false);
        gateTransform.localScale = Vector3.one;
        gateTransform.gameObject.SetActive(false);

        GameObject portalPrefab = Resources.Load<GameObject>("VFX/WarpPortal_Prefab");
        if (portalPrefab != null)
        {
            GameObject portalInstance = Instantiate(portalPrefab, gateTransform, false);
            portalInstance.name = "PortalVisualRoot";
        }
        else
        {
            Shader portalShader = Shader.Find("SpaceFrontier/WarpPortal2D");
            if (portalShader != null)
            {
                GameObject portalVisual = new GameObject("PortalVortex");
                portalVisual.transform.SetParent(gateTransform, false);
                portalVisual.transform.localScale = new Vector3(7.8f, 7.8f, 1f);
                portalVisual.transform.localRotation = Quaternion.identity;

                SpriteRenderer vortexSr = portalVisual.AddComponent<SpriteRenderer>();
                vortexSr.sprite = GetPortalQuadSprite();
                vortexSr.color = Color.white;
                vortexSr.sortingOrder = 1;

                Material mat = new Material(portalShader)
                {
                    name = "WarpPortal2D_Runtime",
                    hideFlags = HideFlags.HideAndDontSave
                };
                vortexSr.sharedMaterial = mat;
            }
            else
            {
                Sprite vortexSprite = Resources.Load<Sprite>("WarpGate_Vortex");
                SpriteRenderer ringRenderer = gateTransform.gameObject.AddComponent<SpriteRenderer>();
                ringRenderer.sprite = vortexSprite != null ? vortexSprite : ringSprite;
                ringRenderer.color = vortexSprite != null ? Color.white : new Color(0.47f, 0.86f, 1f, 0.9f);
                ringRenderer.sortingOrder = 1;
                gateTransform.localScale = new Vector3(1.35f, 1.35f, 1f);
            }

            // Subtle icy rim aura fallback
            Color gateGlowColor = new Color(0.18f, 0.62f, 1f, 0.14f);
            CombatGlowUtility.AddGlow(
                gateTransform,
                "PortalCoreGlow",
                Vector3.zero,
                gateGlowColor,
                diameter: 5.8f,
                sortingOrder: 0,
                lightIntensity: 0f,
                lightRange: 0f);
        }
        Color portalRimCol = new Color(0.46f, 0.84f, 1f, 1f);
        SpaceLightSweeper2D.CreateOrbiting(gateTransform, "PortalRimLight_A", Vector3.zero, 2.75f, 2.75f, 0f, portalRimCol, 0.85f, 8.2f, 0.62f, 2.2f);
        SpaceLightSweeper2D.CreateOrbiting(gateTransform, "PortalRimLight_B", Vector3.zero, 2.75f, 2.75f, Mathf.PI, new Color(0.28f, 0.68f, 1f, 1f), 0.72f, 7.6f, 0.56f, 2.8f);

        GameObject vortexGo = new GameObject("GateVortexParticles");
        vortexGo.transform.SetParent(gateTransform, false);
        vortexGo.transform.localRotation = Quaternion.identity;
        ParticleSystem ps = vortexGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.32f, 0.95f, 1f, 0.9f),
            new Color(0.55f, 0.35f, 1f, 0.85f));
        main.maxParticles = 96;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 44f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 2.8f;
        shape.radiusThickness = 0.45f;
        ParticleSystem.VelocityOverLifetimeModule vol = ps.velocityOverLifetime;
        vol.enabled = true;
        vol.orbitalZ = 2.6f;
        vol.radial = -1.6f;
        ParticleSystemRenderer psr = vortexGo.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 2;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            Material mat = new Material(sh);
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(8f, 8f)) / 7.5f;
                    float a = d >= 1f ? 0f : Mathf.Clamp01(1f - d * d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            mat.mainTexture = tex;
            psr.material = mat;
        }

        GameObject countdownObject = new GameObject("CountdownWorldText");
        countdownObject.transform.SetParent(gateTransform, false);
        countdownObject.transform.localPosition = new Vector3(0f, homePortalCountdownTextHeight, 0f);
        homePortalCountdownWorldText = countdownObject.AddComponent<TextMeshPro>();
        homePortalCountdownWorldText.alignment = TextAlignmentOptions.Center;
        homePortalCountdownWorldText.enableWordWrapping = false;
        homePortalCountdownWorldText.fontSize = homePortalCountdownTextSize;
        homePortalCountdownWorldText.color = new Color(0.82f, 0.96f, 1f, 0.98f);
        homePortalCountdownWorldText.text = string.Empty;
        homePortalCountdownWorldText.gameObject.SetActive(false);
        MeshRenderer textRenderer = homePortalCountdownWorldText.GetComponent<MeshRenderer>();
        if (textRenderer != null)
        {
            textRenderer.sortingOrder = 6;
        }

        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
    }

    private GameObject wormholeBackdropGo;
    private static Sprite cachedWormholeSprite;

    private void UpdateWormholeSectorVisuals(bool isWormholeSector)
    {
        if (worldRoot == null) return;
        if (isWormholeSector)
        {
            if (wormholeBackdropGo == null)
            {
                wormholeBackdropGo = new GameObject("WormholeBackdropVortex");
                wormholeBackdropGo.transform.SetParent(worldRoot, false);
                SpriteRenderer sr = wormholeBackdropGo.AddComponent<SpriteRenderer>();
                sr.sprite = GetWormholeSpiralSprite();
                sr.sortingOrder = -2;
                sr.color = new Color(0.84f, 0.36f, 1.0f, 0.42f);
                wormholeBackdropGo.transform.localScale = Vector3.one * 26f;
                wormholeBackdropGo.AddComponent<WormholeBackdropSpinner>();
            }
            if (player != null && player.Transform != null)
            {
                wormholeBackdropGo.transform.position = new Vector3(player.Transform.position.x, player.Transform.position.y, 0f);
            }
            wormholeBackdropGo.SetActive(true);
        }
        else if (wormholeBackdropGo != null)
        {
            wormholeBackdropGo.SetActive(false);
        }
    }

    private void ApplyGateVisualStyle(bool isWormholeExit)
    {
        if (gateTransform == null) return;
        gateTransform.localScale = isWormholeExit ? new Vector3(1.26f, 1.26f, 1f) : Vector3.one;
        Transform coreGlow = gateTransform.Find("PortalCoreGlow");
        if (coreGlow != null && coreGlow.GetComponent<SpriteRenderer>() is SpriteRenderer glowSr)
        {
            glowSr.color = isWormholeExit
                ? new Color(0.86f, 0.24f, 1f, 0.72f)
                : new Color(0.20f, 0.80f, 1f, 0.42f);
        }
        Transform vortex = gateTransform.Find("PortalVortex");
        if (vortex != null && vortex.GetComponent<SpriteRenderer>() is SpriteRenderer vSr)
        {
            vSr.color = isWormholeExit ? new Color(0.95f, 0.42f, 1f, 1f) : Color.white;
        }
        SpacePointLight2D[] rimLights = gateTransform.GetComponentsInChildren<SpacePointLight2D>(true);
        Color targetRimCol = isWormholeExit
            ? new Color(0.88f, 0.28f, 1f, 1f)
            : new Color(0.22f, 0.82f, 1f, 1f);
        for (int i = 0; i < rimLights.Length; i++)
        {
            if (rimLights[i] != null) rimLights[i].color = targetRimCol;
        }
    }

    private static Sprite GetWormholeSpiralSprite()
    {
        if (cachedWormholeSprite != null) return cachedWormholeSprite;
        const int sz = 256;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float angle = Mathf.Atan2(dy, dx);
                float spiral = 0.5f + 0.5f * Mathf.Sin(angle * 4f - r * 14f);
                float spiral2 = 0.5f + 0.5f * Mathf.Sin(angle * 2f + r * 9f);
                float ringMask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 0.14f) / 0.20f)) * Mathf.Pow(1f - r, 1.35f);
                float coreMask = Mathf.Exp(-r * r * 18f);
                float a = Mathf.Clamp01((spiral * 0.65f + spiral2 * 0.35f) * ringMask + coreMask * 0.55f);
                Color col = Color.Lerp(new Color(0.32f, 0.08f, 0.72f, 1f), new Color(0.95f, 0.42f, 1f, 1f), spiral);
                col = Color.Lerp(col, new Color(0.28f, 0.88f, 1f, 1f), spiral2 * 0.28f);
                col = Color.Lerp(col, new Color(0.04f, 0.01f, 0.08f, 1f), coreMask * 0.92f);
                col.a = a;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply(false, true);
        cachedWormholeSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        cachedWormholeSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedWormholeSprite;
    }

    private sealed class WormholeBackdropSpinner : MonoBehaviour
    {
        private void Update()
        {
            transform.Rotate(0f, 0f, -14f * Time.deltaTime);
            float pulse = 25.5f + Mathf.Sin(Time.time * 1.1f) * 1.8f;
            transform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }
}
