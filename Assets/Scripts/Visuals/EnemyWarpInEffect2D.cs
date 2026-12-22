using UnityEngine;

/// <summary>
/// Hyperspace warp-in flash and collapsing streak effect played when enemy ships/squadrons arrive in a sector.
/// </summary>
[DisallowMultipleComponent]
public sealed class EnemyWarpInEffect2D : MonoBehaviour
{
    private float elapsed;
    private float duration = 0.48f;
    private Transform shipTransform;
    private Vector3 targetScale = Vector3.one;
    private SpriteRenderer flashRenderer;
    private SpriteRenderer streakRenderer;
    private static Sprite cachedFlashSprite;
    private static Material sharedMat;

    public static void AttachTo(Transform arrivedShip, Color warpColor)
    {
        if (arrivedShip == null) return;
        GameObject fx = new GameObject("EnemyWarpInFX");
        fx.transform.position = arrivedShip.position;
        fx.transform.rotation = arrivedShip.rotation;
        EnemyWarpInEffect2D comp = fx.AddComponent<EnemyWarpInEffect2D>();
        comp.shipTransform = arrivedShip;
        comp.targetScale = arrivedShip.localScale;
        arrivedShip.localScale = comp.targetScale * 0.18f;
        comp.Build(warpColor);
    }

    private void Build(Color warpColor)
    {
        Sprite spr = GetFlashSprite();
        Material mat = GetSharedMaterial();

        GameObject flashGo = new GameObject("Flash", typeof(SpriteRenderer));
        flashGo.transform.SetParent(transform, false);
        flashRenderer = flashGo.GetComponent<SpriteRenderer>();
        flashRenderer.sprite = spr;
        flashRenderer.sharedMaterial = mat;
        flashRenderer.color = warpColor;
        flashRenderer.sortingOrder = 22;

        GameObject streakGo = new GameObject("Streak", typeof(SpriteRenderer));
        streakGo.transform.SetParent(transform, false);
        streakRenderer = streakGo.GetComponent<SpriteRenderer>();
        streakRenderer.sprite = spr;
        streakRenderer.sharedMaterial = mat;
        streakRenderer.color = Color.Lerp(warpColor, Color.white, 0.5f);
        streakRenderer.sortingOrder = 23;
        streakGo.transform.localScale = new Vector3(0.45f, 4.8f, 1f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float easeOut = 1f - Mathf.Pow(1f - t, 3f);

        if (shipTransform != null)
        {
            shipTransform.localScale = Vector3.Lerp(targetScale * 0.18f, targetScale, easeOut);
            transform.position = shipTransform.position;
        }

        if (flashRenderer != null)
        {
            float s = Mathf.Lerp(0.4f, 3.6f, easeOut);
            flashRenderer.transform.localScale = Vector3.one * s;
            Color c = flashRenderer.color;
            c.a = Mathf.Lerp(0.95f, 0f, t);
            flashRenderer.color = c;
        }

        if (streakRenderer != null)
        {
            streakRenderer.transform.localScale = new Vector3(Mathf.Lerp(0.55f, 0.05f, t), Mathf.Lerp(5.4f, 0.4f, easeOut), 1f);
            Color sc = streakRenderer.color;
            sc.a = Mathf.Lerp(0.9f, 0f, t);
            streakRenderer.color = sc;
        }

        if (t >= 1f)
        {
            if (shipTransform != null) shipTransform.localScale = targetScale;
            Destroy(gameObject);
        }
    }

    private static Material GetSharedMaterial()
    {
        if (sharedMat == null)
            sharedMat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        return sharedMat;
    }

    private static Sprite GetFlashSprite()
    {
        if (cachedFlashSprite != null) return cachedFlashSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - half) / half;
            float dy = (y - half) / half;
            float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
            float a = Mathf.Pow(1f - r, 2.2f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply(false, true);
        cachedFlashSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedFlashSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedFlashSprite;
    }
}
