using UnityEngine;

/// <summary>
/// Zero-allocation GPU ParticleSystem VFX pool (studio-style architecture):
/// ALL explosions, shockwave rings, billowing smoke plumes, directional impact sparks,
/// and muzzle flashes across the entire game emit through 5 shared ParticleSystems
/// using 3 shared materials — ZERO Instantiate/Destroy, ZERO GC allocs, juicy layered visuals!
/// Automatically scales down particle counts on Low-End graphics preset.
/// </summary>
[DisallowMultipleComponent]
public sealed class CombatGpuVfxPool : MonoBehaviour
{
    private static CombatGpuVfxPool instance;
    private static bool isQuitting;

    private ParticleSystem coreFlashPs;
    private ParticleSystem fireballPs;
    private ParticleSystem sparkPs;
    private ParticleSystem smokePs;
    private ParticleSystem shockRingPs;

    private static Material sharedAdditiveMat;
    private static Material sharedSmokeMat;
    private static Material sharedRingMat;
    private static Texture2D softGlowTex;
    private static Texture2D softSmokeTex;
    private static Texture2D crispRingTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ResetOnLoad()
    {
        isQuitting = false;
    }

    private static CombatGpuVfxPool Ensure()
    {
        if (!Application.isPlaying || isQuitting) return null;
        if (instance != null) return instance;
        instance = Object.FindAnyObjectByType<CombatGpuVfxPool>();
        if (instance != null) return instance;
        GameObject go = new GameObject("[CombatGpuVfxPool]");
        DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        instance = go.AddComponent<CombatGpuVfxPool>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        BuildSystems();
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
        if (instance == this) instance = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void BuildSystems()
    {
        EnsureTexturesAndMaterials();

        coreFlashPs = CreateSystem("CoreFlashPS", sharedAdditiveMat, 5210, 160, ParticleSystemRenderMode.Billboard);
        ApplySizeOverLifetime(coreFlashPs, new AnimationCurve(
            new Keyframe(0f, 0.45f), new Keyframe(0.16f, 1.15f), new Keyframe(1f, 0.12f)));
        ApplyFadeOverLifetime(coreFlashPs, 1f, 0f);

        fireballPs = CreateSystem("FireballPS", sharedAdditiveMat, 5205, 420, ParticleSystemRenderMode.Billboard);
        ApplySizeOverLifetime(fireballPs, new AnimationCurve(
            new Keyframe(0f, 0.50f), new Keyframe(0.30f, 1.25f), new Keyframe(1f, 1.55f)));
        ApplyFadeOverLifetime(fireballPs, 0.96f, 0f);
        var fbLimit = fireballPs.limitVelocityOverLifetime;
        fbLimit.enabled = true;
        fbLimit.dampen = 0.08f;
        fbLimit.limit = 14f;

        sparkPs = CreateSystem("SparkPS", sharedAdditiveMat, 5215, 750, ParticleSystemRenderMode.Stretch);
        var sparkRend = sparkPs.GetComponent<ParticleSystemRenderer>();
        sparkRend.lengthScale = 3.8f;
        sparkRend.velocityScale = 0.22f;
        ApplyFadeOverLifetime(sparkPs, 1f, 0f);
        var spLimit = sparkPs.limitVelocityOverLifetime;
        spLimit.enabled = true;
        spLimit.dampen = 0.06f;
        spLimit.limit = 32f;

        smokePs = CreateSystem("SmokePS", sharedSmokeMat, 5190, 260, ParticleSystemRenderMode.Billboard);
        ApplySizeOverLifetime(smokePs, new AnimationCurve(
            new Keyframe(0f, 0.65f), new Keyframe(0.55f, 1.35f), new Keyframe(1f, 1.95f)));
        ApplyFadeOverLifetime(smokePs, 0.72f, 0f);

        shockRingPs = CreateSystem("ShockRingPS", sharedRingMat, 5195, 96, ParticleSystemRenderMode.Billboard);
        ApplySizeOverLifetime(shockRingPs, new AnimationCurve(
            new Keyframe(0f, 0.16f), new Keyframe(0.35f, 0.92f), new Keyframe(1f, 1.48f)));
        ApplyFadeOverLifetime(shockRingPs, 1f, 0f);
    }

    private ParticleSystem CreateSystem(string psName, Material mat, int sortingOrder, int maxParticles, ParticleSystemRenderMode mode)
    {
        GameObject child = new GameObject(psName);
        child.transform.SetParent(transform, false);
        ParticleSystem ps = child.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;
        main.startLifetime = 0.5f;
        main.startSpeed = 0f;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = false;

        var rend = child.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = mode;
        rend.sortingOrder = sortingOrder;
        if (mat != null) rend.sharedMaterial = mat;

        ps.Play();
        return ps;
    }

    private static void ApplySizeOverLifetime(ParticleSystem ps, AnimationCurve curve)
    {
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
    }

    private static void ApplyFadeOverLifetime(ParticleSystem ps, float startAlpha, float endAlpha)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(startAlpha * 0.72f, 0.35f), new GradientAlphaKey(endAlpha, 1f) });
        col.color = g;
    }

    /// <summary>Multi-layered juicy sci-fi explosion (core flash + fireball puffs + stretched sparks + dark smoke + shock ring).</summary>
    public static void EmitExplosion(Vector3 worldPos, Color tint, float scale = 1f, bool isEpic = false)
    {
        CombatGpuVfxPool pool = Ensure();
        if (pool == null) return;
        float s = Mathf.Max(0.25f, scale);
        bool low = GameSettingsService.IsLowEndGraphics;
        Vector3 p = new Vector3(worldPos.x, worldPos.y, 0f);

        // 1. Hot blinding core flash (tighter crisp blast scale)
        Color coreCol = Color.Lerp(tint, new Color(1f, 0.94f, 0.76f, 1f), 0.72f);
        var ep = new ParticleSystem.EmitParams
        {
            position = p,
            velocity = Vector3.zero,
            startSize = (isEpic ? 3.2f : 1.9f) * s,
            startLifetime = isEpic ? 0.30f : 0.19f,
            startColor = coreCol
        };
        pool.coreFlashPs.Emit(ep, 1);

        // 2. Shockwave ring (crisp, non-fullscreen)
        var rp = new ParticleSystem.EmitParams
        {
            position = p,
            velocity = Vector3.zero,
            startSize = (isEpic ? 4.4f : 2.5f) * s,
            startLifetime = isEpic ? 0.48f : 0.30f,
            startColor = Color.Lerp(tint, new Color(1f, 0.72f, 0.28f, 1f), 0.5f)
        };
        pool.shockRingPs.Emit(rp, 1);

        // 3. Turbulent fiery plasma puffs
        int fbCount = low ? (isEpic ? 5 : 3) : (isEpic ? 10 : 6);
        for (int i = 0; i < fbCount; i++)
        {
            Vector2 rnd = Random.insideUnitCircle;
            float spd = Random.Range(0.5f, isEpic ? 2.8f : 1.8f) * s;
            Color fc = Color.Lerp(new Color(1f, 0.34f, 0.06f, 0.96f), Color.Lerp(tint, new Color(1f, 0.84f, 0.28f, 0.96f), 0.68f), Random.value);
            var fp = new ParticleSystem.EmitParams
            {
                position = p + new Vector3(rnd.x, rnd.y, 0f) * (0.24f * s),
                velocity = new Vector3(rnd.x, rnd.y, 0f).normalized * spd,
                startSize = Random.Range(0.85f, 1.55f) * s * (isEpic ? 1.25f : 1f),
                startLifetime = Random.Range(0.32f, isEpic ? 0.74f : 0.50f),
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-90f, 90f),
                startColor = fc
            };
            pool.fireballPs.Emit(fp, 1);
        }

        // 4. Velocity-stretched incandescent hot sparks
        int spCount = low ? (isEpic ? 10 : 5) : (isEpic ? 28 : 14);
        for (int i = 0; i < spCount; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(5.5f, isEpic ? 18f : 12.5f) * Mathf.Clamp(s, 0.7f, 1.6f);
            Color sc = Color.Lerp(tint, new Color(1f, 0.92f, 0.60f, 1f), Random.Range(0.45f, 0.92f));
            var sp = new ParticleSystem.EmitParams
            {
                position = p,
                velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f),
                startSize = Random.Range(0.16f, 0.32f) * Mathf.Clamp(s, 0.85f, 1.45f),
                startLifetime = Random.Range(0.26f, isEpic ? 0.68f : 0.46f),
                startColor = sc
            };
            pool.sparkPs.Emit(sp, 1);
        }

        // 5. Billowing dark smoke plumes (gives explosions real physical weight & contrast; skipped on Low-End for fillrate!).
        int smCount = low ? 0 : (isEpic ? 7 : 3);
        for (int i = 0; i < smCount; i++)
        {
            Vector2 rnd = Random.insideUnitCircle;
            Color smc = new Color(0.14f, 0.14f, 0.17f, isEpic ? 0.62f : 0.48f);
            var smp = new ParticleSystem.EmitParams
            {
                position = p + new Vector3(rnd.x, rnd.y, 0f) * (0.35f * s),
                velocity = new Vector3(rnd.x, rnd.y, 0f) * (Random.Range(0.35f, 1.4f) * s),
                startSize = Random.Range(1.0f, 1.9f) * s * (isEpic ? 1.35f : 1f),
                startLifetime = Random.Range(0.65f, isEpic ? 1.45f : 0.95f),
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-35f, 35f),
                startColor = smc
            };
            pool.smokePs.Emit(smp, 1);
        }
    }

    /// <summary>Directional spark shower + tight hot flash on projectile impacts.</summary>
    public static void EmitImpact(Vector3 worldPos, Vector2 normal, Color tint, float scale = 1f)
    {
        CombatGpuVfxPool pool = Ensure();
        if (pool == null) return;
        float s = Mathf.Clamp(scale, 0.45f, 1.8f);
        bool low = GameSettingsService.IsLowEndGraphics;
        Vector3 p = new Vector3(worldPos.x, worldPos.y, 0f);
        float baseAng = normal.sqrMagnitude > 0.001f ? Mathf.Atan2(normal.y, normal.x) : Random.Range(0f, Mathf.PI * 2f);

        var ep = new ParticleSystem.EmitParams
        {
            position = p,
            velocity = Vector3.zero,
            startSize = 1.05f * s,
            startLifetime = 0.11f,
            startColor = Color.Lerp(tint, Color.white, 0.65f)
        };
        pool.coreFlashPs.Emit(ep, 1);

        int count = low ? 2 : 5;
        for (int i = 0; i < count; i++)
        {
            float a = baseAng + Random.Range(-1.15f, 1.15f);
            float spd = Random.Range(4.0f, 9.5f) * s;
            var sp = new ParticleSystem.EmitParams
            {
                position = p,
                velocity = new Vector3(Mathf.Cos(a) * spd, Mathf.Sin(a) * spd, 0f),
                startSize = Random.Range(0.08f, 0.16f) * s,
                startLifetime = Random.Range(0.14f, 0.28f),
                startColor = Color.Lerp(tint, Color.white, Random.Range(0.35f, 0.8f))
            };
            pool.sparkPs.Emit(sp, 1);
        }
    }

    /// <summary>Crisp forward muzzle flash spark cone.</summary>
    public static void EmitMuzzle(Vector3 worldPos, Vector2 dir, Color tint, float scale = 1f)
    {
        CombatGpuVfxPool pool = Ensure();
        if (pool == null) return;
        float s = Mathf.Clamp(scale, 0.5f, 1.5f);
        Vector3 p = new Vector3(worldPos.x, worldPos.y, 0f);

        var ep = new ParticleSystem.EmitParams
        {
            position = p,
            velocity = Vector3.zero,
            startSize = 0.88f * s,
            startLifetime = 0.08f,
            startColor = Color.Lerp(tint, Color.white, 0.6f)
        };
        pool.coreFlashPs.Emit(ep, 1);

        if (GameSettingsService.IsLowEndGraphics) return;
        float baseAng = dir.sqrMagnitude > 0.001f ? Mathf.Atan2(dir.y, dir.x) : 0f;
        for (int i = 0; i < 3; i++)
        {
            float a = baseAng + Random.Range(-0.48f, 0.48f);
            float spd = Random.Range(5.5f, 11f) * s;
            var sp = new ParticleSystem.EmitParams
            {
                position = p,
                velocity = new Vector3(Mathf.Cos(a) * spd, Mathf.Sin(a) * spd, 0f),
                startSize = 0.09f * s,
                startLifetime = 0.11f,
                startColor = Color.Lerp(tint, Color.white, 0.5f)
            };
            pool.sparkPs.Emit(sp, 1);
        }
    }

    private static void EnsureTexturesAndMaterials()
    {
        if (softGlowTex == null)
        {
            const int sz = 64;
            softGlowTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float a = d >= 1f ? 0f : Mathf.Exp(-d * d * 4.5f) * (1f - d);
                softGlowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            softGlowTex.Apply(false, true);
        }

        if (softSmokeTex == null)
        {
            const int sz = 64;
            softSmokeTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float puff = 0.85f + 0.15f * Mathf.Sin(x * 0.35f) * Mathf.Cos(y * 0.35f);
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.55f) * puff;
                softSmokeTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            softSmokeTex.Apply(false, true);
        }

        if (crispRingTex == null)
        {
            const int sz = 256;
            crispRingTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (sz - 1) * 0.5f;
            Color32[] px = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float a = d >= 0.99f ? 0f : Mathf.Exp(-Mathf.Pow((d - 0.80f) / 0.085f, 2f));
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
            crispRingTex.SetPixels32(px);
            crispRingTex.Apply(false, true);
        }

        Shader addSh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
        Shader defSh = Shader.Find("Sprites/Default");

        if (sharedAdditiveMat == null)
        {
            sharedAdditiveMat = new Material(addSh != null ? addSh : defSh) { hideFlags = HideFlags.HideAndDontSave };
            sharedAdditiveMat.mainTexture = softGlowTex;
            if (addSh != null) sharedAdditiveMat.SetFloat("_Intensity", 1.65f);
        }
        if (sharedRingMat == null)
        {
            sharedRingMat = new Material(addSh != null ? addSh : defSh) { hideFlags = HideFlags.HideAndDontSave };
            sharedRingMat.mainTexture = crispRingTex;
            if (addSh != null) sharedRingMat.SetFloat("_Intensity", 1.85f);
        }
        if (sharedSmokeMat == null)
        {
            sharedSmokeMat = new Material(defSh) { hideFlags = HideFlags.HideAndDontSave };
            sharedSmokeMat.mainTexture = softSmokeTex;
        }
    }
}
