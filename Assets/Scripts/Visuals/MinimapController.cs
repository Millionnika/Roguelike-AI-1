using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections.Generic;

[DisallowMultipleComponent]
public sealed class MinimapController : MonoBehaviour
{
    [Header("Миникарта")]
    [Tooltip("Включает или отключает систему миникарты. Если выключено, панель скрывается и камера миникарты не создается.")]
    [SerializeField] private bool minimapEnabled = true;
    [Tooltip("Размер области обзора миникарты (ортографический размер камеры). Больше значение = дальше «отъезд» камеры.")]
    [SerializeField, Min(2f)] private float minimapOrthoSize = 20f;
    [Tooltip("Минимальный zoom миникарты (меньше = ближе).")]
    [SerializeField, Min(2f)] private float minimapMinOrthoSize = 12f;
    [Tooltip("Максимальный zoom миникарты (больше = дальше).")]
    [SerializeField, Min(2f)] private float minimapMaxOrthoSize = 48f;
    [Tooltip("Шаг zoom миникарты для кнопок +/- .")]
    [SerializeField, Min(0.5f)] private float minimapZoomStep = 4f;
    [Tooltip("Базовый размер панели миникарты в пикселях. Используется для расчета разрешения RenderTexture.")]
    [SerializeField, Min(96f)] private float minimapPanelSize = 200f;
    [Tooltip("Цвет фона миникарты (используется как цвет очистки камеры).")]
    [SerializeField] private Color minimapBackgroundColor = new Color(0.03f, 0.08f, 0.14f, 0.82f);
    [Header("Маркеры миникарты")]
    [SerializeField] private bool showEntityMarkers = true;
    [SerializeField, Range(0.6f, 1f)] private float markerEdgeClamp = 0.92f;
    [SerializeField, Min(2f)] private float enemyMarkerMinSize = 3f;
    [SerializeField, Min(2f)] private float enemyMarkerMaxSize = 8f;
    [SerializeField, Min(2f)] private float baseMarkerSize = 7f;
    [SerializeField, Min(2f)] private float portalMarkerSize = 9f;
    [SerializeField] private Color enemyMarkerColor = new Color(1f, 0.34f, 0.34f, 0.95f);
    [SerializeField] private Color baseMarkerColor = new Color(1f, 0.75f, 0.32f, 0.98f);
    [SerializeField] private Color portalMarkerColor = new Color(0.48f, 0.94f, 1f, 0.98f);

    private PlayerShip player;
    private Transform boundUiRoot;
    private SpaceCombatSceneController sceneController;
    private Camera minimapCamera;
    private RenderTexture minimapRenderTexture;
    private RawImage minimapRawImage;
    private RectTransform minimapPanelRect;
    private Button zoomInButton;
    private Button zoomOutButton;
    private TMP_Text zoomInLabel;
    private TMP_Text zoomOutLabel;
    private RectTransform markerLayerRect;
    private Sprite markerSprite;
    private readonly List<Image> enemyMarkers = new List<Image>(32);
    private readonly List<Image> baseMarkers = new List<Image>(8);
    private readonly List<Image> alliedBaseMarkers = new List<Image>(4);
    private Image portalMarker;
    private Image eventMarker;
    private Image playerMarker;

    private Sprite playerMarkerSprite;
    private Sprite portalMarkerSprite;
    [SerializeField] private Color alliedBaseMarkerColor = new Color(0.2f, 1f, 0.42f, 0.98f);


