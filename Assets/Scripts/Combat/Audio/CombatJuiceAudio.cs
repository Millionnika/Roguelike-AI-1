using System.Collections;
using UnityEngine;

/// <summary>
/// Procedural Game Feel audio + micro hit-stop (Vlambeer-style tactile feedback).
/// All sounds are synthesized once and rate-limited so late-game chaos stays crisp.
/// </summary>
public sealed class CombatJuiceAudio : MonoBehaviour
{
    private static CombatJuiceAudio instance;
    private static AudioSource sfxSource;
    private static AudioSource skillSource; // Dedicated pitch-locked (1.0) source so hits/crits NEVER warp skill/repair audio!
    private static AudioClip hitClip;
    private static AudioClip critClip;
    private static AudioClip explosionSmallClip;
    private static AudioClip explosionBigClip;
    private static AudioClip levelUpClip;
    private static AudioClip skillClip;

    private static float lastHitTime = -10f;
    private static float lastCritTime = -10f;
    private static float lastExploTime = -10f;
    private Coroutine hitStopCoroutine;

    public static void PlayHit()
    {
        float now = Time.unscaledTime;
        if (now - lastHitTime < 0.065f) return;
        lastHitTime = now;
        AudioSource src = EnsureSource();
        if (src == null) return;
        if (hitClip == null) hitClip = Resources.Load<AudioClip>("Audio/SFX/sfx_hit_impact") ?? BuildHitClip();
        src.pitch = Random.Range(0.90f, 1.12f);
        src.PlayOneShot(hitClip, 0.22f);
    }

    public static void PlayCrit()
    {
        float now = Time.unscaledTime;
        if (now - lastCritTime < 0.09f) return;
        lastCritTime = now;
        AudioSource src = EnsureSource();
        if (src == null) return;
        if (critClip == null) critClip = Resources.Load<AudioClip>("Audio/SFX/sfx_hit_crit") ?? BuildCritClip();
        src.pitch = Random.Range(0.94f, 1.06f);
        src.PlayOneShot(critClip, 0.34f);
    }

    public static void PlayExplosion(bool big)
    {
        float now = Time.unscaledTime;
        if (now - lastExploTime < 0.07f) return;
        lastExploTime = now;
        AudioSource src = EnsureSource();
        if (src == null) return;
        if (big)
        {
            if (explosionBigClip == null) explosionBigClip = Resources.Load<AudioClip>("Audio/SFX/sfx_explosion_big") ?? BuildExplosionClip(0.38f, 0.08f);
            src.pitch = Random.Range(0.88f, 1.02f);
            src.PlayOneShot(explosionBigClip, 0.56f);
        }
        else
        {
            if (explosionSmallClip == null) explosionSmallClip = Resources.Load<AudioClip>("Audio/SFX/sfx_explosion_small") ?? BuildExplosionClip(0.20f, 0.18f);
            src.pitch = Random.Range(0.90f, 1.12f);
            src.PlayOneShot(explosionSmallClip, 0.34f);
        }
    }

    public static void PlayLevelUp()
    {
        AudioSource src = EnsureSkillSource();
        if (src == null) return;
        if (levelUpClip == null) levelUpClip = Resources.Load<AudioClip>("Audio/SFX/sfx_level_up") ?? BuildLevelUpClip();
        src.pitch = 1f;
        src.PlayOneShot(levelUpClip, 0.44f);
    }

    public static void PlaySkillActivate()
    {
        PlaySkill(ShipAbilityType.None);
    }

    public static void PlaySkill(ShipAbilityType ability)
    {
        AudioSource src = EnsureSkillSource();
        if (src == null) return;
        string resPath = ability switch
        {
            ShipAbilityType.EmpPulse => "Audio/SFX/sfx_skill_emp",
            ShipAbilityType.StasisField => "Audio/SFX/sfx_skill_stasis",
            ShipAbilityType.TeleportBehindTarget => "Audio/SFX/sfx_skill_teleport",
            ShipAbilityType.HeavyRam => "Audio/SFX/sfx_skill_ram",
            ShipAbilityType.RepairAura => "Audio/SFX/sfx_skill_repair",
            _ => null
        };
        if (resPath != null)
        {
            AudioClip clip = Resources.Load<AudioClip>(resPath);
            if (clip != null)
            {
                src.pitch = 1f;
                src.PlayOneShot(clip, 0.55f);
                return;
            }
        }
        if (skillClip == null) skillClip = BuildSkillClip();
        src.pitch = 1f;
        src.PlayOneShot(skillClip, 0.28f);
    }

