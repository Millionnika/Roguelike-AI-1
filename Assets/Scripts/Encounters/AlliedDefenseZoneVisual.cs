using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AlliedDefenseZoneVisual : MonoBehaviour
{
    [Header("Физические ссылки зоны")]
    [SerializeField] private SpriteRenderer fillRenderer;
    [SerializeField] private SpriteRenderer ringRenderer;
    [SerializeField] private TMP_Text rescueText;
    [SerializeField] private TMP_Text timerText;

    [Header("Размер и цвета")]
    [SerializeField, Min(0.1f)] private float radius = 7.5f;
    [SerializeField] private Color inactiveFillColor = new Color(0.1f, 0.8f, 0.42f, 0.10f);
    [SerializeField] private Color activeFillColor = new Color(0.2f, 1f, 0.55f, 0.24f);
    [SerializeField] private Color ringColor = new Color(0.2f, 1f, 0.55f, 0.8f);
    [SerializeField] private Color warningRingColor = new Color(1f, 0.62f, 0.18f, 0.9f);
    [SerializeField] private Color completedRingColor = new Color(0.35f, 0.95f, 1f, 0.95f);
    [SerializeField, Min(0.01f)] private float pulseSpeed = 2.4f;
    [SerializeField, Min(0.01f)] private float pulseAmount = 0.06f;

    private float duration = 1f;
    private float progress;
    private float remaining;
    private bool playerInside;
    private bool completed;

    public float Radius => radius;

    public void Configure(float zoneRadius, float rescueDuration)
    {
        radius = Mathf.Max(0.1f, zoneRadius);
        duration = Mathf.Max(0.1f, rescueDuration);
        ApplyScale();
        RefreshVisual();
    }

    public void SetProgress(float progress01, float remainingSeconds, bool isPlayerInside, bool isCompleted)
    {
        progress = Mathf.Clamp01(progress01);
        remaining = Mathf.Max(0f, remainingSeconds);
        playerInside = isPlayerInside;
        completed = isCompleted;
        RefreshVisual();
    }

    private void Awake()
    {
        ApplyScale();
        RefreshVisual();
    }

    private void Update()
    {
        if (ringRenderer == null || completed)
        {
            return;
        }

        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        ringRenderer.transform.localScale = Vector3.one * pulse;
    }

    private void ApplyScale()
    {
        transform.localScale = Vector3.one * (radius * 2f);
    }

    private void RefreshVisual()
    {
        if (fillRenderer != null)
        {
            fillRenderer.color = playerInside || completed ? activeFillColor : inactiveFillColor;
        }

        if (ringRenderer != null)
        {
            ringRenderer.color = completed
                ? completedRingColor
                : playerInside
                    ? ringColor
                    : warningRingColor;
        }

        if (rescueText != null)
        {
            rescueText.text = completed
                ? "ЭКИПАЖ ЭВАКУИРОВАН"
                : $"СПАСЕНИЕ ЭКИПАЖА\n{Mathf.RoundToInt(progress * 100f)}%";
            rescueText.color = completed ? completedRingColor : (playerInside ? Color.white : warningRingColor);
        }

        if (timerText != null)
        {
            timerText.text = completed
                ? "ЗАВЕРШЕНО"
                : playerInside
                    ? $"ОСТАЛОСЬ {remaining:0.0} СЕК"
                    : "ВОЙДИТЕ В ЗОНУ";
            timerText.color = completed ? completedRingColor : Color.white;
        }
    }

    private void OnValidate()
    {
        radius = Mathf.Max(0.1f, radius);
        pulseSpeed = Mathf.Max(0.01f, pulseSpeed);
        pulseAmount = Mathf.Max(0.01f, pulseAmount);
        ApplyScale();
    }
}
