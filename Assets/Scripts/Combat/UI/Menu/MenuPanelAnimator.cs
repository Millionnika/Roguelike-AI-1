using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Плавная анимация появления модальных панелей и карточек (fade + ease-out scale)
/// на unscaledDeltaTime, чтобы анимация работала даже при Time.timeScale = 0.
/// </summary>
[DisallowMultipleComponent]
public sealed class MenuPanelAnimator : MonoBehaviour
{
    [SerializeField, Range(0.08f, 0.5f)] private float panelDuration = 0.18f;
    [SerializeField, Range(0.75f, 0.99f)] private float startScale = 0.93f;
    [SerializeField] private Transform staggeredCardsContainer;
    [SerializeField, Range(0.01f, 0.15f)] private float cardStaggerDelay = 0.045f;
    [SerializeField, Range(0.08f, 0.4f)] private float cardDuration = 0.18f;

    private readonly List<CardEntry> cardEntries = new List<CardEntry>();
    private CanvasGroup panelCanvasGroup;
    private float elapsed;
    private bool animating;

    private struct CardEntry
    {
        public Transform Transform;
        public CanvasGroup Group;
        public float Delay;
    }

    public void SetStaggerContainer(Transform container)
    {
        staggeredCardsContainer = container;
    }

    public void PlayShow()
    {
        if (!Application.isPlaying || !gameObject.activeInHierarchy)
        {
            return;
        }

        if (panelCanvasGroup == null)
        {
            panelCanvasGroup = MenuTheme.GetOrAddComponent<CanvasGroup>(gameObject);
        }

        elapsed = 0f;
        animating = true;
        panelCanvasGroup.alpha = 0f;
        transform.localScale = Vector3.one * startScale;
        PrepareCards();
    }

    private void Awake()
    {
        panelCanvasGroup = GetComponent<CanvasGroup>();
        if (panelCanvasGroup == null)
        {
            panelCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (panelCanvasGroup == null)
        {
            panelCanvasGroup = MenuTheme.GetOrAddComponent<CanvasGroup>(gameObject);
        }

        elapsed = 0f;
        animating = true;
        panelCanvasGroup.alpha = 0f;
        transform.localScale = Vector3.one * startScale;

        PrepareCards();
    }

    private void OnDisable()
    {
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 1f;
        }
        transform.localScale = Vector3.one;
        ResetCardsVisual();
        animating = false;
    }

    private void Update()
    {
        if (!animating || !Application.isPlaying)
        {
            return;
        }

        elapsed += Mathf.Min(0.05f, Time.unscaledDeltaTime);
        float panelT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, panelDuration));
        float easedPanel = EaseOutBack(panelT);
        float alphaPanel = EaseOutCubic(panelT);

        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = alphaPanel;
        }
        transform.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, easedPanel);

        bool allCardsDone = true;
        for (int i = 0; i < cardEntries.Count; i++)
        {
            CardEntry card = cardEntries[i];
            if (card.Transform == null || !card.Transform.gameObject.activeInHierarchy)
            {
                continue;
            }

            float localTime = elapsed - card.Delay;
            if (localTime < 0f)
            {
                allCardsDone = false;
                if (card.Group != null) card.Group.alpha = 0f;
                card.Transform.localScale = Vector3.one * 0.88f;
                continue;
            }

            float t = Mathf.Clamp01(localTime / Mathf.Max(0.01f, cardDuration));
            if (t < 1f)
            {
                allCardsDone = false;
            }

            if (card.Group != null)
            {
                card.Group.alpha = EaseOutCubic(t);
            }
            card.Transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.88f, 1f, EaseOutBack(t));
        }

        if (panelT >= 1f && allCardsDone)
        {
            animating = false;
            if (panelCanvasGroup != null) panelCanvasGroup.alpha = 1f;
            transform.localScale = Vector3.one;
            ResetCardsVisual();
        }
    }

    private void PrepareCards()
    {
        cardEntries.Clear();
        if (staggeredCardsContainer == null)
        {
            return;
        }

        int activeIndex = 0;
        for (int i = 0; i < staggeredCardsContainer.childCount; i++)
        {
            Transform child = staggeredCardsContainer.GetChild(i);
            if (child == null || !child.gameObject.activeSelf)
            {
                continue;
            }

            CanvasGroup cg = MenuTheme.GetOrAddComponent<CanvasGroup>(child.gameObject);
            cg.alpha = 0f;
            child.localScale = Vector3.one * 0.88f;

            cardEntries.Add(new CardEntry
            {
                Transform = child,
                Group = cg,
                Delay = 0.04f + activeIndex * cardStaggerDelay
            });
            activeIndex++;
        }
    }

    private void ResetCardsVisual()
    {
        for (int i = 0; i < cardEntries.Count; i++)
        {
            CardEntry card = cardEntries[i];
            if (card.Group != null) card.Group.alpha = 1f;
            if (card.Transform != null) card.Transform.localScale = Vector3.one;
        }
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - Mathf.Clamp01(t);
        return 1f - inv * inv * inv;
    }

    private static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.4f;
        const float c3 = c1 + 1f;
        float tm1 = t - 1f;
        return 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
    }
}
