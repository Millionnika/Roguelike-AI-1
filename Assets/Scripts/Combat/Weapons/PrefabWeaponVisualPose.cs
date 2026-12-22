using UnityEngine;

/// <summary>
/// Transfers the author-placed local offset of a prefab's WeaponVisualInstance onto its WeaponMount
/// so the turret rotates cleanly around its own center instead of swinging in a wide arc.
/// </summary>
public sealed class PrefabWeaponVisualPose : MonoBehaviour
{
    public Vector3 LocalPosition;
    public Vector3 LocalScale = Vector3.one;
    public bool MountOffsetApplied;

    public static PrefabWeaponVisualPose CaptureIfMissing(Transform mountTransform, GameObject existingVisual, Transform muzzleTransform)
    {
        if (mountTransform == null)
        {
            return null;
        }

        PrefabWeaponVisualPose pose = mountTransform.GetComponent<PrefabWeaponVisualPose>();
        if (pose == null)
        {
            pose = mountTransform.gameObject.AddComponent<PrefabWeaponVisualPose>();
            if (existingVisual != null)
            {
                Vector3 rawOffset = existingVisual.transform.localPosition;
                Vector3 s = existingVisual.transform.localScale;
                pose.LocalScale = (s.x > 0.0001f && s.y > 0.0001f && s.z > 0.0001f) ? s : Vector3.one;

                // Move the offset onto the mount itself so rotation pivots cleanly at the weapon center!
                if (rawOffset.sqrMagnitude > 0.0001f)
                {
                    mountTransform.localPosition += rawOffset;
                    pose.MountOffsetApplied = true;
                }
                pose.LocalPosition = Vector3.zero;
            }
            else
            {
                pose.LocalPosition = Vector3.zero;
                pose.LocalScale = Vector3.one;
            }
        }

        return pose;
    }
}
