using UnityEngine;

public static class WeaponMountPoseUtility
{
    public static void ApplySharedPose(WeaponDataSO weapon, Transform muzzleTransform, Transform visualTransform)
    {
        if (weapon == null || !weapon.applySharedMountPose)
        {
            return;
        }

        Transform mount = ResolveMount(muzzleTransform, visualTransform);
        if (mount == null)
        {
            return;
        }

        mount.localPosition = weapon.mountLocalPosition;

        Transform muzzle = muzzleTransform != null ? muzzleTransform : mount.Find("Muzzle");
        if (muzzle != null)
        {
            muzzle.localPosition = weapon.muzzleLocalPosition;
            muzzle.localRotation = Quaternion.Euler(weapon.muzzleLocalEulerAngles);
        }

        if (visualTransform != null)
        {
            visualTransform.localPosition = weapon.visualLocalPosition;
            visualTransform.localRotation = Quaternion.Euler(weapon.visualLocalEulerAngles);
            visualTransform.localScale = SanitizeScale(weapon.visualLocalScale);
        }
    }

    private static Transform ResolveMount(Transform muzzleTransform, Transform visualTransform)
    {
        if (muzzleTransform != null && muzzleTransform.parent != null)
        {
            return muzzleTransform.parent;
        }

        return visualTransform != null ? visualTransform.parent : null;
    }

    private static Vector3 SanitizeScale(Vector3 scale)
    {
        if (scale.x <= 0.0001f || scale.y <= 0.0001f || scale.z <= 0.0001f)
        {
            return Vector3.one;
        }

        return scale;
    }
}
