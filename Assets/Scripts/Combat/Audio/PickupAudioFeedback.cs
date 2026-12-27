using UnityEngine;

/// <summary>
/// Procedural arcade pickup audio cues (zero external files required):
/// - XP orbs play a sparkling rising musical chime (crisp progression cue).
/// - Scrap debris plays a subtle crisp metallic clink.
/// </summary>
public static class PickupAudioFeedback
{
    private static AudioSource cachedSource;
    private static AudioClip xpChimeClip;
    private static AudioClip scrapClinkClip;
    private static int rapidXpStreak;
    private static float lastXpTime = -10f;
    private static float lastScrapTime = -10f;

    // Pentatonic scale semitones so rapid XP streaks always sound musical and uplifting!
    private static readonly float[] PentatonicSemitones = { 0f, 2f, 4f, 7f, 9f, 12f, 14f, 16f, 19f };

    public static void PlayXpChime()
    {
        AudioSource src = EnsureSource();
        if (src == null) return;
        if (xpChimeClip == null) xpChimeClip = Resources.Load<AudioClip>("Audio/SFX/sfx_pickup_xp") ?? BuildXpChimeClip();

        float now = Time.unscaledTime;
        if (now - lastXpTime <= 0.85f)
            rapidXpStreak = Mathf.Min(PentatonicSemitones.Length - 1, rapidXpStreak + 1);
        else
            rapidXpStreak = 0;
        lastXpTime = now;

        // Subtle pitch rise capped smoothly so rapid streaks stay classy and never squeak!
        float semitone = Mathf.Min(7f, PentatonicSemitones[rapidXpStreak] * 0.5f);
        src.pitch = Mathf.Pow(2f, semitone / 12f);
        src.PlayOneShot(xpChimeClip, 0.28f);
    }

    public static void PlayScrapClink()
    {
        AudioSource src = EnsureSource();
        if (src == null) return;
        if (scrapClinkClip == null) scrapClinkClip = Resources.Load<AudioClip>("Audio/SFX/sfx_pickup_scrap") ?? BuildScrapClinkClip();

        float now = Time.unscaledTime;
        if (now - lastScrapTime < 0.055f) return;
        lastScrapTime = now;

        src.pitch = Random.Range(0.90f, 1.08f);
        src.PlayOneShot(scrapClinkClip, 0.28f);
    }

    private static AudioSource EnsureSource()
    {
        if (cachedSource != null) return cachedSource;
        GameObject host = new GameObject("PickupAudioFeedback");
        Object.DontDestroyOnLoad(host);
        cachedSource = host.AddComponent<AudioSource>();
        cachedSource.playOnAwake = false;
        cachedSource.spatialBlend = 0f;
        cachedSource.ignoreListenerPause = true;
        return cachedSource;
    }

    private static AudioClip BuildXpChimeClip()
    {
        const int sr = 44100;
        int len = Mathf.RoundToInt(sr * 0.16f);
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 22f) * Mathf.Clamp01(t / 0.004f);
            float s1 = Mathf.Sin(2f * Mathf.PI * 660f * t);
            float s2 = Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.42f;
            float s3 = Mathf.Sin(2f * Mathf.PI * 1980f * t) * 0.18f;
            data[i] = (s1 + s2 + s3) * env * 0.45f;
        }
        AudioClip clip = AudioClip.Create("XpChime_Proc", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip BuildScrapClinkClip()
    {
        // Crisp low-mid magnetic dock latch (realistic sci-fi hardware click, no toy sine ping!)
        const int sr = 44100;
        int len = Mathf.RoundToInt(sr * 0.11f);
        float[] data = new float[len];
        float lp = 0f;
        uint rng = 0x51A7u;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            rng = rng * 1664525u + 1013904223u;
            float noise = ((rng >> 16) / 32768f) - 1f;
            lp += 0.18f * (noise - lp);

            // Mechanical thump + crisp short metallic latch click
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(175f, 78f, t / 0.11f) * t) * Mathf.Exp(-t * 34f);
            float clickEnv = Mathf.Exp(-Mathf.Abs(t - 0.012f) * 320f);
            float bodyRes = Mathf.Sin(2f * Mathf.PI * 310f * t) * Mathf.Exp(-t * 48f) * 0.25f;
            float latch = lp * clickEnv * 0.85f;
            data[i] = Mathf.Clamp((thump * 0.55f + latch + bodyRes) * 0.65f, -0.95f, 0.95f);
        }
        AudioClip clip = AudioClip.Create("DockLatch_Proc", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
