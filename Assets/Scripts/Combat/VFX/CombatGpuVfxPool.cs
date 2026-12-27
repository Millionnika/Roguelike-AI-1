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
    private static Material sharedFireballMat;
    private static Material sharedSmokeMat;
    private static Material sharedRingMat;
    private static Texture2D softGlowTex;
    private static Texture2D fireballCloudTex;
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

        fireballPs = CreateSystem("FireballPS", sharedFireballMat, 5205, 420, ParticleSystemRenderMode.Billboard);
        ApplySizeOverLifetime(fireballPs, new AnimationCurve(
            new Keyframe(0f, 0.48f), new Keyframe(0.28f, 1.12f), new Keyframe(1f, 1.38f)));
        // Realistic cooling fireball gradient: cream-white heart -> molten orange -> deep crimson ember
        var fbCol = fireballPs.colorOverLifetime;
        fbCol.enabled = true;
        Gradient fbGrad = new Gradient();
        fbGrad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.96f, 0.78f), 0f),
                new GradientColorKey(new Color(1f, 0.56f, 0.12f), 0.36f),
                new GradientColorKey(new Color(0.68f, 0.16f, 0.04f), 0.76f),
                new GradientColorKey(new Color(0.20f, 0.05f, 0.02f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.96f, 0f),
                new GradientAlphaKey(0.88f, 0.35f),
                new GradientAlphaKey(0.45f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            });
        fbCol.color = fbGrad;
        var fbLimit = fireballPs.limitVelocityOverLifetime;
        fbLimit.enabled = true;
        fbLimit.dampen = 0.12f;
        fbLimit.limit = 10f;

        sparkPs = CreateSystem("SparkPS", sharedAdditiveMat, 5215, 750, ParticleSystemRenderMode.Stretch);
        var sparkRend = sparkPs.GetComponent<ParticleSystemRenderer>();
        // Tight realistic ember flecks instead of giant spiky firework needles!
        sparkRend.lengthScale = 1.35f;
        sparkRend.velocityScale = 0.06f;
        ApplyFadeOverLifetime(sparkPs, 0.95f, 0f);
        var spLimit = sparkPs.limitVelocityOverLifetime;
        spLimit.enabled = true;
        spLimit.dampen = 0.09f;
        spLimit.limit = 22f;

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

        // 2. Razor-thin subtle shockwave pulse (keeps the billowing fireball as the hero!)
        var rp = new ParticleSystem.EmitParams
        {
            position = p,
            velocity = Vector3.zero,
            startSize = (isEpic ? 3.8f : 2.3f) * s,
            startLifetime = isEpic ? 0.38f : 0.24f,
            startColor = new Color(1f, 0.72f, 0.32f, 0.24f)
        };
        pool.shockRingPs.Emit(rp, 1);

        // 3. Organic multi-octave billowing fireball puffs (precomputed PNG -> zero shader ALU cost!)
        int fbCount = low ? (isEpic ? 4 : 3) : (isEpic ? 9 : 6);
        for (int i = 0; i < fbCount; i++)
        {
            Vector2 rnd = Random.insideUnitCircle;
            float spd = Random.Range(0.25f, isEpic ? 1.8f : 1.2f) * s;
            Color fc = Color.Lerp(new Color(1f, 0.72f, 0.36f, 0.98f), Color.white, Random.Range(0.05f, 0.48f));
            var fp = new ParticleSystem.EmitParams
            {
                position = p + new Vector3(rnd.x, rnd.y, 0f) * (0.28f * s),
                velocity = new Vector3(rnd.x, rnd.y, 0f).normalized * spd,
                startSize = Random.Range(1.05f, 1.85f) * s * (isEpic ? 1.28f : 1f),
                startLifetime = Random.Range(0.36f, isEpic ? 0.78f : 0.54f),
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-55f, 55f),
                startColor = fc
            };
            pool.fireballPs.Emit(fp, 1);
        }

        // 4. Compact incandescent ember flecks (no giant cartoon needle rays!)
        int spCount = low ? (isEpic ? 8 : 4) : (isEpic ? 20 : 10);
        for (int i = 0; i < spCount; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(3.2f, isEpic ? 10.5f : 7.5f) * Mathf.Clamp(s, 0.7f, 1.4f);
            Color sc = Color.Lerp(new Color(1f, 0.48f, 0.10f, 1f), new Color(1f, 0.92f, 0.58f, 1f), Random.Range(0.25f, 0.85f));
            var sp = new ParticleSystem.EmitParams
            {
                position = p,
                velocity = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd, 0f),
                startSize = Random.Range(0.07f, 0.15f) * Mathf.Clamp(s, 0.8f, 1.3f),
                startLifetime = Random.Range(0.20f, isEpic ? 0.52f : 0.36f),
                startColor = sc
            };
            pool.sparkPs.Emit(sp, 1);
        }

        // 5. Billowing warm-charcoal smoke plumes behind fireball (real physical weight; skipped on Low-End)
        int smCount = low ? 0 : (isEpic ? 6 : 3);
        for (int i = 0; i < smCount; i++)
        {
            Vector2 rnd = Random.insideUnitCircle;
            Color smc = new Color(0.18f, 0.14f, 0.13f, isEpic ? 0.70f : 0.54f);
            var smp = new ParticleSystem.EmitParams
            {
                position = p + new Vector3(rnd.x, rnd.y, 0f) * (0.32f * s),
                velocity = new Vector3(rnd.x, rnd.y, 0f) * (Random.Range(0.25f, 1.1f) * s),
                startSize = Random.Range(1.1f, 1.95f) * s * (isEpic ? 1.25f : 1f),
                startLifetime = Random.Range(0.75f, isEpic ? 1.45f : 1.0f),
                rotation = Random.Range(0f, 360f),
                angularVelocity = Random.Range(-30f, 30f),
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
                float a = d >= 0.99f ? 0f : Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.036f, 2f));
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
            crispRingTex.SetPixels32(px);
            crispRingTex.Apply(false, true);
        }

        if (fireballCloudTex == null)
        {
            fireballCloudTex = Resources.Load<Texture2D>("VFX/CombatFireballCloud");
        }

        Shader addSh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
        Shader defSh = Shader.Find("Sprites/Default");

        if (sharedAdditiveMat == null)
        {
            sharedAdditiveMat = new Material(addSh != null ? addSh : defSh) { hideFlags = HideFlags.HideAndDontSave };
            sharedAdditiveMat.mainTexture = softGlowTex;
            if (addSh != null) sharedAdditiveMat.SetFloat("_Intensity", 1.55f);
        }
        if (sharedFireballMat == null)
        {
            sharedFireballMat = new Material(addSh != null ? addSh : defSh) { hideFlags = HideFlags.HideAndDontSave };
            sharedFireballMat.mainTexture = fireballCloudTex != null ? fireballCloudTex : softSmokeTex;
            if (addSh != null) sharedFireballMat.SetFloat("_Intensity", 1.38f);
        }
        if (sharedRingMat == null)
        {
            sharedRingMat = new Material(addSh != null ? addSh : defSh) { hideFlags = HideFlags.HideAndDontSave };
            sharedRingMat.mainTexture = crispRingTex;
            if (addSh != null) sharedRingMat.SetFloat("_Intensity", 1.25f);
        }
        if (sharedSmokeMat == null)
        {
            sharedSmokeMat = new Material(defSh) { hideFlags = HideFlags.HideAndDontSave };
            sharedSmokeMat.mainTexture = fireballCloudTex != null ? fireballCloudTex : softSmokeTex;
        }
    }
}
