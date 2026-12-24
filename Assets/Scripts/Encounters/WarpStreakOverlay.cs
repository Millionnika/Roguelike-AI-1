using UnityEngine;

/// <summary>
/// Camera-locked warp streak overlay: fullscreen star streaks that follow the
/// camera viewport, so the effect always covers the whole screen at any zoom.
/// Attach to the SectorWarpController GameObject (auto-added by SectorWarpController).
/// </summary>
[DisallowMultipleComponent]
public sealed class WarpStreakOverlay : MonoBehaviour
{
    private static WarpStreakOverlay instance;

    public static WarpStreakOverlay Instance => instance;

    private ParticleSystem streaks;
    private bool applied;

    private void Awake()
    {
        instance = this;
        Build();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Build()
    {
        if (streaks != null)
        {
            return;
        }

        GameObject go = new GameObject("WarpStreakOverlay");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;

        streaks = go.AddComponent<ParticleSystem>();
        var main = streaks.main;
        main.playOnAwake = false;
        main.duration = 2f;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 4000;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.55f, 0.85f, 1f, 0.9f),
            new Color(0.85f, 0.95f, 1f, 0.95f));

        var emission = streaks.emission;
        emission.rateOverTime = 220f;

        // Emission box in local space; camera-locked root keeps it centered on screen.
        var shape = streaks.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(70f, 45f, 1f);

        var psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Stretch;
        psr.lengthScale = 6f;
        psr.velocityScale = 0.25f;
        psr.sortingOrder = 15;

        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader != null)
        {
            Material mat = new Material(spriteShader);
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(8f, 8f)) / 7.5f;
                    float a = d >= 1f ? 0f : Mathf.Clamp01(1f - d * d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            tex.Apply();
            mat.mainTexture = tex;
            // Additive blend so the streaks read as glowing light, not flat white dashes.
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            psr.material = mat;
        }

        streaks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    /// <summary>
    /// Start/stop the overlay. Returns false when no camera is available.
    /// </summary>
    public bool SetVisible(bool visible, Vector2 direction)
    {
        Build();

        Camera cam = Camera.main;
        if (cam == null)
        {
            return false;
        }

        if (!visible)
        {
            if (streaks != null && streaks.isPlaying)
            {
                streaks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            applied = false;
            return true;
        }

        // Camera-locked root: local space is screen space, no borders at any zoom.
        Transform root = streaks.transform.parent;
        root.position = cam.transform.position + cam.transform.forward * 8f;
        root.rotation = cam.transform.rotation;

        // Rotate streak direction in local space (camera's own axes).
        Vector2 localDir = cam.transform.InverseTransformDirection(new Vector3(direction.x, direction.y, 0f));
        if (localDir.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(-localDir.y, -localDir.x) * Mathf.Rad2Deg;
            streaks.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Scale everything with the view: box covers the viewport, sizes grow with zoom.
        float ortho = Mathf.Max(0.1f, cam.orthographicSize);
        float zoomRatio = Mathf.Max(0.3f, ortho / 13f); // authored for default ortho 13

        float viewHalfWidth = ortho * cam.aspect;
        float viewHalfHeight = ortho;
        float coverRadius = Mathf.Sqrt(viewHalfWidth * viewHalfWidth + viewHalfHeight * viewHalfHeight) * 1.2f;
        var shape = streaks.shape;
        shape.scale = new Vector3(coverRadius * 2f, coverRadius * 2f, 1f);

        var main = streaks.main;
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f * zoomRatio, 0.22f * zoomRatio);
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(70f * zoomRatio, 110f * zoomRatio);

        if (!applied)
        {
            applied = true;
            streaks.Play();
        }

        return true;
    }
}