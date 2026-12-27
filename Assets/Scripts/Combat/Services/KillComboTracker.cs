using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lightweight killstreak combo system for arcade combat pacing.
/// Chaining kills within the combo window boosts XP & Scrap rewards (up to +50%).
/// </summary>
[DisallowMultipleComponent]
public sealed class KillComboTracker : MonoBehaviour
{
    private const float ComboWindowSeconds = 5.0f;
    private int comboCount;
    private float timer;
    private float popScale = 1f;

    private RectTransform badgeRoot;
    private TMP_Text comboText;
    private Image timerFill;
    private static Sprite cachedWhiteSprite;

    public int ComboCount => comboCount;
    public float RewardMultiplier => 1f + Mathf.Min(0.50f, Mathf.Max(0, comboCount - 1) * 0.05f);

    public void RegisterKill(Transform hudCanvas)
    {
        comboCount++;
        timer = ComboWindowSeconds;
        popScale = 1.28f;
        EnsureBadge(hudCanvas);
        RefreshVisual();
    }

    public void ResetCombo()
    {
        comboCount = 0;
        timer = 0f;
        if (badgeRoot != null) badgeRoot.gameObject.SetActive(false);
    }

    public void Tick(float deltaTime, Transform hudCanvas)
    {
        if (comboCount <= 0)
        {
            if (badgeRoot != null && badgeRoot.gameObject.activeSelf)
                badgeRoot.gameObject.SetActive(false);
            return;
        }

        timer -= Mathf.Max(0f, deltaTime);
        popScale = Mathf.Lerp(popScale, 1f, Mathf.Clamp01(deltaTime * 10f));
        if (timer <= 0f)
        {
            ResetCombo();
            return;
        }

        EnsureBadge(hudCanvas);
        RefreshVisual();
    }

    private void EnsureBadge(Transform hudCanvas)
    {
        if (badgeRoot != null || hudCanvas == null) return;
        Transform existing = hudCanvas.Find("KillComboBadge");
        if (existing is RectTransform rt)
        {
            badgeRoot = rt;
            comboText = rt.Find("Text")?.GetComponent<TMP_Text>();
            timerFill = rt.Find("TimerFill")?.GetComponent<Image>();
            return;
        }

        GameObject go = new GameObject("KillComboBadge", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(hudCanvas, false);
        badgeRoot = go.GetComponent<RectTransform>();
        badgeRoot.anchorMin = new Vector2(0.5f, 1f);
        badgeRoot.anchorMax = new Vector2(0.5f, 1f);
        badgeRoot.pivot = new Vector2(0.5f, 1f);
        badgeRoot.sizeDelta = new Vector2(188f, 36f);
        badgeRoot.anchoredPosition = new Vector2(0f, GameSettingsService.ArcaneSurvivalMode ? -104f : -64f);

        Image bg = go.GetComponent<Image>();
        bg.color = new Color(0.10f, 0.06f, 0.02f, 0.86f);
        bg.raycastTarget = false;
        MenuTheme.EnsureBorder(go, new Color(1f, 0.72f, 0.16f, 0.92f), 1.4f);

        comboText = MenuTheme.CreateText("Text", go.transform, "COMBO x2", 15, FontStyles.Bold, new Color(1f, 0.86f, 0.30f, 1f));
        comboText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(comboText.rectTransform, Vector2.zero, Vector2.one, new Vector2(6f, 8f), new Vector2(-6f, -2f));

        GameObject fillGo = new GameObject("TimerFill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(go.transform, false);
        timerFill = fillGo.GetComponent<Image>();
        if (cachedWhiteSprite == null)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(new[]
            {
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255)
            });
            tex.Apply(false, true);
            cachedWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }
        timerFill.sprite = cachedWhiteSprite;
        timerFill.type = Image.Type.Filled;
        timerFill.fillMethod = Image.FillMethod.Horizontal;
        timerFill.color = new Color(1f, 0.68f, 0.14f, 0.95f);
        timerFill.raycastTarget = false;
        MenuTheme.SetAnchoredRect(timerFill.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(4f, 3f), new Vector2(-4f, 7f));
        badgeRoot.gameObject.SetActive(false);
    }

    private void RefreshVisual()
    {
        if (badgeRoot == null) return;
        bool show = comboCount >= 2;
        badgeRoot.gameObject.SetActive(show);
        if (!show) return;
        badgeRoot.anchoredPosition = new Vector2(0f, GameSettingsService.ArcaneSurvivalMode ? -104f : -64f);

        badgeRoot.localScale = Vector3.one * popScale;
        int pct = Mathf.RoundToInt((RewardMultiplier - 1f) * 100f);
        if (comboText != null)
        {
            comboText.text = GameSettingsService.IsRussian
                ? $"СЕРИЯ x{comboCount}  (+{pct}%)"
                : $"COMBO x{comboCount}  (+{pct}%)";
            comboText.color = comboCount >= 10
                ? new Color(1f, 0.42f, 0.18f, 1f)
                : new Color(1f, 0.86f, 0.30f, 1f);
        }
        if (timerFill != null)
        {
            timerFill.fillAmount = Mathf.Clamp01(timer / ComboWindowSeconds);
        }
    }
}
