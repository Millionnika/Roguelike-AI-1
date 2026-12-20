using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Единый экран поражения в стиле EquipmentMenu (красно-тревожная рамка внутри тёмной панели).
/// </summary>
[DisallowMultipleComponent]
public sealed class GameOverPresenter : MonoBehaviour
{
    [Header("Экран поражения")]
    [Tooltip("Корневой объект панели поражения. Если не назначен, presenter создаст runtime-панель.")]
    [SerializeField] private GameObject panelObject;

    private UiButtonView retryButtonView;
    private UiButtonView menuButtonView;
    private UiButtonView exitButtonView;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private Func<string, string> localize;
    private Sprite squareSprite;

    public Action OnRetry;
    public Action OnReturnToMenuRequested;
    public Action OnExitRequested;

    public bool IsVisible => panelObject != null && panelObject.activeSelf;

    public void Initialize(Func<string, string> localizeCallback)
    {
        localize = localizeCallback;
    }

    public void Bind(Transform uiRoot)
    {
        squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        Transform root = MenuTheme.FindUiPanel(uiRoot, "GameOverPanel");
        if (root == null && panelObject != null)
        {
            root = panelObject.transform;
        }

        if (root == null)
        {
            Build(uiRoot, null, null, squareSprite);
            return;
        }

        panelObject = root.gameObject;
        Transform content = root.Find("Content");
        bool isUnified = content != null && content.Find("DangerFrame") != null;

        if (!isUnified)
        {
            RebuildInsideRoot(root);
        }
        else
        {
            Transform frame = content.Find("DangerFrame");
            titleText = FindText(frame, "Title");
            subtitleText = FindText(frame, "Subtitle");
            retryButtonView = MenuTheme.BindButton(frame.Find("gameover_retry"), "gameover_retry", () => OnRetry?.Invoke());
            menuButtonView = MenuTheme.BindButton(frame.Find("gameover_menu"), "gameover_menu", () => OnReturnToMenuRequested?.Invoke());
            exitButtonView = MenuTheme.BindButton(frame.Find("gameover_exit"), "gameover_exit", () => OnExitRequested?.Invoke());
        }

        Hide();
    }

    internal void Build(Transform parent, ISpaceCombatUiFactory uiFactory, Font uiFont, Sprite squareSprite)
    {
        if (panelObject != null || parent == null)
        {
            return;
        }

        this.squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        panelObject = new GameObject("GameOverPanel", typeof(RectTransform));
        panelObject.transform.SetParent(parent, false);
        MenuTheme.Stretch(panelObject);

        RebuildInsideRoot(panelObject.transform);
        Hide();
    }

    public void RefreshLocalizedTexts()
    {
        if (titleText != null) titleText.text = Localize("status_gameover");
        if (subtitleText != null) subtitleText.text = Localize("gameover_subtitle");
        if (retryButtonView != null && retryButtonView.Label != null) retryButtonView.Label.text = Localize("retry");
        if (menuButtonView != null && menuButtonView.Label != null) menuButtonView.Label.text = Localize("pause_to_menu");
        if (exitButtonView != null && exitButtonView.Label != null) exitButtonView.Label.text = Localize("menu_exit");
    }

    public void Show()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(true);
            MenuTheme.BringToFront(panelObject.transform);
        }
        RefreshLocalizedTexts();
    }

    public void Hide()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(false);
        }
    }

    private void RebuildInsideRoot(Transform root)
    {
        if (root == null) return;
        MenuTheme.ClearChildren(root);
        Sprite sprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);

        Image dim = MenuTheme.CreateImage("Dimmer", root, MenuTheme.DimmerColor, sprite);
        MenuTheme.Stretch(dim.gameObject);

        Image panel = MenuTheme.CreateImage("Content", root, MenuTheme.WindowBg, sprite);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(460f, 360f);
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.DangerFrameOutline, 1.8f);

        RectTransform frame = MenuTheme.CreateFrame(panel.transform, "DangerFrame", MenuTheme.DangerFrameBg, MenuTheme.DangerFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(frame, Vector2.zero, Vector2.one, new Vector2(18f, 18f), new Vector2(-18f, -18f));

        titleText = MenuTheme.CreateText("Title", frame, Localize("status_gameover"), 28, FontStyles.Bold, new Color(1f, 0.42f, 0.36f, 1f));
        titleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -18f), new Vector2(-16f, -56f));

        subtitleText = MenuTheme.CreateText("Subtitle", frame, Localize("gameover_subtitle"), 14, FontStyles.Normal, MenuTheme.BodyTextColor);
        subtitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(subtitleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -58f), new Vector2(-16f, -84f));

        retryButtonView = MenuTheme.CreateButton(frame, "gameover_retry", Localize("retry"), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(300f, 48f), sprite, false, 18);
        MenuTheme.RebindClick(retryButtonView, () => OnRetry?.Invoke());

        menuButtonView = MenuTheme.CreateButton(frame, "gameover_menu", Localize("pause_to_menu"), new Vector2(0.5f, 1f), new Vector2(0f, -192f), new Vector2(300f, 48f), sprite, false, 18);
        MenuTheme.RebindClick(menuButtonView, () => OnReturnToMenuRequested?.Invoke());

        exitButtonView = MenuTheme.CreateButton(frame, "gameover_exit", Localize("menu_exit"), new Vector2(0.5f, 1f), new Vector2(0f, -254f), new Vector2(300f, 48f), sprite, true, 18);
        MenuTheme.RebindClick(exitButtonView, () => OnExitRequested?.Invoke());

        MenuTheme.AttachPanelAnimation(panel.gameObject);
    }

    private string Localize(string key)
    {
        return localize != null ? localize(key) : key;
    }

    private static TMP_Text FindText(Transform root, string path)
    {
        Transform child = root != null ? root.Find(path) : null;
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

}
