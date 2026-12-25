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

    [Header("Визуальные элементы (выключай лишнее)")]
    [Tooltip("Голографическая платформа под кораблём (голубой круг).")]
    [SerializeField] private bool showHoloPad = true;
    [Tooltip("Кольца зоны и стыковочные маячки.")]
    [SerializeField] private bool showRingsAndMarkers = true;
    [Tooltip("Текст «ДОК» и подсказка [E].")]
    [SerializeField] private bool showDockTitle = true;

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
        // Если DockVisualRoot (или его части) уже авторены в префабе — они сохраняются,
        // код создаёт только отсутствующие элементы и подхватывает ссылки на существующие.
        Transform foundRoot = transform.Find("DockVisualRoot");
        Transform visualRoot;
        if (foundRoot != null)
        {
            visualRoot = foundRoot;
        }
        else
        {
            GameObject visualRootGo = new GameObject("DockVisualRoot");
            visualRootGo.transform.SetParent(transform, false);
            visualRootGo.transform.localPosition = Vector3.zero;
            visualRoot = visualRootGo.transform;
        }

        // Платформа-картинка дока под кораблём (если назначена в инспекторе и её нет в префабе)
        if (FindChild(visualRoot, "DockPlatformSprite") == null && dockPlatformSprite != null)
        {
            GameObject bodyGo = new GameObject("DockPlatformSprite", typeof(SpriteRenderer));
            bodyGo.transform.SetParent(visualRoot, false);
            SpriteRenderer bodySr = bodyGo.GetComponent<SpriteRenderer>();
            bodySr.sprite = dockPlatformSprite;
            bodySr.color = new Color(0.88f, 0.94f, 1f, 0.88f);
            bodySr.sortingOrder = -21;
            bodyGo.transform.localScale = new Vector3(1.65f, 1.65f, 1f);
        }

        // Мягкая голографическая платформа под кораблём
        Transform padT = FindChild(visualRoot, "DockPad");
        if (padT == null && showHoloPad)
        {
            GameObject padGo = new GameObject("DockPad", typeof(SpriteRenderer));
            padGo.transform.SetParent(visualRoot, false);
            padRenderer = padGo.GetComponent<SpriteRenderer>();
            padRenderer.sprite = GetOrCreatePadSprite();
            padRenderer.color = new Color(0.10f, 0.48f, 0.72f, 0.14f);
            padRenderer.sortingOrder = -20;
            float diameter = interactionRadius * 2f;
            padGo.transform.localScale = new Vector3(diameter, diameter, 1f);
        }
        else if (padT != null)
        {
            padRenderer = padT.GetComponent<SpriteRenderer>();
            padT.gameObject.SetActive(showHoloPad);
        }

        // Внешний контур дока + Internal octagon + markers
        if (showRingsAndMarkers)
        {
            Transform outerT = FindChild(visualRoot, "OuterRing");
            outerRing = outerT != null ? outerT.GetComponent<LineRenderer>()
                : CreateCircleRenderer(visualRoot, "OuterRing", interactionRadius, 56, 0.08f, IdleRingColor);

            Transform innerT = FindChild(visualRoot, "InnerOctagon");
            innerRing = innerT != null ? innerT.GetComponent<LineRenderer>()
                : CreateCircleRenderer(visualRoot, "InnerOctagon", interactionRadius * 0.56f, 8, 0.055f, new Color(0.24f, 0.82f, 1f, 0.45f));

            // 4 стыковочных маячка по осям N/S/E/W (если в префабе нет своих DockMarker)
            if (FindChild(visualRoot, "DockMarker") == null)
            {
                CreateDockMarker(visualRoot, new Vector3(0f, interactionRadius, 0f), 0f);
                CreateDockMarker(visualRoot, new Vector3(0f, -interactionRadius, 0f), 180f);
                CreateDockMarker(visualRoot, new Vector3(interactionRadius, 0f, 0f), -90f);
                CreateDockMarker(visualRoot, new Vector3(-interactionRadius, 0f, 0f), 90f);
            }
        }
        else
        {
            SetChildActive(visualRoot, "OuterRing", false);
            SetChildActive(visualRoot, "InnerOctagon", false);
            foreach (Transform child in visualRoot)
            {
                if (child.name == "DockMarker")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        // Мировая подпись зоны ДОК / ПОРТ
        if (!showDockTitle)
        {
            SetChildActive(visualRoot, "DockTitle", false);
            SetChildActive(visualRoot, "DockHint", false);
            return;
        }

        Transform titleT = FindChild(visualRoot, "DockTitle");
        if (titleT == null)
        {
            GameObject labelGo = new GameObject("DockTitle", typeof(TextMeshPro));
            labelGo.transform.SetParent(visualRoot, false);
            labelGo.transform.localPosition = new Vector3(0f, -interactionRadius - 0.55f, 0f);
            dockTitleText = labelGo.GetComponent<TextMeshPro>();
            dockTitleText.text = GameSettingsService.IsRussian ? "ДОК" : "DOCK";
            dockTitleText.fontSize = 3.2f;
            dockTitleText.fontStyle = FontStyles.Bold;
            dockTitleText.alignment = TextAlignmentOptions.Center;
            dockTitleText.color = new Color(0.58f, 0.88f, 1f, 0.88f);
            MeshRenderer titleRenderer = labelGo.GetComponent<MeshRenderer>();
            if (titleRenderer != null) titleRenderer.sortingOrder = 5;
        }
        else
        {
            dockTitleText = titleT.GetComponent<TextMeshPro>();
        }

        Transform hintT = FindChild(visualRoot, "DockHint");
        if (hintT == null)
        {
            GameObject hintGo = new GameObject("DockHint", typeof(TextMeshPro));
            hintGo.transform.SetParent(visualRoot, false);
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
        else
        {
            dockHintText = hintT.GetComponent<TextMeshPro>();
        }

        SpaceVolumetricMaterialUtility.ApplyToHierarchy(visualRoot.gameObject, VolumetricSpritePreset.Dock);
        EnsureDockBeaconsAndHoloGlow(visualRoot);
    }

    private void EnsureDockBeaconsAndHoloGlow(Transform visualRoot)
    {
        if (FindChild(visualRoot, "DockHoloGlow") == null)
        {
            GameObject glowGo = new GameObject("DockHoloGlow", typeof(SpriteRenderer));
            glowGo.transform.SetParent(visualRoot, false);
            glowGo.transform.localPosition = Vector3.zero;
            SpriteRenderer sr = glowGo.GetComponent<SpriteRenderer>();
            sr.sprite = GetOrCreatePadSprite();
            sr.material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            sr.color = new Color(0.14f, 0.90f, 1f, 0.42f);
            sr.sortingOrder = -2;
            float glowDiameter = interactionRadius * 1.45f;
            glowGo.transform.localScale = new Vector3(glowDiameter, glowDiameter, 1f);
            // Pulsing holographic center
            NavigationBeacon2D.Create(glowGo.transform, "HoloCorePulse", Vector3.zero, new Color(0.24f, 0.96f, 1f, 1f), 1.4f, 0f, 0.55f, 1.35f, -1);
        }

        if (FindChild(visualRoot, "DockCoreLight") == null)
        {
            // Emissive core + point light right above the dock bay floor (below ships at order 5).
            CombatGlowUtility.AddGlow(
                visualRoot,
                "DockCoreLight",
                Vector3.zero,
                new Color(0.18f, 0.92f, 1f, 0.85f),
                diameter: interactionRadius * 1.85f,
                sortingOrder: -1,
                lightIntensity: 1.25f,
                lightRange: interactionRadius * 2.2f);
        }

        if (FindChild(visualRoot, "DockBeacon_NW") == null)
        {
            float bx = interactionRadius * 0.68f;
            float by = interactionRadius * 0.82f;
            Color cyan = new Color(0.18f, 0.92f, 1f, 1f);
            Color amber = new Color(1f, 0.68f, 0.16f, 1f);
            NavigationBeacon2D.Create(visualRoot, "DockBeacon_NW", new Vector3(-bx, by, 0f), cyan, 2.6f, 0f, 0.24f, 1.15f, 10);
            NavigationBeacon2D.Create(visualRoot, "DockBeacon_NE", new Vector3(bx, by, 0f), amber, 2.6f, 0.8f, 0.24f, 1.15f, 10);
            NavigationBeacon2D.Create(visualRoot, "DockBeacon_SW", new Vector3(-bx, -by, 0f), amber, 2.6f, 1.6f, 0.24f, 1.15f, 10);
            NavigationBeacon2D.Create(visualRoot, "DockBeacon_SE", new Vector3(bx, -by, 0f), cyan, 2.6f, 2.4f, 0.24f, 1.15f, 10);
        }
    }

    private static void SetChildActive(Transform parent, string childName, bool active)
    {
        Transform child = FindChild(parent, childName);
        if (child != null)
        {
            child.gameObject.SetActive(active);
        }
    }

    private static Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
            {
                return child;
            }
        }

        return null;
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