    public void Initialize(PlayerShip playerShip, Transform uiRoot)
    {
        player = playerShip;
        BindUi(uiRoot);
    }

public void RefreshForSector(PlayerShip playerShip, Transform uiRoot)
    {
        ResetMarkerPool();
        player = playerShip;
        sceneController = FindAnyObjectByType<SpaceCombatSceneController>();
        BindUi(uiRoot);
    }

public void SetPlayer(PlayerShip playerShip)
    {
        player = playerShip;
    }

public void BindUi(Transform uiRoot)
    {
        boundUiRoot = uiRoot;
        EnsureMinimap(uiRoot);
    }

public void Tick()
    {
        sceneController ??= FindAnyObjectByType<SpaceCombatSceneController>();
        if (player == null && sceneController != null)
        {
            player = sceneController.ResolveActivePlayerForAutoPilot();
        }

        if (minimapCamera == null || markerLayerRect == null)
        {
            EnsureMinimap(boundUiRoot);
        }

        if (!minimapEnabled || minimapCamera == null || player == null || player.Transform == null)
        {
            return;
        }

        HandleManualZoomInput();
        minimapCamera.orthographicSize = minimapOrthoSize;
        Vector3 playerPosition = player.Transform.position;
        minimapCamera.transform.position = new Vector3(playerPosition.x, playerPosition.y, -40f);
        minimapCamera.transform.rotation = Quaternion.identity;

        // Smooth lightweight radar sweep arm rotation (paused on Low-End).
        if (radarSweepRect != null)
        {
            bool showSweep = !GameSettingsService.IsLowEndGraphics;
            if (radarSweepRect.gameObject.activeSelf != showSweep) radarSweepRect.gameObject.SetActive(showSweep);
            if (showSweep) radarSweepRect.Rotate(0f, 0f, -82f * Time.unscaledDeltaTime);
        }

        // Render minimap camera & move UI markers at ~5 Hz (Original) or ~1.5 Hz (Low-End) with zero post-processing.
        if (Time.unscaledTime >= nextMinimapRefreshTime)
        {
            nextMinimapRefreshTime = Time.unscaledTime + (GameSettingsService.IsLowEndGraphics ? 0.65f : 0.20f);
            if (minimapCamera.enabled) minimapCamera.enabled = false;
            minimapCamera.Render();
            UpdateMarkers(playerPosition);
            if (radarRangeText != null)
            {
                radarRangeText.text = Mathf.RoundToInt(minimapOrthoSize) + "m";
            }
        }
    }

    private float nextMinimapRefreshTime;
    private RectTransform radarSweepRect;
    private TMP_Text radarRangeText;
    private static Sprite radarSweepSprite;

    public void ZoomIn()
    {
        minimapOrthoSize = Mathf.Max(minimapMinOrthoSize, minimapOrthoSize - Mathf.Max(0.1f, minimapZoomStep));
        ApplyZoomToCamera();
    }

    public void ZoomOut()
    {
        minimapOrthoSize = Mathf.Min(minimapMaxOrthoSize, minimapOrthoSize + Mathf.Max(0.1f, minimapZoomStep));
        ApplyZoomToCamera();
    }

