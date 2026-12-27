using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SectorMapPresenter : MonoBehaviour
{
    [Header("Панель карты сектора")]
    [Tooltip("Корневой объект панели карты сектора. Если не назначен, создается автоматически.")]
    [SerializeField] private GameObject panelObject;
    [Tooltip("Текст заголовка карты.")]
    [SerializeField] private TMP_Text titleText;
    [Tooltip("Текст подсказки под заголовком.")]
    [SerializeField] private TMP_Text hintText;
    [Tooltip("Контейнер, в котором рисуются фон, линии и узлы.")]
    [SerializeField] private RectTransform mapRoot;

    [Header("Визуал фона")]
    [Tooltip("Фон карты сектора. Если не назначен, используется однотонный фон.")]
    [SerializeField] private Sprite mapBackgroundSprite;
    [Tooltip("Цвет/прозрачность фона карты сектора.")]
    [SerializeField] private Color panelBackgroundColor = new Color(0.05f, 0.08f, 0.12f, 0.95f);
    [Tooltip("Цвет затемнения за панелью карты.")]
    [SerializeField] private Color dimBackgroundColor = new Color(0f, 0f, 0f, 0.86f);

    [Header("Геометрия карты")]
    [Tooltip("Размер узла на карте.")]
    [SerializeField, Min(14f)] private float nodeSize = 30f;
    [Tooltip("Масштаб по X между логическими позициями узлов.")]
    [SerializeField, Min(24f)] private float spacingX = 88f;
    [Tooltip("Масштаб по Y между логическими позициями узлов.")]
    [SerializeField, Min(24f)] private float spacingY = 78f;
    [Tooltip("Толщина линии маршрута.")]
    [SerializeField, Min(1f)] private float lineWidth = 3.5f;
    [Tooltip("Размер шрифта подписи узла.")]
    [SerializeField, Min(8)] private int fontSize = 13;
    [Tooltip("Внутренний отступ карты от границ панели.")]
    [SerializeField, Min(0f)] private float mapPadding = 34f;
    [Tooltip("Показывать координаты узлов для отладки.")]
    [SerializeField] private bool showDebugCoordinates;
    [Tooltip("Показывать подписи только для важных узлов (Старт, Выход, Элита, Событие, Ремонт, Отдых).")]
    [SerializeField] private bool showOnlyImportantLabels = true;

    [Header("Выделение выбранного сектора")]
    [Tooltip("Необязательный Sprite пустого кольца вокруг текущего сектора.")]
    [SerializeField] private Sprite selectedNodeOutlineSprite;
    [Tooltip("Цвет кольца выбранного сектора.")]
    [SerializeField] private Color selectedNodeOutlineColor = new Color(0.62f, 1f, 0.38f, 1f);
    [Tooltip("Размер кольца выбранного сектора.")]
    [SerializeField, Min(1f)] private float selectedNodeOutlineSize = 48f;
    [Tooltip("Толщина кольца, если собственный Sprite не назначен.")]
    [SerializeField, Range(1f, 12f)] private float selectedNodeOutlineWidth = 3f;

    [Header("Доступные и финальные сектора")]
    [Tooltip("Необязательный Sprite обводки доступного для перелёта сектора.")]
    [SerializeField] private Sprite reachableNodeOutlineSprite;
    [Tooltip("Цвет обводки доступного сектора.")]
    [SerializeField] private Color reachableNodeOutlineColor = new Color(0.78f, 0.84f, 0.92f, 1f);
    [Tooltip("Цвет доступного сектора при наведении.")]
    [SerializeField] private Color reachableNodeHoverColor = new Color(0.62f, 1f, 0.48f, 1f);
    [Tooltip("Размер обводки доступного сектора.")]
    [SerializeField, Min(1f)] private float reachableNodeOutlineSize = 44f;
    [Tooltip("Необязательный Sprite золотого свечения финального сектора.")]
    [SerializeField] private Sprite finishNodeGlowSprite;
    [Tooltip("Цвет свечения финального сектора.")]
    [SerializeField] private Color finishNodeGlowColor = new Color(1f, 0.7f, 0.1f, 0.72f);
    [Tooltip("Размер золотого свечения финального сектора.")]
    [SerializeField, Min(1f)] private float finishNodeGlowSize = 70f;



    [Header("Цвета узлов")]
    [Tooltip("Цвет обычного узла.")]
    [SerializeField] private Color normalNodeColor = new Color(0.7f, 0.78f, 0.92f, 1f);
    [Tooltip("Цвет текущего узла игрока.")]
    [SerializeField] private Color currentNodeColor = new Color(1f, 0.9f, 0.22f, 1f);
    [Tooltip("Цвет доступного для выбора узла.")]
    [SerializeField] private Color reachableNodeColor = new Color(0.26f, 0.92f, 0.42f, 1f);
    [Tooltip("Цвет посещенного узла.")]
    [SerializeField] private Color visitedNodeColor = new Color(0.42f, 0.62f, 0.86f, 1f);
    [Tooltip("Цвет недоступного/заблокированного узла.")]
    [SerializeField] private Color lockedNodeColor = new Color(0.22f, 0.24f, 0.3f, 0.48f);
    [Tooltip("Цвет стартового узла.")]
    [SerializeField] private Color startNodeColor = new Color(0.5f, 0.96f, 0.48f, 1f);
    [Tooltip("Цвет финального узла.")]
    [SerializeField] private Color bossNodeColor = new Color(0.88f, 0.24f, 0.3f, 1f);

    [Header("Цвета линий")]
    [Tooltip("Показывать постоянные линии маршрутов. Для чистого вида карты можно выключить и использовать только предпросмотр при наведении.")]
    [SerializeField] private bool showStaticConnections;
    [Tooltip("Цвет линии к доступному следующему узлу.")]
    [SerializeField] private Color reachableLineColor = new Color(0.18f, 0.95f, 0.48f, 1f);
    [Tooltip("Цвет пройденной линии.")]
    [SerializeField] private Color visitedLineColor = new Color(0.42f, 0.7f, 1f, 0.95f);
    [Tooltip("Цвет недоступной линии.")]
    [SerializeField] private Color lockedLineColor = new Color(0.33f, 0.38f, 0.48f, 0.28f);
    [Tooltip("Цвет пунктирного предпросмотра маршрута при наведении на узел.")]
    [SerializeField] private Color hoverPreviewLineColor = new Color(0.48f, 0.88f, 1f, 0.95f);
    [Tooltip("Толщина пунктирной линии предпросмотра.")]
    [SerializeField, Min(1f)] private float hoverPreviewLineWidth = 3f;
    [Tooltip("Длина штриха пунктирной линии предпросмотра.")]
    [SerializeField, Min(2f)] private float hoverDashLength = 12f;
    [Tooltip("Промежуток между штрихами пунктирной линии предпросмотра.")]
    [SerializeField, Min(1f)] private float hoverDashGap = 8f;

    [Header("Иконки узлов (опционально)")]
    [Tooltip("Иконка боевого узла.")]
    [SerializeField] private Sprite combatIcon;
    [Tooltip("Иконка ремонтного узла.")]
    [SerializeField] private Sprite repairIcon;
    [Tooltip("Иконка узла отдыха.")]
    [SerializeField] private Sprite restIcon;
    [Tooltip("Иконка узла события.")]
    [SerializeField] private Sprite eventIcon;
    [Tooltip("Иконка элитного узла.")]
    [SerializeField] private Sprite eliteIcon;
    [Tooltip("Иконка ресурсного узла.")]
    [SerializeField] private Sprite resourceIcon;
    [Tooltip("Иконка узла босса.")]
    [SerializeField] private Sprite bossIcon;
    [Tooltip("Иконка стартового узла.")]
    [SerializeField] private Sprite startIcon;

    private readonly List<GameObject> runtimeObjects = new List<GameObject>();
    private readonly List<SectorMapNode> currentNodes = new List<SectorMapNode>();
    private readonly HashSet<SectorMapNode> reachableSet = new HashSet<SectorMapNode>();
    private readonly Dictionary<Vector2Int, SectorMapNode> nodeByCoordinates = new Dictionary<Vector2Int, SectorMapNode>();
    private readonly Dictionary<SectorMapNode, Vector2> nodeAnchors = new Dictionary<SectorMapNode, Vector2>();
    private readonly List<GameObject> hoverPreviewObjects = new List<GameObject>();
    private Action<SectorMapNode> onSelected;
    private Sprite runtimeCircleSprite;
    private Sprite runtimeOutlineCircleSprite;
    private Sprite runtimeFinishGlowSprite;
    private Image hoveredNodeFill;
    private Image hoveredNodeOutline;
    private SectorMapNode hoveredNode;


    private sealed class ReachableNodeAnimVisual
    {
        public RectTransform OutlineRect;
        public Image OutlineImage;
        public RectTransform PulseRect;
        public Image PulseImage;
        public RectTransform GlowRect;
        public Image GlowImage;
        public RectTransform TicksRect;
        public Image TicksImage;
        public Color BaseAccent;
        public float PhaseOffset;
    }

    private sealed class AnimatedHopDash
    {
        public SectorMapNode TargetNode;
        public RectTransform Rect;
        public Image Img;
        public Vector2 Start;
        public Vector2 Dir;
        public float UsableDist;
        public float BaseOffset;
        public float DashLen;
        public float Speed;
        public float BaseAlpha;
    }

    private readonly List<AnimatedHopDash> animatedHopDashes = new List<AnimatedHopDash>();
    private readonly List<ReachableNodeAnimVisual> reachableAnimVisuals = new List<ReachableNodeAnimVisual>();
    private GameObject nextHopGuideRoot;
    private RectTransform currentPlayerArrowRect;
    private float currentPlayerArrowBaseY = 8f;
    private float currentPlayerArrowDir = 1f;
    private static Sprite runtimeTargetTicksSprite;
    private Sprite runtimeLineSprite;

    public bool HasPanel => panelObject != null;
    public bool IsVisible => panelObject != null && panelObject.activeSelf;
    public bool IsReadOnlyPreview { get; private set; }

    public void ShowReadOnly(IReadOnlyList<SectorMapNode> nodes, IReadOnlyList<SectorMapNode> reachableNodes)
    {
        IsReadOnlyPreview = true;
        Show(nodes, reachableNodes, null);
        bool isRu = GameSettingsService.IsRussian;
        if (titleText != null)
        {
            titleText.text = isRu ? "КАРТА СЕКТОРОВ (ОБЗОР)" : "SECTOR MAP (PREVIEW)";
        }
        if (hintText != null)
        {
            hintText.text = isRu ? "ПРОСМОТР МАРШРУТА · НАЖМИТЕ [M] ИЛИ «ЗАКРЫТЬ»" : "ROUTE PREVIEW · PRESS [M] OR CLOSE";
        }
    }

    public void Show(IReadOnlyList<SectorMapNode> nodes, IReadOnlyList<SectorMapNode> reachableNodes, Action<SectorMapNode> onSelectedCallback)
    {
        IsReadOnlyPreview = onSelectedCallback == null;
        EnsureUi();
        if (panelObject == null || mapRoot == null)
        {
            return;
        }

        onSelected = onSelectedCallback;
        PrepareNodeLists(nodes, reachableNodes);
        ClearRuntimeObjects();

        if (currentNodes.Count == 0)
        {
            Hide();
            return;
        }

        bool isRu = GameSettingsService.IsRussian;
        if (titleText != null)
        {
            titleText.text = isRu ? "КАРТА СЕКТОРОВ" : "SECTOR MAP";
        }
        if (hintText != null)
        {
            hintText.text = isRu ? "ВЫБЕРИТЕ СЛЕДУЮЩИЙ СЕКТОР ДЛЯ ПРЫЖКА" : "SELECT NEXT SECTOR FOR JUMP";
        }

        BuildBackground();
        CalculateNodeAnchors();
        if (showStaticConnections)
        {
            BuildRouteLines();
        }
        else
        {
            BuildNextHopGuideLines();
        }
        BuildNodeButtons();
        EnsureUnifiedPanelStyle();
        panelObject.SetActive(true);
        MenuTheme.BringToFront(panelObject.transform);
        Transform innerPanel = panelObject.transform.Find("Panel");
        MenuPanelAnimator animator = innerPanel != null ? innerPanel.GetComponent<MenuPanelAnimator>() : panelObject.GetComponent<MenuPanelAnimator>();
        if (animator != null)
        {
            animator.PlayShow();
        }
    }

    public void Hide()
    {
        ClearRuntimeObjects();
        currentNodes.Clear();
        reachableSet.Clear();
        nodeByCoordinates.Clear();
        nodeAnchors.Clear();
        ClearHoverPreview();
        onSelected = null;
        IsReadOnlyPreview = false;
        if (panelObject != null)
        {
            panelObject.SetActive(false);
        }
    }

    private void PrepareNodeLists(IReadOnlyList<SectorMapNode> nodes, IReadOnlyList<SectorMapNode> reachableNodes)
    {
        currentNodes.Clear();
        reachableSet.Clear();
        nodeByCoordinates.Clear();

        if (nodes != null)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                SectorMapNode node = nodes[i];
                if (!IsRenderableGameplayNode(node))
                {
                    continue;
                }

                currentNodes.Add(node);
                nodeByCoordinates[node.Coordinates] = node;
            }
        }

        if (reachableNodes != null)
        {
            for (int i = 0; i < reachableNodes.Count; i++)
            {
                SectorMapNode node = reachableNodes[i];
                if (IsRenderableGameplayNode(node))
                {
                    reachableSet.Add(node);
                }
            }
        }
    }

    private static bool IsRenderableGameplayNode(SectorMapNode node)
    {
        if (node == null || node.encounter == null || node.locked)
        {
            return false;
        }

        if (node.isHome || node.isFinish)
        {
            return true;
        }

        bool hasOutgoing = node.nextCoordinates != null && node.nextCoordinates.Count > 0;
        bool hasIncomingHint = node.current || node.reachable || node.visited || node.completed;
        return hasOutgoing || hasIncomingHint;
    }

    private void BuildBackground()
    {
        Image bg = CreateImage("MapBackground", mapRoot, Color.white);
        Stretch(bg.rectTransform);
        bg.raycastTarget = false;
        if (mapBackgroundSprite != null)
        {
            bg.sprite = mapBackgroundSprite;
            bg.type = Image.Type.Sliced;
            bg.preserveAspect = false;
            bg.color = panelBackgroundColor;
        }
        else
        {
            bg.sprite = GetOrCreateSpaceGridSprite();
            bg.type = Image.Type.Simple;
            bg.preserveAspect = false;
            bg.color = Color.white;
        }

        runtimeObjects.Add(bg.gameObject);
    }

    private Sprite runtimeSpaceGridSprite;

    private Sprite GetOrCreateSpaceGridSprite()
    {
        if (runtimeSpaceGridSprite != null)
        {
            return runtimeSpaceGridSprite;
        }

        const int w = 512;
        const int h = 256;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color baseCol = new Color(0.024f, 0.045f, 0.078f, 0.98f);
        Color nebulaA = new Color(0.06f, 0.22f, 0.36f, 0.28f);
        Color nebulaB = new Color(0.14f, 0.09f, 0.24f, 0.20f);
        Color gridCol = new Color(0.16f, 0.42f, 0.62f, 0.14f);

        for (int y = 0; y < h; y++)
        {
            float ny = y / (float)h;
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)w;
                float dA = Mathf.Exp(-((nx - 0.32f) * (nx - 0.32f) * 6f + (ny - 0.62f) * (ny - 0.62f) * 9f));
                float dB = Mathf.Exp(-((nx - 0.75f) * (nx - 0.75f) * 7f + (ny - 0.35f) * (ny - 0.35f) * 10f));
                Color c = baseCol + nebulaA * dA + nebulaB * dB;
                if (x % 32 == 0 || y % 32 == 0)
                {
                    c = Color.Lerp(c, gridCol, gridCol.a);
                }
                c.a = 0.98f;
                tex.SetPixel(x, y, c);
            }
        }

        System.Random rng = new System.Random(1337);
        for (int i = 0; i < 90; i++)
        {
            int sx = rng.Next(2, w - 2);
            int sy = rng.Next(2, h - 2);
            float b = 0.35f + (float)rng.NextDouble() * 0.55f;
            tex.SetPixel(sx, sy, new Color(0.75f, 0.9f, 1f, b));
        }

        tex.Apply();
        runtimeSpaceGridSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        return runtimeSpaceGridSprite;
    }

    private void CalculateNodeAnchors()
    {
        nodeAnchors.Clear();
        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < currentNodes.Count; i++)
        {
            Vector2 p = currentNodes[i].mapPosition;
            minX = Mathf.Min(minX, p.x);
            maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y);
            maxY = Mathf.Max(maxY, p.y);
        }

        float spanX = Mathf.Max(0.001f, maxX - minX);
        float spanY = Mathf.Max(0.001f, maxY - minY);
        float viewW = Mathf.Max(64f, mapRoot.rect.width - mapPadding * 2f);
        float viewH = Mathf.Max(64f, mapRoot.rect.height - mapPadding * 2f);
        float scale = Mathf.Min(viewW / (spanX * spacingX), viewH / (spanY * spacingY));

        for (int i = 0; i < currentNodes.Count; i++)
        {
            SectorMapNode node = currentNodes[i];
            float nx = (node.mapPosition.x - minX) * spacingX * scale;
            float ny = (node.mapPosition.y - minY) * spacingY * scale;
            float centeredX = nx - (spanX * spacingX * scale * 0.5f);
            float centeredY = ny - (spanY * spacingY * scale * 0.5f);
            nodeAnchors[node] = new Vector2(centeredX, centeredY);
        }
    }

    private void BuildRouteLines()
    {
        RectTransform lineRoot = new GameObject("RouteLines", typeof(RectTransform)).GetComponent<RectTransform>();
        lineRoot.SetParent(mapRoot, false);
        Stretch(lineRoot);
        runtimeObjects.Add(lineRoot.gameObject);

        for (int i = 0; i < currentNodes.Count; i++)
        {
            SectorMapNode from = currentNodes[i];
            if (from == null || from.nextCoordinates == null)
            {
                continue;
            }

            for (int c = 0; c < from.nextCoordinates.Count; c++)
            {
                if (!nodeByCoordinates.TryGetValue(from.nextCoordinates[c], out SectorMapNode to))
                {
                    continue;
                }

                CreateLine(lineRoot, from, to);
            }
        }
    }

    private void BuildNextHopGuideLines()
    {
        SectorMapNode currentNode = null;
        for (int i = 0; i < currentNodes.Count; i++)
        {
            if (currentNodes[i] != null && currentNodes[i].current)
            {
                currentNode = currentNodes[i];
                break;
            }
        }

        if (currentNode == null || reachableSet.Count == 0 || !nodeAnchors.TryGetValue(currentNode, out Vector2 start))
        {
            return;
        }

        RectTransform lineRoot = new GameObject("NextHopGuideLines", typeof(RectTransform)).GetComponent<RectTransform>();
        lineRoot.SetParent(mapRoot, false);
        Stretch(lineRoot);
        nextHopGuideRoot = lineRoot.gameObject;
        runtimeObjects.Add(nextHopGuideRoot);

        const float guideWidth = 2f;
        const float dashLen = 10f;
        const float dashGap = 8f;
        float endpointInset = Mathf.Max(8f, nodeSize * 0.45f);

        foreach (SectorMapNode target in reachableSet)
        {
            if (target == null || target == currentNode || !nodeAnchors.TryGetValue(target, out Vector2 end))
            {
                continue;
            }

            Vector2 delta = end - start;
            float fullDist = delta.magnitude;
            if (fullDist <= endpointInset * 2f + 4f)
            {
                continue;
            }

            Vector2 dir = delta / fullDist;
            Vector2 p0 = start + dir * endpointInset;
            Vector2 p1 = end - dir * endpointInset;
            float usableDist = Vector2.Distance(p0, p1);
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            Color guideColor = target.isFinish
                ? new Color(1f, 0.84f, 0.36f, 0.28f)
                : target.sectorEffect.IsDebuff()
                    ? new Color(1f, 0.56f, 0.38f, 0.24f)
                    : new Color(0.54f, 0.90f, 1f, 0.24f);

            float cursor = 0f;
            int segIndex = 0;
            float speed = Mathf.Lerp(26f, 68f, Mathf.Clamp01(usableDist / 320f));
            while (cursor < usableDist)
            {
                float seg = Mathf.Min(dashLen, usableDist - cursor);
                if (seg < 2f)
                {
                    break;
                }

                Vector2 mid = p0 + dir * (cursor + seg * 0.5f);
                Image dash = CreateImage($"HopDash_{target.x}_{target.y}_{segIndex++}", lineRoot, guideColor);
                dash.sprite = GetLineSprite();
                dash.type = Image.Type.Sliced;
                dash.raycastTarget = false;
                RectTransform rect = dash.rectTransform;
                rect.sizeDelta = new Vector2(seg, guideWidth);
                rect.anchoredPosition = mid;
                rect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

                animatedHopDashes.Add(new AnimatedHopDash
                {
                    TargetNode = target,
                    Rect = rect,
                    Img = dash,
                    Start = p0,
                    Dir = dir,
                    UsableDist = usableDist,
                    BaseOffset = cursor,
                    DashLen = dashLen,
                    Speed = speed,
                    BaseAlpha = guideColor.a
                });

                cursor += dashLen + dashGap;
            }
        }
    }

    private void CreateLine(Transform parent, SectorMapNode from, SectorMapNode to)
    {
        if (!nodeAnchors.TryGetValue(from, out Vector2 start) || !nodeAnchors.TryGetValue(to, out Vector2 end))
        {
            return;
        }

        Image line = CreateImage($"Line_{from.x}_{from.y}_to_{to.x}_{to.y}", parent, ResolveLineColor(from, to));
        line.sprite = GetLineSprite();
        line.type = Image.Type.Sliced;
        RectTransform rect = line.rectTransform;
        Vector2 delta = end - start;
        rect.sizeDelta = new Vector2(delta.magnitude, lineWidth);
        rect.anchoredPosition = (start + end) * 0.5f;
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        line.raycastTarget = false;
    }

    private void BuildNodeButtons()
    {
        RectTransform nodeRoot = new GameObject("RouteNodes", typeof(RectTransform)).GetComponent<RectTransform>();
        nodeRoot.SetParent(mapRoot, false);
        Stretch(nodeRoot);
        runtimeObjects.Add(nodeRoot.gameObject);

        for (int i = 0; i < currentNodes.Count; i++)
        {
            SectorMapNode node = currentNodes[i];
            if (node == null || !nodeAnchors.TryGetValue(node, out Vector2 pos))
            {
                continue;
            }

            GameObject buttonObject = new GameObject($"Node_{node.x}_{node.y}", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(nodeRoot, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(nodeSize, nodeSize);
            rect.anchoredPosition = pos;

            Image image = buttonObject.GetComponent<Image>();
            image.sprite = GetCircleSprite();
            image.color = ResolveNodeColor(node);

            bool isReachableNode = reachableSet.Contains(node) && !node.current;
            Image reachableOutline = null;
            if (isReachableNode)
            {
                Color accent = node.isFinish
                    ? new Color(1f, 0.85f, 0.32f, 1f)
                    : new Color(0.45f, 0.96f, 1f, 1f);
                float baseRingSize = Mathf.Max(nodeSize + 8f, reachableNodeOutlineSize);

                Image glow = CreateImage("ReachableNodeGlow", buttonObject.transform, new Color(accent.r, accent.g, accent.b, 0.42f));
                glow.sprite = GetFinishGlowSprite();
                glow.raycastTarget = false;
                RectTransform glowRt = glow.rectTransform;
                glowRt.anchorMin = glowRt.anchorMax = glowRt.pivot = new Vector2(0.5f, 0.5f);
                glowRt.sizeDelta = Vector2.one * (baseRingSize * 1.45f);
                glow.transform.SetAsFirstSibling();

                Image pulseRing = CreateImage("ReachablePulseRing", buttonObject.transform, new Color(accent.r, accent.g, accent.b, 0.85f));
                pulseRing.sprite = reachableNodeOutlineSprite != null ? reachableNodeOutlineSprite : GetOutlineCircleSprite();
                pulseRing.raycastTarget = false;
                RectTransform pulseRt = pulseRing.rectTransform;
                pulseRt.anchorMin = pulseRt.anchorMax = pulseRt.pivot = new Vector2(0.5f, 0.5f);
                pulseRt.sizeDelta = Vector2.one * baseRingSize;
                pulseRing.transform.SetAsFirstSibling();

                Image ticks = CreateImage("ReachableNodeTicks", buttonObject.transform, new Color(accent.r, accent.g, accent.b, 0.9f));
                ticks.sprite = GetTargetTicksSprite();
                ticks.raycastTarget = false;
                RectTransform ticksRt = ticks.rectTransform;
                ticksRt.anchorMin = ticksRt.anchorMax = ticksRt.pivot = new Vector2(0.5f, 0.5f);
                ticksRt.sizeDelta = Vector2.one * (baseRingSize + 10f);
                ticks.transform.SetAsFirstSibling();

                reachableOutline = CreateImage("ReachableNodeOutline", buttonObject.transform, accent);
                reachableOutline.sprite = reachableNodeOutlineSprite != null ? reachableNodeOutlineSprite : GetOutlineCircleSprite();
                reachableOutline.raycastTarget = false;
                RectTransform outlineRect = reachableOutline.rectTransform;
                outlineRect.anchorMin = outlineRect.anchorMax = outlineRect.pivot = new Vector2(0.5f, 0.5f);
                outlineRect.sizeDelta = Vector2.one * baseRingSize;
                reachableOutline.transform.SetAsFirstSibling();

                reachableAnimVisuals.Add(new ReachableNodeAnimVisual
                {
                    OutlineRect = outlineRect,
                    OutlineImage = reachableOutline,
                    PulseRect = pulseRt,
                    PulseImage = pulseRing,
                    GlowRect = glowRt,
                    GlowImage = glow,
                    TicksRect = ticksRt,
                    TicksImage = ticks,
                    BaseAccent = accent,
                    PhaseOffset = reachableAnimVisuals.Count * 0.42f
                });
            }

            if (node.isFinish)
            {
                Image finishGlow = CreateImage("FinishNodeGlow", buttonObject.transform, finishNodeGlowColor);
                finishGlow.sprite = finishNodeGlowSprite != null ? finishNodeGlowSprite : GetFinishGlowSprite();
                finishGlow.raycastTarget = false;
                RectTransform glowRect = finishGlow.rectTransform;
                glowRect.anchorMin = glowRect.anchorMax = glowRect.pivot = new Vector2(0.5f, 0.5f);
                glowRect.sizeDelta = Vector2.one * Mathf.Max(nodeSize + 12f, finishNodeGlowSize);
                finishGlow.transform.SetAsFirstSibling();
            }

            if (node.current)
            {
                Image outline = CreateImage("SelectedNodeOutline", buttonObject.transform, selectedNodeOutlineColor);
                outline.sprite = selectedNodeOutlineSprite != null ? selectedNodeOutlineSprite : GetOutlineCircleSprite();
                outline.raycastTarget = false;
                RectTransform outlineRect = outline.rectTransform;
                outlineRect.anchorMin = outlineRect.anchorMax = outlineRect.pivot = new Vector2(0.5f, 0.5f);
                outlineRect.sizeDelta = Vector2.one * Mathf.Max(nodeSize + 8f, selectedNodeOutlineSize);
                outline.transform.SetAsFirstSibling();

                // Проверяем, нет ли другого сектора прямо над словом "ВЫ", чтобы ничего не наслаивалось
                bool blockedAbove = false;
                for (int j = 0; j < currentNodes.Count; j++)
                {
                    SectorMapNode other = currentNodes[j];
                    if (other == null || other == node || !nodeAnchors.TryGetValue(other, out Vector2 otherPos)) continue;
                    if (Mathf.Abs(otherPos.x - pos.x) < nodeSize * 1.4f && otherPos.y > pos.y && otherPos.y - pos.y < nodeSize * 2.5f)
                    {
                        blockedAbove = true;
                        break;
                    }
                }

                // Отдельный верхний слой поверх всех узлов, чтобы точка сектора никогда не перекрывала стрелку и "ВЫ"
                RectTransform hereOverlay = new GameObject("PlayerHereOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
                hereOverlay.SetParent(mapRoot, false);
                hereOverlay.anchorMin = hereOverlay.anchorMax = hereOverlay.pivot = new Vector2(0.5f, 0.5f);
                hereOverlay.anchoredPosition = pos;
                hereOverlay.sizeDelta = new Vector2(nodeSize, nodeSize);
                hereOverlay.SetAsLastSibling();
                runtimeObjects.Add(hereOverlay.gameObject);

                GameObject arrowGo = new GameObject("PlayerArrowMarker", typeof(RectTransform), typeof(Image));
                arrowGo.transform.SetParent(hereOverlay, false);
                RectTransform arrowRt = arrowGo.GetComponent<RectTransform>();
                currentPlayerArrowDir = blockedAbove ? -1f : 1f;
                arrowRt.anchorMin = arrowRt.anchorMax = new Vector2(0.5f, blockedAbove ? 0f : 1f);
                arrowRt.pivot = new Vector2(0.5f, blockedAbove ? 1f : 0f);
                currentPlayerArrowBaseY = blockedAbove ? -10f : 10f;
                arrowRt.anchoredPosition = new Vector2(0f, currentPlayerArrowBaseY);
                arrowRt.sizeDelta = new Vector2(28f, 22f);
                arrowRt.localRotation = blockedAbove ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
                Image arrowImg = arrowGo.GetComponent<Image>();
                arrowImg.sprite = GetPlayerArrowSprite();
                arrowImg.color = new Color(0.28f, 1f, 0.55f, 1f);
                arrowImg.raycastTarget = false;
                currentPlayerArrowRect = arrowRt;

                // Подпись "ВЫ" в отдельном неперевёрнутом контейнере с чёткой подложкой
                Image pill = CreateImage("HerePill", hereOverlay, new Color(0.02f, 0.08f, 0.06f, 0.86f));
                pill.raycastTarget = false;
                RectTransform pillRt = pill.rectTransform;
                pillRt.anchorMin = pillRt.anchorMax = new Vector2(0.5f, blockedAbove ? 0f : 1f);
                pillRt.pivot = new Vector2(0.5f, blockedAbove ? 1f : 0f);
                pillRt.anchoredPosition = new Vector2(0f, blockedAbove ? -34f : 34f);
                pillRt.sizeDelta = new Vector2(46f, 20f);
                MenuTheme.EnsureBorder(pill.gameObject, new Color(0.28f, 1f, 0.55f, 0.9f), 1.2f);

                TMP_Text hereTxt = CreateText("HereLabel", pill.transform, GameSettingsService.IsRussian ? "ВЫ" : "YOU", 13, FontStyle.Bold, new Color(0.38f, 1f, 0.62f, 1f));
                hereTxt.alignment = TextAlignmentOptions.Center;
                Stretch(hereTxt.rectTransform);
            }

            Button button = buttonObject.GetComponent<Button>();
            bool clickable = isReachableNode && node.encounter != null && !node.visited && !node.completed && !node.locked;
            button.interactable = clickable;
            if (clickable)
            {
                button.onClick.AddListener(() => onSelected?.Invoke(node));
            }

            AddHoverPreviewHandlers(buttonObject, node, clickable, image, reachableOutline);

            string labelText = BuildNodeLabel(node);
            if (string.IsNullOrEmpty(labelText))
            {
                continue;
            }

            Color lblColor = node.isWormhole
                ? new Color(0.92f, 0.52f, 1f, 1f)
                : (!node.IsRevealed ? new Color(0.68f, 0.72f, 0.92f, 0.95f) : Color.white);
            TMP_Text label = CreateText("Label", buttonObject.transform, labelText, Mathf.Max(10, fontSize - 2), FontStyle.Bold, lblColor);
            label.alignment = TextAlignmentOptions.Top;
            label.overflowMode = TextOverflowModes.Overflow;
            RectTransform lRect = label.rectTransform;
            lRect.anchorMin = new Vector2(0.5f, 0f);
            lRect.anchorMax = new Vector2(0.5f, 0f);
            lRect.pivot = new Vector2(0.5f, 1f);
            lRect.sizeDelta = new Vector2(nodeSize * 4f, 24f);
            lRect.anchoredPosition = new Vector2(0f, -nodeSize * 0.22f);
        }
    }

    private Color ResolveNodeColor(SectorMapNode node)
    {
        if (node == null || node.locked || node.encounter == null)
        {
            return lockedNodeColor;
        }

        if (node.current)
        {
            return currentNodeColor;
        }

        if (node.isFinish)
        {
            return bossNodeColor;
        }

        if (node.isHome)
        {
            return startNodeColor;
        }

        if (node.isWormhole)
        {
            return new Color(0.76f, 0.28f, 1f, 1f);
        }

        if (!node.IsRevealed)
        {
            return new Color(0.32f, 0.34f, 0.52f, 0.88f);
        }

        if (node.sectorEffect == SectorEffectType.ConvoyEscort)
        {
            return new Color(0.28f, 0.84f, 1f, 1f);
        }

        if (node.sectorEffect == SectorEffectType.DerelictCache || node.sectorEffect == SectorEffectType.GoldenCourier)
        {
            return new Color(1f, 0.82f, 0.20f, 1f);
        }

        if (node.sectorEffect.IsDebuff())
        {
            return new Color(1f, 0.38f, 0.22f, 1f);
        }

        if (node.sectorEffect == SectorEffectType.AlliedDefense)
        {
            return new Color(0.25f, 0.95f, 0.55f, 1f);
        }

        if (reachableSet.Contains(node))
        {
            return reachableNodeColor;
        }

        if (node.visited || node.completed)
        {
            return visitedNodeColor;
        }

        return normalNodeColor;
    }

    private Color ResolveLineColor(SectorMapNode from, SectorMapNode to)
    {
        if (from != null && to != null && (from.visited || from.completed) && (to.visited || to.current || to.completed))
        {
            return visitedLineColor;
        }

        if (from != null && from.current && to != null && to.reachable)
        {
            return reachableLineColor;
        }

        return lockedLineColor;
    }

    private string BuildNodeLabel(SectorMapNode node)
    {
        if (node == null)
        {
            return string.Empty;
        }

        if (node.isFinish)
        {
            return GameSettingsService.IsRussian ? "БОСС" : "BOSS";
        }

        if (node.isHome)
        {
            return string.Empty;
        }

        if (node.isWormhole)
        {
            return GameSettingsService.IsRussian ? "НОРА" : "WARP";
        }

        if (!node.IsRevealed)
        {
            return "?";
        }

        if (node.sectorEffect != SectorEffectType.None)
        {
            return node.sectorEffect.GetShortBadge();
        }

        if (node.encounter != null && node.encounter.nodeType == LocationNodeType.Combat)
        {
            return string.Empty;
        }

        string state = node.current ? "* " : node.visited || node.completed ? "+ " : string.Empty;
        if (showOnlyImportantLabels && !ShouldShowLabel(node))
        {
            if (showDebugCoordinates)
            {
                return "(" + node.x + "," + node.y + ")";
            }

            return string.Empty;
        }

        string label = state + GetNodeDisplayName(node);
        if (showDebugCoordinates)
        {
            label += $" ({node.x},{node.y})";
        }

        return label;
    }

    private static bool ShouldShowLabel(SectorMapNode node)
    {
        if (node == null)
        {
            return false;
        }

        if (node.isHome || node.isFinish || node.current || node.reachable)
        {
            return true;
        }

        if (node.encounter == null)
        {
            return false;
        }

        switch (node.encounter.nodeType)
        {
            case LocationNodeType.Event:
            case LocationNodeType.Elite:
            case LocationNodeType.Repair:
            case LocationNodeType.Rest:
            case LocationNodeType.Boss:
                return true;
            default:
                return false;
        }
    }

    private static string GetNodeDisplayName(SectorMapNode node)
    {
        if (node == null)
        {
            return "-";
        }

        if (node.isHome)
        {
            return "Старт";
        }

        if (node.isFinish)
        {
            return string.Empty;
        }

        return node.encounter != null ? GetNodeTypeName(node.encounter.nodeType) : "-";
    }

    private static string GetNodeTypeName(LocationNodeType type)
    {
        switch (type)
        {
            case LocationNodeType.Combat: return "Бой";
            case LocationNodeType.Elite: return "Элита";
            case LocationNodeType.Repair: return "Ремонт";
            case LocationNodeType.Rest: return "Отдых";
            case LocationNodeType.Event: return "Событие";
            case LocationNodeType.Resource: return "Ресурсы";
            case LocationNodeType.Boss: return "Босс";
            case LocationNodeType.Shop: return "Магазин";
            default: return type.ToString();
        }
    }

    private Sprite ResolveNodeIcon(SectorMapNode node)
    {
        if (node == null)
        {
            return null;
        }

        if (node.isHome && startIcon != null)
        {
            return startIcon;
        }

        if (node.isFinish && bossIcon != null)
        {
            return bossIcon;
        }

        if (node.encounter == null)
        {
            return null;
        }

        switch (node.encounter.nodeType)
        {
            case LocationNodeType.Combat: return combatIcon;
            case LocationNodeType.Repair: return repairIcon;
            case LocationNodeType.Rest: return restIcon;
            case LocationNodeType.Event: return eventIcon;
            case LocationNodeType.Elite: return eliteIcon;
            case LocationNodeType.Resource: return resourceIcon;
            case LocationNodeType.Boss: return bossIcon;
            default: return null;
        }
    }

    private void EnsureUi()
    {
        if (panelObject != null && mapRoot != null)
        {
            return;
        }

        Canvas parentCanvas = FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (parentCanvas == null)
        {
            GameObject canvasObject = new GameObject("SectorMapCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            parentCanvas = canvas;
        }

        EnsureEventSystem();
        BuildRuntimePanel(parentCanvas.transform);
    }

    private void BuildRuntimePanel(Transform parent)
    {
        panelObject = new GameObject("SectorMapPanel", typeof(RectTransform));
        panelObject.transform.SetParent(parent, false);
        RectTransform rootRect = panelObject.GetComponent<RectTransform>();
        Stretch(rootRect);

        Image dim = CreateImage("Dimmer", panelObject.transform, new Color(0.02f, 0.03f, 0.06f, 0.84f));
        Stretch(dim.rectTransform);

        Image panel = CreateImage("Panel", panelObject.transform, MenuTheme.WindowBg);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1140f, 760f);
        MenuTheme.EnsureBorder(panel.gameObject, MenuTheme.AccentFrameOutline, 1.8f);

        Image topBand = CreateImage("HeaderBand", panel.transform, new Color(0.08f, 0.14f, 0.24f, 0.92f));
        SetRect(topBand.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -92f), Vector2.zero);

        Image divider = CreateImage("HeaderDivider", panel.transform, MenuTheme.AccentFrameOutline);
        SetRect(divider.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -94f), new Vector2(0f, -92f));

        titleText = CreateText("Title", panel.transform, "КАРТА СЕКТОРОВ", 26, FontStyle.Bold, MenuTheme.TitleColor);
        titleText.alignment = TextAlignmentOptions.Left;
        titleText.characterSpacing = 1f;
        SetRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -52f), new Vector2(-28f, -14f));

        hintText = CreateText("Hint", panel.transform, "ВЫБЕРИТЕ СЛЕДУЮЩИЙ СЕКТОР ДЛЯ ПРЫЖКА", 14, FontStyle.Bold, MenuTheme.SubtitleColor);
        hintText.alignment = TextAlignmentOptions.Left;
        SetRect(hintText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -84f), new Vector2(-28f, -52f));

        mapRoot = new GameObject("RouteMap", typeof(RectTransform)).GetComponent<RectTransform>();
        mapRoot.SetParent(panel.transform, false);
        SetRect(mapRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-530f, -258f), new Vector2(530f, 266f));

        EnsureCloseButton(panel.transform);
        MenuTheme.AttachPanelAnimation(panel.gameObject);
        panelObject.SetActive(false);
    }

    private void EnsureCloseButton(Transform panelTransform)
    {
        if (panelTransform == null || panelTransform.Find("CloseButton") != null)
        {
            return;
        }

        string label = GameSettingsService.IsRussian ? "ЗАКРЫТЬ" : "CLOSE";
        UiButtonView closeBtn = MenuTheme.CreateButton(
            panelTransform,
            "CloseButton",
            label,
            new Vector2(1f, 1f),
            new Vector2(-76f, -46f),
            new Vector2(114f, 34f),
            null,
            true,
            13);
        MenuTheme.RebindClick(closeBtn, Hide);
    }

    private void EnsureUnifiedPanelStyle()
    {
        if (panelObject == null)
        {
            return;
        }

        Transform panelTransform = panelObject.transform.Find("Panel");
        if (panelTransform == null)
        {
            return;
        }

        Image panelImage = panelTransform.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = MenuTheme.WindowBg;
        }

        MenuTheme.EnsureBorder(panelTransform.gameObject, MenuTheme.AccentFrameOutline, 1.8f);
        MenuTheme.AttachPanelAnimation(panelTransform.gameObject);
        EnsureCloseButton(panelTransform);

        if (titleText != null)
        {
            MenuTheme.ApplyTextStyle(titleText, true);
            titleText.color = MenuTheme.TitleColor;
        }
        if (hintText != null)
        {
            MenuTheme.ApplyTextStyle(hintText);
            hintText.color = MenuTheme.SubtitleColor;
        }
    }

    private void ClearRuntimeObjects()
    {
        ResetNodeHoverVisual();
        ClearHoverPreview();
        reachableAnimVisuals.Clear();
        animatedHopDashes.Clear();
        nextHopGuideRoot = null;
        currentPlayerArrowRect = null;
        for (int i = runtimeObjects.Count - 1; i >= 0; i--)
        {
            if (runtimeObjects[i] != null)
            {
                Destroy(runtimeObjects[i]);
            }
        }

        runtimeObjects.Clear();
    }

    private void AddHoverPreviewHandlers(GameObject target, SectorMapNode node, bool enabled, Image fill, Image reachableOutline)
    {
        if (target == null || node == null)
        {
            return;
        }

        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = target.AddComponent<EventTrigger>();
        }

        trigger.triggers ??= new List<EventTrigger.Entry>();
        trigger.triggers.Clear();

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            ShowHoverPreview(node, enabled);
            SetNodeHoverVisual(node, fill, reachableOutline, enabled);
        });
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            ResetNodeHoverVisual();
            ClearHoverPreview();
        });
        trigger.triggers.Add(exit);
    }

    private void ShowHoverPreview(SectorMapNode hoveredNode, bool showRoutePreview)
    {
        ClearHoverPreview();
                if (hintText != null)
        {
            hintText.text = "Выберите следующий сектор";
        }
        if (hoveredNode == null || !nodeAnchors.TryGetValue(hoveredNode, out Vector2 hoveredPos))
        {
            return;
        }

        RectTransform hoverRoot = new GameObject("HoverPreviewLines", typeof(RectTransform)).GetComponent<RectTransform>();
        hoverRoot.SetParent(mapRoot, false);
        Stretch(hoverRoot);
        hoverPreviewObjects.Add(hoverRoot.gameObject);
        CreateSectorEffectTooltip(hoverRoot, hoveredNode);
        if (!showRoutePreview)
        {
            return;
        }

        // Скрываем движущийся пунктир ТОЛЬКО того сектора, на который навёлся игрок (остальные остаются)
        for (int i = 0; i < animatedHopDashes.Count; i++)
        {
            AnimatedHopDash d = animatedHopDashes[i];
            if (d != null && d.Rect != null)
            {
                d.Rect.gameObject.SetActive(d.TargetNode != hoveredNode);
            }
        }

        hoverPreviewObjects.Add(hoverRoot.gameObject);

        SectorMapNode current = FindCurrentNode();
        if (current != null && nodeAnchors.TryGetValue(current, out Vector2 currentPos))
        {
            CreateDashedLine(hoverRoot, currentPos, hoveredPos, hoverPreviewLineColor, hoverPreviewLineWidth);
        }

        if (hoveredNode.nextCoordinates == null)
        {
            return;
        }

        for (int i = 0; i < hoveredNode.nextCoordinates.Count; i++)
        {
            if (!nodeByCoordinates.TryGetValue(hoveredNode.nextCoordinates[i], out SectorMapNode next))
            {
                continue;
            }

            if (!nodeAnchors.TryGetValue(next, out Vector2 nextPos))
            {
                continue;
            }

            CreateDashedLine(hoverRoot, hoveredPos, nextPos, hoverPreviewLineColor, hoverPreviewLineWidth);
        }
    }

    private void CreateSectorEffectTooltip(RectTransform parent, SectorMapNode node)
    {
        if (parent == null || node == null)
        {
            return;
        }

        string title;
        string description;
        Color accent;
        if (!node.IsRevealed)
        {
            title = GameSettingsService.IsRussian ? "ТАЙНЫЙ СЕКТОР [?]" : "UNKNOWN SECTOR [?]";
            description = GameSettingsService.IsRussian
                ? "Сигналы скрыты вне радиуса сканера корабля. Приблизьтесь на карте, чтобы раскрыть угрозу и событие."
                : "Out of ship scanner range. Move closer to reveal sector signals and events.";
            accent = new Color(0.58f, 0.64f, 0.96f, 1f);
        }
        else if (node.isWormhole)
        {
            title = GameSettingsService.IsRussian ? "КРОТОВАЯ НОРА" : "WORMHOLE RIFT";
            description = GameSettingsService.IsRussian
                ? "Редкая пространственная аномалия! После зачистки переносит в СЛУЧАЙНЫЙ сектор на карте. " +
                  node.sectorEffect.GetDescription()
                : "Rare spatial rift! Teleports you to a RANDOM sector on the map.";
            accent = new Color(0.86f, 0.42f, 1f, 1f);
        }
        else if (node.isFinish)
        {
            title = GameSettingsService.IsRussian ? "ФИНАЛЬНЫЙ БОСС" : "FINAL BOSS";
            description = GameSettingsService.IsRussian ? "Главная угроза сектора. Подготовьте корабль, дронов и модули!" : "Sector boss encounter.";
            accent = new Color(1f, 0.42f, 0.28f, 1f);
        }
        else if (node.sectorEffect != SectorEffectType.None)
        {
            title = node.sectorEffect.GetDisplayName();
            description = node.sectorEffect.GetDescription();
            accent = node.sectorEffect == SectorEffectType.ConvoyEscort
                ? new Color(0.28f, 0.86f, 1f, 1f)
                : (node.sectorEffect.IsDebuff()
                    ? new Color(1f, 0.42f, 0.3f, 1f)
                    : new Color(0.35f, 1f, 0.58f, 1f));
        }
        else
        {
            return;
        }

        Transform tooltipHost = panelObject != null ? panelObject.transform.Find("Panel") : null;
        if (tooltipHost == null)
        {
            tooltipHost = parent;
        }

        Image panel = CreateImage("SectorEffectTooltip", tooltipHost, MenuTheme.WindowBg);
        panel.raycastTarget = false;
        RectTransform rt = panel.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(700f, 84f);
        rt.anchoredPosition = new Vector2(0f, 12f);
        MenuTheme.EnsureBorder(panel.gameObject, accent, 1.4f);
        panel.transform.SetAsLastSibling();
        hoverPreviewObjects.Add(panel.gameObject);

        TMP_Text titleText = CreateText("EffectTitle", panel.transform, title, 18, FontStyle.Bold, accent);
        titleText.alignment = TextAlignmentOptions.Center;
        SetRect(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -30f), new Vector2(-16f, -6f));
        hoverPreviewObjects.Add(titleText.gameObject);

        TMP_Text descriptionText = CreateText("EffectDescription", panel.transform, description, 14, FontStyle.Normal, MenuTheme.BodyTextColor);
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descriptionText.alignment = TextAlignmentOptions.Top;
        SetRect(descriptionText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(18f, 8f), new Vector2(-18f, -32f));
        hoverPreviewObjects.Add(descriptionText.gameObject);

        // Shrink/fit tooltip height tightly to text so there is no huge empty box!
        float prefH = descriptionText.GetPreferredValues(description, 664f, 0f).y;
        rt.sizeDelta = new Vector2(700f, Mathf.Clamp(prefH + 46f, 70f, 124f));
    }

    private SectorMapNode FindCurrentNode()
    {
        for (int i = 0; i < currentNodes.Count; i++)
        {
            if (currentNodes[i] != null && currentNodes[i].current)
            {
                return currentNodes[i];
            }
        }

        return null;
    }

    private void CreateDashedLine(Transform parent, Vector2 start, Vector2 end, Color color, float width)
    {
        Vector2 delta = end - start;
        float distance = delta.magnitude;
        if (distance <= 0.001f)
        {
            return;
        }

        Vector2 dir = delta / distance;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float step = Mathf.Max(1f, hoverDashLength + hoverDashGap);
        int count = Mathf.CeilToInt(distance / step);

        for (int i = 0; i < count; i++)
        {
            float segmentStart = i * step;
            float segmentLength = Mathf.Min(hoverDashLength, distance - segmentStart);
            if (segmentLength <= 0.01f)
            {
                continue;
            }

            Vector2 mid = start + dir * (segmentStart + segmentLength * 0.5f);
            Image dash = CreateImage("Dash", parent, color);
            dash.sprite = GetLineSprite();
            dash.type = Image.Type.Sliced;
            dash.raycastTarget = false;
            RectTransform rect = dash.rectTransform;
            rect.sizeDelta = new Vector2(segmentLength, width);
            rect.anchoredPosition = mid;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            hoverPreviewObjects.Add(dash.gameObject);
        }
    }

    private void ClearHoverPreview()
    {
        for (int i = hoverPreviewObjects.Count - 1; i >= 0; i--)
        {
            if (hoverPreviewObjects[i] != null)
            {
                Destroy(hoverPreviewObjects[i]);
            }
        }

        hoverPreviewObjects.Clear();
        for (int i = 0; i < animatedHopDashes.Count; i++)
        {
            AnimatedHopDash d = animatedHopDashes[i];
            if (d != null && d.Rect != null)
            {
                d.Rect.gameObject.SetActive(true);
            }
        }
        if (hintText != null && panelObject != null && panelObject.activeSelf)
        {
            hintText.text = "Выберите следующий сектор";
        }
    }

    private Sprite GetCircleSprite()
    {
        if (runtimeCircleSprite != null)
        {
            return runtimeCircleSprite;
        }

        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "SectorMapNodeCircle";
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.46f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float a = d <= radius ? 1f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        texture.Apply();
        runtimeCircleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        runtimeCircleSprite.name = "SectorMapNodeCircle";
        return runtimeCircleSprite;
    }

    private Sprite GetOutlineCircleSprite()
    {
        if (runtimeOutlineCircleSprite != null)
        {
            return runtimeOutlineCircleSprite;
        }

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "SectorMapSelectedNodeOutline";
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.46f;
        float innerRadius = radius - Mathf.Max(1f, selectedNodeOutlineWidth);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = distance <= radius && distance >= innerRadius ? 1f : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        runtimeOutlineCircleSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            size);
        runtimeOutlineCircleSprite.name = "SectorMapSelectedNodeOutline";
        return runtimeOutlineCircleSprite;
    }

    private void SetNodeHoverVisual(SectorMapNode node, Image fill, Image reachableOutline, bool enabled)
    {
        ResetNodeHoverVisual();
        if (!enabled || node == null)
        {
            return;
        }

        hoveredNode = node;
        hoveredNodeFill = fill;
        hoveredNodeOutline = reachableOutline;
        if (hoveredNodeFill != null)
        {
            hoveredNodeFill.color = reachableNodeHoverColor;
        }

        if (hoveredNodeOutline != null)
        {
            hoveredNodeOutline.color = reachableNodeHoverColor;
        }
    }

    private void ResetNodeHoverVisual()
    {
        if (hoveredNodeFill != null && hoveredNode != null)
        {
            hoveredNodeFill.color = ResolveNodeColor(hoveredNode);
        }

        if (hoveredNodeOutline != null)
        {
            hoveredNodeOutline.color = reachableNodeOutlineColor;
        }

        hoveredNodeFill = null;
        hoveredNodeOutline = null;
        hoveredNode = null;
    }

    private Sprite GetFinishGlowSprite()
    {
        if (runtimeFinishGlowSprite != null)
        {
            return runtimeFinishGlowSprite;
        }

        const int size = 96;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "SectorMapFinishGlow";
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = Mathf.Clamp01(1f - distance);
                alpha *= alpha;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        runtimeFinishGlowSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            size);
        runtimeFinishGlowSprite.name = "SectorMapFinishGlow";
        return runtimeFinishGlowSprite;
    }

    private Sprite GetLineSprite()
    {
        if (runtimeLineSprite != null)
        {
            return runtimeLineSprite;
        }

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.name = "SectorMapLine";
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        runtimeLineSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return runtimeLineSprite;
    }

    private static void EnsureEventSystem()
    {
        EventSystem[] allEventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        if (allEventSystems.Length > 0)
        {
            EventSystem keep = null;
            for (int i = 0; i < allEventSystems.Length; i++)
            {
                EventSystem candidate = allEventSystems[i];
                if (candidate == null) continue;
                if (keep == null)
                {
                    keep = candidate;
                    if (!keep.gameObject.activeSelf) keep.gameObject.SetActive(true);
                }
                else if (candidate.gameObject.activeSelf)
                {
                    candidate.enabled = false;
                    candidate.gameObject.SetActive(false);
                }
            }
            if (keep != null) return;
        }

        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        go.transform.SetAsLastSibling();
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string content, int size, FontStyle style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = color;
        MenuTheme.ApplyTextStyle(text, style == FontStyle.Bold && size >= 16);
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite playerArrowSprite;
    private static Sprite GetPlayerArrowSprite()
    {
        if (playerArrowSprite != null) return playerArrowSprite;
        const int sz = 24;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                // Треугольная стрелка, указывающая вниз на текущую ноду
                float ny = y / (float)(sz - 1); // 0 низ, 1 верх
                float halfW = ny * 0.45f;
                float nx = Mathf.Abs((x - sz * 0.5f) / (sz * 0.5f));
                bool inside = nx <= halfW && ny >= 0.08f && ny <= 0.92f;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        playerArrowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 24f);
        return playerArrowSprite;
    }

    private void Update()
    {
        if (!IsVisible)
        {
            return;
        }

        float t = Time.unscaledTime;
        for (int i = 0; i < animatedHopDashes.Count; i++)
        {
            AnimatedHopDash d = animatedHopDashes[i];
            if (d == null || d.Rect == null || d.UsableDist <= 2f) continue;
            float pos = Mathf.Repeat(d.BaseOffset + t * d.Speed, d.UsableDist);
            float endPos = Mathf.Min(d.UsableDist, pos + d.DashLen);
            float visibleLen = Mathf.Max(0f, endPos - pos);
            d.Rect.anchoredPosition = d.Start + d.Dir * (pos + visibleLen * 0.5f);
            d.Rect.sizeDelta = new Vector2(visibleLen, d.Rect.sizeDelta.y);
            if (d.Img != null)
            {
                float edgeFade = Mathf.Clamp01(Mathf.Min(pos / 18f, (d.UsableDist - pos) / 18f));
                Color c = d.Img.color;
                c.a = d.BaseAlpha * Mathf.Lerp(0.35f, 1.35f, edgeFade);
                d.Img.color = c;
            }
        }
        for (int i = 0; i < reachableAnimVisuals.Count; i++)
        {
            ReachableNodeAnimVisual v = reachableAnimVisuals[i];
            if (v == null) continue;

            bool isHovered = v.OutlineImage != null && v.OutlineImage == hoveredNodeOutline;
            Color activeTint = isHovered ? reachableNodeHoverColor : v.BaseAccent;
            float speedMul = isHovered ? 1.45f : 1f;

            if (v.OutlineRect != null && v.OutlineImage != null)
            {
                float breath = Mathf.Sin(t * 3.4f * speedMul + v.PhaseOffset);
                float ringScale = (isHovered ? 1.12f : 1.02f) + breath * 0.07f;
                v.OutlineRect.localScale = new Vector3(ringScale, ringScale, 1f);
                Color ringCol = activeTint;
                ringCol.a = isHovered ? 1f : Mathf.Lerp(0.75f, 1f, 0.5f + 0.5f * breath);
                v.OutlineImage.color = ringCol;
            }

            if (v.PulseRect != null && v.PulseImage != null)
            {
                float p = Mathf.Repeat(t * 0.72f * speedMul + v.PhaseOffset, 1f);
                float eased = 1f - (1f - p) * (1f - p);
                float pulseScale = Mathf.Lerp(0.95f, isHovered ? 2.05f : 1.82f, eased);
                v.PulseRect.localScale = new Vector3(pulseScale, pulseScale, 1f);
                Color pCol = activeTint;
                pCol.a = (1f - p) * (1f - p) * (isHovered ? 0.95f : 0.78f);
                v.PulseImage.color = pCol;
            }

            if (v.GlowRect != null && v.GlowImage != null)
            {
                float glowWave = 0.5f + 0.5f * Mathf.Sin(t * 3.0f + v.PhaseOffset);
                float glowScale = (isHovered ? 1.25f : 1.0f) + glowWave * 0.25f;
                v.GlowRect.localScale = new Vector3(glowScale, glowScale, 1f);
                Color gCol = activeTint;
                gCol.a = Mathf.Lerp(0.20f, isHovered ? 0.65f : 0.46f, glowWave);
                v.GlowImage.color = gCol;
            }

            if (v.TicksRect != null && v.TicksImage != null)
            {
                v.TicksRect.localRotation = Quaternion.Euler(0f, 0f, -t * (isHovered ? 85f : 38f) + v.PhaseOffset * 40f);
                float tickScale = isHovered ? 1.15f : 1.0f;
                v.TicksRect.localScale = new Vector3(tickScale, tickScale, 1f);
                Color tCol = activeTint;
                tCol.a = isHovered ? 1f : 0.85f;
                v.TicksImage.color = tCol;
            }
        }

        if (currentPlayerArrowRect != null)
        {
            float bob = Mathf.Sin(t * 4.4f) * 5.0f * currentPlayerArrowDir;
            float pulse = 1f + 0.14f * Mathf.Sin(t * 4.4f);
            currentPlayerArrowRect.anchoredPosition = new Vector2(0f, currentPlayerArrowBaseY + bob);
            currentPlayerArrowRect.localScale = new Vector3(pulse, pulse, 1f);
        }
    }

    private static Sprite GetTargetTicksSprite()
    {
        if (runtimeTargetTicksSprite != null) return runtimeTargetTicksSprite;
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2((sz - 1) * 0.5f, (sz - 1) * 0.5f);
        float maxR = sz * 0.48f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                Vector2 d = new Vector2(x - c.x, y - c.y);
                float dist = d.magnitude / maxR;
                float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                float modAngle = Mathf.Repeat(angle + 45f, 90f) - 45f;
                bool inArc = Mathf.Abs(modAngle) <= 13f;
                bool inBand = dist >= 0.80f && dist <= 0.96f;
                float edgeSoft = inArc && inBand
                    ? Mathf.Clamp01(1f - Mathf.Abs(dist - 0.88f) / 0.10f)
                    : 0f;
                tex.SetPixel(x, y, edgeSoft > 0.01f ? new Color(1f, 1f, 1f, edgeSoft) : Color.clear);
            }
        }
        tex.Apply();
        runtimeTargetTicksSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
        return runtimeTargetTicksSprite;
    }
}
