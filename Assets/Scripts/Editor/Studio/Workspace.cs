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
    enum Mode { Ships, Bases, Weapons, Modules, Skills, UI, Check }
    static readonly string[] Tabs = {"Корабли","Станции и базы","Оружие","Модули","Навыки [6]","UI и сцены","Валидатор"};
    static readonly string[] Filters = {"Все","Игрок","Враги","Боссы","Союзные станции","Вражеские базы","Экраны UI"};
    class Entry
    {
        public Object asset;
        public Mode mode;
        public int filter;
        public string path => AssetDatabase.GetAssetPath(asset);
        public GameObject prefab => asset is ShipDataSO s ? s.shipPrefab :
            asset is WeaponDataSO w ? w.visualPrefab : asset as GameObject;
    }
    readonly List<Entry> index = new();
    readonly Dictionary<Mode, Object> last = new();
    readonly HashSet<Object> editedAssets = new();
    readonly List<Transform> nodes = new();
    Entry current;
    Mode mode;
    string query = "", treeQuery = "", prefabPath;
    int filter;
    Vector2 nav, inspector, tree, wizardScroll;
    GameObject root;
    Scene scene;
    Transform selected, panel;
    bool rebuild = true, wizard, utilities, dirty;
    Object data => current?.asset;
    bool Changed => dirty || (scene.IsValid() && scene.isDirty) || editedAssets.Any(a=>a && EditorUtility.IsDirty(a));

    void OnEnable()
    {
        rebuild = true;
        Undo.postprocessModifications += TrackEdits;
        Undo.undoRedoPerformed += RefreshNodes;
        EditorApplication.projectChanged += Invalidate;
        saveChangesMessage = "Сохранить изменения префаба Studio?";
    }
    void Invalidate() => rebuild = true;
    void OnDisable()
    {
        Undo.postprocessModifications -= TrackEdits;
        Undo.undoRedoPerformed -= RefreshNodes;
        EditorApplication.projectChanged -= Invalidate;
        if (root && dirty) SavePrefab();
        Release();
    }
    UndoPropertyModification[] TrackEdits(UndoPropertyModification[] changes)
    {
        if (root && changes.Any(change=>change.currentValue.target is Component c && c && c.transform.IsChildOf(root.transform)))
            dirty = hasUnsavedChanges = true;
        return changes;
    }
    void Scan()
    {
        rebuild = false;
        index.Clear();
        foreach (var type in new[]{"ShipDataSO","WeaponDataSO","ModuleDataSO","Prefab","SceneAsset"})
        foreach (var guid in AssetDatabase.FindAssets("t:" + type, new[]{"Assets"}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string extension = type=="Prefab" ? ".prefab" : type=="SceneAsset" ? ".unity" : ".asset";
            if (path.StartsWith("Assets/_Recovery/") || !path.EndsWith(extension,StringComparison.OrdinalIgnoreCase)) continue;
            if (type=="Prefab" && path.StartsWith("Assets/Resources/VFX/Combat/", StringComparison.Ordinal)) continue;
            var a = AssetDatabase.LoadMainAssetAtPath(path);
            if (!a) continue;
            var e = new Entry {asset = a};
            switch (a)
            {
                case ShipDataSO ship:
                    e.filter = ship.isBoss || path.Contains("Boss") ? 3 : path.Contains("/Enemies/") ? 2 : 1;
                    break;
                case WeaponDataSO: e.mode = Mode.Weapons; break;
                case ModuleDataSO: e.mode = Mode.Modules; break;
                case SceneAsset: e.mode = Mode.UI; break;
                case GameObject g:
                    if (g.GetComponentInChildren<EnemyBaseLair>(true)) { e.mode = Mode.Bases; e.filter = 5; }
                    else if (g.GetComponentInChildren<AlliedRepairBase>(true) || g.GetComponentInChildren<ShipDock>(true)
                        || g.GetComponentInChildren<BaseDefenseBattery>(true) || path.Contains("/Bases/"))
                    { e.mode = Mode.Bases; e.filter = 4; }
                    else if (g.GetComponent<ShipDataLink>() || path.Contains("/Prefabs/Ships/"))
                        e.filter = path.Contains("Boss") ? 3 : path.Contains("/Enemies/") ? 2 : 1;
                    else if (g.GetComponentInChildren<RectTransform>(true)) { e.mode = Mode.UI; e.filter = 6; }
                    else continue;
                    break;
                default: continue;
            }
            index.Add(e);
        }
        index.Sort((a,b)=>string.CompareOrdinal(a.path,b.path));
    }

    bool SavePrefab()
    {
        if (root && dirty)
        {
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out bool ok);
            if (!ok) return false;
        }
        dirty = hasUnsavedChanges = false;
        return true;
    }
    public override void SaveChanges()
    {
        if (!SavePrefab()) return;
        foreach (var asset in editedAssets) if (asset) AssetDatabase.SaveAssetIfDirty(asset);
        editedAssets.Clear();
        if (scene.IsValid() && scene.isDirty && !EditorSceneManager.SaveScene(scene)) return;
        base.SaveChanges();
    }
    public override void DiscardChanges()
    {
        dirty = false;
        base.DiscardChanges();
    }
    void Release()
    {
        ClearEditors();
        if (root) PrefabUtility.UnloadPrefabContents(root);
        root = null;
        scene = default;
        selected = panel = null;
        current = null;
        nodes.Clear();
        dirty = hasUnsavedChanges = false;
    }
    bool Leave()
    {
        if (scene.IsValid() && scene.isDirty && !EditorSceneManager.SaveModifiedScenesIfUserWantsTo(new[]{scene})) return false;
        if (dirty)
        {
            int action = EditorUtility.DisplayDialogComplex("Studio", "Сохранить " + prefabPath + "?", "Сохранить","Отмена","Отбросить");
            if (action == 1 || action == 0 && !SavePrefab()) return false;
        }
        Release();
        return true;
    }
    void LoadEntry(Entry entry, Mode target)
    {
        if (!Leave()) return;
        mode = target;
        current = entry;
        if (data is ScriptableObject) editedAssets.Add(data);
        wizard = utilities = false;
        inspector = tree = pan = Vector2.zero;
        treeQuery = "";
        if (entry == null) return;
        last[mode] = data;
        if (data is SceneAsset)
        {
            scene = SceneManager.GetSceneByPath(entry.path);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Additive);
        }
        else if (entry.prefab)
        {
            prefabPath = AssetDatabase.GetAssetPath(entry.prefab);
            if (prefabPath.EndsWith(".prefab")) root = PrefabUtility.LoadPrefabContents(prefabPath);
        }
        RefreshNodes();
        selected = nodes.FirstOrDefault();
        frame = true;
    }
    void RefreshNodes()
    {
        nodes.Clear();
        if (root) nodes.AddRange(root.GetComponentsInChildren<Transform>(true));
        else if (scene.IsValid() && scene.isLoaded)
            foreach (var go in scene.GetRootGameObjects()) nodes.AddRange(go.GetComponentsInChildren<RectTransform>(true));
        Repaint();
    }
    void OnGUI()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        { EditorGUILayout.HelpBox("Studio доступна в режиме редактирования.", MessageType.Info); return; }
        if (rebuild && Event.current.type == EventType.Layout)
        {
            Scan();
            if (mode==Mode.Check) ValidateAll();
        }
        if (data is SceneAsset && !scene.isLoaded) Release();
        var next = (Mode)GUILayout.Toolbar((int)mode,Tabs,GUILayout.Height(26));
        if (next != mode)
        {
            last.TryGetValue(next,out var previous);
            LoadEntry(index.Find(e=>e.asset == previous),next);
            filter = 0;
            query = "";
            if (mode == Mode.Check) ValidateAll();
            GUIUtility.ExitGUI();
        }
        if (mode == Mode.Check) { DrawChecks(); return; }
        var ev = Event.current;
        bool save = ev.type == EventType.KeyDown && ev.control && ev.keyCode == KeyCode.S;
        if (save) ev.Use();
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            query = EditorGUILayout.TextField(query,EditorStyles.toolbarSearchField,GUILayout.Width(145));
            int chosen = EditorGUILayout.Popup(filter,Filters,EditorStyles.toolbarPopup,GUILayout.Width(110));
            if (chosen!=filter)
            {
                var target=chosen==6 ? Mode.UI : chosen>=4 ? Mode.Bases : chosen>0 ? Mode.Ships : mode;
                if (target!=mode) LoadEntry(null,target);
                if (mode==target) filter=chosen;
                GUIUtility.ExitGUI();
            }
            if (GUILayout.Button("↻",EditorStyles.toolbarButton)) rebuild = true;
            if (GUILayout.Button("+ Создать",EditorStyles.toolbarButton)) { CreateNew(); GUIUtility.ExitGUI(); }
            using (new EditorGUI.DisabledScope(!data))
                if (GUILayout.Button("Дублировать",EditorStyles.toolbarButton)) { Duplicate(); GUIUtility.ExitGUI(); }
            if (GUILayout.Button("Сохранить всё"+(Changed?" *":""),EditorStyles.toolbarButton) || save) SaveChanges();
            if (GUILayout.Button("↶",EditorStyles.toolbarButton)) Undo.PerformUndo();
            if (GUILayout.Button("↷",EditorStyles.toolbarButton)) Undo.PerformRedo();
            if (GUILayout.Button("Ping SO",EditorStyles.toolbarButton) && data is ScriptableObject) EditorGUIUtility.PingObject(data);
            if (GUILayout.Button("Ping Prefab",EditorStyles.toolbarButton) && current?.prefab) EditorGUIUtility.PingObject(current.prefab);
            if (GUILayout.Button("Open Scene",EditorStyles.toolbarButton) && scene.isLoaded) SceneManager.SetActiveScene(scene);
            if (GUILayout.Button("Сервис",EditorStyles.toolbarButton) && Leave()) { utilities = !utilities; wizard = false; }
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            Navigator();
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
            {
                if (utilities || wizard)
                {
                    wizardScroll = EditorGUILayout.BeginScrollView(wizardScroll);
                    if (utilities) DrawUtilitiesTab();
                    else if (mode == Mode.Weapons) DrawWeaponsTab();
                    else DrawShipsTab();
                    EditorGUILayout.EndScrollView();
                }
                else CanvasView();
            }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox,GUILayout.Width(Mathf.Clamp(position.width*.29f,300,460))))
            {
                inspector = EditorGUILayout.BeginScrollView(inspector);
                Inspect();
                EditorGUILayout.EndScrollView();
            }
        }
    }

    void Navigator()
    {
        using var column = new EditorGUILayout.VerticalScope(EditorStyles.helpBox,GUILayout.Width(222));
        nav = EditorGUILayout.BeginScrollView(nav,GUILayout.Height(position.height*.42f));
        string folder = null;
        foreach (var e in index)
        {
            if (!e.asset || e.mode != (mode == Mode.Skills ? Mode.Ships : mode) ||
                mode == Mode.Skills && e.asset is not ShipDataSO || filter != 0 && e.filter != filter ||
                e.path.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0) continue;
            var group = System.IO.Path.GetDirectoryName(e.path)?.Replace("Assets\\DataSO\\","").Replace("Assets\\Prefabs\\","Prefab · ");
            if (folder != group) GUILayout.Label(folder = group,EditorStyles.miniBoldLabel);
            string label = e.asset is ShipDataSO ship && mode == Mode.Skills ? ship.shipAbility+" · "+ship.name : e.asset.name;
            if (GUILayout.Button(new GUIContent(label,e.path),data == e.asset ? EditorStyles.whiteBoldLabel : EditorStyles.label))
            { LoadEntry(e,mode); GUIUtility.ExitGUI(); }
        }
        EditorGUILayout.EndScrollView();
        treeQuery = EditorGUILayout.TextField(treeQuery,EditorStyles.toolbarSearchField);
        tree = EditorGUILayout.BeginScrollView(tree);
        foreach (var t in nodes)
        {
            if (!t || t.name.IndexOf(treeQuery,StringComparison.OrdinalIgnoreCase)<0) continue;
            int depth = 0;
            for (var p=t.parent; p; p=p.parent) depth++;
            if (GUILayout.Button(new string(' ',depth*2)+t.name,t==selected ? EditorStyles.whiteBoldLabel : EditorStyles.label))
            { selected=t; inspector=Vector2.zero; }
        }
        EditorGUILayout.EndScrollView();
    }
}