    public void Cleanup()
    {
        if (minimapRenderTexture != null)
        {
            if (minimapRawImage != null && minimapRawImage.texture == minimapRenderTexture)
            {
                minimapRawImage.texture = null;
            }
            minimapRenderTexture.Release();
            Destroy(minimapRenderTexture);
            minimapRenderTexture = null;
        }

        if (minimapCamera != null)
        {
            Destroy(minimapCamera.gameObject);
            minimapCamera = null;
        }

        markerLayerRect = null;
        portalMarker = null;
        enemyMarkers.Clear();
        baseMarkers.Clear();
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    private void EnsureMinimap(Transform uiRoot)
    {
        if (!minimapEnabled || uiRoot == null)
        {
            if (minimapPanelRect != null)
            {
                minimapPanelRect.gameObject.SetActive(false);
            }
            return;
        }

        Transform minimapPanel = uiRoot.Find("MinimapPanel");
        if (minimapPanel == null)
        {
            GameObject panelObject = new GameObject("MinimapPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
            panelObject.transform.SetParent(uiRoot, false);
            RectTransform panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(18f, -18f);
            panelRect.sizeDelta = new Vector2(minimapPanelSize, minimapPanelSize);
            panelObject.GetComponent<Image>().color = minimapBackgroundColor;
            minimapPanel = panelObject.transform;
        }

        minimapPanelRect = minimapPanel.GetComponent<RectTransform>();
        if (minimapPanelRect != null)
        {
            minimapPanelRect.gameObject.SetActive(true);
        }
        minimapRawImage = minimapPanel.GetComponentInChildren<RawImage>(true);
        if (minimapRawImage == null)
        {
            GameObject rawObject = new GameObject("MinimapRaw", typeof(RectTransform), typeof(RawImage));
            rawObject.transform.SetParent(minimapPanel, false);
            RectTransform rawRect = rawObject.GetComponent<RectTransform>();
            rawRect.anchorMin = new Vector2(0.5f, 0.5f);
            rawRect.anchorMax = new Vector2(0.5f, 0.5f);
            rawRect.pivot = new Vector2(0.5f, 0.5f);
            rawRect.anchoredPosition = Vector2.zero;
            rawRect.sizeDelta = new Vector2(minimapPanelSize - 8f, minimapPanelSize - 8f);
            minimapRawImage = rawObject.GetComponent<RawImage>();
        }
        minimapPanel.SetAsLastSibling();
        markerLayerRect = EnsureMarkerLayer(minimapPanel, minimapRawImage);
        EnsureMarkerAssets();

        if (minimapCamera == null)
        {
            GameObject minimapCameraObject = new GameObject("MinimapCamera");
            minimapCameraObject.transform.SetParent(transform, false);
            minimapCamera = minimapCameraObject.AddComponent<Camera>();
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = minimapOrthoSize;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = minimapBackgroundColor;
            minimapCamera.cullingMask = ~0;
            minimapCamera.nearClipPlane = 0.1f;
            minimapCamera.farClipPlane = 200f;
            minimapCamera.depth = -50f;
        }

        int rtSize = Mathf.RoundToInt(Mathf.Clamp(minimapPanelSize * 1.2f, 128f, 1024f));
        if (minimapRenderTexture == null || minimapRenderTexture.width != rtSize || minimapRenderTexture.height != rtSize)
        {
            if (minimapRenderTexture != null)
            {
                minimapRenderTexture.Release();
                Destroy(minimapRenderTexture);
            }

            minimapRenderTexture = new RenderTexture(rtSize, rtSize, 16, RenderTextureFormat.ARGB32);
            minimapRenderTexture.name = "Minimap_RT";
            minimapRenderTexture.Create();
        }

        minimapCamera.targetTexture = minimapRenderTexture;
        minimapCamera.enabled = false; // Manually rendered at ~5 Hz in Tick() instead of every frame!
        minimapCamera.allowHDR = false;
        minimapCamera.allowMSAA = false;
        var urpCamData = minimapCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (urpCamData == null) urpCamData = minimapCamera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (urpCamData != null)
        {
            urpCamData.renderPostProcessing = false;
            urpCamData.renderShadows = false;
            urpCamData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;
        }
        if (minimapRawImage != null)
        {
            minimapRawImage.texture = minimapRenderTexture;
            minimapRawImage.raycastTarget = false;
            EnsureRadarGridOverlay(minimapRawImage.transform);
            EnsureRadarSweepOverlay(minimapRawImage.transform);
        }

        EnsureRadarRangeBadge(minimapPanel);
        MenuTheme.EnsureBorder(minimapPanel.gameObject, new Color(0.24f, 0.84f, 1f, 0.85f), 1.6f);
        EnsureZoomUi(minimapPanel);
        Transform border = minimapPanel.Find("ReadableBorder");
        if (border != null)
        {
            border.SetAsFirstSibling();
        }
        if (markerLayerRect != null)
        {
            markerLayerRect.SetAsLastSibling();
        }
        if (zoomInButton != null) zoomInButton.transform.SetAsLastSibling();
        if (zoomOutButton != null) zoomOutButton.transform.SetAsLastSibling();

        ClampZoomBounds();
        ApplyZoomToCamera();
    }

    private static Sprite radarOverlaySprite;
    private static void EnsureRadarGridOverlay(Transform parent)
    {
        Transform existingOverlay = parent.Find("RadarGridOverlay");
        if (existingOverlay != null)
        {
            existingOverlay.gameObject.SetActive(true);
            return;
        }

        if (radarOverlaySprite == null)
        {
            // High-resolution 512x512 bilinear SDF anti-aliased tactical radar grid (zero stair-stepping!)
            const int sz = 512;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = sz * 0.5f;
            Color32[] pixels = new Color32[sz * sz];
            float r1 = sz * 0.16f;
            float r2 = sz * 0.31f;
            float r3 = sz * 0.455f;

            for (int y = 0; y < sz; y++)
            {
                float dy = (y + 0.5f) - half;
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    // Soft subtle radial radar dish vignette (transparent so ships underneath stay crisp!)
                    float dish = Mathf.Clamp01(1f - d / (r3 * 1.08f));
                    float alpha = dish * dish * 0.035f;

                    // Subtle anti-aliased concentric rings (SDF smoothstep)
                    float a1 = Mathf.Clamp01(1.25f - Mathf.Abs(d - r1)) * 0.14f;
                    float a2 = Mathf.Clamp01(1.25f - Mathf.Abs(d - r2)) * 0.16f;
                    float a3 = Mathf.Clamp01(1.65f - Mathf.Abs(d - r3)) * 0.34f;
                    alpha = Mathf.Max(alpha, Mathf.Max(a1, Mathf.Max(a2, a3)));

                    // Subtle thin dashed crosshair lines inside outer ring
                    if (d < r3 - 2f && d > 10f)
                    {
                        float axH = Mathf.Clamp01(1.0f - Mathf.Abs(dy)) * 0.09f;
                        float axV = Mathf.Clamp01(1.0f - Mathf.Abs(dx)) * 0.09f;
                        float dash = 0.55f + 0.45f * Mathf.Sin(d * 0.36f);
                        alpha = Mathf.Max(alpha, Mathf.Max(axH, axV) * dash);
                    }

                    // Crisp compass degree tick marks along outer rim (every 15° minor, 90° major)
                    if (d >= r3 - 9f && d <= r3 + 2f)
                    {
                        float deg = Mathf.Repeat(ang * Mathf.Rad2Deg + 360f, 360f);
                        float m15 = Mathf.Abs(Mathf.DeltaAngle(deg, Mathf.Round(deg / 15f) * 15f));
                        float m90 = Mathf.Abs(Mathf.DeltaAngle(deg, Mathf.Round(deg / 90f) * 90f));
                        if (m90 < 0.7f && d >= r3 - 9f) alpha = Mathf.Max(alpha, 0.42f);
                        else if (m15 < 0.45f && d >= r3 - 5f) alpha = Mathf.Max(alpha, 0.24f);
                    }

                    Color col = new Color(0.24f, 0.86f, 1f, Mathf.Clamp01(alpha));
                    pixels[y * sz + x] = col;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            radarOverlaySprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 256f);
            radarOverlaySprite.hideFlags = HideFlags.HideAndDontSave;
        }

        GameObject go = new GameObject("RadarGridOverlay", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.sprite = radarOverlaySprite;
        img.raycastTarget = false;
    }

    private void EnsureRadarSweepOverlay(Transform parent)
    {
        if (parent == null) return;
        Transform existing = parent.Find("RadarSweepOverlay");
        if (existing != null)
        {
            radarSweepRect = existing as RectTransform;
            return;
        }

        if (radarSweepSprite == null)
        {
            const int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = x + 0.5f - half;
                float dy = y + 0.5f - half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 58f || d < 2f) { tex.SetPixel(x, y, Color.clear); continue; }
                float ang = Mathf.Atan2(dy, dx);
                // Crisp trailing wedge pointing +Y (0..~50 deg behind leading edge)
                float delta = Mathf.Repeat(Mathf.PI * 0.5f - ang, Mathf.PI * 2f);
                if (delta > 0.85f) { tex.SetPixel(x, y, Color.clear); continue; }
                float trail = Mathf.Pow(1f - delta / 0.85f, 2.2f);
                float edge = delta < 0.045f ? 0.42f : 0f;
                float a = Mathf.Clamp01(trail * 0.22f + edge) * Mathf.Clamp01(d / 10f);
                tex.SetPixel(x, y, new Color(0.24f, 0.94f, 1f, a));
            }
            tex.Apply();
            radarSweepSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
            radarSweepSprite.hideFlags = HideFlags.HideAndDontSave;
        }

        GameObject go = new GameObject("RadarSweepOverlay", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        radarSweepRect = go.GetComponent<RectTransform>();
        radarSweepRect.anchorMin = Vector2.zero;
        radarSweepRect.anchorMax = Vector2.one;
        radarSweepRect.offsetMin = Vector2.zero;
        radarSweepRect.offsetMax = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.sprite = radarSweepSprite;
        img.raycastTarget = false;
    }

    private void EnsureRadarRangeBadge(Transform minimapPanel)
    {
        if (minimapPanel == null) return;
        Transform existing = minimapPanel.Find("RadarRangeBadge");
        if (existing != null)
        {
            radarRangeText = existing.GetComponent<TMP_Text>();
            return;
        }
        radarRangeText = MenuTheme.CreateText("RadarRangeBadge", minimapPanel, Mathf.RoundToInt(minimapOrthoSize) + "m", 10, FontStyles.Bold, new Color(0.42f, 0.92f, 1f, 0.9f));
        radarRangeText.alignment = TextAlignmentOptions.BottomRight;
        radarRangeText.raycastTarget = false;
        MenuTheme.SetAnchoredRect(radarRangeText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-56f, 4f), new Vector2(-6f, 20f));
    }

    private RectTransform EnsureMarkerLayer(Transform minimapPanel, RawImage raw)
    {
        if (minimapPanel == null)
        {
            return null;
        }

        Transform existing = minimapPanel.Find("MarkerLayer");
        RectTransform layer = existing != null ? existing.GetComponent<RectTransform>() : null;
        if (layer == null)
        {
            GameObject layerObject = new GameObject("MarkerLayer", typeof(RectTransform));
            layerObject.transform.SetParent(minimapPanel, false);
            layer = layerObject.GetComponent<RectTransform>();
        }

        if (raw != null)
        {
            RectTransform rawRect = raw.rectTransform;
            layer.anchorMin = rawRect.anchorMin;
            layer.anchorMax = rawRect.anchorMax;
            layer.pivot = rawRect.pivot;
            layer.anchoredPosition = rawRect.anchoredPosition;
            layer.sizeDelta = rawRect.sizeDelta;
        }
        else
        {
            layer.anchorMin = new Vector2(0.5f, 0.5f);
            layer.anchorMax = new Vector2(0.5f, 0.5f);
            layer.pivot = new Vector2(0.5f, 0.5f);
            layer.anchoredPosition = Vector2.zero;
            layer.sizeDelta = new Vector2(minimapPanelSize, minimapPanelSize);
        }

        layer.SetAsLastSibling();
        if (zoomInButton != null) zoomInButton.transform.SetAsLastSibling();
        if (zoomOutButton != null) zoomOutButton.transform.SetAsLastSibling();
        return layer;
    }

private void EnsureMarkerAssets()
    {
        if (markerSprite != null && playerMarkerSprite != null && portalMarkerSprite != null)
        {
            return;
        }

        Texture2D squareTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        squareTexture.SetPixel(0, 0, Color.white);
        squareTexture.Apply();
        markerSprite = Sprite.Create(squareTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        markerSprite.name = "MinimapSquareMarkerSprite_Runtime";

        Texture2D circleTexture = new Texture2D(17, 17, TextureFormat.RGBA32, false);
        for (int y = 0; y < 17; y++)
        {
            for (int x = 0; x < 17; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(8f, 8f));
                circleTexture.SetPixel(x, y, distance <= 7.2f ? Color.white : Color.clear);
            }
        }
        circleTexture.Apply();
        portalMarkerSprite = Sprite.Create(circleTexture, new Rect(0f, 0f, 17f, 17f), new Vector2(0.5f, 0.5f), 17f);
        portalMarkerSprite.name = "MinimapPortalCircleSprite_Runtime";

        // Crisp 64x64 transparent-background chevron triangle for player (fixes square block behind player!)
        const int triSz = 64;
        Texture2D triangleTexture = new Texture2D(triSz, triSz, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        Color32[] triPx = new Color32[triSz * triSz];
        for (int y = 0; y < triSz; y++)
        {
            float ny = (y + 0.5f) / triSz; // 0 bottom, 1 tip
            for (int x = 0; x < triSz; x++)
            {
                float nx = Mathf.Abs(((x + 0.5f) / triSz) - 0.5f) * 2f; // 0 center, 1 edge
                // Sleek chevron arrow: nose at top (ny=0.92), notched tail at bottom
                float halfW = Mathf.Clamp01((0.92f - ny) / 0.80f) * 0.76f;
                bool inBody = ny <= 0.92f && ny >= 0.12f && nx <= halfW;
                float notchY = 0.12f + (1f - Mathf.Clamp01(nx / 0.76f)) * 0.24f;
                bool inArrow = inBody && ny >= notchY;
                float edgeSoft = inArrow ? 1f : 0f;
                if (inArrow)
                {
                    float dSide = Mathf.Max(0f, halfW - nx);
                    edgeSoft = Mathf.Clamp01(dSide * 18f);
                }
                triPx[y * triSz + x] = inArrow ? new Color32(255, 255, 255, (byte)(edgeSoft * 255)) : new Color32(0, 0, 0, 0);
            }
        }
        triangleTexture.SetPixels32(triPx);
        triangleTexture.Apply(false, true);
        playerMarkerSprite = Sprite.Create(triangleTexture, new Rect(0f, 0f, triSz, triSz), new Vector2(0.5f, 0.5f), triSz);
        playerMarkerSprite.name = "MinimapPlayerTriangleSprite_Runtime";
    }

private void UpdateMarkers(Vector3 playerPosition)
    {
        if (markerLayerRect == null || player == null || player.Transform == null)
        {
            SetAllMarkerInactive();
            return;
        }

        playerMarker ??= EnsurePlayerMarker();
        playerMarker.gameObject.SetActive(true);
        SetMarker(playerMarker.rectTransform, Vector2.zero, 19f);
        float playerAngle = Mathf.Atan2(player.Transform.up.y, player.Transform.up.x) * Mathf.Rad2Deg - 90f;
        playerMarker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, playerAngle);

        if (!showEntityMarkers)
        {
            SetAllMarkerInactive();
            return;
        }

        sceneController ??= FindAnyObjectByType<SpaceCombatSceneController>();
        if (sceneController == null)
        {
            SetEntityMarkersInactive();
            return;
        }

        IReadOnlyList<EnemyShip> enemies = sceneController.ActiveEnemies;
        IReadOnlyList<EnemyBaseLair> enemyBases = sceneController.ActiveEnemyBases;
        IReadOnlyList<AlliedRepairBase> alliedBases = sceneController.ActiveAlliedBases;
        Transform portal = sceneController.ActivePortalTransform;

        int aliveEnemyCount = 0;
        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyShip enemy = enemies[i];
                if (enemy == null || !enemy.IsAlive() || enemy.Transform == null)
                {
                    continue;
                }

                Image marker = EnsureMarker(enemyMarkers, aliveEnemyCount, "EnemyMarker_");
                bool isBoss = enemy.IsBoss;
                bool isElite = !isBoss && enemy.IsElite;
                marker.sprite = isBoss ? portalMarkerSprite : markerSprite;
                marker.color = isBoss
                    ? new Color(1f, 0.22f, 0.28f, 1f)
                    : (isElite ? new Color(1f, 0.72f, 0.16f, 1f) : enemyMarkerColor);
                marker.rectTransform.localRotation = isElite ? Quaternion.Euler(0f, 0f, 45f) : Quaternion.identity;
                float dist = Vector2.Distance(playerPosition, enemy.Transform.position);
                float t = 1f - Mathf.Clamp01(dist / Mathf.Max(1f, minimapOrthoSize));
                float baseSz = Mathf.Lerp(enemyMarkerMinSize, enemyMarkerMaxSize, t);
                float sz = isBoss ? baseSz * 1.65f : (isElite ? baseSz * 1.25f : baseSz * 0.85f);
                SetMarker(marker.rectTransform, (Vector2)(enemy.Transform.position - playerPosition), sz);
                aliveEnemyCount++;
            }
        }
        SetMarkersActive(enemyMarkers, aliveEnemyCount);

