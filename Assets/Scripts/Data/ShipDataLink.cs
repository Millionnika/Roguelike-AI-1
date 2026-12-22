using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Quick reference link on a ship prefab pointing to its ShipDataSO asset for fast editing in the Inspector.
/// </summary>
[DisallowMultipleComponent]
public sealed class ShipDataLink : MonoBehaviour
{
    [Tooltip("Ссылка на ScriptableObject с характеристиками этого корабля для быстрого перехода.")]
    public ShipDataSO shipData;
}

#if UNITY_EDITOR
[CustomEditor(typeof(ShipDataLink))]
public sealed class ShipDataLinkEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        ShipDataLink link = (ShipDataLink)target;
        EditorGUILayout.Space(4f);
        using (new EditorGUI.DisabledScope(link.shipData == null))
        {
            if (GUILayout.Button("Открыть ShipDataSO", GUILayout.Height(26f)))
            {
                Selection.activeObject = link.shipData;
                EditorGUIUtility.PingObject(link.shipData);
            }
        }
    }
}
#endif
