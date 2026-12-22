using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed partial class SpaceFrontierContentStudioWindow
{
    void CreateNew()
    {
        if (!Leave()) return;
        utilities=false;
        if (mode==Mode.Modules)
        {
            EnsureDir("Assets/DataSO/Modules");
            var path=EditorUtility.SaveFilePanelInProject("Модуль","Module_New","asset","","Assets/DataSO/Modules");
            if (path=="") return;
            path=AssetDatabase.GenerateUniqueAssetPath(path);
            AssetDatabase.CreateAsset(CreateInstance<ModuleDataSO>(),path);
            OpenCreated(path);
        }
        else if (mode is Mode.Bases or Mode.UI)
        {
            var menu=new GenericMenu();
            if (mode==Mode.Bases)
            {
                menu.AddItem(new GUIContent("Союзная станция"),false,()=>FromTemplate<AlliedRepairBase>());
                menu.AddItem(new GUIContent("Вражеская база"),false,()=>FromTemplate<EnemyBaseLair>());
                menu.AddItem(new GUIContent("Док"),false,()=>FromTemplate<ShipDock>());
            }
            else
            {
                menu.AddItem(new GUIContent("Панель"),false,()=>NewPanel(false));
                menu.AddItem(new GUIContent("Кнопка"),false,()=>NewPanel(true));
            }
            menu.ShowAsContext();
        }
        else wizard=true;
    }
    void FromTemplate<T>() where T:Component
    {
        var entry=index.Find(e=>e.mode==Mode.Bases && e.prefab && e.prefab.GetComponent<T>());
        if (entry==null) { ShowNotification(new GUIContent("Шаблон не найден")); return; }
        CopyEntry(entry);
    }
    void NewPanel(bool button)
    {
        EnsureDir("Assets/Prefabs/UI");
        var path=AssetDatabase.GenerateUniqueAssetPath("Assets/Prefabs/UI/"+(button?"Button":"Panel")+".prefab");
        var preview=EditorSceneManager.NewPreviewScene();
        try
        {
            var go=new GameObject(button?"Button":"Panel",typeof(RectTransform),typeof(Image));
            SceneManager.MoveGameObjectToScene(go,preview);
            if (button) go.AddComponent<Button>().targetGraphic=go.GetComponent<Image>();
            PrefabUtility.SaveAsPrefabAsset(go,path);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
        OpenCreated(path);
    }
    void Duplicate()
    {
        if (!SavePrefab()) return;
        AssetDatabase.SaveAssetIfDirty(data);
        if (scene.IsValid() && scene.isDirty && !EditorSceneManager.SaveScene(scene)) return;
        CopyEntry(current);
    }
    void CopyEntry(Entry source)
    {
        var path=AssetDatabase.GenerateUniqueAssetPath(source.path);
        if (!AssetDatabase.CopyAsset(source.path,path)) return;
        if (source.asset is ShipDataSO ship && ship.shipPrefab)
        {
            var copy=AssetDatabase.LoadAssetAtPath<ShipDataSO>(path);
            string original=AssetDatabase.GetAssetPath(ship.shipPrefab);
            string target=AssetDatabase.GenerateUniqueAssetPath(original);
            if (!AssetDatabase.CopyAsset(original,target))
            { AssetDatabase.DeleteAsset(path); return; }
            var go=PrefabUtility.LoadPrefabContents(target);
            try
            {
                var link=go.GetComponent<ShipDataLink>() ?? go.AddComponent<ShipDataLink>();
                var linkData=new SerializedObject(link);
                linkData.FindProperty("shipData").objectReferenceValue=copy;
                linkData.ApplyModifiedProperties();
                PrefabUtility.SaveAsPrefabAsset(go,target);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
            var so=new SerializedObject(copy);
            so.FindProperty("shipPrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<GameObject>(target);
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(copy);
        }
        OpenCreated(path);
    }
    void OpenCreated(string path)
    {
        Scan();
        var e=index.Find(x=>x.path==path);
        if (e!=null) LoadEntry(e,e.mode);
        query="";
        filter=0;
        Repaint();
    }
}