        int aliveEnemyBaseCount = 0;
        if (enemyBases != null)
        {
            for (int i = 0; i < enemyBases.Count; i++)
            {
                EnemyBaseLair baseLair = enemyBases[i];
                if (baseLair == null || !baseLair.IsAlive)
                {
                    continue;
                }

                Image marker = EnsureMarker(baseMarkers, aliveEnemyBaseCount, "EnemyBaseMarker_");
                marker.sprite = markerSprite;
                marker.color = baseMarkerColor;
                SetMarker(marker.rectTransform, (Vector2)(baseLair.transform.position - playerPosition), baseMarkerSize * GetMarkerScale(baseLair.transform.position - playerPosition));
                aliveEnemyBaseCount++;
            }
        }
        SetMarkersActive(baseMarkers, aliveEnemyBaseCount);

        int aliveAlliedBaseCount = 0;
        if (alliedBases != null)
        {
            for (int i = 0; i < alliedBases.Count; i++)
            {
                AlliedRepairBase alliedBase = alliedBases[i];
                if (alliedBase == null || alliedBase.transform == null || !alliedBase.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Image marker = EnsureMarker(alliedBaseMarkers, aliveAlliedBaseCount, "AlliedBaseMarker_");
                marker.sprite = markerSprite;
                marker.color = alliedBaseMarkerColor;
                SetMarker(marker.rectTransform, (Vector2)(alliedBase.transform.position - playerPosition), baseMarkerSize * 1.15f * GetMarkerScale(alliedBase.transform.position - playerPosition));
                aliveAlliedBaseCount++;
            }
        }
        SetMarkersActive(alliedBaseMarkers, aliveAlliedBaseCount);

        if (portal != null)
        {
            portalMarker ??= EnsureSingleMarker("PortalMarker");
            portalMarker.sprite = portalMarkerSprite;
            portalMarker.color = portalMarkerColor;
            portalMarker.gameObject.SetActive(true);
            SetMarker(portalMarker.rectTransform, (Vector2)(portal.position - playerPosition), portalMarkerSize * 1.1f * GetMarkerScale(portal.position - playerPosition));
        }
        else if (portalMarker != null)
        {
            portalMarker.gameObject.SetActive(false);
        }

        // Bright pulsing golden marker for active sector events (DerelictCache / GoldenCourier / ConvoyEscort)!
        Transform activeEvTf = sceneController != null ? sceneController.ActiveEventTargetTransform : null;
        if (activeEvTf != null)
        {
            eventMarker ??= EnsureSingleMarker("EventMarker");
            eventMarker.sprite = markerSprite;
            float pulse = 0.85f + 0.30f * Mathf.Sin(Time.time * 6f);
            eventMarker.color = new Color(1f, 0.84f, 0.16f, 1f);
            eventMarker.gameObject.SetActive(true);
            SetMarker(eventMarker.rectTransform, (Vector2)(activeEvTf.position - playerPosition), 10f * pulse);
        }
        else if (eventMarker != null)
        {
            eventMarker.gameObject.SetActive(false);
        }
    }

