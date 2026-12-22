using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Единая палитра и фабрика UI-элементов меню в стиле EquipmentMenu
/// (тёмно-синяя/бирюзовая основа с цветными акцентами секций).
/// Используется как runtime-презентерами, так и редакторным сборщиком префаба.
/// </summary>
internal static class MenuTheme
{
    public static readonly Color DimmerColor = new Color(0.01f, 0.02f, 0.04f, 0.72f);
    public static readonly Color WindowBg = new Color(0.024f, 0.052f, 0.088f, 0.95f);
    public static readonly Color WindowOutline = new Color(0.14f, 0.82f, 0.94f, 0.96f);

    public static readonly Color PrimaryFrameBg = new Color(0.032f, 0.095f, 0.155f, 0.95f);
    public static readonly Color PrimaryFrameOutline = new Color(0.14f, 0.76f, 0.90f, 0.94f);

    public static readonly Color AccentFrameBg = new Color(0.030f, 0.118f, 0.185f, 0.95f);
    public static readonly Color AccentFrameOutline = new Color(0.16f, 0.90f, 1.00f, 0.98f);

    public static readonly Color HeroFrameBg = new Color(0.065f, 0.075f, 0.04f, 0.96f);
    public static readonly Color HeroFrameOutline = new Color(0.96f, 0.84f, 0.28f, 0.95f);

    public static readonly Color StatsFrameBg = new Color(0.055f, 0.082f, 0.12f, 0.96f);
    public static readonly Color StatsFrameOutline = new Color(0.32f, 0.48f, 0.62f, 0.85f);

    public static readonly Color DangerFrameBg = new Color(0.11f, 0.045f, 0.065f, 0.96f);
    public static readonly Color DangerFrameOutline = new Color(0.95f, 0.26f, 0.28f, 0.95f);

    public static readonly Color HeaderStripBg = new Color(0.08f, 0.18f, 0.28f, 0.58f);
    public static readonly Color ChipBg = new Color(0.06f, 0.13f, 0.2f, 0.92f);
    public static readonly Color EmptyChipBg = new Color(0.035f, 0.065f, 0.1f, 0.65f);

    public static readonly Color ButtonBg = new Color(0.08f, 0.16f, 0.22f, 0.98f);
    public static readonly Color ButtonActiveBg = new Color(0.12f, 0.34f, 0.48f, 1f);
    public static readonly Color ButtonOutline = new Color(0.22f, 0.48f, 0.66f, 1f);
    public static readonly Color ButtonHoverTint = new Color(0.14f, 0.28f, 0.38f, 1f);
    public static readonly Color ButtonPressedTint = new Color(0.06f, 0.12f, 0.17f, 1f);

    public static readonly Color DangerButtonBg = new Color(0.22f, 0.07f, 0.08f, 0.98f);
    public static readonly Color DangerButtonOutline = new Color(0.88f, 0.26f, 0.26f, 1f);

    public static readonly Color TitleColor = new Color(0.9f, 0.96f, 1f, 1f);
    public static readonly Color SubtitleColor = new Color(0.58f, 0.8f, 0.96f, 1f);
    public static readonly Color BodyTextColor = new Color(0.84f, 0.92f, 0.98f, 1f);
    public static readonly Color MutedTextColor = new Color(0.66f, 0.78f, 0.88f, 1f);
    public static readonly Color GoldAccentColor = new Color(1f, 0.86f, 0.35f, 1f);

    private static Sprite runtimeSquareSprite;

    public static Sprite GetOrCreateSquareSprite(Sprite preferred = null)
    {
        if (preferred != null)
        {
            return preferred;
        }

        if (!Application.isPlaying)
        {
            return null;
        }

        if (runtimeSquareSprite == null)
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            runtimeSquareSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            runtimeSquareSprite.name = "MenuThemeSquareSprite";
        }

