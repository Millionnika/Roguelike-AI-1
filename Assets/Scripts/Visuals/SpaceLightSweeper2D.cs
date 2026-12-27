using UnityEngine;

/// <summary>
/// Animates a SpacePointLight2D along an orbit or flank rail so static objects (portals, docks,
/// stations) produce moving glancing specular sweeps across ship hulls.
/// Extracted to its own file so Unity can serialize it cleanly inside Prefabs.
/// </summary>
public sealed class SpaceLightSweeper2D : MonoBehaviour
{
    public enum SweepMode { Orbit, LinearRail }

    public SweepMode mode = SweepMode.Orbit;
    public Vector3 centerLocal;
    public float orbitRadius = 3.2f;
    public float orbitSpeed = 1.6f;
    public float startAngleRad;
    public Vector3 railAxis = Vector3.up;
    public float railHalfSpan = 2.2f;
    public float baseIntensity = 0.85f;
    [Range(0f, 1f)] public float glintPulseDepth = 0.65f;
    public float glintPulseSpeed = 2.4f;

    private SpacePointLight2D cachedLight;
    private float angle;

    public static SpacePointLight2D CreateOrbiting(
        Transform parent,
        string name,
        Vector3 center,
        float orbitRadius,
        float orbitSpeedRad,
        float startAngleRad,
        Color color,
        float peakIntensity,
        float lightRadius,
        float pulseDepth = 0.58f,
        float pulseSpeed = 2.2f)
    {
        SpacePointLight2D l = SpacePointLight2D.CreateChild(parent, name, center, color, peakIntensity, lightRadius);
        if (l == null) return null;
        SpaceLightSweeper2D rig = l.gameObject.AddComponent<SpaceLightSweeper2D>();
        rig.mode = SweepMode.Orbit;
        rig.centerLocal = center;
        rig.orbitRadius = orbitRadius;
        rig.orbitSpeed = orbitSpeedRad;
        rig.startAngleRad = startAngleRad;
        rig.baseIntensity = peakIntensity;
        rig.glintPulseDepth = pulseDepth;
        rig.glintPulseSpeed = pulseSpeed;
        rig.angle = startAngleRad;
        rig.cachedLight = l;
        rig.ApplyPose(0f);
        return l;
    }

    public static SpacePointLight2D CreateRail(
        Transform parent,
        string name,
        Vector3 center,
        Vector3 axis,
        float halfSpan,
        float speed,
        float startPhaseRad,
        Color color,
        float peakIntensity,
        float lightRadius,
        float pulseDepth = 0.62f,
        float pulseSpeed = 1.9f)
    {
        SpacePointLight2D l = SpacePointLight2D.CreateChild(parent, name, center, color, peakIntensity, lightRadius);
        if (l == null) return null;
        SpaceLightSweeper2D rig = l.gameObject.AddComponent<SpaceLightSweeper2D>();
        rig.mode = SweepMode.LinearRail;
        rig.centerLocal = center;
        rig.railAxis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.up;
        rig.railHalfSpan = halfSpan;
        rig.orbitSpeed = speed;
        rig.startAngleRad = startPhaseRad;
        rig.baseIntensity = peakIntensity;
        rig.glintPulseDepth = pulseDepth;
        rig.glintPulseSpeed = pulseSpeed;
        rig.angle = startPhaseRad;
        rig.cachedLight = l;
        rig.ApplyPose(0f);
        return l;
    }

    private void Awake()
    {
        cachedLight = GetComponent<SpacePointLight2D>();
        angle = startAngleRad;
    }

    private void Update()
    {
        angle += orbitSpeed * Time.deltaTime;
        ApplyPose(Time.time);
    }

    private void ApplyPose(float t)
    {
        if (mode == SweepMode.Orbit)
        {
            transform.localPosition = centerLocal + new Vector3(
                Mathf.Cos(angle) * orbitRadius,
                Mathf.Sin(angle) * orbitRadius,
                0f);
        }
        else
        {
            transform.localPosition = centerLocal + railAxis * (Mathf.Sin(angle) * railHalfSpan);
        }

        if (cachedLight != null)
        {
            float p = 0.5f + 0.5f * Mathf.Sin(t * glintPulseSpeed + startAngleRad * 1.7f);
            float sharp = p * p;
            cachedLight.intensity = baseIntensity * Mathf.Lerp(1f - glintPulseDepth, 1f, sharp);
        }
    }
}
