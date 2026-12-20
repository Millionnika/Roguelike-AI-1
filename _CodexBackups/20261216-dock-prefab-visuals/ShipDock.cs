using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Док (верфь / порт) рядом с базой: визуальная стыковочная зона, где появляется корабль
/// и игрок меняет корпус/снаряжение по клавише E.
/// </summary>
[DisallowMultipleComponent]
public sealed class ShipDock : MonoBehaviour
{
    [Tooltip("Радиус, в котором работает док.")]
    [Min(0.5f)] [SerializeField] private float interactionRadius = 4f;
    [Tooltip("Спрайт стыковочной платформы дока (можно назначить в префабе).")]
    [SerializeField] private Sprite dockPlatformSprite;

    private static readonly Color IdleRingColor = new Color(0.18f, 0.72f, 0.96f, 0.55f);
    private static readonly Color ActiveRingColor = new Color(0.28f, 0.95f, 0.65f, 0.90f);
    private static Material sharedLineMaterial;
    private static Sprite sharedPadSprite;

    private SpaceCombatSceneController sceneController;
    private GameObject promptObject;
    private LineRenderer outerRing;
    private LineRenderer innerRing;
    private SpriteRenderer padRenderer;
    private TMP_Text dockTitleText;
    private TMP_Text dockHintText;
    private bool playerInRange;

    private void Awake()
    {
        sceneController = FindFirstObjectByType<SpaceCombatSceneController>();
        Transform prompt = transform.Find("Prompt");
        if (prompt != null)
        {
            promptObject = prompt.gameObject;
        }

        EnsureDockVisual();
        SetPromptVisible(false);
        UpdateDockVisualState(false);
    }

    private void Update()
    {
        float targetDockScale = 1.55f + HomeSectorUpgradeService.GetLevel(HomeSectorUpgradeService.UpgradeType.DroneBay) * 0.12f;
        if (Mathf.Abs(transform.localScale.x - targetDockScale) > 0.01f)
        {
            transform.localScale = Vector3.one * targetDockScale;
        }

        if (sceneController == null)
        {
            sceneController = FindFirstObjectByType<SpaceCombatSceneController>();
        }

        PlayerShip player = sceneController != null ? sceneController.GetPlayerShipForExternalSystems() : null;
        bool inRange = player != null && player.Transform != null &&
            (player.Transform.position - transform.position).sqrMagnitude <= interactionRadius * interactionRadius;

        if (inRange != playerInRange)
        {
            playerInRange = inRange;
            SetPromptVisible(inRange);
            UpdateDockVisualState(inRange);
        }

        AnimateDockRings();

        if (inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (sceneController != null)
            {
                sceneController.OpenEquipmentShipSelection();
            }
        }
    }

    private void EnsureDockVisual()
    {
        if (transform.Find("DockVisualRoot") != null)
        {
            return;
        }

        GameObject visualRoot = new GameObject("DockVisualRoot");
        visualRoot.transform.SetParent(transform, false);
        visualRoot.transform.localPosition = Vector3.zero;

        // Платформа-картинка дока под кораблём (если назначена или загружается из префаба)
        if (dockPlatformSprite != null)
        {
            GameObject bodyGo = new GameObject("DockPlatformSprite", typeof(SpriteRenderer));
            bodyGo.transform.SetParent(visualRoot.transform, false);
            SpriteRenderer bodySr = bodyGo.GetComponent<SpriteRenderer>();
            bodySr.sprite = dockPlatformSprite;
            bodySr.color = new Color(0.88f, 0.94f, 1f, 0.88f);
            bodySr.sortingOrder = -21;
            bodyGo.transform.localScale = new Vector3(1.65f, 1.65f, 1f);
        }

        // Мягкая голографическая платформа под кораблём
        GameObject padGo = new GameObject("DockPad", typeof(SpriteRenderer));
        padGo.transform.SetParent(visualRoot.transform, false);
        padRenderer = padGo.GetComponent<SpriteRenderer>();
        padRenderer.sprite = GetOrCreatePadSprite();
        padRenderer.color = new Color(0.10f, 0.48f, 0.72f, 0.14f);
        padRenderer.sortingOrder = -20;
        float diameter = interactionRadius * 2f;
        padGo.transform.localScale = new Vector3(diameter, diameter, 1f);

        // Внешний контур дока
        outerRing = CreateCircleRenderer(visualRoot.transform, "OuterRing", interactionRadius, 56, 0.08f, IdleRingColor);
        // Внутренний стыковочный октагон
        innerRing = CreateCircleRenderer(visualRoot.transform, "InnerOctagon", interactionRadius * 0.56f, 8, 0.055f, new Color(0.24f, 0.82f, 1f, 0.45f));

        // 4 стыковочных маячка по осям N/S/E/W
        CreateDockMarker(visualRoot.transform, new Vector3(0f, interactionRadius, 0f), 0f);
        CreateDockMarker(visualRoot.transform, new Vector3(0f, -interactionRadius, 0f), 180f);
        CreateDockMarker(visualRoot.transform, new Vector3(interactionRadius, 0f, 0f), -90f);
        CreateDockMarker(visualRoot.transform, new Vector3(-interactionRadius, 0f, 0f), 90f);

        // Мировая подпись зоны ДОК / ПОРТ
        GameObject labelGo = new GameObject("DockTitle", typeof(TextMeshPro));
        labelGo.transform.SetParent(visualRoot.transform, false);
        labelGo.transform.localPosition = new Vector3(0f, -interactionRadius - 0.55f, 0f);
        dockTitleText = labelGo.GetComponent<TextMeshPro>();
        dockTitleText.text = GameSettingsService.IsRussian ? "ДОК" : "DOCK";
        dockTitleText.fontSize = 3.2f;
        dockTitleText.fontStyle = FontStyles.Bold;
        dockTitleText.alignment = TextAlignmentOptions.Center;
        dockTitleText.color = new Color(0.58f, 0.88f, 1f, 0.88f);
        MeshRenderer titleRenderer = labelGo.GetComponent<MeshRenderer>();
        if (titleRenderer != null) titleRenderer.sortingOrder = 5;

        GameObject hintGo = new GameObject("DockHint", typeof(TextMeshPro));
        hintGo.transform.SetParent(visualRoot.transform, false);
        hintGo.transform.localPosition = new Vector3(0f, -interactionRadius - 1.05f, 0f);
        dockHintText = hintGo.GetComponent<TextMeshPro>();
        dockHintText.text = GameSettingsService.IsRussian ? "[E] КОРАБЛИ И СНАРЯЖЕНИЕ" : "[E] SHIPS & LOADOUT";
        dockHintText.fontSize = 2.4f;
        dockHintText.alignment = TextAlignmentOptions.Center;
        dockHintText.color = ActiveRingColor;
        MeshRenderer hintRenderer = hintGo.GetComponent<MeshRenderer>();
        if (hintRenderer != null) hintRenderer.sortingOrder = 5;
        hintGo.SetActive(false);
    }