        private Image EnsurePlayerMarker()
    {
        if (playerMarker != null)
        {
            return playerMarker;
        }

        EnsureMarkerAssets();
        playerMarker = CreateMarkerObject("PlayerMarker");
        playerMarker.sprite = playerMarkerSprite;
        playerMarker.color = new Color(0.45f, 0.95f, 1f, 1f);
        return playerMarker;
    }

private Image EnsureSingleMarker(string name)
    {
        return CreateMarkerObject(name);
    }

    private Image EnsureMarker(List<Image> pool, int index, string namePrefix)
    {
        while (pool.Count <= index)
        {
            pool.Add(CreateMarkerObject(namePrefix + pool.Count));
        }

        Image marker = pool[index];
        marker.gameObject.SetActive(true);
        return marker;
    }

    private Image CreateMarkerObject(string objectName)
    {
        EnsureMarkerAssets();
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(markerLayerRect, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.one * 8f;

        Image image = go.GetComponent<Image>();
        image.sprite = markerSprite;
        image.raycastTarget = false;
        image.color = Color.white;
        return image;
    }

    private float GetMarkerScale(Vector2 worldDelta)
    {
        float distanceFromCenter = worldDelta.magnitude;
        float edge01 = Mathf.Clamp01(distanceFromCenter / Mathf.Max(1f, minimapOrthoSize));
        return Mathf.Lerp(0.35f, 1f, 1f - edge01);
    }

private void SetMarker(RectTransform rect, Vector2 worldDelta, float size)
    {
        if (rect == null || markerLayerRect == null)
        {
            return;
        }

        float halfW = markerLayerRect.rect.width * 0.5f;
        float halfH = markerLayerRect.rect.height * 0.5f;
        float safeHalfW = Mathf.Max(4f, halfW * Mathf.Clamp(markerEdgeClamp, 0.6f, 1f));
        float safeHalfH = Mathf.Max(4f, halfH * Mathf.Clamp(markerEdgeClamp, 0.6f, 1f));
        float worldRadius = Mathf.Max(1f, minimapOrthoSize);

        Vector2 normalized = worldDelta / worldRadius;
        Vector2 panelPos = new Vector2(normalized.x * safeHalfW, normalized.y * safeHalfH);

        float clampScale = Mathf.Max(Mathf.Abs(panelPos.x) / safeHalfW, Mathf.Abs(panelPos.y) / safeHalfH);
        if (clampScale > 1f)
        {
            panelPos /= clampScale;
        }

        rect.anchoredPosition = panelPos;
        float clampedSize = Mathf.Max(2f, size);
        rect.sizeDelta = new Vector2(clampedSize, clampedSize);
    }

private void ResetMarkerPool()
    {
        for (int i = 0; i < enemyMarkers.Count; i++) if (enemyMarkers[i] != null) Destroy(enemyMarkers[i].gameObject);
        for (int i = 0; i < baseMarkers.Count; i++) if (baseMarkers[i] != null) Destroy(baseMarkers[i].gameObject);
        for (int i = 0; i < alliedBaseMarkers.Count; i++) if (alliedBaseMarkers[i] != null) Destroy(alliedBaseMarkers[i].gameObject);
        if (portalMarker != null) Destroy(portalMarker.gameObject);
        if (playerMarker != null) Destroy(playerMarker.gameObject);
        enemyMarkers.Clear();
        baseMarkers.Clear();
        alliedBaseMarkers.Clear();
        portalMarker = null;
        playerMarker = null;
    }

private void SetMarkersActive(List<Image> markers, int activeCount)
    {
        for (int i = activeCount; i < markers.Count; i++)
        {
            if (markers[i] != null)
            {
                markers[i].gameObject.SetActive(false);
            }
        }
    }

private void SetAllMarkerInactive()
    {
        SetEntityMarkersInactive();
    }

    private void SetEntityMarkersInactive()
    {
        SetMarkersActive(enemyMarkers, 0);
        SetMarkersActive(baseMarkers, 0);
        SetMarkersActive(alliedBaseMarkers, 0);
        if (portalMarker != null)
        {
            portalMarker.gameObject.SetActive(false);
        }
    }

    private void EnsureZoomUi(Transform minimapPanel)
    {
        if (minimapPanel == null)
        {
            return;
        }

        zoomInButton = EnsureZoomButton(minimapPanel, "ZoomInButton", "+", new Vector2(1f, 1f), new Vector2(-20f, -20f), true);
        zoomOutButton = EnsureZoomButton(minimapPanel, "ZoomOutButton", "-", new Vector2(1f, 1f), new Vector2(-20f, -68f), false);
    }

    private Button EnsureZoomButton(Transform parent, string objectName, string label, Vector2 anchor, Vector2 anchoredPosition, bool zoomIn)
    {
        Transform buttonTransform = parent.Find(objectName);
        Button button = buttonTransform != null ? buttonTransform.GetComponent<Button>() : null;
        if (button == null)
        {
            GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(36f, 36f);
            rect.anchoredPosition = anchoredPosition;

            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.06f, 0.12f, 0.19f, 0.92f);

            button = buttonObject.GetComponent<Button>();
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TMP_Text tmp = labelObject.GetComponent<TMP_Text>();
            tmp.text = label;
            tmp.fontSize = 30f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
        }

        button.transform.SetAsLastSibling();

        button.onClick.RemoveAllListeners();
        if (zoomIn)
        {
            button.onClick.AddListener(ZoomIn);
            zoomInLabel = button.GetComponentInChildren<TMP_Text>(true);
        }
        else
        {
            button.onClick.AddListener(ZoomOut);
            zoomOutLabel = button.GetComponentInChildren<TMP_Text>(true);
        }

        return button;
    }

