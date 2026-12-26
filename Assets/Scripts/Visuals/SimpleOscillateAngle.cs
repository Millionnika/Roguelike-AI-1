using UnityEngine;

/// <summary>
/// Gently sweeps a searchlight/projector beam back and forth around its starting Z angle.
/// Zero allocations, works on authored prefab beams in ShipDock.prefab.
/// </summary>
[DisallowMultipleComponent]
public sealed class SimpleOscillateAngle : MonoBehaviour
{
    [SerializeField] private float baseAngleDeg;
    [SerializeField] private float swingAmplitudeDeg = 18f;
    [SerializeField, Min(0.05f)] private float swingSpeed = 0.55f;
    [SerializeField] private float phaseOffset;

    private void Awake()
    {
        if (Mathf.Approximately(baseAngleDeg, 0f))
        {
            baseAngleDeg = transform.localEulerAngles.z;
        }
    }

    public void Configure(float baseZ, float amplitude, float speed, float phase)
    {
        baseAngleDeg = baseZ;
        swingAmplitudeDeg = amplitude;
        swingSpeed = speed;
        phaseOffset = phase;
        transform.localRotation = Quaternion.Euler(0f, 0f, baseZ);
    }

    private void Update()
    {
        float ang = baseAngleDeg + Mathf.Sin(Time.time * swingSpeed + phaseOffset) * swingAmplitudeDeg;
        transform.localRotation = Quaternion.Euler(0f, 0f, ang);
    }
}
