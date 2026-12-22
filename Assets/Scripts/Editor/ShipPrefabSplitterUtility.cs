#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ShipPrefabSplitterUtility
{
    public static string SplitAllAvailableShipPrefabs()
    {
        var sb = new StringBuilder();
        SpaceCombatSceneController ctrl = UnityEngine.Object.FindAnyObjectByType<SpaceCombatSceneController>();
        List<ShipDataSO> ships = null;
        if (ctrl != null)
        {
            FieldInfo field = typeof(SpaceCombatSceneController).GetField("availableShips", BindingFlags.Instance | BindingFlags.NonPublic);
            ships = field?.GetValue(ctrl) as List<ShipDataSO>;
        }

        if (ships == null || ships.Count == 0)
        {
            ships = new List<ShipDataSO>();
            string[] guids = AssetDatabase.FindAssets("t:ShipDataSO", new[] { "Assets/DataSO/Ships" });
            foreach (string guid in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                ShipDataSO so = AssetDatabase.LoadAssetAtPath<ShipDataSO>(p);
                if (so != null) ships.Add(so);
            }
        }

        var usedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < ships.Count; i++)
        {
            ShipDataSO ship = ships[i];
            if (ship == null) continue;

            string targetPrefabPath = ResolveDedicatedPrefabPath(ship, usedPaths);
            usedPaths.Add(targetPrefabPath);
            string result = EnsureDedicatedPrefabForShip(ship, targetPrefabPath);
            sb.AppendLine(result);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return sb.ToString();
    }

    public static string EnsureDedicatedPrefabForShip(ShipDataSO ship, string targetPrefabPath = null)
    {
        if (ship == null) return "ShipDataSO is null";

        GameObject sourcePrefab = ship.shipPrefab;
        if (sourcePrefab == null)
        {
            sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Ships/Aegis/Aegis_Prefab.prefab");
        }
        if (sourcePrefab == null)
        {
            return $"SKIP {ship.name}: source shipPrefab not found";
        }

        string sourcePath = AssetDatabase.GetAssetPath(sourcePrefab);
        if (string.IsNullOrEmpty(targetPrefabPath))
        {
            string soDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(ship))?.Replace("\\", "/") ?? "Assets/Prefabs/Ships";
            string subFolder = soDir.Contains("/AeXia") ? "Assets/Prefabs/Ships/AeXia" : "Assets/Prefabs/Ships/Aegis";
            string cleanBase = ship.name.Replace("_ShipData", "").Replace(" ", "_");
            targetPrefabPath = $"{subFolder}/{cleanBase}_Prefab.prefab";
        }

        string folder = Path.GetDirectoryName(targetPrefabPath)?.Replace("\\", "/");
        if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        if (!string.Equals(sourcePath, targetPrefabPath, StringComparison.OrdinalIgnoreCase))
        {
            if (File.Exists(targetPrefabPath))
            {
                AssetDatabase.DeleteAsset(targetPrefabPath);
            }
            AssetDatabase.CopyAsset(sourcePath, targetPrefabPath);
            AssetDatabase.ImportAsset(targetPrefabPath, ImportAssetOptions.ForceUpdate);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(targetPrefabPath);
        if (root == null)
        {
            return $"FAIL {ship.name}: could not load prefab contents at {targetPrefabPath}";
        }

        try
        {
            root.name = Path.GetFileNameWithoutExtension(targetPrefabPath);

            Transform bodyTr = FindDeepChild(root.transform, "Body") ?? FindDeepChild(root.transform, "Hull");
            if (bodyTr != null)
            {
                SpriteRenderer bodySr = bodyTr.GetComponent<SpriteRenderer>();
                if (bodySr != null && ship.hullSpriteOverride != null)
                {
                    bodySr.sprite = ship.hullSpriteOverride;
                    RebuildPolygonCollider(bodyTr.gameObject, bodySr.sprite);
                }
                else if (bodySr != null && bodySr.sprite != null)
                {
                    RebuildPolygonCollider(bodyTr.gameObject, bodySr.sprite);
                }
            }

            SyncWeaponSlotsInPrefab(root.transform, Mathf.Max(1, ship.weaponSlotCount));
            PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        GameObject dedicatedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(targetPrefabPath);
        if (dedicatedPrefab != null)
        {
            ship.shipPrefab = dedicatedPrefab;
            ship.hullSpriteOverride = null;
            EditorUtility.SetDirty(ship);
        }

        return $"OK: {ship.displayName} ({ship.name}) -> {targetPrefabPath} (slots={ship.weaponSlotCount})";
    }

    private static string ResolveDedicatedPrefabPath(ShipDataSO ship, HashSet<string> usedPaths)
    {
        if (ship.name == "Aegis_ShipData") return "Assets/Prefabs/Ships/Aegis/Aegis_Prefab.prefab";
        if (ship.name == "AeXia_ShipData") return "Assets/Prefabs/Ships/AeXia/AeXia_Prefab.prefab";

        string soPath = AssetDatabase.GetAssetPath(ship).Replace("\\", "/");
        string folder = soPath.Contains("/AeXia/") ? "Assets/Prefabs/Ships/AeXia" : "Assets/Prefabs/Ships/Aegis";
        string cleanName = ship.name.Replace("_ShipData", "").Replace(" ", "_");
        string candidate = $"{folder}/{cleanName}_Prefab.prefab";
        int suffix = 2;
        while (usedPaths.Contains(candidate))
        {
            candidate = $"{folder}/{cleanName}_{suffix}_Prefab.prefab";
            suffix++;
        }
        return candidate;
    }

    private static void RebuildPolygonCollider(GameObject bodyGo, Sprite sprite)
    {
        if (bodyGo == null || sprite == null) return;
        PolygonCollider2D oldCol = bodyGo.GetComponent<PolygonCollider2D>();
        bool wasTrigger = oldCol == null || oldCol.isTrigger;
        if (oldCol != null)
        {
            UnityEngine.Object.DestroyImmediate(oldCol, true);
        }
        PolygonCollider2D newCol = bodyGo.AddComponent<PolygonCollider2D>();
        newCol.isTrigger = wasTrigger;
    }

    private static void SyncWeaponSlotsInPrefab(Transform root, int slotCount)
    {
        Transform slotsRoot = root.Find("WeaponSlots");
        if (slotsRoot == null)
        {
            GameObject go = new GameObject("WeaponSlots");
            go.transform.SetParent(root, false);
            slotsRoot = go.transform;
        }

        GameObject templateVisual = null;
        for (int i = 0; i < slotsRoot.childCount; i++)
        {
            Transform existingVis = FindDeepChild(slotsRoot.GetChild(i), "WeaponVisualInstance");
            if (existingVis != null)
            {
                templateVisual = existingVis.gameObject;
                break;
            }
        }

        for (int i = 0; i < slotCount; i++)
        {
            string slotName = "WeaponSlot_" + (i + 1);
            Transform slotTr = slotsRoot.Find(slotName);
            if (slotTr == null)
            {
                GameObject slotGo = new GameObject(slotName);
                slotGo.transform.SetParent(slotsRoot, false);
                slotGo.transform.localScale = Vector3.one * 0.4f;
                slotGo.transform.localPosition = GetDefaultSlotLocalPosition(i);
                slotGo.transform.localRotation = Quaternion.identity;
                slotTr = slotGo.transform;
            }

            string mountName = "WeaponMount_" + (i + 1);
            Transform mountTr = slotTr.Find(mountName);
            if (mountTr == null)
            {
                GameObject mountGo = new GameObject(mountName);
                mountGo.transform.SetParent(slotTr, false);
                mountGo.transform.localPosition = Vector3.zero;
                mountGo.transform.localRotation = Quaternion.identity;
                mountGo.transform.localScale = Vector3.one;
                mountTr = mountGo.transform;
            }

            Transform muzzleTr = mountTr.Find("Muzzle");
            if (muzzleTr == null)
            {
                GameObject muzzleGo = new GameObject("Muzzle");
                muzzleGo.transform.SetParent(mountTr, false);
                muzzleGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                muzzleGo.transform.localRotation = Quaternion.identity;
                muzzleTr = muzzleGo.transform;
            }

            if (mountTr.Find("WeaponVisualInstance") == null && templateVisual != null)
            {
                GameObject visCopy = UnityEngine.Object.Instantiate(templateVisual, mountTr, false);
                visCopy.name = "WeaponVisualInstance";
            }
        }

        // Remove excess prefab slots if ship has fewer weaponSlotCount than template
        for (int i = slotsRoot.childCount - 1; i >= slotCount; i--)
        {
            Transform extra = slotsRoot.Find("WeaponSlot_" + (i + 1));
            if (extra != null)
            {
                UnityEngine.Object.DestroyImmediate(extra.gameObject, true);
            }
        }
    }

    private static Vector3 GetDefaultSlotLocalPosition(int index)
    {
        switch (index)
        {
            case 0: return new Vector3(-0.34f, 0.45f, 0f);
            case 1: return new Vector3(0.34f, 0.45f, 0f);
            case 2: return new Vector3(0.00f, -0.42f, 0f);
            case 3: return new Vector3(0.00f, 0.20f, 0f);
            case 4: return new Vector3(-0.48f, 0.24f, 0f);
            case 5: return new Vector3(0.48f, 0.24f, 0f);
            case 6: return new Vector3(-0.54f, -0.06f, 0f);
            case 7: return new Vector3(0.54f, -0.06f, 0f);
            case 8: return new Vector3(0.00f, 0.50f, 0f);
            case 9: return new Vector3(0.00f, -0.18f, 0f);
            default:
                int pair = (index - 10) / 2;
                float side = (index % 2 == 0) ? -1f : 1f;
                return new Vector3(side * (0.40f + pair * 0.14f), -0.45f - pair * 0.15f, 0f);
        }
    }

    private static Transform FindDeepChild(Transform root, string targetName)
    {
        if (root == null) return null;
        if (string.Equals(root.name, targetName, StringComparison.Ordinal)) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeepChild(root.GetChild(i), targetName);
            if (found != null) return found;
        }
        return null;
    }
}
#endif
