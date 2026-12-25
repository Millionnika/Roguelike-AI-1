using UnityEngine;

/// <summary>
/// Camera-locked 2D radial hyperspace warp tunnel (No Man's Sky / SpaceCraft style).
/// Renders multi-layered perspective streaks bursting outward from a bright vanishing point
/// so the warp jump feels deep and immersive at any zoom level.
/// </summary>
[DisallowMultipleComponent]
public sealed class WarpStreakOverlay : MonoBehaviour
{
    private static WarpStreakOverlay instance;
    public static WarpStreakOverlay Instance => instance;

    private GameObject tunnelObject;
    private SpriteRenderer tunnelRenderer;
    private Material tunnelMaterial;
    private GameObject foregroundObject;
    private SpriteRenderer foregroundRenderer;
    private Material foregroundMaterial;
    private float targetFade;
    private float currentFade;

    private static Sprite cachedQuadSprite;
    private static readonly int FadeProp = Shader.PropertyToID("_Fade");
    private static readonly int AspectProp = Shader.PropertyToID("_Aspect");
    private static readonly int HeadingProp = Shader.PropertyToID("_Heading");

    private void Awake()
    {
        instance = this;
        Build();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (tunnelMaterial != null) Destroy(tunnelMaterial);
        if (foregroundMaterial != null) Destroy(foregroundMaterial);
    }

    private void Build()
    {
        if (tunnelObject != null) return;

        tunnelObject = new GameObject("WarpTunnelOverlay", typeof(SpriteRenderer));
        tunnelObject.transform.SetParent(transform, false);
        tunnelRenderer = tunnelObject.GetComponent<SpriteRenderer>();
        tunnelRenderer.sprite = GetQuadSprite();
        tunnelRenderer.color = Color.white;
        tunnelRenderer.sortingOrder = 14;

        Shader sh = Shader.Find("SpaceFrontier/WarpTunnel2D");
        if (sh != null)
        {
            tunnelMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            tunnelMaterial.SetFloat(FadeProp, 0f);
            tunnelRenderer.sharedMaterial = tunnelMaterial;

            // Sparse foreground layer passing occasionally right over the ship for deep 3D parallax!
            foregroundObject = new GameObject("WarpForegroundStreaks", typeof(SpriteRenderer));
            foregroundObject.transform.SetParent(transform, false);
            foregroundRenderer = foregroundObject.GetComponent<SpriteRenderer>();
            foregroundRenderer.sprite = GetQuadSprite();
            foregroundRenderer.color = new Color(1f, 1f, 1f, 0.42f);
            foregroundRenderer.sortingOrder = 22;
            foregroundMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            foregroundMaterial.SetFloat(FadeProp, 0f);
            foregroundMaterial.SetFloat("_Speed", 4.4f);
            foregroundRenderer.sharedMaterial = foregroundMaterial;
            foregroundObject.SetActive(false);
        }
        tunnelObject.SetActive(false);
    }

    public bool SetVisible(bool visible, Vector2 direction)
    {
        Build();
        Camera cam = Camera.main;
        if (cam == null) return false;

        targetFade = visible ? 1f : 0f;
        if (visible)
        {
            tunnelObject.SetActive(true);
            if (foregroundObject != null) foregroundObject.SetActive(true);
            FitToCamera(cam, direction);
        }
        return true;
    }

    private void LateUpdate()
    {
        if (tunnelObject == null || tunnelMaterial == null) return;
        if (currentFade <= 0.001f && targetFade <= 0.001f)
        {
            if (tunnelObject.activeSelf) tunnelObject.SetActive(false);
            if (foregroundObject != null && foregroundObject.activeSelf) foregroundObject.SetActive(false);
            return;
        }

        currentFade = Mathf.MoveTowards(currentFade, targetFade, Time.deltaTime * (targetFade > currentFade ? 3.2f : 2.6f));
        tunnelMaterial.SetFloat(FadeProp, currentFade);
        if (foregroundMaterial != null) foregroundMaterial.SetFloat(FadeProp, currentFade * 0.52f);

        Camera cam = Camera.main;
        if (cam != null && tunnelObject.activeSelf)
        {
            float ortho = Mathf.Max(0.1f, cam.orthographicSize);
            float h = ortho * 2.15f;
            float w = h * cam.aspect;
            Vector3 cp = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            tunnelObject.transform.position = cp;
            tunnelObject.transform.rotation = Quaternion.identity;
            tunnelObject.transform.localScale = new Vector3(w, h, 1f);
            tunnelMaterial.SetFloat(AspectProp, cam.aspect);
            if (foregroundObject != null)
            {
                foregroundObject.transform.position = cp;
                foregroundObject.transform.rotation = Quaternion.identity;
                foregroundObject.transform.localScale = new Vector3(w * 1.15f, h * 1.15f, 1f);
                if (foregroundMaterial != null) foregroundMaterial.SetFloat(AspectProp, cam.aspect);
            }
        }
    }

    private void FitToCamera(Camera cam, Vector2 direction)
    {
        float ortho = Mathf.Max(0.1f, cam.orthographicSize);
        float h = ortho * 2.15f;
        float w = h * cam.aspect;
        tunnelObject.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        tunnelObject.transform.rotation = Quaternion.identity;
        tunnelObject.transform.localScale = new Vector3(w, h, 1f);
        if (tunnelMaterial != null)
        {
            tunnelMaterial.SetFloat(AspectProp, cam.aspect);
            Vector2 d = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            tunnelMaterial.SetVector(HeadingProp, new Vector4(d.x, d.y, 0f, 0f));
            if (foregroundMaterial != null)
            {
                foregroundMaterial.SetFloat(AspectProp, cam.aspect);
                foregroundMaterial.SetVector(HeadingProp, new Vector4(d.x, d.y, 0f, 0f));
            }
        }
        if (foregroundObject != null)
        {
            foregroundObject.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            foregroundObject.transform.localScale = new Vector3(w * 1.15f, h * 1.15f, 1f);
        }
    }

    private static Sprite GetQuadSprite()
    {
        if (cachedQuadSprite != null) return cachedQuadSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        Color32[] px = new Color32[16];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        cachedQuadSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedQuadSprite;
    }
}