    private void UpdateDockVisualState(bool active)
    {
        Color ringCol = active ? ActiveRingColor : IdleRingColor;
        if (outerRing != null)
        {
            outerRing.startColor = ringCol;
            outerRing.endColor = ringCol;
        }
        if (padRenderer != null)
        {
            padRenderer.color = active
                ? new Color(0.14f, 0.72f, 0.52f, 0.20f)
                : new Color(0.10f, 0.48f, 0.72f, 0.13f);
        }
        if (dockTitleText != null)
        {
            dockTitleText.color = active ? ActiveRingColor : new Color(0.58f, 0.88f, 1f, 0.85f);
        }
        if (dockHintText != null)
        {
            dockHintText.gameObject.SetActive(active && promptObject == null);
        }
    }

    private void AnimateDockRings()
    {
        if (innerRing != null)
        {
            innerRing.transform.Rotate(0f, 0f, (playerInRange ? 18f : 7f) * Time.deltaTime);
        }

        if (outerRing != null)
        {
            float pulse = 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * (playerInRange ? 3.5f : 1.6f));
            Color c = playerInRange ? ActiveRingColor : IdleRingColor;
            c.a *= pulse;
            outerRing.startColor = c;
            outerRing.endColor = c;
        }
    }

    private static void CreateDockMarker(Transform parent, Vector3 localPos, float zRotation)
    {
        LineRenderer marker = new GameObject("DockMarker", typeof(LineRenderer)).GetComponent<LineRenderer>();
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = localPos;
        marker.transform.localRotation = Quaternion.Euler(0f, 0f, zRotation);
        marker.useWorldSpace = false;
        marker.loop = false;
        marker.positionCount = 3;
        marker.SetPosition(0, new Vector3(-0.35f, -0.25f, 0f));
        marker.SetPosition(1, new Vector3(0f, 0.15f, 0f));
        marker.SetPosition(2, new Vector3(0.35f, -0.25f, 0f));
        marker.startWidth = 0.06f;
        marker.endWidth = 0.06f;
        marker.material = GetLineMaterial();
        marker.startColor = new Color(0.45f, 0.90f, 1f, 0.85f);
        marker.endColor = new Color(0.45f, 0.90f, 1f, 0.85f);
        marker.sortingOrder = -18;
    }

    private static LineRenderer CreateCircleRenderer(Transform parent, string name, float radius, int segments, float width, Color color)
    {
        GameObject go = new GameObject(name, typeof(LineRenderer));
        go.transform.SetParent(parent, false);
        LineRenderer lr = go.GetComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
        }
        lr.startWidth = width;
        lr.endWidth = width;
        lr.material = GetLineMaterial();
        lr.startColor = color;
        lr.endColor = color;
        lr.sortingOrder = -19;
        return lr;
    }

    private static Material GetLineMaterial()
    {
        if (sharedLineMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            sharedLineMaterial = shader != null ? new Material(shader) : null;
        }
        return sharedLineMaterial;
    }

    private static Sprite GetOrCreatePadSprite()
    {
        if (sharedPadSprite != null)
        {
            return sharedPadSprite;
        }

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float maxR = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                float a = d <= 1f ? Mathf.SmoothStep(1f, 0f, d) * 0.6f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        sharedPadSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return sharedPadSprite;
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptObject != null)
        {
            promptObject.SetActive(visible);
        }
    }

    private void OnValidate()
    {
        interactionRadius = Mathf.Max(0.5f, interactionRadius);
    }
}
