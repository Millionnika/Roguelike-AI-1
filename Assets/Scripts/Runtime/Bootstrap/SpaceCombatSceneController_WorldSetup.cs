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
        EnsureEvePostProcessing();
        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
    }

    private void EnsureEvePostProcessing()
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

        if (worldRoot == null || worldRoot.Find("EvePostProcessingVolume") != null)
        {
            return;
        }

        GameObject volGo = new GameObject("EvePostProcessingVolume");
        volGo.transform.SetParent(worldRoot, false);
        Volume vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.hideFlags = HideFlags.HideAndDontSave;

        Tonemapping tone = profile.Add<Tonemapping>(true);
        tone.mode.value = TonemappingMode.ACES;

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 1.08f;
        bloom.intensity.value = 0.28f;
        bloom.scatter.value = 0.56f;

        ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.value = 0.28f;
        colorAdj.contrast.value = 5f;
        colorAdj.saturation.value = 9f;
        colorAdj.colorFilter.value = new Color(0.99f, 1.0f, 1.04f, 1f);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.value = 0.10f;
        vignette.smoothness.value = 0.58f;
        vignette.color.value = new Color(0.02f, 0.04f, 0.09f, 1f);

        vol.sharedProfile = profile;

        if (worldRoot.Find("EveGlobalLight2D") == null)
        {
            GameObject lightGo = new GameObject("EveGlobalLight2D");
            lightGo.transform.SetParent(worldRoot, false);
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.95f, 0.98f, 1.0f, 1f);
            globalLight.intensity = 1.38f;
        }
    }

    private void BuildGate()
    {
        gateTransform = new GameObject("WarpGate").transform;
        gateTransform.SetParent(worldRoot, false);

        Sprite vortexSprite = Resources.Load<Sprite>("WarpGate_Vortex");
        SpriteRenderer ringRenderer = gateTransform.gameObject.AddComponent<SpriteRenderer>();
        ringRenderer.sprite = vortexSprite != null ? vortexSprite : ringSprite;
        ringRenderer.color = vortexSprite != null ? Color.white : new Color(0.47f, 0.86f, 1f, 0.9f);
        ringRenderer.sortingOrder = 3;
        gateTransform.localScale = new Vector3(1.35f, 1.35f, 1f);
        gateTransform.gameObject.SetActive(false);

        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(gateTransform, false);
        SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = circleSprite;
        glowRenderer.color = new Color(0.18f, 0.55f, 0.85f, 0.28f);
        glowRenderer.sortingOrder = 2;
        glow.transform.localScale = new Vector3(2.2f, 2.2f, 1f);

        // Внутренний энергетический вихрь врат
        GameObject innerRing = new GameObject("InnerRing");
        innerRing.transform.SetParent(gateTransform, false);
        SpriteRenderer innerSr = innerRing.AddComponent<SpriteRenderer>();
        innerSr.sprite = ringSprite;
        innerSr.color = new Color(0.25f, 0.95f, 1f, 0.72f);
        innerSr.sortingOrder = 4;
        innerRing.transform.localScale = new Vector3(0.74f, 0.74f, 1f);

        GameObject vortexGo = new GameObject("GateVortexParticles");
        vortexGo.transform.SetParent(gateTransform, false);
        ParticleSystem ps = vortexGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(-1.4f, -0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.3f, 0.95f, 1f, 0.9f),
            new Color(0.65f, 0.45f, 1f, 0.85f));
        main.maxParticles = 90;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 42f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.35f;
        ParticleSystem.VelocityOverLifetimeModule vol = ps.velocityOverLifetime;
        vol.enabled = true;
        vol.orbitalZ = 2.6f;
        ParticleSystemRenderer psr = vortexGo.GetComponent<ParticleSystemRenderer>();
        psr.sortingOrder = 5;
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
}
