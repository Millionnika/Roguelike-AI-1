using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public sealed class WeaponMountDebugGizmo : MonoBehaviour
{
    public enum PointKind
    {
        Mount,
        Muzzle
    }

    [SerializeField] private PointKind kind = PointKind.Mount;
    [SerializeField, Min(0.01f)] private float radius = 0.12f;
    [SerializeField] private Color color = Color.yellow;
    [SerializeField] private bool drawForward = true;
    [SerializeField, Min(0.01f)] private float forwardLength = 0.35f;

    public void Configure(PointKind newKind)
    {
        kind = newKind;
        if (kind == PointKind.Mount)
        {
            color = Color.yellow;
            radius = 0.14f;
            forwardLength = 0.28f;
        }
        else
        {
            color = Color.cyan;
            radius = 0.09f;
            forwardLength = 0.42f;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = color;
        Gizmos.DrawWireSphere(transform.position, radius);

        if (drawForward)
        {
            Gizmos.DrawLine(transform.position, transform.position + transform.up * forwardLength);
        }

#if UNITY_EDITOR
        Handles.color = color;
        Handles.Label(transform.position + Vector3.right * radius, kind == PointKind.Mount ? "MOUNT" : "MUZZLE");
#endif
    }
}
