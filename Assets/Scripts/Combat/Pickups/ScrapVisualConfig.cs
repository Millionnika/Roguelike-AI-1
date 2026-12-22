using UnityEngine;

/// <summary>
/// Holds the m_v2 metal scrap debris sprites and HUD icon loaded from Resources/ScrapVisualConfig.
/// </summary>
public sealed class ScrapVisualConfig : ScriptableObject
{
    public Sprite[] scrapSprites;
    public Sprite iconSprite;

    private static ScrapVisualConfig cached;

    public static ScrapVisualConfig Instance
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<ScrapVisualConfig>("ScrapVisualConfig");
            }
            return cached;
        }
    }

    public static Sprite GetRandomScrapSprite()
    {
        ScrapVisualConfig cfg = Instance;
        if (cfg == null || cfg.scrapSprites == null || cfg.scrapSprites.Length == 0) return null;
        return cfg.scrapSprites[Random.Range(0, cfg.scrapSprites.Length)];
    }

    public static Sprite GetIconSprite()
    {
        ScrapVisualConfig cfg = Instance;
        if (cfg == null) return null;
        if (cfg.iconSprite != null) return cfg.iconSprite;
        if (cfg.scrapSprites != null && cfg.scrapSprites.Length > 0) return cfg.scrapSprites[0];
        return null;
    }
}
