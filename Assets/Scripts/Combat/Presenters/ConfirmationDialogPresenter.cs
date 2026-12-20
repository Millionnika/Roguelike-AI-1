using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Единое модальное окно подтверждения в стиле EquipmentMenu.
/// Работает через стандартные Button.onClick и работает как в MainMenuScene, так и в GameScene.
/// </summary>
[DisallowMultipleComponent]
public sealed class ConfirmationDialogPresenter : MonoBehaviour
{
    [Header("Диалог подтверждения")]
    [Tooltip("Корневой объект панели подтверждения. Если не назначен, presenter создаст runtime-панель.")]
    [SerializeField] private GameObject panelObject;
    [Tooltip("Текст заголовка окна подтверждения.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Основной текст вопроса в окне подтверждения.")]
    [SerializeField] private TMP_Text bodyText;

    private UiButtonView yesButtonView;
    private UiButtonView noButtonView;
    private Action onYes;
    private Action onNo;
    private Func<string, string> localize;
    private Sprite squareSprite;

    public bool IsVisible => panelObject != null && panelObject.activeSelf;

    public void Initialize(Func<string, string> localizeCallback)
    {
        localize = localizeCallback;
    }

    public void Bind(Transform uiRoot)
    {
        squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        Transform root = MenuTheme.FindUiPanel(uiRoot, "ConfirmationPanel");
        if (root == null && panelObject != null)
        {
            root = panelObject.transform;
        }

        if (root == null)
        {
            return;
        }

        panelObject = root.gameObject;
        Transform panel = root.Find("Panel");
        Transform frame = panel != null ? panel.Find("ConfirmFrame") : null;
        if (frame == null)
        {
            RebuildInsideRoot(root);
        }
        else
        {
            titleText = FindText(frame, "Title");
            bodyText = FindText(frame, "Body");
            yesButtonView = MenuTheme.BindButton(frame.Find("confirm_yes"), "confirm_yes", ConfirmYes);
            noButtonView = MenuTheme.BindButton(frame.Find("confirm_no"), "confirm_no", ConfirmNo);
        }

        Hide();
    }

    internal void Build(Transform parent, ISpaceCombatUiFactory uiFactory, Font uiFont, Sprite squareSprite)
    {
        this.squareSprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);
        if (panelObject != null || parent == null)
        {
            return;
        }

        panelObject = new GameObject("ConfirmationPanel", typeof(RectTransform));
        panelObject.transform.SetParent(parent, false);
        MenuTheme.Stretch(panelObject);

        RebuildInsideRoot(panelObject.transform);
        Hide();
    }

    public void RefreshLocalizedTexts()
    {
        if (titleText != null) titleText.text = Localize("confirm_title");
        if (yesButtonView != null && yesButtonView.Label != null) yesButtonView.Label.text = Localize("confirm_yes");
        if (noButtonView != null && noButtonView.Label != null) noButtonView.Label.text = Localize("confirm_no");
    }

    public void Show(string title, string body, Action yesCallback, Action noCallback)
    {
        onYes = yesCallback;
        onNo = noCallback;
        RefreshLocalizedTexts();
        if (titleText != null) titleText.text = string.IsNullOrEmpty(title) ? Localize("confirm_title") : title;
        if (bodyText != null) bodyText.text = body ?? string.Empty;
        if (panelObject != null)
        {
            panelObject.SetActive(true);
            MenuTheme.BringToFront(panelObject.transform);
        }
    }

    public void Hide()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(false);
        }
    }

    public void CancelFromKeyboard()
    {
        if (!IsVisible)
        {
            return;
        }

        ConfirmNo();
    }

    private void ConfirmYes()
    {
        Hide();
        onYes?.Invoke();
    }

    private void ConfirmNo()
    {
        Hide();
        onNo?.Invoke();
    }

    private void RebuildInsideRoot(Transform root)
    {
        if (root == null) return;
        MenuTheme.ClearChildren(root);
        Sprite sprite = MenuTheme.GetOrCreateSquareSprite(squareSprite);

        Image dim = MenuTheme.CreateImage("Dimmer", root, new Color(0f, 0f, 0f, 0.68f), sprite);
        MenuTheme.Stretch(dim.gameObject);

        Image panel = MenuTheme.CreateImage("Panel", root, MenuTheme.WindowBg, sprite);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(480f, 250f);
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.WindowOutline, 1.8f);

        RectTransform frame = MenuTheme.CreateFrame(panel.transform, "ConfirmFrame", MenuTheme.PrimaryFrameBg, MenuTheme.PrimaryFrameOutline, sprite);
        MenuTheme.SetAnchoredRect(frame, Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -16f));

        titleText = MenuTheme.CreateText("Title", frame, Localize("confirm_title"), 24, FontStyles.Bold, MenuTheme.TitleColor);
        titleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -16f), new Vector2(-16f, -52f));

        bodyText = MenuTheme.CreateText("Body", frame, string.Empty, 16, FontStyles.Normal, MenuTheme.BodyTextColor);
        bodyText.alignment = TextAlignmentOptions.Center;
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        MenuTheme.SetAnchoredRect(bodyText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -58f), new Vector2(-20f, -132f));

        yesButtonView = MenuTheme.CreateButton(frame, "confirm_yes", Localize("confirm_yes"), new Vector2(0.5f, 0f), new Vector2(-94f, 42f), new Vector2(160f, 46f), sprite, true, 17);
        MenuTheme.RebindClick(yesButtonView, ConfirmYes);

        noButtonView = MenuTheme.CreateButton(frame, "confirm_no", Localize("confirm_no"), new Vector2(0.5f, 0f), new Vector2(94f, 42f), new Vector2(160f, 46f), sprite, false, 17);
        MenuTheme.RebindClick(noButtonView, ConfirmNo);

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
