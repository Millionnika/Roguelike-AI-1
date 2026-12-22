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
    Transform partner;
    GameObject destination;
    Transform menuRoot;
    bool hud;
    KeyCode previewKey=KeyCode.None;
    Button previewButton;
    string translationKey="";
    Vector2 usageScroll;
    Object usageAsset;
    readonly List<Entry> users = new();
    readonly Dictionary<Object, Editor> editors = new();
    void ClearEditors()
    {
        foreach (var editor in editors.Values) if (editor) DestroyImmediate(editor);
        editors.Clear();
        partner=null;
        hud=false;
        previewButton=null;
        menuRoot=null;
        destination=null;
        usageAsset=null;
    }
    void Touch(Component component)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        if (root) dirty=hasUnsavedChanges=true;
        else if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
    }
    void Fields(Object obj)
    {
        if (!obj) return;
        if (!editors.TryGetValue(obj,out var editor) || !editor)
            editors[obj]=editor=Editor.CreateEditor(obj);
        if (!editor) return;
        EditorGUI.BeginChangeCheck();
        if (obj is RectTransform or Button) editor.OnInspectorGUI();
        else editor.DrawDefaultInspector();
        if (EditorGUI.EndChangeCheck() && obj is Component c) Touch(c);
    }
    void Inspect()
    {
        if (!data) return;
        GUILayout.Label(data.name,EditorStyles.boldLabel);
        if (mirror && selected)
        {
            var siblings=nodes.Where(t=>t && t!=selected && t.parent==selected.parent).ToList();
            int k=EditorGUILayout.Popup("Пара ±X",siblings.IndexOf(partner)+1,
                new[]{"Нет"}.Concat(siblings.Select(t=>t.name)).ToArray());
            partner=k==0?null:siblings[k-1];
        }
        if (selected)
        {
            GUILayout.Label(selected.name,EditorStyles.boldLabel);
            if (selected is RectTransform)
            {
                using var tools=new EditorGUILayout.HorizontalScope();
                if (GUILayout.Button("+ Панель")) AddChild("Panel",typeof(Image));
                if (GUILayout.Button("+ Кнопка")) AddChild("Button",typeof(Button));
                if (GUILayout.Button("+ TMP")) AddChild("Text",typeof(TMPro.TextMeshProUGUI));
            }
            else if (root && GUILayout.Button("+ Дочерняя точка"))
                AddChild("Point",null);
            foreach (var c in selected.GetComponents<Component>())
            {
                if (!c) { GUILayout.Label("Missing Script"); continue; }
                if (!EditorGUILayout.InspectorTitlebar(c is Transform || InternalEditorUtilityState(c),c))
                { SetExpanded(c,false); continue; }
                SetExpanded(c,true);
                Fields(c);
                if (c is Button b) ButtonTools(b);
                if (c is Graphic graphic) Palette(graphic);
                if (c is TMPro.TMP_Text text) Localize(text);
                if (c is BaseDefenseBattery && GUILayout.Button("+ Muzzle")) AddPoint(c,"muzzles","Muzzle");
                if (c is EnemyBaseLair && GUILayout.Button("+ SpawnPoint")) AddPoint(c,"spawnPoints","SpawnPoint");
            }
        }
        if (data is ShipDataSO ship)
        {
            GUILayout.Label("Навык [6] · по умолчанию",EditorStyles.boldLabel);
            var so=new SerializedObject(ship);
            EditorGUILayout.PropertyField(so.FindProperty("shipAbility"));
            so.ApplyModifiedProperties();
            if (mode==Mode.Skills)
            {
                EditorGUILayout.HelpBox(ShipSkillLoadoutService.GetSkillDescription(ship.shipAbility,true),MessageType.Info);
                foreach(var e in index)
                    if (e.asset is ShipDataSO other && other.shipAbility==ship.shipAbility && other!=ship && GUILayout.Button(other.name))
                    { LoadEntry(e,mode); GUIUtility.ExitGUI(); }
            }
            if (root)
            {
                foreach (string preset in new[]{"Amber_Smooth","DockTeal_Ion","AquaPulse_Plasma"})
                    if (GUILayout.Button(preset)) Preset(preset);
            }
            var options=index.Where(e=>e.asset is WeaponDataSO).ToList();
            var weapons=so.FindProperty("startingWeapons");
            for(int i=0;i<weapons.arraySize;i++)
            {
                var slot=weapons.GetArrayElementAtIndex(i);
                using var row=new EditorGUILayout.HorizontalScope();
                int pick=EditorGUILayout.Popup(options.FindIndex(x=>x.asset==slot.objectReferenceValue)+1,
                    new[]{"—"}.Concat(options.Select(x=>x.asset.name)).ToArray());
                slot.objectReferenceValue=pick==0?null:options[pick-1].asset;
                if (GUILayout.Button("→ Править оружие") && pick!=0)
                { so.ApplyModifiedProperties(); LoadEntry(options[pick-1],Mode.Weapons); GUIUtility.ExitGUI(); }
            }
            so.ApplyModifiedProperties();
        }
        if (data is ScriptableObject)
        {
            GUILayout.Label("Данные · "+data.GetType().Name,EditorStyles.boldLabel);
            Fields(data);
            if (AssetDatabase.GetAssetPath(current.prefab) != (root ? prefabPath : "") && GUILayout.Button("Обновить префаб"))
            { LoadEntry(current,mode); GUIUtility.ExitGUI(); }
            if (root && data is WeaponDataSO) Usage();
        }
    }
    void AddChild(string label,Type component)
    {
        var child=new GameObject(GameObjectUtility.GetUniqueNameForSibling(selected,label),
            component==null?typeof(Transform):typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(child,selected.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(child,"Добавить "+label);
        Undo.SetTransformParent(child.transform,selected,"Родитель");
        Undo.RecordObject(child.transform,"Положение");
        child.transform.localPosition=Vector3.zero;
        child.transform.localRotation=Quaternion.identity;
        child.transform.localScale=Vector3.one;
        if (component==typeof(Button))
        {
            var image=Undo.AddComponent<Image>(child);
            Undo.AddComponent<Button>(child).targetGraphic=image;
        }
        else if (component!=null) Undo.AddComponent(child,component);
        selected=child.transform;
        Touch(selected);
        RefreshNodes();
        GUIUtility.ExitGUI();
    }
    static bool InternalEditorUtilityState(Component c) => UnityEditorInternal.InternalEditorUtility.GetIsInspectorExpanded(c);
    static void SetExpanded(Component c,bool value) => UnityEditorInternal.InternalEditorUtility.SetIsInspectorExpanded(c,value);

    void AddPoint(Component c,string property,string prefix)
    {
        var so=new SerializedObject(c);
        var list=so.FindProperty(property);
        var point=new GameObject(prefix+"_"+(list.arraySize+1));
        SceneManager.MoveGameObjectToScene(point,c.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(point,"Добавить точку");
        Undo.SetTransformParent(point.transform,c.transform,"Точка");
        point.transform.localPosition=Vector3.zero;
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize-1).objectReferenceValue=point.transform;
        so.ApplyModifiedProperties();
        Touch(c);
        RefreshNodes();
        selected=point.transform;
        GUIUtility.ExitGUI();
    }
    void Preset(string preset)
    {
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/VFX/SpaceThrusters/Materials/SpaceThruster_"+preset+".mat");
        if (!mat) { ShowNotification(new GUIContent("Материал не найден")); return; }
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!sr.name.Contains("Booster")) continue;
            Undo.RecordObject(sr,"Двигатель");
            sr.sharedMaterial=mat;
            sr.sortingOrder=6;
            Touch(sr);
        }
    }
    void Usage()
    {
        GUILayout.Label("Используется в",EditorStyles.boldLabel);
        if (GUILayout.Button("Обновить зависимости") || usageAsset!=data)
        {
            usageAsset=data;
            users.Clear();
            foreach (var e in index)
                if ((e.mode==Mode.Ships || e.mode==Mode.Bases) && AssetDatabase.GetDependencies(e.path,false).Contains(current.path))
                    users.Add(e);
        }
        usageScroll=EditorGUILayout.BeginScrollView(usageScroll,GUILayout.MaxHeight(180));
        foreach (var e in users)
            if (e.asset && GUILayout.Button(e.asset.name)) { LoadEntry(e,e.mode); GUIUtility.ExitGUI(); }
        EditorGUILayout.EndScrollView();
    }
    static readonly string[] ScreenNames={"MainMenuPanel","HangarPanel","SettingsPanel","InspectorUI",
        "PauseMenu","PerkPanel","RewardChoicePanel","GameOverPanel","SectorMapPanel","EncounterChoicePanel","NonCombatEncounterPanel"};
    static readonly string[] ScreenTitles={"Меню","Ангар","Опции","HUD","Пауза","Перки","Награды","Финал","Карта","Выбор","Событие"};
    void ScreenBar()
    {
        for(int row=0; row<2; row++)
        {
            using var bar=new EditorGUILayout.HorizontalScope(EditorStyles.toolbar);
            for(int i=row*6;i<Math.Min(ScreenNames.Length,row*6+6);i++)
            {
                var target=nodes.Find(n=>n && n.name==ScreenNames[i]);
                using var disabled=new EditorGUI.DisabledScope(!target);
                if (GUILayout.Button(new GUIContent(ScreenTitles[i],target?target.name:"Нет объекта в сцене"),EditorStyles.toolbarButton))
                {
                    Preview(target);
                    hud=i==3;
                    menuRoot=nodes.Find(n=>n && n.name=="UnifiedGameMenu");
                }
            }
        }
    }
    void PanelPicker()
    {
        if (!GUILayout.Button(panel?panel.name:"Экраны",EditorStyles.toolbarDropDown)) return;
        var menu=new GenericMenu();
        menu.AddItem(new GUIContent("Все"),!panel,()=>{hud=false; panel=null; selected=nodes.FirstOrDefault(); frame=true;});
        foreach (var t in nodes)
        {
            if (!t || t is not RectTransform || t.childCount==0) continue;
            string path=AnimationUtility.CalculateTransformPath(t,null);
            menu.AddItem(new GUIContent(path+"/Показать"),panel==t,()=>Preview(t));
        }
        menu.ShowAsContext();
    }
    void Preview(Transform t)
    {
        hud=false;
        panel=selected=t;
        frame=true;
        Repaint();
    }
    void ButtonTools(Button b)
    {
        var controller=scene.IsValid() ? scene.GetRootGameObjects().Select(g=>g.GetComponentInChildren<MainMenuSceneController>(true)).FirstOrDefault(c=>c) : null;
        if (controller)
        {
            var so=new SerializedObject(controller);
            var next=so.FindProperty("gameSceneName");
            string[] names=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>System.IO.Path.GetFileNameWithoutExtension(x.path)).ToArray();
            int choice=EditorGUILayout.Popup("Сцена главного меню",Array.IndexOf(names,next.stringValue),names);
            if (choice>=0) next.stringValue=names[choice];
            if (GUILayout.Button("Назначить как «Новая игра»"))
                so.FindProperty("newGameButton").objectReferenceValue=b;
            if (so.ApplyModifiedProperties()) Touch(controller);
        }
        using (new EditorGUILayout.HorizontalScope())
        for(int page=0;page<3;page++)
        {
            var target=nodes.Find(n=>n && n.name==ScreenNames[page]);
            if (target && GUILayout.Button("→ "+ScreenTitles[page]))
            {
                Undo.RecordObject(b,"Переключение страницы");
                for(int j=0;j<3;j++)
                {
                    var other=nodes.Find(n=>n && n.name==ScreenNames[j]);
                    if (other) UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(b.onClick,other.gameObject.SetActive,j==page);
                }
                Touch(b);
            }
        }
        if (!b.GetComponent<UIButtonScaleAnimator>() && GUILayout.Button("+ UIButtonScaleAnimator"))
            Touch(Undo.AddComponent<UIButtonScaleAnimator>(b.gameObject));
        var targets=nodes.Where(t=>t && t is RectTransform && t.childCount>0).ToList();
        int i=EditorGUILayout.Popup("Показать панель",targets.FindIndex(t=>t.gameObject==destination)+1,
            new[]{"—"}.Concat(targets.Select(t=>t.name)).ToArray());
        destination=i==0?null:targets[i-1].gameObject;
        if (destination && GUILayout.Button("+ onClick → SetActive(true)"))
        {
            Undo.RecordObject(b,"Переход");
            UnityEditor.Events.UnityEventTools.AddBoolPersistentListener(b.onClick,destination.SetActive,true);
            Touch(b);
        }
        EditorGUI.BeginChangeCheck();
        var key=(KeyCode)EditorGUILayout.EnumPopup("Клавиша теста Studio",previewButton==b ? previewKey : KeyCode.None);
        if (EditorGUI.EndChangeCheck()) { previewKey=key; previewButton=b; }
        if (GUILayout.Button("Тест перехода")) TestButton(b);
        if (GUILayout.Button("Сцены сборки · открыть"))
        {
            var menu=new GenericMenu();
            foreach (var build in EditorBuildSettings.scenes.Where(x=>x.enabled))
                menu.AddItem(new GUIContent(System.IO.Path.GetFileNameWithoutExtension(build.path)),false,
                    ()=>LoadEntry(index.Find(e=>e.path==build.path),Mode.UI));
            menu.ShowAsContext();
        }
    }
    void TestButton(Button b)
    {
        var calls=new SerializedObject(b).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
        for(int j=b.onClick.GetPersistentEventCount()-1;j>=0;j--)
            if (b.onClick.GetPersistentListenerState(j)!=UnityEngine.Events.UnityEventCallState.Off &&
                b.onClick.GetPersistentMethodName(j)=="SetActive" && b.onClick.GetPersistentTarget(j) is GameObject go &&
                nodes.Contains(go.transform) && calls.GetArrayElementAtIndex(j).FindPropertyRelative("m_Arguments.m_BoolArgument").boolValue)
            { Preview(go.transform); GUIUtility.ExitGUI(); }
        if (scene.IsValid())
        foreach (var g in scene.GetRootGameObjects())
        {
            var controller=g.GetComponentInChildren<MainMenuSceneController>(true);
            if (!controller) continue;
            var so=new SerializedObject(controller);
            if (so.FindProperty("newGameButton").objectReferenceValue!=b && so.FindProperty("continueButton").objectReferenceValue!=b) continue;
            var target=index.Find(e=>e.asset is SceneAsset && e.asset.name==so.FindProperty("gameSceneName").stringValue);
            if (target!=null) { LoadEntry(target,Mode.UI); GUIUtility.ExitGUI(); }
        }
        ShowNotification(new GUIContent("Нет перехода SetActive(true). Код проверяется в Play Mode."));
    }
    void Localize(TMPro.TMP_Text text)
    {
        translationKey=EditorGUILayout.TextField("Ключ перевода",translationKey);
        if (string.IsNullOrWhiteSpace(translationKey)) return;
        using var row=new EditorGUILayout.HorizontalScope();
        foreach (var language in new[]{"RU","EN"})
        {
            if (!GUILayout.Button("Вставить "+language)) continue;
            var type=typeof(ShipDataSO).Assembly.GetType("SpaceCombatLocalizationService");
            if (type==null) continue;
            var value=type.GetMethod("Localize")?.Invoke(Activator.CreateInstance(type,true),
                new object[]{translationKey,language=="RU"}) as string;
            if (string.IsNullOrEmpty(value) || value==translationKey)
            { ShowNotification(new GUIContent("Ключ не найден")); continue; }
            Undo.RecordObject(text,"Перевод");
            text.text=value;
            Touch(text);
        }
    }
    void Palette(Graphic graphic)
    {
        if (!GUILayout.Button("Палитра MenuTheme")) return;
        var menu=new GenericMenu();
        var type=typeof(UIRectBorder).Assembly.GetType("MenuTheme");
        if (type==null) return;
        foreach (var field in type.GetFields(System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public))
            if (field.FieldType==typeof(Color))
                menu.AddItem(new GUIContent(field.Name),false,()=>{
                    Undo.RecordObject(graphic,"Цвет темы");
                    graphic.color=(Color)field.GetValue(null);
                    Touch(graphic);
                });
        menu.ShowAsContext();
    }
}
