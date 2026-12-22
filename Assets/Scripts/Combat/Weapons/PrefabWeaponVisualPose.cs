using UnityEngine;

/// <summary>
/// Caches the author-placed local pose of a prefab's WeaponVisualInstance on its WeaponMount
/// so runtime weapon instantiation and swapping preserve the exact prefab position and scale.
/// </summary>
public sealed class PrefabWeaponVisualPose : MonoBehaviour
{
    public Vector3 LocalPosition;
    public Vector3 LocalScale = Vector3.one;
    public bool MuzzleOffsetApplied;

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
                pose.LocalPosition = existingVisual.transform.localPosition;
                Vector3 s = existingVisual.transform.localScale;
                pose.LocalScale = (s.x > 0.0001f && s.y > 0.0001f && s.z > 0.0001f) ? s : Vector3.one;
            }
            else
            {
                pose.LocalPosition = Vector3.zero;
                pose.LocalScale = Vector3.one;
            }
        }

        if (!pose.MuzzleOffsetApplied && muzzleTransform != null && muzzleTransform.parent == mountTransform && pose.LocalPosition.sqrMagnitude > 0.0001f)
        {
            muzzleTransform.localPosition += pose.LocalPosition;
            pose.MuzzleOffsetApplied = true;
        }

        return pose;
    }
}