    public static void TriggerHitStop(float durationSeconds)
    {
        if (Time.timeScale <= 0.1f) return;
        EnsureInstance();
        if (instance == null) return;
        if (instance.hitStopCoroutine != null)
        {
            instance.StopCoroutine(instance.hitStopCoroutine);
        }
        instance.hitStopCoroutine = instance.StartCoroutine(instance.HitStopRoutine(Mathf.Clamp(durationSeconds, 0.02f, 0.12f)));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        float prevScale = Time.timeScale;
        Time.timeScale = 0.08f;
        yield return new WaitForSecondsRealtime(duration);
        if (Time.timeScale < 0.2f)
        {
            Time.timeScale = prevScale > 0.1f ? prevScale : 1f;
        }
        hitStopCoroutine = null;
    }

    private static void EnsureInstance()
    {
        if (instance != null) return;
        GameObject host = new GameObject("CombatJuiceAudio");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<CombatJuiceAudio>();
        sfxSource = host.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.ignoreListenerPause = true;

        skillSource = host.AddComponent<AudioSource>();
        skillSource.playOnAwake = false;
        skillSource.spatialBlend = 0f;
        skillSource.ignoreListenerPause = true;
        skillSource.pitch = 1f;

        AudioLowPassFilter lpf = host.AddComponent<AudioLowPassFilter>();
        lpf.cutoffFrequency = 12500f;
        lpf.lowpassResonanceQ = 1f;
    }

    private static AudioSource EnsureSource()
    {
        EnsureInstance();
        return sfxSource;
    }

    private static AudioSource EnsureSkillSource()
    {
        EnsureInstance();
        return skillSource;
    }

    private static AudioClip BuildHitClip()
    {
        const int sr = 44100;
        int len = Mathf.RoundToInt(sr * 0.055f);
        float[] d = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 65f);
            float freq = Mathf.Lerp(260f, 110f, t / 0.055f);
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
        }
        AudioClip c = AudioClip.Create("Hit_Proc", len, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    private static AudioClip BuildCritClip()
    {
        const int sr = 44100;
        int len = Mathf.RoundToInt(sr * 0.14f);
        float[] d = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 24f) * Mathf.Clamp01(t / 0.002f);
            float tone = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.4f;
            d[i] = tone * env * 0.5f;
        }
        AudioClip c = AudioClip.Create("Crit_Proc", len, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    private static AudioClip BuildExplosionClip(float duration, float filterCoef)
    {
        const int sr = 44100;
        int len = Mathf.RoundToInt(sr * duration);
        float[] d = new float[len];
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Pow(1f - Mathf.Clamp01(t / duration), 1.9f);
            float white = Random.Range(-1f, 1f);
            lp += filterCoef * (white - lp);
            float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 34f, t / duration) * t) * 0.55f;
            d[i] = Mathf.Clamp((lp * 1.4f + sub) * env, -1f, 1f) * 0.65f;
        }
        AudioClip c = AudioClip.Create("Explosion_Proc", len, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    private static AudioClip BuildLevelUpClip()
    {
        // Grounded sci-fi hydraulic lock + subtle harmonic chord (replaces toy arcade fanfare!)
        const int sr = 44100;
        float duration = 0.28f;
        int len = Mathf.RoundToInt(sr * duration);
        float[] d = new float[len];
        float lp = 0f;
        uint rng = 0x9E37u;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            rng = rng * 1664525u + 1013904223u;
            float n = ((rng >> 16) / 32768f) - 1f;
            lp += 0.14f * (n - lp);

            float bass = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(145f, 88f, t / duration) * t) * Mathf.Exp(-t * 12f);
            float fifth = (Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.30f) * Mathf.Exp(-t * 9.5f) * Mathf.Clamp01(t / 0.015f);
            float servoClick = lp * Mathf.Exp(-t * 90f) * 0.6f;
            d[i] = Mathf.Clamp((bass * 0.55f + fifth * 0.42f + servoClick) * 0.62f, -0.95f, 0.95f);
        }
        AudioClip c = AudioClip.Create("PowerLock_Proc", len, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    private static AudioClip BuildSkillClip()
    {
        const int sr = 44100;
        int len = Mathf.RoundToInt(sr * 0.19f);
        float[] d = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t / 0.006f);
            float freq = Mathf.Lerp(280f, 640f, t / 0.19f);
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
        }
        AudioClip c = AudioClip.Create("Skill_Proc", len, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }
}
