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
    readonly List<(Entry entry,string message)> issues=new();
    Vector2 results;
    void ValidateAll()
    {
        issues.Clear();
        var built=new HashSet<string>(EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path));
        foreach (var p in built)
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(p)) issues.Add((null,"Нет сцены сборки "+p));
        foreach (var e in index)
        {
            if (!e.asset) continue;
            switch(e.asset)
            {
                case ShipDataSO s:
                    if (!s.shipPrefab) issues.Add((e,"Нет префаба"));
                    else if (!s.shipPrefab.TryGetComponent<ShipDataLink>(out var link) || link.shipData!=s)
                        issues.Add((e,"Проверьте ShipDataLink"));
                    if (s.maxHull<=0) issues.Add((e,"Нулевая прочность"));
                    if (s.weaponSlotCount<s.startingWeapons.Count || s.moduleSlotCount<s.startingModules.Count)
                        issues.Add((e,"Комплектация превышает число слотов"));
                    int weapons=s.startingWeapons.Count(x=>!x), modules=s.startingModules.Count(x=>!x);
                    if (weapons+modules>0)
                        issues.Add((e,$"Справочно · свободные слоты оружия {weapons}, модулей {modules}"));
                    break;
                case WeaponDataSO w:
                    if (w.fireMode==FireMode.Missile && w.missileExplosionRadius<=0) issues.Add((e,"Нулевой радиус взрыва"));
                    if (w.fireRate<=0 || w.damage<0) issues.Add((e,"Скорострельность или урон"));
                    break;
                case GameObject go: CheckHierarchy(e,go); break;
                case SceneAsset:
                    if (!built.Contains(e.path) && e.path.StartsWith("Assets/Scenes/")) issues.Add((e,"Вне активной сборки"));
                    var loaded=SceneManager.GetSceneByPath(e.path);
                    bool temporary=!loaded.isLoaded;
                    try
                    {
                        if (temporary) loaded=EditorSceneManager.OpenPreviewScene(e.path);
                        foreach(var g in loaded.GetRootGameObjects()) CheckHierarchy(e,g);
                    }
                    catch(Exception ex) { issues.Add((e,ex.Message)); }
                    finally { if (temporary && loaded.IsValid()) EditorSceneManager.ClosePreviewScene(loaded); }
                    break;
            }
        }
    }
    void CheckHierarchy(Entry e,GameObject g)
    {
        foreach (var menu in g.GetComponentsInChildren<MainMenuSceneController>(true))
        {
            var target=new SerializedObject(menu).FindProperty("gameSceneName").stringValue;
            if (!EditorBuildSettings.scenes.Any(x=>x.enabled && System.IO.Path.GetFileNameWithoutExtension(x.path)==target))
                issues.Add((e,"Нет целевой сцены в сборке: "+target));
        }
        foreach (var battery in g.GetComponentsInChildren<BaseDefenseBattery>(true))
        {
            CheckList(e,battery,"muzzles");
            CheckList(e,battery,"weapons");
        }
        foreach (var lair in g.GetComponentsInChildren<EnemyBaseLair>(true))
        {
            CheckList(e,lair,"spawnPoints");
            var so=new SerializedObject(lair);
            if (!so.FindProperty("enemyShipData").objectReferenceValue && !so.FindProperty("enemyPrefab").objectReferenceValue)
                issues.Add((e,lair.name+" · нет врага"));
        }
        foreach(var b in g.GetComponentsInChildren<Button>(true))
        for(int i=0;i<b.onClick.GetPersistentEventCount();i++)
        {
            var target=b.onClick.GetPersistentTarget(i);
            var method=b.onClick.GetPersistentMethodName(i);
            if (!target || !target.GetType().GetMethods(System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Any(m=>m.Name==method))
                issues.Add((e,b.name+" · onClick #"+i+" "+method));
        }
    }
    void CheckList(Entry e,Component c,string field)
    {
        var list=new SerializedObject(c).FindProperty(field);
        if (list.arraySize==0 || Enumerable.Range(0,list.arraySize).Any(i=>!list.GetArrayElementAtIndex(i).objectReferenceValue))
            issues.Add((e,c.name+" · "+field+" пусто или пропущена ссылка"));
    }
    void DrawChecks()
    {
        if (GUILayout.Button("Перепроверить · объектов "+index.Count+" · замечаний "+issues.Count)) { Scan(); ValidateAll(); }
        results=EditorGUILayout.BeginScrollView(results);
        foreach (var issue in issues)
            if (GUILayout.Button(issue.entry?.path+"   "+issue.message,EditorStyles.label) && issue.entry!=null)
            { LoadEntry(issue.entry,issue.entry.mode); GUIUtility.ExitGUI(); }
        EditorGUILayout.EndScrollView();
    }
}