        return runtimeSquareSprite;
    }

    public static RectTransform Stretch(GameObject target)
    {
        RectTransform rect = target.GetComponent<RectTransform>();
        if (rect == null)
        {
            rect = target.AddComponent<RectTransform>();
        }
        return Stretch(rect, Vector2.zero, Vector2.zero);
    }

    public static RectTransform Stretch(RectTransform rect)
    {
        return Stretch(rect, Vector2.zero, Vector2.zero);
    }

    public static RectTransform Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null)
        {
            return null;
        }
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
        return rect;
    }

    public static void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        bool isTopAnchored = Mathf.Approximately(anchorMin.y, anchorMax.y) && Mathf.Approximately(anchorMax.y, 1f);
        rect.offsetMin = new Vector2(offsetMin.x, isTopAnchored ? offsetMax.y : offsetMin.y);
        rect.offsetMax = new Vector2(offsetMax.x, isTopAnchored ? offsetMin.y : offsetMax.y);
    }

    public static Image CreateImage(string name, Transform parent, Color color, Sprite sprite = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return image;
    }

    public static TMP_Text CreateText(string name, Transform parent, string content, int size, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = content;
        text.fontSize = Mathf.Max(12, size);
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        ApplyTextStyle(text, style == FontStyles.Bold && size >= 16);
        text.raycastTarget = false;
        return text;
    }

    private static TMP_FontAsset cachedEveFont;

    public static TMP_FontAsset GetEveFont()
    {
        if (cachedEveFont == null)
        {
            cachedEveFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/EVE_Sans SDF");
        }
        return cachedEveFont;
    }

    public static void ApplyTextStyle(TMP_Text text, bool wideHeaderSpacing = false)
    {
        if (text == null)
        {
            return;
        }

        TMP_FontAsset eveFont = GetEveFont();
        if (eveFont != null && text.font != eveFont)
        {
            text.font = eveFont;
        }

        text.outlineWidth = 0f;
        text.extraPadding = true;
        text.characterSpacing = wideHeaderSpacing ? 0.55f : 0.12f;
    }

    public static Image CreateModalHeader(
        Transform panel,
        out TMP_Text titleText,
        out TMP_Text subtitleText,
        string title,
        string subtitle,
        Color accentColor,
        Sprite sprite = null)
    {
        Image strip = CreateWindowHeaderBar(panel, "WindowHeader", accentColor, sprite);

        titleText = CreateText("Title", panel, title, 25, FontStyles.Bold, TitleColor);
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -12f), new Vector2(-26f, -46f));

        subtitleText = CreateText("Subtitle", panel, subtitle, 13, FontStyles.Bold, SubtitleColor);
        subtitleText.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(subtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(26f, -46f), new Vector2(-26f, -72f));

        return strip;
    }

    public static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        if (target == null)
        {
            return null;
        }

        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    public static UIRectBorder EnsureBorder(GameObject target, Color color, float thickness = 1.5f)
    {
        if (target == null)
        {
            return null;
        }

        Outline oldOutline = target.GetComponent<Outline>();
        if (oldOutline != null)
        {
            oldOutline.enabled = false;
        }

        Transform existing = target.transform.Find("_Border");
        GameObject borderGo;
        if (existing != null)
        {
            borderGo = existing.gameObject;
        }
        else
        {
            borderGo = new GameObject("_Border", typeof(RectTransform), typeof(UIRectBorder), typeof(LayoutElement));
            borderGo.transform.SetParent(target.transform, false);
        }

        LayoutElement le = GetOrAddComponent<LayoutElement>(borderGo);
        le.ignoreLayout = true;

        RectTransform rect = Stretch(borderGo);
        rect.SetAsLastSibling();

        UIRectBorder border = GetOrAddComponent<UIRectBorder>(borderGo);
        border.color = color;
        border.Thickness = thickness;
        border.raycastTarget = false;
        return border;
    }

    public static Outline EnsureOutline(GameObject target, Color color, float thickness = 1.5f)
    {
        if (target == null)
        {
            return null;
        }

        Outline outline = target.GetComponent<Outline>();
        if (outline == null)
        {
            outline = target.AddComponent<Outline>();
        }
        outline.effectColor = color;
        outline.effectDistance = new Vector2(thickness, -thickness);
        return outline;
    }

    public static RectTransform CreateFrame(Transform parent, string name, Color bgColor, Color outlineColor, Sprite sprite = null)
    {
        Image image = CreateImage(name, parent, bgColor, sprite);
        EnsureBorder(image.gameObject, outlineColor, 1.5f);
        return image.rectTransform;
    }

    public static TMP_Text CreateFrameHeader(Transform frame, string labelText, Color? color = null)
    {
        Color accent = color ?? SubtitleColor;
        Image strip = CreateImage("HeaderStrip", frame, new Color(accent.r, accent.g, accent.b, 0.12f), null);
        strip.raycastTarget = false;
        SetAnchoredRect(strip.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -31f));

        Image line = CreateImage("HeaderLine", frame, new Color(accent.r, accent.g, accent.b, 0.55f), null);
        line.raycastTarget = false;
        SetAnchoredRect(line.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -31f), new Vector2(-1f, -32.5f));

        TMP_Text label = CreateText("Label", frame, labelText, 13, FontStyles.Bold, accent);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -4f), new Vector2(-14f, -29f));
        return label;
    }

    internal sealed class ChoiceCardView
    {
        public RectTransform Rect;
        public Image Background;
        public UIRectBorder Border;
        public Button Button;
        public Image TopStrip;
        public TMP_Text TagText;
        public TMP_Text BadgeText;
        public TMP_Text TitleText;
        public TMP_Text StatText;
        public TMP_Text DescriptionText;
        public TMP_Text ActionText;
    }

    public static ChoiceCardView CreateChoiceCard(
        Transform parent,
        string name,
        int hotkeyNumber,
        bool includeStatLine,
        UnityAction onClick)
    {
        GameObject cardObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        cardObject.transform.SetParent(parent, false);

        LayoutElement layoutElement = cardObject.GetComponent<LayoutElement>();
        layoutElement.flexibleWidth = 1f;
        layoutElement.flexibleHeight = 1f;
        layoutElement.minWidth = 220f;

        Image cardBg = cardObject.GetComponent<Image>();
        cardBg.color = PrimaryFrameBg;
        cardBg.raycastTarget = true;

        UIRectBorder border = EnsureBorder(cardObject, PrimaryFrameOutline, 1.5f);

        Button button = cardObject.GetComponent<Button>();
        ConfigureButtonStyle(button, cardBg);
        EnsureButtonAnimator(cardObject);
        if (onClick != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }

        RectTransform cardRect = cardObject.GetComponent<RectTransform>();

        Image strip = CreateImage("TopStrip", cardRect, HeaderStripBg);
        strip.raycastTarget = false;
        SetAnchoredRect(strip.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -39f));

        Image divider = CreateImage("Divider", cardRect, PrimaryFrameOutline);
        divider.raycastTarget = false;
        SetAnchoredRect(divider.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -39f), new Vector2(-1f, -41f));

        TMP_Text tagText = CreateText("Tag", strip.rectTransform, "[SYSTEM]", 12, FontStyles.Bold, SubtitleColor);
        tagText.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchoredRect(tagText.rectTransform, new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(12f, 2f), new Vector2(-4f, -2f));

        TMP_Text badgeText = CreateText("Hotkey", strip.rectTransform, $"[{hotkeyNumber}]", 12, FontStyles.Bold, GoldAccentColor);
        badgeText.alignment = TextAlignmentOptions.MidlineRight;
        SetAnchoredRect(badgeText.rectTransform, new Vector2(0.68f, 0f), new Vector2(1f, 1f), new Vector2(4f, 2f), new Vector2(-12f, -2f));

        TMP_Text titleText = CreateText("Label", cardRect, string.Empty, 19, FontStyles.Bold, TitleColor);
        titleText.alignment = TextAlignmentOptions.TopLeft;
        titleText.textWrappingMode = TextWrappingModes.Normal;
        SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -50f), new Vector2(-16f, -110f));

        TMP_Text statText = null;
        float descTop = 116f;
        if (includeStatLine)
        {
            statText = CreateText("StatHighlight", cardRect, string.Empty, 14, FontStyles.Bold, GoldAccentColor);
            statText.alignment = TextAlignmentOptions.MidlineLeft;
            SetAnchoredRect(statText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -112f), new Vector2(-16f, -138f));
            descTop = 144f;
        }

        TMP_Text descriptionText = CreateText("Description", cardRect, string.Empty, 13, FontStyles.Normal, BodyTextColor);
        descriptionText.alignment = TextAlignmentOptions.TopLeft;
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        SetAnchoredRect(descriptionText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 64f), new Vector2(-16f, -descTop));

        Image actionPill = CreateImage("ActionPill", cardRect, ChipBg);
        actionPill.raycastTarget = false;
        SetAnchoredRect(actionPill.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 14f), new Vector2(-16f, 50f));
        EnsureBorder(actionPill.gameObject, AccentFrameOutline, 1.2f);

        TMP_Text actionText = CreateText("ActionLabel", actionPill.rectTransform, "SELECT", 13, FontStyles.Bold, TitleColor);
        actionText.alignment = TextAlignmentOptions.Center;
        Stretch(actionText.rectTransform, new Vector2(6f, 2f), new Vector2(-6f, -2f));

        return new ChoiceCardView
        {
            Rect = cardRect,
            Background = cardBg,
            Border = border,
            Button = button,
            TopStrip = strip,
            TagText = tagText,
            BadgeText = badgeText,
            TitleText = titleText,
            StatText = statText,
            DescriptionText = descriptionText,
            ActionText = actionText
        };
    }

    public static void ApplyChoiceCardTheme(
        ChoiceCardView card,
        Color frameBg,
        Color outlineColor,
        Color stripBg)
    {
        if (card == null)
        {
            return;
        }

        if (card.Background != null) card.Background.color = frameBg;
        if (card.Border != null) card.Border.color = outlineColor;
        if (card.TopStrip != null) card.TopStrip.color = stripBg;
        if (card.TagText != null) card.TagText.color = outlineColor;
    }

    public static Image CreateWindowHeaderBar(Transform panel, string name, Color accentColor, Sprite sprite = null)
    {
        Image strip = CreateImage(name, panel, new Color(accentColor.r, accentColor.g, accentColor.b, 0.14f), sprite);
        strip.raycastTarget = false;
        SetAnchoredRect(strip.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -78f));

        Image line = CreateImage(name + "_Line", panel, new Color(accentColor.r, accentColor.g, accentColor.b, 0.65f), sprite);
        line.raycastTarget = false;
        SetAnchoredRect(line.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, -78f), new Vector2(-1f, -80f));
        return strip;
    }

    public static UiButtonView CreateButton(
        Transform parent,
        string id,
        string labelText,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 size,
        Sprite sprite = null,
        bool isDanger = false,
        int fontSize = 18)
    {
        Color bg = isDanger ? DangerButtonBg : ButtonBg;
        Color outline = isDanger ? DangerButtonOutline : ButtonOutline;

        Image image = CreateImage(id, parent, bg, sprite);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
        EnsureBorder(image.gameObject, outline, 1.4f);

        Button button = image.gameObject.AddComponent<Button>();
        ConfigureButtonStyle(button, image);
        EnsureButtonAnimator(image.gameObject);

        TMP_Text label = CreateText("Label", image.transform, labelText, fontSize, FontStyles.Bold, TitleColor);
        label.alignment = TextAlignmentOptions.Center;
        SetAnchoredRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f));

        return new UiButtonView
        {
            Id = id,
            Rect = rect,
            Background = image,
            Label = label
        };
    }

    public static UiButtonView BindButton(Transform buttonTransform, string id, UnityAction onClick = null)
    {
        if (buttonTransform == null)
        {
            return null;
        }

        Image bg = buttonTransform.GetComponent<Image>();
        Button button = buttonTransform.GetComponent<Button>();
        if (button == null)
        {
            button = buttonTransform.gameObject.AddComponent<Button>();
        }

        ConfigureButtonStyle(button, bg);
        EnsureButtonAnimator(buttonTransform.gameObject);
        NormalizeAuthoredRect(buttonTransform.GetComponent<RectTransform>());

        if (onClick != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }

        Transform labelTransform = buttonTransform.Find("Label");
        TMP_Text label = labelTransform != null ? labelTransform.GetComponent<TMP_Text>() : buttonTransform.GetComponentInChildren<TMP_Text>(true);

        return new UiButtonView
        {
            Id = id,
            Rect = buttonTransform.GetComponent<RectTransform>(),
            Background = bg,
            Label = label
        };
    }

    public static void RebindClick(UiButtonView view, UnityAction onClick)
    {
        if (view == null || view.Rect == null)
        {
            return;
        }

        Button button = view.Rect.GetComponent<Button>();
        if (button == null)
        {
            button = view.Rect.gameObject.AddComponent<Button>();
            ConfigureButtonStyle(button, view.Background);
        }

        button.onClick.RemoveAllListeners();
        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }
    }

    public static Slider CreateSlider(Transform parent, string name, Sprite sprite = null)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Slider));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(280f, 28f);

        Image background = CreateImage("Background", root.transform, new Color(0.08f, 0.13f, 0.18f, 1f), sprite);
        EnsureOutline(background.gameObject, StatsFrameOutline, 1f);
        SetAnchoredRect(background.rectTransform, new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        SetAnchoredRect(fillArea.GetComponent<RectTransform>(), new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Vector2(4f, 0f), new Vector2(-4f, 0f));

        Image fill = CreateImage("Fill", fillArea.transform, AccentFrameOutline, sprite);
        SetAnchoredRect(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        SetAnchoredRect(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, 0f));

        Image handle = CreateImage("Handle", handleArea.transform, TitleColor, sprite);
        handle.rectTransform.sizeDelta = new Vector2(18f, 26f);
        EnsureOutline(handle.gameObject, AccentFrameOutline, 1f);

        Slider slider = root.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }

    public static void ConfigureButtonStyle(Button button, Graphic targetGraphic)
    {
        if (button == null)
        {
            return;
        }

        if (targetGraphic != null)
        {
            button.targetGraphic = targetGraphic;
        }

        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.18f, 1.24f, 1.3f, 1f);
        colors.pressedColor = new Color(0.78f, 0.86f, 0.94f, 1f);
        colors.selectedColor = new Color(1.12f, 1.18f, 1.24f, 1f);
        colors.disabledColor = new Color(0.55f, 0.58f, 0.62f, 0.65f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    public static void UpdateToggleButtonVisual(UiButtonView button, bool active, Color accentColor, bool isDanger = false)
    {
        if (button == null)
        {
            return;
        }

        Color idleBg = isDanger ? DangerButtonBg : ButtonBg;
        Color idleOutline = isDanger ? DangerButtonOutline : ButtonOutline;

        if (button.Background != null)
        {
            button.Background.color = active
                ? Color.Lerp(idleBg, accentColor, 0.48f)
                : idleBg;
            Transform borderTf = button.Background.transform.Find("_Border");
            UIRectBorder border = borderTf != null ? borderTf.GetComponent<UIRectBorder>() : null;
            if (border != null)
            {
                border.color = active ? accentColor : idleOutline;
            }
            Outline outline = button.Background.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = active ? accentColor : idleOutline;
            }
        }

        if (button.Label != null)
        {
            button.Label.color = active ? Color.white : BodyTextColor;
        }
    }

    public static void EnsureButtonAnimator(GameObject target)
    {
        if (target != null && target.GetComponent<UIButtonScaleAnimator>() == null)
        {
            target.AddComponent<UIButtonScaleAnimator>();
        }
    }

    public static void ClearChildren(Transform root)
    {
        if (root == null)
        {
            return;
        }

        for (int i = root.childCount - 1; i >= 0; i--)
        {
            GameObject child = root.GetChild(i).gameObject;
            if (Application.isPlaying)
            {
                // Отсоединяем сразу, чтобы Find(...) в том же кадре не находил удаляемый объект.
                child.transform.SetParent(null, false);
                Object.Destroy(child);
            }
            else
            {
                Object.DestroyImmediate(child);
            }
        }
    }

    public static MenuPanelAnimator AttachPanelAnimation(GameObject panelObject, Transform staggerContainer = null)
    {
        if (panelObject == null)
        {
            return null;
        }

        MenuPanelAnimator anim = panelObject.GetComponent<MenuPanelAnimator>();
        if (anim == null)
        {
            anim = panelObject.AddComponent<MenuPanelAnimator>();
        }

        if (staggerContainer != null)
        {
            anim.SetStaggerContainer(staggerContainer);
        }

        return anim;
    }

    public static void BringToFront(Transform panelTransform)
    {
        if (panelTransform == null)
        {
            return;
        }

        if (panelTransform.parent != null && panelTransform.parent.name == "UnifiedGameMenu")
        {
            panelTransform.parent.SetAsLastSibling();
        }

        panelTransform.SetAsLastSibling();
    }

    public static Transform FindUiPanel(Transform uiRoot, string panelName)
    {
        if (uiRoot == null || string.IsNullOrEmpty(panelName))
        {
            return null;
        }

        Transform direct = uiRoot.Find(panelName);
        if (direct != null)
        {
            return direct;
        }

        Transform unified = uiRoot.Find("UnifiedGameMenu/" + panelName);
        if (unified != null)
        {
            return unified;
        }

        for (int i = 0; i < uiRoot.childCount; i++)
        {
            Transform child = uiRoot.GetChild(i);
            if (child == null)
            {
                continue;
            }

            Transform nested = child.Find(panelName);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    public static void PositionTooltipSmart(RectTransform tooltipRect, RectTransform sourceRect, float margin = 12f)
    {
        if (tooltipRect == null || sourceRect == null)
        {
            return;
        }

        RectTransform parentRect = tooltipRect.parent as RectTransform;
        if (parentRect == null)
        {
            return;
        }

        Canvas canvas = parentRect.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] corners = new Vector3[4];
        sourceRect.GetWorldCorners(corners);

        Vector2 blScreen = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        Vector2 trScreen = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, blScreen, camera, out Vector2 blLocal) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, trScreen, camera, out Vector2 trLocal))
        {
            return;
        }

        tooltipRect.anchorMin = new Vector2(0f, 1f);
        tooltipRect.anchorMax = new Vector2(0f, 1f);
        tooltipRect.pivot = new Vector2(0f, 1f);

        Rect bounds = parentRect.rect;
        Vector2 topLeft = new Vector2(bounds.xMin, bounds.yMax);
        Vector2 slotBl = blLocal - topLeft;
        Vector2 slotTr = trLocal - topLeft;
        Vector2 size = tooltipRect.sizeDelta;

        float rightX = slotTr.x + margin;
        float leftX = slotBl.x - size.x - margin;
        float posX;
        if (rightX + size.x <= bounds.width - 8f)
        {
            posX = rightX;
        }
        else if (leftX >= 8f)
        {
            posX = leftX;
        }
        else
        {
            float spaceRight = bounds.width - slotTr.x;
            float spaceLeft = slotBl.x;
            posX = spaceRight >= spaceLeft ? rightX : leftX;
        }

        float minY = Mathf.Min(-8f, -bounds.height + size.y + 8f);
        float maxX = Mathf.Max(8f, bounds.width - size.x - 8f);
        posX = Mathf.Clamp(posX, 8f, maxX);

        // Если по X тултип всё же пересекает слот, сдвигаем строго под или над слотом.
        bool overlapsX = posX < slotTr.x + 4f && posX + size.x > slotBl.x - 4f;
        float posY = slotTr.y;
        if (overlapsX)
        {
            float belowY = slotBl.y - 10f;
            float aboveY = slotTr.y + size.y + 10f;
            if (belowY - size.y >= -bounds.height + 8f)
            {
                posY = belowY;
            }
            else if (aboveY <= -8f)
            {
                posY = aboveY;
            }
        }

        posY = Mathf.Clamp(posY, minY, -8f);
        tooltipRect.anchoredPosition = new Vector2(posX, posY);
    }

    public static bool NormalizeAuthoredRect(RectTransform rect)
    {
        if (rect == null)
        {
            return false;
        }

        Vector2 anchorMin = rect.anchorMin;
        Vector2 anchorMax = rect.anchorMax;
        bool changed = false;

        if (anchorMin.x > anchorMax.x)
        {
            float tmp = anchorMin.x;
            anchorMin.x = anchorMax.x;
            anchorMax.x = tmp;
            changed = true;
        }

        if (anchorMin.y > anchorMax.y)
        {
            float tmp = anchorMin.y;
            anchorMin.y = anchorMax.y;
            anchorMax.y = tmp;
            changed = true;
        }

        if (changed)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
        }

        return changed;
    }
}
