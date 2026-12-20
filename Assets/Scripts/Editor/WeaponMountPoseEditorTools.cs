using UnityEditor;
using UnityEngine;

public static class WeaponMountPoseEditorTools
{
    private const string CopyMenuPath = "Tools/Roguelike/Weapons/Copy Selected Mount Pose To WeaponData";

    //[MenuItem(CopyMenuPath, true)]
    private static bool CanCopySelectedMountPose()
    {
        return TryResolveSelection(out _, out _);
    }

    //[MenuItem(CopyMenuPath)]
    private static void CopySelectedMountPose()
    {
        if (!TryResolveSelection(out WeaponDataSO weaponData, out Transform mount))
        {
            Debug.LogWarning("Выбери один WeaponDataSO в Project и один WeaponMount_N в Hierarchy.");
            return;
        }

        Transform muzzle = mount.Find("Muzzle");
        Transform visual = mount.Find("WeaponVisualInstance");

        Undo.RecordObject(weaponData, "Copy weapon mount pose");
        weaponData.applySharedMountPose = true;
        weaponData.mountLocalPosition = mount.localPosition;

        if (visual != null)
        {
            weaponData.visualLocalPosition = visual.localPosition;
            weaponData.visualLocalEulerAngles = visual.localEulerAngles;
            weaponData.visualLocalScale = visual.localScale;
        }

        if (muzzle != null)
        {
            weaponData.muzzleLocalPosition = muzzle.localPosition;
            weaponData.muzzleLocalEulerAngles = muzzle.localEulerAngles;
        }

        EditorUtility.SetDirty(weaponData);
        AssetDatabase.SaveAssets();
        Debug.Log("Weapon pose сохранён в " + weaponData.name + " из " + mount.name + ".");
    }

    private static bool TryResolveSelection(out WeaponDataSO weaponData, out Transform mount)
    {
        weaponData = null;
        mount = null;

        Object[] selected = Selection.objects;
        for (int i = 0; i < selected.Length; i++)
        {
            if (weaponData == null)
            {
                weaponData = selected[i] as WeaponDataSO;
            }

            GameObject gameObject = selected[i] as GameObject;
            if (mount == null && gameObject != null)
            {
                mount = ResolveMount(gameObject.transform);
            }
        }

        if (mount == null && Selection.activeTransform != null)
        {
            mount = ResolveMount(Selection.activeTransform);
        }

        return weaponData != null && mount != null;
    }

    private static Transform ResolveMount(Transform transform)
    {
        Transform current = transform;
        while (current != null)
        {
            if (current.name.IndexOf("WeaponMount", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return current;
            }

            current = current.parent;
        }

        return null;
    }
}