    private void ClampZoomBounds()
    {
        if (minimapMaxOrthoSize < minimapMinOrthoSize)
        {
            minimapMaxOrthoSize = minimapMinOrthoSize;
        }

        minimapOrthoSize = Mathf.Clamp(minimapOrthoSize, minimapMinOrthoSize, minimapMaxOrthoSize);
    }

    private void ApplyZoomToCamera()
    {
        ClampZoomBounds();
        if (minimapCamera != null)
        {
            minimapCamera.orthographicSize = minimapOrthoSize;
        }

        bool canZoomIn = minimapOrthoSize > minimapMinOrthoSize + 0.01f;
        bool canZoomOut = minimapOrthoSize < minimapMaxOrthoSize - 0.01f;
        if (zoomInButton != null)
        {
            zoomInButton.interactable = canZoomIn;
        }

        if (zoomOutButton != null)
        {
            zoomOutButton.interactable = canZoomOut;
        }

        Color enabledColor = Color.white;
        Color disabledColor = new Color(1f, 1f, 1f, 0.35f);
        if (zoomInLabel != null)
        {
            zoomInLabel.color = canZoomIn ? enabledColor : disabledColor;
        }

        if (zoomOutLabel != null)
        {
            zoomOutLabel.color = canZoomOut ? enabledColor : disabledColor;
        }
    }

    private void HandleManualZoomInput()
    {
        if (!TryGetPointerDown(out Vector2 screenPosition))
        {
            return;
        }

        if (zoomInButton != null && zoomInButton.interactable)
        {
            RectTransform zoomInRect = zoomInButton.transform as RectTransform;
            if (zoomInRect != null && RectTransformUtility.RectangleContainsScreenPoint(zoomInRect, screenPosition, null))
            {
                ZoomIn();
                return;
            }
        }

        if (zoomOutButton != null && zoomOutButton.interactable)
        {
            RectTransform zoomOutRect = zoomOutButton.transform as RectTransform;
            if (zoomOutRect != null && RectTransformUtility.RectangleContainsScreenPoint(zoomOutRect, screenPosition, null))
            {
                ZoomOut();
            }
        }
    }

    private static bool TryGetPointerDown(out Vector2 screenPosition)
    {
        if (Touchscreen.current != null)
        {
            if (Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
        }

        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                screenPosition = Mouse.current.position.ReadValue();
                return true;
            }
        }

        screenPosition = Vector2.zero;
        return false;
    }
}
