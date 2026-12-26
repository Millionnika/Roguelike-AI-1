using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class SpaceCombatSceneController : MonoBehaviour
{
    private Sprite CreateFilledSprite(int width, int height, Func<int, int, int, Color> generator)
    {
        return CreateFilledSprite(width, height, generator, Vector4.zero);
    }

    private Sprite CreateFilledSprite(int width, int height, Func<int, int, int, Color> generator, Vector4 border)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                texture.SetPixel(x, y, generator(x, y, width));
            }
        }

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private string NextEnemyId()
    {
        enemySpawnSequence++;
        return "E-" + enemySpawnSequence.ToString("0000");
    }

    private static void AttachWeaponVisual(WeaponDataSO weapon, Transform muzzleTransform)
    {
        Transform mountTransform = GetWeaponMountTransform(muzzleTransform);
        if (mountTransform == null)
        {
            return;
        }

        GameObject existingVisual = FindExistingWeaponVisual(mountTransform);
        PrefabWeaponVisualPose prefabPose = PrefabWeaponVisualPose.CaptureIfMissing(mountTransform, existingVisual, muzzleTransform);
        if (existingVisual != null)
        {
            Destroy(existingVisual);
        }

        if (weapon == null || weapon.visualPrefab == null)
        {
            return;
        }

        if (weapon.projectilePrefab != null && weapon.visualPrefab == weapon.projectilePrefab)
        {
            // Не цепляем летящий снаряд как статичный визуал оружия.
            return;
        }

        GameObject visual = Instantiate(weapon.visualPrefab, mountTransform);
        visual.name = "WeaponVisualInstance";
        visual.transform.localPosition = prefabPose != null ? prefabPose.LocalPosition : Vector3.zero;
        visual.transform.localRotation = weapon.visualPrefab.transform.localRotation;
        visual.transform.localScale = prefabPose != null ? prefabPose.LocalScale : Vector3.one;

        // Always place mounted weapons strictly ABOVE the parent ship's hull body (with room for drop shadow at bodyOrder + 1).
        int bodyOrder = 7;
        Transform shipRoot = mountTransform.root;
        if (shipRoot != null)
        {
            SpriteRenderer[] hostSrs = shipRoot.GetComponentsInChildren<SpriteRenderer>(true);
            for (int hi = 0; hi < hostSrs.Length; hi++)
            {
                SpriteRenderer h = hostSrs[hi];
                if (h != null && h.name.IndexOf("Body", StringComparison.OrdinalIgnoreCase) >= 0 && h.sortingOrder > bodyOrder)
                {
                    bodyOrder = h.sortingOrder;
                }
            }
        }
        int minWeaponOrder = bodyOrder + 2;
        SpriteRenderer[] wSrs = visual.GetComponentsInChildren<SpriteRenderer>(true);
        for (int wi = 0; wi < wSrs.Length; wi++)
        {
            if (wSrs[wi] != null)
            {
                wSrs[wi].sortingOrder = wSrs[wi].name == "WeaponShadow" ? minWeaponOrder - 1 : Mathf.Max(wSrs[wi].sortingOrder, minWeaponOrder);
            }
        }
        SpaceVolumetricMaterialUtility.ApplyToHierarchy(visual, VolumetricSpritePreset.Ship);
    }

    private static Transform GetWeaponMountTransform(Transform muzzleTransform)
    {
        if (muzzleTransform == null)
        {
            return null;
        }

        return muzzleTransform.parent != null ? muzzleTransform.parent : muzzleTransform;
    }

    private static GameObject FindExistingWeaponVisual(Transform mountTransform)
    {
        if (mountTransform == null)
        {
            return null;
        }

        for (int i = 0; i < mountTransform.childCount; i++)
        {
            Transform child = mountTransform.GetChild(i);
            if (string.Equals(child.name, "WeaponVisualInstance", StringComparison.OrdinalIgnoreCase))
            {
                return child.gameObject;
            }
        }

        return null;
    }

    private static Transform FindMuzzleTransform(Transform slot, int index)
    {
        if (slot == null)
        {
            return null;
        }

        string indexedMountName = "WeaponMount_" + (index + 1);
        Transform indexedMount = FindDirectChild(slot, indexedMountName);
        if (indexedMount != null)
        {
            Transform indexedMountMuzzle = FindDirectChild(indexedMount, "Muzzle");
            if (indexedMountMuzzle != null)
            {
                return indexedMountMuzzle;
            }
        }

        Transform directMuzzle = FindDirectChild(slot, "Muzzle");
        if (directMuzzle != null)
        {
            return directMuzzle;
        }

        Transform[] children = slot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string childName = children[i].name;
            if (childName.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("firepoint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("projectileorigin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return children[i];
            }
        }

        return null;
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName))
        {
            return null;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (string.Equals(child.name, childName, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        EnsureEditorVisibleControllers();
    }

    private void Reset()
    {
        EnsureEditorVisibleControllers();
    }

    private void EnsureEditorVisibleControllers()
    {
        if (combatSceneReferences == null)
        {
            combatSceneReferences = GetComponent<CombatSceneReferences>();
            if (combatSceneReferences == null)
            {
                combatSceneReferences = gameObject.AddComponent<CombatSceneReferences>();
            }
        }

        if (targetingController == null)
        {
            targetingController = GetComponent<TargetingController>();
            if (targetingController == null)
            {
                targetingController = gameObject.AddComponent<TargetingController>();
            }
        }

        if (minimapController == null)
        {
            minimapController = GetComponent<MinimapController>();
            if (minimapController == null)
            {
                minimapController = gameObject.AddComponent<MinimapController>();
            }
        }
    }
#endif
}
